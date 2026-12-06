using System;
using System.Collections.Generic;
using System.Linq;

namespace BAIby.Simulation
{
    // What a badge counts (docs/ui-and-progression-plan.md, slice 5). Saved as numbers: append only.
    public enum BadgeKind { Meals = 0, Presents = 1, Perfect = 2, Arcade = 3, Upgrades = 4, Streak = 5, Goals = 6 }

    // The household's journey: lifetime tallies for the badges, the badge tiers already claimed, and the days-in-a-row
    // streak (the last day played, the current run and the best). Immutable; Journey makes every change.
    public sealed class JourneyRecord
    {
        private readonly long[] counts;
        private readonly int[] claimed;

        public JourneyRecord(IEnumerable<long> counts, IEnumerable<int> claimed, long lastDay, int streak, int best)
        {
            var size = Journey.Kinds.Count;
            this.counts = new long[size];
            this.claimed = new int[size];
            var c = (counts ?? Array.Empty<long>()).ToArray();
            var t = (claimed ?? Array.Empty<int>()).ToArray();
            for (var i = 0; i < size; i++)
            {
                this.counts[i] = i < c.Length ? Math.Max(0, c[i]) : 0;
                this.claimed[i] = i < t.Length ? Math.Max(0, Math.Min(Journey.Tiers, t[i])) : 0;
            }

            LastDay = lastDay;
            Streak = Math.Max(0, streak);
            Best = Math.Max(Streak, best);
        }

        public long LastDay { get; }
        public int Streak { get; }
        public int Best { get; }
        public IReadOnlyList<long> Counts => Array.AsReadOnly(counts);
        public IReadOnlyList<int> Claimed => Array.AsReadOnly(claimed);
        public bool IsEmpty => LastDay == long.MinValue && counts.All(n => n == 0) && claimed.All(n => n == 0);

        public long CountOf(BadgeKind kind) => kind == BadgeKind.Streak ? Best : counts[(int)kind];
        public int ClaimedOf(BadgeKind kind) => claimed[(int)kind];

        public static readonly JourneyRecord Empty = new JourneyRecord(null, null, long.MinValue, 0, 0);

        internal JourneyRecord With(long[] newCounts = null, int[] newClaimed = null, long? lastDay = null, int? streak = null, int? best = null) =>
            new JourneyRecord(newCounts ?? counts, newClaimed ?? claimed, lastDay ?? LastDay, streak ?? Streak, best ?? Best);
    }

    // Badges have three tiers (bronze, silver, gold); reaching one waits for a Claim, which pays its stars. The streak
    // counts days in a row with any care; a missed day starts the run again but never takes anything away (the best
    // run and every badge stay). Day 7 of a run pays a bonus once per run.
    public static class Journey
    {
        public const int Tiers = 3;
        public const int StreakBonusDay = 7;
        public const int StreakBonusStars = 30;
        public static readonly IReadOnlyList<int> TierStars = Array.AsReadOnly(new[] { 10, 25, 50 });

        public static readonly IReadOnlyList<BadgeKind> Kinds = new[]
            { BadgeKind.Meals, BadgeKind.Presents, BadgeKind.Perfect, BadgeKind.Arcade, BadgeKind.Upgrades, BadgeKind.Streak, BadgeKind.Goals };

        public static long Target(BadgeKind kind, int tier)
        {
            long[] targets;
            switch (kind)
            {
                case BadgeKind.Meals: targets = new long[] { 10, 100, 500 }; break;
                case BadgeKind.Presents: targets = new long[] { 5, 30, 150 }; break;
                case BadgeKind.Perfect: targets = new long[] { 5, 25, 100 }; break;
                case BadgeKind.Arcade: targets = new long[] { 3, 25, 100 }; break;
                case BadgeKind.Upgrades: targets = new long[] { 1, 6, 20 }; break;
                case BadgeKind.Streak: targets = new long[] { 3, 7, 30 }; break;
                default: targets = new long[] { 3, 15, 60 }; break;
            }

            return tier >= 0 && tier < Tiers ? targets[tier] : long.MaxValue;
        }

        public static string Title(BadgeKind kind)
        {
            switch (kind)
            {
                case BadgeKind.Meals: return "Little chef";
                case BadgeKind.Presents: return "Present finder";
                case BadgeKind.Perfect: return "Perfect player";
                case BadgeKind.Arcade: return "Bubble popper";
                case BadgeKind.Upgrades: return "Home builder";
                case BadgeKind.Streak: return "Always there";
                default: return "Goal getter";
            }
        }

        public static string Counting(BadgeKind kind)
        {
            switch (kind)
            {
                case BadgeKind.Meals: return "meals given";
                case BadgeKind.Presents: return "presents opened";
                case BadgeKind.Perfect: return "perfect mini-games";
                case BadgeKind.Arcade: return "Bubble pop rounds";
                case BadgeKind.Upgrades: return "upgrade levels";
                case BadgeKind.Streak: return "days in a row";
                default: return "daily goals done";
            }
        }

        // Tiers reached so far (0 to 3).
        public static int Reached(JourneyRecord record, BadgeKind kind)
        {
            var count = record.CountOf(kind);
            var tier = 0;
            while (tier < Tiers && count >= Target(kind, tier))
                tier++;
            return tier;
        }

        public static bool CanClaim(JourneyRecord record, BadgeKind kind) => Reached(record, kind) > record.ClaimedOf(kind);

        public static int Claimable(JourneyRecord record) => Kinds.Count(kind => CanClaim(record, kind));

        public static JourneyRecord Tally(JourneyRecord record, BadgeKind kind, long amount = 1)
        {
            if (amount <= 0 || kind == BadgeKind.Streak)
                return record;
            var counts = record.Counts.ToArray();
            counts[(int)kind] = counts[(int)kind] > long.MaxValue - amount ? long.MaxValue : counts[(int)kind] + amount;
            return record.With(newCounts: counts);
        }

        // Claims the next tier reached: its stars and the record after (0 stars when there is nothing to claim).
        public static (JourneyRecord Record, int Stars) Claim(JourneyRecord record, BadgeKind kind)
        {
            if (!CanClaim(record, kind))
                return (record, 0);
            var claimed = record.Claimed.ToArray();
            var tier = claimed[(int)kind];
            claimed[(int)kind] = tier + 1;
            return (record.With(newClaimed: claimed), TierStars[tier]);
        }

        // A day with care: the run grows on the next day, starts again after a gap, and day 7 of a run pays once.
        public static (JourneyRecord Record, int BonusStars) NoteDay(JourneyRecord record, long day)
        {
            if (day == record.LastDay)
                return (record, 0);
            if (record.LastDay != long.MinValue && day < record.LastDay)
                return (record, 0);
            var streak = record.LastDay == day - 1 ? record.Streak + 1 : 1;
            var bonus = streak == StreakBonusDay ? StreakBonusStars : 0;
            return (record.With(lastDay: day, streak: streak, best: Math.Max(record.Best, streak)), bonus);
        }

        // The run still alive today: played today or yesterday (else it has lapsed and the next care starts it at 1).
        public static int RunOn(JourneyRecord record, long today) =>
            record.LastDay != long.MinValue && today - record.LastDay <= 1 && today >= record.LastDay ? record.Streak : 0;

        // Dots filled on the week strip: the run's place in its current week of seven (7 on a week's last day).
        public static int WeekDots(JourneyRecord record, long today)
        {
            var run = RunOn(record, today);
            return run == 0 ? 0 : (run - 1) % StreakBonusDay + 1;
        }
    }
}
