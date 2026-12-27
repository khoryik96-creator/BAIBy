using System;
using System.Collections.Generic;
using System.Linq;

namespace BAIby.Simulation.Pets
{
    // Pet Wish (docs/gacha.md): the gacha for cats and dogs. Wish breeds are ranked Rare, Exotic or Super premium and come
    // only from draws; Basic breeds stay free to adopt and earned breeds come from play. A household shortlists five for a
    // welcome draw (one pet), then pulls with stars or a free daily wish. Every 10th pull is at least Exotic, a Super premium's
    // chance climbs from the 45th pull without one and the 60th is one. Duplicates unlock a breed's next coat every five,
    // then turn into Paw sparkles that buy any Wish pet or skin.
    //
    // Plain C#: every draw comes from the household's seed and its pull count (no clock, no Unity), so the same save
    // always draws the same next result, however often it is reloaded.
    public enum WishTier
    {
        Basic = 0,
        Rare = 1,
        Exotic = 2,
        SuperPremium = 3,
    }

    public static class PetWish
    {
        // Chances in basis points (out of 10 000).
        public const int Scale = 10000;
        public const int SuperChance = 300;
        public const int ExoticChance = 1700;
        public const int SoftPityFrom = 45;
        public const int SoftPityStep = 600;
        public const int HardPity = 60;
        public const int ExoticEvery = 10;

        // The welcome draw from the shortlist: the Super premium, the Exotic, and the three Rares sharing the rest.
        public const int WelcomeSuper = 500;
        public const int WelcomeExotic = 1500;

        public const int StarsPerPull = 50;
        public const int StarsPerTenPulls = 450;
        public const int CopiesPerSkin = 5;
        public const int SparklesPerSpare = 10;

        // Free daily wish: one a day, kept for up to this many days if missed.
        public const int FreeWishBank = 3;

        // The shortlist: 1 Super premium, 1 Exotic and 3 Rare cats or dogs.
        public const int ShortlistSize = 5;

        // The tier of a breed, or null for one that is neither Basic nor a Wish breed (earned breeds, other species).
        public static WishTier? TierOf(PetBreed breed)
        {
            switch (breed)
            {
                case PetBreed.DomesticShorthair:
                case PetBreed.MixedBreed:
                    return WishTier.Basic;
                case PetBreed.BritishShorthair:
                case PetBreed.RussianBlue:
                case PetBreed.Ragdoll:
                case PetBreed.Dachshund:
                case PetBreed.Poodle:
                case PetBreed.Pomeranian:
                case PetBreed.Dalmatian:
                    return WishTier.Rare;
                case PetBreed.MaineCoon:
                case PetBreed.Sphynx:
                case PetBreed.Husky:
                case PetBreed.BorderCollie:
                case PetBreed.Samoyed:
                    return WishTier.Exotic;
                case PetBreed.Bengal:
                case PetBreed.Corgi:
                case PetBreed.Persian:
                case PetBreed.NorwegianForestCat:
                case PetBreed.FrenchBulldog:
                case PetBreed.ShihTzu:
                case PetBreed.Pekingese:
                    return WishTier.SuperPremium;
                default:
                    return null;
            }
        }

        public static bool IsWish(PetBreed breed) => TierOf(breed) is WishTier tier && tier != WishTier.Basic;

        // The breeds a draw can give: the shipped Wish cats and dogs, in catalog order.
        public static IReadOnlyList<BreedDefinition> Pool(PetCatalog catalog)
        {
            if (catalog == null)
                throw new ArgumentNullException(nameof(catalog));
            return catalog.AllBreeds
                .Where(b => (b.Species == Species.Cat || b.Species == Species.Dog) && b.AvailableNow && IsWish(b.Breed))
                .ToList();
        }

        // Why a shortlist can't be used, or null when it can.
        public static string ShortlistProblem(PetCatalog catalog, IReadOnlyList<PetBreed> shortlist)
        {
            if (shortlist == null || shortlist.Count != ShortlistSize)
                return "Pick five pets.";
            if (shortlist.Distinct().Count() != ShortlistSize)
                return "Pick five different pets.";
            var pool = new HashSet<PetBreed>(Pool(catalog).Select(b => b.Breed));
            if (shortlist.Any(b => !pool.Contains(b)))
                return "Only Wish pets can go on the shortlist.";
            int Count(WishTier tier) => shortlist.Count(b => TierOf(b) == tier);
            if (Count(WishTier.SuperPremium) != 1 || Count(WishTier.Exotic) != 1 || Count(WishTier.Rare) != 3)
                return "Pick 1 Super premium, 1 Exotic and 3 Rare pets.";
            return null;
        }

