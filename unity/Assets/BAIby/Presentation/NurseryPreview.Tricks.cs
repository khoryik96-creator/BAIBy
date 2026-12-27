using System;
using System.Collections.Generic;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Tricks (Rescue & Raise, milestone 1), in a dog's or cat's Grow tab: who the pet is (a girl or a boy, its trait) and a
    // tab for each of its three stats, with the stat's stars and the few tricks that train it. Pick a trick: Show me does a
    // learned one; Train teaches it in a short game (catch the moment, three tries), where every good try has the pet do the
    // move. Three sessions a day. A sleepy pet wakes for it and lies down again after; a sick one stays in bed, so both
    // buttons wait until it is well. The last tab is Showtime: six more, with the species' Showtime pack from the shop;
    // until then its button opens the shop on that species' pets.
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
            var power = household.PawOf(petSlot).Power;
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

            var gain = household.PawOf(petSlot).Power - power;
            if (gain > 0)
                text += $" Paw Power +{gain}!";
            PaintPawChip();

            PaintTricks(text);
            if (result.Learned)
                ShowProgressNews();
            TellFame();
        }

        private sealed class TricksPanel
        {
            private const float TabsTop = 118;
            private const float TabsHeight = 108;
            private const float ListTop = TabsTop + TabsHeight + 24;
            private const float CardHeight = 98;
            private const float CardStep = CardHeight + 20;
            private const int Rows = 2;
            private const float StatusTop = ListTop + Rows * CardStep - 2;
            private const float ButtonsTop = StatusTop + 46;
            public const float Height = ButtonsTop + 88;
            private const int Stats = 3;
            // The tab after the stats.
            private const int Showtime = Stats;

            private readonly Action<PetTrick> showMe;
            private readonly Action<PetTrick, int> trained;
            private readonly Action<Species> shop;
            private readonly Segments tabs;
            private readonly Text heading;
            private readonly Text about;
            private readonly Text status;
            private readonly RectTransform listArea;
            private readonly Image[,] statStars = new Image[Stats, 5];
            private readonly List<TrickCard> cards = new List<TrickCard>();
            private readonly Button showButton;
            private readonly Button trainButton;
            private readonly Text trainLabel;
            // The training game: the command, the bar with its green zone and marker, and Now!.
            private readonly RectTransform gameArea;
            private readonly Text command;
            private readonly TimingBar timing;
            private readonly Button now;
            private readonly System.Random random = BAIby.Character.Dice.New();

            private string petName;
            private Species species;
            private PetProfile profile;
            private int sessionsLeft;
            private int tab;
            private bool ownsShowtime;
            private IReadOnlyList<TrickInfo> tricks = Array.Empty<TrickInfo>();
            private int selected;
            private bool training;
            private bool poorly;
            private float clock;
            private int round;
            private int good;
            private float finishIn = -1;

            private sealed class TrickCard
            {
                public Button Button;
                public Text Name;
                public Text Detail;
                public Image[] Pips;
                public Image Mark;
            }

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
                (heading, Close) = SheetTitle("Tricks Heading", content, "Tricks", "Close tricks", () =>
                {
                    Finish();
                    close();
                });

                about = Label("Tricks About", content, "", 26, Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one,
                    Vector2.zero, FontStyle.Bold);
                FitText(about, 20, 26);
                PlaceFromTop(about.rectTransform, 0, 1, 70, 104, 2, CloseSize + 16);

                // A tab for each stat, its name over its five stars, then Showtime under a crown.
                var tabRow = Box("Tricks Tabs", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(tabRow, 0, 1, TabsTop, TabsTop + TabsHeight);
                var choices = new List<(string Name, string Label)>();
                for (var s = 0; s < Stats; s++)
                    choices.Add(("Tricks " + (PetStat)s, ((PetStat)s).ToString()));
                choices.Add(("Tricks showtime", "Showtime"));
                tabs = new Segments(tabRow, choices, SetTab, 25, 5 * 26);
                for (var i = 0; i < choices.Count; i++)
                {
                    var name = tabs.Buttons[i].GetComponentInChildren<Text>().rectTransform;
                    name.offsetMin = new Vector2(name.offsetMin.x, 40);
                    if (i == Showtime)
                        ArtAt("Crown", tabs.Buttons[i].transform, "Crown", new Vector2(0.5f, 0), new Vector2(0, 27), 42);
                    else
                        for (var star = 0; star < 5; star++)
                            statStars[i, star] = ArtAt("Star " + star, tabs.Buttons[i].transform, "Star", new Vector2(0.5f, 0),
                                new Vector2((star - 2) * 26, 27), 28);
                }

                listArea = Box("Tricks List", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(listArea, 0, 1, ListTop, ListTop + Rows * CardStep);

                status = Label("Tricks Status", content, "", 27, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one,
                    Vector2.zero, FontStyle.Bold);
                FitText(status, 20, 27);

                showButton = ActionButton("Trick show me", content, 0, 0.5f, 0, 0, () =>
                {
                    if (!training && selected < tricks.Count && Owns(tricks[selected]))
                        this.showMe(tricks[selected].Trick);
                }, Paper, Ink);
                showButton.GetComponentInChildren<Text>().text = "Show me";
                PlaceFromTop((RectTransform)showButton.transform, 0, 0.5f, ButtonsTop, Height, 3, 8);
                trainButton = ActionButton("Trick train", content, 0.5f, 1, 0, 0, StartTraining, Fern, Ink);
                trainLabel = trainButton.GetComponentInChildren<Text>();
                PlaceFromTop((RectTransform)trainButton.transform, 0.5f, 1, ButtonsTop, Height, 8, 3);

                gameArea = Box("Tricks Game", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(gameArea, 0, 1, TabsTop, Height);
                command = Label("Trick Command", gameArea, "", 76, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one,
                    Vector2.zero, FontStyle.Bold);
                FitText(command, 40, 76);
                PlaceFromTop(command.rectTransform, 0, 1, 6, 112);
                var bar = Box("Trick Bar", gameArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(bar, 0, 1, 136, 212, 6, 6);
                timing = new TimingBar("Trick", bar, 0.26f);
                now = ActionButton("Trick now", gameArea, 0.15f, 0.85f, 0, 0, Tap, Fern, Ink);
                now.GetComponentInChildren<Text>().text = "Treat!";
                PlaceFromTop((RectTransform)now.transform, 0.1f, 0.9f, 306, 440);
                FitText(now.GetComponentInChildren<Text>(), 32, 52);
                SetSheetHeight(content, Height + 8);

                Root.SetActive(false);
            }

            // Before the sheet closes: a session whose three tries are done counts even when its last move has not ended.
            public void Finish()
            {
                var done = finishIn >= 0 && selected < tricks.Count;
                finishIn = -1;
                training = false;
                if (done)
                    trained(tricks[selected].Trick, good);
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
                if (newPet || cards.Count == 0)
                    Open(FirstTab());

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
                tabs.Show(tab);
                for (var s = 0; s < Stats; s++)
                {
                    var stars = profile.Stars((PetStat)s);
                    for (var i = 0; i < 5; i++)
                        SetArt(statStars[s, i], i < stars ? "Star" : "StarEmpty");
                }

                Paint();
                status.text = message ?? (tab == Showtime && !ownsShowtime ? ShopLine()
                    : poorly ? PoorlyLine()
                    : sessionsLeft > 0 ? "Pick a trick, then Train." : "Training again tomorrow. Show me any time!");
                SetMode(false);
            }

            private bool Owns(TrickInfo info) => !info.Premium || ownsShowtime;

            private string PoorlyLine() => $"{petName} feels too poorly for tricks today.";

            private string ShopLine() =>
                $"Showtime: {tricks.Count} tricks for every {(species == Species.Dog ? "dog" : "cat")}, " +
                $"{BAIby.Application.PremiumCatalog.Money(BAIby.Application.PremiumCatalog.ShowtimeCents)} in the shop.";

            private void SetTab(int index)
            {
                if (training || index == tab || profile == null)
                    return;
                Open(index);
                Show(petName, species, profile, sessionsLeft, null, ownsShowtime, poorly);
            }

            // The first stat with a trick to teach now.
            private int FirstTab()
            {
                for (var s = 0; s < Stats; s++)
                    foreach (var info in TricksIn(s))
                        if (!profile.Knows(info.Trick) && profile.CanLearn(info))
                            return s;
                return 0;
            }

            private void Open(int index)
            {
                tab = index;
                tricks = TricksIn(index);
                BuildCards();
                selected = FirstToTrain();
            }

            private IReadOnlyList<TrickInfo> TricksIn(int index)
            {
                var list = new List<TrickInfo>();
                foreach (var info in PetProfile.TricksFor(species, index == Showtime))
                    if (index == Showtime || (int)info.Stat == index)
                        list.Add(info);
                return list;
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
                timing.Sweep(clock * (0.65f + round * 0.15f));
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

            // Two rows of cards: a trick's name over its practice so far, or what it still needs.
            private void BuildCards()
            {
                foreach (var card in cards)
                {
                    card.Button.gameObject.SetActive(false);
                    UnityEngine.Object.Destroy(card.Button.gameObject);
                }

                cards.Clear();
                var columns = Mathf.Max(2, Mathf.CeilToInt(tricks.Count / (float)Rows));
                for (var i = 0; i < tricks.Count; i++)
                {
                    var index = i;
                    var column = i % columns;
                    var top = i / columns * CardStep;
                    var button = ActionButton("Trick " + tricks[i].Name, listArea, 0, 1, 0, 0, () => Select(index), Paper, Ink);
                    PlaceFromTop((RectTransform)button.transform, column / (float)columns, (column + 1f) / columns, top, top + CardHeight,
                        column == 0 ? 3 : 8, column == columns - 1 ? 3 : 8);
                    var card = new TrickCard { Button = button, Name = button.GetComponentInChildren<Text>() };
                    card.Name.text = tricks[i].Name;
                    card.Name.alignment = TextAnchor.MiddleLeft;
                    PlaceFromTop(card.Name.rectTransform, 0, 1, 10, 54, 20, 14);
                    FitText(card.Name, 22, 30);
                    card.Detail = Label("Detail", button.transform, "", 24, Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one,
                        Vector2.zero, FontStyle.Bold);
                    PlaceFromTop(card.Detail.rectTransform, 0, 1, 52, 88, 58, 10);
                    FitText(card.Detail, 20, 24);
                    card.Mark = ArtAt("Mark", button.transform, "Tick", Vector2.zero, new Vector2(37, 30), 36);
                    card.Pips = Pips(button.transform, PetProfile.PracticeToLearn, new Vector2(20, 20), 26);
                    cards.Add(card);
                }
            }

            private void Paint()
            {
                for (var i = 0; i < cards.Count; i++)
                {
                    var info = tricks[i];
                    var card = cards[i];
                    var owned = Owns(info);
                    var knows = owned && profile.Knows(info.Trick);
                    var ready = owned && !knows && profile.CanLearn(info);
                    card.Name.color = ready || knows ? Ink : Secondary;
                    ShowPips(card.Pips, ready ? profile.PracticeOf(info.Trick) : -1, Fern);
                    card.Detail.text = ready ? string.Empty : knows ? "Learned" : owned ? $"Needs {info.Stars} stars" : "In the shop";
                    SetArt(card.Mark, knows ? "Tick" : "Lock");
                    card.Mark.enabled = !ready;
                    card.Button.image.color = i == selected ? Honey : knows ? FernSoft : Paper;
                }

                var pick = selected < tricks.Count ? tricks[selected] : null;
                var locked = tab == Showtime && !ownsShowtime;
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
                Paint();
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
                if (!training && tab == Showtime && !ownsShowtime)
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
                timing.MoveZone(random);
                status.text = $"Tap Treat! in the green. Try 1 of {PetProfile.Tries}";
                now.interactable = true;
                SetMode(true);
                now.Select();
            }

            private void Tap()
            {
                if (!training || finishIn >= 0)
                    return;
                var hit = timing.InZone;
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

                timing.MoveZone(random);
                status.text = (hit ? praise + " " : "Almost! ") + $"Try {round + 1} of {PetProfile.Tries}";
            }

            private void SetMode(bool game)
            {
                // While training, the words stand right under the bar.
                var words = game ? TabsTop + 236 : StatusTop;
                PlaceFromTop(status.rectTransform, 0, 1, words, words + 38, 4, 4);
                gameArea.gameObject.SetActive(game);
                listArea.gameObject.SetActive(!game);
                tabs.Root.gameObject.SetActive(!game);
                showButton.gameObject.SetActive(!game);
                trainButton.gameObject.SetActive(!game);
            }
        }
    }
}
