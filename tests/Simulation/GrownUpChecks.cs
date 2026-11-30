using System;
using System.Collections.Generic;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

// Moving on: graduation waits for the teen chapter's moments; the three choices are the three paths; the graduation
// moment is found by id; a path round-trips and an unknown one is dropped.
static class GrownUpChecks
{
    public static void Run()
    {
        Ensure(!GrownUpChapter.Ready(null, TeenRecord.Empty), "no graduation without a teen");
        Ensure(GrownUpChapter.PathFor(0) == LifePath.University && GrownUpChapter.PathFor(1) == LifePath.ArtSchool &&
               GrownUpChapter.PathFor(2) == LifePath.Trade && GrownUpChapter.PathFor(3) == LifePath.None, "the choices are the paths");
        Ensure(LifeEvents.Find(GrownUpChapter.PathMoment) == LifeEvents.Graduation && LifeEvents.Graduation.Choices.Count == 3,
            "the graduation moment is found");
        Ensure(GrownUpChapter.PathWords(LifePath.Trade) == "learning a trade", "a path reads well");

        const string empty = "<household version=\"1\" active=\"1\"><companions>" +
            "<companion slot=\"1\" adopted=\"639028224000000000\" /></companions><celebrations /><keepsakes /></household>";
        var manifest = HouseholdManifestCodec.Decode(empty);
        Ensure(!HouseholdManifestCodec.Encode(manifest).Contains("<paths"), "nothing is saved before graduation");
        var payload = HouseholdManifestCodec.Encode(manifest.WithPaths(new Dictionary<int, LifePath> { [1] = LifePath.ArtSchool }));
        Ensure(HouseholdManifestCodec.Decode(payload).Paths[1] == LifePath.ArtSchool, "a path round-trips");
        Ensure(HouseholdManifestCodec.Decode(payload.Replace("kind=\"2\"", "kind=\"9\"")).Paths.Count == 0, "an unknown path is dropped");
        Console.WriteLine("Grown-up checks passed.");
    }

    private static void Ensure(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException("Grown-up check failed: " + description);
    }
}