        // The welcome draw: one pet from the shortlist. The other four become the Wish list. Throws for a bad shortlist
        // or a household that has had its welcome.
        public static (WishRecord Record, PetBreed Breed) Welcome(WishRecord record, PetCatalog catalog, IReadOnlyList<PetBreed> shortlist)
        {
            if (record == null)
                throw new ArgumentNullException(nameof(record));
            if (record.WelcomeDone)
                throw new InvalidOperationException("The welcome draw has been made.");
            var problem = ShortlistProblem(catalog, shortlist);
            if (problem != null)
                throw new ArgumentException(problem, nameof(shortlist));

            var rares = shortlist.Where(b => TierOf(b) == WishTier.Rare).ToList();
            var roll = (int)(Mix(record.Seed, -1) % Scale);
            PetBreed won;
            if (roll < WelcomeSuper)
                won = shortlist.Single(b => TierOf(b) == WishTier.SuperPremium);
            else if (roll < WelcomeSuper + WelcomeExotic)
                won = shortlist.Single(b => TierOf(b) == WishTier.Exotic);
            else
                won = rares[Math.Min(rares.Count - 1, (roll - WelcomeSuper - WelcomeExotic) * rares.Count / (Scale - WelcomeSuper - WelcomeExotic))];

            var next = record.With(copies: record.WithCopy(won), wishList: shortlist.Where(b => b != won).ToArray(), welcomeDone: true);
            return (next, won);
        }

        // The chance of a Super premium on the next pull, after `since` pulls without one.
        public static int SuperChanceAfter(int since)
        {
            var n = since + 1;
            if (n >= HardPity)
                return Scale;
            return Math.Min(Scale, SuperChance + Math.Max(0, n - SoftPityFrom + 1) * SoftPityStep);
        }

        // How many pulls at most until a Super premium, and until at least an Exotic.
        public static int SuperWithin(WishRecord record) => HardPity - record.SinceSuper;
        public static int ExoticWithin(WishRecord record) => ExoticEvery - record.SinceExotic;

        // One pull. The caller has taken its stars or ticket; this draws, counts the copy and moves the pity counters.
        public static (WishRecord Record, WishResult Result) Pull(WishRecord record, PetCatalog catalog)
        {
            if (record == null)
                throw new ArgumentNullException(nameof(record));
            var pool = Pool(catalog);
            if (pool.Count == 0)
                throw new InvalidOperationException("There are no Wish pets to draw.");

            var tierRoll = (int)(Mix(record.Seed, (int)(record.Pulls * 2 % int.MaxValue)) % Scale);
            var pickRoll = Mix(record.Seed, (int)((record.Pulls * 2 + 1) % int.MaxValue));
            var superChance = SuperChanceAfter(record.SinceSuper);
            var exoticGuaranteed = record.SinceExotic + 1 >= ExoticEvery;
            WishTier tier;
            if (tierRoll < superChance)
                tier = WishTier.SuperPremium;
            else if (exoticGuaranteed || tierRoll < superChance + ExoticChance)
                tier = WishTier.Exotic;
            else
                tier = WishTier.Rare;

            // A tier with nothing shipped in it gives the next tier down (or up, for the Rares).
            var inTier = pool.Where(b => TierOf(b.Breed) == tier).ToList();
            foreach (var fallback in new[] { WishTier.Exotic, WishTier.Rare, WishTier.SuperPremium })
            {
                if (inTier.Count > 0)
                    break;
                tier = fallback;
                inTier = pool.Where(b => TierOf(b.Breed) == tier).ToList();
            }

            var breed = PickInTier(inTier, record.WishList, pickRoll);
            var (found, result) = Copy(record, breed, tier);
            return (found.With(
                pulls: record.Pulls + 1,
                sinceSuper: tier == WishTier.SuperPremium ? 0 : record.SinceSuper + 1,
                sinceExotic: tier >= WishTier.Exotic ? 0 : record.SinceExotic + 1), result);
        }

