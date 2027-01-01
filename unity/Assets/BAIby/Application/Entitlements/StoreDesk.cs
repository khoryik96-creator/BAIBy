using System;
using System.Collections.Generic;
using BAIby.Simulation.Pets;

namespace BAIby.Application
{
    // The shop's till (docs/monetization.md). It turns what a store says into grants and keeps these promises:
    //  - nothing is owned until it is paid for, and a paid purchase is handed over before the store is told so;
    //  - a purchase finished on another day, by a grown-up's approval or after a crash, still arrives;
    //  - a bag that is used up goes to the household once for each payment (handOver), and is never owned or restored;
    //  - something bought once is taken back only when the store says it was refunded, never because an answer lacks it;
    //  - a monthly plan ends when the store's answers have not listed it for a day; without an answer it keeps running. One
    //    answer is not enough: Google Play's plugin passes a failed question on as an answer without any purchases.
    // It knows no platform: BAIby.Store links it to Unity IAP, and the checks to a pretend store.
    public sealed class StoreDesk : IStoreFront, IStoreEvents
    {
        public static readonly TimeSpan PlanGrace = TimeSpan.FromDays(1);

        private readonly IStoreLink link;
        private readonly CachedEntitlements entitlements;
        private readonly IReadOnlyList<StoreItem> items;
        private readonly Func<string, string, bool> handOver;
        private readonly Dictionary<string, StoreItem> byStoreId = new Dictionary<string, StoreItem>(StringComparer.Ordinal);
        private readonly Dictionary<string, StoreItem> byProduct = new Dictionary<string, StoreItem>(StringComparer.Ordinal);
        private readonly Dictionary<string, StorePrice> prices = new Dictionary<string, StorePrice>(StringComparer.Ordinal);
        private readonly HashSet<string> waiting = new HashSet<string>(StringComparer.Ordinal);
        private bool opening;
        // The purchase on the payment sheet, and who is told how it ended.
        private string buying;
        private Action<PurchaseOutcome> bought;
        // The store says the account already owns what is being bought: the next list of purchases settles it.
        private bool settling;
        private Action<RestoreOutcome> restored;
        private HashSet<string> ownedBeforeRestore;

        // handOver puts a paid bag (product, the store's name for the payment) in the household, and says whether it is there.
        public StoreDesk(IStoreLink link, CachedEntitlements entitlements, IReadOnlyList<StoreItem> items, Func<string, string, bool> handOver = null)
        {
            this.handOver = handOver ?? ((product, payment) => false);
            this.link = link ?? throw new ArgumentNullException(nameof(link));
            this.entitlements = entitlements ?? throw new ArgumentNullException(nameof(entitlements));
            this.items = items ?? throw new ArgumentNullException(nameof(items));
            foreach (var item in items)
            {
                byStoreId.Add(item.StoreId, item);
                byProduct.Add(item.ProductId, item);
            }
        }

        public event Action Changed;

        public bool SellsProducts => true;
        public bool IsConnecting => opening;
        public string PlansAddress => link.PlansAddress;
        public StorePrice PriceOf(string productId) => productId != null && prices.TryGetValue(productId, out var price) ? price : null;
        public bool IsWaiting(string productId) => productId != null && waiting.Contains(productId);

        // At launch, and whenever the shop opens. The first answer brings the prices, and then what the account owns.
        public void Refresh()
        {
            if (opening)
                return;
            if (prices.Count > 0)
            {
                Try(link.Fetch, () => { });
                return;
            }

            opening = true;
            Try(() => link.Open(items, this), () => OnPrices(null));
        }

        public void Buy(string productId, Action<PurchaseOutcome> done)
        {
            if (done == null)
                throw new ArgumentNullException(nameof(done));
            if (buying != null)
            {
                done(PurchaseOutcome.Busy);
                return;
            }

            if (entitlements.Owns(productId))
            {
                done(PurchaseOutcome.Bought);
                return;
            }

            if (IsWaiting(productId))
            {
                done(PurchaseOutcome.Waiting);
                return;
            }

            // Nothing is sold without the store's own price on the button.
            if (PriceOf(productId) == null || !byProduct.TryGetValue(productId, out var item))
            {
                done(PurchaseOutcome.Unavailable);
                return;
            }

            buying = productId;
            bought = done;
            settling = false;
            Try(() => link.Buy(item.StoreId), () => EndPurchase(PurchaseOutcome.Unavailable));
        }

        public void RestorePurchases(Action<RestoreOutcome> done)
        {
            if (done == null)
                throw new ArgumentNullException(nameof(done));

            // Tapped again while the first is still going: the new one is told instead.
            restored = done;
            ownedBeforeRestore = ownedBeforeRestore ?? new HashSet<string>(entitlements.Owned, StringComparer.Ordinal);
            if (prices.Count == 0)
            {
                // Not connected yet: OnPrices goes on from here.
                Refresh();
                return;
            }

            Try(link.Restore, () => EndRestore(false));
        }

        void IStoreEvents.OnPrices(IReadOnlyDictionary<string, StorePrice> found) => OnPrices(found);

