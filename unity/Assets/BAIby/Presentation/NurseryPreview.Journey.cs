using System;
using System.Collections.Generic;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // The Journey (docs/ui-and-progression-plan.md, slice 5): the days-in-a-row streak as a week of seven dots (day 7
    // pays 30 stars), and seven badges with bronze, silver and gold tiers, each with its count, a bar to the next tier
    // and a Claim button when one is reached. Opened from Today's goals; the star pill shows a dot while a badge waits.
    public sealed partial class NurseryPreview
    {
        private JourneyPanel journeyPanel;
        private HouseholdView journeyReturn = HouseholdView.Home;

        private void BuildJourney()
        {
            journeyPanel = new JourneyPanel(Tray("Journey Panel", false, JourneyPanel.Height), CloseJourney, ClaimBadge);
            dreamHomePage = new DreamHomePage(journeyPanel.HomePage, TapHomeArea);
            shelterPage = new ShelterPage(journeyPanel.RescuePage, StartShelterVisit);
        }

        private void ShowJourney() => ShowJourney(-1);

        // Opens the Journey on a page (-1: on whatever is waiting).
        private void ShowJourney(int page)
        {
            if (household == null)
                return;
            if (view != HouseholdView.Badges)
                journeyReturn = view == HouseholdView.Goals ? goalsReturn : view;
            view = HouseholdView.Badges;
            ApplyHouseholdView();
            journeyPanel.Root.SetActive(true);
            // Straight to what is waiting: a badge to claim first, else a room to build.
            journeyPanel.ShowPage(page >= 0 ? page : Journey.Claimable(household.Journey) == 0 && household.HomeBuildable.HasValue ? 3 : 0);
            journeyPanel.Show(household.Journey, PetCareDays.DayNumber(household.Now));
            dreamHomePage.Feedback.text = "";
            shelterPage.Feedback.text = "";
            ShowDreamHome();
            ShowShelter();
            journeyPanel.ShowShelves(Shelves());
            journeyPanel.ShowLives(Lives());
        }

        // The collection: what the household has gathered, against everything there is to find.
        private List<JourneyPanel.Shelf> Shelves()
        {
            var gifts = new HashSet<PetGift>();
            foreach (var companion in household.Companions)
                foreach (var gift in household.GiftsFrom(companion.Slot))
                    gifts.Add(gift);
            var medals = 0;
            foreach (var kind in Journey.Kinds)
                medals += household.Journey.ClaimedOf(kind);
            var levels = 0;
            foreach (var item in Upgrades.All)
                levels += household.Upgrade(item);
            return new List<JourneyPanel.Shelf>
            {
                new JourneyPanel.Shelf { Title = "Medals", Have = medals, Total = Journey.Kinds.Count * Journey.Tiers },
                new JourneyPanel.Shelf { Title = "Upgrade levels", Have = levels, Total = Upgrades.All.Count * Upgrades.MaxLevel },
                new JourneyPanel.Shelf { Title = "Star Shop looks", Have = household.ShopOwned.Count, Total = StarShop.Items.Count },
                new JourneyPanel.Shelf { Title = "Colour palettes", Have = household.Palettes.Count, Total = Drops.PaletteCoats.Count },
                new JourneyPanel.Shelf { Title = "Pet gifts", Have = gifts.Count, Total = Enum.GetValues(typeof(PetGift)).Length - 1 },
                new JourneyPanel.Shelf { Title = "Keepsakes", Have = household.Keepsakes.Count, Total = 0 },
            };
        }

        // Every awake, readable companion's life path, in household order.
        private List<JourneyPanel.Life> Lives()
        {
            var lives = new List<JourneyPanel.Life>();
            foreach (var companion in household.Companions)
            {
                if (lives.Count >= 4 || !companion.IsReadable)
                    continue;
                if (companion.IsPet && household.PreviewPetState(companion.Slot) is PetState pet)
                {
                    var index = LifeStages.PetIndex(pet);
                    lives.Add(new JourneyPanel.Life { Name = companion.Name, Stages = LifeStages.Pet, Index = index, Next = LifeStages.PetNext(index) });
                }
                else if (household.PreviewState(companion.Slot) is BabyState baby)
                {
                    var index = LifeStages.BabyIndex(baby, household.PathOf(companion.Slot) != LifePath.None);
                    lives.Add(new JourneyPanel.Life { Name = companion.Name, Stages = LifeStages.Baby, Index = index, Next = LifeStages.BabyNext(index) });
                }
            }

            return lives;
        }

        private void CloseJourney()
        {
            journeyPanel.Root.SetActive(false);
            var back = journeyReturn;
            journeyReturn = HouseholdView.Home;
            ReturnTo(back);
        }

        private void ClaimBadge(BadgeKind kind)
        {
            int stars;
            try
            {
                stars = household.ClaimBadge(kind);
            }
            catch (Exception error)
            {
                ReportFailure(error, "That badge couldn't be saved. Please try again.");
                return;
            }

            if (stars > 0)
            {
                FloatHearts(8, "Star");
                Sfx("levelup", 0.8f);
                journeyPanel.Feedback.text = $"{Journey.Title(kind)}: +{stars} stars!";
                ShowProgressNews();
            }

            journeyPanel.Show(household.Journey, PetCareDays.DayNumber(household.Now));
            UpdateStarPill();
        }

        private sealed class JourneyPanel
        {
            public const float Height = 1010;
            private const float TabsTop = 78;
            private const float StreakTop = 150;
            private const float BadgeTop = 322;
            private const float BadgeRow = 86;
            private static readonly Color Bronze = Hex(0xD9A066);
            private static readonly Color Silver = Hex(0xB8C2CC);
            private static readonly Color Gold = Hex(0xE5B94A);

            private readonly Text streakLine;
            private readonly Image[] dots = new Image[Journey.StreakBonusDay];
            private readonly Text[] titles;
            private readonly Text[] counts;
            private readonly RectTransform[] fills;
            private readonly Image[][] medals;
            private readonly Button[] claims;

            private static readonly string[] PageNames = { "Badges", "Album", "Path", "Home", "Rescue" };
            private readonly RectTransform[] pages = new RectTransform[5];
            private readonly Image[] tabGrounds = new Image[5];
            private readonly Text[] tabLabels = new Text[5];
            private readonly Image[] shelfFills = new Image[6];
            private readonly RectTransform[] shelfBars = new RectTransform[6];
            private readonly Text[] shelfTitles = new Text[6];
            private readonly Text[] shelfCounts = new Text[6];
            private readonly GameObject[] lifeRows = new GameObject[4];
            private readonly Text[] lifeNames = new Text[4];
            private readonly Text[] lifeNext = new Text[4];
            private readonly Image[][] lifeDots = new Image[4][];
            private int page;

            public GameObject Root { get; }
            public Text Feedback { get; }
            public RectTransform HomePage => pages[3];
            public RectTransform RescuePage => pages[4];

            public JourneyPanel(RectTransform content, Action close, Action<BadgeKind> claim)
            {
                Root = content.parent.gameObject;
                // Five pages under a segmented control: badges and the streak, the collection album, each life path, the dream
                // home and the rescue center.
                var tabs = Box("Journey Tabs", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(tabs, 0, 1, TabsTop, TabsTop + 60, 3, 3);
                SoftShapes.Radius(Surface(tabs, Mist), Px(16));
                for (var i = 0; i < PageNames.Length; i++)
                {
                    var index = i;
                    var cell = Box(PageNames[i] + " Page Tab", tabs, new Vector2(i / (float)PageNames.Length, 0),
                        new Vector2((i + 1) / (float)PageNames.Length, 1),
                        new Vector2(5, 5), new Vector2(-5, -5));
                    tabGrounds[i] = Surface(cell, Paper);
                    tabGrounds[i].raycastTarget = true;
                    SoftShapes.Radius(tabGrounds[i], Px(12));
                    var button = cell.gameObject.AddComponent<Button>();
                    button.targetGraphic = tabGrounds[i];
                    button.colors = Pressable();
                    button.onClick.AddListener(() => ShowPage(index));
                    tabLabels[i] = Label("Label", cell, PageNames[i], 22, Secondary, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one,
                        Vector2.zero, FontStyle.Bold);
                    pages[i] = Box(PageNames[i] + " Page", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                }

                BuildShelf(pages[1]);
                BuildLife(pages[2]);
                var badges = pages[0];
                var heading = Label("Journey Heading", content, "Journey", 38, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one,
                    Vector2.zero, FontStyle.Bold);
                PlaceFromTop(heading.rectTransform, 0, 0.72f, 10, 70);
                var done = ActionButton("Close journey", content, 0.73f, 1, 0, 0, close, Mist, Ink);
                done.GetComponentInChildren<Text>().text = "Done";
                PlaceFromTop((RectTransform)done.transform, 0.73f, 1, 12, 70, 3, 3);
                SoftShapes.Round(done.image, 1f);

                // The streak: a butter card with the run and a week of dots.
                var streak = Box("Journey Streak", badges, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(streak, 0, 1, StreakTop, StreakTop + 158, 3, 3);
                SoftShapes.Radius(Surface(streak, Butter), Px(18));
                streakLine = Label("Streak Line", streak, "", 25, ButterInk, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                FitText(streakLine, 16, 25);
                streakLine.rectTransform.anchorMin = new Vector2(0, 1);
                streakLine.rectTransform.offsetMin = new Vector2(22, -64);
                streakLine.rectTransform.offsetMax = new Vector2(-22, -12);
                for (var i = 0; i < dots.Length; i++)
                {
                    var dot = Box("Day " + (i + 1), streak, new Vector2((i + 0.5f) / dots.Length, 0), new Vector2((i + 0.5f) / dots.Length, 0),
                        new Vector2(-26, 22), new Vector2(26, 74));
                    dots[i] = Surface(dot, new Color(1, 1, 1, 0.7f));
                    SoftShapes.Disc(dots[i]);
                    Label("Day", dot, (i + 1).ToString(), 20, ButterInk, TextAnchor.MiddleCenter,
                        Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                }

                var kinds = Journey.Kinds;
                titles = new Text[kinds.Count];
                counts = new Text[kinds.Count];
                fills = new RectTransform[kinds.Count];
                medals = new Image[kinds.Count][];
                claims = new Button[kinds.Count];
                for (var i = 0; i < kinds.Count; i++)
                {
                    var kind = kinds[i];
                    var top = BadgeTop + i * BadgeRow;
                    var row = Box("Badge " + kind, badges, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    PlaceFromTop(row, 0, 1, top, top + BadgeRow - 8, 3, 3);
                    SoftShapes.Radius(Surface(row, Mist), Px(16));
                    // Progress to the next tier: a thin bar under the count.
                    var track = Box("Track", row, Vector2.zero, new Vector2(0.7f, 0), new Vector2(104, 8), new Vector2(-8, 16));
                    SoftShapes.Pill(Surface(track, Divider));
                    fills[i] = Box("Fill", track, Vector2.zero, new Vector2(0, 1), Vector2.zero, Vector2.zero);
                    SoftShapes.Pill(Surface(fills[i], Fern));
                    medals[i] = new Image[Journey.Tiers];
                    for (var t = 0; t < Journey.Tiers; t++)
                    {
                        var medal = Box("Medal " + t, row, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(16 + t * 26, -11),
                            new Vector2(16 + t * 26 + 22, 11));
                        medals[i][t] = Surface(medal, Divider);
                        SoftShapes.Disc(medals[i][t]);
                    }

                    titles[i] = Label("Title", row, Journey.Title(kind), 24, Ink, TextAnchor.LowerLeft, Vector2.zero, Vector2.one, Vector2.zero,
                        FontStyle.Bold);
                    FitText(titles[i], 16, 24);
                    titles[i].rectTransform.anchorMin = new Vector2(0, 0.5f);
                    titles[i].rectTransform.anchorMax = new Vector2(0.7f, 1);
                    titles[i].rectTransform.offsetMin = new Vector2(104, 0);
                    titles[i].rectTransform.offsetMax = new Vector2(0, -6);
                    counts[i] = Label("Count", row, "", 19, Secondary, TextAnchor.UpperLeft, Vector2.zero, Vector2.one, Vector2.zero);
                    FitText(counts[i], 13, 19);
                    counts[i].rectTransform.anchorMax = new Vector2(0.7f, 0.5f);
                    counts[i].rectTransform.offsetMin = new Vector2(104, 16);
                    counts[i].rectTransform.offsetMax = new Vector2(0, -2);
                    var which = kind;
                    claims[i] = ActionButton("Claim " + kind, row, 0.72f, 1, 0, 0, () => claim(which), Fern, Color.white);
                    var rect = (RectTransform)claims[i].transform;
                    rect.anchorMin = new Vector2(0.72f, 0.5f);
                    rect.anchorMax = new Vector2(1, 0.5f);
                    rect.offsetMin = new Vector2(0, -28);
                    rect.offsetMax = new Vector2(-12, 28);
                    SoftShapes.Round(claims[i].image, 1f);
                }

                Feedback = Label("Journey Feedback", content, "", 22, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(Feedback, 15, 22);
                var feedbackTop = BadgeTop + kinds.Count * BadgeRow;
                PlaceFromTop(Feedback.rectTransform, 0, 1, feedbackTop, feedbackTop + 50);
                ShowPage(0);
                Root.SetActive(false);
            }

            public void ShowPage(int index)
            {
                page = index;
                for (var i = 0; i < PageNames.Length; i++)
                {
                    pages[i].gameObject.SetActive(i == page);
                    tabGrounds[i].color = i == page ? Paper : new Color(1, 1, 1, 0);
                    tabLabels[i].color = i == page ? FernDeep : Secondary;
                }

                Feedback.gameObject.SetActive(page == 0);
            }

            // The collection: six shelves in two columns, each with its count and a bar.
            private void BuildShelf(RectTransform root)
            {
                for (var i = 0; i < shelfTitles.Length; i++)
                {
                    var column = i % 2;
                    var top = StreakTop + i / 2 * 176;
                    var tile = Box("Shelf " + i, root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    PlaceFromTop(tile, column * 0.5f, (column + 1) * 0.5f, top, top + 160, column == 0 ? 3 : 8, column == 0 ? 8 : 3);
                    shelfFills[i] = Surface(tile, Mist);
                    SoftShapes.Radius(shelfFills[i], Px(18));
                    shelfTitles[i] = Label("Title", tile, "", 26, Ink, TextAnchor.UpperLeft, Vector2.zero, Vector2.one, Vector2.zero,
                        FontStyle.Bold);
                    FitText(shelfTitles[i], 17, 26);
                    shelfTitles[i].rectTransform.offsetMin = new Vector2(20, 60);
                    shelfTitles[i].rectTransform.offsetMax = new Vector2(-16, -18);
                    shelfCounts[i] = Label("Count", tile, "", 34, Ink, TextAnchor.LowerLeft, Vector2.zero, Vector2.one, Vector2.zero,
                        FontStyle.Bold);
                    shelfCounts[i].rectTransform.offsetMin = new Vector2(20, 34);
                    shelfCounts[i].rectTransform.offsetMax = new Vector2(-16, -60);
                    var track = Box("Track", tile, Vector2.zero, new Vector2(1, 0), new Vector2(20, 18), new Vector2(-20, 28));
                    SoftShapes.Pill(Surface(track, new Color(1, 1, 1, 0.8f)));
                    shelfBars[i] = Box("Fill", track, Vector2.zero, new Vector2(0, 1), Vector2.zero, Vector2.zero);
                    SoftShapes.Pill(Surface(shelfBars[i], Fern));
                }
            }

            // Life paths: a row for each companion, its stages as dots and what comes next.
            private void BuildLife(RectTransform root)
            {
                for (var i = 0; i < lifeRows.Length; i++)
                {
                    var top = StreakTop + i * 150;
                    var row = Box("Life " + i, root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    PlaceFromTop(row, 0, 1, top, top + 138, 3, 3);
                    SoftShapes.Radius(Surface(row, Mist), Px(18));
                    lifeRows[i] = row.gameObject;
                    lifeNames[i] = Label("Name", row, "", 26, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                    FitText(lifeNames[i], 17, 26);
                    lifeNames[i].rectTransform.anchorMin = new Vector2(0, 1);
                    lifeNames[i].rectTransform.offsetMin = new Vector2(20, -52);
                    lifeNames[i].rectTransform.offsetMax = new Vector2(-16, -10);
                    lifeNext[i] = Label("Next", row, "", 20, Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero);
                    FitText(lifeNext[i], 14, 20);
                    lifeNext[i].rectTransform.anchorMax = new Vector2(1, 0);
                    lifeNext[i].rectTransform.offsetMin = new Vector2(20, 8);
                    lifeNext[i].rectTransform.offsetMax = new Vector2(-16, 40);
                    lifeDots[i] = new Image[LifeStages.Baby.Count];
                    for (var d = 0; d < lifeDots[i].Length; d++)
                    {
                        var dot = Box("Stage " + d, row, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, Vector2.zero);
                        lifeDots[i][d] = Surface(dot, Divider);
                        SoftShapes.Disc(lifeDots[i][d]);
                    }
                }
            }

            // One entry on the collection's shelves.
            public struct Shelf
            {
                public string Title;
                public int Have;
                public int Total;
            }

            // One companion's life path.
            public struct Life
            {
                public string Name;
                public IReadOnlyList<string> Stages;
                public int Index;
                public string Next;
            }

            public void ShowShelves(IReadOnlyList<Shelf> shelves)
            {
                for (var i = 0; i < shelfTitles.Length; i++)
                {
                    var has = i < shelves.Count;
                    shelfFills[i].gameObject.SetActive(has);
                    if (!has)
                        continue;
                    var shelf = shelves[i];
                    shelfTitles[i].text = shelf.Title;
                    shelfCounts[i].text = shelf.Total > 0 ? $"{shelf.Have} of {shelf.Total}" : shelf.Have.ToString();
                    var share = shelf.Total > 0 ? Mathf.Clamp01((float)shelf.Have / shelf.Total) : shelf.Have > 0 ? 1 : 0;
                    shelfBars[i].anchorMax = new Vector2(share, 1);
                    shelfBars[i].gameObject.SetActive(share > 0.02f);
                    shelfFills[i].color = shelf.Total > 0 && shelf.Have >= shelf.Total ? FernSoft : Mist;
                }
            }

            public void ShowLives(IReadOnlyList<Life> lives)
            {
                for (var i = 0; i < lifeRows.Length; i++)
                {
                    var has = i < lives.Count;
                    lifeRows[i].SetActive(has);
                    if (!has)
                        continue;
                    var life = lives[i];
                    lifeNames[i].text = $"{life.Name} · {life.Stages[life.Index]}";
                    lifeNext[i].text = life.Next;
                    var width = ((RectTransform)lifeRows[i].transform).rect.width;
                    if (width <= 0)
                        width = 640;
                    var count = life.Stages.Count;
                    var step = (width - 60) / Mathf.Max(1, count - 1);
                    for (var d = 0; d < lifeDots[i].Length; d++)
                    {
                        var shown = d < count;
                        lifeDots[i][d].gameObject.SetActive(shown);
                        if (!shown)
                            continue;
                        var size = d == life.Index ? 30f : 20f;
                        var rect = lifeDots[i][d].rectTransform;
                        rect.sizeDelta = new Vector2(size, size);
                        rect.anchoredPosition = new Vector2(30 + d * step, -4);
                        lifeDots[i][d].color = d < life.Index ? Fern : d == life.Index ? EnergyRing : Divider;
                    }
                }
            }

            public void Show(JourneyRecord record, long today)
            {
                var run = Journey.RunOn(record, today);
                streakLine.text = run > 0
                    ? $"{run} {(run == 1 ? "day" : "days")} in a row · best {record.Best}. Day 7 brings {Journey.StreakBonusStars} stars!"
                    : $"Care for anyone today to start a streak · best {record.Best}";
                var filled = Journey.WeekDots(record, today);
                for (var i = 0; i < dots.Length; i++)
                    dots[i].color = i < filled ? Gold : new Color(1, 1, 1, 0.7f);

                for (var i = 0; i < Journey.Kinds.Count; i++)
                {
                    var kind = Journey.Kinds[i];
                    var reached = Journey.Reached(record, kind);
                    var count = record.CountOf(kind);
                    var target = Journey.Target(kind, reached < Journey.Tiers ? reached : Journey.Tiers - 1);
                    var from = reached == 0 ? 0 : Journey.Target(kind, reached - 1);
                    var share = reached >= Journey.Tiers ? 1f : Mathf.Clamp01((float)(count - from) / Math.Max(1, target - from));
                    fills[i].anchorMax = new Vector2(share, 1);
                    fills[i].gameObject.SetActive(share > 0.04f);
                    counts[i].text = reached >= Journey.Tiers
                        ? $"{count} {Journey.Counting(kind)} · gold!"
                        : $"{count} / {target} {Journey.Counting(kind)}";
                    for (var t = 0; t < Journey.Tiers; t++)
                        medals[i][t].color = t < record.ClaimedOf(kind) ? (t == 0 ? Bronze : t == 1 ? Silver : Gold)
                            : t < reached ? WithAlpha(t == 0 ? Bronze : t == 1 ? Silver : Gold, 0.45f) : Divider;
                    var can = Journey.CanClaim(record, kind);
                    claims[i].gameObject.SetActive(can);
                    if (can)
                        claims[i].GetComponentInChildren<Text>().text = $"Claim +{Journey.TierStars[record.ClaimedOf(kind)]}";
                }
            }
        }
    }
}
