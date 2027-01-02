using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using BAIby.Application;
using BAIby.Simulation.Pets;
using BAIby.Store;
using UnityEngine.Purchasing;

// The phone's store (UnityStoreLink) under the till: what Google Play and the App Store really say, through Unity IAP, and
// what then happens to the things people own.
static class StoreLinkChecks
{
    private const string Knits = CosmeticCatalog.CozyKnits;
    private const string Feeder = ProductIds.HelperFeeder;
    private static readonly string KnitsId = StoreIds.For(Knits);
    private static readonly string FeederId = StoreIds.For(Feeder);
    private static readonly string PelletsId = StoreIds.For(ProductIds.RoyalPellets);

    public static void Run()
    {
        OpensTheRightStore();
        BuysAndFinishes();
        PartOfTheProducts();
        NoAnswer();
        LostConnection();
        Refusals();
        WaitingOnGooglePlay();
        UnfinishedComesRound();
        AppleOldMonthsAndRefunds();
        Restores();
        Bags();
        Console.WriteLine("Store link checks passed.");
    }

    private static void OpensTheRightStore()
    {
        var google = new Phone(GooglePlay.Name);
        google.Desk.Refresh();
        Ensure(google.Store.Name == GooglePlay.Name && google.Store.Connects == 1 && google.Store.PriceQuestions == 0,
            "the store is named, never the plugin's default, and connected first");
        google.Store.Connected();
        Ensure(google.Store.PriceQuestions == 1 && google.Store.Products.Count == PremiumCatalog.Items(PetCatalog.Default).Count,
            "then every product's price is asked for");
        Ensure(google.Store.Products.Single(product => product.id == FeederId).type == ProductType.Subscription &&
               google.Store.Products.Single(product => product.id == KnitsId).type == ProductType.NonConsumable &&
               google.Store.Products.Single(product => product.id == PelletsId).type == ProductType.Consumable, "plans renew, looks are kept, bags are used up");
        google.Store.Prices();
        Ensure(google.Desk.PriceOf(Knits).Text == "RM 9.90" && !google.Desk.IsConnecting && google.Store.PurchaseQuestions == 1,
            "the prices arrive, and then what the account owns is asked for");
        Ensure(new Phone(AppleAppStore.Name).Desk.PlansAddress.Contains("apple") && google.Desk.PlansAddress.Contains("play.google"),
            "each store has its own page for plans");
    }

    private static void BuysAndFinishes()
    {
        var phone = Phone.Ready(GooglePlay.Name);
        PurchaseOutcome? outcome = null;
        phone.Desk.Buy(Knits, how => outcome = how);
        Ensure(phone.Store.Sheets.SequenceEqual(new[] { KnitsId }) && outcome == null, "the payment sheet opens");
        phone.Store.Pending(KnitsId);
        Ensure(outcome == PurchaseOutcome.Bought && phone.Owned.Owns(Knits) && phone.Store.Confirmed.SequenceEqual(new[] { KnitsId }),
            "paid, handed over, and the store was told");
    }

    // The store has not approved every product yet: the plugin reports the prices it has, and then a failure for the rest.
    private static void PartOfTheProducts()
    {
        var phone = new Phone(GooglePlay.Name);
        phone.Desk.Refresh();
        phone.Store.Connected();
        phone.Store.Prices(FeederId);
        phone.Store.NoPrices();
        Ensure(phone.Desk.PriceOf(Knits) != null && phone.Desk.PriceOf(Feeder) == null, "what the store has can be bought, the rest can't");
        PurchaseOutcome? outcome = null;
        phone.Desk.Buy(Feeder, how => outcome = how);
        Ensure(outcome == PurchaseOutcome.Unavailable && phone.Store.Sheets.Count == 0, "no price, no payment sheet");
    }

    private static void NoAnswer()
    {
        var phone = new Phone(GooglePlay.Name, 1);
        phone.Desk.Refresh();
        phone.Store.Connected();
        Ensure(SpinWait.SpinUntil(() => !phone.Desk.IsConnecting, 5000), "a store that never answers is given up on");
        phone.Store.Prices();
        Ensure(phone.Desk.PriceOf(Knits) != null, "its late prices are still welcome");
    }

