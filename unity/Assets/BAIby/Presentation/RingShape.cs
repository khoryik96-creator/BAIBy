using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Draws its Image as an open ring with an outline on both sides. The Image's own colour fills it clockwise from the top,
    // as far as Share; the rest is the track.
    [RequireComponent(typeof(Image))]
    [DisallowMultipleComponent]
    public sealed class RingShape : BaseMeshEffect
    {
        private const int Pieces = 72;
        private const float Feather = 1.4f;

        private float width = 16;
        private float outline = 5;
        private Color ink = Color.black;
        private Color track = Color.white;
        private float share;

        // Widths in canvas units: the coloured band, and the outline on either side of it. Both lie inside the rect.
        public void Set(float bandWidth, float outlineWidth, Color outlineColour, Color trackColour)
        {
            (width, outline, ink, track) = (bandWidth, outlineWidth, outlineColour, trackColour);
            Redraw();
        }

        // How much of the ring is filled, from 0 to 1.
        public float Share
        {
            get => share;
            set
            {
                value = Mathf.Clamp01(value);
                if (Mathf.Approximately(value, share))
                    return;
                share = value;
                Redraw();
            }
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

            var rect = image.rectTransform.rect;
            var edge = Mathf.Min(rect.width, rect.height) / 2;
            mesh.Clear();
            if (edge <= 0)
                return;

            var outer = Mathf.Max(0, edge - outline);
            var inner = Mathf.Max(0, outer - width);
            var hole = Mathf.Max(0, inner - outline);
            var clear = ink;
            clear.a = 0;
            Band(mesh, rect.center, edge, edge + Feather, ink, clear, 0, 1);
            Band(mesh, rect.center, outer, edge, ink, ink, 0, 1);
            Band(mesh, rect.center, inner, outer, image.color, image.color, 0, share);
            Band(mesh, rect.center, inner, outer, track, track, share, 1);
            Band(mesh, rect.center, hole, inner, ink, ink, 0, 1);
            Band(mesh, rect.center, Mathf.Max(0, hole - Feather), hole, clear, ink, 0, 1);
        }

        // The part of the ring between two radii and two shares of the way round.
        private static void Band(VertexHelper mesh, Vector2 middle, float near, float far, Color nearColour, Color farColour, float from,
            float to)
        {
            if (to <= from || far <= near)
                return;
            var pieces = Mathf.CeilToInt(Pieces * (to - from));
            var first = mesh.currentVertCount;
            for (var i = 0; i <= pieces; i++)
            {
                var turn = Mathf.Lerp(from, to, i / (float)pieces) * 2 * Mathf.PI;
                var way = new Vector2(Mathf.Sin(turn), Mathf.Cos(turn));
                mesh.AddVert(middle + way * near, nearColour, Vector2.zero);
                mesh.AddVert(middle + way * far, farColour, Vector2.zero);
                if (i == 0)
                    continue;
                var at = first + i * 2;
                mesh.AddTriangle(at - 2, at - 1, at + 1);
                mesh.AddTriangle(at - 2, at + 1, at);
            }
        }
    }
}
