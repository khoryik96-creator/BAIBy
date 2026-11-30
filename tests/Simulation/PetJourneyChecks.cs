using System;
using System.Collections.Generic;
using System.Linq;
using BAIby.Application;
using BAIby.Simulation.Pets;

// The pet's journey: every species has its own adventure moment; the adventure comes before the show; answers record
// them; a best friend and the golden years count; each goal once; the record round-trips.
static class PetJourneyChecks
{
    public static void Run()
    {
        foreach (Species species in Enum.GetValues(typeof(Species)))
        {
            var e = LifeEvents.Find(PetJourney.AdventureMoment(species));
            Ensure(e != null && e.HappensTo(species) && e.Choices.Count == 3 && e.Choices.All(c => c.Outcome.Contains("{0}")),
                "an adventure for every species: " + species);
        }

        Ensure(LifeEvents.Find(PetJourney.ShowMoment)?.Choices.Count == 3, "the pet show moment");
        var record = PetJourneyRecord.Empty;
        record = PetJourney.Answered(record, PetJourney.AdventureMoment(Species.Dog));
        Ensure(record.Adventure && !record.Show, "the adventure is recorded");
        record = PetJourney.Answered(record, PetJourney.ShowMoment);
        Ensure(record.Show, "the show is recorded");
        Ensure(PetJourney.Answered(record, "pet.thunder") == record, "other moments leave the journey alone");
        var (goals, after) = PetJourney.Celebrate(record, false, false);
        Ensure(goals.SequenceEqual(new[] { PetJourneyGoal.Adventure, PetJourneyGoal.PetShow }), "adventure and show celebrated");
        var (more, done) = PetJourney.Celebrate(after, true, true);
        Ensure(more.SequenceEqual(new[] { PetJourneyGoal.BestFriend, PetJourneyGoal.GoldenYears }) && done.Celebrated.Count == 4,
            "a best friend and the golden years complete the journey");
        Ensure(PetJourney.Celebrate(done, true, true).Goals.Count == 0, "each goal once");

        const string empty = "<household version=\"1\" active=\"1\"><companions>" +
            "<companion slot=\"1\" adopted=\"639028224000000000\" /></companions><celebrations /><keepsakes /></household>";
        var manifest = HouseholdManifestCodec.Decode(empty);
        Ensure(!HouseholdManifestCodec.Encode(manifest).Contains("petjourneys"), "nothing is saved before the journey");
        var back = HouseholdManifestCodec.Decode(HouseholdManifestCodec.Encode(
            manifest.WithPetJourneys(new Dictionary<int, PetJourneyRecord> { [1] = after }))).PetJourneys[1];
        Ensure(back.Adventure && back.Show && back.Celebrated.SequenceEqual(after.Celebrated), "the journey round-trips");
        Console.WriteLine("Pet journey checks passed.");
    }

    private static void Ensure(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException("Pet journey check failed: " + description);
    }
}
