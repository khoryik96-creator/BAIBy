using System;
using System.Collections.Generic;

namespace BAIby.Simulation
{
    // The dream home's areas, in the order they are built. Saved as a count: append only.
    public enum HomeArea { Garden = 0, Playroom = 1, Kitchen = 2, Bedroom = 3, Pool = 4, Treehouse = 5 }

    // The dream home (docs/ui-and-progression-plan.md, long-term goals): a house the household builds over weeks. Each area opens
    // when enough daily goals have been met over the household's whole life (at most three a day, so the last one is
    // about three weeks of steady play away), and a tap builds it, for free. Nothing is ever lost: a quiet week only
    // means the next area waits, and every area once built stays.
    public static class DreamHome
    {
        // Lifetime daily goals each area needs, in building order.
        private static readonly long[] Goals = { 3, 9, 18, 30, 45, 63 };

        public static readonly IReadOnlyList<HomeArea> Areas = Array.AsReadOnly(new[]
            { HomeArea.Garden, HomeArea.Playroom, HomeArea.Kitchen, HomeArea.Bedroom, HomeArea.Pool, HomeArea.Treehouse });

        public static int Count => Areas.Count;

        public static long GoalsFor(HomeArea area) => Goals[(int)area];

        // How many areas the goals met so far open (built or waiting to be built).
        public static int Open(long goalsMet)
        {
            var open = 0;
            while (open < Goals.Length && goalsMet >= Goals[open])
                open++;
            return open;
        }

        // A saved count, kept within the areas there are.
        public static int Clamp(int built) => Math.Max(0, Math.Min(Count, built));

        // The next area to build, when the goals have opened it.
        public static HomeArea? Buildable(int built, long goalsMet)
        {
            built = Clamp(built);
            return built < Count && Open(goalsMet) > built ? Areas[built] : (HomeArea?)null;
        }

        // The area being worked toward (the first not yet open), if any.
        public static HomeArea? Next(long goalsMet)
        {
            var open = Open(goalsMet);
            return open < Count ? Areas[open] : (HomeArea?)null;
        }

        public static bool IsBuilt(int built, HomeArea area) => (int)area < Clamp(built);

        // Builds the next area if it is open: the new count, and the area built (null when there was nothing to build).
        public static (int Built, HomeArea? Area) Build(int built, long goalsMet)
        {
            var area = Buildable(built, goalsMet);
            return area.HasValue ? (Clamp(built) + 1, area) : (Clamp(built), null);
        }

        public static string Name(HomeArea area)
        {
            switch (area)
            {
                case HomeArea.Garden: return "Garden";
                case HomeArea.Playroom: return "Playroom";
                case HomeArea.Kitchen: return "Kitchen";
                case HomeArea.Bedroom: return "Bedroom";
                case HomeArea.Pool: return "Pool";
                default: return "Treehouse";
            }
        }

        // What each area brings to the pets' rooms once built.
        public static string Gift(HomeArea area)
        {
            switch (area)
            {
                case HomeArea.Garden: return "A flower pot";
                case HomeArea.Playroom: return "A toy chest";
                case HomeArea.Kitchen: return "A treat jar";
                case HomeArea.Bedroom: return "A night lamp";
                case HomeArea.Pool: return "A paddling pool";
                default: return "A climbing tree";
            }
        }
    }
}
