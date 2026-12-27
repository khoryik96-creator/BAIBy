using System;
using System.Collections.Generic;
using System.Linq;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // The Ribbon Show (docs/ribbon-show.md). Home's card says what the week is about and how the home's pet stands; the page has
    // the stage, the pets to choose from or the score board, and the performance itself: three moves, each caught at its moment.
    // (Not the pet show of a pet's life story, which is a moment in its room.)
    public sealed partial class NurseryPreview
    {
        private ShowPage showPage;

        private void BuildRibbonShow() =>
            showPage = new ShowPage(this, new Page("Show Panel", pageLayer, "Show Feedback", PageHead.Bottom), CloseRibbonShow);

        private void ShowRibbonShow()
        {
            view = HouseholdView.Show;
            ApplyHouseholdView();
            showPage.Open();
        }

        // Back from the middle of a performance goes to the page first; the pet can start again.
        private void CloseRibbonShow()
        {
            if (!showPage.LeaveStage())
                ShowHome();
        }

        // Every frame.
        private void UpdateFameAndShow()
        {
            famePage?.Tick();
            showPage?.Tick(Time.unscaledTime, Time.unscaledDeltaTime);
        }

        private static (string Title, string Who, string Art) ThemeWords(ShowTheme theme)
        {
            switch (theme)
            {
                case ShowTheme.Cats: return ("Cat week", "Cats", "Cat");
                case ShowTheme.Dogs: return ("Dog week", "Dogs", "Dog");
                case ShowTheme.SmallPets: return ("Small pets week", "Small pets", "Hamster");
                case ShowTheme.DressedUp: return ("Dress-up week", "Dressed-up pets", "Collar");
                case ShowTheme.Smarts: return ("Smarts week", "Pets best at Smarts", "Book");
                case ShowTheme.Energy: return ("Energy week", "Pets best at Energy", "Ball");
                case ShowTheme.Charm: return ("Charm week", "Pets best at Charm", "Heart");
                case ShowTheme.Fluffy: return ("Fluffy week", "Fluffy breeds", "Brush");
                case ShowTheme.Golden: return ("Golden week", "Golden coats", "Crown");
                default: return ("Trick week", $"Pets with {RibbonShow.TricksWanted} tricks", "Hoop");
            }
        }

        private static string Ordinal(int place) => place == 1 ? "1st" : place == 2 ? "2nd" : place == 3 ? "3rd" : place + "th";

        private static string RibbonArt(ShowRibbon ribbon) => "Ribbon" + ribbon;

        private string ShowEnds()
        {
            var left = household.ShowEndsAt - household.Now;
            var days = (int)Math.Ceiling(left.TotalDays);
            return left.TotalDays > 1 ? days + " days left" : "Last day!";
        }

        // Why its pet isn't on stage, in a few words.
        private string ShowWaitWords(ShowWait wait, string name)
        {
            switch (wait)
            {
                case ShowWait.Out: return $"{name} is out exploring";
                case ShowWait.Resting: return $"{name} is resting";
                case ShowWait.Poorly: return $"{name} feels poorly today";
                default: return household.ShowToday.Day == RibbonShow.Days - 1 ? "Ribbons come tomorrow!" : "On stage again tomorrow";
            }
        }

        // As it looks at home; as it looked in the show when it has moved out.
        private PetPicture ShowPicture(ShowEntry entry)
        {
            var here = FindCompanion(entry.Slot);
            return here?.PetState != null && here.PetState.Breed == entry.Breed && here.Name == entry.Name ? PictureOf(CompanionPortrait(here)) : WishPicture(entry.Breed, entry.Coat);
        }

        private PetPicture ShowPicture(ShowRival rival) => PictureOf(petStage.PortraitFor(
            new PetAppearance(rival.Breed, rival.Coat, null, rival.Wears, rival.Name.Length % 2 == 0 ? Outfit.Sky : Outfit.Sage), household.PetCatalog, PetStage.Young));

        // The last move is done: saved, and what it scored. Null when it couldn't be.
        private ShowTurn FinishShowTurn(int slot, int marks)
        {
            try
            {
                var turn = household.Perform(slot, marks);
                UpdateHomeDot();
                UpdateMenuDots();
                return turn;
            }
            catch (Exception error)
            {
                ReportFailure(error, "That couldn't be saved. Please try again.");
                return null;
            }
        }

        private void TakeRibbon()
        {
            var entry = household.Show.Entry;
            if (entry == null || !household.ShowIsOver)
                return;
            var picture = ShowPicture(entry);
            ShowPrize prize;
            try
            {
                prize = household.TakeRibbon();
            }
            catch (Exception error)
            {
                ReportFailure(error, "That couldn't be saved. Please try again.");
                return;
            }

            meetCard ??= new MeetCard(safeArea);
            meetCard.Celebrate(picture, prize.Place <= 3 ? $"{Ordinal(prize.Place)} place!" : "What a show!", new List<(string, string, string)>
            {
                (RibbonArt(prize.Ribbon), prize.Ribbon + " ribbon", household.Show.Ribbons[(int)prize.Ribbon] + " now"),
                ("Heart", $"+{Number(prize.Hearts)} hearts", Number(household.Hearts) + " now"),
                ("Treat", $"+{prize.Treats} {BreedName(entry.Breed)} {(prize.Treats == 1 ? "treat" : "treats")}", household.Gate.TreatsOf(entry.Breed) + " now")
            }, RibbonArt(prize.Ribbon), prize.Place == 1 ? Butter : prize.Place == 2 ? Sky : prize.Place == 3 ? Peach : FernSoft);
            showPage.Open();
            meetCard.Offer(("Next show", CloseMeeting), (null, null));
            UpdateHomeDot();
            UpdateMenuDots();
        }

        // Home's card of the show. While there is something to do in it, it stands above the family; otherwise below.
        private sealed class ShowCard
        {
            public const float Height = 128;

            private readonly NurseryPreview game;
            private readonly Button button;
            private readonly RectTransform art;
            private readonly Image picture;
            private readonly Text title;
            private readonly Text detail;
            private readonly RectTransform go;
            private readonly Text goLabel;
            private float nextAt;

            // The pet can go on stage, none was sent yet, or a ribbon waits.
            public bool Wants { get; private set; }

            public ShowCard(NurseryPreview game, RectTransform parent)
            {
                this.game = game;
                button = ActionButton("Ribbon Show", parent, 0, 1, 0, 0, game.ShowRibbonShow, Lilac, Ink);
                SoftShapes.Radius(button.image, Px(22));
                button.GetComponentInChildren<Text>().text = string.Empty;
                var root = (RectTransform)button.transform;
                picture = ArtAt("Ribbon Show Art", root, "RibbonGold", new Vector2(0, 0.5f), new Vector2(72, 1), 100);
                art = picture.rectTransform;
                title = Label("Ribbon Show Title", root, "", 38, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(title, 26, 38);
                detail = Label("Ribbon Show Detail", root, "", 25, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(detail, 19, 25);
                go = Box("Ribbon Show Go", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                NurseryPreview.Place(go, new Vector2(1, 0.5f), new Vector2(-20, 1), new Vector2(168, 74));
                var green = Surface(go, Fern);
                SoftShapes.Pill(green);
                Edge(green, 3);
                goLabel = Label("Ribbon Show Go Label", go, "", 31, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                button.gameObject.SetActive(false);
            }

            public bool Show()
            {
                var household = game.household;
                nextAt = Time.unscaledTime + 1;
                button.gameObject.SetActive(household.ShowOpen);
                Wants = false;
                if (!household.ShowOpen)
                    return false;
                var (theme, _, themeArt) = ThemeWords(household.ShowTheme);
                var entry = household.Show.Entry;
                string action = null;
                title.text = theme;
                if (household.ShowIsOver)
                {
                    title.text = "The show is over!";
                    detail.text = $"A ribbon for {entry.Name}";
                    action = "Take it";
                    SetArt(picture, RibbonArt(RibbonShow.RibbonFor(OurPlace())));
                }
                else if (entry == null)
                {
                    detail.text = "Ribbon Show · " + game.ShowEnds();
                    action = "Enter";
                    SetArt(picture, themeArt);
                }
                else
                {
                    var wait = household.CanPerform(entry.Slot);
                    var place = OurPlace();
                    detail.text = $"{entry.Name} is {Ordinal(place)} · {(wait == ShowWait.None ? game.ShowEnds() : wait == ShowWait.Out ? "out for now" : wait == ShowWait.Resting ? "resting" : wait == ShowWait.Poorly ? "poorly today" : household.ShowToday.Day == RibbonShow.Days - 1 ? "ribbons tomorrow" : "again tomorrow")}";
                    action = wait == ShowWait.None ? "Perform" : null;
                    SetArt(picture, RibbonArt(RibbonShow.RibbonFor(place)));
                }

                Wants = action != null;
                button.image.color = household.ShowIsOver ? Honey : Lilac;
                go.gameObject.SetActive(action != null);
                goLabel.text = action ?? string.Empty;
                var right = action != null ? 204 : 24;
                PlaceFromTop(title.rectTransform, 0, 1, 18, 70, 138, right);
                PlaceFromTop(detail.rectTransform, 0, 1, 70, 108, 138, right);
                return true;
            }

            private int OurPlace() => game.household.ShowBoard.First(line => line.IsOurs).Place;

            public void Place(float top) => PlaceFromTop((RectTransform)button.transform, 0, 1, top, top + Height);

            public void Tick(float now)
            {
                if (!button.gameObject.activeInHierarchy)
                    return;
                if (now >= nextAt)
                    Show();
                var beat = now % 3.2f;
                art.localRotation = Quaternion.Euler(0, 0, Wants && beat < 0.7f ? 8 * Mathf.Sin(beat / 0.7f * Mathf.PI * 4) : 0);
            }
        }

        private sealed class ShowPage
        {
            private enum Mode { Choose, Board, Stage }

            private const float StageHeight = 400;
            private const float Below = StageHeight + 24;
            private const int Columns = 3;
            private const float TileHeight = 206;
            private const float TileBetween = 14;
            private const float RowsTop = Below + 80;
            private const float RowStep = 80;
            private const float RowHeight = 70;
            private const float ButtonHeight = 100;
            private const float ShelfHeight = 168;
            private static readonly string[] DayLetters = { "M", "T", "W", "T", "F", "S", "S" };
            private static readonly string[] Moves = { "Jump!", "Spin!", "Take a bow!" };
            private const float MoveTime = 0.95f;
            private const float PointsTime = 2.4f;

            private sealed class Tile
            {
                public Button Button;
                public FaceDisc Face;
                public Text Name;
                public PriceTag Power;
                public PriceTag Fits;
                public int Slot;
            }

            // A line of the board; the household's is the first, and each keeps its own while the places change.
            private sealed class Row
            {
                public RectTransform Root;
                public Image Ground;
                public Image Ribbon;
                public Text Place;
                public FaceDisc Face;
                public Text Name;
                public Text Points;
                public float At = -1, To;
                public bool Drawn;
            }

            private readonly NurseryPreview game;
            private readonly Page page;
            private readonly PageHead head;
            private readonly RectTransform stage;
            private readonly RectTransform sign;
            private readonly Image signArt;
            private readonly Text signWords;
            private readonly RectTransform rule;
            private readonly Text ruleWords;
            private readonly Image pet;
            private readonly PriceTag petTag;
            private readonly Text shout;
            private readonly Text heading;
            private readonly List<Tile> tiles = new List<Tile>();
            private readonly RectTransform week;
            private readonly Image[] days = new Image[RibbonShow.Days];
            private readonly Text[] dayNames = new Text[RibbonShow.Days];
            private readonly GameObject[] dayTicks = new GameObject[RibbonShow.Days];
            private readonly Text ends;
            private readonly Row[] rows = new Row[RibbonShow.Rivals + 1];
            private readonly Button go;
            private readonly Text goLabel;
            private readonly Text status;
            private readonly RectTransform shelf;
            private readonly Text[] won = new Text[ShowRecord.Kinds];
            private readonly Text nextWeek;
            private readonly RectTransform play;
            private readonly Text command;
            private readonly TimingBar timing;
            private readonly Button now;
            private readonly Image[] marksWon = new Image[RibbonShow.Goes];
            private readonly List<(RectTransform Rect, Vector2 Speed)> flying = new List<(RectTransform, Vector2)>();
            private readonly System.Random random = BAIby.Character.Dice.New();

            private Mode mode;
            private int chosen;
            private bool floats;
            private IReadOnlyList<ShowPlace> board;
            private int turn, marks, move = -1;
            private (int Week, int Day) shownOn;
            private ShowWait shownWait;
            private bool caught, moving;
            private float clock, moveAt = -10, shoutAt = -10, pointsAt = -10;
            private ShowTurn scored;

            public GameObject Root => page.Root;
            public Text Feedback => page.Feedback;

            public ShowPage(NurseryPreview game, Page page, Action close)
            {
                const float rim = 3 * PxUnits - 0.6f;
                this.game = game;
                this.page = page;
                page.SetFoot(48);
                head = new PageHead("Show Heading", page.Header, "Close Ribbon Show", close, null);
                head.Title.text = "Ribbon Show";
                var content = page.Content;

                stage = Box("Show Stage", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(stage, 0, 1, 0, StageHeight);
                var frame = Surface(stage, Lilac);
                SoftShapes.Radius(frame, Px(24));
                Edge(frame, 3);
                var scene = Surface(Box("Show Scene", stage, Vector2.zero, Vector2.one, new Vector2(rim, rim), new Vector2(-rim, -rim)), Color.white);
                scene.sprite = Art("ShowStage");
                scene.enabled = scene.sprite != null;
                scene.gameObject.AddComponent<PictureShape>().Set(Px(24) - rim, new Vector2(0.5f, 0.5f));
                pet = Surface(Box("Show Pet", stage, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero), Color.white);
                (sign, signWords) = Sign("Show Theme", 34, Paper, 92);
                signArt = ArtAt("Show Theme Art", sign, "Star", new Vector2(0, 0.5f), new Vector2(50, 1), 52);
                (rule, ruleWords) = Sign("Show Rule", 25, Butter, 24);
                petTag = new PriceTag("Show Pet Tag", stage, new Vector2(0.5f, 0), new Vector2(0, 32));
                shout = Label("Show Shout", stage, "", 78, Paper, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                shout.horizontalOverflow = HorizontalWrapMode.Overflow;
                var line = shout.gameObject.AddComponent<Outline>();
                line.effectColor = Ink;
                line.effectDistance = new Vector2(4, -4);
                PlaceFromTop(shout.rectTransform, 0, 1, 8, 104);

                heading = Label("Show Question", content, "", 34, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(heading, 24, 34);
                PlaceFromTop(heading.rectTransform, 0, 1, Below, Below + 60);

                week = Box("Show Week", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(week, 0, 1, Below, Below + 60);
                for (var i = 0; i < days.Length; i++)
                {
                    var disc = Box("Day " + (i + 1), week, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(4 + i * 64, -27), new Vector2(58 + i * 64, 27));
                    days[i] = Surface(disc, Paper);
                    SoftShapes.Disc(days[i]);
                    Edge(days[i], 2);
                    dayNames[i] = Label("Letter", disc, DayLetters[i], 26, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                    dayTicks[i] = ArtAt("Done", disc, "Tick", new Vector2(0.5f, 0.5f), Vector2.zero, 38).gameObject;
                }

                ends = Label("Show Ends", week, "", 28, Ink, TextAnchor.MiddleRight, Vector2.zero, Vector2.one, new Vector2(-6, 0), FontStyle.Bold);

                for (var i = 0; i < rows.Length; i++)
                    rows[i] = NewRow(content, i);

                go = ActionButton("Show Go", content, 0, 1, 0, 0, Go, Fern, Ink);
                goLabel = go.GetComponentInChildren<Text>();
                FitText(goLabel, 28, 42);
                status = Label("Show Status", content, "", 31, Secondary, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);

                shelf = Box("Show Ribbons", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                SoftShapes.Radius(Surface(shelf, Butter), Px(20));
                for (var i = 0; i < won.Length; i++)
                {
                    ArtAt(((ShowRibbon)i) + " ribbon", shelf, RibbonArt((ShowRibbon)i), new Vector2(0.125f + i * 0.25f, 1), new Vector2(-28, -52), 78);
                    won[i] = Label(((ShowRibbon)i) + " count", shelf, "", 38, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                    PlaceFromTop(won[i].rectTransform, 0.125f + i * 0.25f, 0.25f + i * 0.25f, 24, 80, 16);
                }

                nextWeek = Label("Show Next Week", shelf, "", 27, Secondary, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(nextWeek, 20, 27);
                PlaceFromTop(nextWeek.rectTransform, 0, 1, 104, 150, 20, 20);

                play = Box("Show Play", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(play, 0, 1, Below, Below + 500);
                command = Label("Show Command", play, "", 70, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                PlaceFromTop(command.rectTransform, 0, 1, 4, 104);
                var bar = Box("Show Bar", play, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(bar, 0, 1, 128, 208, 6, 6);
                timing = new TimingBar("Show", bar, 0.3f, 0.4f);
                now = ActionButton("Show now", play, 0, 1, 0, 0, Tap, Fern, Ink);
                now.GetComponentInChildren<Text>().text = "Now!";
                FitText(now.GetComponentInChildren<Text>(), 32, 56);
                PlaceFromTop((RectTransform)now.transform, 0.1f, 0.9f, 262, 400);
                for (var i = 0; i < marksWon.Length; i++)
                    marksWon[i] = ArtAt("Mark " + (i + 1), play, "StarEmpty", new Vector2(0.5f, 1), new Vector2((i - 1) * 92, -458), 72);
                Pose(default);

                (RectTransform, Text) Sign(string name, int size, Color colour, float lead)
                {
                    var pill = Box(name, stage, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, Vector2.zero);
                    var paper = Surface(pill, colour);
                    SoftShapes.Pill(paper);
                    Edge(paper, 2.5f);
                    var words = Label(name + " Words", pill, "", size, Ink, TextAnchor.MiddleLeft, new Vector2(lead, 0), Vector2.one, Vector2.zero, FontStyle.Bold);
                    words.horizontalOverflow = HorizontalWrapMode.Overflow;
                    return (pill, words);
                }
            }

            private static Row NewRow(RectTransform content, int index)
            {
                var row = new Row { Root = Box("Show Line " + index, content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero) };
                row.Ground = Surface(row.Root, index == 0 ? Honey : Paper);
                SoftShapes.Pill(row.Ground);
                Edge(row.Ground, index == 0 ? 3 : 2);
                row.Ribbon = ArtAt("Ribbon", row.Root, "RibbonGold", new Vector2(0, 0.5f), new Vector2(46, 0), 56);
                row.Place = Label("Place", row.Root, "", 32, Ink, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(0, 1), Vector2.zero, FontStyle.Bold);
                row.Place.rectTransform.offsetMin = new Vector2(16, 0);
                row.Place.rectTransform.offsetMax = new Vector2(76, 0);
                row.Face = new FaceDisc("Face", row.Root, new Vector2(0, 0.5f), new Vector2(116, 0), 58, Cream);
                row.Name = Label("Name", row.Root, "", 31, Ink, TextAnchor.MiddleLeft, new Vector2(160, 0), new Vector2(0.68f, 1), Vector2.zero, FontStyle.Bold);
                FitText(row.Name, 20, 31);
                row.Points = Label("Points", row.Root, "", 34, Ink, TextAnchor.MiddleRight, Vector2.zero, Vector2.one, new Vector2(-30, 0), FontStyle.Bold);
                return row;
            }

            // From the start, with the pet that suits the week best.
            public void Open()
            {
                chosen = -1;
                Show();
            }

            public void Show(bool fromTop = true)
            {
                var household = game.household;
                head.Show();
                Feedback.text = string.Empty;
                scored = null;
                moving = false;
                move = -1;
                shout.text = string.Empty;
                ClearFlying();
                shownOn = household.ShowToday;
                board = household.ShowBoard;
                mode = board == null ? Mode.Choose : Mode.Board;
                foreach (var row in rows)
                {
                    row.Drawn = false;
                    row.Face.ShowPet(default);
                }

                if (mode == Mode.Choose)
                {
                    var pets = household.ShowPets;
                    if (!pets.Any(one => one.Pet.Slot == chosen && household.CanPerform(chosen) == ShowWait.None))
                        chosen = pets.Select(one => one.Pet.Slot).Where(slot => household.CanPerform(slot) == ShowWait.None).DefaultIfEmpty(pets.Count > 0 ? pets[0].Pet.Slot : 0).First();
                }
                else
                {
                    chosen = household.Show.Entry.Slot;
                }

                Paint();
                foreach (var row in rows)
                    PlaceRow(row, row.To);
                if (fromTop)
                    page.ScrollToTop();
                (go.gameObject.activeSelf ? go : head.Close).Select();
            }

            // Back in the middle of a performance: it hasn't counted yet. False when none is on.
            public bool LeaveStage()
            {
                if (mode != Mode.Stage)
                    return false;
                Show();
                return true;
            }

            private void Paint()
            {
                var household = game.household;
                var over = household.ShowIsOver;
                var entry = household.Show.Entry;
                var (title, who, art) = ThemeWords(over ? RibbonShow.ThemeOf(entry.Week) : household.ShowTheme);
                SetArt(signArt, art);
                signWords.text = title;
                NurseryPreview.Place(sign, new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(92 + TextWidth(signWords) + 30, 66));
                ruleWords.text = $"{who} score +{(RibbonShow.Fitting - 1) * 100:0}%";
                NurseryPreview.Place(rule, new Vector2(0.5f, 1), new Vector2(0, -92), new Vector2(48 + TextWidth(ruleWords), 46));
                // On stage the words of the moves take their place, over the pet's head.
                sign.gameObject.SetActive(mode != Mode.Stage);
                rule.gameObject.SetActive(!over && mode != Mode.Stage);
                PaintPet();

                var choosing = mode == Mode.Choose;
                heading.gameObject.SetActive(choosing || mode == Mode.Board && over);
                heading.text = choosing ? "Who goes on stage this week?" : "The show is over!";
                week.gameObject.SetActive(mode == Mode.Board && !over);
                play.gameObject.SetActive(mode == Mode.Stage);
                var y = Below + 70f;
                PaintTiles(choosing, ref y);
                foreach (var row in rows)
                    row.Root.gameObject.SetActive(mode == Mode.Board);
                if (mode == Mode.Board)
                {
                    PaintBoard();
                    y = RowsTop + rows.Length * RowStep + 12;
                    if (!over)
                        PaintWeek();
                }

                var wait = household.CanPerform(chosen);
                shownWait = wait;
                var action = mode == Mode.Stage ? null : over ? "Take the ribbon" : wait != ShowWait.None ? null : choosing ? $"Send {household.ShowPetOf(chosen).Name}" : "Perform";
                go.gameObject.SetActive(action != null);
                goLabel.text = action ?? string.Empty;
                PlaceFromTop((RectTransform)go.transform, 0.1f, 0.9f, y, y + ButtonHeight);
                if (action != null)
                    y += ButtonHeight + 20;
                var said = action == null ? game.ShowWaitWords(wait, entry?.Name ?? household.ShowPetOf(chosen)?.Name)
                    : !choosing ? null : household.ShowToday.Day == RibbonShow.Days - 1 ? "Today is the last day. Ribbons come tomorrow!" : "Once a day until Sunday. Then come the ribbons!";
                status.gameObject.SetActive(said != null && mode != Mode.Stage);
                status.text = said ?? string.Empty;
                status.fontSize = action == null ? 31 : 27;
                PlaceFromTop(status.rectTransform, 0, 1, y, y + (action == null ? 70 : 48));
                y += (action == null ? 70 : said != null ? 48 : 0) + 28;

                shelf.gameObject.SetActive(mode != Mode.Stage);
                PlaceFromTop(shelf, 0, 1, y, y + ShelfHeight);
                for (var i = 0; i < won.Length; i++)
                    won[i].text = household.Show.Ribbons[i].ToString();
                nextWeek.text = (over ? "This week: " : "Next week: ") + ThemeWords(RibbonShow.ThemeOf(household.ShowToday.Week + (over ? 0 : 1))).Title;
                page.SetHeight(mode == Mode.Stage ? Below + 520 : y + ShelfHeight);
            }

            private void PaintPet()
            {
                var household = game.household;
                var entry = household.Show.Entry;
                var companion = game.FindCompanion(chosen);
                var picture = mode != Mode.Choose && entry != null ? game.ShowPicture(entry) : companion?.PetState != null ? game.PictureOf(game.CompanionPortrait(companion)) : default;
                floats = PetIds.SpeciesOf(entry?.Breed ?? companion?.PetState?.Breed ?? PetBreed.Tabby) == Species.Fish;
                picture.Stand(pet, new Vector2(0, floats ? 120 : 62), 330, floats ? 150 : 192);
                if (picture.Sprite == null)
                    pet.enabled = false;
                var its = household.ShowPetOf(chosen);
                petTag.Root.SetActive(its != null && !household.ShowIsOver);
                if (its != null)
                    petTag.Show("Paw", $"{its.Name}  {Number(its.Power)}", Paper);
            }

            private void PaintTiles(bool shown, ref float y)
            {
                var pets = shown ? game.household.ShowPets : Array.Empty<(ShowPet Pet, bool Fits)>();
                const float width = (StackWidth - (Columns - 1) * TileBetween) / Columns;
                for (var i = 0; i < pets.Count; i++)
                {
                    if (i == tiles.Count)
                        tiles.Add(NewTile(i));
                    var tile = tiles[i];
                    var (its, fits) = pets[i];
                    tile.Slot = its.Slot;
                    tile.Button.gameObject.SetActive(true);
                    var column = i % Columns;
                    var top = y + i / Columns * (TileHeight + 24);
                    PlaceFromTop((RectTransform)tile.Button.transform, 0, 0, top, top + TileHeight, column * (width + TileBetween), -column * (width + TileBetween) - width);
                    tile.Button.image.color = its.Slot == chosen ? Honey : Paper;
                    tile.Face.ShowPet(game.PictureOf(game.CompanionPortrait(game.FindCompanion(its.Slot))));
                    tile.Name.text = its.Name;
                    tile.Power.Show("Paw", Number(its.Power), Butter);
                    tile.Fits.Root.SetActive(fits);
                    if (fits)
                        tile.Fits.Show(null, "+50%", Fern);
                }

                for (var i = pets.Count; i < tiles.Count; i++)
                    tiles[i].Button.gameObject.SetActive(false);
                y += (pets.Count + Columns - 1) / Columns * (TileHeight + 24) + 10;
            }

            private Tile NewTile(int index)
            {
                var tile = new Tile();
                tile.Button = ActionButton("Show pet " + index, page.Content, 0, 1, 0, 0, () => Choose(tile.Slot), Paper, Ink);
                SoftShapes.Radius(tile.Button.image, Px(18));
                tile.Face = new FaceDisc("Face", tile.Button.transform, new Vector2(0.5f, 1), new Vector2(0, -74), 92, Cream);
                tile.Name = tile.Button.GetComponentInChildren<Text>();
                FitText(tile.Name, 20, 29);
                PlaceFromTop(tile.Name.rectTransform, 0, 1, 120, 156, 8, 8);
                tile.Power = new PriceTag("Power", tile.Button.transform, new Vector2(0.5f, 0), new Vector2(0, 28));
                tile.Fits = new PriceTag("Fits", tile.Button.transform, Vector2.one, new Vector2(4, -4));
                return tile;
            }

            private void Choose(int slot)
            {
                if (mode != Mode.Choose)
                    return;
                chosen = slot;
                Paint();
                (move, moveAt, caught) = (0, Time.unscaledTime, true);
            }

            private void PaintBoard()
            {
                var entry = game.household.Show.Entry;
                var rivals = board.Where(place => !place.IsOurs).OrderBy(place => place.Rival.Name, StringComparer.Ordinal).ToList();
                foreach (var place in board)
                {
                    var row = rows[place.IsOurs ? 0 : 1 + rivals.IndexOf(place)];
                    row.To = RowsTop + (place.Place - 1) * RowStep;
                    row.Name.text = place.IsOurs ? entry.Name : place.Rival.Name;
                    row.Points.text = Number(place.Points);
                    row.Ribbon.gameObject.SetActive(place.Place <= 3);
                    if (place.Place <= 3)
                        SetArt(row.Ribbon, RibbonArt((ShowRibbon)(place.Place - 1)));
                    row.Place.text = place.Place <= 3 ? string.Empty : place.Place.ToString();
                    PlaceRow(row, row.At < 0 ? row.To : row.At);
                }

                rows[0].Root.SetAsLastSibling();
            }

            private static void PlaceRow(Row row, float at)
            {
                row.At = at;
                PlaceFromTop(row.Root, 0, 1, at, at + RowHeight, 4, 4);
            }

            private void PaintWeek()
            {
                var household = game.household;
                var entry = household.ShowEntry;
                var today = household.ShowToday.Day;
                for (var i = 0; i < days.Length; i++)
                {
                    var done = entry.HasPerformed(i);
                    days[i].color = done ? Fern : i == today ? Honey : i < today ? Mist : Paper;
                    dayTicks[i].SetActive(done);
                    dayNames[i].text = done ? string.Empty : DayLetters[i];
                    dayNames[i].color = i < today ? WithAlpha(Ink, 0.35f) : Ink;
                }

                ends.text = game.ShowEnds();
            }

            private void Go()
            {
                if (game.household.ShowIsOver)
                {
                    game.TakeRibbon();
                    return;
                }

                if (game.household.CanPerform(chosen) != ShowWait.None)
                {
                    Show();
                    return;
                }

                mode = Mode.Stage;
                (turn, marks, move, moving, scored) = (0, 0, -1, false, null);
                foreach (var mark in marksWon)
                    SetArt(mark, "StarEmpty");
                Paint();
                page.ScrollToTop();
                NextMove();
            }

            private void NextMove()
            {
                clock = 0;
                moving = false;
                command.text = Moves[turn];
                timing.MoveZone(random);
                timing.Sweep(0);
                now.interactable = true;
                now.Select();
            }

            private void Tap()
            {
                if (mode != Mode.Stage || moving || scored != null)
                    return;
                var got = timing.InMiddle ? 2 : timing.InZone ? 1 : 0;
                marks += got;
                SetArt(marksWon[turn], got > 0 ? "Star" : "StarEmpty");
                marksWon[turn].rectTransform.localScale = Vector3.one * (got == 2 ? 1.3f : 1);
                (move, moveAt, caught, moving) = (turn, Time.unscaledTime, got > 0, true);
                Shout(got == 2 ? "Perfect!" : got == 1 ? "Good!" : "Oops!");
                if (got > 0)
                    Throw(got == 2 ? 9 : 4, got == 2 ? "Star" : "Heart");
                Sfx(got == 2 ? "star" : got == 1 ? "chime" : "pop", 0.8f);
                now.interactable = false;
            }

            private void Shout(string words)
            {
                shout.text = words;
                shoutAt = Time.unscaledTime;
            }

            private void Score()
            {
                scored = game.FinishShowTurn(chosen, marks);
                if (scored == null)
                {
                    var why = Feedback.text;
                    Show();
                    Feedback.text = why;
                    return;
                }

                pointsAt = Time.unscaledTime;
                command.text = marks == RibbonShow.MostMarks ? "Bravo! Bravo!" : marks >= RibbonShow.Goes ? "What a show!" : "They clap!";
                Shout("+0");
                Throw(16, "Heart");
                Sfx("levelup", 0.9f);
            }

            // The points are on the board: the places move to where they are now.
            private void ToBoard()
            {
                var before = scored.PlaceBefore;
                var place = scored.Place;
                scored = null;
                mode = Mode.Board;
                move = -1;
                shout.text = string.Empty;
                var was = board;
                board = game.household.ShowBoard;
                // As the places were: the first time it comes in from below the last.
                if (was == null)
                    foreach (var row in rows)
                        row.At = -1;
                Paint();
                PlaceRow(rows[0], RowsTop + ((before ?? rows.Length + 1) - 1) * RowStep);
                page.ScrollToTop();
                var name = game.household.Show.Entry.Name;
                Feedback.text = before == null ? $"{name} is in the show: {Ordinal(place)}!" : place < before ? $"Up to {Ordinal(place)}!" : place == 1 ? $"{name} stays 1st!" : $"{name} is {Ordinal(place)}.";
                if (before == null || place < before)
                    Sfx("star");
                head.Close.Select();
            }

            private void Throw(int count, string art)
            {
                for (var i = 0; i < count; i++)
                {
                    var piece = ArtAt("Thrown", stage, art, new Vector2(0.5f, 0), new Vector2(0, 170), UnityEngine.Random.Range(34, 62)).rectTransform;
                    var angle = Mathf.PI * (0.12f + 0.76f * (i + 0.5f) / count);
                    flying.Add((piece, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * UnityEngine.Random.Range(330, 520)));
                }
            }

            private void ClearFlying()
            {
                foreach (var (rect, _) in flying)
                    if (rect != null)
                        UnityEngine.Object.Destroy(rect.gameObject);
                flying.Clear();
            }

            // The pet as a turn, a height over the boards, and a stretch.
            private void Pose((float Turn, float Up, Vector2 Size) pose)
            {
                var size = pose.Size == Vector2.zero ? Vector2.one : pose.Size;
                pet.rectTransform.localRotation = Quaternion.Euler(0, 0, pose.Turn);
                pet.rectTransform.localScale = new Vector3(size.x, size.y, 1);
                pet.rectTransform.anchoredPosition = new Vector2(0, (floats ? 120 : 62) + pose.Up);
            }

            public void Tick(float time, float delta)
            {
                if (!Root.activeInHierarchy)
                    return;
                page.Tick();
                // Midnight came while it was open, or its pet came home.
                if (mode != Mode.Stage && (shownOn != game.household.ShowToday || shownWait != game.household.CanPerform(chosen)))
                    Show(false);

                var t = (time - moveAt) / 0.75f;
                var idle = (floats ? 2f : 0) * Mathf.Sin(time * 1.6f);
                if (move >= 0 && t < 1)
                {
                    var wave = Mathf.Sin(Mathf.PI * t);
                    if (!caught)
                        Pose((9 * Mathf.Sin(t * 26) * (1 - t), 0, Vector2.one));
                    else if (move == 0)
                        Pose((0, 80 * wave, new Vector2(1 - 0.07f * wave, 1 + 0.1f * wave)));
                    else if (move == 1)
                    {
                        // (never quite edge on, where there would be nothing to see)
                        var side = Mathf.Cos(t * Mathf.PI * 4);
                        Pose((0, 34 * wave, new Vector2(Mathf.Abs(side) < 0.15f ? 0.15f : side, 1)));
                    }
                    else
                        Pose((-17 * wave, 0, new Vector2(1 + 0.05f * wave, 1 - 0.09f * wave)));
                }
                else
                {
                    // It breathes, and hops while the points are counted.
                    var breath = Mathf.Sin(time * 2.4f);
                    var hop = scored != null ? 40 * Mathf.Abs(Mathf.Sin((time - pointsAt) * 5)) : 0;
                    Pose((idle, hop + (floats ? 8 * breath : 0), new Vector2(1 - 0.008f * breath, 1 + 0.012f * breath)));
                }

                for (var i = flying.Count - 1; i >= 0; i--)
                {
                    var (rect, speed) = flying[i];
                    speed.y -= 520 * delta;
                    rect.anchoredPosition += speed * delta;
                    flying[i] = (rect, speed);
                    if (speed.y > -330)
                        continue;
                    UnityEngine.Object.Destroy(rect.gameObject);
                    flying.RemoveAt(i);
                }

                if (shout.text.Length > 0)
                {
                    var age = time - shoutAt;
                    var k = Mathf.Clamp01(age / 0.3f) - 1;
                    shout.rectTransform.localScale = Vector3.one * Mathf.Max(0.01f, 1 + 2.7f * k * k * k + 1.7f * k * k);
                    if (scored == null && age > MoveTime)
                        shout.text = string.Empty;
                }

                if (mode == Mode.Stage)
                    Perform(time, delta);
                else if (mode == Mode.Board)
                    TickBoard(delta);
            }

            private void Perform(float time, float delta)
            {
                if (scored != null)
                {
                    var t = Mathf.Clamp01((time - pointsAt) / 1.1f);
                    shout.text = "+" + Number((long)Math.Round(scored.Points * (1 - Math.Pow(1 - t, 3))));
                    if (time - pointsAt >= PointsTime)
                        ToBoard();
                    return;
                }

                if (!moving)
                {
                    clock += delta;
                    timing.Sweep(clock * (0.72f + turn * 0.16f));
                    return;
                }

                if (time - moveAt < MoveTime)
                    return;
                if (++turn < RibbonShow.Goes)
                    NextMove();
                else
                    Score();
            }

            private void TickBoard(float delta)
            {
                foreach (var row in rows)
                {
                    if (row.At != row.To)
                        PlaceRow(row, Mathf.MoveTowards(row.At, row.To, Mathf.Max(90, Mathf.Abs(row.To - row.At) * 5) * delta));
                }

                // One face a frame.
                var rivals = board.Where(place => !place.IsOurs).OrderBy(place => place.Rival.Name, StringComparer.Ordinal).ToList();
                for (var i = 0; i < rows.Length; i++)
                {
                    if (rows[i].Drawn)
                        continue;
                    rows[i].Drawn = true;
                    rows[i].Face.ShowPet(i == 0 ? game.ShowPicture(game.household.Show.Entry) : game.ShowPicture(rivals[i - 1].Rival));
                    break;
                }
            }
        }
    }
}
