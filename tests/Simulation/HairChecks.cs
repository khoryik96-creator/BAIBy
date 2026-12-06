using System;
using BAIby.Application;
using BAIby.Simulation;

// Hair grows (HairCare): short after a haircut, growing out from day three, ready for the next haircut from day ten;
// a new baby's hair is already growing out; the household keeps the haircut (in the trims record) across a reopen.
static class HairChecks
{
    private static readonly DateTimeOffset Cut = new DateTimeOffset(2026, 3, 1, 9, 0, 0, TimeSpan.Zero);

    public static void Run()
    {
        Ensure(HairCare.StateOf(Cut, Cut.AddDays(1)) == HairGrowth.FreshTrim, "short just after a haircut");
        Ensure(HairCare.StateOf(Cut, Cut.AddDays(3)) == HairGrowth.GrowingOut, "growing out from day three");
        Ensure(HairCare.StateOf(Cut, Cut.AddDays(9.9)) == HairGrowth.GrowingOut &&
               HairCare.StateOf(Cut, Cut.AddDays(10)) == HairGrowth.ReadyForTrim, "ready for a haircut from day ten");
        Ensure(HairCare.StateOf(Cut, Cut.AddDays(-3)) == HairGrowth.FreshTrim, "a clock set back grows nothing");
        Ensure(!HairCare.CanCut(Cut, Cut.AddDays(5)) && HairCare.CanCut(Cut, Cut.AddDays(11)), "a haircut only once it is long");
        Ensure(HairCare.DaysUntilReady(Cut, Cut.AddDays(4)) == 6 && HairCare.DaysUntilReady(Cut, Cut.AddDays(12)) == 0,
            "days until the next haircut");
        Ensure(HairCare.StateOf(HairCare.FirstCut(Cut), Cut) == HairGrowth.GrowingOut, "a new baby's hair is growing out");

        var game = new BabySimulation(TimeSpan.FromDays(3), TimeSpan.FromHours(4), TimeSpan.FromDays(7), TimeSpan.FromDays(12));
        var now = Cut;
        var store = new MemoryHouseholdStore();
        var household = new HouseholdSession(game, store, () => now);
        var mia = household.Adopt("Mia");
        Ensure(household.HairOf(mia.Slot) == HairGrowth.GrowingOut, "Mia arrives with hair growing out");
        Ensure(!household.CutHair(mia.Slot), "no haircut while it is still growing out");
        now = now.AddDays(HairCare.ReadyDays - HairCare.StartDays + 0.5);
        Ensure(household.HairOf(mia.Slot) == HairGrowth.ReadyForTrim, "ready for a haircut after about a week");
        Ensure(household.CutHair(mia.Slot), "a haircut");
        Ensure(household.HairOf(mia.Slot) == HairGrowth.FreshTrim, "short and neat after it");
        var reopened = new HouseholdSession(game, store, () => now);
        Ensure(reopened.HairOf(mia.Slot) == HairGrowth.FreshTrim, "the haircut is kept across a reopen");
        Console.WriteLine("Hair checks passed.");
    }

    private static void Ensure(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException("Hair check failed: " + description);
    }
}
