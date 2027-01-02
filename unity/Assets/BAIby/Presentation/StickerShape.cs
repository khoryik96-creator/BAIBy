using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Draws its Image as a sticker: the Image's own colour inside an outline, standing on a lip. A strong colour (the main action,
    // what is chosen, what calls) has the ink of the drawings; paper and the soft grounds have a thin line of their own colour, a
    // shade deeper, so that a page of cards stays quiet.
    // The shape follows the Image's sprite (NurseryPreview.SoftShapes: a rounded card of any radius, a pill, a disc, a
    // plain rectangle, or a filled image as a bar with round ends), so changing the radius, the colour or the fill amount
    // needs no call here. Outline and fill share one edge and never overlap, so a faded or disabled sticker stays clean;
    // the edges are feathered by about a pixel, because an overlay canvas may have no anti-aliasing.
    [RequireComponent(typeof(Image))]
    [DisallowMultipleComponent]
    public sealed class StickerShape : BaseMeshEffect
    {
        // Points per rounded corner, and the width of the feathered edges in canvas units.
        private const int Steps = 10;
        private const float Feather = 1.2f;

        private static readonly List<Vector2> Points = new List<Vector2>();

        private float outline = 5.5f;
        private float lip = 7.4f;
        private Color ink = Color.black;
        private bool roundBottom = true;
        private float sunk;

        public float Lip => lip;

        // Widths in canvas units. The outline sits inside the rect; the lip hangs below it.
        public void Set(float outlineWidth, float lipHeight, Color colour, bool roundBottomCorners = true)
        {
            outline = outlineWidth;
            lip = lipHeight;
            ink = colour;
            roundBottom = roundBottomCorners;
            Redraw();
        }

        // How far the face has been pressed towards the foot of its lip, in canvas units (PressBounce).
        public void Sink(float units)
        {
            units = Mathf.Clamp(units, 0, lip);
            if (Mathf.Approximately(units, sunk))
                return;
            sunk = units;
            Redraw();
        }

        private const float QuietWidth = 0.62f, QuietLip = 0.62f;

        // Paper, cream and the soft grounds.
        private static bool IsQuiet(Color colour)
        {
            var most = Mathf.Max(colour.r, Mathf.Max(colour.g, colour.b));
            var least = Mathf.Min(colour.r, Mathf.Min(colour.g, colour.b));
            // (butter yellow is the strongest of them, and lighter than any full colour)
            return most > 0.9f && (most - least < 0.28f || colour.g > 0.88f && most - least < 0.36f);
        }

        private static Color Deeper(Color colour)
        {
            var line = Color.Lerp(colour, new Color(0.66f, 0.45f, 0.3f), 0.24f);
            line.a = 1;
            return line;
        }

        private void Redraw()
        {
            if (graphic != null)
                graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper mesh)
        {
            var image = graphic as Image;
            if (!IsActive() || image == null)
                return;

            var face = image.GetPixelAdjustedRect();
            var radius = 0f;
            if (image.sprite != null && image.type == Image.Type.Simple && image.preserveAspect)
            {
                // A disc: the largest square in the middle, fully round.
                var side = Mathf.Min(face.width, face.height);
                face = new Rect(face.center.x - side / 2, face.center.y - side / 2, side, side);
                radius = side / 2;
            }
            else if (image.sprite != null && image.type == Image.Type.Sliced)
            {
                // SoftShapes' sliced cards keep a 2-pixel margin between their corner and the slice.
                radius = (image.sprite.border.x - 2) / Mathf.Max(0.01f, image.pixelsPerUnitMultiplier);
            }
            else if (image.type == Image.Type.Filled)
            {
                // A bar: as long as its fill amount, and never shorter than its two round ends.
                face.width = image.fillAmount <= 0.001f ? 0 : Mathf.Max(face.height, face.width * image.fillAmount);
                radius = face.height / 2;
            }

            if (face.width <= 0 || face.height <= 0)
            {
                mesh.Clear();
                return;
            }

            radius = Mathf.Clamp(radius, 0, Mathf.Min(face.width, face.height) / 2);
            var quiet = IsQuiet(image.color);
            var width = Mathf.Min(quiet ? outline * QuietWidth : outline, Mathf.Min(face.width, face.height) / 2);
            var lip = quiet ? this.lip * QuietLip : this.lip;
            var sunk = Mathf.Min(this.sunk, lip);

            Color32 fill = image.color;
            var edge = quiet ? Deeper(image.color) : ink;
            edge.a *= image.color.a;
            Color32 line = edge;
            var clear = line;
            clear.a = 0;
            var uv = Middle(image.sprite);
            var half = Feather / 2;

            mesh.Clear();
            var outside = new Rect(face.x, face.y - (lip - sunk), face.width, face.height + lip - sunk);
            var a = Ring(mesh, outside, radius, half, clear, uv);
            var b = Ring(mesh, outside, radius, -half, line, uv);
            Bridge(mesh, a, b);
            if (width > Feather)
            {
                var c = Ring(mesh, face, radius, half - width, line, uv);
                Bridge(mesh, b, c);
                b = c;
            }

            var d = Ring(mesh, face, radius, -half - width, fill, uv);
            Bridge(mesh, b, d);
            var centre = mesh.currentVertCount;
            mesh.AddVert(face.center, fill, uv);
            for (var i = 0; i < Points.Count; i++)
                mesh.AddTriangle(centre, d + i, d + (i + 1) % Points.Count);
        }

        // Adds the outline of a rounded rectangle grown by `grow` (negative: inset), clockwise from the top left corner.
        // Returns the index of its first point; every ring has the same number of points, so rings bridge one to one.
        private int Ring(VertexHelper mesh, Rect bounds, float radius, float grow, Color32 colour, Vector2 uv)
        {
            var first = mesh.currentVertCount;
            Points.Clear();
            var left = bounds.xMin - grow;
            var right = bounds.xMax + grow;
            var bottom = bounds.yMin - grow;
            var top = bounds.yMax + grow;
            var upper = Mathf.Max(0, radius + grow);
            var lower = roundBottom ? upper : 0;
            Corner(new Vector2(left + upper, top - upper), upper, 180);
            Corner(new Vector2(right - upper, top - upper), upper, 90);
            Corner(new Vector2(right - lower, bottom + lower), lower, 0);
            Corner(new Vector2(left + lower, bottom + lower), lower, -90);
            foreach (var point in Points)
                mesh.AddVert(point, colour, uv);
            return first;
        }

        private static void Corner(Vector2 centre, float radius, float from)
        {
            for (var i = 0; i <= Steps; i++)
            {
                var angle = (from - 90f * i / Steps) * Mathf.Deg2Rad;
                Points.Add(centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
            }
        }

        private static void Bridge(VertexHelper mesh, int outer, int inner)
        {
            var count = Points.Count;
            for (var i = 0; i < count; i++)
            {
                var next = (i + 1) % count;
                mesh.AddTriangle(outer + i, outer + next, inner + next);
                mesh.AddTriangle(outer + i, inner + next, inner + i);
            }
        }

        // A solid spot of the sprite: the middle of every SoftShapes sprite is opaque white.
        private static Vector2 Middle(Sprite sprite)
        {
            if (sprite == null)
                return new Vector2(0.5f, 0.5f);
            var uv = UnityEngine.Sprites.DataUtility.GetOuterUV(sprite);
            return new Vector2((uv.x + uv.z) / 2, (uv.y + uv.w) / 2);
        }
    }
}
