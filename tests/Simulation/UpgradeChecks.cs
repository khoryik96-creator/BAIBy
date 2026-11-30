using System;
using System.Linq;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

// Upgrades: stars buy levels; levels 1 and 2 are ready at once, 3 to 5 build for 10 minutes, an hour and four hours
// (one at a time); effects grow with the level; nothing is lost; it round-trips; presents come sooner.
static class UpgradeChecks
{
    private static readonly DateTimeOffset Now = new DateTimeOffset(2026, 3, 1, 9, 0, 0, TimeSpan.Zero);

    public static void Run()
    {
        var rich = new CarerProgress(2000, 2000, 1, 0, Array.Empty<DailyGoal>(), false, 7);
        var record = UpgradeRecord.Empty;
        Ensure(Upgrades.Cost(0) == 40 && Upgrades.Cost(4) == 400 && Upgrades.Cost(5) == 0, "costs rise and stop at the top");

        var (one, paid, result) = Upgrades.Buy(record, rich, UpgradeItem.ToyBox, Now);
        Ensure(result == UpgradeResult.Done && one.LevelOf(UpgradeItem.ToyBox) == 1 && paid.Stars == 1960, "level 1 is ready at once");
        Ensure(paid.LifetimeStars == 2000 && paid.PlayStarsToday == 7, "spending keeps the level and today's counts");
        var (two, paid2, _) = Upgrades.Buy(one, paid, UpgradeItem.ToyBox, Now);
        var (building, paid3, built) = Upgrades.Buy(two, paid2, UpgradeItem.ToyBox, Now);
        Ensure(built == UpgradeResult.Building && building.LevelOf(UpgradeItem.ToyBox) == 2 &&
               building.ReadyAt == Now.AddMinutes(10) && paid3.Stars == 2000 - 40 - 90 - 160, "level 3 builds for 10 minutes, paid up front");
        Ensure(Upgrades.Buy(building, paid3, UpgradeItem.StarJar, Now).Result == UpgradeResult.AlreadyBuilding, "one build at a time");
        Ensure(Upgrades.Settle(building, Now.AddMinutes(9)).LevelOf(UpgradeItem.ToyBox) == 2, "not before it is ready");
        var settled = Upgrades.Settle(building, Now.AddMinutes(10));
        Ensure(settled.LevelOf(UpgradeItem.ToyBox) == 3 && settled.Building == null, "ready on time");
        Ensure(Upgrades.Buy(settled, paid3, UpgradeItem.ToyBox, Now.AddMinutes(10)).Record.ReadyAt == Now.AddMinutes(70),
            "level 4 builds for an hour");
        var poor = new CarerProgress(39, 39, 1, 0, Array.Empty<DailyGoal>(), false);
        Ensure(Upgrades.Buy(record, poor, UpgradeItem.StarJar, Now).Result == UpgradeResult.NotEnoughStars, "stars are needed");
        var top = new UpgradeRecord(new[] { 5, 5, 5, 5 }, null, 0);
        Ensure(Upgrades.Buy(top, rich, UpgradeItem.StarJar, Now).Result == UpgradeResult.MaxLevel, "level 5 is the top");
        Ensure(new UpgradeRecord(new[] { 9, -2 }, UpgradeItem.PresentBasket, 5).LevelOf(UpgradeItem.PresentBasket) == 5 &&
               new UpgradeRecord(new[] { 9 }, UpgradeItem.PresentBasket, 5).Building == null, "levels clamp; a top item cannot build");

        Ensure(Upgrades.PresentSooner(3) == TimeSpan.FromMinutes(30) && Upgrades.PresentExtraStars(4) == 0 &&
               Upgrades.PresentExtraStars(5) == 2, "present basket");
        Ensure(Upgrades.PlayCap(2) == ProgressRules.DailyPlayCap + 40 && Upgrades.TapsPerStar(5) == ProgressRules.TapsPerStar - 5 &&
               Upgrades.ArcadeExtraSeconds(4) == 12 && Upgrades.GoldenChance(5) > Upgrades.GoldenChance(0), "effects grow");
        var capped = ProgressRules.Play(new CarerProgress(0, 0, 1, 0, Array.Empty<DailyGoal>(), false, 150), 1, 20, Upgrades.PlayCap(1));
        Ensure(capped.News.StarsGained == 20, "a star jar raises the full-rate play allowance");

        var drop = DropRecord.Start(Now);
        var plain = Drops.NextDropAt(drop, 5);
        Ensure(Drops.NextDropAt(drop, 5, Upgrades.PresentSooner(2)) == plain.AddMinutes(-20), "presents come sooner");
        Ensure(!Drops.DropReady(drop, 5, plain.AddMinutes(-21), Upgrades.PresentSooner(2)) &&
               Drops.DropReady(drop, 5, plain.AddMinutes(-20), Upgrades.PresentSooner(2)), "ready that much sooner");
        var collected = Drops.Collect(drop, 5, plain.AddMinutes(-20), false, null, Upgrades.PresentSooner(2));
        Ensure(collected.Kind == DropKind.Stars && collected.Record.LastDropTicks == plain.AddMinutes(-20).UtcTicks,
            "the next present counts from when this one was opened");

        const string empty = "<household version=\"1\" active=\"1\"><companions>" +
            "<companion slot=\"1\" adopted=\"639028224000000000\" /></companions><celebrations /><keepsakes /></household>";
        var manifest = HouseholdManifestCodec.Decode(empty);
        Ensure(!HouseholdManifestCodec.Encode(manifest).Contains("upgrades"), "nothing saved before an upgrade");
        var payload = HouseholdManifestCodec.Encode(manifest.WithUpgrades(building));
        var back = HouseholdManifestCodec.Decode(payload).Upgrades;
        Ensure(back.Levels.SequenceEqual(building.Levels) && back.Building == UpgradeItem.ToyBox && back.ReadyTicks == building.ReadyTicks,
            "upgrades round-trip: " + payload);
        var odd = HouseholdManifestCodec.Decode(payload.Replace("build=\"1\"", "build=\"77\"")).Upgrades;
        Ensure(odd.Building == null && odd.LevelOf(UpgradeItem.ToyBox) == 2, "an unknown build is dropped, the levels stay");
        Console.WriteLine("Upgrade checks passed.");
    }

    private static void Ensure(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException("Upgrade check failed: " + description);
    }
}
