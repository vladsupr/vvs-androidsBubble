using System;

namespace Game.Runtime.Platform
{
    public enum RestoreOutcome
    {
        /// <summary>The store listed the remove-ads purchase: ads are removed.</summary>
        Restored,
        /// <summary>The store answered, without the purchase.</summary>
        NothingToRestore,
        Failed,
    }

    /// <summary>
    /// The one-time "remove ads" purchase through the platform store. Game code depends on this interface only, and
    /// <see cref="PurchasesFactory"/> picks the implementation. Ownership is only ever granted, never taken back.
    /// Every callback runs on the main thread.
    /// </summary>
    public interface IPurchases
    {
        /// <summary>Connects to the store, fetches the product and the player's purchases. Call once, at launch.</summary>
        void Initialize();

        /// <summary>The store is connected (RESTORE PURCHASES can be offered).</summary>
        bool StoreAvailable { get; }

        /// <summary>The store returned the remove-ads product and it can be bought.</summary>
        bool RemoveAdsAvailable { get; }

        /// <summary>The store's localized price, such as "$2.99"; null until the product arrives.</summary>
        string RemoveAdsPrice { get; }

        /// <summary>Starts the purchase. The result arrives as <see cref="RemoveAdsOwned"/> or <see cref="PurchaseFailed"/>.</summary>
        void BuyRemoveAds();

        /// <summary>Asks the store to restore past purchases. <paramref name="done"/> runs once, after any <see cref="RemoveAdsOwned"/>.</summary>
        void Restore(Action<RestoreOutcome> done);

        /// <summary>
        /// The player owns remove ads. The flag is true for a purchase that just completed (thank the player) and false
        /// when an earlier purchase was found (at launch or by a restore).
        /// </summary>
        event Action<bool> RemoveAdsOwned;

        /// <summary>A purchase failed; the flag is true when the player cancelled it (show nothing).</summary>
        event Action<bool> PurchaseFailed;

        /// <summary>Raised when the store connection, the product or its price may have changed.</summary>
        event Action Changed;
    }

    /// <summary>Platforms without a store: nothing to buy, nothing to restore.</summary>
    public sealed class NullPurchases : IPurchases
    {
        public bool StoreAvailable => false;
        public bool RemoveAdsAvailable => false;
        public string RemoveAdsPrice => null;
        public void Initialize() { }
        public void BuyRemoveAds() { }
        public void Restore(Action<RestoreOutcome> done) => done?.Invoke(RestoreOutcome.Failed);

        // Never raised: nothing can be bought here.
        public event Action<bool> RemoveAdsOwned { add { } remove { } }
        public event Action<bool> PurchaseFailed { add { } remove { } }
        public event Action Changed { add { } remove { } }
    }

    public static class PurchasesFactory
    {
        public static IPurchases Create()
        {
#if UNITY_EDITOR || UNITY_ANDROID || UNITY_IOS
            return new UnityIapPurchases(); // the Editor uses Unity IAP's fake store
#else
            return new NullPurchases();
#endif
        }
    }
}