        // One more copy of a Wish pet that came some other way (the garden gate). It counts like one from a wish, and leaves the
        // guarantees where they are.
        public static (WishRecord Record, WishResult Result) Found(WishRecord record, PetCatalog catalog, PetBreed breed)
        {
            if (record == null)
                throw new ArgumentNullException(nameof(record));
            if (!IsWish(breed))
                throw new ArgumentException($"{breed} is not a Wish pet.", nameof(breed));
            return Copy(record, catalog.Get(breed), TierOf(breed).Value);
        }

        // A copy of a breed: the first brings it home, some unlock a coat, and a spare is sparkles.
        private static (WishRecord Record, WishResult Result) Copy(WishRecord record, BreedDefinition breed, WishTier tier)
        {
            var before = record.CopiesOf(breed.Breed);
            var skinsBefore = SkinsUnlocked(before, breed.Coats.Count);
            var skinsAfter = SkinsUnlocked(before + 1, breed.Coats.Count);
            PetCoat? newSkin = skinsAfter > skinsBefore && before > 0 ? breed.Coats[skinsAfter - 1] : (PetCoat?)null;
            var sparkles = before > 0 && skinsBefore >= Math.Max(1, breed.Coats.Count) ? SparklesPerSpare : 0;
            return (record.With(copies: record.WithCopy(breed.Breed), sparkles: record.Sparkles + sparkles),
                new WishResult(breed.Breed, tier, before == 0, newSkin, sparkles));
        }

        // Free wishes waiting on this day (PetCareDays.DayNumber): none before the welcome, one when none was ever used,
        // otherwise one more each day since the last, up to FreeWishBank.
        public static int FreeWishes(WishRecord record, long day)
        {
            if (record == null || !record.WelcomeDone)
                return 0;
            if (record.FreeDay <= 0)
                return 1;
            var waited = Math.Max(0L, day - record.FreeDay);
            return (int)Math.Min(FreeWishBank, record.FreeBank + waited);
        }

        // One pull with a free wish; null when none is waiting.
        public static (WishRecord Record, WishResult Result)? PullFree(WishRecord record, PetCatalog catalog, long day)
        {
            var waiting = FreeWishes(record, day);
            if (waiting <= 0)
                return null;
            var (next, result) = Pull(record, catalog);
            return (next.With(freeDay: Math.Max(1L, day), freeBank: waiting - 1), result);
        }

        // Ten pulls in a row, as one result list.
        public static (WishRecord Record, IReadOnlyList<WishResult> Results) PullTen(WishRecord record, PetCatalog catalog)
        {
            var results = new List<WishResult>(10);
            for (var i = 0; i < 10; i++)
            {
                var (next, result) = Pull(record, catalog);
                record = next;
                results.Add(result);
            }

            return (record, results);
        }

        // Within a tier: half the chance to its Wish-listed breeds and half to the rest, or equal shares when only one
        // group has any.
        private static BreedDefinition PickInTier(IReadOnlyList<BreedDefinition> inTier, IReadOnlyCollection<PetBreed> wishList,
            ulong roll)
        {
            var wished = inTier.Where(b => wishList.Contains(b.Breed)).ToList();
            var others = inTier.Where(b => !wishList.Contains(b.Breed)).ToList();
            var r = roll % Scale;
            if (wished.Count == 0 || others.Count == 0)
                return inTier[(int)(r * (ulong)inTier.Count / Scale)];
            const ulong half = Scale / 2;
            return r < half
                ? wished[(int)(r * (ulong)wished.Count / half)]
                : others[(int)((r - half) * (ulong)others.Count / half)];
        }

        // How many of a breed's coats a household has, from its copies: the first copy brings the basic coat and every
        // CopiesPerSkin more the next.
        public static int SkinsUnlocked(int copies, int coats)
        {
            if (copies <= 0 || coats <= 0)
                return 0;
            return Math.Min(coats, 1 + (copies - 1) / CopiesPerSkin);
        }

