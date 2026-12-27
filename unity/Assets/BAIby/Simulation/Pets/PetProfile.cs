using System;
using System.Collections.Generic;
using System.Linq;

namespace BAIby.Simulation.Pets
{
    public enum PetSex { Girl = 0, Boy = 1 }

    public enum PetStat { Smarts = 0, Energy = 1, Charm = 2 }

    // A trick a dog or cat can learn. Each is one of the moves its motion art already draws; the Showtime tricks (20 and
    // up, 120 and up) come with their species' Showtime pack. The numbers are saved: never reuse one.
    public enum PetTrick
    {
        DogSit = 0, DogPaw = 1, DogShake = 2, DogBeg = 3, DogRoll = 4, DogSing = 5, DogBow = 6, DogFetch = 7, DogZoomies = 8,
        DogPlayDead = 20, DogSpin = 21, DogHighFive = 22, DogWave = 23, DogDance = 24, DogPeekaboo = 25,
        CatStretch = 100, CatLoaf = 101, CatYawn = 102, CatScratch = 103, CatRoll = 104, CatPounce = 105, CatKnead = 106,
        CatChase = 107, CatCatch = 108, CatZoomies = 109,
        CatPlayDead = 120, CatSpin = 121, CatHighFive = 122, CatWave = 123, CatSitPretty = 124, CatPeekaboo = 125,
    }

    public sealed class TrickInfo
    {
        public TrickInfo(PetTrick trick, Species species, string name, string command, PetStat stat, int stars,
            string productId = null)
        {
            Trick = trick;
            Species = species;
            Name = name;
            Command = command;
            Stat = stat;
            Stars = stars;
            ProductId = productId;
        }

        public PetTrick Trick { get; }
        public Species Species { get; }
        public string Name { get; }
        // What you say: shown big while training.
        public string Command { get; }
        // The stat it trains, and the stars in it the pet needs before it can start learning.
        public PetStat Stat { get; }
        public int Stars { get; }
        // The Showtime pack that teaches it, or null for an everyday trick.
        public string ProductId { get; }
        public bool Premium => ProductId != null;
    }

    // A dog's or cat's profile (Rescue & Raise, milestone 1): a girl or a boy, an inborn trait, three stats and the tricks
    // it has learned. A pet without a saved profile has the one its adoption seed gives (Born), so it never changes until
    // training first saves it. Stats are points from 0 to 100, a star for every 20 (one to five stars); training a trick
    // raises the stat the trick uses, a little more when the trait suits it. Each trick needs enough stars first, then
    // PracticeToLearn good tries. Training is SessionsPerDay short sessions a day, three tries each.
    public sealed class PetProfile
    {
        public const int MaxPoints = 100;
        public const int PointsPerStar = 20;
        public const int PracticeToLearn = 5;
        public const int SessionsPerDay = 3;
        public const int Tries = 3;
        // The Showtime packs (Premium shop, Pets shelf): six more tricks each. Product IDs are saved: never rename one.
        public const string DogShowtime = "tricks.dog.showtime";
        public const string CatShowtime = "tricks.cat.showtime";