    private static void LostConnection()
    {
        var phone = new Phone(GooglePlay.Name);
        phone.Desk.Refresh();
        phone.Store.Disconnected();
        Ensure(!phone.Desk.IsConnecting && phone.Desk.PriceOf(Knits) == null, "no connection, no prices");
        phone.Desk.Refresh();
        phone.Store.Connected();
        phone.Store.Prices();
        phone.Store.Purchases();
        Ensure(phone.Desk.PriceOf(Knits) != null && phone.Store.Connects == 2, "opening the shop again connects again");

        phone.Owned.Grant(Feeder, EntitlementSource.Store);
        phone.Store.Disconnected();
        PurchaseOutcome? outcome = null;
        phone.Desk.Buy(Knits, how => outcome = how);
        Ensure(outcome == PurchaseOutcome.Unavailable && phone.Store.Connects == 3, "a tap without a connection says so and looks for one");
        var questions = phone.Store.PurchaseQuestions;
        phone.Desk.Refresh();
        phone.Store.Connected();
        Ensure(phone.Store.PurchaseQuestions == questions + 1, "what is owned is asked for once the connection is back");
        phone.Store.NoPurchases();
        Ensure(phone.Owned.Owns(Feeder), "a question that failed ends no plan");
        phone.Store.Purchases();
        Ensure(phone.Owned.Owns(Feeder), "nor does one that failed and looks empty, as on Google Play");
    }

    private static void Refusals()
    {
        foreach (var (id, why, expected) in new[]
                 {
                     (KnitsId, PurchaseFailureReason.UserCancelled, PurchaseOutcome.Cancelled),
                     (KnitsId, PurchaseFailureReason.PaymentDeclined, PurchaseOutcome.Failed),
                     (KnitsId, PurchaseFailureReason.StoreNotConnected, PurchaseOutcome.Unavailable),
                     ("a-purchase-token", PurchaseFailureReason.Unknown, PurchaseOutcome.Failed),
                     (null, PurchaseFailureReason.PurchasingUnavailable, PurchaseOutcome.Unavailable)
                 })
        {
            var phone = Phone.Ready(GooglePlay.Name);
            PurchaseOutcome? outcome = null;
            phone.Desk.Buy(Knits, how => outcome = how);
            phone.Store.Failed(FeederId, why);
            Ensure(outcome == null, "another product's failure isn't this one's");
            phone.Store.Failed(id, why);
            Ensure(outcome == expected && !phone.Owned.Owns(Knits), why + " gives nothing");
        }

        var owned = Phone.Ready(GooglePlay.Name);
        PurchaseOutcome? already = null;
        owned.Desk.Buy(Knits, how => already = how);
        owned.Store.Failed(KnitsId, PurchaseFailureReason.DuplicateTransaction);
        Ensure(already == null, "already owned: the account's list settles it");
        owned.Store.Purchases(new[] { new ConfirmedOrder(KnitsId) });
        Ensure(already == PurchaseOutcome.Bought && owned.Owned.Owns(Knits), "and it arrives without paying again");
    }

    private static void WaitingOnGooglePlay()
    {
        var phone = Phone.Ready(GooglePlay.Name);
        phone.Desk.Buy(Knits, how => { });
        phone.Store.Deferred(KnitsId);
        phone.Desk.Refresh();
        phone.Store.Purchases(deferred: new[] { new DeferredOrder(KnitsId) });
        Ensure(phone.Desk.IsWaiting(Knits), "a payment that still waits is listed as waiting");
        phone.Desk.Refresh();
        phone.Store.Purchases();
        Ensure(!phone.Desk.IsWaiting(Knits) && !phone.Owned.Owns(Knits), "one that was called off can be bought again");

        var restarted = Phone.Ready(GooglePlay.Name);
        restarted.Desk.Refresh();
        restarted.Store.Purchases(deferred: new[] { new DeferredOrder(KnitsId) });
        Ensure(restarted.Desk.IsWaiting(Knits), "a restart remembers the wait");
        restarted.Store.Pending(KnitsId);
        Ensure(!restarted.Desk.IsWaiting(Knits) && restarted.Owned.Owns(Knits), "and the approval arrives");
    }

    private static void UnfinishedComesRound()
    {
        var phone = Phone.Ready(GooglePlay.Name);
        phone.Desk.Refresh();
        phone.Store.Purchases(pending: new[] { new PendingOrder(KnitsId), new PendingOrder("baiby.look.from_a_newer_build") });
        Ensure(phone.Owned.Owns(Knits) && phone.Store.Confirmed.SequenceEqual(new[] { KnitsId }),
            "a purchase the last run didn't finish is handed over; a newer build's is left alone");
        phone.Desk.Refresh();
        phone.Store.Purchases(pending: new[] { new PendingOrder(KnitsId) });
        Ensure(phone.Store.Confirmed.Count == 2, "the store is told again when it didn't hear");
    }

