using System;
using System.Collections.Generic;
using System.Linq;

namespace BAIby.Simulation
{
    // What a care counted as for progression. Saved as numbers in goals: append, never renumber.
    public enum Deed { Meal = 0, OnTime = 1, Together = 2, Play = 3, Tidy = 4, Bedtime = 5, Photo = 6, Perfect = 7 }

    // A daily goal's kind. Saved as numbers: append, never renumber.
    public enum GoalKind { OnTime = 0, Meals = 1, Play = 2, Together = 3, Tidy = 4, Bedtime = 5, Photo = 6 }

    public sealed class DailyGoal
    {
        public GoalKind Kind { get; }
        public int Target { get; }
        public int Count { get; }
        public bool Done => Count >= Target;

        public DailyGoal(GoalKind kind, int target, int count)
        {
            if (!Enum.IsDefined(typeof(GoalKind), kind))
                throw new ArgumentOutOfRangeException(nameof(kind));
            if (target < 1)
                throw new ArgumentOutOfRangeException(nameof(target));
            Kind = kind;
            Target = target;
            Count = Math.Max(0, Math.Min(count, target));
        }

        public DailyGoal Add(int count) => new DailyGoal(Kind, Target, Count + count);
    }

    // The household's progression: stars to spend, lifetime stars (the carer level), today's stars (capped) and
    // today's three goals. Immutable; ProgressRules makes every change.
    public sealed class CarerProgress
    {
        public int Stars { get; }
        public long LifetimeStars { get; }
        public long Day { get; }
        public int CareStarsToday { get; }
        public IReadOnlyList<DailyGoal> Goals { get; }
        public bool BonusTaken { get; }
        // Play stars paid at full rate today (the Arcade and tap play; ProgressRules.Play).
        public int PlayStarsToday { get; }

        public int Level => ProgressRules.LevelFor(LifetimeStars);

        public CarerProgress(int stars, long lifetimeStars, long day, int careStarsToday, IEnumerable<DailyGoal> goals, bool bonusTaken,
            int playStarsToday = 0)
        {
            if (stars < 0 || lifetimeStars < 0 || careStarsToday < 0 || playStarsToday < 0)
                throw new ArgumentOutOfRangeException(nameof(stars));
            PlayStarsToday = playStarsToday;
            Stars = stars;
            LifetimeStars = Math.Max(lifetimeStars, stars);
            Day = day;
            CareStarsToday = careStarsToday;
            Goals = (goals ?? throw new ArgumentNullException(nameof(goals))).ToList().AsReadOnly();
            BonusTaken = bonusTaken;
        }

        public static readonly CarerProgress Empty = new CarerProgress(0, 0, long.MinValue, 0, Array.Empty<DailyGoal>(), false);
    }

    // What a step of progression brought, for the screen to celebrate.
    public sealed class ProgressNews
    {
        public int StarsGained { get; }
        public IReadOnlyList<GoalKind> GoalsCompleted { get; }
        public bool AllGoalsDone { get; }
        public int LevelBefore { get; }
        public int LevelAfter { get; }
        public bool LeveledUp => LevelAfter > LevelBefore;

        public ProgressNews(int starsGained, IReadOnlyList<GoalKind> goalsCompleted, bool allGoalsDone, int levelBefore, int levelAfter)
        {
            StarsGained = starsGained;
            GoalsCompleted = goalsCompleted;
            AllGoalsDone = allGoalsDone;
            LevelBefore = levelBefore;
            LevelAfter = levelAfter;
        }

        public static readonly ProgressNews None = new ProgressNews(0, Array.Empty<GoalKind>(), false, 1, 1);
    }

