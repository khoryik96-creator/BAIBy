using System;

namespace BAIby.Application
{
    public enum RestoreOutcome { UpToDate, Restored, Unavailable }

    // How a purchase ended. Waiting is a grown-up's approval elsewhere (Ask to Buy, a slow payment): nothing is owned yet,
    // and it arrives by itself. Busy means another purchase is still open. Late is paid for, but the bag couldn't be saved: the
    // store keeps it and brings it again.
    public enum PurchaseOutcome { Bought, Waiting, Cancelled, Unavailable, Failed, Busy, Late }

    // The shop seam. Only StoreDesk talks to a real store, through a link (BAIby.Store on phones); everything else sees
    // this interface. Every entry point sits behind the parental gate and opens only from Home, the Star shop, Tricks or the
    // household settings, never from a care flow.
    public interface IStoreFront
    {
        // False while no store is compiled in: nothing can be bought, and the shop says so.
        bool SellsProducts { get; }

        // True while the store is being asked for its prices.
        bool IsConnecting { get; }

        // The store's own price for a product, in the account's currency, or null while it isn't known.
        StorePrice PriceOf(string productId);

        // True while a purchase of this product waits for a grown-up's approval.
        bool IsWaiting(string productId);

        // The store's page for stopping or changing a monthly plan, or null.
        string PlansAddress { get; }

        // Prices arrived, or a purchase began or stopped waiting. What is owned is announced by IEntitlements.Changed.
        event Action Changed;

        // Asks again for prices and purchases, such as when the shop opens after a launch without a connection.
        void Refresh();

        // Opens the store's own payment sheet. done runs once, possibly later on the main thread.
        void Buy(string productId, Action<PurchaseOutcome> done);

        // Asks the store to restore earlier purchases. done runs once, possibly later on the main thread.
        void RestorePurchases(Action<RestoreOutcome> done);
    }

    // What the store charges: its own words ("RM 12.90") and the amount, for working out a saving.
    public sealed class StorePrice
    {
        public StorePrice(string text, decimal amount)
        {
            if (string.IsNullOrWhiteSpace(text))
                throw new ArgumentException("A price needs its words.", nameof(text));
            Text = text;
            Amount = amount;
        }

        public string Text { get; }
        public decimal Amount { get; }
    }

    // This build has no store: nothing is sold, and Restore Purchases succeeds without changing anything.
    public sealed class OfflineStoreFront : IStoreFront
    {
        public bool SellsProducts => false;
        public bool IsConnecting => false;
        public StorePrice PriceOf(string productId) => null;
        public bool IsWaiting(string productId) => false;
        public string PlansAddress => null;

        public event Action Changed
        {
            add { }
            remove { }
        }

        public void Refresh()
        {
        }

        public void Buy(string productId, Action<PurchaseOutcome> done)
        {
            if (done == null)
                throw new ArgumentNullException(nameof(done));

            done(PurchaseOutcome.Unavailable);
        }

        public void RestorePurchases(Action<RestoreOutcome> done)
        {
            if (done == null)
                throw new ArgumentNullException(nameof(done));

            done(RestoreOutcome.UpToDate);
        }
    }

    // A developer toggle for products, compiled only into Web, Editor and Development builds. Nothing is
    // bought: a playtest grant and its removal go through the same cache as a store grant and a refund.
    public interface IPlaytestUnlocks
    {
        bool Owns(string productId);
        void Set(string productId, bool owned);

        // True while any playtest grant is cached, which shows the "Playtest unlocks" badge.
        bool HasGrants { get; }

        // Developer mode: every product granted and every earned breed open. Saved on this device only.
        bool DeveloperMode { get; }

        // Turns developer mode on (granting products) or off (removing them, so the game returns to what is
        // really owned). products is every product the build knows; see DeveloperUnlocks.Products.
        void SetDeveloperMode(bool on, System.Collections.Generic.IReadOnlyList<string> products);
    }
}
