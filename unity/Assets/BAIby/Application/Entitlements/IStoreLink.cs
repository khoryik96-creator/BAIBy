using System;
using System.Collections.Generic;
using BAIby.Simulation.Pets;

namespace BAIby.Application
{
    // One product as the platform store knows it.
    public sealed class StoreItem
    {
        public StoreItem(string productId, bool isMonthly, int cents, bool isUsedUp = false)
        {
            ProductId = productId ?? throw new ArgumentNullException(nameof(productId));
            StoreId = StoreIds.For(productId);
            IsMonthly = isMonthly;
            Cents = cents;
            IsUsedUp = isUsedUp;
        }

        public string ProductId { get; }
        public string StoreId { get; }
        // A plan the store renews every month, or something bought once and kept.
        public bool IsMonthly { get; }
        // A bag that is used up and can be bought again. It is never owned.
        public bool IsUsedUp { get; }
        // The planned US price. Only the practice store charges by it; a real store has prices of its own.
        public int Cents { get; }
    }

    // A product's ID in Google Play and the App Store, "baiby.look.cozy_knits" for look.cozy-knits. Google Play allows only
    // lower-case letters, digits, dots and underscores, and neither store lets an ID be changed or used again, so this rule
    // is fixed once a product is on sale. The game's own IDs, in saves and code, stay as they are.
    public static class StoreIds
    {
        public const string Prefix = "baiby.";

        public static string For(string productId)
        {
            if (!ProductIds.IsWellFormed(productId))
                throw new ArgumentException("A product ID is not well formed.", nameof(productId));
            return Prefix + productId.Replace('-', '_');
        }

        // Everything on the shop's shelves, as the store sells it. Retired products are not among them.
        public static IReadOnlyList<StoreItem> Items(PetCatalog catalog)
        {
            var items = new List<StoreItem>();
            foreach (var offer in PremiumCatalog.Items(catalog))
                items.Add(new StoreItem(offer.ProductId, offer.Billing == ShopBilling.Monthly, offer.Cents, offer.IsUsedUp));
            return items.AsReadOnly();
        }
    }

    public enum StoreRefusal { Cancelled, AlreadyOwned, Unavailable, Other }

    // The platform's store: Unity IAP on phones (BAIby.Store), a practice one in test builds. It holds no rules: it passes
    // on what the store says, by store ID and on the main thread, and StoreDesk decides what that means.
    public interface IStoreLink
    {
        // The store's page for stopping or changing a monthly plan, or null.
        string PlansAddress { get; }

        // Connects and asks for prices. Answers with IStoreEvents.OnPrices, and may be asked again after a failure.
        void Open(IReadOnlyList<StoreItem> items, IStoreEvents listener);

        // Asks what this account owns. Answers with OnPurchases.
        void Fetch();

        // Opens the payment sheet. Answers with OnPaid, OnWaiting or OnRefused.
        void Buy(string storeId);

        // Tells the store a paid purchase was handed over. Without it Google Play gives the money back after three days.
        // payment is the name OnPaid gave it.
        void Finish(string storeId, string payment);

        // Brings back earlier purchases, which may ask for the account's password. Answers with OnPurchases.
        void Restore();
    }

    public interface IStoreEvents
    {
        // The prices by store ID, or null when the store couldn't be reached.
        void OnPrices(IReadOnlyDictionary<string, StorePrice> prices);

        // Everything the account owns now (a plan only while it runs) and what was refunded, or owned as null when the store
        // couldn't answer.
        void OnPurchases(IReadOnlyCollection<string> owned, IReadOnlyCollection<string> refunded);

        // Paid for and not handed over yet: a purchase just made, one approved later, or one the last run never finished.
        // payment is the store's own name for this payment, the same each time it is told, or null when it gives none.
        void OnPaid(string storeId, string payment);

        void OnWaiting(string storeId);

        // storeId is null when the store didn't say which purchase it refused.
        void OnRefused(string storeId, StoreRefusal why);
    }
}
