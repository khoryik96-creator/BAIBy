using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Draws its Image as a dashed outline with round corners: something still to find. The dashes are as long as each other all
    // the way round, whatever the shape's size, down to a small card or a circle.
    [RequireComponent(typeof(Image))]
    [DisallowMultipleComponent]
    public sealed class DashShape : BaseMeshEffect
    {
        private const float Feather = 1.2f;
        private static readonly Vector2[] Sides = { Vector2.up, Vector2.right, Vector2.down, Vector2.left };

        private float radius = 30;
        private float thick = 4;
        private float dash = 11;
        private float gap = 8;

        // All in canvas units: the corners' radius, how thick the line is, and how long a dash and the gap after it are, about.
        public void Set(float cornerRadius, float thickness, float dashLength, float gapLength)
        {
            (radius, thick, dash, gap) = (cornerRadius, thickness, dashLength, gapLength);
            if (graphic != null)
                graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper mesh)
        {
            var image = graphic as Image;
            if (!IsActive() || image == null)
                return;

            mesh.Clear();
            var rect = image.GetPixelAdjustedRect();
            var wide = rect.width - thick;
            var high = rect.height - thick;
            if (wide <= 0 || high <= 0 || dash <= 0)
                return;

            // The middle of the line: straight between the centres of its round corners.
            var bend = Mathf.Clamp(radius - thick / 2, 0, Mathf.Min(wide, high) / 2);
            var reach = new Vector2(wide / 2 - bend, high / 2 - bend);
            var arc = Mathf.PI / 2 * bend;
            var length = 4 * (reach.x + reach.y + arc);
            var count = Mathf.Max(4, Mathf.RoundToInt(length / (dash + gap)));
            var step = length / count;
            var drawn = step * dash / (dash + gap);
            for (var i = 0; i < count; i++)
                Draw(mesh, image.color, i * step - drawn / 2, i * step + drawn / 2);

            // The corner after a side, clockwise from the top.
            Vector2 Corner(int side) => rect.center + new Vector2(side < 2 ? reach.x : -reach.x, side == 0 || side == 3 ? reach.y : -reach.y);

            // A point of the line, this far on clockwise from the middle of its top edge, and which way is out from there.
            (Vector2 At, Vector2 Out) Along(float at)
            {
                at = Mathf.Repeat(at + reach.x, length);
                for (var side = 0; side < 4; side++)
                {
                    var straight = 2 * (side % 2 == 0 ? reach.x : reach.y);
                    if (at < straight)
                        return (Vector2.Lerp(Corner((side + 3) % 4), Corner(side), at / straight) + Sides[side] * bend, Sides[side]);
                    at -= straight;
                    if (at < arc)
                    {
                        var turn = at / arc * Mathf.PI / 2;
                        var outward = Mathf.Cos(turn) * Sides[side] + Mathf.Sin(turn) * Sides[(side + 1) % 4];
                        return (Corner(side) + outward * bend, outward);
                    }

                    at -= arc;
                }

                return (Corner(3) + Sides[0] * bend, Sides[0]);
            }

            void Draw(VertexHelper onto, Color colour, float from, float to)
            {
                // Round a corner a dash bends with it.
                var bends = (Along(from).Out - Along(to).Out).sqrMagnitude > 0.0001f ? 3 : 0;
                Cut(onto, colour, from - Feather / 2, 0, true);
                Cut(onto, colour, from + Feather / 2, 1, false);
                for (var i = 1; i <= bends; i++)
                    Cut(onto, colour, Mathf.Lerp(from, to, i / (bends + 1f)), 1, false);
                Cut(onto, colour, to - Feather / 2, 1, false);
                Cut(onto, colour, to + Feather / 2, 0, false);
            }

            // Across the line here; joined to the one before unless a dash starts.
            void Cut(VertexHelper onto, Color colour, float at, float alpha, bool starts)
            {
                var (point, outward) = Along(at);
                var clear = colour;
                clear.a = 0;
                colour.a *= alpha;
                var half = thick / 2;
                var first = onto.currentVertCount;
                onto.AddVert(point + outward * (half + Feather / 2), clear, Vector2.zero);
                onto.AddVert(point + outward * (half - Feather / 2), colour, Vector2.zero);
                onto.AddVert(point - outward * (half - Feather / 2), colour, Vector2.zero);
                onto.AddVert(point - outward * (half + Feather / 2), clear, Vector2.zero);
                if (starts)
                    return;
                for (var i = 0; i < 3; i++)
                {
                    onto.AddTriangle(first - 4 + i, first + i, first + i + 1);
                    onto.AddTriangle(first - 4 + i, first + i + 1, first - 3 + i);
                }
            }
        }
    }
}