    private static void AppleOldMonthsAndRefunds()
    {
        var phone = Phone.Ready(AppleAppStore.Name);
        phone.Store.Pending(FeederId, new SubscriptionInfo { Expired = true });
        phone.Store.Pending(FeederId, new SubscriptionInfo { Cancelled = true });
        Ensure(!phone.Owned.Owns(Feeder) && phone.Store.Confirmed.Count == 2, "a month that is over is finished, not handed over");
        phone.Store.Pending(FeederId, new SubscriptionInfo());
        phone.Store.Pending(KnitsId);
        Ensure(phone.Owned.Owns(Feeder) && phone.Owned.Owns(Knits), "a running one is");

        phone.Store.AppleStoreExtendedPurchaseService.Revoke(KnitsId);
        Ensure(phone.Owned.Owns(Knits), "a refund is looked up first");
        phone.Store.Purchases(new[] { new ConfirmedOrder(FeederId, new SubscriptionInfo()) });
        Ensure(!phone.Owned.Owns(Knits) && phone.Owned.Owns(Feeder), "a refund takes back only what was refunded");
        phone.Store.Pending(KnitsId);
        phone.Desk.Refresh();
        phone.Store.Purchases(new[] { new ConfirmedOrder(FeederId, new SubscriptionInfo()), new ConfirmedOrder(KnitsId) });
        Ensure(phone.Owned.Owns(Knits), "bought again, it stays");

        // Google Play calls a plan cancelled as soon as it won't renew. It runs until the end of the month.
        var google = Phone.Ready(GooglePlay.Name);
        google.Store.Purchases(new[] { new ConfirmedOrder(FeederId, new SubscriptionInfo { Cancelled = true }) });
        Ensure(google.Owned.Owns(Feeder), "a plan that won't renew still runs to its end");
    }

    private static void Restores()
    {
        var phone = Phone.Ready(AppleAppStore.Name);
        RestoreOutcome? restored = null;
        phone.Desk.RestorePurchases(how => restored = how);
        phone.Store.Restoring(false, "cancelled");
        Ensure(restored == RestoreOutcome.Unavailable, "a restore that was called off says so");
        phone.Desk.RestorePurchases(how => restored = how);
        phone.Store.Restoring(true, null);
        phone.Store.Purchases(new[] { new ConfirmedOrder(KnitsId) });
        Ensure(restored == RestoreOutcome.Restored && phone.Owned.Owns(Knits), "a new phone gets its purchases back");
    }

    // Bags that are used up: each payment by its own name, also two at a time.
    private static void Bags()
    {
        var phone = Phone.Ready(AppleAppStore.Name);
        var first = new PendingOrder(PelletsId) { TransactionID = "one" };
        var second = new PendingOrder(PelletsId) { TransactionID = "two" };
        phone.Store.Purchases(pending: new[] { first, second });
        Ensure(phone.Bags.SequenceEqual(new[] { "one", "two" }) && phone.Store.Confirmed.Count == 2 && !phone.Owned.Owns(ProductIds.RoyalPellets),
            "two bags are handed over and finished apart, and nothing is owned");
        phone.Store.Purchases(new[] { new ConfirmedOrder(PelletsId) });
        Ensure(phone.Bags.Count == 2 && !phone.Owned.Owns(ProductIds.RoyalPellets), "a finished bag in the list is an old one");

        phone.Full = true;
        phone.Store.Purchases(pending: new[] { new PendingOrder(PelletsId) { TransactionID = "three" } });
        Ensure(phone.Store.Confirmed.Count == 2, "a bag that couldn't be saved isn't finished");
        phone.Full = false;
        phone.Store.Purchases(pending: new[] { new PendingOrder(PelletsId) { TransactionID = "three" } });
        Ensure(phone.Bags.Last() == "three" && phone.Store.Confirmed.Count == 3, "and comes again");
    }

    private sealed class Phone
    {
        public CachedEntitlements Owned { get; } = new CachedEntitlements(new MemoryEntitlementCache(), () => new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        public StoreDesk Desk { get; }
        public StoreController Store => UnityIAPServices.Last;
        // The payments whose bags arrived, and whether the phone can't save another.
        public List<string> Bags { get; } = new List<string>();
        public bool Full;

        public Phone(string store, int patienceMilliseconds = 600000) => Desk = new StoreDesk(
            new UnityStoreLink(store, TimeSpan.FromMilliseconds(patienceMilliseconds)), Owned, StoreIds.Items(PetCatalog.Default),
            (product, payment) =>
            {
                if (!Full)
                    Bags.Add(payment);
                return !Full;
            });

        // Connected, with prices, and owning nothing.
        public static Phone Ready(string store)
        {
            var phone = new Phone(store);
            phone.Desk.Refresh();
            phone.Store.Connected();
            phone.Store.Prices();
            phone.Store.Purchases();
            return phone;
        }
    }

    private static void Ensure(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException("Store link check failed: " + description);
    }
}
