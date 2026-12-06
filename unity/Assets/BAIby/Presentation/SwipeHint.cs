using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // A hand that sweeps across a wipe area (the diaper mat, a fish's glass) to show what to do, until the first wipe
    // lands; it comes back when the activity starts again. Purely a hint: it never takes taps.
    public sealed class SwipeHint : MonoBehaviour
    {
        private RectTransform area;
        private RectTransform hand;
        private Vector2 from;
        private Vector2 to;
        private float shownAt;

        internal void Bind(RectTransform target, Sprite icon, Vector2 fromFraction, Vector2 toFraction)
        {
            area = target;
            from = fromFraction;
            to = toFraction;
            var go = new GameObject("Swipe hint hand", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            hand = (RectTransform)go.transform;
            hand.SetParent(area, false);
            hand.anchorMin = hand.anchorMax = Vector2.zero;
            hand.sizeDelta = new Vector2(64, 64);
            var image = go.GetComponent<Image>();
            image.sprite = icon;
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.color = new Color(0.18f, 0.16f, 0.2f, 0.85f);
            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(1, 1, 1, 0.8f);
            shadow.effectDistance = new Vector2(0, -2);
            Show();
        }

        internal void Show()
        {
            if (hand == null)
                return;
            shownAt = Time.unscaledTime;
            hand.gameObject.SetActive(true);
            hand.SetAsLastSibling();
        }

        internal void Hide()
        {
            if (hand != null)
                hand.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (hand == null || !hand.gameObject.activeSelf || area == null)
                return;
            // Across and back, easing at the ends, with a little lift as it turns.
            var t = Mathf.PingPong((Time.unscaledTime - shownAt) / 1.1f, 1f);
            var ease = t * t * (3 - 2 * t);
            var size = area.rect.size;
            var point = Vector2.Lerp(from, to, ease);
            hand.anchoredPosition = new Vector2(point.x * size.x, point.y * size.y + Mathf.Sin(ease * Mathf.PI) * 14);
            hand.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(12, -12, ease));
        }
    }
}
