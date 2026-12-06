using System;
using System.Collections.Generic;
using BAIby.Simulation;

// Visible timers (ActionClock): every limit shows when it comes round, and nothing is ever blocked by a meal timer.
static class ActionClockChecks
{
    private static readonly DateTimeOffset Now = new DateTimeOffset(2026, 3, 1, 9, 30, 0, TimeSpan.FromHours(8));

    public static void Run()
    {
        Ensure(ActionClock.Countdown(TimeSpan.FromMinutes(130)) == "2h 10m", "hours and minutes");
        Ensure(ActionClock.Countdown(TimeSpan.FromMinutes(45)) == "45m", "minutes only");
        Ensure(ActionClock.Countdown(TimeSpan.FromSeconds(20)) == "1m", "under a minute reads 1m");
        Ensure(ActionClock.Countdown(TimeSpan.Zero) == "1m", "never 0m");
        Ensure(ActionClock.Countdown(TimeSpan.FromHours(27)) == "1d 3h", "a day or more");
        Ensure(ActionClock.NextDay(Now) == new DateTimeOffset(2026, 3, 2, 0, 0, 0, TimeSpan.FromHours(8)), "local midnight");

        Slot Meal(RoutineSlotKind kind, RoutineSlotState state, int openHour) =>
            new Slot(kind, state, openHour);
        var later = new[] { Meal(RoutineSlotKind.MorningMeal, RoutineSlotState.OnTime, 7), Meal(RoutineSlotKind.AfternoonMeal, RoutineSlotState.Later, 12),
            Meal(RoutineSlotKind.EveningMeal, RoutineSlotState.Later, 17), Meal(RoutineSlotKind.Play, RoutineSlotState.Later, 10) };
        var waiting = ActionClock.Meal(Slots(later), Now);
        Ensure(waiting.Gate == ActionGate.Waiting && waiting.Badge(Now) == "2h 30m", "the next meal counts down from the earliest window (play ignored)");
        var due = ActionClock.Meal(Slots(new[] { Meal(RoutineSlotKind.MorningMeal, RoutineSlotState.Due, 9), Meal(RoutineSlotKind.EveningMeal, RoutineSlotState.Later, 17) }), Now);
        Ensure(due.Gate == ActionGate.Due && due.Badge(Now) == "Now", "an open meal is now");
        var late = ActionClock.Meal(Slots(new[] { Meal(RoutineSlotKind.MorningMeal, RoutineSlotState.Overdue, 6), Meal(RoutineSlotKind.AfternoonMeal, RoutineSlotState.Due, 9) }), Now);
        Ensure(late.Gate == ActionGate.Late && late.Badge(Now) == "Late", "a late meal wins over an open one");
        Ensure(ActionClock.Meal(Slots(new[] { Meal(RoutineSlotKind.EveningMeal, RoutineSlotState.OnTime, 17) }), Now).Gate == ActionGate.Ready,
            "with every meal done, feeding is simply ready");
        Ensure(ActionClock.Meal(null, Now).Gate == ActionGate.Ready, "no routine, no timer");

        Ensure(ActionClock.Photos(2, Now).Badge(Now) == "2 left", "photos left today");
        var noPhotos = ActionClock.Photos(0, Now);
        Ensure(noPhotos.Gate == ActionGate.DoneToday && noPhotos.Badge(Now) == "14h 30m", "no photos left counts to midnight");
        // Photos are counted per day of age, which turns at the time of day the little one arrived (here 15:00).
        var checkpoint = Now.AddHours(-1);
        var age = TimeSpan.FromDays(2) + TimeSpan.FromHours(17.5);
        var backAt = ActionClock.NextAgeDay(checkpoint, age, Now);
        Ensure(backAt == Now.AddHours(5.5), "the next day of age starts 6.5 hours after the checkpoint age (got " + backAt + ")");
        Ensure(ActionClock.Photos(0, Now, backAt).Until == backAt, "no photos left counts to the next day of age");
        Ensure(ActionClock.Photos(0, Now, Now.AddHours(-1)).Until == ActionClock.NextDay(Now), "a stale instant falls back to midnight");

        Ensure(ActionClock.Present(true, Now.AddHours(1), Now).Gate == ActionGate.Ready, "a present on the floor is ready");
        var present = ActionClock.Present(false, Now.AddMinutes(75), Now);
        Ensure(present.Gate == ActionGate.Waiting && present.Badge(Now) == "1h 15m", "the next present counts down");
        Ensure(ActionClock.Present(false, Now.AddMinutes(-1), Now).Gate == ActionGate.Ready, "a present that is due is ready");

        var stars = ActionClock.CareStars(40, ProgressRules.DailyCareCap, Now);
        Ensure(stars.Gate == ActionGate.Ready && stars.Left == ProgressRules.DailyCareCap - 40, "care stars left today");
        var full = ActionClock.CareStars(ProgressRules.DailyCareCap, ProgressRules.DailyCareCap, Now);
        Ensure(full.Gate == ActionGate.DoneToday && full.Until == ActionClock.NextDay(Now), "a full allowance comes back at midnight");
    }

    private sealed class Slot
    {
        public Slot(RoutineSlotKind kind, RoutineSlotState state, int openHour)
        {
            Kind = kind;
            State = state;
            OpenHour = openHour;
        }

        public RoutineSlotKind Kind { get; }
        public RoutineSlotState State { get; }
        public int OpenHour { get; }
    }

    private static IReadOnlyList<RoutineSlot> Slots(IEnumerable<Slot> slots)
    {
        var list = new List<RoutineSlot>();
        foreach (var slot in slots)
        {
            var open = new DateTimeOffset(Now.Year, Now.Month, Now.Day, slot.OpenHour, 0, 0, Now.Offset);
            list.Add(new RoutineSlot(slot.Kind, slot.State, open, open.AddHours(1), open.AddHours(2)));
        }

        return list;
    }

    private static void Ensure(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException("Action clock check failed: " + description);
    }
}
