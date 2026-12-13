using System;
using System.Linq;
using BAIby.Application;
using BAIby.Simulation.Pets;

// The neighbourhood cats: eight named visitors, a bit each in the household's "met" mask, which is saved once one is
// met and reads back safely (bad or newer bits are dropped). The street cats are five cats of one breed.
static class NeighbourCatChecks
{
    public static void Run()
    {
        Ensure(NeighbourCats.Names.Count == 8 && NeighbourCats.Names.Distinct().Count() == 8, "eight different neighbours");
        Ensure(NeighbourCats.IndexOf("Bean") == 0 && NeighbourCats.IndexOf("Toast") == 7 && NeighbourCats.IndexOf("Rex") == -1,
            "neighbours are found by name");
        Ensure(NeighbourCats.Met(1 << 5, "Socks") && !NeighbourCats.Met(1 << 5, "Soot") && !NeighbourCats.Met(-1, "Rex"),
            "met is a bit each");
        Ensure(NeighbourCats.Count(0) == 0 && NeighbourCats.Count(0b1011) == 3 && NeighbourCats.Count(-1) == 8, "met cats count");
        Ensure(NeighbourCats.Names.All(n => NeighbourCats.Line(n).Contains(n)), "each has a line of its own");
        Ensure(StreetCats.Coats.Count == 5 && StreetCats.Coats.All(c => StreetCats.Name(c) != null) &&
            StreetCats.Coats.Select(StreetCats.MotionId).Distinct().Count() == 5, "five street cats, each its own design");

        const string empty = "<household version=\"1\" active=\"1\"><companions>" +
            "<companion slot=\"1\" adopted=\"639028224000000000\" /></companions><celebrations /><keepsakes /></household>";
        var manifest = HouseholdManifestCodec.Decode(empty);
        Ensure(!HouseholdManifestCodec.Encode(manifest).Contains("neighbours"), "nothing saved before the first hello");
        var payload = HouseholdManifestCodec.Encode(manifest.WithNeighboursMet(0b101));
        Ensure(HouseholdManifestCodec.Decode(payload).NeighboursMet == 0b101, "the cats met round-trip: " + payload);
        Ensure(HouseholdManifestCodec.Decode(payload.Replace("met=\"5\"", "met=\"x\"")).NeighboursMet == 0, "a bad mask reads as none");
        Ensure(HouseholdManifestCodec.Decode(payload.Replace("met=\"5\"", "met=\"4101\"")).NeighboursMet == 5,
            "cats a newer build added are dropped");
        Console.WriteLine("Neighbour cat checks passed.");
    }

    private static void Ensure(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException("Neighbour cat check failed: " + description);
    }
}