        private static readonly TrickInfo[] Catalog =
        {
            new TrickInfo(PetTrick.DogSit, Species.Dog, "Sit", "Sit!", PetStat.Smarts, 1),
            new TrickInfo(PetTrick.DogPaw, Species.Dog, "Paw", "Paw!", PetStat.Smarts, 1),
            new TrickInfo(PetTrick.DogShake, Species.Dog, "Shake it off", "Shake!", PetStat.Energy, 1),
            new TrickInfo(PetTrick.DogBeg, Species.Dog, "Beg", "Beg!", PetStat.Charm, 2),
            new TrickInfo(PetTrick.DogRoll, Species.Dog, "Roll over", "Roll over!", PetStat.Energy, 2),
            new TrickInfo(PetTrick.DogSing, Species.Dog, "Sing", "Sing!", PetStat.Charm, 3),
            new TrickInfo(PetTrick.DogBow, Species.Dog, "Play bow", "Bow!", PetStat.Energy, 3),
            new TrickInfo(PetTrick.DogFetch, Species.Dog, "Fetch", "Fetch!", PetStat.Smarts, 3),
            new TrickInfo(PetTrick.DogZoomies, Species.Dog, "Zoomies", "Zoom!", PetStat.Energy, 4),
            new TrickInfo(PetTrick.DogPlayDead, Species.Dog, "Play dead", "Bang!", PetStat.Charm, 1, DogShowtime),
            new TrickInfo(PetTrick.DogSpin, Species.Dog, "Spin", "Spin!", PetStat.Energy, 1, DogShowtime),
            new TrickInfo(PetTrick.DogHighFive, Species.Dog, "High five", "High five!", PetStat.Smarts, 1, DogShowtime),
            new TrickInfo(PetTrick.DogWave, Species.Dog, "Wave", "Wave!", PetStat.Charm, 1, DogShowtime),
            new TrickInfo(PetTrick.DogDance, Species.Dog, "Dance", "Dance!", PetStat.Energy, 1, DogShowtime),
            new TrickInfo(PetTrick.DogPeekaboo, Species.Dog, "Peekaboo", "Peekaboo!", PetStat.Smarts, 1, DogShowtime),
            new TrickInfo(PetTrick.CatStretch, Species.Cat, "Stretch", "Stretch!", PetStat.Energy, 1),
            new TrickInfo(PetTrick.CatLoaf, Species.Cat, "Loaf", "Loaf!", PetStat.Charm, 1),
            new TrickInfo(PetTrick.CatYawn, Species.Cat, "Big yawn", "Yawn!", PetStat.Charm, 1),
            new TrickInfo(PetTrick.CatScratch, Species.Cat, "Ear scratch", "Scratch!", PetStat.Smarts, 2),
            new TrickInfo(PetTrick.CatRoll, Species.Cat, "Roll over", "Roll over!", PetStat.Charm, 2),
            new TrickInfo(PetTrick.CatPounce, Species.Cat, "Pounce", "Pounce!", PetStat.Smarts, 2),
            new TrickInfo(PetTrick.CatKnead, Species.Cat, "Make biscuits", "Knead!", PetStat.Charm, 3),
            new TrickInfo(PetTrick.CatChase, Species.Cat, "Tail chase", "Chase!", PetStat.Energy, 3),
            new TrickInfo(PetTrick.CatCatch, Species.Cat, "Catch", "Catch!", PetStat.Smarts, 3),
            new TrickInfo(PetTrick.CatZoomies, Species.Cat, "Zoomies", "Zoom!", PetStat.Energy, 4),
            new TrickInfo(PetTrick.CatPlayDead, Species.Cat, "Play dead", "Bang!", PetStat.Charm, 1, CatShowtime),
            new TrickInfo(PetTrick.CatSpin, Species.Cat, "Spin", "Spin!", PetStat.Energy, 1, CatShowtime),
            new TrickInfo(PetTrick.CatHighFive, Species.Cat, "High five", "High five!", PetStat.Smarts, 1, CatShowtime),
            new TrickInfo(PetTrick.CatWave, Species.Cat, "Wave", "Wave!", PetStat.Charm, 1, CatShowtime),
            new TrickInfo(PetTrick.CatSitPretty, Species.Cat, "Sit pretty", "Sit pretty!", PetStat.Charm, 1, CatShowtime),
            new TrickInfo(PetTrick.CatPeekaboo, Species.Cat, "Peekaboo", "Peekaboo!", PetStat.Smarts, 1, CatShowtime),
        };

        private readonly int[] points;
        private readonly Dictionary<PetTrick, int> practice;

        public PetProfile(PetSex sex, Trait trait, int smarts, int energy, int charm, IReadOnlyDictionary<PetTrick, int> practice,
            long trainedDay, int sessionsThatDay)
        {
            Sex = Enum.IsDefined(typeof(PetSex), sex) ? sex : PetSex.Girl;
            Trait = Enum.IsDefined(typeof(Trait), trait) ? trait : Trait.Friendly;
            points = new[] { Clamp(smarts), Clamp(energy), Clamp(charm) };
            this.practice = new Dictionary<PetTrick, int>();
            if (practice != null)
            {
                foreach (var pair in practice)
                {
                    if (Find(pair.Key) != null && pair.Value > 0)
                        this.practice[pair.Key] = Math.Min(pair.Value, PracticeToLearn);
                }
            }

            TrainedDay = trainedDay;
            SessionsThatDay = Math.Max(0, Math.Min(SessionsPerDay, sessionsThatDay));
        }

        public PetSex Sex { get; }
        public Trait Trait { get; }
        public long TrainedDay { get; }
        public int SessionsThatDay { get; }
        public IReadOnlyDictionary<PetTrick, int> Practice => practice;

        public static bool HasTricks(Species species) => species == Species.Dog || species == Species.Cat;

        public static IReadOnlyList<TrickInfo> TricksFor(Species species) => Catalog.Where(t => t.Species == species).ToList();

        // Everyday tricks, or the species' Showtime ones.
        public static IReadOnlyList<TrickInfo> TricksFor(Species species, bool premium) =>
            Catalog.Where(t => t.Species == species && t.Premium == premium).ToList();

        // The species' Showtime pack, or null.
        public static string ShowtimeProduct(Species species) =>
            species == Species.Dog ? DogShowtime : species == Species.Cat ? CatShowtime : null;

        public static TrickInfo Find(PetTrick trick) => Catalog.FirstOrDefault(t => t.Trick == trick);

