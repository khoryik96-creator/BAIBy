using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // The rescue meet and greet, hands-on: choosing an approach arms it, and you do it on the pet in the room above
    // the sheet. Sit quietly: don't touch for a few seconds. Offer a hand: hold a finger on the room. Give a treat:
    // drag the treat up to the pet. Gentle stroke: swipe back and forth three times. Toy: tap four times to wiggle it.
    // An icon follows the finger and the pet reacts to each step. Tapping the same approach again does it at once,
    // for anyone who finds the gesture hard.
    public sealed partial class NurseryPreview
    {
        private const float SitSeconds = 3f;
        private const float HoldSeconds = 1.2f;
        private const int Strokes = 3;
        private const int Wiggles = 4;
        private Approach? armed;
        private float armedAt;
        private float gestureProgress;
        private int gestureCount;
        private bool gestureDown;
        private Vector2 gestureStart;
        private int strokeDirection;
        private float lastWiggle;
        private RectTransform follower;
        private Image followerImage;

        // An approach button: arm its gesture, or do it now if it was already armed.
        private void ChooseApproach(Approach approach)
        {
            if (meeting == null || meetState == null || meetState.Chosen)
                return;
            if (armed == approach)
            {
                DisarmGesture();
                TryApproach(approach);
                return;
            }

            armed = approach;
            armedAt = Time.unscaledTime;
            gestureProgress = 0;
            gestureCount = 0;
            gestureDown = false;
            strokeDirection = 0;
            rescue.ShowMeet(meeting, BreedLabel(meeting.Breed), meetState, GestureLine(approach, meeting.Name) + " (Or tap it again.)");
            rescue.Highlight(approach);
        }

        private void DisarmGesture()
        {
            armed = null;
            if (follower != null)
                follower.gameObject.SetActive(false);
        }

        private static string GestureLine(Approach approach, string name)
        {
            switch (approach)
            {
                case Approach.SitQuietly: return $"Sit quietly: don't touch anything and let {name} come to you...";
                case Approach.OfferHand: return $"Hold your finger out to {name}: press and keep it on the room.";
                case Approach.Treat: return $"Drag the treat up to {name}.";
                case Approach.Stroke: return $"Stroke {name} gently: swipe back and forth on the room 3 times.";
                default: return $"Wiggle the toy for {name}: tap the room 4 times.";
            }
        }

        private static string GestureIcon(Approach approach) =>
            approach == Approach.OfferHand ? "Pet" : approach == Approach.Treat ? "Bowl" : approach == Approach.Stroke ? "Soothe" : "Play";

        private void UpdateGesture()
        {
            if (armed == null)
                return;
            if (view != HouseholdView.Rescue || meeting == null || meetState == null || meetState.Chosen)
            {
                DisarmGesture();
                return;
            }

            var approach = armed.Value;
            Vector2 at = Input.mousePosition;
            // The room above the rescue sheet (which takes a little under half the screen).
            var inRoom = at.y / Mathf.Max(1, Screen.height) > 0.48f && at.y / Mathf.Max(1, Screen.height) < 0.86f;
            var pressed = Input.GetMouseButtonDown(0) && inRoom;
            var held = Input.GetMouseButton(0);
            var released = Input.GetMouseButtonUp(0);

            if (approach == Approach.SitQuietly)
            {
                if (Input.GetMouseButtonDown(0) && Time.unscaledTime - armedAt > 0.3f)
                {
                    armedAt = Time.unscaledTime; // a touch starts the wait again
                    rescue.SetLine($"Shh... stay still and let {meeting.Name} come to you.");
                }

                var waited = Time.unscaledTime - armedAt;
                var left = Mathf.CeilToInt(SitSeconds - waited);
                if (waited >= SitSeconds)
                {
                    Complete(approach);
                    return;
                }

                if (left != gestureCount)
                {
                    gestureCount = left;
                    if (waited > 0.3f)
                        rescue.SetLine($"Sitting quietly... {left}");
                }

                return;
            }

            if (pressed)
            {
                gestureDown = true;
                gestureStart = at;
                if (approach == Approach.Toy && Time.unscaledTime - lastWiggle > 0.05f)
                {
                    lastWiggle = Time.unscaledTime;
                    gestureCount++;
                    petStage.Boop();
                    Sfx("pop", 0.6f);
                    rescue.SetLine($"Wiggle, wiggle! {gestureCount} of {Wiggles}");
                    if (gestureCount >= Wiggles)
                    {
                        Complete(approach);
                        return;
                    }
                }
            }

            ShowFollower(gestureDown && held, at, GestureIcon(approach));
            if (!gestureDown)
                return;

            switch (approach)
            {
                case Approach.OfferHand:
                    if (held)
                    {
                        gestureProgress += Time.unscaledDeltaTime;
                        if (gestureProgress >= HoldSeconds)
                        {
                            Complete(approach);
                            return;
                        }
                    }
                    else
                    {
                        gestureProgress = 0;
                    }

                    break;
                case Approach.Treat:
                    if (released)
                    {
                        if (at.y - gestureStart.y > Screen.height * 0.12f)
                        {
                            Complete(approach);
                            return;
                        }

                        rescue.SetLine($"Drag the treat further up, all the way to {meeting.Name}.");
                    }

                    break;
                case Approach.Stroke:
                    if (held)
                    {
                        var dx = at.x - gestureStart.x;
                        if (Mathf.Abs(dx) > Screen.width * 0.12f && (int)Mathf.Sign(dx) != strokeDirection)
                        {
                            strokeDirection = (int)Mathf.Sign(dx);
                            gestureStart = at;
                            gestureCount++;
                            petStage.Boop();
                            rescue.SetLine($"Gently... {gestureCount} of {Strokes}");
                            if (gestureCount >= Strokes)
                            {
                                Complete(approach);
                                return;
                            }
                        }
                    }

                    break;
            }

            if (released)
                gestureDown = false;
        }

        private void Complete(Approach approach)
        {
            DisarmGesture();
            TryApproach(approach);
        }

        private void ShowFollower(bool shown, Vector2 at, string icon)
        {
            if (safeArea == null)
                return;
            if (follower == null)
            {
                follower = Box("Gesture follower", safeArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(-Px(26), -Px(26)), new Vector2(Px(26), Px(26)));
                followerImage = Surface(follower, Ink);
                followerImage.preserveAspect = true;
            }

            follower.gameObject.SetActive(shown);
            if (!shown)
                return;
            follower.SetAsLastSibling();
            followerImage.sprite = Icon(icon);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(safeArea, at, null, out var local);
            follower.anchorMin = follower.anchorMax = new Vector2(0.5f, 0.5f);
            follower.anchoredPosition = local + new Vector2(0, Px(30));
        }
    }
}