        private void OnPrices(IReadOnlyDictionary<string, StorePrice> found)
        {
            opening = false;
            if (found != null)
            {
                foreach (var pair in found)
                    if (pair.Value != null && byStoreId.TryGetValue(pair.Key, out var item))
                        prices[item.ProductId] = pair.Value;
            }

            Changed?.Invoke();
            if (restored != null)
            {
                if (found == null)
                    EndRestore(false);
                else
                    Try(link.Restore, () => EndRestore(false));
            }
            else if (found != null)
            {
                Try(link.Fetch, () => { });
            }
        }

        void IStoreEvents.OnPurchases(IReadOnlyCollection<string> owned, IReadOnlyCollection<string> refunded)
        {
            if (owned != null)
                Apply(owned, refunded ?? Array.Empty<string>());
            if (settling)
                EndPurchase(entitlements.Owns(buying) ? PurchaseOutcome.Bought : PurchaseOutcome.Failed);
            if (restored != null)
                EndRestore(owned != null);
        }

        void IStoreEvents.OnPaid(string storeId, string payment)
        {
            // Something only a newer build sells is left for that build to hand over.
            if (storeId == null || !byStoreId.TryGetValue(storeId, out var item))
                return;

            var wasWaiting = waiting.Remove(item.ProductId);
            var handed = true;
            if (item.IsUsedUp)
                Try(() => handed = handOver(item.ProductId, payment), () => handed = false);
            else
                entitlements.Grant(item.ProductId, EntitlementSource.Store);
            // Without this the store brings it again at the next launch.
            if (handed)
                Try(() => link.Finish(storeId, payment), () => { });
            if (buying == item.ProductId)
                EndPurchase(handed ? PurchaseOutcome.Bought : PurchaseOutcome.Late);
            if (wasWaiting)
                Changed?.Invoke();
        }

        void IStoreEvents.OnWaiting(string storeId)
        {
            if (storeId == null || !byStoreId.TryGetValue(storeId, out var item) || entitlements.Owns(item.ProductId))
                return;

            waiting.Add(item.ProductId);
            if (buying == item.ProductId)
                EndPurchase(PurchaseOutcome.Waiting);
            Changed?.Invoke();
        }

        void IStoreEvents.OnRefused(string storeId, StoreRefusal why)
        {
            StoreItem item = null;
            if (storeId != null && !byStoreId.TryGetValue(storeId, out item))
                return;

            // A grown-up said no, or the approval ran out.
            var wasWaiting = item != null && waiting.Remove(item.ProductId);
            if (buying != null && (item == null || item.ProductId == buying))
            {
                if (why == StoreRefusal.AlreadyOwned)
                {
                    settling = true;
                    Try(link.Fetch, () => EndPurchase(PurchaseOutcome.Failed));
                }
                else
                {
                    EndPurchase(why == StoreRefusal.Cancelled ? PurchaseOutcome.Cancelled
                        : why == StoreRefusal.Unavailable ? PurchaseOutcome.Unavailable : PurchaseOutcome.Failed);
                }
            }

            if (wasWaiting)
                Changed?.Invoke();
        }

        private void Apply(IReadOnlyCollection<string> owned, IReadOnlyCollection<string> refunded)
        {
            // An empty answer may be a failed one, so it can't settle what a damaged cache left unknown either.
            if (owned.Count == 0 && refunded.Count == 0 && entitlements.OwnershipUnknown)
                return;

            var mine = Products(owned);
            var gone = Products(refunded);
            foreach (var item in items)
                if (item.IsMonthly && !mine.Contains(item.ProductId) && !gone.Contains(item.ProductId) &&
                    entitlements.IsMissing(item.ProductId, PlanGrace))
                    gone.Add(item.ProductId);

            var arrived = false;
            foreach (var product in mine)
                arrived |= waiting.Remove(product);
            entitlements.Apply(StoreAnswer.Confirmed(mine, gone));
            if (arrived)
                Changed?.Invoke();
        }

        // What can be owned: a bag in the account's list is one that OnPaid hands over.
        private List<string> Products(IEnumerable<string> storeIds)
        {
            var products = new List<string>();
            foreach (var storeId in storeIds)
                if (storeId != null && byStoreId.TryGetValue(storeId, out var item) && !item.IsUsedUp && !products.Contains(item.ProductId))
                    products.Add(item.ProductId);
            return products;
        }

        private void EndPurchase(PurchaseOutcome outcome)
        {
            var done = bought;
            buying = null;
            bought = null;
            settling = false;
            done?.Invoke(outcome);
        }

        private void EndRestore(bool answered)
        {
            var done = restored;
            var before = ownedBeforeRestore;
            restored = null;
            ownedBeforeRestore = null;
            var found = false;
            foreach (var product in entitlements.Owned)
                found |= before != null && !before.Contains(product);
            done?.Invoke(found ? RestoreOutcome.Restored : answered ? RestoreOutcome.UpToDate : RestoreOutcome.Unavailable);
        }

        // A store that throws is a store that can't be reached: the game goes on, and nothing owned changes.
        private static void Try(Action call, Action failed)
        {
            try
            {
                call();
            }
            catch (Exception)
            {
                failed();
            }
        }
    }
}
