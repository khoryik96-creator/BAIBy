using System;
using System.Collections.Generic;
using System.Linq;

namespace BAIby.Simulation
{
    // Household upgrades (docs/ui-and-progression-plan.md, slice 4). Saved as numbers: append only.
    public enum UpgradeItem { PresentBasket = 0, ToyBox = 1, StarJar = 2, CuddleCushion = 3 }

    // The household's upgrade levels and the one upgrade being built, if any. Immutable.
    public sealed class UpgradeRecord
    {
        private readonly int[] levels;

        public UpgradeRecord(IEnumerable<int> levels, UpgradeItem? building, long readyTicks)
        {
            var given = (levels ?? Array.Empty<int>()).ToArray();
            this.levels = new int[Upgrades.All.Count];
            for (var i = 0; i < this.levels.Length && i < given.Length; i++)
                this.levels[i] = Math.Max(0, Math.Min(Upgrades.MaxLevel, given[i]));
            Building = building.HasValue && Enum.IsDefined(typeof(UpgradeItem), building.Value) &&
                       LevelOf(building.Value) < Upgrades.MaxLevel ? building : null;
            ReadyTicks = Building.HasValue ? readyTicks : 0;
        }

        public UpgradeItem? Building { get; }
        public long ReadyTicks { get; }
        public DateTimeOffset? ReadyAt => Building.HasValue ? new DateTimeOffset(ReadyTicks, TimeSpan.Zero) : (DateTimeOffset?)null;
        public IReadOnlyList<int> Levels => Array.AsReadOnly(levels);
        public bool IsEmpty => Building == null && levels.All(level => level == 0);

        public int LevelOf(UpgradeItem item)
        {
            var index = (int)item;
            return index >= 0 && index < levels.Length ? levels[index] : 0;
        }

        public static readonly UpgradeRecord Empty = new UpgradeRecord(null, null, 0);

        public UpgradeRecord WithLevel(UpgradeItem item, int level)
        {
            var next = levels.ToArray();
            next[(int)item] = level;
            return new UpgradeRecord(next, Building, ReadyTicks);
        }

        public UpgradeRecord WithBuild(UpgradeItem? item, long readyTicks) => new UpgradeRecord(levels, item, readyTicks);
    }

    public enum UpgradeResult { Done, Building, NotEnoughStars, AlreadyBuilding, MaxLevel }

    // Upgrades cost stars and make the game a little more generous. Levels 1 and 2 are ready at once; levels 3, 4 and
    // 5 take 10 minutes, an hour and four hours to build (one at a time), with the countdown on screen. Nothing can
    // be paid to hurry, and an upgrade is never lost.
    public static class Upgrades
    {
        public const int MaxLevel = 5;
        private static readonly int[] Costs = { 40, 90, 160, 250, 400 };
        private static readonly TimeSpan[] BuildTimes =
            { TimeSpan.Zero, TimeSpan.Zero, TimeSpan.FromMinutes(10), TimeSpan.FromHours(1), TimeSpan.FromHours(4) };

        public static readonly IReadOnlyList<UpgradeItem> All =
            new[] { UpgradeItem.PresentBasket, UpgradeItem.ToyBox, UpgradeItem.StarJar, UpgradeItem.CuddleCushion };

        // Stars for the next level (from level to level + 1).
        public static int Cost(int level) => level >= 0 && level < MaxLevel ? Costs[level] : 0;

        public static TimeSpan BuildTime(int level) => level >= 0 && level < MaxLevel ? BuildTimes[level] : TimeSpan.Zero;

        public static string Name(UpgradeItem item)
        {
            switch (item)
            {
                case UpgradeItem.PresentBasket: return "Present basket";
                case UpgradeItem.ToyBox: return "Toy box";
                case UpgradeItem.StarJar: return "Star jar";
                default: return "Cuddle cushion";
            }
        }

        // What the next level does, for the shop's line.
        public static string Effect(UpgradeItem item)
        {
            switch (item)
            {
                case UpgradeItem.PresentBasket: return "Presents come 10 minutes sooner; level 5 adds 2 stars to each";
                case UpgradeItem.ToyBox: return "Bubble pop lasts 3 seconds longer, with more golden bubbles";
                case UpgradeItem.StarJar: return "20 more bonus play stars a day";
                default: return "One tap fewer to fill a heart";
            }
        }

        // Effects, by level.
        public static TimeSpan PresentSooner(int level) => TimeSpan.FromMinutes(10 * Clamp(level));
        public static int PresentExtraStars(int level) => Clamp(level) >= MaxLevel ? 2 : 0;
        public static float ArcadeExtraSeconds(int level) => 3 * Clamp(level);
        public static double GoldenChance(int level) => 0.12 + 0.02 * Clamp(level);
        public static int PlayCap(int level) => ProgressRules.DailyPlayCap + 20 * Clamp(level);
        public static int TapsPerStar(int level) => ProgressRules.TapsPerStar - Clamp(level);

        private static int Clamp(int level) => Math.Max(0, Math.Min(MaxLevel, level));

        // A finished build becomes its level.
        public static UpgradeRecord Settle(UpgradeRecord record, DateTimeOffset now)
        {
            if (record?.Building == null || now.UtcTicks < record.ReadyTicks)
                return record;
            var item = record.Building.Value;
            return record.WithLevel(item, record.LevelOf(item) + 1).WithBuild(null, 0);
        }

        // Buys the next level: the stars go at once; levels 1 and 2 are ready now, later ones start building.
        public static (UpgradeRecord Record, CarerProgress Progress, UpgradeResult Result) Buy(UpgradeRecord record,
            CarerProgress progress, UpgradeItem item, DateTimeOffset now)
        {
            record = Settle(record ?? UpgradeRecord.Empty, now);
            var level = record.LevelOf(item);
            if (level >= MaxLevel)
                return (record, progress, UpgradeResult.MaxLevel);
            if (record.Building.HasValue)
                return (record, progress, UpgradeResult.AlreadyBuilding);
            var cost = Cost(level);
            if (progress.Stars < cost)
                return (record, progress, UpgradeResult.NotEnoughStars);
            var paid = new CarerProgress(progress.Stars - cost, progress.LifetimeStars, progress.Day, progress.CareStarsToday,
                progress.Goals, progress.BonusTaken, progress.PlayStarsToday);
            var time = BuildTime(level);
            if (time <= TimeSpan.Zero)
                return (record.WithLevel(item, level + 1), paid, UpgradeResult.Done);
            return (record.WithBuild(item, (now + time).UtcTicks), paid, UpgradeResult.Building);
        }
    }
}
