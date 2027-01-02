using System;
using System.Collections.Generic;
using BAIby.Simulation.Pets;

namespace BAIby.Character
{
    // How a pet looks on its way to a trip (docs/pet-trips.md), to the right and with its backpack on: the drawings of its walk,
    // or a single picture for a pet that has none, which hops along (a portrait) or rolls (a fish in its bowl on wheels).
    public sealed class RoadPet
    {
        public enum Going
        {
            Walks,
            Hops,
            Rolls,
        }

        // A portrait takes this many pixels for a unit; a motion drawing keeps those it has.
        private const int PortraitDetail = 2;

        private RoadPet(Going going, IReadOnlyList<Picture> steps, double footX, double footY, int detail)
        {
            Way = going;
            Steps = steps;
            FootX = footX;
            FootY = footY;
            Detail = detail;
        }

        public Going Way { get; }

        // Its pictures, all of one size.
        public IReadOnlyList<Picture> Steps { get; }

        // Where it stands on them (the middle of the pet, on the ground), in pixels from the top left.
        public double FootX { get; }
        public double FootY { get; }

        // How many pixels a unit takes. The size that goes with a motion drawing's plain size (340 x 240) is a pixel to a unit.
        public int Detail { get; }

        // One drawing of a walk: where its feet are, in its own pixels, and how many times the plain size it has.
        public readonly struct Step
        {
            public Step(Picture drawing, double footX, double footY, int detail)
            {
                Drawing = drawing ?? throw new ArgumentNullException(nameof(drawing));
                FootX = footX;
                FootY = footY;
                Detail = detail;
            }

            public Picture Drawing { get; }
            public double FootX { get; }
            public double FootY { get; }
            public int Detail { get; }
        }

        // The walk of a dog or a cat. Without the pieces of the pack it carries none (a walk with the player, docs/walks.md).
        public static RoadPet Walking(IReadOnlyList<Step> walk, PictureSheet pieces)
        {
            if (walk == null || walk.Count == 0)
                throw new ArgumentException("A walk needs its drawings.", nameof(walk));
            var detail = 1;
            foreach (var step in walk)
                detail = Math.Max(detail, step.Detail);
            // One picture's size for all of them, with room for the pack above its back.
            double left = 0, right = 0, up = 0, down = 0;
            foreach (var step in walk)
            {
                var k = (double)detail / step.Detail;
                left = Math.Max(left, step.FootX * k);
                right = Math.Max(right, (step.Drawing.Width - step.FootX) * k);
                up = Math.Max(up, step.FootY * k);
                down = Math.Max(down, (step.Drawing.Height - step.FootY) * k);
            }

            int footX = (int)Math.Ceiling(left) + 1, footY = (int)Math.Ceiling(up) + PackRoom * detail;
            int width = footX + (int)Math.Ceiling(right) + 1, height = footY + (int)Math.Ceiling(down) + 1;
            var steps = new Picture[walk.Count];
            for (var i = 0; i < steps.Length; i++)
            {
                var step = walk[i];
                steps[i] = new Picture(width, height, PixelRowOrder.BottomUp);
                if (step.Detail == detail && step.FootX == Math.Floor(step.FootX) && step.FootY == Math.Floor(step.FootY))
                    steps[i].Lay(step.Drawing, step.Drawing.All, footX - (int)step.FootX, footY - (int)step.FootY);
                else
                    steps[i].Stamp(step.Drawing, step.Drawing.All, step.FootX, step.FootY, footX, footY, (double)detail / step.Detail);
            }

            if (pieces != null)
                PetPack.PutOn(steps, pieces, detail);
            return new RoadPet(Going.Walks, steps, footX, footY, detail);
        }

        // A pack can stand this many units higher than the pet itself.
        private const int PackRoom = 24;

        // A pet as its portrait shows it, or a fish in its bowl.
        public static RoadPet Still(Species species, PostcardPet pet, PictureSheet pieces)
        {
            if (pet == null)
                throw new ArgumentNullException(nameof(pet));
            var picture = pet.OnTheRoad(PortraitDetail, out var footX, out var footY);
            if (pieces != null)
                picture = species == Species.Fish ? PetPack.OnCart(picture, pieces, PortraitDetail, ref footX, ref footY)
                    : PetPack.Behind(picture, pieces, PortraitDetail, ref footX, ref footY);
            return new RoadPet(species == Species.Fish ? Going.Rolls : Going.Hops, new[] { picture }, footX, footY, PortraitDetail);
        }
    }
}
