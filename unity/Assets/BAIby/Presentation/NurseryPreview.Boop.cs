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
        private readonly System.Random tapRandom = BAIby.Character.Dice.New();
        private readonly List<(RectTransform Rect, float Born)> bites = new List<(RectTransform, float)>();

        // A bite: "Chomp!" pops up over the cat's head once it has the finger, and fades (UpdateBites).
        private void ShowBite(Vector2 screen, float wait)
        {
            if (safeArea == null)
                return;
            var rect = Box("Bite", safeArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-110, -28),
                new Vector2(110, 28));
            var word = Label("Chomp", rect, "Chomp!", 38, new Color(0.86f, 0.3f, 0.3f, 1), TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
            word.raycastTarget = false;
            var outline = word.gameObject.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = Color.white;
            outline.effectDistance = new Vector2(2, -2);
            // (its face is where it was tapped by then)
            if (petStage.TryGetBodyScreenRect(out var pet))
            {
                rect.localRotation = Quaternion.Euler(0, 0, screen.x < pet.center.x ? 8 : -8);
                screen = new Vector2((pet.center.x + screen.x) / 2, pet.yMax);
            }

            rect.anchoredPosition = HintLocal(screen) + new Vector2(0, 8);
            rect.localScale = Vector3.zero;
            bites.Add((rect, Time.unscaledTime + wait));
        }

        private void UpdateBites(float now)
        {
            for (var i = bites.Count - 1; i >= 0; i--)
            {
                var (rect, born) = bites[i];
                var t = (now - born) / 0.9f;
                // (a cat that is stopped on its way never gets there)
                if (rect == null || t >= 1 || t < 0 && !petStage.IsAnswering)
                {
                    if (rect != null)
                        Destroy(rect.gameObject);
                    bites.RemoveAt(i);
                    continue;
                }

                if (t < 0)
                    continue;
                // A quick pop, a small rise, then a fade.
                rect.localScale = Vector3.one * (t < 0.15f ? 0.6f + t / 0.15f * 0.5f : 1.1f - Mathf.Min(0.1f, (t - 0.15f)));
                rect.anchoredPosition += new Vector2(0, Time.unscaledDeltaTime * 30);
                foreach (var g in rect.GetComponentsInChildren<UnityEngine.UI.Graphic>())
                {
                    var c = g.color;
                    c.a = t < 0.6f ? 1 : 1 - (t - 0.6f) / 0.4f;
                    g.color = c;
                }
            }
        }

        private const int BoopsTooMany = 6;
        // From here on it may soon have had enough.
        private const int BoopsPlenty = 3;
        private const float BoopWindow = 3.5f;

        private const float DragPixels = 18;
        private const float StrokeEvery = 0.28f;

        private void UpdateBoop()
        {
            var baby = view == HouseholdView.Nursery && session?.State != null;
            var pet = view == HouseholdView.PetRoom && RoomSlot() >= 0 && FindCompanion(petSlot)?.PetState != null;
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
                // (a cat busy swatting at you minds nothing else, but a tap as it sits down again)
                petTouch = InOpenRoom(at) && (!petStage.IsAnswering || petStage.AnswersAgain && petStage.IsOnPet(at));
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
                if (petStage.TrySwat(at, out var bitesAgain))
                {
                    if (bitesAgain.HasValue)
                        ShowBite(at, bitesAgain.Value);
                    return;
                }

                boopTimes.Enqueue(now);
                while (boopTimes.Count > 0 && now - boopTimes.Peek() > BoopWindow)
                    boopTimes.Dequeue();
                if (boopTimes.Count >= BoopsPlenty)
                    petStage.ExpectAnswer();
                if (boopTimes.Count >= BoopsTooMany && petStage.Feeling == BAIby.Character.PetFeeling.None)
                {
                    boopTimes.Clear();
                    var tapped = FindCompanion(petSlot)?.PetState;
                    if (tapped != null && tapped.Species == BAIby.Simulation.Pets.Species.Cat)
                    {
                        // A chance, and closer friends are likelier to enjoy it (CatTap.Answer): mostly a cross cat that
                        // swats or bites at each tap for a moment, sometimes a cat that wants to play.
                        var answer = BAIby.Character.CatTap.Answer(tapped.Bond, tapRandom.NextDouble(), tapRandom.NextDouble());
                        if (answer == BAIby.Character.CatTapAnswer.Play)
                        {
                            if (!petStage.PlayWithYou())
                                petStage.Boop();
                            FloatHearts(3);
                            PetVoice(tapped.Species);
                            NoteTapHeart();
                            PetBooped();
                            return;
                        }

                        petStage.Annoy(answer == BAIby.Character.CatTapAnswer.Bite);
                        if (petStage.TrySwat(at, out var bite) && bite.HasValue)
                            ShowBite(at, bite.Value);
                        return;
                    }

                    petStage.Feel(BAIby.Character.PetFeeling.Angry, 2.6f);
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
