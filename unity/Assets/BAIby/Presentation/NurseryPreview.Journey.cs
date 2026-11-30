using System;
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

        private void BuildJourney() =>
            journeyPanel = new JourneyPanel(Tray("Journey Panel", false, JourneyPanel.Height), CloseJourney, ClaimBadge);

        private void ShowJourney()
        {
            if (household == null)
                return;
            if (view != HouseholdView.Badges)
                journeyReturn = view == HouseholdView.Goals ? goalsReturn : view;
            view = HouseholdView.Badges;
            ApplyHouseholdView();
            journeyPanel.Root.SetActive(true);
            journeyPanel.Show(household.Journey, PetCareDays.DayNumber(household.Now));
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
            public const float Height = 940;
            private const float StreakTop = 80;
            private const float BadgeTop = 252;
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

            public GameObject Root { get; }
            public Text Feedback { get; }

            public JourneyPanel(RectTransform content, Action close, Action<BadgeKind> claim)
            {
                Root = content.parent.gameObject;
                var heading = Label("Journey Heading", content, "Journey", 38, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one,
                    Vector2.zero, FontStyle.Bold);
                PlaceFromTop(heading.rectTransform, 0, 0.72f, 10, 70);
                var done = ActionButton("Close journey", content, 0.73f, 1, 0, 0, close, Mist, Ink);
                done.GetComponentInChildren<Text>().text = "Done";
                PlaceFromTop((RectTransform)done.transform, 0.73f, 1, 12, 70, 3, 3);
                SoftShapes.Round(done.image, 1f);

                // The streak: a butter card with the run and a week of dots.
                var streak = Box("Journey Streak", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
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
                    var row = Box("Badge " + kind, content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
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
                Root.SetActive(false);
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
