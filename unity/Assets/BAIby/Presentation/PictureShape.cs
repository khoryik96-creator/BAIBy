using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Draws its Image's picture as a card with round corners that it fills: cropped to the card's shape, never stretched. The
    // edge is feathered by about a pixel, so a picture laid over a sticker's ground meets its outline cleanly and needs no
    // mask.
    [RequireComponent(typeof(Image))]
    [DisallowMultipleComponent]
    public sealed class PictureShape : BaseMeshEffect
    {
        private const int Steps = 10;
        private const float Feather = 1.2f;

        private static readonly List<Vector2> Points = new List<Vector2>();

        private float radius = 30;
        private Vector2 focus = new Vector2(0.5f, 0.5f);
        private float zoom = 1;
        // The part that shows, once Slide has chosen it.
        private Rect? window;

        // The corner radius in canvas units, and which part shows when the picture is larger than the card: (0, 0) keeps its
        // lower left corner, (1, 1) its upper right one. A zoom of 2 shows half of it each way.
        public void Set(float cornerRadius, Vector2 focusPoint, float zoomIn = 1)
        {
            radius = cornerRadius;
            focus = focusPoint;
            zoom = Mathf.Max(1, zoomIn);
            window = null;
            if (graphic != null)
                graphic.SetVerticesDirty();
        }

        // Shows exactly this part of the picture, measured in its own widths and heights from its lower left corner. Past the
        // picture's edges it goes on the way its texture wraps: a road starts again, a sky keeps its colour.
        public void Slide(float cornerRadius, Rect part)
        {
            if (radius == cornerRadius && window == part)
                return;
            radius = cornerRadius;
            window = part;
            if (graphic != null)
                graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper mesh)
        {
            var image = graphic as Image;
            if (!IsActive() || image == null || image.sprite == null)
                return;

            var card = image.GetPixelAdjustedRect();
            mesh.Clear();
            if (card.width <= 0 || card.height <= 0)
                return;

            // The part of the picture that covers the card.
            var whole = UnityEngine.Sprites.DataUtility.GetOuterUV(image.sprite);
            var picture = image.sprite.rect.width / Mathf.Max(1, image.sprite.rect.height);
            var shape = card.width / card.height;
            var part = (picture > shape ? new Vector2(shape / picture, 1) : new Vector2(1, picture / shape)) / zoom;
            var from = new Vector2((1 - part.x) * focus.x, (1 - part.y) * focus.y);
            if (window is Rect chosen)
                (part, from) = (chosen.size, chosen.position);

            var colour = image.color;
            var clear = colour;
            clear.a = 0;
            var corner = Mathf.Clamp(radius, 0, Mathf.Min(card.width, card.height) / 2);

            Vector2 At(Vector2 point) => new Vector2(
                Mathf.LerpUnclamped(whole.x, whole.z, from.x + part.x * Mathf.Clamp01((point.x - card.xMin) / card.width)),
                Mathf.LerpUnclamped(whole.y, whole.w, from.y + part.y * Mathf.Clamp01((point.y - card.yMin) / card.height)));

            int Ring(float inset, Color32 shade)
            {
                var first = mesh.currentVertCount;
                Outline(card, corner, inset);
                foreach (var point in Points)
                    mesh.AddVert(point, shade, At(point));
                return first;
            }

            var outer = Ring(0, clear);
            var inner = Ring(Feather, colour);
            var centre = mesh.currentVertCount;
            mesh.AddVert(card.center, colour, At(card.center));
            var count = Points.Count;
            for (var i = 0; i < count; i++)
            {
                var next = (i + 1) % count;
                mesh.AddTriangle(outer + i, outer + next, inner + next);
                mesh.AddTriangle(outer + i, inner + next, inner + i);
                mesh.AddTriangle(centre, inner + i, inner + next);
            }
        }

        // The card's outline, clockwise from its top left corner.
        private static void Outline(Rect card, float corner, float inset)
        {
            Points.Clear();
            var bend = Mathf.Max(0, corner - inset);
            Corner(new Vector2(card.xMin + inset + bend, card.yMax - inset - bend), bend, 180);
            Corner(new Vector2(card.xMax - inset - bend, card.yMax - inset - bend), bend, 90);
            Corner(new Vector2(card.xMax - inset - bend, card.yMin + inset + bend), bend, 0);
            Corner(new Vector2(card.xMin + inset + bend, card.yMin + inset + bend), bend, -90);
        }

        private static void Corner(Vector2 centre, float bend, float from)
        {
            for (var i = 0; i <= Steps; i++)
            {
                var angle = (from - 90f * i / Steps) * Mathf.Deg2Rad;
                Points.Add(centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * bend);
            }
        }
    }
}
