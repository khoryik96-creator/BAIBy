using System.Collections.Generic;
using BAIby.Simulation;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BAIby.Presentation
{
    // Touching the room. The baby: a tap is a happy squash and bounce with hearts and a giggle. The pet answers your
    // finger: it turns to look the moment you touch the room; a tap on it is a boop (a hop, hearts, its little voice);
    // stroking it makes it purr and sends up hearts; a tap on the floor calls it over; holding and dragging along the
    // floor has it trot after your finger. Cosmetic only (care still comes from the tiles and the thought bubble), but
    // boops and strokes fill the tap-heart meter. Taps on buttons and sheets are theirs; only the open room counts.
    public sealed partial class NurseryPreview
    {
        private float lastBoop = -1;
        private readonly List<RaycastResult> boopHits = new List<RaycastResult>();
        // The touch in progress in a pet's room: where it started, whether it started on the pet, and whether it has
        // become a drag (following, or stroking when it started on the pet).
        private bool petTouch;
        private Vector2 petTouchFrom;
        private float petTouchAt;
        private bool petTouchOnPet;
        private bool petTouchDragging;
        private float lastStroke = -1;
        private Vector2 lastStrokeAt;

        // Recent boops on the pet: a few are fun, but tapping on and on makes it cross (be gentle!).
        private readonly Queue<float> boopTimes = new Queue<float>();
        private const int BoopsTooMany = 6;
        private const float BoopWindow = 3.5f;

        private const float DragPixels = 18;
        private const float StrokeEvery = 0.28f;

        private void UpdateBoop()
        {
            var baby = view == HouseholdView.Nursery && session?.State != null;
            var pet = view == HouseholdView.PetRoom && petPanel == PetPanel.Care && FindCompanion(petSlot)?.PetState != null;
            if (pet)
            {
                UpdatePetTouch();
                return;
            }

            petTouch = false;
            if (!baby || !Input.GetMouseButtonDown(0) || Time.unscaledTime - lastBoop < 0.35f)
                return;
            Vector2 at = Input.mousePosition;
            if (!InOpenRoom(at))
                return;

            lastBoop = Time.unscaledTime;
            nursery.Boop();
            FloatHearts(3);
            Sfx("giggle", 0.8f);
            NoteTapHeart();
        }

        // The room's open middle: above the care sheet, below the top cards, and not on any button or card.
        private bool InOpenRoom(Vector2 at)
        {
            var y = at.y / Mathf.Max(1, Screen.height);
            if (y < 0.30f || y > 0.84f)
                return false;
            if (EventSystem.current == null)
                return true;
            boopHits.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = at }, boopHits);
            return boopHits.Count == 0;
        }

        private void UpdatePetTouch()
        {
            Vector2 at = Input.mousePosition;
            var now = Time.unscaledTime;
            if (Input.GetMouseButtonDown(0))
            {
                petTouch = InOpenRoom(at);
                if (!petTouch)
                    return;
                // A visiting neighbourhood cat answers its own taps.
                if (TryGreetVisitor(at))
                {
                    petTouch = false;
                    return;
                }

                petTouchFrom = at;
                petTouchAt = now;
                petTouchOnPet = petStage.IsOnPet(at);
                petTouchDragging = false;
                NoteRoomTouch();
                // It notices you straight away: a turn towards your finger and a little perk.
                if (!petTouchOnPet)
                {
                    petStage.LookToward(at);
                    PetNoticed();
                }

                return;
            }

            if (!petTouch)
                return;

            if (Input.GetMouseButton(0))
            {
                NoteRoomTouch();
                if (!petTouchDragging && ((at - petTouchFrom).magnitude > DragPixels || (!petTouchOnPet && now - petTouchAt > 0.3f)))
                {
                    petTouchDragging = true;
                    lastStrokeAt = at;
                }

                if (!petTouchDragging)
                    return;
                if (petTouchOnPet)
                {
                    // Stroking: every so often, while the finger keeps moving over the pet, a purr and a heart.
                    if (now - lastStroke > StrokeEvery && (at - lastStrokeAt).magnitude > DragPixels && petStage.IsOnPet(at))
                    {
                        lastStroke = now;
                        lastStrokeAt = at;
                        petStage.Purr();
                        FloatHearts(1);
                        NoteTapHeart();
                        PetStroked();
                    }
                }
                else
                {
                    petStage.Follow(at);
                    Learn(Gesture.Call);
                }

                return;
            }

            petTouch = false;
            if (!Input.GetMouseButtonUp(0) || petTouchDragging || now - lastBoop < 0.3f)
                return;
            lastBoop = now;
            if (petTouchOnPet)
            {
                if (petStage.TrySwat(at))
                    return;
                boopTimes.Enqueue(now);
                while (boopTimes.Count > 0 && now - boopTimes.Peek() > BoopWindow)
                    boopTimes.Dequeue();
                if (boopTimes.Count >= BoopsTooMany && petStage.Feeling == BAIby.Character.PetFeeling.None)
                {
                    boopTimes.Clear();
                    petStage.Feel(BAIby.Character.PetFeeling.Angry, 2.6f);
                    if (!petStage.TrySwat(at))
                        petStage.Boop();
                    return;
                }

                // A sick pet winces at a poke.
                if (petStage.Condition == CareCondition.Sick && petStage.Feeling == BAIby.Character.PetFeeling.None)
                    petStage.Feel(BAIby.Character.PetFeeling.Hurt, 1.8f);
                petStage.Boop();
                FloatHearts(3);
                PetVoice(FindCompanion(petSlot).PetState.Species);
                NoteTapHeart();
                PetBooped();
            }
            else if (petStage.WalkToward(at))
            {
                PetCalled(at, true);
            }
            else
            {
                ShowRipple(at);
                // Somewhere it can't go (a pen, a tank, or it is resting): a boop says hello instead.
                petStage.Boop();
                FloatHearts(2);
            }
        }
    }
}
