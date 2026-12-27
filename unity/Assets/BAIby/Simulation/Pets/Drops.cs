using System;
using System.Collections.Generic;
using System.Linq;

namespace BAIby.Simulation.Pets
{
    // A little present on the floor, or a rare one. Saved as numbers: append only.
    public enum DropKind { None = 0, Stars = 1, RareStars = 2, Palette = 3 }

    // One companion's drop state: when its last present was picked up and how many so far, its run of days with every
    // bar at 75% or more, the last such day, and whether a rare present is waiting.
    public sealed class DropRecord
    {
        public DropRecord(long lastDropTicks, int count, int streak, long lastGoodDay, bool rareWaiting)
        {
            LastDropTicks = lastDropTicks;
            Count = Math.Max(0, count);
            Streak = Math.Max(0, Math.Min(streak, Drops.StreakDays));
            LastGoodDay = lastGoodDay;
            RareWaiting = rareWaiting;
        }

        public long LastDropTicks { get; }
        public int Count { get; }
        public int Streak { get; }
        public long LastGoodDay { get; }
        public bool RareWaiting { get; }

        public static DropRecord Start(DateTimeOffset at) => new DropRecord(at.UtcTicks, 0, 0, long.MinValue, false);
    }

    // Drops: every pet and baby leaves a little present every two to four hours worth 1 to 5 stars, picked up with a
    // tap. Every bar at 75% or more on seven days in a row gives a 50% chance of a rare present: 30 stars or, for a pet,
    // 5% of the time a colour palette (a coat any breed can wear, chosen in Style). Pure and deterministic from the seed.
    public static class Drops
    {
        public const double HighBar = 75;
        public const int StreakDays = 7;
        public const int RareStars = 30;
        public static readonly IReadOnlyList<PetCoat> PaletteCoats =
            Array.AsReadOnly(new[] { PetCoat.Bubblegum, PetCoat.Mint, PetCoat.Lavender, PetCoat.Sky, PetCoat.Sunset });

        public static bool IsPaletteCoat(PetCoat coat) => PaletteCoats.Contains(coat);

        // The coats that are a breed's own drawing dyed another colour: the palettes and the garden gate's shiny gold.
        public static bool IsDyed(PetCoat coat) => IsPaletteCoat(coat) || coat == PetCoat.Shiny;

        // When the next everyday present appears; a present basket upgrade brings it sooner.
        public static DateTimeOffset NextDropAt(DropRecord record, long seed, TimeSpan sooner = default) =>
            new DateTimeOffset(record.LastDropTicks, TimeSpan.Zero).AddHours(2 + 2 * Roll(seed, record.Count, 1)) - sooner;

        public static bool DropReady(DropRecord record, long seed, DateTimeOffset now, TimeSpan sooner = default) =>
            record.RareWaiting || now >= NextDropAt(record, seed, sooner);

        // Stars in the next everyday present: 1 to 5.
        public static int Amount(DropRecord record, long seed) => 1 + (int)(Roll(seed, record.Count, 2) * 5) % 5;

        // A day with every bar at 75% or more extends the run; a gap starts it again. The seventh day rolls the rare
        // present (50%) and the run starts over either way.
        public static DropRecord NoteDay(DropRecord record, long seed, long day, bool allHigh)
        {
            if (!allHigh || day <= record.LastGoodDay)
                return record;
            var streak = record.LastGoodDay == day - 1 ? record.Streak + 1 : 1;
            var rare = record.RareWaiting;
            if (streak >= StreakDays)
            {
                rare = rare || Roll(seed, day, 3) < 0.5;
                streak = 0;
            }

            return new DropRecord(record.LastDropTicks, record.Count, streak, day, rare);
        }

        // Picking up the present that is ready: what was in it, and the record after. owned: palettes the household
        // has; a palette never repeats, and with every palette owned the rare present is stars.
        public static (DropKind Kind, int Stars, PetCoat Palette, DropRecord Record) Collect(DropRecord record, long seed,
            DateTimeOffset now, bool pet, ICollection<PetCoat> owned, TimeSpan sooner = default)
        {
            if (!DropReady(record, seed, now, sooner))
                return (DropKind.None, 0, default, record);
            var next = new DropRecord(now.UtcTicks, record.Count + 1, record.Streak, record.LastGoodDay, false);
            if (!record.RareWaiting)
                return (DropKind.Stars, Amount(record, seed), default, next);

            if (pet && Roll(seed, record.Count, 4) < 0.05)
            {
                var left = new List<PetCoat>();
                foreach (var coat in PaletteCoats)
                {
                    if (owned == null || !owned.Contains(coat))
                        left.Add(coat);
                }

                if (left.Count > 0)
                    return (DropKind.Palette, 0, left[(int)(Roll(seed, record.Count, 5) * left.Count) % left.Count], next);
            }

            return (DropKind.RareStars, RareStars, default, next);
        }

        public static bool AllHigh(IEnumerable<double> bars)
        {
            var any = false;
            foreach (var bar in bars)
            {
                any = true;
                if (bar < HighBar)
                    return false;
            }

            return any;
        }

        public static string PaletteName(PetCoat coat)
        {
            switch (coat)
            {
                case PetCoat.Bubblegum: return "Bubblegum pink";
                case PetCoat.Mint: return "Mint";
                case PetCoat.Lavender: return "Lavender";
                case PetCoat.Sky: return "Sky blue";
                case PetCoat.Sunset: return "Sunset";
                case PetCoat.Shiny: return "Shiny gold";
                default: return coat.ToString();
            }
        }

        private static double Roll(long seed, long n, int salt)
        {
            unchecked
            {
                var x = (ulong)seed * 0x9E3779B97F4A7C15UL ^ (ulong)n * 0xBF58476D1CE4E5B9UL ^ (ulong)salt * 0x94D049BB133111EBUL;
                x ^= x >> 31;
                x *= 0xD6E8FEB86659FD93UL;
                x ^= x >> 32;
                return (x % 100000) / 100000.0;
            }
        }
    }
}
