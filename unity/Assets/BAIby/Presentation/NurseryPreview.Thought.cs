using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // The pet says what it wants: a thought bubble above its head with the care it most needs (its lowest need, once
    // it is under WantBelow) and a word under it ("Hungry", "Sleepy"), bobbing gently and following it about the room.
    // Below LowNeed the bubble turns red and wobbles. A poorly pet asks for the vet instead. A tap on the bubble does that
    // care, just like its tile, so a new player never has to read the meters to know what to do; the tile wears a pulsing
    // green ring, and when it sits in another tab that tab shows a red dot. Nothing is shown while the pet rests or naps,
    // outside the care sheet, or for a moment after a room opens or a want was answered.
    public sealed partial class NurseryPreview
    {
        private const double WantBelow = 60;
        private RectTransform thought;
        private Image thoughtIcon;
        private readonly RectTransform[] thoughtDots = new RectTransform[2];
        private PetVerb? thoughtVerb;
        // The vet instead of a verb (a poorly pet), the word under the bubble, and whether the need is urgent.
        private bool thoughtVet;
        private Text thoughtWord;
        private Image thoughtGround;
        private bool thoughtUrgent;
        private float thoughtCheckAt;
        private float thoughtBornAt;
        private float thoughtQuietUntil;
        // A sleeping pet breathes out a slow drift of z's.
        private readonly System.Collections.Generic.List<(RectTransform Rect, Text Text, float Born)> sleepZs =
            new System.Collections.Generic.List<(RectTransform, Text, float)>();
        private float nextZ;
        private const float ZLife = 2.6f;

        private void BuildThought()
        {
            for (var i = 0; i < thoughtDots.Length; i++)
            {
                var size = i == 0 ? 9 : 14;
                thoughtDots[i] = Box("Thought dot " + i, safeArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(-size, -size) / 2, new Vector2(size, size) / 2);
                var dot = Surface(thoughtDots[i], Color.white);
                SoftShapes.Disc(dot);
                dot.raycastTarget = false;
            }

            thought = Box("Pet thought", safeArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-40, -40),
                new Vector2(40, 40));
            var ground = Surface(thought, Color.white);
            thoughtGround = ground;
            SoftShapes.Disc(ground);
            SoftShapes.Lift(thought.gameObject);
            ground.raycastTarget = true;
            thoughtIcon = IconAt("Icon", thought, "Bowl", Ink, new Vector2(0.5f, 0.5f), Vector2.zero, 46);
            thoughtIcon.raycastTarget = false;
            var button = thought.gameObject.AddComponent<Button>();
            button.targetGraphic = ground;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(ThoughtTapped);
            // The word: a small pill under the bubble.
            var pill = Box("Word", thought, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-62, -30), new Vector2(62, 4));
            var pillGround = Surface(pill, Ink);
            SoftShapes.Pill(pillGround);
            pillGround.raycastTarget = false;
            thoughtWord = Label("Text", pill, "", 20, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero,
                FontStyle.Bold);
            thoughtWord.raycastTarget = false;
            thought.gameObject.SetActive(false);
            foreach (var dot in thoughtDots)
                dot.gameObject.SetActive(false);
        }

        // Every frame: what the pet wants (checked twice a second) and where its bubble floats.
        private void UpdateThought()
        {
            if (safeArea == null || household == null)
                return;
            var now = Time.unscaledTime;
            UpdateSleepZs(now);
            UpdateBond(now);
            UpdateProps(now);
            if (now >= thoughtCheckAt)
            {
                thoughtCheckAt = now + 0.5f;
                var vet = false;
                string word = null;
                var level = 100.0;
                var next = view == HouseholdView.PetRoom ? WantedVerb(out vet, out word, out level) : null;
                var urgent = next.HasValue && (vet || level < LowNeed);
                if (next != thoughtVerb || vet != thoughtVet || urgent != thoughtUrgent ||
                    next.HasValue && thoughtWord != null && thoughtWord.text != word)
                {
                    if (next != thoughtVerb || vet != thoughtVet)
                        thoughtBornAt = now;
                    thoughtVerb = next;
                    thoughtVet = vet;
                    thoughtUrgent = urgent;
                    if (next.HasValue)
                    {
                        if (thought == null)
                            BuildThought();
                        thoughtIcon.sprite = Icon(vet ? "Doctor" : VerbIcon(next.Value));
                        thoughtWord.text = word;
                        thoughtGround.color = urgent ? Hex(0xFFE3DC) : Color.white;
                        thoughtIcon.color = urgent ? Hex(0xD9452F) : Ink;
                    }
                }
            }

            if (thought == null)
                return;
            var rect = default(Rect);
            var show = thoughtVerb.HasValue && view == HouseholdView.PetRoom && petPanel == PetPanel.Care &&
                now >= thoughtQuietUntil && petStage != null && petStage.TryGetScreenRect(out rect);
            thought.gameObject.SetActive(show);
            foreach (var dot in thoughtDots)
                dot.gameObject.SetActive(show);
            MarkWantedTile(show ? thoughtVerb : null, thoughtVet);
            if (wantedRing != null)
            {
                // The tile's ring breathes, quicker when the need is urgent.
                var beat = thoughtUrgent ? 6f : 3.5f;
                wantedRing.localScale = Vector3.one * (1 + 0.1f * (0.5f + 0.5f * Mathf.Sin(now * beat)));
            }

            petTabBar?.Pulse(now);
            if (!show)
                return;

            // Just above and to the side of its head (the drawings have room around the pet, so the head sits about four
            // fifths up its box), on the side with more room, kept on screen and below the top cards.
            var side = rect.center.x > Screen.width * 0.6f ? -1 : 1;
            var top = new Vector2(rect.center.x + side * rect.width * 0.1f, rect.yMin + rect.height * 0.78f);
            var at = new Vector2(Mathf.Clamp(rect.center.x + side * rect.width * 0.3f, Screen.width * 0.14f, Screen.width * 0.86f),
                Mathf.Clamp(rect.yMin + rect.height * 0.92f, rect.yMin + rect.height * 0.6f, Screen.height * 0.7f));
            var bob = new Vector2(0, Mathf.Sin(now * 2.2f) * 5);
            var bubble = HintLocal(at) + bob;
            var head = HintLocal(top);
            thought.anchoredPosition = bubble;
            thoughtDots[0].anchoredPosition = Vector2.Lerp(head, bubble, 0.3f) + bob * 0.3f;
            thoughtDots[1].anchoredPosition = Vector2.Lerp(head, bubble, 0.6f) + bob * 0.6f;

            // It pops in with a little overshoot, then breathes.
            var age = now - Mathf.Max(thoughtBornAt, thoughtQuietUntil);
            float scale;
            if (age < 0.4f)
            {
                var k = age / 0.4f - 1;
                scale = 1 + 2.7f * k * k * k + 1.7f * k * k;
            }
            else
            {
                scale = 1 + 0.04f * Mathf.Sin(now * 3);
            }

            thought.localScale = Vector3.one * Mathf.Max(0.01f, scale);
            // An urgent want wobbles now and then, to catch the eye.
            var wobble = thoughtUrgent ? Mathf.Sin(now * 18) * 9 * Mathf.Max(0, Mathf.Sin(now * 1.6f) - 0.6f) / 0.4f : 0;
            thought.localRotation = Quaternion.Euler(0, 0, wobble);
            thought.SetAsLastSibling();
        }

        // The care for the pet's lowest need, when that need is low enough to ask for, with the word for it and how low
        // it is; none while it rests or naps. A poorly pet that can see the vet asks for the vet (vet is true).
        private PetVerb? WantedVerb(out bool vet, out string word, out double level)
        {
            vet = false;
            word = null;
            level = 100;
            var companion = FindCompanion(petSlot);
            var state = companion?.PetState;
            if (state == null || household.IsResting(petSlot) || PetSimulation.IsNapping(state))
                return null;
            if (IsPoorly(state))
            {
                if (companion.PetSession?.CanVisitVet != true || petHealthButton == null)
                    return null;
                vet = true;
                word = "Poorly";
                level = 0;
                return PetVerb.Rest;
            }

            var species = household.PetCatalog.Get(state.Species);
            PetMeter? lowest = null;
            var value = WantBelow;
            foreach (var meter in species.Meters)
            {
                var reading = state.Meter(meter.Meter);
                if (reading < value)
                {
                    value = reading;
                    lowest = meter.Meter;
                }
            }

            if (!lowest.HasValue)
                return null;
            word = WantWord(lowest.Value);
            level = value;
            PetVerb? best = null;
            var gain = 0.0;
            for (var i = 0; i < species.Verbs.Count && i < 6; i++)
            {
                foreach (var effect in species.Verbs[i].Effects)
                {
                    if (effect.Meter == lowest.Value && effect.Delta > gain)
                    {
                        gain = effect.Delta;
                        best = species.Verbs[i].Verb;
                    }
                }
            }

            return best;
        }

        private static string WantWord(PetMeter meter)
        {
            switch (meter)
            {
                case PetMeter.Fullness: return "Hungry";
                case PetMeter.Energy: return "Sleepy";
                case PetMeter.Exercise: return "Walk time";
                case PetMeter.Comfort: return "Lonely";
                case PetMeter.Calm: return "Restless";
                case PetMeter.Cleanliness:
                case PetMeter.Bedding:
                case PetMeter.Litter: return "Messy";
                case PetMeter.Water: return "Cloudy water";
                case PetMeter.Hay: return "Hay, please";
                default: return "Needs you";
            }
        }

        private void UpdateSleepZs(float now)
        {
            var state = view == HouseholdView.PetRoom && petPanel == PetPanel.Care ? FindCompanion(petSlot)?.PetState : null;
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

        // The button for what the pet wants wears a green ring, so the bubble and the button point the same way; when the
        // button is in another tab, that tab wears a red dot.
        private Button wantedTile;
        private RectTransform wantedRing;

        private void MarkWantedTile(PetVerb? verb, bool vet)
        {
            Button tile = null;
            var state = verb.HasValue ? FindCompanion(petSlot)?.PetState : null;
            if (state != null && vet)
            {
                tile = petHealthButton;
            }
            else if (state != null)
            {
                var verbs = household.PetCatalog.Get(state.Species).Verbs;
                for (var i = 0; i < verbs.Count && i < petVerbButtons.Count; i++)
                {
                    if (verbs[i].Verb == verb.Value)
                        tile = petVerbButtons[i];
                }
            }

            petTabBar?.SetDot(tile != null && TabOf(tile) != roomTab ? TabOf(tile) : (RoomTab?)null);
            if (tile == wantedTile)
                return;
            SetWantedRing(wantedTile, false);
            wantedRing = SetWantedRing(tile, true);
            wantedTile = tile;
        }

        private static RectTransform SetWantedRing(Button tile, bool on)
        {
            if (tile == null)
                return null;
            var badge = tile.transform.Find("Badge");
            if (badge == null)
                return null;
            var ring = badge.Find("Wanted");
            if (ring == null)
            {
                if (!on)
                    return null;
                var rect = Box("Wanted", badge, Vector2.zero, Vector2.one, new Vector2(-11, -11), new Vector2(11, 11));
                SoftShapes.Halo(Surface(rect, Hex(0x4CC38A)));
                ring = rect;
            }

            ring.gameObject.SetActive(on);
            if (!on)
                ring.localScale = Vector3.one;
            return on ? (RectTransform)ring : null;
        }

        private void ThoughtTapped()
        {
            if (!thoughtVerb.HasValue)
                return;
            var verb = thoughtVerb.Value;
            var vet = thoughtVet;
            thoughtQuietUntil = Time.unscaledTime + 4;
            thoughtVerb = null;
            thoughtVet = false;
            thought.gameObject.SetActive(false);
            if (vet)
                UsePetHealthAction();
            else if (verb == PetVerb.WipeGlass)
                OpenGlassWipe();
            else
                PetVerbTapped(verb);
        }
    }
}
