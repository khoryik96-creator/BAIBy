using System;
using BAIby.Application;
using BAIby.Simulation;

// The dream home: six areas open in order as daily goals add up over the household's life, a tap builds the next one
// for free, nothing is ever taken away, and the count is saved.
static class DreamHomeChecks
{
    public static void Run()
    {
        Ensure(DreamHome.Count == 6 && DreamHome.Areas[0] == HomeArea.Garden && DreamHome.Areas[5] == HomeArea.Treehouse, "six areas in order");
        Ensure(DreamHome.Open(0) == 0 && DreamHome.Open(2) == 0 && DreamHome.Open(3) == 1 && DreamHome.Open(63) == 6 && DreamHome.Open(999) == 6,
            "goals open areas");
        Ensure(DreamHome.GoalsFor(HomeArea.Treehouse) <= 3 * 28, "the last area is at most four weeks of goals away");
        Ensure(DreamHome.Buildable(0, 2) == null && DreamHome.Next(2) == HomeArea.Garden, "the garden waits for 3 goals");
        Ensure(DreamHome.Buildable(0, 3) == HomeArea.Garden, "3 goals open the garden");
        var (built, area) = DreamHome.Build(0, 20);
        Ensure(built == 1 && area == HomeArea.Garden && DreamHome.IsBuilt(built, HomeArea.Garden) && !DreamHome.IsBuilt(built, HomeArea.Playroom),
            "one tap builds one area");
        Ensure(DreamHome.Buildable(built, 20) == HomeArea.Playroom && DreamHome.Build(3, 20).Area == null, "built one at a time, in order");
        Ensure(DreamHome.Build(6, 999).Area == null && DreamHome.Clamp(9) == 6 && DreamHome.Clamp(-1) == 0, "the house has six areas");
        Ensure(DreamHome.Buildable(4, 0) == null && DreamHome.IsBuilt(4, HomeArea.Bedroom), "built areas stay, whatever the count");

        const string empty = "<household version=\"1\" active=\"1\"><companions>" +
            "<companion slot=\"1\" adopted=\"639028224000000000\" /></companions><celebrations /><keepsakes /></household>";
        var manifest = HouseholdManifestCodec.Decode(empty);
        Ensure(!HouseholdManifestCodec.Encode(manifest).Contains("dreamhome"), "nothing saved before the first area");
        var payload = HouseholdManifestCodec.Encode(manifest.WithHomeBuilt(3));
        Ensure(HouseholdManifestCodec.Decode(payload).HomeBuilt == 3, "the count round-trips: " + payload);
        Ensure(HouseholdManifestCodec.Decode(payload.Replace("built=\"3\"", "built=\"x\"")).HomeBuilt == 0, "a bad count reads as none");
        Ensure(HouseholdManifestCodec.Decode(payload.Replace("built=\"3\"", "built=\"40\"")).HomeBuilt == 6, "a newer build's areas are kept to six");
        Console.WriteLine("Dream home checks passed.");
    }

    private static void Ensure(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException("Dream home check failed: " + description);
    }
}
