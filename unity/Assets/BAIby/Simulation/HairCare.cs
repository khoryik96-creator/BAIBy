using System;

namespace BAIby.Simulation
{
    // How a little one's hair looks now: just cut (short and neat), growing out (the everyday look), or ready for a
    // haircut (long, a little wild).
    public enum HairGrowth { FreshTrim = 0, GrowingOut = 1, ReadyForTrim = 2 }

    // Hair grows (a believable little detail, like a pet's coat in CoatCare): a few days after a haircut it is growing
    // out again, and after about ten it is ready for the next one. A new baby's hair is already part grown. Pure: the
    // household keeps when each little one last had a haircut (otherwise it counts from before the adoption).
    public static class HairCare
    {
        // Days after a haircut until the hair is growing out, and until it is ready for the next one.
        public const int FreshDays = 3;
        public const int ReadyDays = 10;
        // A new baby's hair counts as cut this many days before the adoption: growing out, not freshly cut.
        public const int StartDays = 4;

        public static DateTimeOffset FirstCut(DateTimeOffset adopted) =>
            adopted.UtcTicks > TimeSpan.FromDays(StartDays).Ticks ? adopted - TimeSpan.FromDays(StartDays) : adopted;

        public static HairGrowth StateOf(DateTimeOffset cut, DateTimeOffset now)
        {
            var days = now <= cut ? 0 : (now - cut).TotalDays;
            return days >= ReadyDays ? HairGrowth.ReadyForTrim : days >= FreshDays ? HairGrowth.GrowingOut : HairGrowth.FreshTrim;
        }

        // A haircut is offered once the hair is ready for one.
        public static bool CanCut(DateTimeOffset cut, DateTimeOffset now) => StateOf(cut, now) == HairGrowth.ReadyForTrim;

        // Whole days until the hair is ready for a haircut (0 when it already is).
        public static int DaysUntilReady(DateTimeOffset cut, DateTimeOffset now)
        {
            var left = ReadyDays - Math.Max(0, (now - cut).TotalDays);
            return left <= 0 ? 0 : (int)Math.Ceiling(left);
        }
    }
}
