using System;
using System.Collections.Generic;
using System.Linq;

namespace BAIby.Simulation.Pets
{
    // A title the home can earn, with the present that comes with it.
    public sealed class FameStep
    {
        public FameStep(int fame, string title, int hearts, int treats)
        {
            Fame = fame;
            Title = title;
            Hearts = hearts;
            Treats = treats;
        }

        public int Fame { get; }
        public string Title { get; }
        public int Hearts { get; }
        // For the breed of the home's strongest pet.
        public int Treats { get; }
    }

    // Home Fame (docs/home-fame.md): one number for the whole home, the best Paw Power every breed ever reached here, added up.
    // So a stronger pet helps, and so does another breed. It never goes down, also when a pet leaves.
    public static class HomeFame
    {
        public static readonly IReadOnlyList<FameStep> Steps = new[]
        {
            new FameStep(300, "Cozy Home", 100, 2),
            new FameStep(1000, "Happy Home", 300, 3),
            new FameStep(2500, "Lively Home", 800, 4),
            new FameStep(5000, "Beloved Home", 1500, 5),
            new FameStep(8000, "Shining Home", 2400, 6),
            new FameStep(12000, "Famous Home", 3600, 7),
            new FameStep(18000, "Star Home", 5400, 8),
            new FameStep(25000, "Golden Home", 7500, 9),
            new FameStep(35000, "Royal Home", 10000, 10),
            new FameStep(50000, "Magical Home", 15000, 12),
            new FameStep(75000, "Wonder Home", 22000, 14),
            new FameStep(100000, "World-Famous Home", 30000, 16),
            new FameStep(150000, "Best Home Ever", 45000, 20),
        };
    }

    // The household's fame: the best of every breed, and how many titles it has opened. Immutable.
    public sealed class FameRecord
    {
        public static readonly FameRecord Empty = new FameRecord(null, 0);

        private readonly SortedDictionary<PetBreed, int> best = new SortedDictionary<PetBreed, int>();

        public FameRecord(IReadOnlyDictionary<PetBreed, int> best, int titles)
        {
            foreach (var pair in best ?? new Dictionary<PetBreed, int>())
                if (pair.Value > 0)
                    this.best[pair.Key] = Math.Min(PawPower.MaxPower, pair.Value);
            Total = this.best.Values.Sum();
            Titles = Math.Max(0, Math.Min(HomeFame.Steps.Count, titles));
        }

        public IReadOnlyDictionary<PetBreed, int> Best => best;
        public int Total { get; }
        // How many titles were opened, in order.
        public int Titles { get; }
        public bool IsEmpty => best.Count == 0 && Titles == 0;
        // The home's title; null before the first.
        public string Title => Titles == 0 ? null : HomeFame.Steps[Titles - 1].Title;
        // The next one; null after the last.
        public FameStep Next => Titles < HomeFame.Steps.Count ? HomeFame.Steps[Titles] : null;
        // It is earned, and its present waits.
        public bool CanOpen => Next != null && Total >= Next.Fame;
        // How far to the next title, from the one before it.
        public double Along
        {
            get
            {
                if (Next == null)
                    return 1;
                var from = Titles == 0 ? 0 : HomeFame.Steps[Titles - 1].Fame;
                return Math.Max(0, Math.Min(1, (Total - from) / (double)(Next.Fame - from)));
            }
        }

        // With the pets as they are now; the same record when none is its breed's best yet.
        public FameRecord Seen(IEnumerable<(PetBreed Breed, int Power)> pets)
        {
            Dictionary<PetBreed, int> next = null;
            foreach (var (breed, power) in pets)
            {
                if ((next ?? (IReadOnlyDictionary<PetBreed, int>)best).TryGetValue(breed, out var had) && had >= power || power <= 0)
                    continue;
                next ??= best.ToDictionary(pair => pair.Key, pair => pair.Value);
                next[breed] = power;
            }

            return next == null ? this : new FameRecord(next, Titles);
        }

        // The next title is the home's from now on; null while it isn't earned.
        public FameRecord Open() => CanOpen ? new FameRecord(best, Titles + 1) : null;
    }
}
