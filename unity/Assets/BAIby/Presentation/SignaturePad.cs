using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // A small pad to sign with a finger (or the mouse): drags draw soft ink dots along the stroke. The strokes are kept
    // on a 100 x 40 grid and written as "x,y;x,y|x,y;..." so the household can save them (HouseholdManifest.Signatures)
    // and the certificate can draw them again. Read-only pads only draw a saved signature.
    public sealed class SignaturePad : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        private const int GridW = 100;
        private const int GridH = 40;
        private const int MaxDots = 700;

        private readonly List<List<Vector2Int>> strokes = new List<List<Vector2Int>>();
        private readonly List<GameObject> dots = new List<GameObject>();
        private RectTransform rect;
        private Color ink = new Color(0.18f, 0.16f, 0.2f, 1);

        public bool ReadOnly { get; set; }
        public System.Action Changed { get; set; }
        public int PointCount { get; private set; }

        private void Awake() => rect = (RectTransform)transform;

        public void Clear()
        {
            strokes.Clear();
            PointCount = 0;
            foreach (var dot in dots)
                Destroy(dot);
            dots.Clear();
            Changed?.Invoke();
        }

        public void OnPointerDown(PointerEventData data)
        {
            if (ReadOnly)
                return;
            strokes.Add(new List<Vector2Int>());
            AddPoint(data);
        }

        public void OnDrag(PointerEventData data)
        {
            if (!ReadOnly)
                AddPoint(data);
        }

        private void AddPoint(PointerEventData data)
        {
            if (strokes.Count == 0 || !RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, data.position,
                    data.pressEventCamera, out var local))
                return;
            var r = rect.rect;
            var p = new Vector2Int(Mathf.Clamp(Mathf.RoundToInt((local.x - r.xMin) / r.width * GridW), 0, GridW),
                Mathf.Clamp(Mathf.RoundToInt((local.y - r.yMin) / r.height * GridH), 0, GridH));
            var stroke = strokes[strokes.Count - 1];
            if (stroke.Count > 0 && stroke[stroke.Count - 1] == p)
                return;
            var from = stroke.Count > 0 ? stroke[stroke.Count - 1] : p;
            stroke.Add(p);
            PointCount++;
            DrawSegment(from, p);
            Changed?.Invoke();
        }

        public string Encode()
        {
            var text = new StringBuilder();
            foreach (var stroke in strokes)
            {
                if (stroke.Count == 0)
                    continue;
                if (text.Length > 0)
                    text.Append('|');
                for (var i = 0; i < stroke.Count; i++)
                {
                    if (i > 0)
                        text.Append(';');
                    text.Append(stroke[i].x.ToString(CultureInfo.InvariantCulture)).Append(',')
                        .Append(stroke[i].y.ToString(CultureInfo.InvariantCulture));
                }
            }

            // Too long to save: keep the start of the signature.
            var value = text.ToString();
            if (value.Length > 2400)
                value = value.Substring(0, value.LastIndexOf(';', 2399));
            return value;
        }

        public void Show(string encoded)
        {
            Clear();
            if (string.IsNullOrEmpty(encoded))
                return;
            foreach (var part in encoded.Split('|'))
            {
                var stroke = new List<Vector2Int>();
                foreach (var point in part.Split(';'))
                {
                    var xy = point.Split(',');
                    if (xy.Length == 2 && int.TryParse(xy[0], out var x) && int.TryParse(xy[1], out var y))
                    {
                        var p = new Vector2Int(x, y);
                        DrawSegment(stroke.Count > 0 ? stroke[stroke.Count - 1] : p, p);
                        stroke.Add(p);
                    }
                }

                strokes.Add(stroke);
                PointCount += stroke.Count;
            }
        }

        // Ink dots every couple of grid units between two points, so a quick stroke stays joined up.
        private void DrawSegment(Vector2Int a, Vector2Int b)
        {
            if (rect == null)
                rect = (RectTransform)transform;
            var steps = Mathf.Max(1, Mathf.CeilToInt(Vector2Int.Distance(a, b) / 0.8f));
            for (var i = 1; i <= steps && dots.Count < MaxDots; i++)
            {
                var t = (float)i / steps;
                var g = Vector2.Lerp(a, b, t);
                var dot = new GameObject("Ink", typeof(RectTransform), typeof(Image));
                var dr = (RectTransform)dot.transform;
                dr.SetParent(transform, false);
                dr.anchorMin = dr.anchorMax = new Vector2(g.x / GridW, g.y / GridH);
                dr.sizeDelta = new Vector2(7, 7);
                var image = dot.GetComponent<Image>();
                image.color = ink;
                image.raycastTarget = false;
                dots.Add(dot);
            }
        }
    }
}
