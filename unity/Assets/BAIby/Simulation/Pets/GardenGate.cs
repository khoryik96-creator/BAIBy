using System;
using System.Collections.Generic;
using System.Linq;

namespace BAIby.Simulation.Pets
{
    // The garden gate (docs/garden-gate.md): every eight hours a pet comes to the gate and waits there, three at most. Until
    // somebody says hello it is a shadow, and a rare one glows. Meeting it leaves a treat for its breed, which makes the birth
    // gifts of a pet of that breed grow; its kind can come and live here; and one in 128 is shiny, which gives every pet of
    // its breed the shiny coat. Nobody waiting at the gate ever leaves, so a day missed only means fewer visitors.
    //
    // Plain C#: a visitor comes from the household's seed and how many came before it, so reloading never changes who it is.
    public static class GardenGate
    {
        public const double HoursBetween = 8;
        public const int Most = 3;

        // Chances in basis points. Somebody of a breed that lives here comes this often, so treats find a pet to give them to.
        public const int Scale = 10000;
        public const int HomeChance = 4000;
        // Of the others, how many are Rare, Exotic and Super premium: from the first, for a small Paw Power, to the second, at
        // the top. The rest are the cats and dogs that anybody can adopt or earn.
        public static readonly (int From, int To) RareChance = (800, 1600);
        public static readonly (int From, int To) ExoticChance = (200, 600);
        public static readonly (int From, int To) SuperChance = (50, 200);

        public const int ShinyOneIn = 128;
        // After this many without one, the next is shiny.
        public const int ShinyWithin = 200;

        // Who has come by now, drawn and waiting. home: the breeds that live here (one for each pet). strongest: the biggest Paw
        // Power among them. wishes: whether Pet Wish has begun, without which no Wish pet comes. Unchanged when nobody came.
        public static GateRecord Arrive(GateRecord record, PetCatalog catalog, IReadOnlyList<PetBreed> home, int strongest, bool wishes,
            long since, long now)
        {
            if (record == null)
                throw new ArgumentNullException(nameof(record));
            var step = TimeSpan.FromHours(HoursBetween).Ticks;
            var last = record.LastAt ?? since;
            // A clock set back starts the wait again; one at a full gate waits for a place.
            if (last > now)
                return record.With(lastAt: now);
            if (record.Waiting.Count >= Most)
                return record;
            var next = record;
            while (next.Waiting.Count < Most && now - last >= step)
            {
                next = Draw(next, catalog, home, strongest, wishes);
                last += step;
            }

            if (next == record)
                return record.LastAt.HasValue ? record : record.With(lastAt: last);
            return next.With(lastAt: next.Waiting.Count >= Most ? now : last);
        }

        // When the next one comes, or null while the gate is full.
        public static long? NextAt(GateRecord record, long since) =>
            record.Waiting.Count >= Most ? (long?)null : (record.LastAt ?? since) + TimeSpan.FromHours(HoursBetween).Ticks;

        private static GateRecord Draw(GateRecord record, PetCatalog catalog, IReadOnlyList<PetBreed> home, int strongest, bool wishes)
        {
            ulong Roll(int salt) => Mix(record.Seed, record.Count, salt);

            var shiny = record.SinceShiny + 1 >= ShinyWithin || Roll(1) % ShinyOneIn == 0;
            var breed = Breed(catalog, home, strongest, wishes, (int)(Roll(2) % Scale), (int)(Roll(3) % Scale), Roll(4));
            // A street cat's coat is who it is, so none is shiny.
            if (shiny && breed == PetBreed.StreetCat)
                breed = PetBreed.Tabby;
            var definition = catalog.Get(breed);
            // A Wish pet comes in its first coat, like one from a wish; more of them unlock the others.
            var coat = shiny ? PetCoat.Shiny : PetWish.IsWish(breed) ? definition.Coats[0]
                : definition.Coats[(int)(Roll(5) % (ulong)definition.Coats.Count)];
            var visitor = new GateVisitor(breed, coat, BirthGifts.Born(unchecked((long)Roll(6))));
            return record.With(count: record.Count + 1, sinceShiny: shiny ? 0 : record.SinceShiny + 1,
                waiting: record.Waiting.Concat(new[] { visitor }).ToArray());
        }

