using System.Collections.Generic;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // The rescue meet and greet, hands-on: choosing an approach arms it, and you do it on the pet in the room above
    // the sheet. Sit quietly: don't touch for a few seconds. Offer a hand: hold a finger on the room. Give a treat:
    // drag the treat up to the pet (from the room, or from the Treat button on the sheet). Gentle stroke: swipe back and forth three times. Toy: tap four times to wiggle it.
    // The approach's own picture follows the finger and the pet reacts to each step. Tapping the same approach again does it
    // at once, for anyone who finds the gesture hard.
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
        // The hint that shows how to do the armed gesture until the player starts: a finger that drags the treat up a dotted
        // trail, taps the toy or presses inside a ring that fills, or a hand sweeping side to side.
        private const float HintPictureSize = 104;
        private RectTransform hintRoot;
        private Image hintPicture;
        private Image hintFinger;
        private RectTransform hintArrow;
        private CanvasGroup hintRingGroup;
        private RingShape hintRing;
        private readonly List<CanvasGroup> hintDots = new List<CanvasGroup>();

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
            rescue.ShowMeet(meeting, BreedLabel(meeting.Breed), meetState, GestureLine(approach, meeting.Name));
            rescue.Highlight(approach);
        }

        private void DisarmGesture()
        {
            armed = null;
            if (follower != null)
                follower.gameObject.SetActive(false);
            if (hintRoot != null)
                hintRoot.gameObject.SetActive(false);
        }

        // A few words; the moving hint on the pet shows how.
        private static string GestureLine(Approach approach, string name)
        {
            switch (approach)
            {
                case Approach.SitQuietly: return "Shh... stay still!";
                case Approach.OfferHand: return $"Hold your finger on {name}!";
                case Approach.Treat: return $"Drag the treat up to {name}!";
                case Approach.Stroke: return "Swipe back and forth!";
                default: return "Tap 4 times!";
            }
        }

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
            // The room above the rescue sheet and below the title card. The sheet's height depends on the screen's shape,
            // so its real top edge is used: the pet stands just above it, and a drag that starts at the pet counts.
            var inRoom = at.y > rescue.TopScreenY && at.y / Mathf.Max(1, Screen.height) < 0.86f;
            // A treat is dragged up to the pet, and the natural place to pick it up is the Treat button on the sheet: a
            // drag may start anywhere below the title card.
            var pressed = Input.GetMouseButtonDown(0) &&
                (inRoom || (approach == Approach.Treat && at.y / Mathf.Max(1, Screen.height) < 0.86f));
            var held = Input.GetMouseButton(0);
            var released = Input.GetMouseButtonUp(0);

            if (approach == Approach.SitQuietly)
            {
                UpdateGestureHint(approach, false);
                if (Input.GetMouseButtonDown(0) && Time.unscaledTime - armedAt > 0.3f)
                {
                    armedAt = Time.unscaledTime; // a touch starts the wait again
                    rescue.SetLine("Shh... stay still!");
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
                        rescue.SetLine($"Shh... {left}");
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

            ShowFollower(gestureDown && held, at, approach);
            UpdateGestureHint(approach, gestureDown && held);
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
                        // Up far enough, or from the sheet into the room where the pet is.
                        if (at.y - gestureStart.y > Screen.height * 0.12f ||
                            (gestureStart.y <= rescue.TopScreenY && at.y > rescue.TopScreenY + Screen.height * 0.03f))
                        {
                            Complete(approach);
                            return;
                        }

                        rescue.SetLine("Higher!");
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

        // Screen fractions used until the pet is on screen: where a drag starts and where the pet sits.
        private static readonly Vector2 HintLow = new Vector2(0.5f, 0.36f);
        private static readonly Vector2 HintPet = new Vector2(0.5f, 0.48f);

        private Vector2 HintPoint(Vector2 fraction) => HintLocal(new Vector2(fraction.x * Screen.width, fraction.y * Screen.height));

        private Vector2 HintLocal(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(safeArea, screen, null, out var local);
            return local;
        }

        // Where the hint points: the pet's face (the upper middle of its pose) and, for the treat, a start point off to
        // the side and below it, so the drag shown is the one that counts (upwards, towards the pet).
        private (Vector2 Low, Vector2 Pet) HintPoints()
        {
            if (petStage != null && petStage.TryGetScreenRect(out var rect))
            {
                var face = new Vector2(rect.center.x, rect.yMin + rect.height * 0.62f);
                var start = new Vector2(Mathf.Min(rect.xMax + Screen.width * 0.04f, Screen.width * 0.86f),
                    Mathf.Max(rect.yMin - Screen.height * 0.02f, face.y - Screen.height * 0.2f));
                if (face.y - start.y < Screen.height * 0.13f)
                    start.y = face.y - Screen.height * 0.13f;
                return (HintLocal(start), HintLocal(face));
            }

            return (HintPoint(HintLow), HintPoint(HintPet));
        }

        private void BuildGestureHint()
        {
            var middle = new Vector2(0.5f, 0.5f);
            hintRoot = Box("Gesture hint", safeArea, middle, middle, Vector2.zero, Vector2.zero);
            for (var i = 0; i < 5; i++)
            {
                var dot = Surface(Box("Trail " + i, hintRoot, middle, middle, new Vector2(-11, -11), new Vector2(11, 11)), Paper);
                SoftShapes.Disc(dot);
                Edge(dot, 2);
                hintDots.Add(dot.gameObject.AddComponent<CanvasGroup>());
            }

            hintArrow = ArtAt("Arrow", hintRoot, "Arrow", middle, Vector2.zero, 74).rectTransform;

            // Around the pet's face, so it shows through.
            var ring = Surface(Box("Ring", hintRoot, middle, middle, new Vector2(-124, -124), new Vector2(124, 124)), Fern);
            hintRingGroup = ring.gameObject.AddComponent<CanvasGroup>();
            hintRing = ring.gameObject.AddComponent<RingShape>();
            hintRing.Set(16, 5, Ink, Paper);

            hintPicture = ArtAt("Picture", hintRoot, "Hands", middle, Vector2.zero, HintPictureSize);
            hintFinger = ArtAt("Finger", hintRoot, "Finger", middle, Vector2.zero, HintPictureSize);
        }

        // Every frame while a gesture is armed: the looping hint, hidden once the player is mid-gesture (the hold ring
        // stays and fills).
        private void UpdateGestureHint(Approach approach, bool busy)
        {
            if (safeArea == null)
                return;
            if (hintRoot == null)
                BuildGestureHint();
            var holding = approach == Approach.OfferHand && busy;
            var show = !busy || holding;
            hintRoot.gameObject.SetActive(show);
            if (!show)
                return;
            hintRoot.SetAsLastSibling();
            var t = Time.unscaledTime - armedAt;
            var (low, pet) = HintPoints();
            for (var i = 0; i < hintDots.Count; i++)
            {
                hintDots[i].gameObject.SetActive(approach == Approach.Treat);
                var along = (i + 0.5f) / hintDots.Count;
                ((RectTransform)hintDots[i].transform).anchoredPosition = Vector2.Lerp(low, pet, along);
                // The trail lights up one dot after another, in time with the treat.
                hintDots[i].alpha = 0.45f + 0.55f * Mathf.Clamp01(1 - Mathf.Repeat(t / 1.6f - along, 1f) * 3);
            }

            hintArrow.gameObject.SetActive(approach == Approach.Treat);
            hintRing.gameObject.SetActive(approach == Approach.OfferHand || approach == Approach.SitQuietly || approach == Approach.Toy);
            hintPicture.gameObject.SetActive(approach == Approach.Treat || approach == Approach.Stroke || approach == Approach.Toy);
            hintFinger.gameObject.SetActive(!busy && (approach == Approach.Treat || approach == Approach.OfferHand || approach == Approach.Toy));
            SetArt(hintPicture, RescuePanel.ApproachArt(approach));
            var picture = hintPicture.rectTransform;
            var ring = (RectTransform)hintRing.transform;
            // Where the finger's picture goes for its tip to touch a point.
            Vector2 Tip(Vector2 at) => at + new Vector2(0.125f, -0.375f) * HintPictureSize;
            picture.localRotation = Quaternion.identity;
            ring.anchoredPosition = pet;
            ring.localScale = Vector3.one;
            hintRingGroup.alpha = 1;
            hintRing.Share = 0;
            var alpha = 1f;
            switch (approach)
            {
                case Approach.Treat:
                {
                    // The finger drags the treat up from below the pet to it; both fade there and start again.
                    var k = Mathf.Repeat(t / 1.6f, 1f);
                    picture.anchoredPosition = Vector2.Lerp(low, pet, 1 - (1 - k) * (1 - k));
                    hintFinger.rectTransform.anchoredPosition = Tip(picture.anchoredPosition + new Vector2(6, -14));
                    alpha = k < 0.8f ? 1 : 1 - (k - 0.8f) / 0.2f;
                    // The arrow sits beside the trail's middle and points along it, towards the pet.
                    var way = pet - low;
                    var side = new Vector2(way.y, -way.x).normalized * 84;
                    hintArrow.anchoredPosition = Vector2.Lerp(low, pet, 0.5f) + side + way.normalized * (Mathf.Sin(t * 5) * 8);
                    hintArrow.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg - 90);
                    break;
                }
                case Approach.Stroke:
                {
                    // A hand sweeping back and forth across the pet.
                    var swing = Mathf.Sin(t * 3.2f);
                    picture.anchoredPosition = pet + new Vector2(swing * 120, -20);
                    picture.localRotation = Quaternion.Euler(0, 0, -swing * 12);
                    break;
                }
                case Approach.Toy:
                {
                    // A finger taps the toy in front of the pet, and a ring ripples out.
                    var k = Mathf.Repeat(t / 0.9f, 1f);
                    var toy = pet + new Vector2(0, -70);
                    picture.anchoredPosition = toy + new Vector2(0, Mathf.Sin(k * Mathf.PI) * 14);
                    hintFinger.rectTransform.anchoredPosition = Tip(toy) + new Vector2(1, -1) * (Mathf.Sin(k * Mathf.PI) * 30);
                    ring.anchoredPosition = toy;
                    ring.localScale = Vector3.one * (0.4f + k * 0.6f);
                    hintRingGroup.alpha = 1 - k;
                    break;
                }
                case Approach.OfferHand:
                {
                    // Press and hold: a pulsing ring, filling while the finger stays down.
                    ring.localScale = Vector3.one * (holding ? 1.06f : 1 + 0.05f * Mathf.Sin(t * 4));
                    hintRing.Share = holding ? gestureProgress / HoldSeconds : 0;
                    hintFinger.rectTransform.anchoredPosition = Tip(pet) + new Vector2(1, -1) * (4 + 4 * Mathf.Sin(t * 4));
                    break;
                }
                case Approach.SitQuietly:
                {
                    // A calm ring that fills as the seconds pass.
                    hintRing.Share = (Time.unscaledTime - armedAt) / SitSeconds;
                    break;
                }
            }

            hintPicture.color = hintFinger.color = WithAlpha(Color.white, alpha);
        }

        // The approach's picture, just above the finger so the finger doesn't hide it.
        private void ShowFollower(bool shown, Vector2 at, Approach approach)
        {
            if (safeArea == null)
                return;
            if (follower == null)
            {
                followerImage = ArtAt("Gesture follower", safeArea, "Hands", new Vector2(0.5f, 0.5f), Vector2.zero, 116);
                follower = followerImage.rectTransform;
            }

            follower.gameObject.SetActive(shown);
            if (!shown)
                return;
            follower.SetAsLastSibling();
            SetArt(followerImage, RescuePanel.ApproachArt(approach));
            follower.anchoredPosition = HintLocal(at) + new Vector2(0, Px(34));
        }
    }
}
