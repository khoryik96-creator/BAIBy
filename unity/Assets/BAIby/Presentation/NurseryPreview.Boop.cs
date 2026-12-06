using System.Collections.Generic;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BAIby.Presentation
{
    // Tap the baby or the pet in its room: a happy squash and bounce (a hop and a tilt for a pet), a few hearts and a
    // giggle or the pet's little voice. Cosmetic only (care still comes from the tiles). Taps on buttons and sheets
    // are theirs; only the open room above the care sheet counts.
    public sealed partial class NurseryPreview
    {
        private float lastBoop = -1;
        private readonly List<RaycastResult> boopHits = new List<RaycastResult>();

        private void UpdateBoop()
        {
            if (!Input.GetMouseButtonDown(0) || Time.unscaledTime - lastBoop < 0.35f)
                return;
            var baby = view == HouseholdView.Nursery && session?.State != null;
            var pet = view == HouseholdView.PetRoom && FindCompanion(petSlot)?.PetState != null;
            if (!baby && !pet)
                return;

            Vector2 at = Input.mousePosition;
            // The room's open middle: above the care sheet and below the top cards.
            var y = at.y / Mathf.Max(1, Screen.height);
            if (y < 0.40f || y > 0.84f)
                return;
            if (EventSystem.current != null)
            {
                boopHits.Clear();
                EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = at }, boopHits);
                if (boopHits.Count > 0)
                    return;
            }

            lastBoop = Time.unscaledTime;
            if (baby)
            {
                nursery.Boop();
                FloatHearts(3);
                Sfx("giggle", 0.8f);
                NoteTapHeart();
            }
            else
            {
                // A tap on the floor calls the pet over; a tap on the pet itself is a boop.
                if (!petStage.IsOnPet(at) && petStage.WalkToward(at))
                {
                    lastBoop = Time.unscaledTime - 0.2f;
                    return;
                }

                petStage.Boop();
                FloatHearts(3);
                PetVoice(FindCompanion(petSlot).PetState.Species);
                NoteTapHeart();
            }
        }
    }
}
