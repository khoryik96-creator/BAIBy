using System.Collections.Generic;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // The rescue meet and greet, hands-on: choosing an approach arms it, and you do it on the pet in the room above
    // the sheet. Sit quietly: don't touch for a few seconds. Offer a hand: hold a finger on the room. Give a treat:
    // drag the treat up to the pet (from the room, or from the Treat button on the sheet). Gentle stroke: swipe back and forth three times. Toy: tap four times to wiggle it.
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
        // The hint that shows how to do the armed gesture until the player starts: a ghost treat gliding up with an arrow and
        // a dotted trail, a hand sweeping side to side, tap ripples, or a ring that fills while a finger is held.
        private RectTransform hintRoot;
        private RectTransform hintGhost;
        private Image hintGhostIcon;
        private RectTransform hintArrow;
        private Image hintRing;
        private Image hintFill;
        private readonly List<Image> hintDots = new List<Image>();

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

            ShowFollower(gestureDown && held, at, GestureIcon(approach));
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
        // The Back chevron points left (180 degrees); this turn makes it point along 0 degrees.
        private const float ArrowTurn = -180;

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
            hintRoot = Box("Gesture hint", safeArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            for (var i = 0; i < 5; i++)
            {
                var dot = Box("Trail " + i, hintRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-7, -7), new Vector2(7, 7));
                var image = Surface(dot, new Color(1, 1, 1, 0.85f));
                SoftShapes.Disc(image);
                image.raycastTarget = false;
                hintDots.Add(image);
            }

            hintArrow = Box("Arrow", hintRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-26, -26), new Vector2(26, 26));
            var arrow = Surface(hintArrow, Color.white);
            arrow.sprite = Icon("Back");
            arrow.preserveAspect = true;
            arrow.raycastTarget = false;
            hintArrow.localRotation = Quaternion.Euler(0, 0, -90); // the Back chevron, pointing up
            SoftShapes.Lift(arrow.gameObject);

            var ring = Box("Ring", hintRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-70, -70), new Vector2(70, 70));
            hintRing = Surface(ring, new Color(1, 1, 1, 0.55f));
            SoftShapes.Trim(hintRing); // a ring, so the pet shows through
            hintRing.raycastTarget = false;
            var fill = Box("Fill", hintRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-70, -70), new Vector2(70, 70));
            hintFill = Surface(fill, Fern);
            SoftShapes.Trim(hintFill);
            hintFill.type = Image.Type.Filled;
            hintFill.fillMethod = Image.FillMethod.Radial360;
            hintFill.fillOrigin = (int)Image.Origin360.Top;
            hintFill.raycastTarget = false;

            hintGhost = Box("Ghost", hintRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-42, -42), new Vector2(42, 42));
            var disc = Surface(hintGhost, new Color(1, 1, 1, 0.92f));
            SoftShapes.Disc(disc);
            disc.raycastTarget = false;
            SoftShapes.Lift(disc.gameObject);
            hintGhostIcon = IconAt("Icon", hintGhost, "Bowl", Ink, new Vector2(0.5f, 0.5f), Vector2.zero, 44);
            hintGhostIcon.raycastTarget = false;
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
            var dots = approach == Approach.Treat;
            for (var i = 0; i < hintDots.Count; i++)
            {
                hintDots[i].gameObject.SetActive(dots);
                if (!dots)
                    continue;
                var along = (i + 0.5f) / hintDots.Count;
                ((RectTransform)hintDots[i].transform).anchoredPosition = Vector2.Lerp(low, pet, along);
                // The trail lights up one dot after another, in time with the ghost.
                var phase = Mathf.Repeat(t / 1.6f - along, 1f);
                hintDots[i].color = new Color(1, 1, 1, 0.35f + 0.6f * Mathf.Clamp01(1 - phase * 3));
            }

            hintArrow.gameObject.SetActive(approach == Approach.Treat);
            hintRing.gameObject.SetActive(approach == Approach.OfferHand || approach == Approach.SitQuietly || approach == Approach.Toy);
            hintFill.gameObject.SetActive(approach == Approach.OfferHand || approach == Approach.SitQuietly);
            hintGhost.gameObject.SetActive(approach != Approach.SitQuietly);
            hintGhostIcon.sprite = Icon(GestureIcon(approach));
            var ghostAlpha = 1f;
            switch (approach)
            {
                case Approach.Treat:
                {
                    // The treat glides up from below the pet to it, then fades and starts again.
                    var k = Mathf.Repeat(t / 1.6f, 1f);
                    var ease = 1 - (1 - k) * (1 - k);
                    hintGhost.anchoredPosition = Vector2.Lerp(low, pet, ease);
                    ghostAlpha = k < 0.8f ? 1 : 1 - (k - 0.8f) / 0.2f;
                    // The arrow sits beside the trail's middle and points along it, towards the pet.
                    var along = pet - low;
                    var side = new Vector2(along.y, -along.x).normalized * 46;
                    var bob = along.normalized * (Mathf.Sin(t * 5) * 8);
                    hintArrow.anchoredPosition = Vector2.Lerp(low, pet, 0.5f) + side + bob;
                    hintArrow.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg + ArrowTurn);
                    break;
                }
                case Approach.Stroke:
                {
                    // A hand sweeping back and forth across the pet.
                    var swing = Mathf.Sin(t * 3.2f);
                    hintGhost.anchoredPosition = pet + new Vector2(swing * 120, -20);
                    hintGhost.localRotation = Quaternion.Euler(0, 0, -swing * 12);
                    break;
                }
                case Approach.Toy:
                {
                    // A tap: the toy bounces on the pet and a ring ripples out.
                    var k = Mathf.Repeat(t / 0.9f, 1f);
                    hintGhost.anchoredPosition = pet + new Vector2(0, -10 + Mathf.Abs(Mathf.Sin(k * Mathf.PI)) * 18);
                    var ripple = (RectTransform)hintRing.transform;
                    ripple.anchoredPosition = pet;
                    ripple.localScale = Vector3.one * (0.4f + k * 0.8f);
                    hintRing.color = new Color(1, 1, 1, 0.6f * (1 - k));
                    break;
                }
                case Approach.OfferHand:
                {
                    // Press and hold: a pulsing ring, filling while the finger stays down.
                    var ringRect = (RectTransform)hintRing.transform;
                    ringRect.anchoredPosition = pet;
                    ringRect.localScale = Vector3.one * (holding ? 1 : 0.9f + 0.1f * Mathf.Sin(t * 4));
                    hintRing.color = new Color(1, 1, 1, 0.55f);
                    ((RectTransform)hintFill.transform).anchoredPosition = pet;
                    hintFill.fillAmount = holding ? Mathf.Clamp01(gestureProgress / HoldSeconds) : 0;
                    hintGhost.anchoredPosition = pet + new Vector2(0, holding ? 0 : Mathf.Sin(t * 4) * 6);
                    ghostAlpha = holding ? 0.4f : 1;
                    break;
                }
                case Approach.SitQuietly:
                {
                    // A calm ring that fills as the seconds pass.
                    var ringRect = (RectTransform)hintRing.transform;
                    ringRect.anchoredPosition = pet;
                    ringRect.localScale = Vector3.one;
                    hintRing.color = new Color(1, 1, 1, 0.45f);
                    ((RectTransform)hintFill.transform).anchoredPosition = pet;
                    hintFill.fillAmount = Mathf.Clamp01((Time.unscaledTime - armedAt) / SitSeconds);
                    break;
                }
            }

            if (approach != Approach.Stroke)
                hintGhost.localRotation = Quaternion.identity;
            foreach (var image in hintGhost.GetComponentsInChildren<Image>())
                image.color = new Color(image.color.r, image.color.g, image.color.b, approach == Approach.SitQuietly ? 0 : ghostAlpha * (image == hintGhostIcon ? 1 : 0.92f));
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
