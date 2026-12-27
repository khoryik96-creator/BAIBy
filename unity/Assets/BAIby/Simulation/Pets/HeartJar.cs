using System;
using System.Collections.Generic;
using System.Linq;

namespace BAIby.Simulation.Pets
{
    // The household's hearts (docs/paw-power.md): those to spend, each pet's level, and the jar the pets fill on their own.
    // The jar takes FullAfter hours and then waits, so a day missed only means fewer hearts. Immutable.
    public sealed class HeartRecord
    {
        // A night's sleep: collected in the evening, it is full again in the morning.
        public const double FullAfter = 9;
        // Every home starts with a few, enough for a first pet's first levels.
        public const long Welcome = 100;
        public const long MaxHearts = 999_999_999;

        public static HeartRecord Empty { get; } = new HeartRecord(Welcome, null, 0, null, null);

        private readonly Dictionary<int, int> levels = new Dictionary<int, int>();
        private readonly Dictionary<int, double> jar = new Dictionary<int, double>();
        private readonly Dictionary<int, BirthGifts> gifts = new Dictionary<int, BirthGifts>();

        public HeartRecord(long hearts, long? filledTo, double hours, IReadOnlyDictionary<int, int> levels,
            IReadOnlyDictionary<int, double> jar, IReadOnlyDictionary<int, BirthGifts> gifts = null)
        {
            Hearts = Math.Max(0, Math.Min(MaxHearts, hearts));
            FilledTo = filledTo;
            Hours = double.IsNaN(hours) ? 0 : Math.Max(0, Math.Min(FullAfter, hours));
            foreach (var pair in levels ?? new Dictionary<int, int>())
                if (PawPower.Level(pair.Value) > 1)
                    this.levels[pair.Key] = PawPower.Level(pair.Value);
            foreach (var pair in jar ?? new Dictionary<int, double>())
                if (pair.Value > 0 && pair.Value <= MaxHearts)
                    this.jar[pair.Key] = pair.Value;
            foreach (var pair in gifts ?? new Dictionary<int, BirthGifts>())
                this.gifts[pair.Key] = pair.Value;
        }

        // Hearts to spend.
        public long Hearts { get; }
        // Up to when the jar has been filled (UTC ticks); null until it first is.
        public long? FilledTo { get; }
        // How many hours of hearts are in the jar, up to FullAfter.
        public double Hours { get; }
        public bool IsFull => Hours >= FullAfter;
        // The pets above level 1, by slot.
        public IReadOnlyDictionary<int, int> Levels => levels;
        // What each pet has put in the jar.
        public IReadOnlyDictionary<int, double> Jar => jar;
        // The gifts of the pets whose own are not the ones their adoption drew (GardenGate): treats made them grow, or the pet is
        // the best of its breed that came to the gate.
        public IReadOnlyDictionary<int, BirthGifts> Gifts => gifts;
        public bool IsEmpty => FilledTo == null && Hearts == Welcome && levels.Count == 0 && jar.Count == 0 && gifts.Count == 0;
        // The whole hearts in it.
        public long InJar => jar.Values.Sum(hearts => (long)Math.Floor(hearts));

        public int LevelOf(int slot) => levels.TryGetValue(slot, out var level) ? level : 1;

        // Fills the jar up to now, each pet at its own hearts an hour. A clock set back adds nothing and starts from there.
        public HeartRecord Fill(IReadOnlyDictionary<int, double> perHour, long since, long now)
        {
            var from = FilledTo ?? since;
            var hours = now > from ? (now - from) / (double)TimeSpan.TicksPerHour : 0;
            return Add(perHour, hours, now);
        }

        // Fills the jar by so many hours, as when a playtest skips a day.
        public HeartRecord Add(IReadOnlyDictionary<int, double> perHour, double hours, long filledTo)
        {
            if (perHour.Count == 0)
                return new HeartRecord(Hearts, filledTo, Hours, levels, jar, gifts);
            hours = Math.Max(0, Math.Min(FullAfter - Hours, hours));
            var next = new Dictionary<int, double>(jar);
            foreach (var pair in perHour)
                next[pair.Key] = (next.TryGetValue(pair.Key, out var had) ? had : 0) + pair.Value * hours;
            return new HeartRecord(Hearts, filledTo, Hours + hours, levels, next, gifts);
        }

        // Empties the jar into the hearts to spend.
        public HeartRecord Collect() => new HeartRecord(Hearts + InJar, FilledTo, 0, levels, null, gifts);

        // Hearts that didn't come by the jar: a prize or a present.
        public HeartRecord Earn(long more) => new HeartRecord(Hearts + Math.Max(0, more), FilledTo, Hours, levels, jar, gifts);

        public HeartRecord WithGifts(int slot, BirthGifts its) =>
            new HeartRecord(Hearts, FilledTo, Hours, levels, jar, new Dictionary<int, BirthGifts>(gifts) { [slot] = its });

        // A pet's next level, for its cost; null when there are too few hearts or no level left.
        public HeartRecord Raise(int slot)
        {
            var level = LevelOf(slot);
            var cost = PawPower.Cost(level);
            if (level >= PawPower.MaxLevel || Hearts < cost)
                return null;
            var next = new Dictionary<int, int>(levels) { [slot] = level + 1 };
            return new HeartRecord(Hearts - cost, FilledTo, Hours, next, jar, gifts);
        }

        // The pet that lived there has gone: what it put in the jar stays the household's.
        public HeartRecord Without(int slot)
        {
            if (!levels.ContainsKey(slot) && !jar.ContainsKey(slot) && !gifts.ContainsKey(slot))
                return this;
            var left = new Dictionary<int, int>(levels);
            left.Remove(slot);
            var kept = new Dictionary<int, double>(jar);
            kept.TryGetValue(slot, out var its);
            kept.Remove(slot);
            var others = new Dictionary<int, BirthGifts>(gifts);
            others.Remove(slot);
            return new HeartRecord(Hearts + (long)Math.Floor(its), FilledTo, Hours, left, kept, others);
        }
    }
}
