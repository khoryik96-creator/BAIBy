using System;
using System.Collections.Generic;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Care mini-games: short, cheerful, impossible to fail. Playtime (a baby's toys, a cat's wand, a dog's fetch, a
    // hamster's wheel, a fish's glass time, a rabbit's floor time) is "catch the moment": a marker sweeps a bar and
    // Now! in the green zone is a hit, three rounds. A bath, brush or groom is "pop the bubbles" before they fade.
    // Either way the care happens as before when it ends; a perfect game adds a few stars (inside the daily cap).
    // Quick skips straight to the care, and a companion too poorly or grumpy skips the game and answers at once.
    public sealed partial class NurseryPreview
    {
        private MiniGamePanel miniGame;
        private Action<bool> miniGameFinish;
        private bool perfectNews;

        private void BuildMiniGamePanel() =>
            miniGame = new MiniGamePanel(Tray("Mini Game Panel", false, MiniGamePanel.Height), FinishMiniGame);

        private bool MiniGameShown =>
            miniGame != null && ((view == HouseholdView.Nursery && activePanel == NurseryPanel.Game) ||
                (view == HouseholdView.PetRoom && petPanel == PetPanel.Game));

        private void ApplyMiniGame() => miniGame?.Root.SetActive(MiniGameShown);

        private static bool IsPlayVerb(PetVerb verb) =>
            verb == PetVerb.Wand || verb == PetVerb.Fetch || verb == PetVerb.Wheel || verb == PetVerb.FollowFinger ||
            verb == PetVerb.FloorTime;

        private static bool IsBubbleVerb(PetVerb verb) => verb == PetVerb.Brush || verb == PetVerb.Groom;

        // A pet's tile: the mini-game first for playtime and grooming, unless the pet is too poorly or grumpy for it.
        private void PetVerbTapped(PetVerb verb)
        {
            var state = FindCompanion(petSlot)?.PetState;
            var game = IsPlayVerb(verb) ? MiniGameKind.Timing : IsBubbleVerb(verb) ? MiniGameKind.Bubbles : (MiniGameKind?)null;
            if (game == null || state == null || IsPoorly(state) || state.Care?.Mood == CareMood.Upset)
            {
                CarePet(verb);
                return;
            }

            StartMiniGame(game.Value, MiniGameTitle(verb, state.Name), perfect =>
            {
                ShowPetPanel(PetPanel.Care);
                if (perfect)
                    NotePerfect();
                CarePet(verb);
            });
            ShowPetPanel(PetPanel.Game);
        }

        // A baby's play or bath: the mini-game first unless the baby is poorly or upset.
        private void BabyGameTapped(CareAction action, Toy toy = Toy.Rattle)
        {
            var state = session?.State;
            if (state == null || state.Care == null || state.Care.Condition != CareCondition.Well || state.Care.Mood == CareMood.Upset)
            {
                Care(action, toy);
                return;
            }

            var bath = action == CareAction.Bath;
            StartMiniGame(bath ? MiniGameKind.Bubbles : MiniGameKind.Timing,
                bath ? $"Bath time for {state.Name}" : $"Play with {state.Name}", perfect =>
                {
                    ShowPanel(bath ? NurseryPanel.Hygiene : NurseryPanel.Care);
                    if (perfect)
                        NotePerfect();
                    Care(action, toy);
                });
            ShowPanel(NurseryPanel.Game);
        }

        private void NotePerfect()
        {
            FloatHearts(5, "Star");
            household?.NotePerfect();
            perfectNews = true;
        }

        private static string MiniGameTitle(PetVerb verb, string name)
        {
            switch (verb)
            {
                case PetVerb.Fetch: return $"Throw the ball for {name}";
                case PetVerb.Wand: return $"Wiggle the wand for {name}";
                case PetVerb.Wheel: return $"Cheer {name} on the wheel";
                case PetVerb.FollowFinger: return $"Lead {name} round the glass";
                case PetVerb.FloorTime: return $"Floor time with {name}";
                default: return $"Brush {name}";
            }
        }

        private void StartMiniGame(MiniGameKind kind, string title, Action<bool> finish)
        {
            miniGameFinish = finish;
            miniGame.Start(kind, title);
        }

        private void FinishMiniGame(bool perfect)
        {
            var finish = miniGameFinish;
            miniGameFinish = null;
            finish?.Invoke(perfect);
        }

        private enum MiniGameKind { Timing, Bubbles }

        private sealed class MiniGamePanel
        {
            public const float Height = 420;
            private const int Rounds = 3;
            private const int BubbleCount = 6;
            private const float BubbleTime = 7f;
            private const float ZoneWidth = 0.24f;

            private readonly Action<bool> done;
            private readonly Text heading;
            private readonly Text status;
            private readonly RectTransform bar;
            private readonly RectTransform zone;
            private readonly RectTransform marker;
            private readonly Button now;
            private readonly RectTransform field;
            private readonly List<Button> bubbles = new List<Button>();
            private readonly System.Random random = BAIby.Character.Dice.New();

            private MiniGameKind kind;
            private bool running;
            private float clock;
            private float zoneAt;
            private int round;
            private int hits;
            private int popped;
            private float finishIn = -1;
            private bool perfect;

            public GameObject Root { get; }
            public Button Quick { get; }

            public MiniGamePanel(RectTransform content, Action<bool> done)
            {
                this.done = done;
                Root = content.parent.gameObject;
                heading = Label("Game Heading", content, "", 32, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                FitText(heading, 22, 32);
                PlaceFromTop(heading.rectTransform, 0, 0.72f, 10, 66);
                Quick = ActionButton("Game quick", content, 0.73f, 1, 0, 0, () => End(false), Mist, Ink);
                Quick.GetComponentInChildren<Text>().text = "Quick";
                PlaceFromTop((RectTransform)Quick.transform, 0.73f, 1, 12, 66, 3, 3);
                SoftShapes.Round(Quick.image, 1f);

                status = Label("Game Status", content, "", 23, Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one,
                    Vector2.zero, FontStyle.Bold);
                FitText(status, 15, 23);
                PlaceFromTop(status.rectTransform, 0, 1, 72, 116);

                // Catch the moment: the bar, its green zone and the sweeping marker, and the big Now! button.
                bar = Box("Game Bar", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(bar, 0, 1, 140, 196, 6, 6);
                SoftShapes.Pill(Surface(bar, Mist));
                zone = Box("Game Zone", bar, new Vector2(0, 0), new Vector2(ZoneWidth, 1), Vector2.zero, Vector2.zero);
                SoftShapes.Pill(Surface(zone, FernSoft));
                marker = Box("Game Marker", bar, new Vector2(0, -0.15f), new Vector2(0, 1.15f), new Vector2(-6, 0), new Vector2(6, 0));
                SoftShapes.Pill(Surface(marker, Ink));
                now = ActionButton("Game now", content, 0.15f, 0.85f, 0, 0, Tap, Fern, Color.white);
                now.GetComponentInChildren<Text>().text = "Now!";
                PlaceFromTop((RectTransform)now.transform, 0.15f, 0.85f, 226, 320, 3, 3);
                SoftShapes.Round(now.image, 1f);
                SoftShapes.Lift(now.gameObject);

                // Pop the bubbles: soft discs scattered over a field.
                field = Box("Game Bubbles", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(field, 0, 1, 126, 410, 3, 3);
                for (var i = 0; i < BubbleCount; i++)
                {
                    var index = i;
                    var bubble = ActionButton("Bubble " + i, field, 0, 0, 0, 0, () => Pop(index), new Color(0.82f, 0.92f, 1f, 0.95f), Ink);
                    bubble.GetComponentInChildren<Text>().text = string.Empty;
                    SoftShapes.Disc(bubble.image);
                    SoftShapes.Lift(bubble.gameObject);
                    bubbles.Add(bubble);
                }

                Root.SetActive(false);
            }

            public void Start(MiniGameKind game, string title)
            {
                if (game == MiniGameKind.Bubbles)
                    Sfx("bubbles", 0.7f);
                kind = game;
                heading.text = title;
                running = true;
                clock = 0;
                round = 0;
                hits = 0;
                popped = 0;
                finishIn = -1;
                var timing = game == MiniGameKind.Timing;
                bar.gameObject.SetActive(timing);
                now.gameObject.SetActive(timing);
                now.interactable = true;
                field.gameObject.SetActive(!timing);
                if (timing)
                {
                    NewZone();
                    status.text = $"Tap Now! in the green. Round 1 of {Rounds}";
                    now.Select();
                    return;
                }

                // Scattered, but never on top of each other: each at least a bubble and a bit from the rest (in the
                // field's own size; a short field squeezed the two rows into each other).
                var size = field.rect.size;
                var apart = Px(52) + Px(8);
                var placed = new List<Vector2>();
                for (var i = 0; i < bubbles.Count; i++)
                {
                    var rect = (RectTransform)bubbles[i].transform;
                    var spot = Vector2.zero;
                    for (var attempt = 0; attempt < 40; attempt++)
                    {
                        spot = new Vector2(0.1f + (float)random.NextDouble() * 0.8f, 0.18f + (float)random.NextDouble() * 0.64f);
                        var clear = true;
                        foreach (var other in placed)
                            if (Vector2.Scale(spot - other, size).magnitude < apart)
                                clear = false;
                        if (clear || size.x <= 0 || size.y <= 0)
                            break;
                    }

                    placed.Add(spot);
                    rect.anchorMin = rect.anchorMax = spot;
                    rect.sizeDelta = new Vector2(Px(52), Px(52));
                    rect.anchoredPosition = Vector2.zero;
                    bubbles[i].gameObject.SetActive(true);
                }

                status.text = $"Pop all the bubbles! {BubbleCount} left";
                bubbles[0].Select();
            }

            public void Tick(float delta)
            {
                if (!Root.activeInHierarchy)
                    return;
                if (finishIn >= 0)
                {
                    finishIn -= delta;
                    if (finishIn < 0)
                        done(perfect);
                    return;
                }

                if (!running)
                    return;
                clock += delta;
                if (kind == MiniGameKind.Timing)
                {
                    // Sweeps back and forth, a little faster each round.
                    var position = Mathf.PingPong(clock * (0.7f + round * 0.18f), 1f);
                    marker.anchorMin = new Vector2(position, marker.anchorMin.y);
                    marker.anchorMax = new Vector2(position, marker.anchorMax.y);
                    return;
                }

                var left = BubbleTime - clock;
                if (left <= 0)
                {
                    End(false, popped > 0 ? "Splash! All clean." : "All clean anyway!");
                    return;
                }

                // Bubbles fade as time runs out.
                var alpha = Mathf.Clamp01(left / BubbleTime) * 0.6f + 0.35f;
                foreach (var bubble in bubbles)
                    bubble.image.color = new Color(0.82f, 0.92f, 1f, alpha);
            }

            private void NewZone()
            {
                zoneAt = 0.1f + (float)random.NextDouble() * (0.8f - ZoneWidth);
                zone.anchorMin = new Vector2(zoneAt, 0);
                zone.anchorMax = new Vector2(zoneAt + ZoneWidth, 1);
            }

            private void Tap()
            {
                if (!running || kind != MiniGameKind.Timing)
                    return;
                var position = marker.anchorMin.x;
                var hit = position >= zoneAt && position <= zoneAt + ZoneWidth;
                if (hit)
                    hits++;
                round++;
                if (round >= Rounds)
                {
                    End(hits == Rounds, hits == Rounds ? "Perfect!" : hits > 0 ? $"Nice! {hits} of {Rounds}" : "That was fun!");
                    return;
                }

                NewZone();
                status.text = (hit ? "Yes! " : "So close! ") + $"Round {round + 1} of {Rounds}";
            }

            private void Pop(int index)
            {
                if (!running || kind != MiniGameKind.Bubbles || !bubbles[index].gameObject.activeSelf)
                    return;
                bubbles[index].gameObject.SetActive(false);
                popped++;
                Sfx("pop", 0.9f);
                if (popped >= BubbleCount)
                {
                    End(true, "Perfect! Squeaky clean.");
                    return;
                }

                status.text = $"Pop! {BubbleCount - popped} left";
                foreach (var bubble in bubbles)
                {
                    if (bubble.gameObject.activeSelf)
                    {
                        bubble.Select();
                        break;
                    }
                }
            }

            // Ends the game: a moment to read the result, then the care happens. Quick ends at once.
            private void End(bool wasPerfect, string result = null)
            {
                if (!running && finishIn >= 0)
                    return;
                running = false;
                perfect = wasPerfect;
                now.interactable = false;
                if (result == null)
                {
                    done(false);
                    return;
                }

                status.text = result + (wasPerfect ? $" +{ProgressRules.PerfectBonus} stars" : string.Empty);
                finishIn = 0.9f;
            }
        }
    }
}