        // The coats a household can dress a Wish pet in (the basic coat first), or none when it doesn't have the pet.
        public static IReadOnlyList<PetCoat> Skins(WishRecord record, BreedDefinition breed) =>
            breed.Coats.Take(SkinsUnlocked(record.CopiesOf(breed.Breed), breed.Coats.Count)).ToList();

        // The copies still needed for the breed's next coat, or 0 when every coat is unlocked or the pet is not owned.
        public static int CopiesToNextSkin(WishRecord record, BreedDefinition breed)
        {
            var copies = record.CopiesOf(breed.Breed);
            if (copies == 0 || SkinsUnlocked(copies, breed.Coats.Count) >= breed.Coats.Count)
                return 0;
            return CopiesPerSkin - (copies - 1) % CopiesPerSkin;
        }

        // Paw sparkle prices: a pet of a tier, or the next coat of an owned one.
        public static int SparklesForPet(WishTier tier) =>
            tier == WishTier.SuperPremium ? 600 : tier == WishTier.Exotic ? 250 : 100;

        public static int SparklesForSkin(WishTier tier) => SparklesForPet(tier) / 2;

        // What sparkles buy of a breed and for how many: the pet itself when it isn't owned (no coat named), otherwise its next
        // coat. Null when every coat is owned, or it isn't a Wish breed.
        public static (int Price, PetCoat? Coat)? Offer(WishRecord record, BreedDefinition breed)
        {
            if (!(TierOf(breed.Breed) is WishTier tier))
                return null;
            var copies = record.CopiesOf(breed.Breed);
            if (copies == 0)
                return (SparklesForPet(tier), null);
            var skins = SkinsUnlocked(copies, breed.Coats.Count);
            return skins >= breed.Coats.Count ? ((int, PetCoat?)?)null : (SparklesForSkin(tier), breed.Coats[skins]);
        }

        // Buys that with sparkles. Null when it can't (nothing to buy, or too few sparkles); otherwise the new record and what
        // it bought. A coat leaves the repeats already found counting toward the one after it.
        public static (WishRecord Record, WishResult Result)? Exchange(WishRecord record, PetCatalog catalog, PetBreed breed)
        {
            if (record == null)
                throw new ArgumentNullException(nameof(record));
            var definition = Pool(catalog).FirstOrDefault(b => b.Breed == breed);
            if (definition == null || !(Offer(record, definition) is (int price, var coat)) || record.Sparkles < price)
                return null;
            var copies = new SortedDictionary<PetBreed, int>(record.Copies.ToDictionary(p => p.Key, p => p.Value))
            {
                [breed] = coat.HasValue ? record.CopiesOf(breed) + CopiesPerSkin : 1,
            };
            return (record.With(copies: copies, sparkles: record.Sparkles - price),
                new WishResult(breed, TierOf(breed).Value, !coat.HasValue, coat, -price));
        }

        private static ulong Mix(ulong seed, int salt)
        {
            var x = seed * 0x9E3779B97F4A7C15UL + (ulong)(uint)salt * 0xBF58476D1CE4E5B9UL;
            x ^= x >> 31;
            x *= 0x94D049BB133111EBUL;
            x ^= x >> 29;
            x *= 0xD6E8FEB86659FD93UL;
            x ^= x >> 32;
            return x;
        }
    }

    public enum WishPullStatus { Done, NotEnoughStars, NoWelcome, NoFreeWish }

    // A pull's outcome: whether it happened, and what each draw gave.
    public sealed class WishPull
    {
        public WishPull(WishPullStatus status, IReadOnlyList<WishResult> results)
        {
            Status = status;
            Results = results ?? Array.Empty<WishResult>();
        }

        public WishPullStatus Status { get; }
        public IReadOnlyList<WishResult> Results { get; }
    }

    // What one draw (or a sparkle exchange) gave: the breed, its tier, whether it is new to the household, the coat it
    // unlocked, and the sparkles it paid (negative for an exchange's price).
    public sealed class WishResult
    {
        public WishResult(PetBreed breed, WishTier tier, bool isNew, PetCoat? newSkin, int sparkles)
        {
            Breed = breed;
            Tier = tier;
            IsNew = isNew;
            NewSkin = newSkin;
            Sparkles = sparkles;
        }

