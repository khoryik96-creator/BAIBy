using System;
using System.Collections.Generic;
using System.Linq;

namespace BAIby.Simulation.Pets
{
    // What brings two pets of the Big House closer when they do it together. Saved.
    public enum HouseBond { Dinner = 1, Play = 2, Nap = 3 }

    // Two pets that came closer: how close they were and are now (Housemates.Closeness).
    public sealed class FriendStep
    {
        public FriendStep(int first, int second, double from, double to)
        {
            (First, Second, From, To) = (first, second, from, to);
        }

        public int First { get; }
        public int Second { get; }
        public double From { get; }
        public double To { get; }
        public int Hearts => (int)To;

        public bool NewHeart => Hearts > (int)From;
        public bool BecameBest => NewHeart && Hearts == Housemates.MostHearts;
    }

    // How close the pets of the Big House are, two by two, and what they did together today. Three hearts are best friends.
    // They come closer in two ways: the first dinner, game and nap of a day each do it for two of those who joined in, and
    // a playdate the player asks for does more; a pet has the time for one a day. So two that are brought together every day
    // are best friends on the fifth, and someone always is on the way there. Nothing fades and nothing is lost: only a pet
    // that moves out takes its friendships along. It is all for show: no care, no stars. (Not Friends: those live next door.)
    // Immutable.
    public sealed class Housemates
    {
        public const int MostHearts = 3;
        public const int SharedGain = 1;
        public const int PlaydateGain = 2;
        // Points for the first, the second and the third heart.
        private static readonly int[] HeartsAt = { 3, 10, 21 };

        public static readonly Housemates Empty = new Housemates(null, 0, null, null);

        private readonly Dictionary<(int Low, int High), int> points = new Dictionary<(int, int), int>();

        // What does not make sense is left out: a pet with itself, no points, a value past the last heart.
        public Housemates(IEnumerable<(int First, int Second, int Points)> pairs, long day, IEnumerable<HouseBond> shared, IEnumerable<int> played)
        {
            foreach (var (first, second, value) in pairs ?? Array.Empty<(int, int, int)>())
                if (first != second && value > 0)
                    points[Pair(first, second)] = Math.Min(value, MostPoints);
            Day = day;
            Shared = new HashSet<HouseBond>(shared ?? Array.Empty<HouseBond>());
            Played = new HashSet<int>(played ?? Array.Empty<int>());
        }

        private static int MostPoints => HeartsAt[MostHearts - 1];

        // Each pair that has begun, in a steady order.
        public IEnumerable<(int First, int Second, int Points)> Pairs =>
            points.OrderBy(pair => pair.Key.Low).ThenBy(pair => pair.Key.High).Select(pair => (pair.Key.Low, pair.Key.High, pair.Value));

        // The day the next two are about (PetCareDays.DayNumber).
        public long Day { get; }
        // What two of them have already shared on it, and who had a playdate.
        public IReadOnlyCollection<HouseBond> Shared { get; }
        public IReadOnlyCollection<int> Played { get; }

        public bool IsEmpty => points.Count == 0;

        public int PointsOf(int first, int second) => points.TryGetValue(Pair(first, second), out var value) ? value : 0;

        public int HeartsOf(int first, int second) => (int)Closeness(first, second);

        public bool AreBest(int first, int second) => HeartsOf(first, second) == MostHearts;

        // Their hearts, with as much of the next one as is there: 0 to 3.
        public double Closeness(int first, int second) => Closeness(PointsOf(first, second));

        private static double Closeness(int points)
        {
            var hearts = HeartsAt.Count(at => points >= at);
            if (hearts == MostHearts)
                return hearts;
            var from = hearts == 0 ? 0 : HeartsAt[hearts - 1];
            return hearts + (points - from) / (double)(HeartsAt[hearts] - from);
        }

        public bool HasPlayed(int slot, long day) => Day == day && Played.Contains(slot);

        // How many more playdates there can be today among these.
        public int PlaydatesLeft(IEnumerable<int> slots, long day) =>
            (slots ?? throw new ArgumentNullException(nameof(slots))).Count(slot => !HasPlayed(slot, day)) / 2;

