using System;
using System.Collections.Generic;
using System.Linq;

namespace BAIby.Simulation.Pets
{
    // What a cat or dog had for its last meal by hand (docs/crowns.md). Saved by ID; append only.
    public enum PetFood { Everyday = 0, Special = 1, Royal = 2 }

    // The three foods: everyday food is free, special pellets cost stars, and royal ones come in bags from the grown-ups' shop.
    public static class PetFoods
    {
        // Cats and dogs choose; every other pet has its own food, which counts as everyday food.
        public static bool HasChoice(Species species) => species == Species.Cat || species == Species.Dog;

        // Stars for one bowl.
        public static int Stars(PetFood food) => food == PetFood.Special ? 10 : 0;

        // Whether a bowl comes out of a bag the household has (Pantry).
        public static bool ComesInBags(PetFood food) => food == PetFood.Royal;

        // How fast the pet gets hungry again while awake: half as fast after the best food. Nights are the same for all, so
        // no pet is too full for breakfast.
        public static double Hunger(PetFood food) => food == PetFood.Royal ? 0.5 : food == PetFood.Special ? 2 / 3.0 : 1;

        // What a day fed with it is worth towards the crown.
        public static int CrownPoints(PetFood food) => food == PetFood.Royal ? 10 : food == PetFood.Special ? 6 : 5;
    }

    // The royal pellets the household has, and the payments it got them for: a store that tells of a payment twice, as it does
    // when the game stopped before it was finished, fills the shelf once. Immutable.
    public sealed class Pantry
    {
        public const int BowlsPerBag = 30;
        public const int MaxBowls = 99_999;
        // A finished payment never comes round again, so only the latest are kept.
        private const int Remembered = 40;

        public static Pantry Empty { get; } = new Pantry(0, null);

        private readonly List<string> receipts;

        public Pantry(int royal, IEnumerable<string> receipts)
        {
            Royal = Math.Max(0, Math.Min(MaxBowls, royal));
            this.receipts = (receipts ?? Array.Empty<string>()).Where(one => !string.IsNullOrEmpty(one)).Distinct().ToList();
            if (this.receipts.Count > Remembered)
                this.receipts.RemoveRange(0, this.receipts.Count - Remembered);
        }

        // Royal bowls left.
        public int Royal { get; }
        // Short marks of the payments handed over, oldest first.
        public IReadOnlyList<string> Receipts => receipts;
        public bool IsEmpty => Royal == 0 && receipts.Count == 0;

        // A store's name for a payment can be long: its mark is always 16 characters, or null when the store gave no name.
        public static string Receipt(string payment)
        {
            if (string.IsNullOrEmpty(payment))
                return null;
            unchecked
            {
                // FNV-1a
                var hash = 14695981039346656037UL;
                foreach (var letter in payment)
                    hash = (hash ^ letter) * 1099511628211UL;
                return hash.ToString("x16", System.Globalization.CultureInfo.InvariantCulture);
            }
        }

        public bool Has(string receipt) => receipt != null && receipts.Contains(receipt);

        public Pantry WithBag(string receipt) => new Pantry(Royal + BowlsPerBag, receipt == null ? receipts : receipts.Append(receipt));

        public Pantry Served() => new Pantry(Royal - 1, receipts);
    }

    // One pet's way to its crown, and the coins it gives after. Immutable.
    public sealed class PetCrown
    {
        // 60 days of everyday food, 50 of special pellets or 30 of royal ones; any mix adds up.
        public const int Needed = 300;

        public static PetCrown New { get; } = new PetCrown(0, 0, 0, null);

        public PetCrown(int points, int day, int dayPoints, long? coinsFrom, bool seen = false)
        {
            Points = Math.Max(0, Math.Min(Needed, points));
            Day = Math.Max(0, day);
            DayPoints = Math.Max(0, Math.Min(PetFoods.CrownPoints(PetFood.Royal), dayPoints));
            CoinsFrom = coinsFrom;
            Seen = seen && coinsFrom.HasValue;
        }

        public int Points { get; }
        // The last local day it was fed by hand (PetCareDays.DayNumber; 0: not yet), and what that day was worth.
        public int Day { get; }
        public int DayPoints { get; }
        // Since when its next coin has been on its way (UTC ticks); null until it has its crown.
        public long? CoinsFrom { get; }
        public bool HasCrown => CoinsFrom.HasValue;
        // The household has been told about its crown.
        public bool Seen { get; }

        // A pet from before crowns starts with the days it has been fully cared for.
        public static PetCrown For(int careDays, long now)
        {
            var points = (int)Math.Min(Needed, Math.Max(0L, careDays) * PetFoods.CrownPoints(PetFood.Everyday));
            return new PetCrown(points, 0, 0, points >= Needed ? now : (long?)null);
        }

