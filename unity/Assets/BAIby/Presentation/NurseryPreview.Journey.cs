using System;
using System.Collections.Generic;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // The Journey (docs/ui-and-progression-plan.md, slice 5): everything the household collects and works toward, on one page
    // with five tabs. Badges (the days-in-a-row streak and seven medals), the sticker album, each one's path, the dream home
    // and Little Paws Rescue. The menu shows a dot while a badge or a room is ready.
    public sealed partial class NurseryPreview
    {
        private JourneyPanel journeyPanel;
        private HouseholdView journeyReturn = HouseholdView.Home;

        private void BuildJourney()
        {
            journeyPanel = new JourneyPanel(new Page("Journey Panel", pageLayer, "Journey Feedback", JourneyPanel.HeaderHeight), CloseJourney,
                ShowGoals, ClaimBadge);
            dreamHomePage = new DreamHomePage(journeyPanel.HomePage, TapHomeArea, ShowRoad);
            shelterPage = new ShelterPage(journeyPanel.RescuePage, StartShelterVisit);
            trailMap = new TrailMap(journeyPanel.PathPage, text => journeyPanel.Feedback.text = text, () => journeyPanel.Fit(2, trailMap.Height));
            album = new StickerAlbum(journeyPanel.AlbumPage, text => journeyPanel.Feedback.text = text);
        }

        private void ShowJourney() => ShowJourney(-1);

        // Opens the Journey on a tab (-1: on whatever is waiting).
        private void ShowJourney(int page) => ShowJourney(page, WayBack());

        private void ShowJourney(int page, HouseholdView back)
        {
            if (household == null)
                return;
            journeyReturn = back;
            view = HouseholdView.Badges;
            ApplyHouseholdView();
            // Straight to what is waiting: a badge to claim first, else a room to build.
            journeyPanel.ShowPage(page >= 0 ? page : Journey.Claimable(household.Journey) == 0 && household.HomeBuildable.HasValue ? 3 : 0);
            ShowBadges();
            // The dream home opens on what to do next for the room being worked toward.
            var aim = GoalTarget(household.HomeBuilt, household.GoalsMet);
            dreamHomePage.Tip.text = aim.HasValue ? AreaTip(aim.Value.Area, household.HomeBuilt, household.GoalsMet) : "";
            ShowDreamHome();
            ShowShelter();
            album.Show(AlbumPages());
            trailMap.Show(Trails());
            journeyPanel.Fit(1, StickerAlbum.Height);
            journeyPanel.Fit(3, DreamHomePage.Height);
            journeyPanel.Fit(4, shelterPage.Height);
        }

        private void ShowBadges()
        {
            journeyPanel.Show(household.Journey, PetCareDays.DayNumber(household.Now), household.Progress.Stars,
                journeyReturn != HouseholdView.Home);
            UpdateMenuDots();
        }

        private void CloseJourney()
        {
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

            ShowBadges();
            UpdateStarPill();
        }

        private sealed class JourneyPanel
        {
            private const float TabsHeight = 112;
            public const float HeaderHeight = PageHead.Bottom + TabsHeight + 22;

            private static readonly (string Name, string Label, string Icon)[] Tabs =
            {
                ("Badges Page Tab", "Badges", "Medal"), ("Album Page Tab", "Album", "Album"), ("Path Page Tab", "Paths", "Path"),
                ("Home Page Tab", "House", "HomeAdd"), ("Rescue Page Tab", "Rescue", "Paw")
            };

            private static readonly string[] Titles = { "Badges", "Sticker album", "Life paths", "Dream home", "Little Paws" };

            private readonly Page page;
            private readonly PageHead head;
            private readonly TabBar tabs;
            private readonly RectTransform[] pages = new RectTransform[Tabs.Length];
            private readonly float[] heights = new float[Tabs.Length];
            private readonly StreakCard streak;
            private readonly List<BadgeCard> badges = new List<BadgeCard>();
            private int shown;

            public GameObject Root => page.Root;
            public Text Feedback => page.Feedback;
            // The tab on show.
            public int Shown => shown;
            public RectTransform AlbumPage => pages[1];
            public RectTransform PathPage => pages[2];
            public RectTransform HomePage => pages[3];
            public RectTransform RescuePage => pages[4];

            public JourneyPanel(Page page, Action close, Action goals, Action<BadgeKind> claim)
            {
                this.page = page;
                head = new PageHead("Journey Heading", page.Header, "Close journey", close, goals);
                tabs = new TabBar("Journey Tabs", page.Header, Tabs, tab =>
                {
                    Clicked();
                    ShowPage(tab);
                }, 25);
                tabs.PlaceInHeader(PageHead.Bottom, TabsHeight);

                for (var i = 0; i < Tabs.Length; i++)
                    pages[i] = Box(Tabs[i].Name.Replace(" Tab", string.Empty), page.Content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

                streak = new StreakCard(pages[0]);
                foreach (var kind in Journey.Kinds)
                    badges.Add(new BadgeCard(kind, pages[0], claim));
                var rows = (badges.Count + 1) / 2;
                heights[0] = 8 + StreakCard.Height + 24 + rows * (BadgeCard.Height + 26);
                ShowPage(0);
            }

            public void ShowPage(int index)
            {
                shown = index;
                for (var i = 0; i < pages.Length; i++)
                    pages[i].gameObject.SetActive(i == index);
                tabs.Show(index);
                head.Title.text = Titles[index];
                page.Feedback.text = string.Empty;
                page.SetHeight(heights[index]);
                page.ScrollToTop();
            }

            // How tall a tab's content turned out.
            public void Fit(int index, float height)
            {
                heights[index] = height;
                if (index == shown)
                    page.SetHeight(height);
            }

            public void Tick() => page.Tick();

            public void Show(JourneyRecord record, long today, int stars, bool canClose)
            {
                head.Show(stars, canClose);
                tabs.SetDot(0, Journey.Claimable(record) > 0);
                streak.Show(record, today);
                // What can be claimed comes first.
                var place = 0;
                foreach (var ready in new[] { true, false })
                {
                    foreach (var badge in badges)
                    {
                        if (Journey.CanClaim(record, badge.Kind) != ready)
                            continue;
                        badge.Show(record);
                        badge.Place(place % 2, 8 + StreakCard.Height + 24 + place / 2 * (BadgeCard.Height + 26));
                        place++;
                    }
                }
            }

            public void SetRoomReady(bool ready) => tabs.SetDot(3, ready);
        }

        // Days in a row: seven discs, the last one a present.
        private sealed class StreakCard
        {
            public const float Height = 236;

            private readonly Text title;
            private readonly Text detail;
            private readonly Image[] discs = new Image[Journey.StreakBonusDay];
            private readonly Image[] ticks = new Image[Journey.StreakBonusDay];
            private readonly GameObject[] marks = new GameObject[Journey.StreakBonusDay];

            public StreakCard(RectTransform page)
            {
                var card = Box("Journey Streak", page, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(card, 0, 1, 8, 8 + Height);
                SoftShapes.Radius(Surface(card, Butter), Px(22));
                ArtAt("Streak Art", card, "Calendar", Vector2.up, new Vector2(74, -72), 104);
                title = Label("Streak Line", card, "", 37, Ink, TextAnchor.LowerLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(title, 26, 37);
                PlaceFromTop(title.rectTransform, 0, 1, 18, 70, 142, 24);
                detail = Label("Streak Detail", card, "", 26, Secondary, TextAnchor.UpperLeft, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(detail, 21, 26);
                PlaceFromTop(detail.rectTransform, 0, 1, 72, 120, 142, 24);
                for (var i = 0; i < discs.Length; i++)
                {
                    var at = new Vector2(24 + (StackWidth - 48) * (i + 0.5f) / discs.Length, 62);
                    var disc = Box("Day " + (i + 1), card, Vector2.zero, Vector2.zero, at - Vector2.one * 36, at + Vector2.one * 36);
                    discs[i] = Surface(disc, Paper);
                    SoftShapes.Disc(discs[i]);
                    Edge(discs[i]);
                    marks[i] = i == discs.Length - 1
                        ? ArtAt("Present", disc, "Present", new Vector2(0.5f, 0.5f), Vector2.zero, 52).gameObject
                        : Label("Day", disc, (i + 1).ToString(), 30, Secondary, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one,
                            Vector2.zero, FontStyle.Bold).gameObject;
                    ticks[i] = IconAt("Check", disc, "Check", Ink, new Vector2(0.5f, 0.5f), Vector2.zero, 44);
                }
            }

            public void Show(JourneyRecord record, long today)
            {
                var run = Journey.RunOn(record, today);
                title.text = run > 1 ? $"{run} days in a row" : run == 1 ? "Day 1 of a new streak" : "Start a streak today";
                detail.text = $"Day {Journey.StreakBonusDay} brings {Journey.StreakBonusStars} stars" +
                    (record.Best > Math.Max(1, run) ? $" · best run {record.Best} days" : string.Empty);
                var filled = Journey.WeekDots(record, today);
                for (var i = 0; i < discs.Length; i++)
                {
                    var done = i < filled;
                    discs[i].color = done ? Honey : Paper;
                    marks[i].SetActive(!done);
                    ticks[i].enabled = done;
                }
            }
        }

        // One badge: a medal in the colour of the tier held, how far the next one is, and Claim once it is reached.
        private sealed class BadgeCard
        {
            public const float Height = 306;
            private const float Medal = 128;
            private static readonly Color[] Tiers = { Hex(0xE8AE7A), Hex(0xD3DEE8), Honey };

            private readonly RectTransform root;
            private readonly Image ground;
            private readonly Image ring;
            private readonly Image[] ribbons = new Image[2];
            private readonly Text detail;
            private readonly Image fill;
            private readonly Button claim;
            private readonly Text claimLabel;

            public BadgeKind Kind { get; }

            public BadgeCard(BadgeKind kind, RectTransform page, Action<BadgeKind> take)
            {
                Kind = kind;
                root = Box("Badge " + kind, page, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                ground = Surface(root, Paper);
                SoftShapes.Radius(ground, Px(20));
                Edge(ground);
                for (var i = 0; i < 2; i++)
                {
                    var side = i == 0 ? -1 : 1;
                    var ribbon = Box("Ribbon", root, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, Vector2.zero);
                    ribbon.pivot = new Vector2(0.5f, 1);
                    ribbon.sizeDelta = new Vector2(44, 82);
                    ribbon.anchoredPosition = new Vector2(side * 18, -92);
                    ribbon.localRotation = Quaternion.Euler(0, 0, side * 20);
                    ribbons[i] = Surface(ribbon, Azure);
                    SoftShapes.Radius(ribbons[i], 8);
                    Edge(ribbons[i]);
                }

                var disc = Box("Medal", root, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-Medal / 2, -20 - Medal),
                    new Vector2(Medal / 2, -20));
                ring = Surface(disc, Divider);
                SoftShapes.Disc(ring);
                Edge(ring);
                var face = Surface(Box("Face", disc, Vector2.zero, Vector2.one, new Vector2(15, 15), new Vector2(-15, -15)), Paper);
                SoftShapes.Disc(face);
                Edge(face, 1.5f);
                ArtAt("Art", disc, BadgeArt(kind), new Vector2(0.5f, 0.5f), Vector2.zero, 74);

                var title = Label("Title", root, Journey.Title(kind), 31, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                FitText(title, 24, 31);
                PlaceFromTop(title.rectTransform, 0, 1, 178, 218, 14, 14);
                detail = Label("Count", root, "", 25, Secondary, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(detail, 21, 25);
                PlaceFromTop(detail.rectTransform, 0, 1, 216, 250, 12, 12);
                var track = Box("Track", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(track, 0, 1, 260, 282, 32, 32);
                fill = Bar("Fill", track, Fern);

                claim = ActionButton("Claim " + kind, root, 0, 1, 0, 0, () => take(kind), Fern, Ink);
                PlaceFromTop((RectTransform)claim.transform, 0, 1, 218, 286, 24, 24);
                claimLabel = claim.GetComponentInChildren<Text>();
                claimLabel.rectTransform.offsetMax = new Vector2(-54, 0);
                ArtAt("Claim Star", claim.transform, "Star", new Vector2(1, 0.5f), new Vector2(-50, 0), 42);
            }

            public void Place(int column, float top) =>
                PlaceFromTop(root, column * 0.5f, (column + 1) * 0.5f, top, top + Height, column == 0 ? 0 : 11, column == 0 ? 11 : 0);

            public void Show(JourneyRecord record)
            {
                var reached = Journey.Reached(record, Kind);
                var held = record.ClaimedOf(Kind);
                var count = record.CountOf(Kind);
                var can = Journey.CanClaim(record, Kind);
                var tier = Math.Min(reached, Journey.Tiers - 1);
                var target = Journey.Target(Kind, tier);
                var from = tier == 0 ? 0 : Journey.Target(Kind, tier - 1);
                var colour = can ? Tiers[held] : held > 0 ? Tiers[held - 1] : Cream;
                ring.color = colour;
                foreach (var ribbon in ribbons)
                    ribbon.color = held > 0 || can ? Azure : Sky;
                ground.color = can ? Butter : Paper;
                SetBar(fill, held >= Journey.Tiers ? 1 : Mathf.Clamp01((float)(count - from) / Math.Max(1, target - from)));
                detail.text = reached >= Journey.Tiers ? $"{count} {Things(Kind, count)}"
                    : count == 0 ? Ask(Kind, target) : $"{count} of {target} {Things(Kind, target)}";
                detail.gameObject.SetActive(!can);
                fill.transform.parent.gameObject.SetActive(!can);
                claim.gameObject.SetActive(can);
                if (can)
                    claimLabel.text = $"Claim {Journey.TierStars[held]}";
            }

            private static string BadgeArt(BadgeKind kind)
            {
                switch (kind)
                {
                    case BadgeKind.Meals: return "Porridge";
                    case BadgeKind.Presents: return "Present";
                    case BadgeKind.Perfect: return "Trophy";
                    case BadgeKind.Arcade: return "Arcade";
                    case BadgeKind.Upgrades: return "Hammer";
                    case BadgeKind.Streak: return "Calendar";
                    default: return "Clipboard";
                }
            }

            // What a badge asks for before anything counts: an invitation, not a zero.
            private static string Ask(BadgeKind kind, long target)
            {
                switch (kind)
                {
                    case BadgeKind.Meals: return $"Give {target} meals";
                    case BadgeKind.Presents: return $"Open {target} presents";
                    case BadgeKind.Perfect: return $"Win {target} perfect games";
                    case BadgeKind.Arcade: return $"Play {target} bubble rounds";
                    case BadgeKind.Upgrades: return target == 1 ? "Build an upgrade" : $"Build {target} upgrades";
                    case BadgeKind.Streak: return $"Care {target} days in a row";
                    default: return $"Finish {target} daily goals";
                }
            }

            private static string Things(BadgeKind kind, long many)
            {
                switch (kind)
                {
                    case BadgeKind.Meals: return "meals";
                    case BadgeKind.Presents: return "presents";
                    case BadgeKind.Perfect: return "perfect games";
                    case BadgeKind.Arcade: return "bubble rounds";
                    case BadgeKind.Upgrades: return many == 1 ? "upgrade" : "upgrades";
                    case BadgeKind.Streak: return "days in a row";
                    default: return "daily goals";
                }
            }
        }
    }
}
