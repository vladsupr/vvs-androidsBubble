# remove-ads-purchase Specification

## Purpose

Lets the player pay once, through the platform store, to play without ads for good, and keeps that purchase across
launches, reinstalls and devices on the same store account.

## Requirements

### Requirement: One remove-ads product
The game SHALL sell one one-time (non-consumable) product, `remove_ads`, through Google Play on Android and the App Store
on iOS. Owning it SHALL remove ads (see ad-gate).

#### Scenario: Product id
- **WHEN** the game asks the store for its products
- **THEN** it asks for the non-consumable product `remove_ads`

### Requirement: Where remove ads is offered
While ads are not removed and the store has returned the product, a REMOVE ADS button with the store's localized price
SHALL be shown on the main menu and in the ad offer. Without the product (store unavailable or not yet answered) the
buttons SHALL be hidden.

#### Scenario: Price on the menu
- **WHEN** the store returns the product at US$2.99
- **THEN** the main menu shows "REMOVE ADS  $2.99"

#### Scenario: Store unavailable
- **WHEN** the store can't be reached
- **THEN** neither the main menu nor the ad offer shows REMOVE ADS

### Requirement: A completed purchase removes ads at once
When the store reports the purchase complete, ads SHALL be removed at once: the REMOVE ADS buttons disappear and
"ADS REMOVED. THANK YOU!" appears. If the purchase was made from the ad offer, the offer SHALL close and a run SHALL start.

#### Scenario: Buy from the ad offer
- **WHEN** the player buys remove ads from the ad offer
- **THEN** the thank-you message appears and a run starts

#### Scenario: Buy from the main menu
- **WHEN** the player buys remove ads from the main menu
- **THEN** the thank-you message appears, the REMOVE ADS button and the free-games line disappear, and the menu stays

### Requirement: Cancelled and failed purchases
A purchase the player cancels SHALL change nothing and show nothing. Any other failure SHALL show "PURCHASE FAILED" and
keep ads as they were.

#### Scenario: Cancel in the store sheet
- **WHEN** the player cancels the store's payment sheet
- **THEN** the screen is as before and no message appears

### Requirement: Pending purchases wait for the store
A purchase that the store reports as pending or deferred (for example a cash payment or a parent's approval) SHALL NOT
remove ads until the store reports it complete, which can happen on a later launch.

#### Scenario: Deferred purchase completes later
- **WHEN** a deferred purchase is approved while the game is closed
- **THEN** ads are removed on the next launch

### Requirement: The purchase is remembered on the device
Removed ads SHALL be saved on the device and SHALL stay removed on later launches, also without a network.

#### Scenario: Offline launch after buying
- **WHEN** a player who bought remove ads opens the game offline
- **THEN** START always starts a run and REMOVE ADS is not shown

### Requirement: Owned purchases are restored at launch
At every launch the game SHALL ask the store for the player's purchases, and if `remove_ads` is owned, ads SHALL be
removed. On Android this restores the purchase after a reinstall or on another device with no player action.

#### Scenario: Reinstall on Android
- **WHEN** a player who bought remove ads reinstalls the game and opens it online
- **THEN** ads are removed without the player doing anything

### Requirement: Restore purchases
While ads are not removed and the store is available, Settings SHALL offer RESTORE PURCHASES. It SHALL ask the store
to restore past purchases and then show "PURCHASES RESTORED" if ads are now removed, "NOTHING TO RESTORE" if not, or
"RESTORE FAILED" if the store reports an error.

#### Scenario: Restore on a new iPhone
- **WHEN** a player who bought remove ads on another iPhone taps RESTORE PURCHASES
- **THEN** "PURCHASES RESTORED" appears and ads are removed

### Requirement: Removal is never undone by a store check
Once ads are removed on a device, a later store check that does not list the purchase SHALL NOT bring the ads back,
because the store's answer can be incomplete, for example offline.

#### Scenario: Empty purchase list offline
- **WHEN** a player who removed ads launches the game and the store returns no purchases
- **THEN** ads stay removed
