using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;

namespace Game.Runtime.Platform
{
    /// <summary>
    /// The remove-ads purchase through Unity IAP: Google Play on Android, the App Store on iOS, and IAP's fake store in
    /// the Editor. At launch it connects, fetches the product, then the player's purchases. A paid purchase arrives as a
    /// pending order: it is granted, then confirmed with the store, so a confirmation that failed earlier is retried at
    /// the next launch. Deferred purchases (cash payments, a parent's approval) only wait. Ownership is never taken back.
    /// </summary>
    public sealed class UnityIapPurchases : IPurchases
    {
        public const string RemoveAdsProductId = "remove_ads";

        PurchasingController _controller;
        string _storeName;
        bool _connected;
        bool _productsRequested;
        Product _product;
        bool _owned;
        bool _buying;                  // started by BuyRemoveAds, no answer yet
        bool _checkingDuplicate;       // the store said the product is already owned: the purchase list decides
        Action<RestoreOutcome> _restoreDone;
        bool _restoreFetchRequested;   // the restore's own purchase fetch is under way

        public event Action<bool> RemoveAdsOwned;
        public event Action<bool> PurchaseFailed;
        public event Action Changed;

        public bool StoreAvailable => _connected;

        public bool RemoveAdsAvailable => _connected && _product != null && _product.availableToPurchase;

        public string RemoveAdsPrice => _product?.metadata?.localizedPriceString;

        public async void Initialize()
        {
            if (_controller != null) return;
            try
            {
                _storeName = UnityIAPServices.GetDefaultStore();
                _controller = new PurchasingController(_storeName);
                _controller.OnStoreConnected += OnStoreConnected;
                _controller.OnStoreDisconnected += OnStoreDisconnected;
                _controller.OnProductsFetched += OnProductsFetched;
                _controller.OnProductsFetchFailed += OnProductsFetchFailed;
                _controller.OnPurchasePending += OnPurchasePending;
                _controller.OnPurchaseConfirmed += OnPurchaseConfirmed;
                _controller.OnPurchaseFailed += OnPurchaseFailed;
                _controller.OnPurchaseDeferred += OnPurchaseDeferred;
                _controller.OnPurchasesFetched += OnPurchasesFetched;
                _controller.OnPurchasesFetchFailed += OnPurchasesFetchFailed;

                await _controller.Connect();
                if (_controller.GetConnectionState(_storeName) == ConnectionState.Connected) OnStoreConnected(_storeName);
            }
            catch (Exception e)
            {
                Debug.LogWarning("IAP: the store could not be started: " + e.Message);
            }
        }

        public void BuyRemoveAds()
        {
            if (_owned || _buying || !RemoveAdsAvailable) return;
            _buying = true;
            _controller.PurchaseProduct(_product);
        }

        public void Restore(Action<RestoreOutcome> done)
        {
            if (done == null) throw new ArgumentNullException(nameof(done));
            if (_restoreDone != null) return; // already restoring; the UI locks the button meanwhile
            if (!_connected)
            {
                done(RestoreOutcome.Failed);
                return;
            }

            _restoreDone = done;
            _controller.RestoreTransactions((store, success, error) =>
            {
                if (_restoreDone == null) return;
                if (!success)
                {
                    Debug.LogWarning("IAP: restore failed: " + error);
                    FinishRestore(RestoreOutcome.Failed);
                    return;
                }
                _restoreFetchRequested = true;
                _controller.FetchPurchases(_storeName);
            }, _storeName);
        }

        // ---- Store events -------------------------------------------------------------------------

        void OnStoreConnected(string store)
        {
            bool wasConnected = _connected;
            _connected = true;
            if (!_productsRequested)
            {
                _productsRequested = true;
                _controller.FetchProducts(new List<ProductDefinition>
                {
                    new ProductDefinition(RemoveAdsProductId, ProductType.NonConsumable),
                }, _storeName);
            }
            if (!wasConnected) Changed?.Invoke();
        }

        void OnStoreDisconnected(string store, StoreConnectionFailureDescription failure)
        {
            Debug.LogWarning("IAP: store not connected: " + failure?.Message);
            _connected = false;
            _productsRequested = false; // fetch again after a reconnection
            if (_restoreDone != null) FinishRestore(RestoreOutcome.Failed);
            Changed?.Invoke();
        }