    // Stars, daily goals and the carer level (docs/care-and-growth.md, Progression). Care earns a few stars (an on-time
    // routine a little more), up to a daily cap so tapping never farms them; each of the day's three goals pays a bonus,
    // all three a little more, and a milestone a big one, outside the cap. Levels need 25 * n * (n - 1) lifetime stars,
    // so a carer reaches level 2 on the first day and level 10 in about two weeks. Stars only ever go up through care:
    // nothing is lost for a missed day, and goals simply refresh with the local calendar day.
    public static class ProgressRules
    {
        public const int DailyCareCap = 120;
        // Play (the Arcade, tap play) pays in full up to this many stars a day, then one star for every SlowPlay
        // earned (at least one a round), so grinding always pays something and never runs away.
        public const int DailyPlayCap = 150;
        public const int SlowPlay = 4;
        public const int TapsPerStar = 10;
        public const int GoalBonus = 15;
        public const int AllGoalsBonus = 20;
        public const int MilestoneBonus = 25;
        public const int OnTimeBonus = 3;
        public const int MaxLevel = 99;

        public const int PerfectBonus = 5;

        // A perfect mini-game pays a little extra, still inside the daily care cap.
        public static int StarsFor(Deed deed) =>
            deed == Deed.Photo ? 1 : deed == Deed.OnTime ? OnTimeBonus : deed == Deed.Perfect ? PerfectBonus : 2;

        public static long StarsForLevel(int level) => 25L * level * (level - 1);

        public static int LevelFor(long lifetimeStars)
        {
            var level = 1;
            while (level < MaxLevel && lifetimeStars >= StarsForLevel(level + 1))
                level++;
            return level;
        }

        // The deeds a care counted as, from its tags and the routine's reason for it.
        public static IReadOnlyList<Deed> DeedsFor(CareTags tags, CareReason reason)
        {
            var deeds = new List<Deed>(3);
            if ((tags & CareTags.Meal) != 0)
                deeds.Add(Deed.Meal);
            if ((tags & (CareTags.Play | CareTags.Walk)) != 0)
                deeds.Add(Deed.Play);
            else if ((tags & CareTags.Together) != 0)
                deeds.Add(Deed.Together);
            if ((tags & (CareTags.Hygiene | CareTags.Tidy)) != 0)
                deeds.Add(Deed.Tidy);
            if ((tags & CareTags.Bedtime) != 0)
                deeds.Add(Deed.Bedtime);
            if (reason == CareReason.MealOnTime || reason == CareReason.BedtimeOnTime || reason == CareReason.WashOnTime ||
                reason == CareReason.PlayOnTime || reason == CareReason.WalkOnTime)
                deeds.Add(Deed.OnTime);
            return deeds.AsReadOnly();
        }

        // Today's three goals: one about the routine, one about time together, one small one; the day number picks.
        public static IReadOnlyList<DailyGoal> GoalsFor(long day)
        {
            var seed = (ulong)(day * 2654435761L) ^ 0x9E3779B97F4A7C15UL;
            int Pick(int count, int salt) => (int)(((seed >> (salt * 8)) ^ (seed >> 40)) % (ulong)count);
            var routine = new[] { new DailyGoal(GoalKind.OnTime, 2, 0), new DailyGoal(GoalKind.Meals, 3, 0) };
            var together = new[] { new DailyGoal(GoalKind.Play, 2, 0), new DailyGoal(GoalKind.Together, 3, 0) };
            var small = new[] { new DailyGoal(GoalKind.Tidy, 1, 0), new DailyGoal(GoalKind.Bedtime, 1, 0), new DailyGoal(GoalKind.Photo, 1, 0) };
            return new[] { routine[Pick(2, 1)], together[Pick(2, 2)], small[Pick(3, 3)] };
        }

        // The progress on a local calendar day: a new day brings new goals and a fresh cap; stars are kept. An earlier
        // day (the clock set back, or travel west over midnight) keeps the current day's record, so changing the
        // clock never hands out a second allowance.
        public static CarerProgress On(CarerProgress progress, long day)
        {
            if (progress == null)
                throw new ArgumentNullException(nameof(progress));
            return day <= progress.Day ? progress
                : new CarerProgress(progress.Stars, progress.LifetimeStars, day, 0, GoalsFor(day), false, 0);
        }

