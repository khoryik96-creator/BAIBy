using System;

namespace BAIby.Simulation.Pets
{
    // Little things a pet brings you. Saved as numbers: append only.
    public enum PetGift
    {
        None = 0, Feather = 1, Ribbon = 2, Leaf = 3, Stick = 4, TennisBall = 5, Pebble = 6, Dandelion = 7,
        SunflowerSeed = 8, Acorn = 9, Shell = 10, Button = 11, Daisy = 12, Sock = 13, CloverLeaf = 14,
    }

    // Wants and gifts (docs/companion-mind.md): a pet has a mind of its own. In each four-hour stretch of its waking
    // day (07:00 to 21:00, its own local time) it may want one thing from its favourites (a cat the wand, a cuddle or a
    // brush; a dog a walk, fetch or a brush; a rabbit floor time, a groom or greens; a hamster wheel time or a gentle
    // hold; a fish a finger to follow). Doing that thing while it wants it is noticed, and about half the time the pet
    // brings a little gift for the shelf. Pure and deterministic from the pet's seed and the stretch.
    public static class PetWants
    {
        public const int StretchHours = 4;
        public const int MaxGifts = 40;

        public static PetVerb[] Favourites(Species species)
        {
            switch (species)
            {
                case Species.Cat: return new[] { PetVerb.Wand, PetVerb.Pet, PetVerb.Brush };
                case Species.Dog: return new[] { PetVerb.Walk, PetVerb.Fetch, PetVerb.Brush };
                case Species.Rabbit: return new[] { PetVerb.FloorTime, PetVerb.Groom, PetVerb.Greens };
                case Species.Hamster: return new[] { PetVerb.Wheel, PetVerb.GentleHold };
                case Species.Fish: return new[] { PetVerb.FollowFinger };
                default: return Array.Empty<PetVerb>();
            }
        }

        // The stretch a local time falls in (a number that only grows).
        public static long StretchOf(DateTimeOffset local) => local.DateTime.Ticks / TimeSpan.TicksPerHour / StretchHours;

        // What the pet wants now, if anything: false at night and in about a quarter of stretches. Its personality
        // leans the choice: its favourite kind of thing comes up twice as often.
        public static bool TryWant(Species species, long seed, DateTimeOffset local, out PetVerb verb, Personality? personality = null)
        {
            verb = PetVerb.Feed;
            var favourites = Favourites(species);
            if (personality.HasValue && favourites.Length > 1)
            {
                var leaning = Leaning(species, personality.Value);
                if (Array.IndexOf(favourites, leaning) >= 0)
                {
                    var weighted = new PetVerb[favourites.Length + 1];
                    favourites.CopyTo(weighted, 0);
                    weighted[favourites.Length] = leaning;
                    favourites = weighted;
                }
            }

            if (favourites.Length == 0 || local.Hour < 7 || local.Hour >= 21)
                return false;
            var stretch = StretchOf(local);
            if (Roll(seed, stretch, 1) >= 0.75)
                return false;
            verb = favourites[(int)(Roll(seed, stretch, 2) * favourites.Length) % favourites.Length];
            return true;
        }

        // The favourite a personality leans to: games for a playful pet, cuddles and grooming for a calm or shy one,
        // going places and the wand for a curious one.
        public static PetVerb Leaning(Species species, Personality personality)
        {
            switch (species)
            {
                case Species.Cat:
                    return personality == Personality.Playful || personality == Personality.Curious ? PetVerb.Wand
                        : personality == Personality.Calm ? PetVerb.Brush : PetVerb.Pet;
                case Species.Dog:
                    return personality == Personality.Playful ? PetVerb.Fetch
                        : personality == Personality.Curious ? PetVerb.Walk : PetVerb.Brush;
                case Species.Rabbit:
                    return personality == Personality.Playful || personality == Personality.Curious ? PetVerb.FloorTime : PetVerb.Groom;
                case Species.Hamster:
                    return personality == Personality.Playful || personality == Personality.Curious ? PetVerb.Wheel : PetVerb.GentleHold;
                default:
                    return PetVerb.FollowFinger;
            }
        }

        // The gift a met want brings (None about half the time).
        public static PetGift GiftFor(Species species, long seed, long stretch)
        {
            if (Roll(seed, stretch, 3) >= 0.5)
                return PetGift.None;
            var gifts = Gifts(species);
            return gifts[(int)(Roll(seed, stretch, 4) * gifts.Length) % gifts.Length];
        }

        public static PetGift[] Gifts(Species species)
        {
            switch (species)
            {
                case Species.Cat: return new[] { PetGift.Feather, PetGift.Ribbon, PetGift.Leaf, PetGift.Button, PetGift.Sock };
                case Species.Dog: return new[] { PetGift.Stick, PetGift.TennisBall, PetGift.Leaf, PetGift.Acorn, PetGift.Sock };
                case Species.Rabbit: return new[] { PetGift.Dandelion, PetGift.CloverLeaf, PetGift.Daisy, PetGift.Leaf };
                case Species.Hamster: return new[] { PetGift.SunflowerSeed, PetGift.Acorn, PetGift.Button };
                case Species.Fish: return new[] { PetGift.Pebble, PetGift.Shell };
                default: return new[] { PetGift.Leaf };
            }
        }

        public static string GiftName(PetGift gift)
        {
            switch (gift)
            {
                case PetGift.Feather: return "a feather";
                case PetGift.Ribbon: return "a ribbon";
                case PetGift.Leaf: return "a crunchy leaf";
                case PetGift.Stick: return "the perfect stick";
                case PetGift.TennisBall: return "a tennis ball";
                case PetGift.Pebble: return "a shiny pebble";
                case PetGift.Dandelion: return "a dandelion";
                case PetGift.SunflowerSeed: return "a sunflower seed";
                case PetGift.Acorn: return "an acorn";
                case PetGift.Shell: return "a tiny shell";
                case PetGift.Button: return "a button";
                case PetGift.Daisy: return "a daisy";
                case PetGift.Sock: return "one sock";
                case PetGift.CloverLeaf: return "a clover leaf";
                default: return "something";
            }
        }

        private static double Roll(long seed, long stretch, int salt)
        {
            unchecked
            {
                var x = (ulong)seed * 0x9E3779B97F4A7C15UL ^ (ulong)stretch * 0xC2B2AE3D27D4EB4FUL ^ (ulong)salt * 0x165667B19E3779F9UL;
                x ^= x >> 33;
                x *= 0xFF51AFD7ED558CCDUL;
                x ^= x >> 33;
                return (x % 10000) / 10000.0;
            }
        }
    }
}
