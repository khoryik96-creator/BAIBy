using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BAIby.Application;
using UnityEngine.Purchasing;

namespace BAIby.Store
{
    // Google Play and the App Store, through Unity IAP (com.unity.purchasing, docs/store-release.md). It passes on what the
    // store says and decides nothing: the rules are StoreDesk's. What it has to know about the plugin:
    //  - the store is always named. Left to itself, an Android build without the plugin's settings file sells from a pretend
    //    store that takes no money;
    //  - the plugin's own retries go on for ever, so asking for prices has a limit here;
    //  - Google Play: a question about purchases that failed comes back as an answer without purchases. StoreDesk therefore
    //    never ends a plan on one answer;
    //  - Unity Gaming Services are never started, which is what keeps the plugin from sending anything to Unity.
    public sealed class UnityStoreLink : IStoreLink
    {
        private const int Attempts = 3;

        private readonly string storeName;
        private readonly TimeSpan patience;
        // By product and payment: two bags can be open at the same time.
        private readonly Dictionary<(string StoreId, string Payment), PendingOrder> unfinished = new Dictionary<(string, string), PendingOrder>();
        private readonly HashSet<string> waiting = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> refunded = new HashSet<string>(StringComparer.Ordinal);
        private List<ProductDefinition> products;
        private IStoreEvents listener;
        private StoreController store;
        private SynchronizationContext main;
        private bool connected;
        // Which question about prices is still open, 0 for none, and how many were asked.
        private int asking;
        private int asked;
        private bool wantsPurchases;

        public UnityStoreLink(string storeName, TimeSpan patience)
        {
            this.storeName = storeName ?? throw new ArgumentNullException(nameof(storeName));
            this.patience = patience;
        }

        public static UnityStoreLink ForThisPhone()
        {
#if UNITY_IOS
            const string name = AppleAppStore.Name;
#else
            const string name = GooglePlay.Name;
#endif
            return new UnityStoreLink(name, TimeSpan.FromSeconds(20));
        }

        private bool IsApple => storeName == AppleAppStore.Name;

        public string PlansAddress => IsApple
            ? "https://apps.apple.com/account/subscriptions"
            : "https://play.google.com/store/account/subscriptions";

        public void Open(IReadOnlyList<StoreItem> items, IStoreEvents listener)
        {
            this.listener = listener ?? throw new ArgumentNullException(nameof(listener));
            products = items.Select(item => new ProductDefinition(item.StoreId, item.StoreId,
                item.IsMonthly ? ProductType.Subscription : item.IsUsedUp ? ProductType.Consumable : ProductType.NonConsumable)).ToList();
            asking = ++asked;
            GiveUpLater(asking);
            if (store == null)
                Listen();
            if (connected)
                AskForPrices();
            else
                store.Connect();
        }

        public void Fetch()
        {
            if (connected)
            {
                store.FetchPurchases();
                return;
            }

            wantsPurchases = true;
            store.Connect();
        }

        public void Buy(string storeId)
        {
            if (connected)
            {
                store.PurchaseProduct(storeId);
                return;
            }

            // The connection was lost since the prices came. The next tap finds it again.
            store.Connect();
            listener.OnRefused(storeId, StoreRefusal.Unavailable);
        }

        public void Finish(string storeId, string payment)
        {
            // Should the store not hear this, the purchase is still unfinished in the next answer and comes round again.
            if (unfinished.TryGetValue((storeId, payment), out var order))
            {
                unfinished.Remove((storeId, payment));
                store.ConfirmPurchase(order);
            }
        }

        public void Restore()
        {
            if (!connected)
            {
                Fetch();
                return;
            }

            // When it works, the plugin asks for the purchases itself.
            store.RestoreTransactions((worked, error) => OnMain(() =>
            {
                if (!worked)
                    listener.OnPurchases(null, null);
            }));
        }

        private void Listen()
        {
            main = SynchronizationContext.Current;
            store = UnityIAPServices.StoreController(storeName);
            store.OnStoreConnected += () => OnMain(Connected);
            store.OnStoreDisconnected += why => OnMain(Disconnected);
            store.OnProductsFetched += found => OnMain(() => Prices(found));
            store.OnProductsFetchFailed += why => OnMain(() => Answer(null));
            store.OnPurchasesFetched += orders => OnMain(() => Purchases(orders));
            store.OnPurchasesFetchFailed += why => OnMain(() => listener.OnPurchases(null, null));
            store.OnPurchasePending += order => OnMain(() => Paid(order));
            store.OnPurchaseConfirmed += order => { };
            store.OnPurchaseDeferred += order => OnMain(() => Waits(IdOf(order)));
            store.OnPurchaseFailed += order => OnMain(() => Refused(order));
            var apple = store.AppleStoreExtendedPurchaseService;
            if (apple != null)
                apple.OnEntitlementRevoked += storeId => OnMain(() => Refunded(storeId));
        }

