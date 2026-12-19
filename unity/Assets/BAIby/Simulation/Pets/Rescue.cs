using System;
using System.Collections.Generic;
using System.Linq;

namespace BAIby.Simulation.Pets
{
    // A rescue pet's personality, read from its breed's leanings with a little variety. Saved as numbers: append only.
    public enum Personality { Shy = 0, Playful = 1, Calm = 2, Curious = 3 }

    // What the player can do while meeting a rescue pet. Saved as numbers: append only.
    public enum Approach { SitQuietly = 0, OfferHand = 1, Treat = 2, Stroke = 3, Toy = 4 }

    public enum MeetOutcome { Closer, BackedOff, Chosen }

    public sealed class RescueCandidate
    {
        public PetBreed Breed { get; }
        public PetCoat Coat { get; }
        public string Name { get; }
        public Personality Personality { get; }
        public string Story { get; }

        public RescueCandidate(PetBreed breed, PetCoat coat, string name, Personality personality, string story)
        {
            Breed = breed;
            Coat = coat;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Personality = personality;
            Story = story ?? throw new ArgumentNullException(nameof(story));
        }
    }

    // How a meet-and-greet is going: steps won so far and slips along the way. Three steps at the pet's pace and the
    // pet chooses you; a slip only makes it back off a little, so nobody can fail.
    public sealed class MeetState
    {
        public Personality Personality { get; }
        public int Step { get; }
        public int Slips { get; }
        public bool Chosen => Step >= Rescue.Steps;
        public bool Perfect => Chosen && Slips == 0;

        public MeetState(Personality personality, int step = 0, int slips = 0)
        {
            Personality = personality;
            Step = Math.Max(0, Math.Min(step, Rescue.Steps));
            Slips = Math.Max(0, slips);
        }
    }

    // Little Paws Rescue (adoption story): three pets of the chosen species to meet, each with a personality and a
    // short story, then a meet-and-greet at the pet's pace. Everything is deterministic from the seed, so a visit reads
    // the same until the day changes. Breeds come only from those the household can adopt, so premium and earned rules
    // stay exactly as in the breed picker.
    public static class Rescue
    {
        public const int Steps = 3;
        public const int Candidates = 3;

        public static IReadOnlyList<Approach> PathFor(Personality personality)
        {
            switch (personality)
            {
                case Personality.Shy: return new[] { Approach.SitQuietly, Approach.OfferHand, Approach.Treat };
                case Personality.Playful: return new[] { Approach.Toy, Approach.Treat, Approach.Stroke };
                case Personality.Calm: return new[] { Approach.OfferHand, Approach.Stroke, Approach.SitQuietly };
                default: return new[] { Approach.OfferHand, Approach.Toy, Approach.Treat };
            }
        }

