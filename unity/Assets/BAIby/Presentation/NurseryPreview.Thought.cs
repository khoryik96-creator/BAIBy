using System.Collections.Generic;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // The little one says how it feels: a small bubble by its head ("I'm hungry!") for its lowest need, once that is under
    // WantBelow, bobbing gently and following it about the room. The tile that helps turns yellow at the same time, and
    // when it is in another tab that tab wears a dot, so the bubble and the button always point the same way. A tap on the
    // bubble does what the tile does, so a new player never has to read the bars to know what to do. Below LowNeed the
    // bubble turns yellow too and wobbles. A poorly one asks for the doctor or the vet instead. Nothing is said while it
    // rests, outside the care sheet, or for a moment after a room opens or a want was answered. A dog just back from a whole
    // walk does not ask for the next one, nor a washed pet for a wash (JustHad), however low they were before.
    public sealed partial class NurseryPreview
    {
        private const double WantBelow = 60;
        // The bubble's height, how far its words sit in from its sides, and how far its tail hangs below it.
        private const float FeelingHeight = 70;
        private const float FeelingPad = 26;
        private const float FeelingTail = 22;

        // The tile for what is wanted on screen now (null: nothing), the words for it and whether it is urgent.
        private Button wantedTile;
        private string wantedWords;
        private bool wantedUrgent;
        private TileFace askedFace;
        private float feelingCheckAt;
        private float feelingBornAt;
        private float feelingQuietUntil;

        // The bubble: its root is the tip of the tail, by the head. It floats above the head, or beside the face (feelingBeside).
        private RectTransform feeling;
        private RectTransform feelingBody;
        private Image[] feelingPaper; // the tail, the bubble and the patch where they meet
        private Text feelingText;
        private bool feelingBeside;

        // A sleeping pet breathes out a slow drift of z's.
        private readonly List<(RectTransform Rect, Text Text, float Born)> sleepZs = new List<(RectTransform, Text, float)>();
        private float nextZ;
        private const float ZLife = 2.6f;

        private void BuildFeeling()
        {
            feeling = Box("Feeling", safeArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            // The tail is a square on its corner behind the bubble; a patch of paper opens the outline where they meet.
            var tail = FeelingDiamond("Tail", FeelingTail, 34);
            Edge(tail, 3);
            feelingBody = Box("Bubble", feeling, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            var ground = Surface(feelingBody, Paper);
            ground.raycastTarget = true;
            SoftShapes.Radius(ground, Px(18));
            Edge(ground, 3);
            var join = FeelingDiamond("Tail Join", FeelingTail + 8, 22);
            feelingPaper = new[] { tail, ground, join };
            feelingText = Label("Words", feelingBody, "", 35, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero,
                FontStyle.Bold);
            feelingText.horizontalOverflow = HorizontalWrapMode.Overflow;
            var button = feeling.gameObject.AddComponent<Button>();
            button.targetGraphic = ground;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(FeelingTapped);
            feeling.gameObject.SetActive(false);
        }

        private Image FeelingDiamond(string objectName, float up, float size)
        {
            var rect = Box(objectName, feeling, Vector2.zero, Vector2.zero, new Vector2(-size, -size) / 2, new Vector2(size, size) / 2);
            rect.anchoredPosition = new Vector2(0, up);
            rect.localRotation = Quaternion.Euler(0, 0, 45);
            var image = Surface(rect, Paper);
            SoftShapes.Radius(image, 6);
            return image;
        }

        // Every frame: what the little one wants (checked twice a second) and where its bubble floats.
        private void UpdateThought()
        {
            if (safeArea == null || household == null)
                return;
            var now = Time.unscaledTime;
            UpdateSleepZs(now);
            UpdateBond(now);
            UpdateProps(now);
            if (now >= feelingCheckAt || wantedTile != null && RoomSlot() < 0)
            {
                feelingCheckAt = now + 0.5f;
                var next = WantedTile(out var words, out var urgent);
                if (next != wantedTile)
                    feelingBornAt = now;
                wantedTile = next;
                wantedUrgent = urgent;
                wantedWords = words;
            }

            var quiet = now < feelingQuietUntil;
            MarkWantedTile(quiet ? null : wantedTile);
            if (askedFace != null)
                askedFace.Art.rectTransform.localScale = Vector3.one * (1 + 0.06f * (0.5f + 0.5f * Mathf.Sin(now * (wantedUrgent ? 6f : 3.5f))));
            careTabBar?.Pulse(now);
            petTabBar?.Pulse(now);
            UpdateTripThought(now);

            var face = default(Rect);
            var show = wantedTile != null && !quiet && !PetIsCross && TryGetFace(out face);
            if (feeling == null)
            {
                if (!show)
                    return;
                BuildFeeling();
            }

            feeling.gameObject.SetActive(show && PlaceFeeling(face, now));
        }

        // A cross pet has a storm cloud where its thoughts would be, or is swatting at you.
        private bool PetIsCross => view == HouseholdView.PetRoom && petStage != null && petStage.Feeling == BAIby.Character.PetFeeling.Angry;

        // The head of whoever is in the room, on screen (pixels). The drawings have room around them, so the head is a share
        // of the drawing's box rather than its top.
        private bool TryGetFace(out Rect face)
        {
            face = default;
            Rect box;
            if (view == HouseholdView.PetRoom)
            {
                if (petStage == null || !petStage.TryGetScreenRect(out box))
                    return false;
                face = new Rect(box.center.x - box.width * 0.22f, box.yMin + box.height * 0.5f, box.width * 0.44f, box.height * 0.36f);
                return true;
            }

            if (!nursery.TryGetBabyScreenRect(out box))
                return false;
            face = new Rect(box.center.x - box.width * 0.26f, box.yMin + box.height * 0.5f, box.width * 0.52f, box.height * 0.42f);
            return true;
        }

        // The highest the tail's tip may go.
        private float FeelingCeiling() => RoomCeiling() - FeelingTail - FeelingHeight;

        // A bubble keeps below the header and the note under it.
        private float RoomCeiling()
        {
            var over = HeaderTop + ((RectTransform)header.transform).rect.height;
            if (reminderHintSince >= 0)
                over = TopHintTop() + TopHintHeight - 6;
            return safeArea.rect.yMax - over - 24;
        }

        // Above the head, on the side with more room, and kept on screen; beside the face where the header would push it down onto
        // the face. False while there is room for neither and a note is in the way: then the words wait until it has gone.
        private bool PlaceFeeling(Rect face, float now)
        {
            feelingText.text = wantedWords;
            foreach (var paper in feelingPaper)
                paper.color = wantedUrgent ? Butter : Paper;
            var width = TextWidth(feelingText) + 2 * FeelingPad;
            var side = face.center.x > Screen.width * 0.6f ? -1 : 1;
            var area = safeArea.rect;
            var tip = HintLocal(new Vector2(face.center.x + side * face.width * 0.42f, face.yMax));
            var cheek = HintLocal(new Vector2(face.center.x + side * face.width * 0.54f, face.center.y));
            var ceiling = FeelingCeiling();
            var covered = (tip.y - ceiling) / Mathf.Max(1, 2 * (tip.y - cheek.y)); // how much of the face it would hide
            var room = side > 0 ? area.xMax - cheek.x : cheek.x - area.xMin;
            feelingBeside = covered > (feelingBeside ? 0.2f : 0.3f) && room >= FeelingTail + width + 18;
            if (covered > 0.3f && !feelingBeside && reminderHintSince >= 0)
            {
                feelingBornAt = now;
                return false;
            }

            float left, foot;
            Vector2 tail;
            if (feelingBeside)
            {
                tip = new Vector2(cheek.x, Mathf.Min(cheek.y, ceiling + FeelingTail + FeelingHeight / 2));
                left = side > 0 ? FeelingTail : -FeelingTail - width;
                foot = -FeelingHeight / 2;
                tail = new Vector2(side, 0);
            }
            else
            {
                tip.y = Mathf.Min(tip.y, ceiling);
                // The bubble runs away from the head, and slides back over it as far as the screen's edge needs.
                left = side > 0 ? -FeelingPad - 14 : FeelingPad + 14 - width;
                left = Mathf.Clamp(left, area.xMin + 18 - tip.x, area.xMax - 18 - width - tip.x);
                left = Mathf.Clamp(left, FeelingPad + 14 - width, -FeelingPad - 14);
                foot = FeelingTail;
                tail = Vector2.up;
            }

            feelingBody.offsetMin = new Vector2(left, foot);
            feelingBody.offsetMax = new Vector2(left + width, foot + FeelingHeight);
            feelingPaper[0].rectTransform.anchoredPosition = tail * FeelingTail;
            feelingPaper[2].rectTransform.anchoredPosition = tail * (FeelingTail + 8);
            feeling.anchoredPosition = tip + new Vector2(0, Mathf.Sin(now * 2.2f) * 5);

            // It pops in with a little overshoot, then breathes; an urgent want wobbles now and then, to catch the eye.
            var age = now - Mathf.Max(feelingBornAt, feelingQuietUntil);
            var k = age / 0.4f - 1;
            var scale = age < 0.4f ? 1 + 2.7f * k * k * k + 1.7f * k * k : 1 + 0.02f * Mathf.Sin(now * 3);
            feeling.localScale = Vector3.one * Mathf.Max(0.01f, scale);
            var wobble = wantedUrgent ? Mathf.Sin(now * 18) * 5 * Mathf.Max(0, Mathf.Sin(now * 1.6f) - 0.6f) / 0.4f : 0;
            feeling.localRotation = Quaternion.Euler(0, 0, wobble);
            feeling.SetAsLastSibling();
            return true;
        }

        // The tile for the lowest need on screen, when that need is low enough to ask for.
        private Button WantedTile(out string words, out bool urgent)
        {
            words = null;
            urgent = false;
            if (RoomSlot() < 0)
                return null;
            return view == HouseholdView.PetRoom ? PetWantedTile(out words, out urgent) : BabyWantedTile(out words, out urgent);
        }

        private Button BabyWantedTile(out string words, out bool urgent)
        {
            words = null;
            urgent = false;
            var state = session?.State;
            if (state == null || state.Care.IsAway)
                return null;
            if (state.Care.Condition != CareCondition.Well && state.Care.Condition != CareCondition.Recovering && session.CanVisitDoctor)
            {
                words = "I feel poorly";
                urgent = true;
                return healthButton;
            }

            Button tile = null;
            var level = WantBelow;
            foreach (var (need, care, say) in new[]
            {
                (state.Satiety, feedButton, "I’m hungry!"),
                (state.Energy, restButton, "So sleepy"),
                (state.Comfort, sootheButton, "Cuddle me?"),
                (state.Cleanliness, washUpButton, "I’m all messy"),
            })
            {
                if (need >= level)
                    continue;
                level = need;
                tile = care;
                words = say;
            }

            urgent = level < LowNeed;
            return tile;
        }

        // A poorly pet that can see the vet asks for the vet; a resting or napping one asks for nothing.
        private Button PetWantedTile(out string words, out bool urgent)
        {
            words = null;
            urgent = false;
            var companion = FindCompanion(petSlot);
            var state = companion?.PetState;
            if (state == null || household.IsResting(petSlot) || PetSimulation.IsNapping(state))
                return null;
            if (IsPoorly(state))
            {
                if (companion.PetSession?.CanVisitVet != true || petHealthButton == null)
                    return null;
                words = "I feel poorly";
                urgent = true;
                return petHealthButton;
            }

            var species = household.PetCatalog.Get(state.Species);
            var lowest = -1;
            var level = WantBelow;
            for (var i = 0; i < petNeedTiles.Count; i++)
            {
                var reading = state.Meter(species.Meters[i].Meter);
                if (reading >= level || reading >= LowNeed && JustHad(species.Meters[i].Meter))
                    continue;
                level = reading;
                lowest = i;
            }

            if (lowest < 0)
                return null;
            words = WantWords(species.Meters[lowest].Meter, state.Species);
            urgent = level < LowNeed;
            return petNeedTiles[lowest];
        }

        private static string WantWords(PetMeter meter, Species species)
        {
            switch (meter)
            {
                case PetMeter.Fullness: return "I’m hungry!";
                case PetMeter.Energy: return "So sleepy";
                case PetMeter.Exercise: return species == Species.Hamster ? "Wheel time?" : "Walkies?";
                case PetMeter.Comfort: return species == Species.Rabbit ? "Play with me?" : "Cuddle me?";
                case PetMeter.Calm: return "Play with me?";
                case PetMeter.Cleanliness: return "Brush me?";
                case PetMeter.Bedding: return "Fresh bed?";
                case PetMeter.Litter: return "Tidy my tray?";
                case PetMeter.Water: return "Cloudy water!";
                case PetMeter.Hay: return "More hay?";
                default: return "Come and see";
            }
        }

        private void UpdateSleepZs(float now)
        {
            var state = view == HouseholdView.PetRoom && RoomSlot() >= 0 ? FindCompanion(petSlot)?.PetState : null;
            // A tired pet that is up (woken for a trick) is not asleep.
            var asleep = state != null && state.Species != Species.Fish &&
                (household.IsResting(petSlot) || IsSleepy(state) && petStage != null && petStage.Resting);
            if (asleep && now >= nextZ && petStage != null && petStage.TryGetScreenRect(out var rect))
            {
                nextZ = now + 1.3f;
                var at = HintLocal(new Vector2(rect.center.x + rect.width * 0.18f, rect.yMax - rect.height * 0.1f));
                var size = sleepZs.Count % 2 == 0 ? 30 : 38;
                var text = Label("Sleep z", safeArea, "z", size, new Color(0.36f, 0.42f, 0.62f, 1), TextAnchor.MiddleCenter,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, FontStyle.Bold);
                var box = text.rectTransform;
                box.anchorMin = box.anchorMax = new Vector2(0.5f, 0.5f);
                box.sizeDelta = new Vector2(48, 48);
                box.anchoredPosition = at;
                sleepZs.Add((box, text, now));
            }

            for (var i = sleepZs.Count - 1; i >= 0; i--)
            {
                var (box, text, born) = sleepZs[i];
                var t = (now - born) / ZLife;
                if (box == null || t >= 1 || !asleep)
                {
                    if (box != null)
                        Destroy(box.gameObject);
                    sleepZs.RemoveAt(i);
                    continue;
                }

                // Up and to the side, swaying, growing a little, fading at the end.
                box.anchoredPosition += new Vector2(Px(14) + Mathf.Sin(t * 9) * Px(18), Px(34)) * Time.unscaledDeltaTime;
                box.localScale = Vector3.one * (0.6f + 0.6f * t);
                box.localRotation = Quaternion.Euler(0, 0, -12 + Mathf.Sin(t * 6) * 8);
                text.color = new Color(text.color.r, text.color.g, text.color.b, t < 0.2f ? t / 0.2f : 1 - (t - 0.2f) / 0.8f);
            }
        }

        // The tile that helps turns yellow and its picture breathes; in another tab, that tab wears a dot. With nothing wanted a
        // trip that has something to tell, or that nobody has ever been on, has the dot.
        private void MarkWantedTile(Button tile)
        {
            var calls = tile == null && view == HouseholdView.PetRoom && TripTileShown && (TripCalls || tripWished && household.Trips.Trips == 0)
                ? petTripButton : tile;
            var dot = calls != null && TabOf(calls) != roomTab ? TabOf(calls) : (RoomTab?)null;
            careTabBar?.SetDot(view == HouseholdView.PetRoom ? null : dot);
            petTabBar?.SetDot(view == HouseholdView.PetRoom ? dot : null);
            var next = tile == null ? null : tile.GetComponent<TileFace>();
            if (next == askedFace)
                return;
            if (askedFace != null)
            {
                askedFace.SetAsked(false);
                askedFace.Art.rectTransform.localScale = Vector3.one;
            }

            if (next != null)
                next.SetAsked(true);
            askedFace = next;
        }

        private void FeelingTapped()
        {
            var tile = wantedTile;
            if (tile == null || !tile.interactable)
                return;
            feelingQuietUntil = Time.unscaledTime + 4;
            feeling.gameObject.SetActive(false);
            tile.onClick.Invoke();
        }
    }
}
