using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BAIby.Presentation
{
    // Where the finger is on a screen that is played by sliding (a walk, a wash), from the middle of its lower edge in canvas units.
    public sealed class DragPad : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        // Those that came down here, the first one first. That one plays; another does nothing until it has gone, and one that
        // slides off a button never does.
        private readonly List<int> fingers = new List<int>();

        // Every time it moves, also as it comes down.
        public Action<Vector2> Moved { get; set; }
        public bool IsDown => fingers.Count > 0;

        public void OnPointerDown(PointerEventData touch)
        {
            // (when a call or another app comes in between, nobody may ever say that a finger has gone)
            fingers.RemoveAll(finger => finger == touch.pointerId || !IsTouching(finger));
            fingers.Add(touch.pointerId);
            Tell(touch);
        }

        public void OnDrag(PointerEventData touch) => Tell(touch);

        public void OnPointerUp(PointerEventData touch) => fingers.Remove(touch.pointerId);

        private void OnDisable() => fingers.Clear();

        private static bool IsTouching(int finger)
        {
            // The buttons of a mouse count down from -1.
            if (finger < 0)
                return Input.GetMouseButton(-1 - finger);
            for (var i = 0; i < Input.touchCount; i++)
                if (Input.GetTouch(i).fingerId == finger)
                    return true;
            return false;
        }

        private void Tell(PointerEventData touch)
        {
            if (fingers.Count == 0 || fingers[0] != touch.pointerId)
                return;
            var rect = (RectTransform)transform;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, touch.position, touch.pressEventCamera, out var at))
                Moved?.Invoke(at - new Vector2(rect.rect.center.x, rect.rect.yMin));
        }
    }
}
