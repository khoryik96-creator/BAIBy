using System;
using System.Linq;
using BAIby.Application;
using BAIby.Simulation;

// The Journey: badge tallies, three tiers each waiting for a claim, the days-in-a-row streak with its day-7 bonus,
// nothing ever taken away, and the save.
static class JourneyChecks
{
    public static void Run()
    {
        var record = JourneyRecord.Empty;
        for (var i = 0; i < 9; i++)
            record = Journey.Tally(record, BadgeKind.Meals);
        Ensure(Journey.Reached(record, BadgeKind.Meals) == 0 && !Journey.CanClaim(record, BadgeKind.Meals), "9 meals: no badge yet");
        record = Journey.Tally(record, BadgeKind.Meals);
        Ensure(Journey.CanClaim(record, BadgeKind.Meals) && Journey.Claimable(record) == 1, "10 meals: bronze waits for a claim");
        var (claimed, stars) = Journey.Claim(record, BadgeKind.Meals);
        Ensure(stars == Journey.TierStars[0] && claimed.ClaimedOf(BadgeKind.Meals) == 1 && !Journey.CanClaim(claimed, BadgeKind.Meals),
            "a claim pays once");
        Ensure(Journey.Claim(claimed, BadgeKind.Meals).Stars == 0, "nothing more to claim");
        var big = Journey.Tally(claimed, BadgeKind.Meals, 600);
        Ensure(Journey.Reached(big, BadgeKind.Meals) == 3, "gold at 500");
        var (silver, s2) = Journey.Claim(big, BadgeKind.Meals);
        var (gold, s3) = Journey.Claim(silver, BadgeKind.Meals);
        Ensure(s2 == 25 && s3 == 50 && !Journey.CanClaim(gold, BadgeKind.Meals), "tiers are claimed one at a time");
        Ensure(Journey.Tally(record, BadgeKind.Streak, 5) == record, "the streak badge counts the best run, not tallies");

        var day = 1000L;
        var run = JourneyRecord.Empty;
        var bonus = 0;
        for (var i = 0; i < 7; i++)
        {
            var step = Journey.NoteDay(run, day + i);
            run = step.Record;
            bonus += step.BonusStars;
            Ensure(Journey.NoteDay(run, day + i).Record == run, "a second care the same day changes nothing");
        }

        Ensure(run.Streak == 7 && run.Best == 7 && bonus == Journey.StreakBonusStars, "seven days in a row pay the bonus once");
        Ensure(Journey.WeekDots(run, day + 6) == 7 && Journey.WeekDots(run, day + 7) == 7, "a full week of dots, still alive tomorrow");
        Ensure(Journey.CanClaim(run, BadgeKind.Streak) && Journey.Reached(run, BadgeKind.Streak) == 2, "3 and 7 days in a row are badges");
        var gap = Journey.NoteDay(run, day + 9).Record;
        Ensure(gap.Streak == 1 && gap.Best == 7 && Journey.Reached(gap, BadgeKind.Streak) == 2, "a gap starts the run again; the best stays");
        Ensure(Journey.WeekDots(run, day + 9) == 0, "a lapsed run shows no dots");
        Ensure(Journey.NoteDay(gap, day + 3).Record == gap, "an earlier day changes nothing");
        var eighth = Journey.NoteDay(run, day + 7);
        Ensure(eighth.Record.Streak == 8 && eighth.BonusStars == 0 && Journey.WeekDots(eighth.Record, day + 7) == 1, "day 8 starts a new week");

        const string empty = "<household version=\"1\" active=\"1\"><companions>" +
            "<companion slot=\"1\" adopted=\"639028224000000000\" /></companions><celebrations /><keepsakes /></household>";
        var manifest = HouseholdManifestCodec.Decode(empty);
        Ensure(!HouseholdManifestCodec.Encode(manifest).Contains("journey"), "nothing saved before the journey starts");
        var saved = Journey.Tally(gap, BadgeKind.Arcade, 4);
        var payload = HouseholdManifestCodec.Encode(manifest.WithJourney(saved));
        var back = HouseholdManifestCodec.Decode(payload).Journey;
        Ensure(back.Counts.SequenceEqual(saved.Counts) && back.Claimed.SequenceEqual(saved.Claimed) && back.LastDay == saved.LastDay &&
               back.Streak == saved.Streak && back.Best == saved.Best, "the journey round-trips: " + payload);
        var bad = HouseholdManifestCodec.Decode(payload.Replace("best=\"7\"", "best=\"x\"")).Journey;
        Ensure(bad.Best == bad.Streak, "a bad best reads as the run");
        var game = new BabySimulation(TimeSpan.FromDays(3), TimeSpan.FromHours(4), TimeSpan.FromDays(7), TimeSpan.FromDays(12));
        var newborn = game.Adopt("Mia", new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        Ensure(LifeStages.BabyIndex(newborn, false) == 0 && LifeStages.Baby[0] == "Newborn" && LifeStages.Baby.Count == 9,
            "a newborn starts the life path");
        Ensure(LifeStages.BabyNext(4).Contains("day 35") && LifeStages.BabyNext(8) == "All grown up!", "what comes next");
        Ensure(LifeStages.PetNext(1).Contains("day 150"), "a pet's golden years");
        Console.WriteLine("Journey checks passed.");
    }

    private static void Ensure(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException("Journey check failed: " + description);
    }
}
