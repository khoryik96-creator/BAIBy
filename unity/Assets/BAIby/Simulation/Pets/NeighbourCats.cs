using System;
using System.Collections.Generic;

namespace BAIby.Simulation.Pets
{
    // The neighbourhood cats (the cat motion collection's Neighborhood set): eight cats from down the street who drop
    // by a cat's room now and then. They are drawn only from the side, so they visit rather than move in. Tapping one says
    // hello, and the household remembers every cat it has met (a bit each, in Neighbours order).
    public static class NeighbourCats
    {
        public static readonly IReadOnlyList<string> Names = new[]
        {
            "Bean", "Kopi", "Marble", "Noodle", "Pipit", "Socks", "Soot", "Toast",
        };

        public const int All = (1 << 8) - 1;

        // Its index in Names, or -1.
        public static int IndexOf(string name)
        {
            for (var i = 0; i < Names.Count; i++)
                if (string.Equals(Names[i], name, StringComparison.Ordinal))
                    return i;
            return -1;
        }

        public static bool Met(int mask, string name) => IndexOf(name) is int i && i >= 0 && (mask & (1 << i)) != 0;

        public static int Count(int mask)
        {
            var count = 0;
            for (var bits = mask & All; bits != 0; bits &= bits - 1)
                count++;
            return count;
        }

        // A line about each, for saying hello.
        public static string Line(string name)
        {
            switch (name)
            {
                case "Bean": return "Bean, the spotty one, lives two doors down.";
                case "Kopi": return "Kopi is all fluff and coffee-brown fur.";
                case "Marble": return "Marble's coat swirls cream and grey.";
                case "Noodle": return "Noodle, the stripy ginger, never sits still for long.";
                case "Pipit": return "Pipit has a ginger cap and a ginger tail.";
                case "Socks": return "Socks wears four white socks and a white bib.";
                case "Soot": return "Soot is a quiet grey shadow of a cat.";
                case "Toast": return "Toast is warm and golden, just like the name.";
                default: return name + " lives down the street.";
            }
        }
    }
}
