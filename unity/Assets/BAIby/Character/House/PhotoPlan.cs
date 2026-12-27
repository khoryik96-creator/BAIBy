using System;
using System.Collections.Generic;
using BAIby.Simulation.Pets;
using UnityEngine;

namespace BAIby.Character
{
    // A family photo in the Big House (HousePlan): who stands where on the rug, in the room and on the print.
    public static class PhotoPlan
    {
        // The middle of the group, and where the two rows stand.
        private const float Middle = HousePlan.Centre;
        private const float Front = 1150;
        private const float Back = 1068;
        private const float Step = 156;
        // A little one comes a bit nearer, so nobody's paws hide it.
        private const float Little = 100;

        // The part of the room behind everyone on the print, in the plan's units: the garden door over the floor.
        public static readonly Rect Backdrop = Rect.MinMaxRect(484, 365, 1184, 1065);
        // Where the front row stands on the print, as a share of its height from the top.
        private const float FrontOnPrint = .9f;

        private static int InBack(int count) => count < 3 ? 0 : count / 2;

        // An order to stand in, from the back row's left to the front row's right: the tall ones at the back, friends beside
        // each other where that leaves them (`hearts`: how close two are), and otherwise different each time. Gives the numbers
        // of the pets as they were given.
        public static int[] LineUp(IReadOnlyList<(PetBreed Breed, Species Species, PetStage Stage)> pets, System.Random dice,
            Func<int, int, int> hearts = null)
        {
            var best = Row(pets, dice);
            var least = Apart(best);
            for (var tries = 0; hearts != null && least > 0 && tries < 30; tries++)
            {
                var next = Row(pets, dice);
                var far = Apart(next);
                if (far < least)
                    (best, least) = (next, far);
            }

            return best;

            float Apart(int[] order)
            {
                var sum = 0f;
                for (var i = 0; hearts != null && i < order.Length; i++)
                    for (var j = i + 1; j < order.Length; j++)
                        if (hearts(order[i], order[j]) is int close && close > 0)
                            sum += close * (At(i) - At(j)).magnitude;
                return sum;

                Vector2 At(int place)
                {
                    var (breed, species, stage) = pets[order[place]];
                    return Spot(place, order.Length, breed, species, stage);
                }
            }
        }

        private static int[] Row(IReadOnlyList<(PetBreed Breed, Species Species, PetStage Stage)> pets, System.Random dice)
        {
            var order = new int[pets.Count];
            var tall = new float[pets.Count];
            for (var i = 0; i < order.Length; i++)
            {
                order[i] = i;
                // (two about as tall may change places)
                tall[i] = -SitsAt(pets[i].Breed, pets[i].Species, pets[i].Stage) * (1 + .15f * (float)dice.NextDouble());
            }

            Array.Sort(tall, order);
            var back = InBack(order.Length);
            Shuffle(0, back);
            Shuffle(back, order.Length);
            return order;

            void Shuffle(int from, int to)
            {
                for (var i = to - 1; i > from; i--)
                {
                    var j = from + dice.Next(i - from + 1);
                    (order[i], order[j]) = (order[j], order[i]);
                }
            }
        }

        // The place of one of them on the plan, by its number in the order.
        public static Vector2 Spot(int index, int count, PetBreed breed, Species species, PetStage stage)
        {
            var back = InBack(count);
            var behind = index < back;
            var row = behind ? back : count - back;
            var x = ((behind ? index : index - back) - (row - 1) / 2f) * Step;
            // Two rows of the same length stand in each other's gaps.
            if (back > 0 && back * 2 == count)
                x += (behind ? -1 : 1) * Step / 4;
            var little = !behind && SitsAt(breed, species, stage) < Little;
            return new Vector2(Middle + x, (behind ? Back : Front) + (little ? 26 : 0));
        }

        // Whether it turns to the left there: everyone looks to the middle. Null in the middle.
        public static bool? FacesLeft(Vector2 spot) => Mathf.Abs(spot.x - Middle) < 30 ? (bool?)null : spot.x > Middle;

        // What the camera sees of the room, on the plan.
        public static Rect Frame(int count)
        {
            var wide = count < 3 ? count * Step + 60 : (count - InBack(count) + (count % 2 == 0 ? .5f : 0)) * Step + 50;
            wide = Mathf.Max(wide, 330);
            return Rect.MinMaxRect(Middle - wide / 2, InBack(count) > 0 ? 830 : 910, Middle + wide / 2, 1212);
        }

        // On the print everyone is nearer than in the room, the fewer the nearer, and closer together: how many of the backdrop's
        // units one of the plan's takes, and how much of the way between two of them is left.
        private static float Zoom(int count) => count == 1 ? 2.6f : count == 2 ? 2.2f : count == 3 ? 2.05f : count == 4 ? 1.85f
            : count == 5 ? 1.72f : 1.58f;
        private const float Together = .8f;

        // Where one stands on the print, as shares of its side from its top left, and how tall it sits there.
        public static (Vector2 Foot, float Tall) OnPrint(int index, int count, PetBreed breed, Species species, PetStage stage)
        {
            var spot = Spot(index, count, breed, species, stage);
            var unit = Zoom(count) / Backdrop.width;
            return (new Vector2(.5f + (spot.x - Middle) * Together * unit, FrontOnPrint + (spot.y - Front) * unit),
                SitsAt(breed, species, stage) * HousePlan.Depth(spot.y) * unit);
        }

        // Which way a portrait looks as it is drawn.
        public static bool DrawnLeft(Species species) => species == Species.Dog || species == Species.Rabbit || species == Species.Hamster;

        // How tall one sits, in the plan's units at depth 1.
        private static float SitsAt(PetBreed breed, Species species, PetStage stage) =>
            HousePlan.SeatOf(breed, species, stage) * HousePlan.PerPixel * HousePlan.Build(breed);
    }
}
