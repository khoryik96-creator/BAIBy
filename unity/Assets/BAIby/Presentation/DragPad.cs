using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BAIby.Presentation
{
    // Where the finger is on a screen that is played by sliding (a walk, a wash), from the middle of its lower edge in canvas units.
    public sealed class DragPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        // Every time it moves, also as it comes down.
        public Action<Vector2> Moved { get; set; }
        public bool IsDown { get; private set; }

        public void OnPointerDown(PointerEventData touch)
        {
            IsDown = true;
            Tell(touch);
        }

        public void OnDrag(PointerEventData touch) => Tell(touch);

        public void OnPointerUp(PointerEventData touch) => IsDown = false;

        private void OnDisable() => IsDown = false;

        private void Tell(PointerEventData touch)
        {
            var rect = (RectTransform)transform;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, touch.position, touch.pressEventCamera, out var at))
                Moved?.Invoke(at - new Vector2(rect.rect.center.x, rect.rect.yMin));
        }
    }
}