        public static (MeetState State, MeetOutcome Outcome) Try(MeetState state, Approach approach)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));
            if (state.Chosen)
                return (state, MeetOutcome.Chosen);
            if (PathFor(state.Personality)[state.Step] != approach)
                return (new MeetState(state.Personality, state.Step, state.Slips + 1), MeetOutcome.BackedOff);
            var next = new MeetState(state.Personality, state.Step + 1, state.Slips);
            return (next, next.Chosen ? MeetOutcome.Chosen : MeetOutcome.Closer);
        }

        public static string Describe(Personality personality)
        {
            switch (personality)
            {
                case Personality.Shy: return "Shy";
                case Personality.Playful: return "Playful";
                case Personality.Calm: return "Calm";
                default: return "Curious";
            }
        }

        public static Personality PersonalityOf(BreedDefinition breed, long seed)
        {
            if (breed == null)
                throw new ArgumentNullException(nameof(breed));
            var jitter = (int)(Mix(seed, 7) % 31) - 15;
            var lively = breed.LivelyBias + jitter;
            var bold = breed.BoldBias - jitter / 2;
            if (bold <= -8)
                return Personality.Shy;
            if (lively >= 8)
                return Personality.Playful;
            if (lively <= -8)
                return Personality.Calm;
            return Personality.Curious;
        }

        // taken: the own names of the street cats already home (StreetCats.Name of their coats); those are not offered again
        // (the next street cat comes instead).
        public static IReadOnlyList<RescueCandidate> CandidatesFor(Species species, IReadOnlyList<BreedDefinition> adoptable, long seed,
            IEnumerable<string> taken = null)
        {
            if (adoptable == null)
                throw new ArgumentNullException(nameof(adoptable));
            var here = taken == null ? new HashSet<string>() : new HashSet<string>(taken.Where(n => n != null), StringComparer.OrdinalIgnoreCase);
            // Every street cat already home: none is left to rescue.
            var streetLeft = StreetCats.Coats.Any(c => !here.Contains(StreetCats.Name(c) ?? string.Empty));
            var breeds = adoptable.Where(b => b.Species == species && b.AvailableNow && (streetLeft || b.Breed != PetBreed.StreetCat)).ToList();
            if (breeds.Count == 0)
                return Array.Empty<RescueCandidate>();

            var names = NamesFor(species);
            var usedNames = new HashSet<string>();
            var usedStories = new HashSet<int>();
            var picked = new List<RescueCandidate>();
            // Distinct breeds first; a species with fewer adoptable breeds repeats them with other coats and personalities.
            var order = breeds.OrderBy(b => Mix(seed, (int)b.Breed)).ToList();
            for (var i = 0; i < Candidates; i++)
            {
                var breed = order[i % order.Count];
                var salt = Mix(seed, 100 + i);
                var coat = breed.Coats.Count == 0 ? breed.DefaultCoat : breed.Coats[(int)(salt % (ulong)breed.Coats.Count)];
                // A street cat comes with its own name (and the next street cat when that one is already here).
                bool Free(PetCoat c) => !usedNames.Contains(StreetCats.Name(c) ?? string.Empty) && !here.Contains(StreetCats.Name(c) ?? string.Empty);
                if (breed.Breed == PetBreed.StreetCat)
                    for (var k = 0; k < breed.Coats.Count && !Free(coat); k++)
                        coat = breed.Coats[(int)((salt + (ulong)k + 1) % (ulong)breed.Coats.Count)];
                var own = breed.Breed == PetBreed.StreetCat && Free(coat) ? StreetCats.Name(coat) : null;
                string name;
                var n = (int)(Mix(seed, 200 + i) % (ulong)names.Length);
                if (own != null && usedNames.Add(own))
                    name = own;
                else
                    do
                    {
                        name = names[n % names.Length];
                        n++;
                    } while (!usedNames.Add(name));
                var personality = PersonalityOf(breed, (long)Mix(seed, 300 + i));
                // Two pets never share a backstory: the other line of the same personality, then the next personality.
                var line = (int)(Mix(seed, 400 + i) % 2);
                for (var k = 0; !usedStories.Add((int)personality * 2 + line); k++)
                {
                    line = 1 - line;
                    if (k % 2 == 1)
                        personality = (Personality)(((int)personality + 1) % 4);
                }

                var story = own != null && name == own ? StreetCats.Story(coat) : StoryFor(species, personality, name, (ulong)line);
                picked.Add(new RescueCandidate(breed.Breed, coat, name, personality, story));
            }

            return picked.AsReadOnly();
        }

        private static string StoryFor(Species species, Personality personality, string name, ulong salt)
        {
            var home = species == Species.Fish ? "tank" : species == Species.Dog ? "kennel" : "pen";
            string[] lines;
            switch (personality)
            {
                case Personality.Shy:
                    lines = new[]
                    {
                        $"{name} hides at the back of the {home} but peeks out when it's quiet.",
                        $"{name} was found alone and still takes a while to trust new faces.",
                    };
                    break;
                case Personality.Playful:
                    lines = new[]
                    {
                        $"{name} turns everything into a game and never seems to run out of bounce.",
                        $"{name} came in with a litter of five and was always the first to play.",
                    };
                    break;
                case Personality.Calm:
                    lines = new[]
                    {
                        $"{name} loves a sunny spot and a slow, quiet afternoon.",
                        $"{name} lived with an older lady who moved somewhere pets can't go.",
                    };
                    break;
                default:
                    lines = new[]
                    {
                        $"{name} wants to sniff, see and know everything that's going on.",
                        $"{name} was found exploring a garden shed and has been exploring ever since.",
                    };
                    break;
            }

            return lines[(int)(salt % (ulong)lines.Length)];
        }

        private static string[] NamesFor(Species species)
        {
            switch (species)
            {
                case Species.Dog: return new[] { "Biscuit", "Maple", "Pepper", "Scout", "Honey", "Rocket", "Toffee", "Bean" };
                case Species.Fish: return new[] { "Bubbles", "Nemo", "Splash", "Coral", "Finn", "Goldie", "Pebble", "Wiggle" };
                case Species.Rabbit: return new[] { "Clover", "Thumper", "Daisy", "Hazel", "Nibbles", "Willow", "Button", "Juniper" };
                case Species.Hamster: return new[] { "Peanut", "Mochi", "Squeak", "Hazel", "Pip", "Cashew", "Nugget", "Bramble" };
                default: return new[] { "Pip", "Luna", "Milo", "Pumpkin", "Smudge", "Tiger", "Olive", "Socks" };
            }
        }

        private static ulong Mix(long seed, int salt)
        {
            var x = (ulong)seed * 0x9E3779B97F4A7C15UL + (ulong)(uint)salt * 0xBF58476D1CE4E5B9UL;
            x ^= x >> 31;
            x *= 0x94D049BB133111EBUL;
            x ^= x >> 29;
            return x;
        }

        private static ulong Mix(ulong seed, int salt) => Mix((long)seed, salt);
    }
}
