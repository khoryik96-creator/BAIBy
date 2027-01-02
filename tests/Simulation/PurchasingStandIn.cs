using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

// The part of Unity IAP 5.3 that BAIby.Store uses, so UnityStoreLink runs in these checks without Unity or a store. Only
// shapes: the real plugin is compiled with the game. StoreController does nothing by itself; a check raises its events.
namespace UnityEngine.Purchasing
{
    public enum ProductType { Consumable, NonConsumable, Subscription, Unknown }
    public enum Result { True, False, Unsupported }

    public enum PurchaseFailureReason
    {
        PurchasingUnavailable, ExistingPurchasePending, ProductUnavailable, SignatureInvalid, UserCancelled, PaymentDeclined,
        DuplicateTransaction, ValidationFailure, StoreNotConnected, PurchaseMissing, Unknown
    }

    public static class GooglePlay { public const string Name = "GooglePlay"; }
    public static class AppleAppStore { public const string Name = "AppleAppStore"; }

    public sealed class ProductDefinition
    {
        public ProductDefinition(string id, string storeSpecificId, ProductType type)
        {
            this.id = id;
            this.storeSpecificId = storeSpecificId;
            this.type = type;
        }

        public string id { get; }
        public string storeSpecificId { get; }
        public ProductType type { get; }
    }

    public sealed class ProductMetadata
    {
        public string localizedPriceString { get; set; }
        public decimal localizedPrice { get; set; }
    }

    public sealed class Product
    {
        public ProductDefinition definition { get; set; }
        public ProductMetadata metadata { get; set; }
    }

    public sealed class CartItem { public Product Product { get; set; } }

    public interface ICart { IReadOnlyList<CartItem> Items(); }

    public sealed class SubscriptionInfo
    {
        public bool Expired, Cancelled;
        public Result IsExpired() => Expired ? Result.True : Result.False;
        public Result IsCancelled() => Cancelled ? Result.True : Result.False;
    }

    public interface IPurchasedProductInfo { SubscriptionInfo subscriptionInfo { get; } }

    public interface IOrderInfo { List<IPurchasedProductInfo> PurchasedProductInfo { get; } string TransactionID { get; } }

    public class Order : ICart, IOrderInfo, IPurchasedProductInfo
    {
        private readonly string id;

        public Order(string id, SubscriptionInfo plan = null)
        {
            this.id = id;
            subscriptionInfo = plan;
        }

        public SubscriptionInfo subscriptionInfo { get; }
        public string TransactionID { get; set; }
        public ICart CartOrdered => this;
        public IOrderInfo Info => this;
        public List<IPurchasedProductInfo> PurchasedProductInfo => new List<IPurchasedProductInfo> { this };

        public IReadOnlyList<CartItem> Items() => id == null ? new CartItem[0]
            : new[] { new CartItem { Product = new Product { definition = new ProductDefinition(id, id, ProductType.Unknown) } } };
    }

    public sealed class PendingOrder : Order { public PendingOrder(string id, SubscriptionInfo plan = null) : base(id, plan) { } }
    public sealed class ConfirmedOrder : Order { public ConfirmedOrder(string id, SubscriptionInfo plan = null) : base(id, plan) { } }
    public sealed class DeferredOrder : Order { public DeferredOrder(string id) : base(id) { } }

    public sealed class FailedOrder : Order
    {
        public FailedOrder(string id, PurchaseFailureReason why) : base(id) => FailureReason = why;
        public PurchaseFailureReason FailureReason { get; }
    }

    public sealed class Orders
    {
        public List<ConfirmedOrder> ConfirmedOrders { get; } = new List<ConfirmedOrder>();
        public List<PendingOrder> PendingOrders { get; } = new List<PendingOrder>();
        public List<DeferredOrder> DeferredOrders { get; } = new List<DeferredOrder>();
    }

    public sealed class MaximumNumberOfAttemptsRetryPolicy { public MaximumNumberOfAttemptsRetryPolicy(int attempts) { } }

    public sealed class AppleExtension
    {
        public event Action<string> OnEntitlementRevoked;
        public void Revoke(string id) => OnEntitlementRevoked?.Invoke(id);
    }

    public static class UnityIAPServices
    {
        public static StoreController Last { get; private set; }
        public static StoreController StoreController(string name) => Last = new StoreController(name);
    }

    public sealed class StoreController
    {
        public StoreController(string name)
        {
            Name = name;
            AppleStoreExtendedPurchaseService = name == AppleAppStore.Name ? new AppleExtension() : null;
        }

        public string Name { get; }
        public AppleExtension AppleStoreExtendedPurchaseService { get; }
        public int Connects, PriceQuestions, PurchaseQuestions;
        public List<ProductDefinition> Products;
        public readonly List<string> Sheets = new List<string>();
        public readonly List<string> Confirmed = new List<string>();
        public Action<bool, string> Restoring;

        public event Action OnStoreConnected;
        public event Action<string> OnStoreDisconnected;
        public event Action<List<Product>> OnProductsFetched;
        public event Action<string> OnProductsFetchFailed;
        public event Action<Orders> OnPurchasesFetched;
        public event Action<string> OnPurchasesFetchFailed;
        public event Action<PendingOrder> OnPurchasePending;
        public event Action<Order> OnPurchaseConfirmed;
        public event Action<DeferredOrder> OnPurchaseDeferred;
        public event Action<FailedOrder> OnPurchaseFailed;

        public Task Connect()
        {
            Connects++;
            return Task.CompletedTask;
        }

        public void FetchProducts(List<ProductDefinition> products, MaximumNumberOfAttemptsRetryPolicy retries)
        {
            PriceQuestions++;
            Products = products;
        }

        public void FetchPurchases() => PurchaseQuestions++;
        public void PurchaseProduct(string id) => Sheets.Add(id);
        public void RestoreTransactions(Action<bool, string> done) => Restoring = done;

        public void ConfirmPurchase(PendingOrder order)
        {
            Confirmed.Add(order.Items()[0].Product.definition.id);
            OnPurchaseConfirmed?.Invoke(order);
        }

        public void Connected() => OnStoreConnected();
        public void Disconnected() => OnStoreDisconnected("offline");
        public void NoPrices() => OnProductsFetchFailed("offline");
        public void NoPurchases() => OnPurchasesFetchFailed("offline");
        public void Pending(string id, SubscriptionInfo plan = null) => OnPurchasePending(new PendingOrder(id, plan));
        public void Deferred(string id) => OnPurchaseDeferred(new DeferredOrder(id));
        public void Failed(string id, PurchaseFailureReason why) => OnPurchaseFailed(new FailedOrder(id, why));

        public void Prices(params string[] without) => OnProductsFetched(Products.Where(product => !without.Contains(product.id)).Select(
            product => new Product { definition = product, metadata = new ProductMetadata { localizedPriceString = "RM 9.90", localizedPrice = 9.90m } })
            .ToList());

        public void Purchases(IEnumerable<ConfirmedOrder> owned = null, IEnumerable<PendingOrder> pending = null, IEnumerable<DeferredOrder> deferred = null)
        {
            var orders = new Orders();
            orders.ConfirmedOrders.AddRange(owned ?? new ConfirmedOrder[0]);
            orders.PendingOrders.AddRange(pending ?? new PendingOrder[0]);
            orders.DeferredOrders.AddRange(deferred ?? new DeferredOrder[0]);
            OnPurchasesFetched(orders);
        }
    }
}
