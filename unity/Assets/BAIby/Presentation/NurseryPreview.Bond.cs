using System.Collections.Generic;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // The bond you can see and feel. Every touch gets an answer on screen: a paw ripple where you tap the floor, a
    // little emote over the pet ("!" when it notices you, a heart for a boop, "?" while it is still shy), and a ring
    // of love that fills while you stroke it; a full ring is real petting care (its Pet, Gentle hold or Groom), so the
    // gesture is the care. How it behaves follows the bond tier (PetVisuals.SetTrust): a new pet keeps its distance,
    // a best friend runs to you and now and then comes over on its own just to be near you. Until each gesture has been
    // tried once, a hand shows how (tap, stroke, call) with no words, after a few quiet seconds in the room.
    public sealed partial class NurseryPreview
    {
        private const int StrokesForCare = 6;
        private const float StrokeCareRest = 25;
        private const float CoachAfter = 4;

        private RectTransform emote;
        private Image emoteIcon;
        private Text emoteText;
        private float emoteBorn = -100;
        private float lastNotice = -100;

        private readonly List<(RectTransform Rect, Image Ring, Image Paw, float Born)> ripples =
            new List<(RectTransform, Image, Image, float)>();

        private RectTransform loveRing;
        private Image loveFill;
        private int strokes;
        // Whose room the strokes were in; a pause or another pet starts the count again.
        private int strokeSlot = -1;
        private const float StrokePause = 8;
        private float lastStrokeShown = -100;
        private float strokeCareAt = -100;

        private RectTransform coach;
        private Image coachHand;
        private float lastRoomTouch;
        private float nextAffection;
        private float nextSparkle;

        private enum Gesture { Tap, Stroke, Call }

        private static string LearnedKey(Gesture gesture) => "baiby.learned." + gesture.ToString().ToLowerInvariant();

        private static bool Learned(Gesture gesture)
        {
            try
            {
                return PlayerPrefs.GetInt(LearnedKey(gesture), 0) == 1;
            }
            catch (System.Exception)
            {
                return true;
            }
        }

        private static void Learn(Gesture gesture)
        {
            try
            {
                if (PlayerPrefs.GetInt(LearnedKey(gesture), 0) == 1)
                    return;
                PlayerPrefs.SetInt(LearnedKey(gesture), 1);
                PlayerPrefs.Save();
            }
            catch (System.Exception)
            {
                // Without storage the hint simply shows again next time.
            }
        }

        // --- Answers to touch ---------------------------------------------------------------------------------------

        private void NoteRoomTouch() => lastRoomTouch = Time.unscaledTime;

        // It noticed you: "!" (not every time, or it would nag).
        private void PetNoticed()
        {
            if (Time.unscaledTime - lastNotice < 6)
                return;
            lastNotice = Time.unscaledTime;
            ShowEmote(null, "!");
        }

        private void PetBooped()
        {
            Learn(Gesture.Tap);
            ShowEmote("Heart", null);
        }

        private void PetCalled(Vector2 at, bool coming)
        {
            Learn(Gesture.Call);
            ShowRipple(at);
            // A shy pet hesitates: it comes part of the way and wonders.
            if (coming && petStage.Trust == 0)
                ShowEmote(null, "?");
        }

        private void PetStroked()
        {
            var now = Time.unscaledTime;
            if (petSlot != strokeSlot || now - lastStrokeShown > StrokePause)
                strokes = 0;
            strokeSlot = petSlot;
            lastStrokeShown = now;
            if (now - strokeCareAt < StrokeCareRest)
                return;
            strokes++;
            if (strokes >= 2)
                Learn(Gesture.Stroke);
            if (strokes == 3)
                petStage.SlowBlink();
            if (strokes < StrokesForCare)
                return;

            strokes = 0;
            strokeCareAt = now;
            var state = FindCompanion(petSlot)?.PetState;
            var verb = state != null ? StrokeVerb(state.Species) : null;
            if (verb.HasValue && !household.IsResting(petSlot))
                CarePet(verb.Value);
            else
                FloatHearts(5);
            ShowEmote("Heart", null);
        }

        // How the pet feels, from -1 (a need left low) to 1 (every need well looked after): its lowest need decides, a
        // fussy or upset mood pulls it down, and a happy moment (a gift it brought, a new skill, a want answered) lifts it.
        private float PetMoodOf(PetState state)
        {
            if (state == null)
                return 0;
            if (IsPoorly(state))
                return -1;
            var lowest = 100.0;
            foreach (var meter in household.PetCatalog.Get(state.Species).Meters)
                lowest = System.Math.Min(lowest, state.Meter(meter.Meter));
            var mood = Mathf.Clamp((float)((lowest - 45) / 30), -1, 1);
            if (state.Care?.Mood == BAIby.Simulation.CareMood.Upset)
                mood = Mathf.Min(mood, -0.7f);
            else if (state.Care?.Mood == BAIby.Simulation.CareMood.Fussy)
                mood = Mathf.Min(mood, -0.3f);
            else if (FindCompanion(petSlot) is BAIby.Application.HouseholdCompanion companion && companion.PetState == state && HappyMoment(companion))
                mood = Mathf.Max(mood, 0.8f);
            return mood;
        }

        // The care a good long stroke counts as, for the species that have one.
        private PetVerb? StrokeVerb(Species species)
        {
            foreach (var verb in household.PetCatalog.Get(species).Verbs)
            {
                if (verb.Verb == PetVerb.Pet || verb.Verb == PetVerb.GentleHold || verb.Verb == PetVerb.Groom)
                    return verb.Verb;
            }

            return null;
        }

        // --- Pieces on screen ---------------------------------------------------------------------------------------

        private void BuildBondPieces()
        {
            emote = Box("Pet emote", safeArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-26, -26),
                new Vector2(26, 26));
            var ground = Surface(emote, Color.white);
            SoftShapes.Disc(ground);
            SoftShapes.Lift(emote.gameObject);
            ground.raycastTarget = false;
            emoteIcon = IconAt("Icon", emote, "Heart", new Color(0.93f, 0.45f, 0.55f, 1), new Vector2(0.5f, 0.5f), Vector2.zero, 30);
            emoteIcon.raycastTarget = false;
            emoteText = Label("Mark", emote, "!", 34, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero,
                FontStyle.Bold);
            emote.gameObject.SetActive(false);

            loveRing = Box("Love ring", safeArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-32, -32),
                new Vector2(32, 32));
            var back = Surface(loveRing, new Color(1, 1, 1, 0.9f));
            SoftShapes.Disc(back);
            back.raycastTarget = false;
            var fillBox = Box("Fill", loveRing, Vector2.zero, Vector2.one, new Vector2(4, 4), new Vector2(-4, -4));
            loveFill = Surface(fillBox, new Color(0.93f, 0.45f, 0.55f, 1));
            SoftShapes.Trim(loveFill);
            loveFill.type = Image.Type.Filled;
            loveFill.fillMethod = Image.FillMethod.Radial360;
            loveFill.fillOrigin = (int)Image.Origin360.Top;
            loveFill.raycastTarget = false;
            var heart = IconAt("Heart", loveRing, "Heart", new Color(0.93f, 0.45f, 0.55f, 1), new Vector2(0.5f, 0.5f), Vector2.zero, 26);
            heart.raycastTarget = false;
            loveRing.gameObject.SetActive(false);

            coach = Box("Gesture coach", safeArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-34, -34),
                new Vector2(34, 34));
            var hand = Surface(coach, Color.white);
            SoftShapes.Disc(hand);
            SoftShapes.Lift(coach.gameObject);
            hand.raycastTarget = false;
            coachHand = IconAt("Hand", coach, "Pet", Ink, new Vector2(0.5f, 0.5f), Vector2.zero, 40);
            coachHand.raycastTarget = false;
            coach.gameObject.SetActive(false);
        }

        private void ShowEmote(string icon, string mark)
        {
            if (safeArea == null)
                return;
            if (emote == null)
                BuildBondPieces();
            emoteIcon.gameObject.SetActive(icon != null);
            if (icon != null)
            {
                emoteIcon.sprite = Icon(icon);
                emoteIcon.color = icon == "Star" ? new Color(0.96f, 0.72f, 0.2f, 1) : new Color(0.93f, 0.45f, 0.55f, 1);
            }
            emoteText.gameObject.SetActive(mark != null);
            emoteText.text = mark ?? string.Empty;
            emoteBorn = Time.unscaledTime;
        }

        private void ShowRipple(Vector2 screen)
        {
            if (safeArea == null)
                return;
            var rect = Box("Floor ripple", safeArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-30, -30),
                new Vector2(30, 30));
            var ring = Surface(rect, new Color(1, 1, 1, 0.85f));
            SoftShapes.Trim(ring);
            ring.raycastTarget = false;
            var paw = IconAt("Paw", rect, "Paw", new Color(1, 1, 1, 0.95f), new Vector2(0.5f, 0.5f), Vector2.zero, 26);
            paw.raycastTarget = false;
            rect.anchoredPosition = HintLocal(screen);
            ripples.Add((rect, ring, paw, Time.unscaledTime));
        }

        // Every frame (from UpdateThought): emote, ripples, the love ring, the coach and a best friend's visits.
        private void UpdateBond(float now)
        {
            var inRoom = view == HouseholdView.PetRoom && petPanel == PetPanel.Care && petStage != null;
            var pet = default(Rect);
            var onScreen = inRoom && petStage.TryGetScreenRect(out pet);

            UpdateBites(now);
            for (var i = ripples.Count - 1; i >= 0; i--)
            {
                var (rect, ring, paw, born) = ripples[i];
                var t = (now - born) / 0.7f;
                if (rect == null || t >= 1)
                {
                    if (rect != null)
                        Destroy(rect.gameObject);
                    ripples.RemoveAt(i);
                    continue;
                }

                ring.rectTransform.localScale = Vector3.one * (0.4f + t * 1.4f);
                ring.color = new Color(1, 1, 1, 0.85f * (1 - t));
                paw.color = new Color(1, 1, 1, t < 0.5f ? 0.95f : 0.95f * (1 - (t - 0.5f) * 2));
            }

            if (emote == null)
            {
                if (!onScreen)
                    return;
                BuildBondPieces();
            }

            // The emote: pops in above its head (opposite the thought bubble), rises a little and fades.
            var age = now - emoteBorn;
            var showEmote = onScreen && age < 1.3f;
            emote.gameObject.SetActive(showEmote);
            if (showEmote)
            {
                var at = new Vector2(pet.center.x - pet.width * 0.28f, Mathf.Min(pet.yMax + Screen.height * 0.02f, Screen.height * 0.8f));
                emote.anchoredPosition = HintLocal(at) + new Vector2(0, age * 22);
                var pop = age < 0.25f ? Mathf.Sin(age / 0.25f * Mathf.PI * 0.5f) * 1.15f : age < 0.4f ? 1.15f - (age - 0.25f) : 1;
                emote.localScale = Vector3.one * pop;
                var fade = age > 1f ? 1 - (age - 1f) / 0.3f : 1;
                foreach (var image in emote.GetComponentsInChildren<Graphic>())
                    image.canvasRenderer.SetAlpha(fade);
                emote.SetAsLastSibling();
            }

            // The love ring: while stroking (and a moment after), filling towards a petting care.
            var stroking = onScreen && now - lastStrokeShown < 1.2f && now - strokeCareAt >= StrokeCareRest - 0.01f;
            var justDone = onScreen && now - strokeCareAt < 1.2f;
            loveRing.gameObject.SetActive(stroking || justDone);
            if (stroking || justDone)
            {
                loveRing.anchoredPosition = HintLocal(new Vector2(pet.center.x, pet.yMax + Screen.height * 0.035f));
                loveFill.fillAmount = justDone ? 1 : (float)strokes / StrokesForCare;
                loveRing.localScale = Vector3.one * (justDone ? 1 + 0.15f * Mathf.Sin((now - strokeCareAt) * 12) : 1);
                loveRing.SetAsLastSibling();
            }

            if (!onScreen)
            {
                coach.gameObject.SetActive(false);
                lastRoomTouch = now;
                return;
            }

            UpdateCoach(now, pet);

            // A happy pet sparkles now and then, with nothing asked of you.
            if (now - lastRoomTouch > 5 && thoughtVerb == null && now >= nextSparkle)
            {
                if (nextSparkle > 0 && FindCompanion(petSlot)?.PetState is PetState happy && PetMoodOf(happy) > 0.6f &&
                    !household.IsResting(petSlot) && !IsSleepy(happy))
                    ShowEmote("Star", null);
                nextSparkle = now + 14 + Random.value * 10;
            }

            // A best friend sometimes comes over on its own, just to be near you.
            if (petStage.Trust == 2 && now - lastRoomTouch > 8 && thoughtVerb == null && now >= nextAffection)
            {
                // Not in the middle of something (a trick, the ball, a life-event move): it comes over afterwards.
                if (nextAffection > 0 && petStage.BusyWithMove)
                {
                    nextAffection = now + 4;
                }
                else
                {
                    if (nextAffection > 0)
                    {
                        petStage.Greet();
                        ShowEmote("Heart", null);
                        FloatHearts(2);
                    }

                    nextAffection = now + 30 + Random.value * 25;
                }
            }
        }

        // The hand that shows a gesture not tried yet, after a few quiet seconds in the room.
        private void UpdateCoach(float now, Rect pet)
        {
            Gesture? lesson = !Learned(Gesture.Tap) ? Gesture.Tap : !Learned(Gesture.Stroke) ? Gesture.Stroke
                : !Learned(Gesture.Call) ? Gesture.Call : (Gesture?)null;
            var asleep = household.IsResting(petSlot) || (FindCompanion(petSlot)?.PetState is PetState state && IsSleepy(state));
            // It shows a few seconds at a time (then rests), and never over a sleeping pet or one in a care's scene.
            var idle = now - lastRoomTouch - CoachAfter;
            var show = lesson.HasValue && !asleep && idle > 0 && idle % 9f < 4f && thoughtVerb == null && petStage.IsFree;
            coach.gameObject.SetActive(show);
            if (!show)
                return;

            var t = idle;
            var centre = new Vector2(pet.center.x, pet.center.y + pet.height * 0.1f);
            Vector2 at;
            var press = 1f;
            switch (lesson.Value)
            {
                case Gesture.Tap:
                    at = centre;
                    press = 1 - 0.18f * Mathf.Max(0, Mathf.Sin(t * 5));
                    break;
                case Gesture.Stroke:
                    at = centre + new Vector2(Mathf.Sin(t * 3) * pet.width * 0.28f, 0);
                    break;
                default:
                {
                    var side = pet.center.x > Screen.width * 0.5f ? -1 : 1;
                    at = new Vector2(Mathf.Clamp(pet.center.x + side * Screen.width * 0.32f, Screen.width * 0.15f, Screen.width * 0.85f),
                        pet.yMin + pet.height * 0.1f);
                    press = 1 - 0.18f * Mathf.Max(0, Mathf.Sin(t * 5));
                    break;
                }
            }

            coach.anchoredPosition = HintLocal(at);
            coach.localScale = Vector3.one * press;
            coach.SetAsLastSibling();
        }
    }
}
