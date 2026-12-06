using System;
using BAIby.Application;
using BAIby.Simulation;

// Hello gifts (VisitGifts): one gift on each day you visit, a paw stamped for each, 4 to 9 stars and a big 25 for the
// seventh paw; days away lose nothing; the household keeps the card across a reopen and undoes it if the save fails.
static class VisitChecks
{
    private static readonly DateTimeOffset Start = new DateTimeOffset(2026, 3, 1, 9, 0, 0, TimeSpan.Zero);

    public static void Run()
    {
        var card = VisitCard.Empty;
        Ensure(VisitGifts.Ready(card, 10), "a fresh card has a gift waiting");
        var total = 0;
        for (var day = 1; day <= 7; day++)
        {
            var (next, gift) = VisitGifts.Open(card, 10 + day * 3); // every third day: gaps never matter
            Ensure(gift.Stamp == day && gift.Stars == (day == 7 ? 25 : 3 + day), "paw " + day + " pays " + gift.Stars);
            Ensure(gift.CardDone == (day == 7), "the seventh paw completes the card");
            var (again, none) = VisitGifts.Open(next, 10 + day * 3);
            Ensure(none.Stars == 0 && again == next && !VisitGifts.Ready(next, 10 + day * 3), "one gift a day");
            total += gift.Stars;
            card = next;
        }

        Ensure(total == 4 + 5 + 6 + 7 + 8 + 9 + 25, "a whole card pays " + total);
        Ensure(card.Stamps == 0 && card.Cards == 1, "a fresh card after the seventh paw");
        Ensure(!VisitGifts.Ready(card, card.LastDay - 5), "a clock set back finds no new gift");
        Ensure(new VisitCard(1, 99, -3).Stamps == 6 && new VisitCard(1, 99, -3).Cards == 0, "saved numbers are kept in range");

        var game = new BabySimulation(TimeSpan.FromDays(3), TimeSpan.FromHours(4), TimeSpan.FromDays(7), TimeSpan.FromDays(12));
        var now = Start;
        var store = new MemoryHouseholdStore();
        var household = new HouseholdSession(game, store, () => now);
        Ensure(!household.VisitGiftReady, "no gift before there is anyone to visit");
        household.Adopt("Mia");
        Ensure(household.VisitGiftReady, "the first visit has a gift");
        var stars = household.Progress.Stars;
        var first = household.OpenVisitGift();
        Ensure(first.Stamp == 1 && household.Progress.Stars == stars + 4, "the first gift stamps a paw and pays 4 stars");
        Ensure(!household.VisitGiftReady && household.OpenVisitGift().Stars == 0, "only one gift today");
        now = now.AddDays(5);
        Ensure(household.VisitGiftReady, "a gift waits after days away");
        store.FailManifestWrites = true;
        var threw = false;
        try { household.OpenVisitGift(); }
        catch (InvalidOperationException) { threw = true; }
        catch (System.IO.IOException) { threw = true; }
        store.FailManifestWrites = false;
        Ensure(threw && household.VisitGiftReady && household.Visits.Stamps == 1, "a failed save keeps the gift waiting");
        Ensure(household.OpenVisitGift().Stamp == 2, "the second paw, not a reset");
        var reopened = new HouseholdSession(game, store, () => now);
        Ensure(reopened.Visits.Stamps == 2 && !reopened.VisitGiftReady, "the card is kept across a reopen");
        Console.WriteLine("Visit checks passed.");
    }

    private static void Ensure(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException("Visit check failed: " + description);
    }
}
