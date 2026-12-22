using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // An action tile's parts and where they go: the picture above, its name under it and, on a care tile, the bar of the
    // need it fills along the bottom. Fit places them for the size the tile was given; in a low tile the picture stands
    // beside its name instead, so it never shrinks to a speck. A tile can also ask for attention:
    // its ground turns yellow, and a "!" sits on its corner when its need is really low.
    public sealed class TileFace : MonoBehaviour
    {
        // How far a tile's names keep from its edge, outline included.
        public const float Side = 11;
        private const float BarSide = 14;
        private const float BarHeight = 22;
        private const float DetailHeight = 33;
        // A picture smaller than this under the usual layout goes beside the name.
        private const float SmallArt = 48;

        public Image Ground;
        public Image Art;
        public Text Caption;
        // A quiet second line under the name ("Ready now"), or null.
        public Text Detail;
        public RectTransform Need;
        public GameObject Alert;
        public GameObject Heart;
        public Color Calm = Color.white;
        public Color Asking = Color.yellow;
        public float MaxArt = 128;

        private bool low;
        private bool asked;

        public bool Asks => low || asked;
        public bool Low => low;

        // The need this tile fills is really low: the "!" shows.
        public void SetLow(bool value)
        {
            low = value;
            if (Alert != null && Alert.activeSelf != value)
                Alert.SetActive(value);
            Paint();
        }

        // The little one is asking for this care (the bubble by its head points here).
        public void SetAsked(bool value)
        {
            asked = value;
            Paint();
        }

        public void Paint()
        {
            if (Ground != null)
                Ground.color = Asks ? Asking : Calm;
        }

        public void Fit(float width, float height)
        {
            // Alone in its row, a tile is much wider than it is tall: its name stands beside its picture.
            if (width > 3 * height)
            {
                FitWide(height);
                return;
            }

            Caption.alignment = TextAnchor.MiddleCenter;
            if (Detail != null)
                Detail.alignment = TextAnchor.MiddleCenter;
            var roomy = height > 170;
            var y = roomy ? 18f : 14f;
            if (Need != null)
            {
                Row(Need, y, BarHeight, BarSide);
                y += BarHeight + (roomy ? 5 : 2);
            }

            if (Detail != null && Detail.gameObject.activeSelf)
            {
                Row(Detail.rectTransform, y - 4, DetailHeight, Side);
                y += DetailHeight - 4;
            }

            var captionHeight = roomy ? 40f : 34f;
            Row(Caption.rectTransform, y, captionHeight, Side - 2);
            y += captionHeight;
            var room = height - y - 12;
            var size = Mathf.Max(24, Mathf.Min(MaxArt, Mathf.Min(room, width - 20)));
            if (size < SmallArt && FitBeside(width, height, size))
                return;
            var art = Art.rectTransform;
            art.anchorMin = art.anchorMax = new Vector2(0.5f, 0);
            art.pivot = new Vector2(0.5f, 0.5f);
            art.sizeDelta = new Vector2(size, size);
            art.anchoredPosition = new Vector2(0, y + room / 2);
        }

        // A low tile: the picture at the left and the words beside it, above the bar. False when the picture would gain little.
        private bool FitBeside(float width, float height, float above)
        {
            const float gap = 8;
            var foot = Need != null ? 14 + BarHeight + 5 : 14;
            var detailed = Detail != null && Detail.gameObject.activeSelf;
            var words = Mathf.Max(NurseryPreview.TextWidth(Caption), detailed ? NurseryPreview.TextWidth(Detail) : 0);
            var size = Mathf.Min(Mathf.Min(MaxArt, height - foot - 11), width - 2 * Side - gap - words);
            if (size < above * 1.3f)
                return false;

            // (a little to the left: the drawings have some air around them)
            var left = (width - size - gap - words) / 2 - 4;
            var start = left + size + gap;
            var middle = (foot + height - 11) / 2;
            var art = Art.rectTransform;
            art.anchorMin = art.anchorMax = Vector2.zero;
            art.pivot = new Vector2(0.5f, 0.5f);
            art.sizeDelta = new Vector2(size, size);
            art.anchoredPosition = new Vector2(left + size / 2, middle);
            // (their boxes run on to the tile's edge: a box that only just fits its words shrinks them)
            Beside(Caption, start, width, detailed ? middle - 6 : middle - 20, 40);
            if (detailed)
                Beside(Detail, start, width, middle - 4 - DetailHeight, DetailHeight);
            return true;
        }

        private static void Beside(Text text, float left, float right, float bottom, float height)
        {
            text.alignment = TextAnchor.MiddleLeft;
            var rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(right, bottom + height);
        }

        private void FitWide(float height)
        {
            const float gap = 20;
            const float spare = 60;
            var size = Mathf.Min(MaxArt, height - 28);
            var name = NurseryPreview.TextWidth(Caption);
            var left = -(size + gap + name) / 2;
            var art = Art.rectTransform;
            art.anchorMin = art.anchorMax = art.pivot = new Vector2(0.5f, 0.5f);
            art.sizeDelta = new Vector2(size, size);
            art.anchoredPosition = new Vector2(left + size / 2, 0);
            var words = Caption.rectTransform;
            words.anchorMin = new Vector2(0.5f, 0);
            words.anchorMax = new Vector2(0.5f, 1);
            words.offsetMin = new Vector2(left + size + gap, 0);
            words.offsetMax = new Vector2(left + size + gap + name + spare, 0);
            Caption.alignment = TextAnchor.MiddleLeft;
        }

        private static void Row(RectTransform rect, float bottom, float height, float inset)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.right;
            rect.offsetMin = new Vector2(inset, bottom);
            rect.offsetMax = new Vector2(-inset, bottom + height);
        }
    }
}
