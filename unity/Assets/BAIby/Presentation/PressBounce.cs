using UnityEngine;
using UnityEngine.EventSystems;

namespace BAIby.Presentation
{
    // Every tap feels answered: a pressed button sinks onto the foot of its lip (StickerShape) and squashes a little, then
    // springs back when it is released.
    [DisallowMultipleComponent]
    public sealed class PressBounce : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private RectTransform rect;
        private StickerShape sticker;
        private float target;
        private float press;
        private float velocity;
        private bool moved;
        private Vector2 rest;
        private Vector2 placed;

        private void Awake()
        {
            rect = (RectTransform)transform;
            sticker = GetComponent<StickerShape>();
        }

        public void OnPointerDown(PointerEventData eventData) => target = 1;

        public void OnPointerUp(PointerEventData eventData)
        {
            if (target > 0)
                velocity -= 14f; // a kick past rest, so it springs
            target = 0;
        }

        public void OnPointerExit(PointerEventData eventData) => target = 0;

        private void OnDisable()
        {
            target = press = velocity = 0;
            Apply();
        }

        private void Update()
        {
            if (target == 0 && press == 0 && velocity == 0)
                return;
            // A damped spring towards pressed (1) or released (0).
            var dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            velocity += (target - press) * 420 * dt;
            velocity *= Mathf.Exp(-20 * dt);
            press += velocity * dt;
            if (Mathf.Abs(press - target) < 0.004f && Mathf.Abs(velocity) < 0.05f)
            {
                press = target;
                velocity = 0;
            }

            Apply();
        }

        private void Apply()
        {
            if (rect == null)
                return;
            // Small tiles squash more than wide buttons, whose edges would travel too far.
            var squash = Mathf.Clamp(12f / Mathf.Max(1, rect.rect.width), 0.015f, 0.07f);
            rect.localScale = press == 0 ? Vector3.one : new Vector3(1 - squash * press, 1 - squash * press, 1);
            var depth = sticker != null ? Mathf.Clamp01(press) * sticker.Lip * 0.8f : 0;
            // A layout may have moved the button in the meantime; then its new place is where it rests.
            if (!moved || rect.anchoredPosition != placed)
                rest = rect.anchoredPosition;
            if (depth > 0 || moved)
            {
                placed = rest - new Vector2(0, depth);
                rect.anchoredPosition = placed;
                moved = depth > 0;
            }

            if (sticker != null)
                sticker.Sink(depth);
        }
    }
}