        // Fed by hand on a local day: the day counts once, at the best food it had. A clock set back counts nothing and goes
        // on from there.
        public PetCrown Fed(PetFood food, int day, long now)
        {
            if (HasCrown)
                return this;
            var worth = PetFoods.CrownPoints(food);
            if (day < Day)
                return new PetCrown(Points, day, PetFoods.CrownPoints(PetFood.Royal), null);
            var more = day == Day ? worth - DayPoints : worth;
            if (more <= 0)
                return this;
            var points = Points + more;
            return new PetCrown(points, day, worth, points >= Needed ? now : (long?)null);
        }

        // How many more days of a food until the crown, today included when it still counts.
        public int DaysLeft(PetFood food) =>
            HasCrown ? 0 : (Needed - Points + PetFoods.CrownPoints(food) - 1) / PetFoods.CrownPoints(food);

        // The coins that wait for the household. They wait for as long as it takes.
        public int Waiting(long now) => CoinsFrom.HasValue && now > CoinsFrom.Value
            ? (int)Math.Min(CrownRecord.MaxCoins, (now - CoinsFrom.Value) / CrownRecord.CoinEvery.Ticks) : 0;

        // When the next coin comes, after those that wait; null without a crown.
        public long? NextAt(long now) => CoinsFrom.HasValue
            ? Math.Min(CoinsFrom.Value, now) + (Waiting(now) + 1L) * CrownRecord.CoinEvery.Ticks : (long?)null;

        public PetCrown Taken(long now) => !HasCrown ? this : new PetCrown(Points, Day, DayPoints,
            Math.Min(CoinsFrom.Value, now) + Waiting(now) * CrownRecord.CoinEvery.Ticks, Seen);

        public PetCrown AsSeen() => new PetCrown(Points, Day, DayPoints, CoinsFrom, true);

        // A playtest skipped days: today is a new day, and the coins are that much closer.
        public PetCrown Later(int days) => new PetCrown(Points, Math.Max(0, Day - days), DayPoints,
            CoinsFrom.HasValue ? CoinsFrom.Value - days * TimeSpan.TicksPerDay : (long?)null, Seen);
    }

    // The household's crown coins and its pets' crowns, by slot. Immutable.
    public sealed class CrownRecord
    {
        public const int MaxCoins = 999_999;
        public static readonly TimeSpan CoinEvery = TimeSpan.FromDays(3);

        public static CrownRecord Empty { get; } = new CrownRecord(0, null);

        private readonly Dictionary<int, PetCrown> pets = new Dictionary<int, PetCrown>();

        public CrownRecord(int coins, IReadOnlyDictionary<int, PetCrown> pets)
        {
            Coins = Math.Max(0, Math.Min(MaxCoins, coins));
            foreach (var pair in pets ?? new Dictionary<int, PetCrown>())
                this.pets[pair.Key] = pair.Value;
        }

        // Coins to spend.
        public int Coins { get; }
        public IReadOnlyDictionary<int, PetCrown> Pets => pets;
        public bool IsEmpty => Coins == 0 && pets.Count == 0;

        public PetCrown Of(int slot) => pets.TryGetValue(slot, out var its) ? its : PetCrown.New;

        public int Waiting(long now) => (int)Math.Min(MaxCoins, pets.Values.Sum(its => (long)its.Waiting(now)));

        public CrownRecord With(int slot, PetCrown its) =>
            new CrownRecord(Coins, new Dictionary<int, PetCrown>(pets) { [slot] = its });

        // Every coin that waits becomes the household's.
        public CrownRecord Collect(long now) =>
            new CrownRecord(Coins + Waiting(now), pets.ToDictionary(pair => pair.Key, pair => pair.Value.Taken(now)));

        // Coins spent, or given.
        public CrownRecord Paid(int coins) => new CrownRecord(Coins - Math.Max(0, coins), pets);
        public CrownRecord Given(int coins) => new CrownRecord(Coins + Math.Max(0, coins), pets);

        // The pet that lived there has gone: the coins it gave stay the household's.
        public CrownRecord Without(int slot, long now)
        {
            if (!pets.ContainsKey(slot))
                return this;
            var left = new Dictionary<int, PetCrown>(pets);
            left.Remove(slot);
            return new CrownRecord(Coins + Of(slot).Waiting(now), left);
        }

        public CrownRecord Later(int days) =>
            new CrownRecord(Coins, pets.ToDictionary(pair => pair.Key, pair => pair.Value.Later(days)));
    }
}
