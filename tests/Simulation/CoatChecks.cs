using System;
using System.Collections.Generic;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

// Fur grows (CoatCare): long coats grow out in about two weeks, short ones in about a month, a Sphynx never; a trim is
// offered once a coat is fluffy, and the household keeps when each pet was last trimmed.
static class CoatChecks
{
    private static readonly DateTimeOffset Trimmed = new DateTimeOffset(2026, 3, 1, 9, 0, 0, TimeSpan.Zero);

    public static void Run()
    {
        Ensure(CoatCare.LengthOf(PetBreed.Poodle) == CoatLength.Long && CoatCare.LengthOf(PetBreed.Corgi) == CoatLength.Medium &&
               CoatCare.LengthOf(PetBreed.Beagle) == CoatLength.Short && CoatCare.LengthOf(PetBreed.Sphynx) == CoatLength.Hairless,
            "each breed has its coat length");
        Ensure(!CoatCare.NeedsTrims(PetBreed.Goldfish) && !CoatCare.NeedsTrims(PetBreed.Sphynx), "fish and a Sphynx need no trims");
        foreach (PetBreed breed in Enum.GetValues(typeof(PetBreed)))
        {
            var species = PetIds.SpeciesOf(breed);
            Ensure(CoatCare.NeedsTrims(breed) == ((species == Species.Cat || species == Species.Dog) && breed != PetBreed.Sphynx),
                "only cats and dogs with fur are trimmed: " + breed);
        }

        Ensure(CoatCare.StateOf(PetBreed.Golden, Trimmed, Trimmed.AddDays(5)) == CoatState.Neat, "neat for the first days");
        Ensure(CoatCare.StateOf(PetBreed.Golden, Trimmed, Trimmed.AddDays(9)) == CoatState.Fluffy, "a long coat is fluffy by day nine");
        Ensure(CoatCare.StateOf(PetBreed.Golden, Trimmed, Trimmed.AddDays(14)) == CoatState.Overgrown, "and grown out in two weeks");
        Ensure(CoatCare.StateOf(PetBreed.DomesticShorthair, Trimmed, Trimmed.AddDays(14)) == CoatState.Neat &&
               CoatCare.StateOf(PetBreed.DomesticShorthair, Trimmed, Trimmed.AddDays(30)) == CoatState.Overgrown,
            "a short coat takes about a month");
        Ensure(CoatCare.StateOf(PetBreed.Sphynx, Trimmed, Trimmed.AddDays(400)) == CoatState.Neat, "a Sphynx is always neat");
        Ensure(!CoatCare.CanTrim(PetBreed.Golden, Trimmed, Trimmed.AddDays(3)) && CoatCare.CanTrim(PetBreed.Golden, Trimmed, Trimmed.AddDays(10)),
            "a trim once it is getting fluffy");
        Ensure(CoatCare.DaysUntilFluffy(PetBreed.Golden, Trimmed, Trimmed.AddDays(1)) == 8 &&
               CoatCare.DaysUntilFluffy(PetBreed.Golden, Trimmed, Trimmed.AddDays(20)) == 0, "days until fluffy");
        Ensure(CoatCare.Growth(PetBreed.Golden, Trimmed, Trimmed.AddDays(-2)) == 0, "a clock set back grows nothing");

        const string empty = "<household version=\"1\" active=\"1\"><companions>" +
            "<companion slot=\"1\" adopted=\"639028224000000000\" /></companions><celebrations /><keepsakes /></household>";
        var manifest = HouseholdManifestCodec.Decode(empty);
        Ensure(!HouseholdManifestCodec.Encode(manifest).Contains("trims"), "nothing is saved before the first trim");
        var payload = HouseholdManifestCodec.Encode(manifest.WithTrims(new Dictionary<int, long> { [1] = Trimmed.UtcTicks }));
        var back = HouseholdManifestCodec.Decode(payload);
        Ensure(back.Trims.Count == 1 && back.Trims[1] == Trimmed.UtcTicks, "a trim round-trips");
        var broken = payload.Replace(Trimmed.UtcTicks.ToString(), "soon");
        Ensure(HouseholdManifestCodec.Decode(broken).Trims.Count == 0, "a trim that does not read is dropped");
        Console.WriteLine("Coat checks passed.");
    }

    private static void Ensure(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException("Coat check failed: " + description);
    }
}