        private static PetBreed Breed(PetCatalog catalog, IReadOnlyList<PetBreed> home, int strongest, bool wishes, int from, int tier,
            ulong pick)
        {
            if (home != null && home.Count > 0 && from < HomeChance)
                return home[(int)(pick % (ulong)home.Count)];
            var luck = Math.Max(0, Math.Min(1, strongest / (double)PawPower.MaxPower));
            int Chance((int From, int To) chance) => (int)Math.Round(chance.From + (chance.To - chance.From) * luck);
            var pool = PetWish.Pool(catalog).Select(b => b.Breed).ToList();
            if (wishes)
            {
                foreach (var (chance, rank) in new[] { (SuperChance, WishTier.SuperPremium), (ExoticChance, WishTier.Exotic), (RareChance, WishTier.Rare) })
                {
                    tier -= Chance(chance);
                    var ranked = pool.Where(b => PetWish.TierOf(b) == rank).ToList();
                    if (tier < 0 && ranked.Count > 0)
                        return ranked[(int)(pick % (ulong)ranked.Count)];
                    if (tier < 0)
                        break;
                }
            }

            var others = Everyday(catalog);
            return others[(int)(pick % (ulong)others.Count)];
        }

        // The cats and dogs that are not Wish pets.
        private static IReadOnlyList<PetBreed> Everyday(PetCatalog catalog) => Book(catalog).Where(b => !PetWish.IsWish(b)).ToList();

        // Every kind the friends book has a page for: the cats, then the dogs.
        public static IReadOnlyList<PetBreed> Book(PetCatalog catalog) => catalog.AllBreeds
            .Where(b => (b.Species == Species.Cat || b.Species == Species.Dog) && b.AvailableNow).OrderBy(b => b.Species == Species.Cat ? 0 : 1)
            .Select(b => b.Breed).ToList();

        // Says hello to somebody waiting: it goes in the book with its treat (a shiny one leaves more). At a full gate the next one
        // sets out only now.
        public static GateRecord Meet(GateRecord record, int index, long now)
        {
            var visitor = record.Waiting[index];
            var friend = record.PageOf(visitor.Breed);
            var friends = record.Friends.ToDictionary(pair => pair.Key, pair => pair.Value);
            friends[visitor.Breed] = new GateFriend(friend.Met + 1, friend.Met == 0 || visitor.Gifts.Total > friend.Best.Total ? visitor.Gifts : friend.Best,
                friend.Shiny || visitor.IsShiny, friend.Treats + TreatsFrom(visitor));
            return record.With(lastAt: record.Waiting.Count >= Most ? now : (long?)null,
                waiting: record.Waiting.Where((_, i) => i != index).ToArray(), friends: friends);
        }

        public const int ShinyTreats = 10;

        public static int TreatsFrom(GateVisitor visitor) => visitor.IsShiny ? ShinyTreats : 1;

        // The treats it takes for one more point of a pet's gifts, or 0 when it is perfect: the closer, the more.
        public static int TreatCost(BirthGifts gifts) =>
            gifts.IsPerfect ? 0 : gifts.Total < 15 ? 1 : gifts.Total < 20 ? 2 : gifts.Total < 25 ? 3 : gifts.Total < 28 ? 5 : 8;

        // Which gift a treat makes grow: the smallest.
        public static PetStat TreatRaises(BirthGifts gifts) =>
            gifts.Smarts <= gifts.Energy && gifts.Smarts <= gifts.Charm ? PetStat.Smarts : gifts.Energy <= gifts.Charm ? PetStat.Energy : PetStat.Charm;

        public static BirthGifts Treated(BirthGifts gifts)
        {
            var raised = TreatRaises(gifts);
            int With(PetStat stat) => gifts.Of(stat) + (stat == raised ? 1 : 0);
            return new BirthGifts(With(PetStat.Smarts), With(PetStat.Energy), With(PetStat.Charm));
        }

        // Pays for one more point of a pet's gifts; null with too few treats, or for a perfect pet.
        public static GateRecord Pay(GateRecord record, PetBreed breed, BirthGifts gifts)
        {
            var friend = record.PageOf(breed);
            var cost = TreatCost(gifts);
            if (cost <= 0 || friend.Treats < cost)
                return null;
            var friends = record.Friends.ToDictionary(pair => pair.Key, pair => pair.Value);
            friends[breed] = new GateFriend(friend.Met, friend.Best, friend.Shiny, friend.Treats - cost);
            return record.With(friends: friends);
        }

        private static ulong Mix(ulong seed, long count, int salt)
        {
            unchecked
            {
                // splitmix64, as the birth gifts are drawn
                var z = seed + (ulong)(count * 16 + salt + 1) * 0x9E3779B97F4A7C15UL;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                z ^= z >> 31;
                return z >> 1;
            }
        }
    }

    // Somebody at the gate.
    public sealed class GateVisitor
    {
        public GateVisitor(PetBreed breed, PetCoat coat, BirthGifts gifts)
        {
            Breed = breed;
            Coat = coat;
            Gifts = gifts;
        }

