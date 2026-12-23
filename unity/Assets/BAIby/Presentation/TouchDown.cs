using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BAIby.Presentation
{
    // Answers the moment it is touched. A Button waits for the finger to lift where it landed, which is too late for
    // something that is moving.
    [DisallowMultipleComponent]
    public sealed class TouchDown : MonoBehaviour, IPointerDownHandler
    {
        public Action Touched { get; set; }

        public void OnPointerDown(PointerEventData eventData) => Touched?.Invoke();
    }
}