        // The stat a trait helps: training it earns a bonus point a good try.
        public static PetStat Favours(Trait trait) =>
            trait == Trait.Curious ? PetStat.Smarts
            : trait == Trait.Brave || trait == Trait.Playful ? PetStat.Energy
            : PetStat.Charm;

        // The profile a pet is born with: the same seed always gives the same pet. Stats start between 0 and 25 points
        // (one or two stars), and its trait's stat starts at least one star up.
        public static PetProfile Born(long seed)
        {
            // A small mixer of its own, so the same seed gives the same pet on every runtime.
            var state = unchecked((ulong)seed);
            int Next(int count)
            {
                // splitmix64
                unchecked
                {
                    state += 0x9E3779B97F4A7C15UL;
                    var z = state;
                    z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                    z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                    z ^= z >> 31;
                    return (int)((z >> 33) % (ulong)count);
                }
            }

            var sex = Next(2) == 0 ? PetSex.Girl : PetSex.Boy;
            var trait = (Trait)Next(5);
            var stats = new int[3];
            for (var i = 0; i < stats.Length; i++)
                stats[i] = Next(26);
            var favoured = (int)Favours(trait);
            stats[favoured] = Math.Max(stats[favoured], PointsPerStar + Next(6));
            return new PetProfile(sex, trait, stats[0], stats[1], stats[2], null, long.MinValue, 0);
        }

        // The same, born a girl or a boy with this character (Families): its trait's stat starts a star up here too.
        public PetProfile As(PetSex sex, Trait trait)
        {
            var stats = (int[])points.Clone();
            var favoured = (int)Favours(trait);
            stats[favoured] = Math.Max(stats[favoured], PointsPerStar);
            return new PetProfile(sex, trait, stats[0], stats[1], stats[2], practice, TrainedDay, SessionsThatDay);
        }

        // A pet's adoption gives its seed: the moment it came home and the room it lives in.
        public static long SeedFor(DateTimeOffset adoptedAt, int slot) => adoptedAt.UtcTicks * 31 + slot;

        public int Points(PetStat stat) => points[(int)stat];

        public int Stars(PetStat stat) => Math.Min(5, 1 + points[(int)stat] / PointsPerStar);

        public int PracticeOf(PetTrick trick) => practice.TryGetValue(trick, out var n) ? n : 0;

        public bool Knows(PetTrick trick) => PracticeOf(trick) >= PracticeToLearn;

        // Ready to learn: enough stars in its stat.
        public bool CanLearn(TrickInfo trick) => trick != null && Stars(trick.Stat) >= trick.Stars;

        public IReadOnlyList<PetTrick> Known(Species species) =>
            TricksFor(species).Where(t => Knows(t.Trick)).Select(t => t.Trick).ToList();

        public int SessionsLeft(long day) => day == TrainedDay ? SessionsPerDay - SessionsThatDay : SessionsPerDay;

        // A training session on a day: good tries (0 to Tries) on one trick. Each good try is a step of practice (once the
        // pet has the stars for it) and a point in its stat, two if the trait suits it; all three good adds a point more.
        // Null when no session is left today, or the trick is not the species'.
        public TrainingResult Train(Species species, PetTrick trick, int good, long day)
        {
            var info = Find(trick);
            if (info == null || info.Species != species || SessionsLeft(day) <= 0)
                return null;
            good = Math.Max(0, Math.Min(Tries, good));
            var stat = (int)info.Stat;
            var gain = good * (Favours(Trait) == info.Stat ? 2 : 1) + (good == Tries ? 1 : 0);
            var next = (int[])points.Clone();
            var starsBefore = Stars(info.Stat);
            next[stat] = Clamp(next[stat] + gain);
            var steps = new Dictionary<PetTrick, int>(practice);
            var knewBefore = Knows(trick);
            if (CanLearn(info) && good > 0)
                steps[trick] = Math.Min(PracticeToLearn, PracticeOf(trick) + good);
            var sessions = day == TrainedDay ? SessionsThatDay + 1 : 1;
            var after = new PetProfile(Sex, Trait, next[0], next[1], next[2], steps, day, sessions);
            return new TrainingResult(after, gain, !knewBefore && after.Knows(trick), after.Stars(info.Stat) > starsBefore);
        }

        private static int Clamp(int value) => Math.Max(0, Math.Min(MaxPoints, value));
    }

    public sealed class TrainingResult
    {
        public TrainingResult(PetProfile profile, int points, bool learned, bool starUp)
        {
            Profile = profile;
            Points = points;
            Learned = learned;
            StarUp = starUp;
        }

        public PetProfile Profile { get; }
        // Points the stat gained.
        public int Points { get; }
        // The trick was learned in this session.
        public bool Learned { get; }
        // The stat gained a star.
        public bool StarUp { get; }
    }
}
