using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // A row that scrolls sideways, on a page that may scroll up and down. Unity gives a drag to the inner one of the two, so
    // a swipe up that starts on the row would move nothing: when it sets off up or down, the row hands it to the page.
    public sealed class RowScroll : ScrollRect
    {
        private ScrollRect Page => transform.parent.GetComponentInParent<ScrollRect>();

        public override void OnInitializePotentialDrag(PointerEventData eventData)
        {
            base.OnInitializePotentialDrag(eventData);
            // A finger on the row holds a gliding page, as it does anywhere else on it.
            var page = Page;
            if (page != null)
                page.OnInitializePotentialDrag(eventData);
        }

        public override void OnBeginDrag(PointerEventData eventData)
        {
            var way = eventData.position - eventData.pressPosition;
            var page = Mathf.Abs(way.y) > Mathf.Abs(way.x) ? Page : null;
            if (page == null)
            {
                base.OnBeginDrag(eventData);
                return;
            }

            // The rest of the swipe goes straight there.
            eventData.pointerDrag = page.gameObject;
            page.OnBeginDrag(eventData);
        }
    }
}
