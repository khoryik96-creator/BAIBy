using System;
using System.Collections.Generic;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // The Journey (docs/ui-and-progression-plan.md, slice 5): everything the household collects and works toward. Its page has five
    // doors and nothing else; behind each is a page of its own. Badges (the days-in-a-row streak and seven medals), the sticker
    // album, each one's path, the dream home and Little Paws Rescue. A dot marks a badge or a room that is ready.
    public sealed partial class NurseryPreview
    {
        private JourneyPanel journeyPanel;
        private HouseholdView journeyReturn = HouseholdView.Home;

        private void BuildJourney()
        {
            journeyPanel = new JourneyPanel(new Page("Journey Panel", pageLayer, "Journey Feedback", JourneyPanel.HeaderHeight), CloseJourney,
                ClaimBadge);
            dreamHomePage = new DreamHomePage(journeyPanel.HomePage, TapHomeArea, ShowRoad);
            shelterPage = new ShelterPage(journeyPanel.RescuePage, StartShelterVisit);
            trailMap = new TrailMap(journeyPanel.PathPage, text => journeyPanel.Feedback.text = text, () => journeyPanel.Fit(2, trailMap.Height));
            album = new StickerAlbum(journeyPanel.AlbumPage, text => journeyPanel.Feedback.text = text);
        }

        private void ShowJourney() => ShowJourney(-1);

        // Opens the Journey on one of its pages (-1: on the doors).
        private void ShowJourney(int page) => ShowJourney(page, WayBack());

        private void ShowJourney(int page, HouseholdView back)
        {
            if (household == null)
                return;
            journeyReturn = back;
            view = HouseholdView.Badges;
            ApplyHouseholdView();
            journeyPanel.ShowPage(page);
            ShowBadges();
            ShowDreamHome();
            ShowShelter();
            album.Show(AlbumPages());
            trailMap.Show(Trails());
            journeyPanel.Count(album.Have, album.All, household.GoalsMet, household.Shelter.Helped);
            journeyPanel.Fit(1, StickerAlbum.Height);
            journeyPanel.Fit(3, DreamHomePage.Height);
            journeyPanel.Fit(4, shelterPage.Height);
        }

        private void ShowBadges()
        {
            journeyPanel.Show(household.Journey, PetCareDays.DayNumber(household.Now), NeedsClose(journeyReturn));
            UpdateMenuDots();
        }

        private void CloseJourney()
        {
            // From a page to its door first, unless a room led straight to it.
            if (journeyPanel.Shown >= 0 && journeyReturn == HouseholdView.Home)
            {
                journeyPanel.ShowPage(-1);
                return;
            }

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
            public const float HeaderHeight = PageHead.Bottom;
            private const float DoorHeight = 148, DoorStep = DoorHeight + 24;

            private static readonly (string Name, string Title, string Art)[] Doors =
            {
                ("Badges Page", "Badges", "Medal"), ("Album Page", "Sticker album", "Album"), ("Path Page", "Life paths", "Map"),
                ("Home Page", "Dream home", "House"), ("Rescue Page", "Little Paws", "Paw")
            };

            private readonly Page page;
            private readonly PageHead head;
            private readonly RectTransform hub;
            private readonly Text[] counts = new Text[Doors.Length];
            private readonly GameObject[] dots = new GameObject[Doors.Length];
            private readonly RectTransform[] pages = new RectTransform[Doors.Length];
            private readonly float[] heights = new float[Doors.Length];
            private readonly StreakCard streak;
            private readonly List<BadgeCard> badges = new List<BadgeCard>();
            private int shown = -1;
            private bool canClose;

            public GameObject Root => page.Root;
            public Text Feedback => page.Feedback;
            // The page on show, or -1 for the doors.
            public int Shown => shown;
            public RectTransform AlbumPage => pages[1];
            public RectTransform PathPage => pages[2];
            public RectTransform HomePage => pages[3];
            public RectTransform RescuePage => pages[4];

            public JourneyPanel(Page page, Action close, Action<BadgeKind> claim)
            {
                this.page = page;
                head = new PageHead("Journey Heading", page.Header, "Close journey", close, null);
                hub = Box("Journey doors", page.Content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                for (var i = 0; i < Doors.Length; i++)
                {
                    var index = i;
                    var door = ActionButton(Doors[i].Name + " Tab", hub, 0, 1, 0, 0, () => ShowPage(index), Paper, Ink);
                    SoftShapes.Radius(door.image, Px(24));
                    PlaceFromTop((RectTransform)door.transform, 0, 1, 8 + i * DoorStep, 8 + i * DoorStep + DoorHeight, 3, 3);
                    ArtAt("Art", door.transform, Doors[i].Art, new Vector2(0, 0.5f), new Vector2(92, 0), 104);
                    var name = door.GetComponentInChildren<Text>();
                    name.text = Doors[i].Title;
                    name.alignment = TextAnchor.MiddleLeft;
                    name.rectTransform.offsetMin = new Vector2(176, 0);
                    name.rectTransform.offsetMax = new Vector2(-170, 0);
                    FitText(name, 30, 40);
                    counts[i] = Label("Count", door.transform, "", 28, Secondary, TextAnchor.MiddleRight, Vector2.zero, Vector2.one, new Vector2(-34, 0), FontStyle.Bold);
                    dots[i] = Dot("Waits", door.transform).gameObject;
                    pages[i] = Box(Doors[i].Name, page.Content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                }

                streak = new StreakCard(pages[0]);
                foreach (var kind in Journey.Kinds)
                    badges.Add(new BadgeCard(kind, pages[0], claim, text => page.Feedback.text = text));
                heights[0] = 8 + StreakCard.Height + 26 + (badges.Count + BadgeCard.Columns - 1) / BadgeCard.Columns * BadgeCard.Step;
                ShowPage(-1);
            }

            public void ShowPage(int index)
            {
                shown = index;
                hub.gameObject.SetActive(index < 0);
                for (var i = 0; i < pages.Length; i++)
                    pages[i].gameObject.SetActive(i == index);
                head.Title.text = index < 0 ? "Journey" : Doors[index].Title;
                head.Show(0, canClose || index >= 0);
                page.Feedback.text = string.Empty;
                page.SetHeight(index < 0 ? 8 + Doors.Length * DoorStep : heights[index]);
                page.ScrollToTop();
            }

            // How tall a page's content turned out.
            public void Fit(int index, float height)
            {
                heights[index] = height;
                if (index == shown)
                    page.SetHeight(height);
            }

            public void Tick() => page.Tick();

            // What the doors say: how far each has come, once it has begun.
            public void Count(int stickers, int allStickers, long goals, int helped)
            {
                counts[1].text = stickers > 0 ? $"{stickers}/{allStickers}" : string.Empty;
                var next = DreamHome.Next(goals);
                counts[3].text = next.HasValue && goals > 0 ? $"{goals}/{DreamHome.GoalsFor(next.Value)}" : string.Empty;
                counts[4].text = helped > 0 ? helped.ToString() : string.Empty;
            }

            public void Show(JourneyRecord record, long today, bool canClose)
            {
                this.canClose = canClose;
                head.Show(0, canClose || shown >= 0);
                dots[0].SetActive(Journey.Claimable(record) > 0);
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
                        badge.Place(place % BadgeCard.Columns, 8 + StreakCard.Height + 26 + place / BadgeCard.Columns * BadgeCard.Step);
                        place++;
                    }
                }
            }

            public void SetRoomReady(bool ready) => dots[3].SetActive(ready);
        }

        // Days in a row: seven discs, the last one a present.
        private sealed class StreakCard
        {
            public const float Height = 136;

            private readonly Text title;
            private readonly Image[] discs = new Image[Journey.StreakBonusDay];
            private readonly Image[] ticks = new Image[Journey.StreakBonusDay];
            private readonly GameObject[] marks = new GameObject[Journey.StreakBonusDay];

            public StreakCard(RectTransform page)
            {
                var card = Box("Journey Streak", page, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(card, 0, 1, 8, 8 + Height);
                title = Label("Streak Line", card, "", 30, Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(title, 24, 30);
                PlaceFromTop(title.rectTransform, 0, 1, 0, 44, 6, 6);
                for (var i = 0; i < discs.Length; i++)
                {
                    var at = new Vector2(StackWidth * (i + 0.5f) / discs.Length, 42);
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
                title.text = run > 1 ? $"{run} days in a row" : "Days in a row";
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

        // One badge: a medal in the colour of the tier held, and its name. A tap says what it asks for; once it is reached the
        // medal lies on yellow and the same tap claims it.
        private sealed class BadgeCard
        {
            public const int Columns = 3;
            public const float Step = 236;
            private const float Height = 212, Medal = 124;
            private static readonly Color[] Tiers = { Hex(0xE8AE7A), Hex(0xD3DEE8), Honey };

            private readonly Button button;
            private readonly Image ring;
            private readonly Image art;
            private readonly Image[] ribbons = new Image[2];
            private readonly Text title;
            private readonly PriceTag claim;
            private bool can;
            private string ask;

            public BadgeKind Kind { get; }

            public BadgeCard(BadgeKind kind, RectTransform page, Action<BadgeKind> take, Action<string> tell)
            {
                Kind = kind;
                button = ActionButton("Claim " + kind, page, 0, 1, 0, 0, () =>
                {
                    if (can)
                        take(kind);
                    else
                        tell(ask);
                }, Honey, Ink);
                SoftShapes.Radius(button.image, Px(20));
                var root = (RectTransform)button.transform;
                for (var i = 0; i < 2; i++)
                {
                    var side = i == 0 ? -1 : 1;
                    var ribbon = Box("Ribbon", root, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, Vector2.zero);
                    ribbon.pivot = new Vector2(0.5f, 1);
                    ribbon.sizeDelta = new Vector2(42, 78);
                    ribbon.anchoredPosition = new Vector2(side * 18, -78);
                    ribbon.localRotation = Quaternion.Euler(0, 0, side * 20);
                    ribbons[i] = Surface(ribbon, Azure);
                    SoftShapes.Radius(ribbons[i], 8);
                    Edge(ribbons[i]);
                }

                var disc = Box("Medal", root, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-Medal / 2, -12 - Medal),
                    new Vector2(Medal / 2, -12));
                ring = Surface(disc, Divider);
                SoftShapes.Disc(ring);
                Edge(ring);
                art = ArtAt("Art", disc, BadgeArt(kind), new Vector2(0.5f, 0.5f), Vector2.zero, 78);
                title = button.GetComponentInChildren<Text>();
                title.text = Journey.Title(kind);
                FitText(title, 21, 28);
                PlaceFromTop(title.rectTransform, 0, 1, 160, 204, 4, 4);
                claim = new PriceTag("Claim Tag", root, new Vector2(0.5f, 0), new Vector2(0, 28));
            }

            public void Place(int column, float top) =>
                PlaceFromTop((RectTransform)button.transform, column / (float)Columns, (column + 1f) / Columns, top, top + Height, column == 0 ? 0 : 7, column == Columns - 1 ? 0 : 7);

            public void Show(JourneyRecord record)
            {
                var reached = Journey.Reached(record, Kind);
                var held = record.ClaimedOf(Kind);
                var count = record.CountOf(Kind);
                can = Journey.CanClaim(record, Kind);
                var target = Journey.Target(Kind, Math.Min(reached, Journey.Tiers - 1));
                var got = can || held > 0;
                ring.color = can ? Tiers[held] : held > 0 ? Tiers[held - 1] : Cream;
                art.color = new Color(1, 1, 1, got ? 1 : 0.5f);
                foreach (var ribbon in ribbons)
                    ribbon.color = got ? Azure : Sky;
                button.image.color = WithAlpha(Honey, can ? 1 : 0);
                title.color = got ? Ink : Secondary;
                title.enabled = !can;
                claim.Root.SetActive(can);
                if (can)
                    claim.Show("Star", "+" + Journey.TierStars[held], Paper);
                ask = reached >= Journey.Tiers ? $"{count} {Things(Kind, count)}!"
                    : count == 0 ? Ask(Kind, target) : $"{count} of {target} {Things(Kind, target)}";
            }

            private static string BadgeArt(BadgeKind kind)
            {
                switch (kind)
                {
                    case BadgeKind.Meals: return "KibbleBowl";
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
