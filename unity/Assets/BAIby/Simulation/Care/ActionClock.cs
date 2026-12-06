using System;
using System.Collections.Generic;

namespace BAIby.Simulation
{
    // Where a timed action stands (docs/ui-and-progression-plan.md, slice 2). Ready: go ahead. Due: its time is now.
    // Late: past its time, still worth doing. Waiting: comes round at Until. DoneToday: used up until Until (midnight).
    public enum ActionGate { Ready, Due, Late, Waiting, DoneToday }

    public sealed class ActionStatus
    {
        public ActionGate Gate { get; }
        public DateTimeOffset? Until { get; }
        public int? Left { get; }

        public ActionStatus(ActionGate gate, DateTimeOffset? until = null, int? left = null)
        {
            Gate = gate;
            Until = until;
            Left = left;
        }

        public static readonly ActionStatus Free = new ActionStatus(ActionGate.Ready);

        // The tile's little badge: "2h 10m", "Now", "Late", "2 left", "Tomorrow", or nothing.
        public string Badge(DateTimeOffset now)
        {
            switch (Gate)
            {
                case ActionGate.Due: return "Now";
                case ActionGate.Late: return "Late";
                case ActionGate.Waiting: return Until.HasValue ? ActionClock.Countdown(Until.Value - now) : string.Empty;
                case ActionGate.DoneToday: return Until.HasValue ? ActionClock.Countdown(Until.Value - now) : "Tomorrow";
                default: return Left.HasValue ? $"{Left.Value} left" : string.Empty;
            }
        }
    }

    // Pure timers for the screen: every limit a player meets shows how long until it comes round.
    public static class ActionClock
    {
        // "2h 10m", "45m", "1m" (anything under a minute); a day or more reads "1d 3h".
        public static string Countdown(TimeSpan left)
        {
            if (left <= TimeSpan.Zero)
                return "1m";
            var minutes = (int)Math.Ceiling(left.TotalMinutes);
            if (minutes >= 24 * 60)
                return $"{minutes / (24 * 60)}d {minutes / 60 % 24}h";
            return minutes >= 60 ? $"{minutes / 60}h {minutes % 60}m" : $"{minutes}m";
        }

        // Local midnight after now: when goals, the care-star allowance and photos start again.
        public static DateTimeOffset NextDay(DateTimeOffset now) =>
            new DateTimeOffset(now.Date.AddDays(1), now.Offset);

        // Meals from today's routine: Late for an overdue meal, Due for an open one, else Waiting for the next to
        // open. With no meal left today it is Ready (feeding is never blocked, only timed).
        public static ActionStatus Meal(IReadOnlyList<RoutineSlot> slots, DateTimeOffset now)
        {
            if (slots == null)
                return ActionStatus.Free;
            RoutineSlot next = null;
            var due = false;
            foreach (var slot in slots)
            {
                if (!IsMeal(slot.Kind))
                    continue;
                if (slot.State == RoutineSlotState.Overdue)
                    return new ActionStatus(ActionGate.Late);
                if (slot.State == RoutineSlotState.Due)
                    due = true;
                else if ((slot.State == RoutineSlotState.Later || slot.State == RoutineSlotState.Excused) && slot.Open > now &&
                         (next == null || slot.Open < next.Open))
                    next = slot;
            }

            if (due)
                return new ActionStatus(ActionGate.Due);
            return next == null ? ActionStatus.Free : new ActionStatus(ActionGate.Waiting, next.Open);
        }

        // Photos: so many left today, or none until the little one's next day of age (backAt, from NextAgeDay), which
        // is when JournalRules.PhotosLeft counts afresh; midnight when no such instant is given.
        public static ActionStatus Photos(int left, DateTimeOffset now, DateTimeOffset? backAt = null) =>
            left > 0 ? new ActionStatus(ActionGate.Ready, left: left)
                : new ActionStatus(ActionGate.DoneToday, backAt.HasValue && backAt.Value > now ? backAt.Value : NextDay(now));

        // The instant the next whole day of age starts, for an age measured at a checkpoint: photos are counted per day
        // of age (JournalRules.DayOf), which turns at the time of day the companion arrived, not at midnight.
        public static DateTimeOffset NextAgeDay(DateTimeOffset checkpoint, TimeSpan age, DateTimeOffset now)
        {
            var ageTicks = Math.Max(0, age.Ticks);
            var elapsed = Math.Max(0, (now - checkpoint).Ticks);
            var ageNow = ageTicks > long.MaxValue - elapsed ? long.MaxValue : ageTicks + elapsed;
            var intoDay = ageNow % TimeSpan.TicksPerDay;
            return now + TimeSpan.FromTicks(TimeSpan.TicksPerDay - intoDay);
        }

        // The everyday present: Ready when it is on the floor, else Waiting until it comes.
        public static ActionStatus Present(bool ready, DateTimeOffset nextAt, DateTimeOffset now) =>
            ready || nextAt <= now ? new ActionStatus(ActionGate.Ready) : new ActionStatus(ActionGate.Waiting, nextAt);

        // Care stars: earned until the day's allowance is full, then DoneToday until midnight.
        public static ActionStatus CareStars(int earnedToday, int cap, DateTimeOffset now) =>
            earnedToday >= cap
                ? new ActionStatus(ActionGate.DoneToday, NextDay(now))
                : new ActionStatus(ActionGate.Ready, left: cap - earnedToday);

        private static bool IsMeal(RoutineSlotKind kind) =>
            kind == RoutineSlotKind.MorningMeal || kind == RoutineSlotKind.AfternoonMeal || kind == RoutineSlotKind.EveningMeal;
    }
}
