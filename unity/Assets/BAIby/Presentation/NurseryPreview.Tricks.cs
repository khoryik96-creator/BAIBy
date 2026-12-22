using System;
using System.Collections.Generic;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Tricks (Rescue & Raise, milestone 1), in a dog's or cat's Grow tab: who the pet is (a girl or a boy, its trait), its
    // three stats in stars, and the tricks it can learn. Pick a trick: Show me does a learned one; Train teaches it in a
    // short game (catch the moment, three tries), where every good try has the pet do the move. Three sessions a day.
    // A sleepy pet wakes for it and lies down again after; a sick one stays in bed, so both buttons wait until it is well.
    // Two tabs: the everyday tricks, and Showtime (six more, with the species' Showtime pack from the shop; until then
    // its button opens the shop on that species' pets).
    public sealed partial class NurseryPreview
    {
        private TricksPanel tricksPanel;
        private Button petTricksButton;

        private void BuildTricksPanel() =>
            tricksPanel = new TricksPanel(Tray("Tricks Panel", false, TricksPanel.Height), () => ShowPetPanel(PetPanel.Care),
                ShowMeTrick, FinishTraining, OpenShopAt);

        private void OpenTricks()
        {
            ShowPetPanel(PetPanel.Tricks);
            if (petPanel == PetPanel.Tricks)
            {
                PaintTricks(null);
                tricksPanel.Close.Select();
            }
        }

        private void PaintTricks(string status)
        {
            var companion = FindCompanion(petSlot);
            var state = companion?.PetState;
            var profile = household?.ProfileOf(petSlot);
            if (state == null || profile == null)
                return;
            tricksPanel.Show(state.Name, state.Species, profile, profile.SessionsLeft(household.TrainingDay(petSlot)), status,
                household.OwnsShowtime(state.Species), IsPoorly(state));
            petStage.SetKnownTricks(household.KnownTricks(petSlot));
        }

        // Show me: a learned trick, as often as you like.
        private void ShowMeTrick(PetTrick trick)
        {
            var state = FindCompanion(petSlot)?.PetState;
            var info = PetProfile.Find(trick);
            if (state == null || info == null || !household.OwnsTrick(trick))
                return;
            if (!petStage.PerformTrick(trick))
                petStage.Greet();
            FloatHearts(3);
            tricksPanel.SetStatus($"{state.Name} shows off: {info.Name}!");
        }

        // A training game ended: good tries on the trick. Saves, then says what it taught.
        private void FinishTraining(PetTrick trick, int good)
        {
            var state = FindCompanion(petSlot)?.PetState;
            var info = PetProfile.Find(trick);
            if (state == null || info == null)
                return;
            TrainingResult result;
            try
            {
                result = household.Train(petSlot, trick, good);
            }
            catch (Exception)
            {
                PaintTricks("Training couldn't be saved. Please try again.");
                return;
            }

            if (result == null)
            {
                PaintTricks("That's enough training for today. More tomorrow!");
                return;
            }

            var profile = result.Profile;
            string text;
            if (result.Learned)
            {
                text = $"{state.Name} learned {info.Name}! +{BAIby.Application.HouseholdSession.TrickStars} stars";
                Sfx("levelup", 0.8f);
                FloatHearts(8, "Star");
            }
            else if (result.StarUp)
            {
                text = $"{info.Stat} is now {profile.Stars(info.Stat)} stars!";
                Sfx("levelup", 0.6f);
                FloatHearts(5, "Star");
            }
            else if (result.Points > 0)
            {
                var steps = profile.CanLearn(info) && !profile.Knows(trick)
                    ? $" {info.Name} {profile.PracticeOf(trick)}/{PetProfile.PracticeToLearn}."
                    : string.Empty;
                text = $"+{result.Points} {info.Stat}.{steps}";
            }
            else
            {
                text = "No treats that time. Try again!";
            }

            PaintTricks(text);
            if (result.Learned)
                ShowProgressNews();
        }

        private sealed class TricksPanel
        {
            public const float Height = 620;
            private const float ListTop = 244;
            private const float ZoneWidth = 0.26f;
            private const float RowHeight = 46;
            private const int Columns = 2;

            private readonly Action<PetTrick> showMe;
            private readonly Action<PetTrick, int> trained;
            private readonly Action<Species> shop;
            private readonly Button everydayTab;
            private readonly Button showtimeTab;
            private readonly Text heading;
            private readonly Text about;
            private readonly Text status;
            private readonly RectTransform listArea;
            private readonly RectTransform statsArea;
            private readonly Text[] statLabels = new Text[3];
            private readonly Image[,] statStars = new Image[3, 5];
            private readonly List<(Button Button, Text Label, Image Mark)> rows = new List<(Button, Text, Image)>();
            private readonly Button showButton;
            private readonly Button trainButton;
            private readonly Text trainLabel;
            // The training game: the command, the bar with its green zone and marker, and Now!.
            private readonly RectTransform gameArea;
            private readonly Text command;
            private readonly RectTransform zone;
            private readonly RectTransform marker;
            private readonly Button now;
            private readonly System.Random random = BAIby.Character.Dice.New();

            private string petName;
            private Species species;
            private PetProfile profile;
            private int sessionsLeft;
            private bool showtime;
            private bool ownsShowtime;
            private IReadOnlyList<TrickInfo> tricks = Array.Empty<TrickInfo>();
            private int selected;
            private bool training;
            private bool poorly;
            private float clock;
            private float zoneAt;
            private int round;
            private int good;
            private float finishIn = -1;

            public GameObject Root { get; }
            public Button Close { get; }
            // The training game is on screen, up to the end of its last try's move.
            public bool Training => training && Root.activeInHierarchy;

            public TricksPanel(RectTransform content, Action close, Action<PetTrick> showMe, Action<PetTrick, int> trained,
                Action<Species> shop)
            {
                this.showMe = showMe;
                this.trained = trained;
                this.shop = shop;
                Root = content.parent.gameObject;
                heading = SheetHeading("Tricks Heading", content, "Tricks", Height);
                Close = SheetClose("Close tricks", "Done", content, Height, () =>
                {
                    // A session whose three tries are done counts even when Done is tapped before its last move ends.
                    if (finishIn >= 0 && selected < tricks.Count)
                    {
                        finishIn = -1;
                        training = false;
                        this.trained(tricks[selected].Trick, good);
                    }

                    training = false;
                    close();
                });

                about = Label("Tricks About", content, "", 23, Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one,
                    Vector2.zero, FontStyle.Bold);
                FitText(about, 16, 23);
                PlaceFromTop(about.rectTransform, 0, 1, 80, 114, 4, 4);

                // Three stats side by side: a name over five stars.
                statsArea = Box("Tricks Stats", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(statsArea, 0, 1, 120, 192);
                for (var s = 0; s < 3; s++)
                {
                    var column = Box("Stat " + (PetStat)s, statsArea, new Vector2(s / 3f, 0), new Vector2((s + 1) / 3f, 1),
                        new Vector2(4, 0), new Vector2(-4, 0));
                    SoftShapes.Radius(Surface(column, Mist), Px(14));
                    statLabels[s] = Label("Label", column, ((PetStat)s).ToString(), 21, Ink, TextAnchor.MiddleCenter,
                        new Vector2(0, 36), Vector2.one, new Vector2(0, -2), FontStyle.Bold);
                    for (var i = 0; i < 5; i++)
                        statStars[s, i] = IconAt("Star " + i, column, "Star", Outline, new Vector2(0.5f, 0),
                            new Vector2((i - 2) * 30, 22), 26);
                }

                // Everyday | Showtime.
                everydayTab = ActionButton("Tricks everyday", content, 0, 0.5f, 0, 0, () => SetTab(false), Lilac, Ink);
                everydayTab.GetComponentInChildren<Text>().text = "Tricks";
                PlaceFromTop((RectTransform)everydayTab.transform, 0, 0.5f, 198, 238, 3, 3);
                SoftShapes.Pill(everydayTab.image);
                showtimeTab = ActionButton("Tricks showtime", content, 0.5f, 1, 0, 0, () => SetTab(true), Paper, Ink);
                showtimeTab.GetComponentInChildren<Text>().text = "Showtime";
                IconAt("Star", showtimeTab.transform, "Star", new Color(0.96f, 0.72f, 0.18f), new Vector2(0, 0.5f),
                    new Vector2(26, 0), 24);
                PlaceFromTop((RectTransform)showtimeTab.transform, 0.5f, 1, 198, 238, 3, 3);
                SoftShapes.Pill(showtimeTab.image);
                FitText(everydayTab.GetComponentInChildren<Text>(), 15, 21);
                FitText(showtimeTab.GetComponentInChildren<Text>(), 15, 21);

                listArea = Box("Tricks List", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(listArea, 0, 1, ListTop, ListTop + 5 * RowHeight);

                showButton = ActionButton("Trick show me", content, 0, 0.5f, 0, 0, () =>
                {
                    if (!training && selected < tricks.Count && Owns(tricks[selected]))
                        this.showMe(tricks[selected].Trick);
                }, Mist, Ink);
                showButton.GetComponentInChildren<Text>().text = "Show me";
                PlaceFromTop((RectTransform)showButton.transform, 0, 0.5f, Height - 98, Height - 22, 3, 3);
                trainButton = ActionButton("Trick train", content, 0.5f, 1, 0, 0, StartTraining, Fern, Color.white);
                trainLabel = trainButton.GetComponentInChildren<Text>();
                FitText(trainLabel, 18, 26);
                PlaceFromTop((RectTransform)trainButton.transform, 0.5f, 1, Height - 98, Height - 22, 3, 3);

                status = Label("Tricks Status", content, "", 22, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one,
                    Vector2.zero, FontStyle.Bold);
                FitText(status, 15, 22);
                PlaceFromTop(status.rectTransform, 0, 1, Height - 144, Height - 106, 4, 4);

                gameArea = Box("Tricks Game", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(gameArea, 0, 1, 120, Height - 150);
                command = Label("Trick Command", gameArea, "", 46, Fern, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one,
                    Vector2.zero, FontStyle.Bold);
                FitText(command, 28, 46);
                PlaceFromTop(command.rectTransform, 0, 1, 0, 70);
                var bar = Box("Trick Bar", gameArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(bar, 0, 1, 90, 146, 6, 6);
                SoftShapes.Pill(Surface(bar, Mist));
                zone = Box("Trick Zone", bar, new Vector2(0, 0), new Vector2(ZoneWidth, 1), Vector2.zero, Vector2.zero);
                // A clear green, so the zone reads against the bar.
                SoftShapes.Pill(Surface(zone, new Color(0.6f, 0.82f, 0.66f)));
                marker = Box("Trick Marker", bar, new Vector2(0, -0.15f), new Vector2(0, 1.15f), new Vector2(-6, 0), new Vector2(6, 0));
                SoftShapes.Pill(Surface(marker, Ink));
                now = ActionButton("Trick now", gameArea, 0.15f, 0.85f, 0, 0, Tap, Fern, Color.white);
                now.GetComponentInChildren<Text>().text = "Treat!";
                PlaceFromTop((RectTransform)now.transform, 0.15f, 0.85f, 170, 262, 3, 3);
                SoftShapes.Round(now.image, 1f);
                SoftShapes.Lift(now.gameObject);

                Root.SetActive(false);
            }

            public void Show(string name, Species kind, PetProfile current, int left, string message, bool ownsPack, bool sick)
            {
                var newPet = petName != name || species != kind;
                petName = name;
                species = kind;
                profile = current;
                sessionsLeft = left;
                ownsShowtime = ownsPack;
                poorly = sick;
                training = false;
                finishIn = -1;
                if (newPet)
                    showtime = false;
                if (newPet || tricks.Count == 0 || tricks[0].Species != kind || tricks[0].Premium != showtime)
                {
                    tricks = PetProfile.TricksFor(kind, showtime);
                    BuildRows();
                    selected = FirstToTrain();
                }

                heading.text = $"{name}'s tricks";
                var known = 0;
                var total = 0;
                foreach (var info in PetProfile.TricksFor(kind))
                {
                    if (!Owns(info))
                        continue;
                    total++;
                    if (profile.Knows(info.Trick))
                        known++;
                }

                about.text = $"{(profile.Sex == PetSex.Girl ? "Girl" : "Boy")} · {profile.Trait} · " +
                    $"{known} of {total} tricks";
                everydayTab.image.color = showtime ? Paper : Lilac;
                showtimeTab.image.color = showtime ? Lilac : Paper;
                for (var s = 0; s < 3; s++)
                {
                    var stars = profile.Stars((PetStat)s);
                    for (var i = 0; i < 5; i++)
                        statStars[s, i].color = i < stars ? new Color(0.96f, 0.72f, 0.18f) : Outline;
                }

                PaintRows();
                status.text = message ?? (showtime && !ownsShowtime ? ShopLine()
                    : poorly ? PoorlyLine()
                    : sessionsLeft > 0 ? "Pick a trick, then Train." : "Training again tomorrow. Show me any time!");
                SetMode(false);
            }

            private bool Owns(TrickInfo info) => !info.Premium || ownsShowtime;

            private string PoorlyLine() => $"{petName} feels too poorly for tricks. They can wait until {petName} is well.";

            private string ShopLine() =>
                $"Showtime: {tricks.Count} tricks for every {(species == Species.Dog ? "dog" : "cat")}, " +
                $"{BAIby.Application.PremiumCatalog.Money(BAIby.Application.PremiumCatalog.ShowtimeCents)} in the shop.";

            private void SetTab(bool premium)
            {
                if (training || premium == showtime || profile == null)
                    return;
                showtime = premium;
                tricks = PetProfile.TricksFor(species, showtime);
                BuildRows();
                selected = FirstToTrain();
                Show(petName, species, profile, sessionsLeft, null, ownsShowtime, poorly);
            }

            public void SetStatus(string text) => status.text = text;

            public void Tick(float delta)
            {
                if (!Root.activeInHierarchy)
                    return;
                if (finishIn >= 0)
                {
                    finishIn -= delta;
                    if (finishIn < 0)
                    {
                        training = false;
                        trained(tricks[selected].Trick, good);
                    }

                    return;
                }

                if (!training)
                    return;
                clock += delta;
                var position = Mathf.PingPong(clock * (0.65f + round * 0.15f), 1f);
                marker.anchorMin = new Vector2(position, marker.anchorMin.y);
                marker.anchorMax = new Vector2(position, marker.anchorMax.y);
            }

            private int FirstToTrain()
            {
                for (var i = 0; i < tricks.Count; i++)
                {
                    if (Owns(tricks[i]) && !profile.Knows(tricks[i].Trick) && profile.CanLearn(tricks[i]))
                        return i;
                }

                return 0;
            }

            private void BuildRows()
            {
                foreach (var row in rows)
                    UnityEngine.Object.Destroy(row.Button.gameObject);
                rows.Clear();
                for (var i = 0; i < tricks.Count; i++)
                {
                    var index = i;
                    var column = i % Columns;
                    var line = i / Columns;
                    var button = ActionButton("Trick " + tricks[i].Name, listArea, column / (float)Columns,
                        (column + 1) / (float)Columns, 0, 0, () => Select(index), Paper, Ink);
                    PlaceFromTop((RectTransform)button.transform, column / (float)Columns, (column + 1) / (float)Columns,
                        line * RowHeight + 3, (line + 1) * RowHeight - 3, 3, 3);
                    var label = button.GetComponentInChildren<Text>();
                    label.alignment = TextAnchor.MiddleLeft;
                    label.rectTransform.offsetMin = new Vector2(Px(14), 0);
                    label.rectTransform.offsetMax = new Vector2(-46, 0);
                    FitText(label, 15, 22);
                    var mark = IconAt("Mark", button.transform, "Check", Fern, new Vector2(1, 0.5f), new Vector2(-24, 0), 26);
                    rows.Add((button, label, mark));
                }
            }

            private void PaintRows()
            {
                for (var i = 0; i < rows.Count; i++)
                {
                    var info = tricks[i];
                    var (button, label, mark) = rows[i];
                    var owned = Owns(info);
                    var knows = owned && profile.Knows(info.Trick);
                    var ready = owned && profile.CanLearn(info);
                    label.text = !owned ? info.Name
                        : knows ? info.Name
                        : ready ? $"{info.Name}  {profile.PracticeOf(info.Trick)}/{PetProfile.PracticeToLearn}"
                        : $"{info.Name} ({info.Stat} {info.Stars})";
                    label.color = ready || knows ? Ink : Secondary;
                    mark.sprite = Icon(!owned ? "Shop" : knows ? "Check" : ready ? "Paw" : "Lock");
                    mark.color = !owned ? Secondary : knows ? Fern : ready ? Secondary : Outline;
                    mark.enabled = mark.sprite != null;
                    button.image.color = i == selected ? Lilac : knows ? FernSoft : Paper;
                }

                var pick = selected < tricks.Count ? tricks[selected] : null;
                var locked = showtime && !ownsShowtime;
                var canShow = pick != null && Owns(pick) && profile.Knows(pick.Trick) && !poorly;
                showButton.interactable = canShow;
                // Without the pack, the button is the way to the shop.
                var canTrain = locked || pick != null && sessionsLeft > 0 && !poorly;
                trainButton.interactable = canTrain;
                trainLabel.text = locked ? "See in shop" : poorly ? "When well" : sessionsLeft > 0 ? $"Train · {sessionsLeft} left" : "Tomorrow";
            }

            private void Select(int index)
            {
                if (training || index < 0 || index >= tricks.Count)
                    return;
                selected = index;
                PaintRows();
                var info = tricks[index];
                status.text = !Owns(info) ? ShopLine()
                    : poorly ? PoorlyLine()
                    : profile.Knows(info.Trick)
                    ? $"{petName} knows {info.Name}. Show me, or Train for more {info.Stat}."
                    : profile.CanLearn(info)
                        ? $"Teach {info.Name}: {PetProfile.PracticeToLearn - profile.PracticeOf(info.Trick)} more good tries."
                        : $"{info.Name} needs {info.Stars} stars of {info.Stat}. Training still builds {info.Stat}.";
            }

            private void StartTraining()
            {
                if (!training && showtime && !ownsShowtime)
                {
                    shop(species);
                    return;
                }

                if (training || poorly || sessionsLeft <= 0 || selected >= tricks.Count || !Owns(tricks[selected]))
                    return;
                training = true;
                clock = 0;
                round = 0;
                good = 0;
                finishIn = -1;
                command.text = tricks[selected].Command;
                NewZone();
                status.text = $"Tap Treat! in the green. Try 1 of {PetProfile.Tries}";
                now.interactable = true;
                SetMode(true);
                now.Select();
            }

            private void Tap()
            {
                if (!training || finishIn >= 0)
                    return;
                var position = marker.anchorMin.x;
                var hit = position >= zoneAt && position <= zoneAt + ZoneWidth;
                if (hit)
                {
                    good++;
                    showMe(tricks[selected].Trick);
                    Sfx("pop", 0.8f);
                }

                round++;
                var praise = profile.Sex == PetSex.Girl ? "Good girl!" : "Good boy!";
                if (round >= PetProfile.Tries)
                {
                    status.text = (hit ? praise + " " : string.Empty) +
                        (good == PetProfile.Tries ? "Perfect session!" : $"{good} of {PetProfile.Tries} good tries");
                    now.interactable = false;
                    // Long enough to watch the last try.
                    finishIn = hit ? 2.2f : 0.9f;
                    return;
                }

                NewZone();
                status.text = (hit ? praise + " " : "Almost! ") + $"Try {round + 1} of {PetProfile.Tries}";
            }

            private void NewZone()
            {
                zoneAt = 0.1f + (float)random.NextDouble() * (0.8f - ZoneWidth);
                zone.anchorMin = new Vector2(zoneAt, 0);
                zone.anchorMax = new Vector2(zoneAt + ZoneWidth, 1);
            }

            private void SetMode(bool game)
            {
                gameArea.gameObject.SetActive(game);
                statsArea.gameObject.SetActive(!game);
                listArea.gameObject.SetActive(!game);
                everydayTab.gameObject.SetActive(!game);
                showtimeTab.gameObject.SetActive(!game);
                showButton.gameObject.SetActive(!game);
                trainButton.gameObject.SetActive(!game);
            }
        }
    }
}
