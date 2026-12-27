using System.Collections.Generic;
using BAIby.Simulation.Pets;
using UnityEngine;

namespace BAIby.Character
{
    // The Big House's floor plan, in the room picture's own units (Resources/BAIby/House/Room is drawn at 1.25 pixels to a
    // unit): x from its left edge, y down from its top. Whoever stands further down the floor is nearer, and larger.
    public static class HousePlan
    {
        public const float Width = 1763;
        public const float Height = 1720;
        // Where the wall meets the floor.
        public const float Wall = 742;
        // The floor pets have to themselves: in front of what stands along the wall, and above what the buttons cover.
        public static readonly Rect Floor = Rect.MinMaxRect(110, 905, 1650, 1360);
        // What a phone shows of it when everyone is together: the middle of the room.
        public const float Centre = 900;
        public const float HalfPhone = 400;
        // The lowest part of the floor a phone shows, just above the buttons.
        public const float FloorEnd = 1440;

        public static float Depth(float y) => .8f + .45f * (y - Wall) / (1688 - Wall);

        // Where the bowls stand at dinner, in two rows; whoever eats is just behind its own.
        public static readonly Vector2[] Bowls =
        {
            new Vector2(780, 1040), new Vector2(1030, 1040), new Vector2(905, 1290), new Vector2(655, 1290), new Vector2(1155, 1290),
            new Vector2(535, 1050),
        };

        // One that does not walk keeps to its bowl, so it has the ones at the sides.
        public static readonly int[] StillBowls = { 4, 3, 1, 0, 2, 5 };

        // Where the others sit and watch when two have the middle to themselves.
        public static readonly Vector2[] Audience =
        {
            new Vector2(572, 1342), new Vector2(1228, 1342), new Vector2(815, 925), new Vector2(1010, 925),
        };

        // Where everyone is when the door opens.
        public static readonly Vector2[] Starts =
        {
            new Vector2(700, 1085), new Vector2(1040, 1000), new Vector2(900, 1215), new Vector2(600, 1270), new Vector2(1215, 1160),
            new Vector2(840, 950),
        };

        // The big bed's middle, and who lies where in it, from the back to the front.
        public static readonly Vector2 Bed = new Vector2(900, 1105);
        public static readonly Vector2 BedSize = new Vector2(680, 408);
        public static readonly Vector2[] InBed =
        {
            new Vector2(795, 1056), new Vector2(1000, 1052), new Vector2(766, 1128), new Vector2(905, 1150), new Vector2(1042, 1124),
            new Vector2(890, 1189),
        };

        // Who lies where in the bed: gives each place, in the order of InBed, the number of a pet. The large ones lie further
        // back, and friends lie side by side: `rank` is how small one is (0 the largest), `hearts` how close two are.
        public static int[] BedOrder(int count, System.Func<int, int> rank, System.Func<int, int, int> hearts)
        {
            var places = Mathf.Min(count, InBed.Length);
            var order = new int[places];
            var best = new int[places];
            var least = float.MaxValue;
            var used = new bool[count];
            Lay(0, 0);
            return best;

            void Lay(int place, float cost)
            {
                if (cost >= least)
                    return;
                if (place == places)
                {
                    least = cost;
                    System.Array.Copy(order, best, places);
                    return;
                }

                for (var pet = 0; pet < count; pet++)
                {
                    if (used[pet])
                        continue;
                    var more = cost;
                    for (var i = 0; i < place; i++)
                    {
                        // A smaller one behind a larger one, two rows worse than one.
                        more += Mathf.Max(0, rank(order[i]) - rank(pet)) * Mathf.Max(0, InBed[place].y - InBed[i].y) / 40;
                        more += hearts(order[i], pet) * (InBed[place] - InBed[i]).magnitude / 100;
                    }

                    used[pet] = true;
                    order[place] = pet;
                    Lay(place + 1, more);
                    used[pet] = false;
                }
            }
        }

        // Against the wall: a hamster's own home, which it shares with one more.
        public static readonly Vector2[] Habitats = { new Vector2(622, 876), new Vector2(872, 872), new Vector2(1290, 880) };
        public const float HabitatWidth = 230;
        public const int InHabitat = 2;

        // How large a breed is drawn: the sheets give every cat about one size, and every dog.
        internal static float Build(PetBreed breed)
        {
            switch (breed)
            {
                case PetBreed.MaineCoon: return 1.12f;
                case PetBreed.NorwegianForestCat: return 1.1f;
                case PetBreed.Ragdoll: return 1.06f;
                case PetBreed.Sphynx: return .94f;
                case PetBreed.Persian:
                case PetBreed.Bengal:
                case PetBreed.Siamese:
                case PetBreed.RussianBlue: return .96f;
                case PetBreed.Golden:
                case PetBreed.Husky:
                case PetBreed.Samoyed:
                case PetBreed.Dalmatian: return 1.18f;
                case PetBreed.BorderCollie: return 1.1f;
                case PetBreed.MixedBreed: return 1.05f;
                case PetBreed.Corgi:
                case PetBreed.FrenchBulldog:
                case PetBreed.Dachshund: return .95f;
                case PetBreed.ShihTzu:
                case PetBreed.Pekingese: return .88f;
                case PetBreed.Pomeranian: return .82f;
                case PetBreed.FlemishGiant: return 1.3f;
                case PetBreed.NetherlandDwarf: return .85f;
                default: return 1;
            }
        }

        // How tall one sits, in the walking sheets' pixels, for a pet shown by its portrait: the same as in its sheet, so it
        // does not grow or shrink when that comes.
        internal static float SeatOf(PetBreed breed, Species species, PetStage stage)
        {
            var young = stage == PetStage.Young;
            switch (species)
            {
                case Species.Cat:
                    return breed == PetBreed.NorwegianForestCat ? young ? 163 : 196 : breed == PetBreed.Persian ? young ? 146 : 175 : young ? 136 : 178;
                case Species.Dog: return GrownDogSeat(breed) * (young ? .81f : 1);
                case Species.Rabbit: return young ? 112 : 132;
                default: return young ? 72 : 84;
            }
        }

        private static float GrownDogSeat(PetBreed breed)
        {
            switch (breed)
            {
                case PetBreed.Husky:
                case PetBreed.Dalmatian: return 188;
                case PetBreed.Golden: return 185;
                case PetBreed.BorderCollie: return 179;
                case PetBreed.FrenchBulldog: return 176;
                case PetBreed.Samoyed: return 173;
                case PetBreed.Shiba: return 164;
                case PetBreed.Beagle:
                case PetBreed.Pekingese: return 159;
                case PetBreed.Corgi: return 148;
                case PetBreed.Pomeranian: return 142;
                case PetBreed.Dachshund: return 134;
                default: return 171;
            }
        }

        // Units of the plan to one pixel of the walking sheets, at the depth where Depth is 1.
        internal const float PerPixel = .8f;
    }
}