        public PetBreed Breed { get; }
        public WishTier Tier { get; }
        public bool IsNew { get; }
        public PetCoat? NewSkin { get; }
        public int Sparkles { get; }
    }

    // A household's Pet Wish state: its draw seed and pull count, the pity counters, copies of each Wish breed, Paw
    // sparkles, the Wish list and whether the welcome draw is done. Immutable; each change makes a copy.
    public sealed class WishRecord
    {
        public static WishRecord Start(ulong seed) => new WishRecord(seed, 0, 0, 0,
            new SortedDictionary<PetBreed, int>(), 0, Array.Empty<PetBreed>(), false, 0, 0);

        private WishRecord(ulong seed, long pulls, int sinceSuper, int sinceExotic, IDictionary<PetBreed, int> copies, int sparkles,
            IReadOnlyList<PetBreed> wishList, bool welcomeDone, long freeDay, int freeBank)
        {
            Seed = seed;
            Pulls = Math.Max(0, pulls);
            SinceSuper = Math.Max(0, Math.Min(PetWish.HardPity - 1, sinceSuper));
            SinceExotic = Math.Max(0, Math.Min(PetWish.ExoticEvery - 1, sinceExotic));
            var kept = new SortedDictionary<PetBreed, int>();
            foreach (var pair in copies)
                if (PetWish.IsWish(pair.Key) && pair.Value > 0)
                    kept[pair.Key] = pair.Value;
            Copies = kept;
            Sparkles = Math.Max(0, sparkles);
            WishList = wishList.Where(PetWish.IsWish).Distinct().Take(PetWish.ShortlistSize).ToArray();
            WelcomeDone = welcomeDone;
            FreeDay = Math.Max(0L, freeDay);
            FreeBank = Math.Max(0, Math.Min(PetWish.FreeWishBank, freeBank));
        }

        public ulong Seed { get; }
        public long Pulls { get; }
        public int SinceSuper { get; }
        public int SinceExotic { get; }
        public IReadOnlyDictionary<PetBreed, int> Copies { get; }
        public int Sparkles { get; }
        public IReadOnlyList<PetBreed> WishList { get; }
        public bool WelcomeDone { get; }

        // The day a free wish was last used (0: never) and how many were left waiting that day.
        public long FreeDay { get; }
        public int FreeBank { get; }

        // Nothing to save yet: no welcome, pull or copy.
        public bool IsEmpty => !WelcomeDone && Pulls == 0 && Copies.Count == 0 && Sparkles == 0;

        public int CopiesOf(PetBreed breed) => Copies.TryGetValue(breed, out var n) ? n : 0;

        public bool Owns(PetBreed breed) => CopiesOf(breed) > 0;

        // Reads a saved record back, keeping only what makes sense (unknown breeds and bad numbers are dropped).
        public static WishRecord Restore(ulong seed, long pulls, int sinceSuper, int sinceExotic, IDictionary<PetBreed, int> copies,
            int sparkles, IReadOnlyList<PetBreed> wishList, bool welcomeDone, long freeDay = 0, int freeBank = 0) =>
            new WishRecord(seed, pulls, sinceSuper, sinceExotic, copies ?? new Dictionary<PetBreed, int>(), sparkles,
                wishList ?? Array.Empty<PetBreed>(), welcomeDone, freeDay, freeBank);

        internal IDictionary<PetBreed, int> WithCopy(PetBreed breed)
        {
            var next = new SortedDictionary<PetBreed, int>(Copies.ToDictionary(p => p.Key, p => p.Value));
            next[breed] = CopiesOf(breed) + 1;
            return next;
        }

        internal WishRecord With(long? pulls = null, int? sinceSuper = null, int? sinceExotic = null, IDictionary<PetBreed, int> copies = null,
            int? sparkles = null, IReadOnlyList<PetBreed> wishList = null, bool? welcomeDone = null, long? freeDay = null,
            int? freeBank = null) =>
            new WishRecord(Seed, pulls ?? Pulls, sinceSuper ?? SinceSuper, sinceExotic ?? SinceExotic,
                copies ?? Copies.ToDictionary(p => p.Key, p => p.Value), sparkles ?? Sparkles, wishList ?? WishList,
                welcomeDone ?? WelcomeDone, freeDay ?? FreeDay, freeBank ?? FreeBank);
    }
}
