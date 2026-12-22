using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Draws its Image as a road that winds smoothly through a few points of its rect: its colour, with an outline along both
    // sides and dashes down the middle.
    [RequireComponent(typeof(Image))]
    [DisallowMultipleComponent]
    public sealed class RoadShape : BaseMeshEffect
    {
        // Pieces between two points; enough for a smooth bend on a phone.
        private const int Pieces = 14;
        private const float Feather = 1.4f;
        private const float Dash = 26;
        private const float Gap = 24;

        private readonly List<Vector2> points = new List<Vector2>();
        private readonly List<Vector2> line = new List<Vector2>();
        private float width = 60;
        private float outline = 5;
        private Color ink = Color.black;
        private Color dashes = Color.white;

        // The points from the road's start to its end, measured from the middle of the rect.
        public void Set(IReadOnlyList<Vector2> through, float roadWidth, float outlineWidth, Color outlineColour, Color dashColour)
        {
            points.Clear();
            points.AddRange(through);
            (width, outline, ink, dashes) = (roadWidth, outlineWidth, outlineColour, dashColour);
            line.Clear();
            for (var i = 0; i < points.Count - 1; i++)
                for (var piece = 0; piece < Pieces; piece++)
                    line.Add(At(i + piece / (float)Pieces));
            if (points.Count > 0)
                line.Add(points[points.Count - 1]);
            if (graphic != null)
                graphic.SetVerticesDirty();
        }

        // A place on the road: 0 is the first point, 1 the second, 1.5 halfway from there to the third.
        public Vector2 At(float along)
        {
            if (points.Count == 0)
                return Vector2.zero;
            var from = Mathf.Clamp(Mathf.FloorToInt(along), 0, Mathf.Max(0, points.Count - 2));
            var t = Mathf.Clamp01(along - from);
            Vector2 a = Point(from - 1), b = Point(from), c = Point(from + 1), d = Point(from + 2);
            // A curve through b and c that leaves each along the line between its neighbours.
            return 0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * (t * t) + (3 * b - a - 3 * c + d) * (t * t * t));
        }

        // Past either end the road would run on straight.
        private Vector2 Point(int index)
        {
            var last = points.Count - 1;
            if (last == 0)
                return points[0];
            return index < 0 ? 2 * points[0] - points[1] : index > last ? 2 * points[last] - points[last - 1] : points[index];
        }

        public override void ModifyMesh(VertexHelper mesh)
        {
            var image = graphic as Image;
            if (!IsActive() || image == null || line.Count < 2)
                return;

            mesh.Clear();
            var middle = image.rectTransform.rect.center;
            var clear = ink;
            clear.a = 0;
            Ribbon(mesh, middle, -width / 2 - outline - Feather, -width / 2 - outline, clear, ink);
            Ribbon(mesh, middle, -width / 2 - outline, width / 2 + outline, ink, ink);
            Ribbon(mesh, middle, width / 2 + outline, width / 2 + outline + Feather, ink, clear);
            Ribbon(mesh, middle, -width / 2, width / 2, image.color, image.color);
            Dashes(mesh, middle);
        }

        // A band along the whole road, between two distances from its middle line.
        private void Ribbon(VertexHelper mesh, Vector2 middle, float left, float right, Color leftColour, Color rightColour)
        {
            var first = mesh.currentVertCount;
            for (var i = 0; i < line.Count; i++)
            {
                var side = Side(i);
                mesh.AddVert(middle + line[i] + side * left, leftColour, Vector2.zero);
                mesh.AddVert(middle + line[i] + side * right, rightColour, Vector2.zero);
                if (i == 0)
                    continue;
                var at = first + i * 2;
                mesh.AddTriangle(at - 2, at - 1, at + 1);
                mesh.AddTriangle(at - 2, at + 1, at);
            }
        }

        private void Dashes(VertexHelper mesh, Vector2 middle)
        {
            const float half = 3.5f;
            var walked = 0f;
            for (var i = 1; i < line.Count; i++)
            {
                var step = Vector2.Distance(line[i - 1], line[i]);
                // The part of this piece that a dash covers.
                for (var start = Mathf.Floor(walked / (Dash + Gap)) * (Dash + Gap); start < walked + step; start += Dash + Gap)
                {
                    var from = Mathf.Max(start, walked);
                    var to = Mathf.Min(start + Dash, walked + step);
                    if (to <= from)
                        continue;
                    Vector2 a = middle + Vector2.Lerp(line[i - 1], line[i], (from - walked) / step);
                    Vector2 b = middle + Vector2.Lerp(line[i - 1], line[i], (to - walked) / step);
                    var side = Side(i) * half;
                    var first = mesh.currentVertCount;
                    mesh.AddVert(a - side, dashes, Vector2.zero);
                    mesh.AddVert(a + side, dashes, Vector2.zero);
                    mesh.AddVert(b + side, dashes, Vector2.zero);
                    mesh.AddVert(b - side, dashes, Vector2.zero);
                    mesh.AddTriangle(first, first + 1, first + 2);
                    mesh.AddTriangle(first, first + 2, first + 3);
                }

                walked += step;
            }
        }

        // Square to the road at one of its pieces' ends.
        private Vector2 Side(int index)
        {
            var ahead = (line[Mathf.Min(index + 1, line.Count - 1)] - line[Mathf.Max(index - 1, 0)]).normalized;
            return new Vector2(-ahead.y, ahead.x);
        }
    }
}