        private void Connected()
        {
            connected = true;
            if (asking > 0)
                AskForPrices();
            if (!wantsPurchases)
                return;
            wantsPurchases = false;
            store.FetchPurchases();
        }

        private void Disconnected()
        {
            connected = false;
            Answer(null);
            if (!wantsPurchases)
                return;
            wantsPurchases = false;
            listener.OnPurchases(null, null);
        }

        private void AskForPrices() => store.FetchProducts(products, new MaximumNumberOfAttemptsRetryPolicy(Attempts));

        private void Prices(List<Product> found)
        {
            var prices = new Dictionary<string, StorePrice>(StringComparer.Ordinal);
            foreach (var product in found)
                if (!string.IsNullOrWhiteSpace(product.metadata?.localizedPriceString))
                    prices[product.definition.storeSpecificId] =
                        new StorePrice(product.metadata.localizedPriceString, product.metadata.localizedPrice);
            Answer(prices.Count > 0 ? prices : null);
        }

        // One answer for each question. Prices are welcome even after that, but another "no" would only be noise: the plugin
        // also reports the products a store doesn't have, after the prices of the rest.
        private void Answer(IReadOnlyDictionary<string, StorePrice> prices)
        {
            if (prices == null && asking == 0)
                return;
            asking = 0;
            listener.OnPrices(prices);
        }

        private async void GiveUpLater(int question)
        {
            await Task.Delay(patience);
            if (asking == question)
                Answer(null);
        }

        private void Purchases(Orders orders)
        {
            var owned = new HashSet<string>(StringComparer.Ordinal);
            foreach (var order in orders.ConfirmedOrders)
                if (!IsOver(order))
                    owned.Add(IdOf(order));
            foreach (var order in orders.PendingOrders)
            {
                if (!IsOver(order))
                    owned.Add(IdOf(order));
                Paid(order);
            }

            var stillWaiting = new HashSet<string>(orders.DeferredOrders.Select(IdOf), StringComparer.Ordinal);
            foreach (var storeId in stillWaiting)
                Waits(storeId);
            // Google Play lists what still waits, so a payment that is gone from the list was called off. Apple says nothing.
            if (!IsApple)
                foreach (var storeId in waiting.Where(id => !stillWaiting.Contains(id) && !owned.Contains(id)).ToList())
                {
                    waiting.Remove(storeId);
                    listener.OnRefused(storeId, StoreRefusal.Cancelled);
                }

            waiting.ExceptWith(owned);
            refunded.ExceptWith(owned);
            listener.OnPurchases(owned, refunded.ToList());
        }

        private void Paid(PendingOrder order)
        {
            // Apple keeps old months of a plan until they are finished. They were paid for, but they are over.
            if (IsOver(order))
            {
                store.ConfirmPurchase(order);
                return;
            }

            var storeId = IdOf(order);
            if (storeId == null)
                return;
            var payment = order.Info?.TransactionID;
            unfinished[(storeId, payment)] = order;
            waiting.Remove(storeId);
            refunded.Remove(storeId);
            listener.OnPaid(storeId, payment);
        }

        private void Waits(string storeId)
        {
            if (waiting.Add(storeId))
                listener.OnWaiting(storeId);
        }

        private void Refused(FailedOrder order)
        {
            var why = order.FailureReason;
            if (why == PurchaseFailureReason.StoreNotConnected)
                connected = false;
            // The plugin sometimes names a purchase token or nothing at all. Then it is about the open payment sheet.
            var storeId = IdOf(order);
            if (storeId == null || !storeId.StartsWith(StoreIds.Prefix, StringComparison.Ordinal))
                storeId = null;
            else
                waiting.Remove(storeId);
            listener.OnRefused(storeId, why == PurchaseFailureReason.UserCancelled ? StoreRefusal.Cancelled
                : why == PurchaseFailureReason.DuplicateTransaction ? StoreRefusal.AlreadyOwned
                : why == PurchaseFailureReason.StoreNotConnected || why == PurchaseFailureReason.PurchasingUnavailable ||
                  why == PurchaseFailureReason.ProductUnavailable ? StoreRefusal.Unavailable
                : StoreRefusal.Other);
        }

        private void Refunded(string storeId)
        {
            refunded.Add(storeId);
            Fetch();
        }

        private bool IsOver(Order order)
        {
            // Google Play lists only what runs, and its "cancelled" means a plan that runs until the end of the month.
            var plan = IsApple ? order.Info?.PurchasedProductInfo?.FirstOrDefault()?.subscriptionInfo : null;
            return plan != null && (plan.IsExpired() == Result.True || plan.IsCancelled() == Result.True);
        }

        private static string IdOf(Order order) => order.CartOrdered?.Items()?.FirstOrDefault()?.Product?.definition?.storeSpecificId;

        private void OnMain(Action act)
        {
            if (main == null || SynchronizationContext.Current == main)
                act();
            else
                main.Post(_ => act(), null);
        }
    }
}
