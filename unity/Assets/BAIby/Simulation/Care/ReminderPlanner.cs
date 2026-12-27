using System;
using System.Collections.Generic;
using System.Linq;

namespace BAIby.Simulation
{
    // One companion as the reminder planner sees it: its name and its care record (routine, preset, wake time, offset,
    // Away mode and today's moments). A pet with a trip ahead comes twice: with its record as it is, up to the moment it
    // sets off, and from then on with its record as it will be when it is home, and with that moment. One that is out
    // already is only the second.
    public sealed class ReminderCompanion
    {
        public string Name { get; }
        public CareRecord Care { get; }
        public DateTimeOffset? LeavesAt { get; }
        public DateTimeOffset? HomeAt { get; }

        public ReminderCompanion(string name, CareRecord care, DateTimeOffset? leavesAt = null, DateTimeOffset? homeAt = null)
        {
            Name = string.IsNullOrWhiteSpace(name) ? throw new ArgumentException("A companion needs a name.", nameof(name)) : name;
            Care = care ?? throw new ArgumentNullException(nameof(care));
            if (homeAt.HasValue && !(homeAt > leavesAt))
                throw new ArgumentException("A trip starts before it ends.", nameof(homeAt));
            LeavesAt = leavesAt;
            HomeAt = homeAt;
        }

        // Whether this is its record for that time.
        internal bool Tells(DateTimeOffset at) => !LeavesAt.HasValue || (at >= LeavesAt) == HomeAt.HasValue;
    }

    public sealed class Reminder
    {
        public DateTimeOffset At { get; }
        public CareMoment Moment { get; }
        public string Text { get; }
        // A pet coming home from a trip (docs/pet-trips.md), which is no moment of the routine.
        public bool IsTrip { get; private set; }
        // A kitten or a puppy that has come (docs/families.md), which is no moment either.
        public bool IsBaby { get; private set; }
        public bool IsNews => IsTrip || IsBaby;

        public Reminder(DateTimeOffset at, CareMoment moment, string text)
        {
            At = at;
            Moment = moment;
            Text = text ?? throw new ArgumentNullException(nameof(text));
        }

        public static Reminder HomeAgain(DateTimeOffset at, string name) =>
            new Reminder(at, CareMoment.Afternoon, $"{name} is home with a full bag") { IsTrip = true };

        // `kind`: "kitten" or "puppy".
        public static Reminder BabyIsHere(DateTimeOffset at, string kind) =>
            new Reminder(at, CareMoment.Morning, $"Your {kind} is here! Who is under the blanket?") { IsBaby = true };
    }

    // Plans the household's opt-in reminders (docs/care-and-growth.md, Notifications). Local and off by default; the
    // player picks at most two moments, and each picked moment is one reminder a day for the whole household, 30
    // minutes after its window opens and only if it is not done yet. Plans reach 48 hours ahead, so a player who
    // stops opening the app hears nothing after two days. Nothing in Away mode, during a nap block or in quiet hours.
    // The copy only observes the routine ("Breakfast time for Mia"); consequences are shown in the game, never here.
    public static class ReminderPlanner
    {
        public const int MaxPerDay = 2;
        public static readonly TimeSpan Horizon = TimeSpan.FromHours(48);
        public static readonly TimeSpan AfterOpen = TimeSpan.FromMinutes(30);
        // A trip that comes home outside these local hours (the clock's time zone moved) tells nobody. A baby waits to be met,
        // so its note waits for the morning.
        private static readonly TimeSpan HomeFrom = TimeSpan.FromHours(7);
        private static readonly TimeSpan HomeUntil = TimeSpan.FromHours(20);
        private static readonly TimeSpan InTheMorning = TimeSpan.FromHours(8);

        // Moments a player can pick, in the order Grown-ups lists them.
        public static readonly IReadOnlyList<CareMoment> Choices =
            new[] { CareMoment.Morning, CareMoment.Afternoon, CareMoment.Evening, CareMoment.Bedtime };

        // Words a reminder must never use (a check scans every phrase).
        public static readonly IReadOnlyList<string> BannedWords =
            new[] { "crying", "cries", "sick", "lonely", "forgot", "hungry", "sad", "miss", "hurry", "neglect", "starv" };

        // When a baby that comes at this local time is told: then, or the next morning when that is in the evening or at night.
        public static DateTimeOffset BabyNoteAt(DateTimeOffset comes)
        {
            var time = comes.TimeOfDay;
            return time >= HomeFrom && time <= HomeUntil ? comes
                : new DateTimeOffset(comes.Date + InTheMorning, comes.Offset).AddDays(time > HomeUntil ? 1 : 0);
        }

