using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

// The till (StoreDesk) against a pretend store: buying, cancelling, waiting for a grown-up, no connection, restoring,
// refunds, and monthly plans that end. Real money goes through these rules, so each promise in StoreDesk has a check.
static class StoreChecks
{
    private const string Knits = CosmeticCatalog.CozyKnits;
    private const string Feeder = ProductIds.HelperFeeder;
    private static readonly DateTimeOffset Start = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public static void Run()
    {
        StoreIdsFitBothStores();
        BuyOnce();
        NothingWithoutPaying();
        WaitForAGrownUp();
        PaidButNeverFinished();
        AlreadyOwnedThere();
        NoConnection();
        RestoreOnANewPhone();
        RefundsAndPlansThatEnd();
        ABrokenStore();
        Savings();
        BagsThatAreUsedUp();
        Console.WriteLine("Store checks passed.");
    }

    private static void StoreIdsFitBothStores()
    {
        var items = StoreIds.Items(PetCatalog.Default);
        Ensure(items.Count == PremiumCatalog.Items(PetCatalog.Default).Count, "every product on a shelf is sold");
        Ensure(items.Select(item => item.StoreId).Distinct().Count() == items.Count, "no two products share a store ID");
        foreach (var item in items)
            // Google Play: starts with a letter or digit, then lower-case letters, digits, dots and underscores; plans up to 40.
            Ensure(Regex.IsMatch(item.StoreId, "^[a-z0-9][a-z0-9._]{0,39}$"), item.StoreId + " is an ID both stores take");
        // These can never change once a product is on sale.
        Ensure(StoreIds.For(Knits) == "baiby.look.cozy_knits" && StoreIds.For(Feeder) == "baiby.helper.feeder" &&
               StoreIds.For(CosmeticCatalog.CatBandanasBows) == "baiby.petwear.cat.bandanas_bows", "the store IDs are stable");
        Ensure(items.Where(item => item.IsMonthly).All(item => item.ProductId.StartsWith("helper.")) &&
               items.Count(item => item.IsMonthly) == 5, "the helpers and their set are the plans");

        // The list the owner copies into both stores.
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder != null && !File.Exists(Path.Combine(folder.FullName, "docs", "store-release.md")))
            folder = folder.Parent;
        var listed = Regex.Matches(File.ReadAllText(Path.Combine(folder.FullName, "docs", "store-release.md")),
            @"^\| `(baiby\.[^`]+)` \| .+ \| (once|plan, 1 month|bag) \| \$([0-9.]+) \|$", RegexOptions.Multiline)
            .Select(row => row.Groups[1].Value + row.Groups[2].Value + row.Groups[3].Value).OrderBy(row => row, StringComparer.Ordinal);
        Ensure(listed.SequenceEqual(items.Select(item => item.StoreId + (item.IsMonthly ? "plan, 1 month" : item.IsUsedUp ? "bag" : "once") +
            (item.Cents / 100m).ToString("0.00", CultureInfo.InvariantCulture)).OrderBy(row => row, StringComparer.Ordinal)),
            "docs/store-release.md lists every product with its kind and price");
    }

    private static void BuyOnce()
    {
        var shop = new Shop();
        Ensure(shop.Desk.PriceOf(Knits) == null, "no price before the store answers");
        Ensure(shop.Buy(Knits) == PurchaseOutcome.Unavailable && shop.Link.Sheets == 0, "nothing is sold without the store's price");
        shop.Desk.Refresh();
        Ensure(shop.Desk.PriceOf(Knits).Text == "RM 9.90", "the store's own price is shown");

        PurchaseOutcome? outcome = null;
        shop.Desk.Buy(Knits, how => outcome = how);
        Ensure(outcome == null && !shop.Owned.Owns(Knits) && shop.Link.Sheets == 1, "nothing is owned while the payment sheet is open");
        Ensure(shop.Buy(Feeder) == PurchaseOutcome.Busy && shop.Link.Sheets == 1, "one payment sheet at a time");
        shop.Link.Pay(Knits);
        Ensure(outcome == PurchaseOutcome.Bought && shop.Owned.Owns(Knits), "paid for, so it is owned");
        Ensure(shop.Link.Finished.SequenceEqual(new[] { StoreIds.For(Knits) }) && shop.Link.OwnedWhenFinished,
            "it was handed over before the store was told");
        Ensure(shop.Buy(Knits) == PurchaseOutcome.Bought && shop.Link.Sheets == 1, "nobody pays twice");
        Ensure(shop.Reopened().Owned.Owns(Knits), "it is still owned after a restart, without any store");
    }

    private static void NothingWithoutPaying()
    {
        foreach (var (why, expected) in new[]
                 {
                     (StoreRefusal.Cancelled, PurchaseOutcome.Cancelled), (StoreRefusal.Unavailable, PurchaseOutcome.Unavailable),
                     (StoreRefusal.Other, PurchaseOutcome.Failed)
                 })
        {
            var shop = new Shop(true);
            PurchaseOutcome? outcome = null;
            shop.Desk.Buy(Knits, how => outcome = how);
            shop.Listener.OnRefused(why == StoreRefusal.Other ? null : StoreIds.For(Knits), why);
            Ensure(outcome == expected && !shop.Owned.Owns(Knits), why + " gives nothing");
            shop.Desk.Buy(Knits, how => outcome = how);
            shop.Link.Pay(Knits);
            Ensure(outcome == PurchaseOutcome.Bought, "it can be tried again after " + why);
        }
    }

    // Ask to Buy, or a payment made in a shop.
    private static void WaitForAGrownUp()
    {
        var shop = new Shop(true);
        PurchaseOutcome? outcome = null;
        var told = 0;
        shop.Desk.Changed += () => told++;
        shop.Desk.Buy(Knits, how => outcome = how);
        shop.Listener.OnWaiting(StoreIds.For(Knits));
        Ensure(outcome == PurchaseOutcome.Waiting && shop.Desk.IsWaiting(Knits) && !shop.Owned.Owns(Knits) && told == 1,
            "a purchase that waits owns nothing yet");
        Ensure(shop.Buy(Knits) == PurchaseOutcome.Waiting && shop.Link.Sheets == 1, "it isn't asked for twice");
        shop.Link.Pay(Knits);
        Ensure(shop.Owned.Owns(Knits) && !shop.Desk.IsWaiting(Knits) && told == 2, "the approval arrives by itself");

        var refused = new Shop(true);
        refused.Desk.Buy(Knits, how => { });
        refused.Listener.OnWaiting(StoreIds.For(Knits));
        refused.Listener.OnRefused(StoreIds.For(Knits), StoreRefusal.Other);
        Ensure(!refused.Desk.IsWaiting(Knits) && !refused.Owned.Owns(Knits), "a grown-up's no ends the wait");

        var approvedAway = new Shop(true);
        approvedAway.Desk.Buy(Feeder, how => { });
        approvedAway.Listener.OnWaiting(StoreIds.For(Feeder));
        approvedAway.Link.Account.Add(StoreIds.For(Feeder));
        approvedAway.Desk.Refresh();
        Ensure(approvedAway.Owned.Owns(Feeder) && !approvedAway.Desk.IsWaiting(Feeder), "an approval found in the account's list counts too");
    }

    // The app stopped between paying and handing over: the store brings the purchase back at the next launch.
    private static void PaidButNeverFinished()
    {
        var shop = new Shop();
        shop.Desk.Refresh();
        shop.Listener.OnPaid(StoreIds.For(Knits), "a payment");
        Ensure(shop.Owned.Owns(Knits) && shop.Link.Finished.Count == 1, "an unfinished purchase is handed over at launch");
        shop.Listener.OnPaid(StoreIds.For(Knits), "a payment");
        Ensure(shop.Owned.Grants.Count == 1, "handing it over twice changes nothing");
        shop.Listener.OnPaid("baiby.look.from_a_newer_build", "a payment");
        Ensure(shop.Link.Finished.Count == 2 && shop.Owned.Grants.Count == 1, "a newer build's product waits for that build");
    }

    private static void AlreadyOwnedThere()
    {
        var shop = new Shop(true);
        shop.Link.Account.Add(StoreIds.For(Knits));
        PurchaseOutcome? outcome = null;
        shop.Desk.Buy(Knits, how => outcome = how);
        shop.Listener.OnRefused(StoreIds.For(Knits), StoreRefusal.AlreadyOwned);
        Ensure(outcome == PurchaseOutcome.Bought && shop.Owned.Owns(Knits), "bought on another phone: it arrives without paying again");
    }

    private static void NoConnection()
    {
        var shop = new Shop();
        shop.Owned.Grant(Knits, EntitlementSource.Store);
        shop.Owned.Grant(Feeder, EntitlementSource.Store);
        shop.Link.Online = false;
        shop.Desk.Refresh();
        Ensure(shop.Owned.Owns(Knits) && shop.Owned.Owns(Feeder), "without a connection everything owned stays, plans too");
        Ensure(shop.Desk.PriceOf(CosmeticCatalog.GardenParty) == null && shop.Buy(CosmeticCatalog.GardenParty) == PurchaseOutcome.Unavailable,
            "and nothing can be bought");
        RestoreOutcome? restored = null;
        shop.Desk.RestorePurchases(how => restored = how);
        Ensure(restored == RestoreOutcome.Unavailable, "restoring says the store couldn't be reached");
        shop.Link.Online = true;
        shop.Link.Account.Add(StoreIds.For(Knits));
        shop.Link.Account.Add(StoreIds.For(Feeder));
        shop.Desk.Refresh();
        Ensure(shop.Desk.PriceOf(Knits) != null && shop.Owned.Owns(Feeder), "opening the shop again asks the store again");
    }

    private static void RestoreOnANewPhone()
    {
        var shop = new Shop();
        shop.Link.Account.Add(StoreIds.For(Knits));
        shop.Link.Account.Add("baiby.look.from_a_newer_build");
        RestoreOutcome? restored = null;
        shop.Desk.RestorePurchases(how => restored = how);
        Ensure(restored == RestoreOutcome.Restored && shop.Owned.Owns(Knits), "an earlier purchase comes back");
        shop.Desk.RestorePurchases(how => restored = how);
        Ensure(restored == RestoreOutcome.UpToDate, "and a second time there is nothing new");
    }

    private static void RefundsAndPlansThatEnd()
    {
        var shop = new Shop(true);
        shop.Desk.Buy(Knits, how => { });
        shop.Link.Pay(Knits);
        shop.Desk.Buy(Feeder, how => { });
        shop.Link.Pay(Feeder);
        // An empty answer: the plan has stopped, or the question failed. Nobody can tell yet.
        shop.Link.Account.Clear();
        shop.Desk.Refresh();
        var hours = shop.Reopened(23);
        hours.Desk.Refresh();
        Ensure(shop.Owned.Owns(Feeder) && hours.Owned.Owns(Feeder), "a plan doesn't end because answers lack it for a few hours");
        hours.Link.Account.Add(StoreIds.For(Feeder));
        hours.Desk.Refresh();
        hours.Link.Account.Clear();
        var glitch = hours.Reopened(200);
        glitch.Desk.Refresh();
        Ensure(glitch.Owned.Owns(Feeder), "once listed again, one bad answer days later doesn't end it either");
        var later = glitch.Reopened(224);
        Ensure(later.Owned.Owns(Feeder), "without an answer a plan keeps running");
        later.Desk.Refresh();
        Ensure(!later.Owned.Owns(Feeder), "a plan the store hasn't listed for a day has ended");
        Ensure(later.Owned.Owns(Knits), "something bought once isn't lost because an answer lacks it");
        later.Desk.Buy(Feeder, how => { });
        later.Link.Pay(Feeder);
        later.Link.Refunded.Add(StoreIds.For(Feeder));
        later.Link.Account.Clear();
        later.Desk.Refresh();
        Ensure(!later.Owned.Owns(Feeder), "a refunded plan ends at once");
        later.Link.Refunded.Add(StoreIds.For(Knits));
        later.Desk.Refresh();
        Ensure(!later.Owned.Owns(Knits), "a refund takes it back");

        // Test unlocks are not the store's to end.
        var test = new Shop();
        test.Owned.Grant(Feeder, EntitlementSource.Playtest);
        test.Desk.Refresh();
        var testLater = test.Reopened(48);
        testLater.Desk.Refresh();
        Ensure(testLater.Owned.Owns(Feeder), "a test unlock stays");

        // A damaged cache: whether anything is owned is unknown, and an empty answer may be a failed one.
        var damaged = new Shop(false, new MemoryEntitlementCache { Primary = "<not a cache", Backup = null });
        damaged.Desk.Refresh();
        Ensure(damaged.Owned.OwnershipUnknown, "an empty answer doesn't settle what a damaged cache left unknown");
        damaged.Link.Account.Add(StoreIds.For(Knits));
        damaged.Desk.Refresh();
        Ensure(!damaged.Owned.OwnershipUnknown && damaged.Owned.Owns(Knits), "an answer with purchases does");
    }

    private static void ABrokenStore()
    {
        var shop = new Shop();
        shop.Link.Throws = true;
        shop.Desk.Refresh();
        shop.Desk.Refresh();
        RestoreOutcome? restored = null;
        shop.Desk.RestorePurchases(how => restored = how);
        Ensure(restored == RestoreOutcome.Unavailable, "a store that throws can't be reached, and the game goes on");
        shop.Link.Throws = false;
        shop.Desk.Refresh();
        shop.Link.Throws = true;
        Ensure(shop.Buy(Knits) == PurchaseOutcome.Unavailable, "a payment sheet that won't open sells nothing");
        shop.Link.Throws = false;
        PurchaseOutcome? outcome = null;
        shop.Desk.Buy(Knits, how => outcome = how);
        shop.Link.Pay(Knits);
        Ensure(outcome == PurchaseOutcome.Bought, "and it can be tried again");
    }

    // Royal pellets, from the payment sheet to the bowl: every payment brings its bag once, whatever happens in between.
    private static void BagsThatAreUsedUp()
    {
        const string Pellets = ProductIds.RoyalPellets;
        var now = Start;
        var saves = new MemoryHouseholdStore();
        HouseholdSession Home() => new HouseholdSession(new BabySimulation(TimeSpan.FromDays(3), TimeSpan.FromHours(4), TimeSpan.FromDays(7),
            TimeSpan.FromDays(12)), new PetSimulation(), saves, () => now, new FakeEntitlements());
        var home = Home();
        var pip = home.AdoptPet("Pip", PetAppearance.Default(PetCatalog.Default, PetBreed.DomesticShorthair)).Slot;
        var shop = new Shop(true, null, 0, (product, payment) => home.ReceiveBag(product, payment));

        PurchaseOutcome? outcome = null;
        shop.Desk.Buy(Pellets, how => outcome = how);
        Ensure(outcome == null && home.BowlsOf(PetFood.Royal) == 0, "nothing arrives while the payment sheet is open");
        shop.Link.Pay(Pellets, "first");
        Ensure(outcome == PurchaseOutcome.Bought && home.BowlsOf(PetFood.Royal) == 30 && !shop.Owned.Owns(Pellets) && shop.Link.Finished.Count == 1,
            "a bag arrives, and is used up rather than owned");
        shop.Listener.OnPaid(StoreIds.For(Pellets), "first");
        Ensure(home.BowlsOf(PetFood.Royal) == 30 && shop.Link.Finished.Count == 2, "a payment told twice brings one bag, and is finished again");
        home = Home();
        shop.Listener.OnPaid(StoreIds.For(Pellets), "first");
        Ensure(home.BowlsOf(PetFood.Royal) == 30, "also after a restart");
        shop.Desk.Buy(Pellets, how => outcome = how);
        shop.Link.Pay(Pellets, "second");
        Ensure(shop.Link.Sheets == 2 && home.BowlsOf(PetFood.Royal) == 60, "it can be bought again and again");

        // The phone is full: the store keeps the bag and brings it at the next launch.
        saves.FailManifestWrites = true;
        shop.Desk.Buy(Pellets, how => outcome = how);
        var finished = shop.Link.Finished.Count;
        shop.Link.Pay(Pellets, "third");
        Ensure(outcome == PurchaseOutcome.Late && home.BowlsOf(PetFood.Royal) == 60 && shop.Link.Finished.Count == finished, "a bag that can't be saved stays with the store");
        saves.FailManifestWrites = false;
        shop.Listener.OnPaid(StoreIds.For(Pellets), "third");
        Ensure(home.BowlsOf(PetFood.Royal) == 90 && shop.Link.Finished.Count == finished + 1, "and comes later");

        // A grown-up's approval, the account's own list, and Restore.
        shop.Desk.Buy(Pellets, how => outcome = how);
        shop.Listener.OnWaiting(StoreIds.For(Pellets));
        Ensure(outcome == PurchaseOutcome.Waiting && shop.Desk.IsWaiting(Pellets) && home.BowlsOf(PetFood.Royal) == 90, "a bag can wait for a grown-up");
        shop.Link.Pay(Pellets, "fourth");
        Ensure(!shop.Desk.IsWaiting(Pellets) && home.BowlsOf(PetFood.Royal) == 120, "and arrives by itself");
        RestoreOutcome? restored = null;
        shop.Desk.RestorePurchases(how => restored = how);
        Ensure(restored == RestoreOutcome.UpToDate && home.BowlsOf(PetFood.Royal) == 120 && !shop.Owned.Owns(Pellets), "a bag in the account's list is never owned or restored");

        // In the bowl: one bowl for a meal it eats, none for one it is too full for.
        Ensure(home.FeedPet(pip, PetFood.Royal).Result == FeedResult.Fed && home.BowlsOf(PetFood.Royal) == 119 && home.CrownOf(pip).Crown.Points == 10, "a meal takes a bowl");
        home.FeedPet(pip, PetFood.Royal);
        home.FeedPet(pip, PetFood.Royal);
        var left = home.BowlsOf(PetFood.Royal);
        Ensure(home.FeedPet(pip, PetFood.Royal).Outcome.Cue == PetCue.TooFull && home.BowlsOf(PetFood.Royal) == left, "a full pet takes none");
        Ensure(Home().BowlsOf(PetFood.Royal) == left, "what is left is saved");
        Ensure(!home.ReceiveBag(CosmeticCatalog.CozyKnits, "x") && home.BowlsOf(PetFood.Royal) == left, "only pellets come in bags");

        // A new phone, before any pet lives there: a payment that was never finished still finds its place.
        saves = new MemoryHouseholdStore();
        home = Home();
        Ensure(home.ReceiveBag(Pellets, "fifth") && Home().BowlsOf(PetFood.Royal) == 30 && Home().ReceiveBag(Pellets, "fifth") && Home().BowlsOf(PetFood.Royal) == 30, "an empty home keeps its bag");

        var pantry = Pantry.Empty;
        for (var i = 0; i < 100; i++)
            pantry = pantry.WithBag(PetFood.Royal, Pantry.Receipt("payment " + i));
        Ensure(pantry.Royal == 3000 && pantry.Receipts.Count == 40 && pantry.Has(Pantry.Receipt("payment 99")) && pantry.Receipts.All(mark => mark.Length == 16),
            "the latest payments are remembered, in little room");
        Ensure(Pantry.Empty.Served(PetFood.Royal).Royal == 0 && Pantry.Receipt("") == null && !pantry.Has(null), "never below nothing");
    }

    private static void Savings()
    {
        var catalog = PetCatalog.Default;
        var set = PremiumCatalog.Find(catalog, ProductIds.HelperSet);
        StorePrice Ringgit(string product) => new StorePrice("RM", product == ProductIds.HelperSet ? 24.90m : 12.90m);
        Ensure(PremiumCatalog.SavingTag(set, catalog, Ringgit) == "Save 35%", "a saving is worked out from the store's prices");
        Ensure(PremiumCatalog.SavingTag(set, catalog, product => new StorePrice("RM", 10m * (product == ProductIds.HelperSet ? 3 : 1))) == null,
            "no saving, no tag");
        Ensure(PremiumCatalog.SavingTag(set, catalog, product => null) == null, "no prices, no promise");
        var rabbits = PremiumCatalog.Shelf(catalog, ShopShelf.Pets, Species.Rabbit)[0];
        Ensure(PremiumCatalog.Parts(rabbits, catalog).Count == rabbits.Breeds.Count, "a pack is made of its breeds");
        Ensure(PremiumCatalog.SavingTag(PremiumCatalog.Find(catalog, CosmeticCatalog.Founder), catalog, Ringgit) == "Supporter",
            "other tags stay");

        // Taking the set while single plans run would pay for them twice.
        var single = new FakeEntitlements(ProductIds.HelperFeeder, ProductIds.HelperRest);
        Ensure(PremiumCatalog.PlansPaidTwice(single, set, catalog).Select(plan => plan.ProductId).SequenceEqual(new[] { ProductIds.HelperFeeder }),
            "the set names the single plans it replaces");
        Ensure(PremiumCatalog.PlansPaidTwice(single, rabbits, catalog).Count == 0, "only plans are paid again and again");
    }

    // A household's shop: the till, what is owned, and the pretend store.
    private sealed class Shop
    {
        private readonly MemoryEntitlementCache cache;
        public CachedEntitlements Owned { get; }
        public PretendStore Link { get; } = new PretendStore();
        public StoreDesk Desk { get; }
        public IStoreEvents Listener => Desk;

        public Shop(bool open = false, MemoryEntitlementCache cache = null, double hours = 0, Func<string, string, bool> handOver = null)
        {
            this.cache = cache ?? new MemoryEntitlementCache();
            Owned = new CachedEntitlements(this.cache, () => Start.AddHours(hours), true);
            Desk = new StoreDesk(Link, Owned, StoreIds.Items(PetCatalog.Default), handOver);
            Link.Owned = Owned;
            if (open)
                Desk.Refresh();
        }

        // The next launch, some hours after the first.
        public Shop Reopened(double hours = 0) => new Shop(false, cache, hours);

        // For answers that come at once.
        public PurchaseOutcome? Buy(string product)
        {
            PurchaseOutcome? outcome = null;
            Desk.Buy(product, how => outcome = how);
            return outcome;
        }
    }

    private sealed class PretendStore : IStoreLink
    {
        private IStoreEvents listener;
        private IReadOnlyList<StoreItem> items;

        public bool Online = true;
        public bool Throws;
        public CachedEntitlements Owned;
        public readonly HashSet<string> Account = new HashSet<string>();
        public readonly HashSet<string> Refunded = new HashSet<string>();
        public readonly List<string> Finished = new List<string>();
        public int Sheets;
        public bool OwnedWhenFinished = true;

        public string PlansAddress => null;

        public void Open(IReadOnlyList<StoreItem> items, IStoreEvents listener)
        {
            this.items = items;
            this.listener = listener;
            Check();
            listener.OnPrices(Online ? items.ToDictionary(item => item.StoreId, item => new StorePrice("RM 9.90", 9.90m)) : null);
        }

        public void Fetch()
        {
            Check();
            listener.OnPurchases(Online ? Account.ToArray() : null, Refunded.ToArray());
        }

        public void Buy(string storeId)
        {
            Check();
            Sheets++;
        }

        public void Pay(string product, string payment = "a payment")
        {
            Account.Add(StoreIds.For(product));
            listener.OnPaid(StoreIds.For(product), payment);
        }

        public void Finish(string storeId, string payment)
        {
            OwnedWhenFinished &= items.First(item => item.StoreId == storeId).IsUsedUp || Owned.Owns(items.First(item => item.StoreId == storeId).ProductId);
            Finished.Add(storeId);
        }

        public void Restore()
        {
            if (listener == null)
                throw new InvalidOperationException("Not open yet.");
            Fetch();
        }

        private void Check()
        {
            if (Throws)
                throw new InvalidOperationException("The store broke.");
        }
    }

    private static void Ensure(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException("Store check failed: " + description);
    }
}