        void OnProductsFetched(string store, List<Product> products)
        {
            foreach (var product in products)
                if (product?.definition?.id == RemoveAdsProductId) _product = product;
            Changed?.Invoke();
            _controller.FetchPurchases(_storeName);
        }

        void OnProductsFetchFailed(string store, ProductFetchFailed failure)
        {
            Debug.LogWarning("IAP: the product could not be fetched: " + failure?.FailureReason);
            _controller.FetchPurchases(_storeName); // an earlier purchase can still be found
        }

        void OnPurchasePending(string store, PendingOrder order)
        {
            if (Contains(order))
            {
                _buying = false;
                Grant(purchasedNow: _restoreDone == null);
            }
            _controller.ConfirmPurchase(order); // confirm it, or the store refunds it after a few days
        }

        void OnPurchaseConfirmed(string store, Order order)
        {
            if (order is FailedOrder failed)
                Debug.LogWarning("IAP: confirming the purchase failed (retried at the next launch): " + failed.FailureReason + " " + failed.Details);
            else if (Contains(order))
                Grant(purchasedNow: _restoreDone == null); // normally granted already while pending
        }

        void OnPurchaseFailed(string store, FailedOrder order)
        {
            _buying = false;
            switch (order.FailureReason)
            {
                case PurchaseFailureReason.UserCancelled:
                    PurchaseFailed?.Invoke(true);
                    break;
                case PurchaseFailureReason.DuplicateTransaction:
                    // Already owned (bought earlier or on another device): the purchase list decides.
                    _checkingDuplicate = true;
                    _controller.FetchPurchases(_storeName);
                    break;
                default:
                    Debug.LogWarning("IAP: purchase failed: " + order.FailureReason + " " + order.Details);
                    PurchaseFailed?.Invoke(false);
                    break;
            }
        }

        void OnPurchaseDeferred(string store, DeferredOrder order)
        {
            // Waiting for a payment or an approval; the store reports it later, maybe at another launch.
            _buying = false;
            Debug.Log("IAP: purchase deferred, waiting for the store.");
        }

        void OnPurchasesFetched(string store, Orders orders)
        {
            bool confirmed = ContainsAny(orders.ConfirmedOrders);
            bool owned = confirmed || ContainsAny(orders.PendingOrders); // pending ones also arrive in OnPurchasePending
            if (confirmed) Grant(purchasedNow: false);

            if (_checkingDuplicate)
            {
                _checkingDuplicate = false;
                if (!owned) PurchaseFailed?.Invoke(false);
            }
            if (_restoreFetchRequested) FinishRestore(owned ? RestoreOutcome.Restored : RestoreOutcome.NothingToRestore);
        }

        void OnPurchasesFetchFailed(string store, PurchasesFetchFailureDescription failure)
        {
            Debug.LogWarning("IAP: purchases could not be fetched: " + failure?.FailureReason + " " + failure?.Message);
            if (_checkingDuplicate)
            {
                _checkingDuplicate = false;
                PurchaseFailed?.Invoke(false);
            }
            if (_restoreFetchRequested) FinishRestore(RestoreOutcome.Failed);
        }

        // ---- Helpers -------------------------------------------------------------------------------

        void Grant(bool purchasedNow)
        {
            if (_owned) return;
            _owned = true;
            RemoveAdsOwned?.Invoke(purchasedNow);
            Changed?.Invoke();
        }

        void FinishRestore(RestoreOutcome outcome)
        {
            var done = _restoreDone;
            _restoreDone = null;
            _restoreFetchRequested = false;
            done?.Invoke(outcome);
        }

        static bool ContainsAny<T>(IReadOnlyList<T> orders) where T : Order
        {
            if (orders == null) return false;
            foreach (var order in orders)
                if (Contains(order)) return true;
            return false;
        }

        static bool Contains(Order order)
        {
            var items = order?.CartOrdered?.Items();
            if (items == null) return false;
            foreach (var item in items)
                if (item?.Product?.definition?.id == RemoveAdsProductId) return true;
            return false;
        }
    }
}
