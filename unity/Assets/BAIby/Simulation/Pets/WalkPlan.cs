using System;
using System.Collections.Generic;

namespace BAIby.Simulation.Pets
{
    public enum WalkThing
    {
        Treat,
        Star,
        Puddle,
        Rock,
        Friend
    }

    // Something on the path of a walk: how far along it lies, and where across (0 at the far side, 1 at the near one).
    public readonly struct WalkSpot
    {
        public WalkSpot(WalkThing thing, double at, double across)
        {
            Thing = thing;
            At = at;
            Across = across;
        }

        public WalkThing Thing { get; }
        public double At { get; }
        public double Across { get; }
    }

    // What lies on the path of one walk (docs/walks.md), another way round every time. A walk can't be lost: whoever steers finds
    // a dry way past every puddle and round every stone, and whoever doesn't comes home muddier. Lengths are in the units the
    // path is drawn in (a phone is 390 wide).
    public sealed class WalkPlan
    {
        public const double Length = 5400;
        // Nothing lies on the first and on the last stretch.
        public const double Start = 520, End = 260;
        private const double Stretch = 480;
        // How much room a pet needs beside something that is in its way, across the path, and how close two such things count as
        // one row.
        public const double Room = 0.3, Row = 120;

        private WalkPlan(IReadOnlyList<WalkSpot> spots) => Spots = spots;

        // From the first to the last.
        public IReadOnlyList<WalkSpot> Spots { get; }

        public static WalkPlan Make(Random random)
        {
            if (random == null)
                throw new ArgumentNullException(nameof(random));
            var spots = new List<WalkSpot>();
            var stretches = (int)((Length - Start - End) / Stretch);
            // Two friends on the way, one in each half; the other stretches are dealt like cards, so that no two alike follow.
            int first = 1 + random.Next(stretches / 2 - 1), second = stretches / 2 + 1 + random.Next(stretches - stretches / 2 - 1);
            var pack = new List<int>();
            var last = -1;
            for (var i = 0; i < stretches; i++)
            {
                var from = Start + i * Stretch;
                if (i == first || i == second)
                {
                    Meet(spots, from, random);
                    last = -1;
                    continue;
                }

                // A walk begins with nothing but treats. After that every kind comes once before any comes again.
                if (pack.Count == 0)
                    pack.AddRange(new[] { 0, 1, 2, 3, 4 });
                int kind;
                do
                    kind = pack[random.Next(pack.Count)];
                while (kind == last && pack.Count > 1);
                if (i == 0)
                    kind = 0;
                pack.Remove(kind);
                last = kind;
                switch (kind)
                {
                    case 0: Wave(spots, from, random); break;
                    case 1: Dodge(spots, from, random); break;
                    case 2: Gap(spots, from, random); break;
                    case 3: Stone(spots, from, random); break;
                    default: Tempt(spots, from, random); break;
                }
            }

            spots.Sort((a, b) => a.At.CompareTo(b.At));
            return new WalkPlan(spots);
        }

        // Treats that swing across the path.
        private static void Wave(List<WalkSpot> spots, double from, Random random)
        {
            var turn = random.Next(2) == 0 ? 1 : -1;
            for (var i = 0; i < 6; i++)
                spots.Add(new WalkSpot(WalkThing.Treat, from + 30 + i * 66, 0.5 + turn * 0.4 * Math.Sin(i * 1.1)));
        }

        // A puddle on one side, treats on the other, and then the other way round.
        private static void Dodge(List<WalkSpot> spots, double from, Random random)
        {
            var wet = random.Next(2) == 0 ? 0.15 : 0.85;
            for (var half = 0; half < 2; half++, wet = 1 - wet)
            {
                var at = from + 60 + half * 220;
                spots.Add(new WalkSpot(WalkThing.Puddle, at, wet));
                for (var i = 0; i < 3; i++)
                    spots.Add(new WalkSpot(WalkThing.Treat, at - 50 + i * 54, 1 - wet));
            }
        }

        // Two puddles with a dry way between them.
        private static void Gap(List<WalkSpot> spots, double from, Random random)
        {
            var dry = 0.35 + random.NextDouble() * 0.3;
            spots.Add(new WalkSpot(WalkThing.Puddle, from + 190, dry - 0.42));
            spots.Add(new WalkSpot(WalkThing.Puddle, from + 200, dry + 0.42));
            for (var i = 0; i < 5; i++)
                spots.Add(new WalkSpot(WalkThing.Treat, from + 70 + i * 62, dry));
        }

        // A stone in the middle, and treats round it.
        private static void Stone(List<WalkSpot> spots, double from, Random random)
        {
            var side = random.Next(2) == 0 ? 1 : -1;
            spots.Add(new WalkSpot(WalkThing.Rock, from + 190, 0.5));
            for (var i = 0; i < 5; i++)
                spots.Add(new WalkSpot(WalkThing.Treat, from + 70 + i * 60, 0.5 + side * 0.42 * Math.Sin(Math.PI * (i + 0.5) / 5)));
        }

        // A star right behind a puddle: round it in a hurry, or straight through.
        private static void Tempt(List<WalkSpot> spots, double from, Random random)
        {
            var across = 0.2 + random.NextDouble() * 0.6;
            spots.Add(new WalkSpot(WalkThing.Puddle, from + 170, across));
            spots.Add(new WalkSpot(WalkThing.Star, from + 262, across));
            spots.Add(new WalkSpot(WalkThing.Treat, from + 380, 1 - across));
            spots.Add(new WalkSpot(WalkThing.Treat, from + 430, 1 - across));
        }

        // Somebody to say hello to, at the side of the path.
        private static void Meet(List<WalkSpot> spots, double from, Random random)
        {
            var side = random.Next(2) == 0 ? 0.1 : 0.85;
            spots.Add(new WalkSpot(WalkThing.Friend, from + 260, side));
            for (var i = 0; i < 3; i++)
                spots.Add(new WalkSpot(WalkThing.Treat, from + 40 + i * 64, 0.5 + (side - 0.5) * i / 3));
        }

        // What each is worth, for the play stars a walk brings home (half of it, as in the arcade).
        public static int Worth(WalkThing thing) => thing == WalkThing.Treat ? 1 : thing == WalkThing.Star ? 5 : thing == WalkThing.Friend ? 3 : 0;

        public const int MostStars = 20;
        public static int StarsFor(int score) => Math.Max(0, Math.Min(MostStars, score / 2));

        // How many spots of mud there are to wash off: the paws are always muddy, and every splash leaves one more.
        public const int LeastMud = 2, MostMud = 7;
        public static int MudAfter(int splashes) => Math.Min(MostMud, LeastMud + Math.Max(0, splashes));
    }
}