        // `home`: a pet coming home from a trip, and `baby`: a kitten or puppy on its way, when a grown-up asked for that note.
        // Each counts as one of the day's two, and comes first.
        public static IReadOnlyList<Reminder> Plan(DateTimeOffset now, IReadOnlyList<ReminderCompanion> companions,
            IReadOnlyCollection<CareMoment> picked, Reminder home = null, Reminder baby = null)
        {
            if (companions == null)
                throw new ArgumentNullException(nameof(companions));
            if (picked == null)
                throw new ArgumentNullException(nameof(picked));
            var moments = picked.Distinct().Where(m => Choices.Contains(m)).OrderBy(Rank).Take(MaxPerDay).ToList();
            // Whoever is out comes last: its moments wait until it is home.
            companions = companions.OrderBy(c => c.HomeAt.HasValue).ToList();
            var end = now + Horizon;
            if (home != null && (home.At <= now || home.At > end || home.At.TimeOfDay < HomeFrom || home.At.TimeOfDay > HomeUntil))
                home = null;
            if (baby != null && (baby.At <= now || baby.At > end || companions.Count > 0 && companions.All(c => c.Care.IsAwayAt(baby.At))))
                baby = null;
            if (moments.Count == 0 && home == null && baby == null || companions.Count == 0)
                return Array.Empty<Reminder>();

            // (local date of the first companion's calendar, moment) -> earliest instant and the companions it names.
            var planned = new Dictionary<(DateTime Day, CareMoment Moment), (DateTimeOffset At, List<string> Names, List<CareTags> Cores)>();
            foreach (var companion in companions)
            {
                var care = companion.Care;
                // Day 0 is the care day now falls in (it runs to 04:00 the next morning), not the calendar date: just
                // after midnight the record still holds the evening's statuses, and the morning ahead is day 1. A
                // record left on an earlier care day has nothing settled for today yet.
                var careDay = RoutineCalendar.CareDayOf(now.UtcTicks, care.Offset, CareTunables.Default.DayStart);
                var behind = care.CareDay < careDay;
                var today = RoutineCalendar.CalendarDate(careDay);
                // The day its record is about: today, or the day of its trip.
                var own = companion.HomeAt.HasValue ? care.CareDay - careDay : 0;
                for (int day = 0; day <= 2; day++)
                {
                    var preset = day <= own && !behind ? care.Preset : care.NextPreset;
                    var wake = day <= own && !behind ? care.WakeTime : care.NextWakeTime;
                    var windows = RoutineCalendar.Windows(care.Routine, preset, wake);
                    foreach (var moment in moments)
                    {
                        var window = windows.FirstOrDefault(w => w.Moment == moment && !w.Nap);
                        if (window == null)
                            continue;
                        if (day == own && !behind && care.StatusOf(moment) != MomentStatus.Pending)
                            continue;
                        var date = today.AddDays(day);
                        var at = new DateTimeOffset(date + window.Open + AfterOpen, care.Offset);
                        if (!companion.Tells(at))
                            continue;
                        // Out on a trip then: a note of its own once it is home, while the moment is still open, unless its
                        // coming home is a note already.
                        var isOut = companion.HomeAt > at;
                        if (isOut && home != null)
                            continue;
                        if (isOut)
                            at = companion.HomeAt.Value;
                        if (at <= now || at > end || at >= new DateTimeOffset(date + window.LateUntil, care.Offset))
                            continue;
                        if (care.IsAwayAt(at) || IsQuiet(care, preset, wake, at))
                            continue;
                        var key = (date, moment);
                        if (!planned.TryGetValue(key, out var entry))
                            entry = (at, new List<string>(), new List<CareTags>());
                        else if (isOut)
                            continue;
                        if (at < entry.At)
                            entry.At = at;
                        if (!entry.Names.Contains(companion.Name))
                            entry.Names.Add(companion.Name);
                        entry.Cores.Add(window.Core);
                        planned[key] = entry;
                    }
                }
            }

            var reminders = planned
                .Select(p => new Reminder(p.Value.At, p.Key.Moment, Phrase(p.Key.Moment, p.Value.Cores, p.Value.Names)))
                .ToList();
            if (home != null)
                reminders.Add(home);
            if (baby != null)
                reminders.Add(baby);
            // At most two a day, whatever mix of calendars the household keeps.
            return reminders
                .OrderByDescending(r => r.IsNews)
                .ThenBy(r => r.At)
                .GroupBy(r => r.At.ToOffset(companions[0].Care.Offset).Date)
                .SelectMany(g => g.Take(MaxPerDay))
                .OrderBy(r => r.At)
                .ToList()
                .AsReadOnly();
        }

        public static string Phrase(CareMoment moment, IReadOnlyList<CareTags> cores, IReadOnlyList<string> names)
        {
            if (names == null || names.Count == 0)
                throw new ArgumentException("A reminder names someone.", nameof(names));
            var who = names.Count == 1 ? names[0]
                : string.Join(", ", names.Take(names.Count - 1)) + " and " + names[names.Count - 1];
            var kinds = cores.Distinct().ToList();
            if (kinds.Count != 1)
                return $"Check-in time for {who}";
            switch (kinds[0])
            {
                case CareTags.Meal:
                    return moment == CareMoment.Morning ? $"Breakfast time for {who}"
                        : moment == CareMoment.Afternoon ? $"Snack time for {who}"
                        : $"Dinner time for {who}";
                case CareTags.Walk: return $"Walk time for {who}";
                case CareTags.Play: return $"Playtime for {who}";
                case CareTags.Bedtime: return $"Bedtime for {who}";
                default: return $"Check-in time for {who}";
            }
        }

        private static bool IsQuiet(CareRecord care, RoutinePreset preset, TimeSpan wake, DateTimeOffset at)
        {
            var night = RoutineCalendar.Night(care.Routine, preset, wake);
            var time = at.ToOffset(care.Offset).TimeOfDay;
            return night.Start <= night.End
                ? time >= night.Start && time < night.End
                : time >= night.Start || time < night.End;
        }

        private static int Rank(CareMoment moment)
        {
            for (int i = 0; i < Choices.Count; i++)
                if (Choices[i] == moment)
                    return i;
            return Choices.Count;
        }
    }
}
