using System;
using System.Collections.Generic;
using System.Linq;
using BAIby.Simulation.Pets;

// What lies on the path of a walk (docs/walks.md): every walk can be walked dry, and none is empty.
internal static class WalkChecks
{
    public static void Run()
    {
        var seen = new HashSet<string>();
        for (var seed = 0; seed < 400; seed++)
        {
            var plan = WalkPlan.Make(new Random(seed));
            var spots = plan.Spots;
            seen.Add(string.Join(" ", spots.Select(spot => spot.Thing.ToString()[0])));
            Ensure(spots.Zip(spots.Skip(1), (a, b) => a.At <= b.At).All(sorted => sorted), "what lies on the path comes one after the other");
            Ensure(spots.All(spot => spot.At >= WalkPlan.Start && spot.At <= WalkPlan.Length - WalkPlan.End), "the first and the last stretch are clear");
            int Count(WalkThing thing) => spots.Count(spot => spot.Thing == thing);
            Ensure(Count(WalkThing.Friend) == 2, "two friends on every walk");
            Ensure(Count(WalkThing.Treat) >= 20 && Count(WalkThing.Treat) <= 60, $"a walk has its treats: {Count(WalkThing.Treat)}");
            Ensure(Count(WalkThing.Puddle) >= 4 && Count(WalkThing.Puddle) <= 10 && Count(WalkThing.Rock) >= 1 && Count(WalkThing.Star) >= 1,
                $"and some of everything else: {Count(WalkThing.Puddle)} puddles, {Count(WalkThing.Rock)} stones, {Count(WalkThing.Star)} stars");
            // Whatever is to be met or picked up can be reached: a pet walks between 0 and 1.
            Ensure(spots.Where(spot => WalkPlan.Worth(spot.Thing) > 0).All(spot => spot.Across >= 0 && spot.Across <= 1), "nothing nice lies beside the path");
            // At every row of puddles and stones there is a place across the path that is clear of all of them.
            var blocks = spots.Where(spot => spot.Thing == WalkThing.Puddle || spot.Thing == WalkThing.Rock).ToList();
            foreach (var block in blocks)
            {
                var row = blocks.Where(other => Math.Abs(other.At - block.At) < WalkPlan.Row).ToList();
                Ensure(Enumerable.Range(0, 21).Any(step => row.All(other => Math.Abs(other.Across - step / 20.0) >= WalkPlan.Room / 2)),
                    $"there is a dry way at {block.At} (walk {seed})");
            }

            var most = spots.Sum(spot => WalkPlan.Worth(spot.Thing));
            Ensure(WalkPlan.StarsFor(most) >= 10 && WalkPlan.StarsFor(most) <= WalkPlan.MostStars, $"a good walk brings stars, within its bounds: {most}");
        }

        Ensure(seen.Count > 100, "every walk is another one");
        Ensure(WalkPlan.StarsFor(0) == 0 && WalkPlan.StarsFor(-3) == 0 && WalkPlan.StarsFor(7) == 3 && WalkPlan.StarsFor(1000) == WalkPlan.MostStars, "half of what it picked up");
        Ensure(WalkPlan.MudAfter(0) == WalkPlan.LeastMud && WalkPlan.MudAfter(3) == WalkPlan.LeastMud + 3 && WalkPlan.MudAfter(40) == WalkPlan.MostMud,
            "the paws are always muddy, and every splash adds to it");
        Console.WriteLine("Walk checks passed.");
    }

    private static void Ensure(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException("Walks: " + message);
    }
}
