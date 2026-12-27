using System;

namespace BAIby.Simulation.Pets
{
    // What a pet is born with: a gift from 0 to 10 for Smarts, Energy and Charm. Only treats from the garden gate make them
    // grow (GardenGate). One pet in 1,331 is born with a ten in all three. The adoption gives the seed (PetProfile.SeedFor),
    // so a pet from before gifts has always had its own.
    public readonly struct BirthGifts
    {
        public const int Best = 10;
        public const int Perfect = 3 * Best;

        public BirthGifts(int smarts, int energy, int charm)
        {
            Smarts = Clamp(smarts);
            Energy = Clamp(energy);
            Charm = Clamp(charm);
        }

        public int Smarts { get; }
        public int Energy { get; }
        public int Charm { get; }
        public int Total => Smarts + Energy + Charm;
        public bool IsPerfect => Total == Perfect;

        public int Of(PetStat stat) => stat == PetStat.Smarts ? Smarts : stat == PetStat.Energy ? Energy : Charm;

        // The same seed always gives the same gifts, on every runtime, and says nothing about the profile it also gives.
        public static BirthGifts Born(long seed)
        {
            var state = unchecked((ulong)seed ^ 0x5041574749465453UL);
            int Next()
            {
                // splitmix64
                unchecked
                {
                    state += 0x9E3779B97F4A7C15UL;
                    var z = state;
                    z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                    z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                    z ^= z >> 31;
                    return (int)((z >> 33) % (Best + 1));
                }
            }

            return new BirthGifts(Next(), Next(), Next());
        }

        private static int Clamp(int value) => Math.Max(0, Math.Min(Best, value));
    }

    // Paw Power: one number a pet, from about a hundred to 5,000, out of its gifts, what it has been taught (0 to 100 a
    // stat) and its level. Hearts raise the level. Breed plays no part: any pet can reach the top, and none is bought.
    public static class PawPower
    {
        public const int MaxLevel = 50;
        public const int MaxPower = 5000;
        // A perfect, fully taught pet at the last level has MaxPower.
        private const double Base = 30, PerGift = 4, PerPoint = 0.7;
        private const double MostAtFirstLevel = 3 * (Base + PerGift * BirthGifts.Best + PerPoint * PetProfile.MaxPoints);
        private const double PerLevel = (MaxPower / MostAtFirstLevel - 1) / (MaxLevel - 1);
        // Hearts an hour for each point of Paw Power, for a pet whose every need is empty; a happy pet earns twice that.
        private const double HeartsPerPoint = 0.1;

        public static int Of(BirthGifts gifts, int smarts, int energy, int charm, int level)
        {
            var sum = 3 * Base + PerGift * gifts.Total + PerPoint * (Points(smarts) + Points(energy) + Points(charm));
            return (int)Math.Round(sum * (1 + (Level(level) - 1) * PerLevel), MidpointRounding.AwayFromZero);
        }

        // Hearts to go from this level to the next; 0 at the last one.
        public static int Cost(int level) => level >= MaxLevel ? 0 : 20 + 10 * Level(level) * Level(level);

        // Happiness is 0 to 1: how full the pet's needs are.
        public static double HeartsPerHour(int power, double happiness) =>
            Math.Max(0, power) * HeartsPerPoint * (1 + Math.Max(0, Math.Min(1, happiness)));

        public static int Level(int value) => Math.Max(1, Math.Min(MaxLevel, value));

        private static int Points(int value) => Math.Max(0, Math.Min(PetProfile.MaxPoints, value));
    }
}