        // The first dinner, game or nap of a day brings two of those who joined in closer. At dinner and in bed it is the two
        // that are closest and not best friends yet; a game may be the beginning for any two. Null when nobody came closer.
        public (Housemates Next, FriendStep Step) Share(HouseBond bond, IReadOnlyList<int> slots, long day)
        {
            if (slots == null)
                throw new ArgumentNullException(nameof(slots));
            if (Day == day && Shared.Contains(bond))
                return (this, null);
            (int First, int Second)? two = null;
            var best = long.MinValue;
            for (var i = 0; i < slots.Count; i++)
                for (var j = i + 1; j < slots.Count; j++)
                {
                    if (slots[i] == slots[j] || AreBest(slots[i], slots[j]))
                        continue;
                    var worth = (bond == HouseBond.Play ? 0L : PointsOf(slots[i], slots[j]) * 1000L) + Lot(day, bond, Pair(slots[i], slots[j]));
                    if (worth > best)
                        (best, two) = (worth, (slots[i], slots[j]));
                }

            return two is (int first, int second) ? Closer(first, second, SharedGain, day, bond, false) : (this, (FriendStep)null);
        }

        // The two the player brought together play. Neither may have had its playdate today.
        public (Housemates Next, FriendStep Step) Playdate(int first, int second, long day)
        {
            if (first == second)
                throw new ArgumentException("A playdate is for two.", nameof(second));
            if (HasPlayed(first, day) || HasPlayed(second, day))
                throw new InvalidOperationException("One of them has had its playdate today.");
            return Closer(first, second, PlaydateGain, day, null, true);
        }

        public Housemates Without(int slot) => points.Keys.Any(pair => pair.Low == slot || pair.High == slot) || Played.Contains(slot)
            ? new Housemates(Pairs.Where(pair => pair.First != slot && pair.Second != slot), Day, Shared, Played.Where(one => one != slot))
            : this;

        private (Housemates, FriendStep) Closer(int first, int second, int by, long day, HouseBond? bond, bool playdate)
        {
            var before = PointsOf(first, second);
            var after = Math.Min(before + by, MostPoints);
            var (shared, played) = (new List<HouseBond>(), new List<int>());
            if (Day == day)
            {
                shared.AddRange(Shared);
                played.AddRange(Played);
            }

            if (bond is HouseBond one)
                shared.Add(one);
            if (playdate)
                played.AddRange(new[] { first, second });
            return (new Housemates(Pairs.Concat(new[] { (first, second, after) }), day, shared, played),
                new FriendStep(first, second, Closeness(before), Closeness(after)));
        }

        private static (int Low, int High) Pair(int first, int second) => first < second ? (first, second) : (second, first);

        // A pair's lot for one thing on one day, 0 to 999: the same whenever it is drawn.
        private static long Lot(long day, HouseBond bond, (int Low, int High) pair)
        {
            unchecked
            {
                var mixed = (ulong)day * 0x9E3779B97F4A7C15UL + (ulong)((int)bond * 4096 + pair.Low * 64 + pair.High);
                mixed = (mixed ^ (mixed >> 30)) * 0xBF58476D1CE4E5B9UL;
                mixed = (mixed ^ (mixed >> 27)) * 0x94D049BB133111EBUL;
                return (long)((mixed ^ (mixed >> 31)) % 1000);
            }
        }

        // What two best friends are called together.
        public static string TeamName(PetBreed first, Species firstSpecies, PetBreed second, Species secondSpecies)
        {
            if (first == second)
                return "Two of a kind";
            var low = firstSpecies < secondSpecies ? firstSpecies : secondSpecies;
            var high = firstSpecies < secondSpecies ? secondSpecies : firstSpecies;
            bool Are(Species one, Species other) => low == one && high == other || low == other && high == one;
            return Are(Species.Cat, Species.Cat) ? "The purr pair"
                : Are(Species.Dog, Species.Dog) ? "The wag team"
                : Are(Species.Rabbit, Species.Rabbit) ? "The bunny hoppers"
                : Are(Species.Hamster, Species.Hamster) ? "The pocket pals"
                : Are(Species.Cat, Species.Dog) ? "The odd couple"
                : Are(Species.Cat, Species.Rabbit) ? "Whiskers and ears"
                : Are(Species.Cat, Species.Hamster) ? "Cat and mouse"
                : Are(Species.Dog, Species.Rabbit) ? "Wag and hop"
                : Are(Species.Dog, Species.Hamster) ? "Big and little"
                : Are(Species.Rabbit, Species.Hamster) ? "The nibblers" : "The dream team";
        }
    }
}