        public PetBreed Breed { get; }
        public PetCoat Coat { get; }
        public BirthGifts Gifts { get; }
        public bool IsShiny => Coat == PetCoat.Shiny;
        // How rare its breed is; Basic for the ones anybody can adopt or earn.
        public WishTier Tier => PetWish.TierOf(Breed) ?? WishTier.Basic;
    }

    // A breed's page in the friends book: how many were met, the best gifts among them, whether one was shiny, and the treats
    // that are still to give. A breed nobody met yet has one too when a present brought treats for it.
    public sealed class GateFriend
    {
        public static readonly GateFriend None = new GateFriend(0, default, false, 0);

        public GateFriend(int met, BirthGifts best, bool shiny, int treats)
        {
            Met = Math.Max(0, met);
            Best = best;
            Shiny = shiny;
            Treats = Math.Max(0, treats);
        }

        public int Met { get; }
        public BirthGifts Best { get; }
        public bool Shiny { get; }
        public int Treats { get; }
    }

    // The household's gate: its seed, how many came so far, who is waiting and the friends book. Immutable.
    public sealed class GateRecord
    {
        public GateRecord(ulong seed, long count, int sinceShiny, long? lastAt, IReadOnlyList<GateVisitor> waiting,
            IReadOnlyDictionary<PetBreed, GateFriend> friends)
        {
            Seed = seed;
            Count = Math.Max(0, count);
            SinceShiny = Math.Max(0, sinceShiny);
            LastAt = lastAt;
            Waiting = (waiting ?? Array.Empty<GateVisitor>()).Take(GardenGate.Most).ToArray();
            Friends = new SortedDictionary<PetBreed, GateFriend>((friends ?? new Dictionary<PetBreed, GateFriend>())
                .Where(pair => pair.Value != null && (pair.Value.Met > 0 || pair.Value.Treats > 0)).ToDictionary(pair => pair.Key, pair => pair.Value));
        }

        public static GateRecord Start(ulong seed) => new GateRecord(seed, 0, 0, null, null, null);

        public ulong Seed { get; }
        // How many have come to the gate, ever.
        public long Count { get; }
        // How many of them since the last shiny one.
        public int SinceShiny { get; }
        // When the next one set out (UTC ticks): as the last one came, or a full gate had room again. Null before the first.
        public long? LastAt { get; }
        public IReadOnlyList<GateVisitor> Waiting { get; }
        public IReadOnlyDictionary<PetBreed, GateFriend> Friends { get; }

        // Null for a breed nobody has met.
        public GateFriend FriendOf(PetBreed breed) => Friends.TryGetValue(breed, out var friend) && friend.Met > 0 ? friend : null;
        public bool HasMet(PetBreed breed) => FriendOf(breed) != null;
        public int TreatsOf(PetBreed breed) => PageOf(breed).Treats;
        internal GateFriend PageOf(PetBreed breed) => Friends.TryGetValue(breed, out var page) ? page : GateFriend.None;

        // Treats that didn't come by the gate: a prize or a present.
        public GateRecord WithTreats(PetBreed breed, int more)
        {
            if (more <= 0)
                return this;
            var page = PageOf(breed);
            var friends = Friends.ToDictionary(pair => pair.Key, pair => pair.Value);
            friends[breed] = new GateFriend(page.Met, page.Best, page.Shiny, page.Treats + more);
            return With(friends: friends);
        }

        // A shiny one that was born here (Families) is in the book like one that was met. Its gifts are its own: the best of
        // the book is what the next one adopted gets.
        public GateRecord WithShiny(PetBreed breed)
        {
            var page = PageOf(breed);
            var friends = Friends.ToDictionary(pair => pair.Key, pair => pair.Value);
            friends[breed] = new GateFriend(Math.Max(1, page.Met), page.Best, true, page.Treats);
            return With(friends: friends);
        }

        public bool HasShiny(PetBreed breed) => FriendOf(breed)?.Shiny == true;

        // As if so many hours had gone by, for a playtest that skips a day.
        public GateRecord Earlier(double hours, long since) => With(lastAt: (LastAt ?? since) - TimeSpan.FromHours(hours).Ticks);

        internal GateRecord With(long? count = null, int? sinceShiny = null, long? lastAt = null, IReadOnlyList<GateVisitor> waiting = null,
            IReadOnlyDictionary<PetBreed, GateFriend> friends = null) =>
            new GateRecord(Seed, count ?? Count, sinceShiny ?? SinceShiny, lastAt ?? LastAt, waiting ?? Waiting, friends ?? Friends);
    }
}
