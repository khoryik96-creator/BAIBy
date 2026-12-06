using UnityEngine;
using UnityEngine.EventSystems;

namespace BAIby.Presentation
{
    // A little squash when a tile is pressed and a springy pop back when it is released, so every tap feels answered.
    public sealed class PressBounce : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private float target = 1;
        private float scale = 1;
        private float velocity;

        public void OnPointerDown(PointerEventData eventData) => target = 0.93f;

        public void OnPointerUp(PointerEventData eventData)
        {
            if (target < 1)
                velocity += 2.2f; // a kick past rest, so it springs
            target = 1;
        }

        public void OnPointerExit(PointerEventData eventData) => target = 1;

        private void OnDisable()
        {
            target = scale = 1;
            velocity = 0;
            transform.localScale = Vector3.one;
        }

        private void Update()
        {
            // A damped spring towards the target scale.
            var dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            velocity += (target - scale) * 320 * dt;
            velocity *= Mathf.Exp(-18 * dt);
            scale += velocity * dt;
            if (Mathf.Abs(scale - target) < 0.0005f && Mathf.Abs(velocity) < 0.001f)
                scale = target;
            transform.localScale = new Vector3(scale, scale, 1);
        }
    }
}
