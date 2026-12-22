using System;
using System.Collections.Generic;
using BAIby.Application;
using BAIby.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Progression on screen (ProgressRules): the level and stars on Home, today's three goals in their own sheet, and
    // a small toast at the top after care ("+5 stars", a goal done, a new level). Nothing is ever taken away.
    public sealed partial class NurseryPreview
    {
        private GoalsPanel goalsPanel;

        private void BuildGoalsPanel() =>
            goalsPanel = new GoalsPanel(Tray("Goals Panel", false, GoalsPanel.Height), CloseGoals, ShowShop, ShowUpgrades, ShowJourney);

        private void ShowGoals()
        {
            if (household == null)
                return;
            // Closing them goes back to the room or page they were opened over.
            if (view != HouseholdView.Goals)
                goalsReturn = view;

            view = HouseholdView.Goals;
            ApplyHouseholdView();
            goalsPanel.Show(household.Progress, household.Now);
            goalsPanel.Close.Select();
        }

        // After any care: what it earned, once, as a toast.
        private void ShowProgressNews()
        {
            if (household == null)
                return;

            var news = household.TakeProgressNews();
            // Day 7 of a run pays its bonus with the care that kept the streak; the care's own news (a level, a goal)
            // still shows with it.
            var streak = household.TakeStreakBonus();
            var streakText = $"7 days in a row! +{Journey.StreakBonusStars} bonus stars";
            if (news.StarsGained <= 0)
            {
                if (streak)
                {
                    ShowTopHint(streakText, "Star", 6);
                    Sfx("levelup", 0.8f);
                    UpdateStarPill();
                    FlyStars(Journey.StreakBonusStars);
                    return;
                }

                NoteCareStarsFull();
                return;
            }
            string text;
            var perfect = perfectNews ? "Perfect! " : string.Empty;
            perfectNews = false;
            if (news.LeveledUp)
                text = $"Level {news.LevelAfter}! +{news.StarsGained} stars";
            else if (news.AllGoalsDone)
                text = $"All of today's goals done! +{news.StarsGained} stars";
            else if (news.GoalsCompleted.Count > 0)
                text = $"Goal done: {GoalText(news.GoalsCompleted[news.GoalsCompleted.Count - 1], 0)}! +{news.StarsGained} stars";
            else if (perfect.Length > 0 || streak)
                text = $"{perfect}+{news.StarsGained} {(news.StarsGained == 1 ? "star" : "stars")}";
            else
                text = null; // plain stars need no words: they fly into the star pill, which pops
            if (streak)
                text = streakText + " · " + text;
            if (text != null)
                ShowTopHint(text, "Star", streak ? 6 : 4);
            UpdateStarPill();
            FlyStars(news.StarsGained);
            if (news.LeveledUp)
                CelebrateLevel(news.LevelAfter);
            Sfx(news.LeveledUp || news.AllGoalsDone ? "levelup" : "star", 0.8f);
        }

        private static string GoalText(GoalKind kind, int target)
        {
            var n = Math.Max(target, 1);
            switch (kind)
            {
                case GoalKind.OnTime: return target > 0 ? $"Do {n} things on time" : "Right on time";
                case GoalKind.Meals: return target > 0 ? $"Give {n} meals" : "Meals served";
                case GoalKind.Play: return target > 0 ? $"Play {n} times" : "Playtime";
                case GoalKind.Together: return target > 0 ? $"{n} cuddles or games" : "Time together";
                case GoalKind.Tidy: return "A wash, brush or tidy";
                case GoalKind.Bedtime: return "Tuck someone in";
                default: return "Take a photo";
            }
        }

        // Time to local midnight, when today's goals and care-star allowance start again: "5h 12m" or "12m".
        private static string ResetIn(DateTimeOffset now) => ActionClock.Countdown(ActionClock.NextDay(now) - now);

        // A big button with a picture over its name, for the places a sheet leads to.
        private static Button PlaceTile(string objectName, RectTransform content, string label, string art, Color ground, Action open,
            int index, int count, float top, float height)
        {
            var tile = ActionButton(objectName, content, 0, 1, 0, 0, open, ground, Ink);
            SoftShapes.Radius(tile.image, Px(20));
            PlaceFromTop((RectTransform)tile.transform, index / (float)count, (index + 1f) / count, top, top + height,
                index == 0 ? 0 : 9, index == count - 1 ? 0 : 9);
            ArtAt(objectName + " Art", tile.transform, art, new Vector2(0.5f, 1), new Vector2(0, -14 - (height - 66) / 2), height - 66);
            var name = tile.GetComponentInChildren<Text>();
            name.text = label;
            name.rectTransform.anchorMax = new Vector2(1, 0);
            name.rectTransform.offsetMin = new Vector2(8, 10);
            name.rectTransform.offsetMax = new Vector2(-8, 50);
            FitText(name, 22, 29);
            return tile;
        }

        // The carer's level, and how far it is to the next one.
        private sealed class LevelCard
        {
            public const float Height = 116;

            private readonly Text level;
            private readonly Text next;
            private readonly Image fill;

            public LevelCard(string prefix, RectTransform parent, float top)
            {
                var card = Box(prefix + " Level Card", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(card, 0, 1, top, top + Height);
                SoftShapes.Radius(Surface(card, Butter), Px(20));
                ArtAt(prefix + " Level Star", card, "Star", new Vector2(0, 0.5f), new Vector2(62, 0), 88);
                level = Label(prefix + " Level", card, "", 34, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                PlaceFromTop(level.rectTransform, 0, 0.6f, 14, 62, 122);
                next = Label(prefix + " Stars", card, "", 25, Secondary, TextAnchor.MiddleRight, Vector2.zero, Vector2.one, Vector2.zero);
                PlaceFromTop(next.rectTransform, 0.5f, 1, 14, 62, 0, 26);
                var track = Box("Level Track", card, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(track, 0, 1, 68, 94, 120, 26);
                fill = Bar("Level Fill", track, Honey);
            }

            public void Show(CarerProgress progress)
            {
                level.text = $"Level {progress.Level}";
                var to = ProgressRules.StarsForLevel(progress.Level + 1);
                var from = ProgressRules.StarsForLevel(progress.Level);
                SetBar(fill, Mathf.Clamp01((float)(progress.LifetimeStars - from) / Math.Max(1, to - from)));
                next.text = $"{Math.Max(0, to - progress.LifetimeStars)} stars to level {progress.Level + 1}";
            }
        }

        private sealed class GoalsPanel
        {
            private const float LevelTop = 98;
            private const float GoalsTop = 236;
            private const float NoteTop = GoalsTop + 3 * (GoalRow.Height + 18);
            private const float PlacesTop = NoteTop + 84;
            public const float Height = PlacesTop + 172;

            private readonly LevelCard level;
            private readonly GoalRow[] goals = new GoalRow[3];
            private readonly Text note;

            public GameObject Root { get; }
            public Button Close { get; }

            public GoalsPanel(RectTransform content, Action close, Action shop, Action upgrades, Action journey)
            {
                Root = content.parent.gameObject;
                Close = SheetTitle("Goals Heading", content, "Today's goals", "Close goals", close).Close;

                level = new LevelCard("Goals", content, LevelTop);

                for (var i = 0; i < goals.Length; i++)
                {
                    goals[i] = new GoalRow("Goal " + i, content);
                    goals[i].Place(GoalsTop + i * (GoalRow.Height + 18), 4);
                }

                note = SheetNote("Goals Bonus", content, NoteTop, NoteTop + 70);
                PlaceTile("Open star shop", content, "Star shop", "Bag", Paper, shop, 0, 3, PlacesTop, 160);
                PlaceTile("Open journey", content, "Journey", "Map", Paper, journey, 1, 3, PlacesTop, 160);
                PlaceTile("Open upgrades", content, "Upgrades", "Hammer", Paper, upgrades, 2, 3, PlacesTop, 160);
                Root.SetActive(false);
            }

            public void Show(CarerProgress progress, DateTimeOffset now)
            {
                level.Show(progress);
                for (var i = 0; i < goals.Length; i++)
                    goals[i].Show(i < progress.Goals.Count ? progress.Goals[i] : null);

                var care = $"care stars today {Math.Min(progress.CareStarsToday, ProgressRules.DailyCareCap)} of {ProgressRules.DailyCareCap}";
                note.text = (progress.BonusTaken ? "All done today!"
                    : $"Each goal gives {ProgressRules.GoalBonus} stars, and all three {ProgressRules.AllGoalsBonus} more.") +
                    $"\nNew goals in {ResetIn(now)} · {care}";
            }
        }
    }
}
