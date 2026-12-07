using UnityEngine;

namespace BAIby.Presentation
{
    // The round action button's disc: sized to its tile at layout, as large as the tile's width and height allow
    // once its caption has room underneath.
    public sealed class TileDisc : MonoBehaviour
    {
        public RectTransform Disc;
        // Tile height kept free under the disc for the caption (more on tiles with a second line).
        public float Reserve = 36;
        public float Max = 140;

        public void Fit(float width, float height)
        {
            if (Disc == null)
                return;
            var size = Mathf.Max(24, Mathf.Min(Max, Mathf.Min(width - 6, height - Reserve)));
            Disc.sizeDelta = new Vector2(size, size);
        }
    }
}