        public static (CarerProgress Progress, ProgressNews News) Record(CarerProgress progress, long day, IReadOnlyList<Deed> deeds)
        {
            if (deeds == null)
                throw new ArgumentNullException(nameof(deeds));
            var current = On(progress, day);
            var care = 0;
            foreach (var deed in deeds)
                care += StarsFor(deed);
            care = Math.Min(care, DailyCareCap - current.CareStarsToday);

            var goals = new List<DailyGoal>(current.Goals.Count);
            var completed = new List<GoalKind>();
            foreach (var goal in current.Goals)
            {
                var count = deeds.Count(deed => Counts(goal.Kind, deed));
                var next = count > 0 ? goal.Add(count) : goal;
                if (next.Done && !goal.Done)
                    completed.Add(goal.Kind);
                goals.Add(next);
            }

            var all = goals.Count > 0 && goals.All(goal => goal.Done) && !current.BonusTaken;
            var gained = care + completed.Count * GoalBonus + (all ? AllGoalsBonus : 0);
            return Gain(current, gained, current.CareStarsToday + care, goals, current.BonusTaken || all, completed, all);
        }

        // A milestone (a baby's first steps, a cat's first pounce): a big bonus outside the cap.
        public static (CarerProgress Progress, ProgressNews News) Milestone(CarerProgress progress, long day)
        {
            var current = On(progress, day);
            return Gain(current, MilestoneBonus, current.CareStarsToday, current.Goals, current.BonusTaken, Array.Empty<GoalKind>(), false);
        }

        // Stars found in a present (Drops): outside the daily care cap.
        public static (CarerProgress Progress, ProgressNews News) Award(CarerProgress progress, long day, int stars)
        {
            var current = On(progress, day);
            return Gain(current, Math.Max(0, stars), current.CareStarsToday, current.Goals, current.BonusTaken, Array.Empty<GoalKind>(), false);
        }

        // Stars earned in play (a round of the Arcade, a full heart of taps): in full until today's play allowance is
        // used, then one for every SlowPlay earned, and at least one for any round that earned something.
        public static (CarerProgress Progress, ProgressNews News) Play(CarerProgress progress, long day, int earned,
            int cap = DailyPlayCap)
        {
            var current = On(progress, day);
            earned = Math.Max(0, earned);
            var full = Math.Min(earned, Math.Max(0, cap - current.PlayStarsToday));
            var rest = earned - full;
            var slow = rest > 0 ? Math.Max(1, rest / SlowPlay) : 0;
            return Gain(current, full + slow, current.CareStarsToday, current.Goals, current.BonusTaken, Array.Empty<GoalKind>(), false,
                current.PlayStarsToday + full);
        }

        // Play stars still paid in full today.
        public static int PlayLeft(CarerProgress progress, long day, int cap = DailyPlayCap) =>
            Math.Max(0, cap - On(progress, day).PlayStarsToday);

        private static (CarerProgress, ProgressNews) Gain(CarerProgress current, int gained, int careToday, IEnumerable<DailyGoal> goals,
            bool bonusTaken, IReadOnlyList<GoalKind> completed, bool all, int? playToday = null)
        {
            var next = new CarerProgress(current.Stars + gained, current.LifetimeStars + gained, current.Day, careToday, goals, bonusTaken,
                playToday ?? current.PlayStarsToday);
            return (next, new ProgressNews(gained, completed, all, current.Level, next.Level));
        }

        private static bool Counts(GoalKind kind, Deed deed)
        {
            switch (kind)
            {
                case GoalKind.OnTime: return deed == Deed.OnTime;
                case GoalKind.Meals: return deed == Deed.Meal;
                case GoalKind.Play: return deed == Deed.Play;
                case GoalKind.Together: return deed == Deed.Together || deed == Deed.Play;
                case GoalKind.Tidy: return deed == Deed.Tidy;
                case GoalKind.Bedtime: return deed == Deed.Bedtime;
                case GoalKind.Photo: return deed == Deed.Photo;
                default: return false;
            }
        }
    }
}
