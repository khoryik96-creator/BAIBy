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
            if (household.TakeStreakBonus())
            {
                ShowTopHint($"7 days in a row! +{Journey.StreakBonusStars} bonus stars", "Star", 6);
                Sfx("levelup", 0.8f);
                UpdateStarPill();
                return;
            }

            if (news.StarsGained <= 0)
            {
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
            else
                text = $"{perfect}+{news.StarsGained} {(news.StarsGained == 1 ? "star" : "stars")}";
            ShowTopHint(text, "Star");
            UpdateStarPill();
            Sfx(news.LeveledUp || news.AllGoalsDone ? "levelup" : "star", 0.8f);
        }

        // The hunger timer under the care title: " · Next meal in 2h 15m", " · Meal time now!", " · Meal is late!", or
        // nothing once today's meals are done (a hamster or fish has one).
        private static string MealTimer(IReadOnlyList<RoutineSlot> slots, DateTimeOffset now)
        {
            if (slots == null)
                return string.Empty;
            RoutineSlot next = null;
            foreach (var slot in slots)
            {
                var meal = slot.Kind == RoutineSlotKind.MorningMeal || slot.Kind == RoutineSlotKind.AfternoonMeal ||
                    slot.Kind == RoutineSlotKind.EveningMeal;
                if (!meal)
                    continue;
                if (slot.State == RoutineSlotState.Overdue)
                    return " · Meal is late!";
                if (slot.State == RoutineSlotState.Due)
                    return " · Meal time now!";
                // An excused meal (the first day's grace) still comes round, so it still counts down.
                if ((slot.State == RoutineSlotState.Later || slot.State == RoutineSlotState.Excused) && slot.Open > now &&
                    (next == null || slot.Open < next.Open))
                    next = slot;
            }

            if (next == null)
                return string.Empty;
            var wait = next.Open - now;
            return wait.TotalMinutes < 60 ? $" · Next meal in {Math.Max(1, (int)wait.TotalMinutes)}m"
                : $" · Next meal in {(int)wait.TotalHours}h {wait.Minutes:00}m";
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

        private sealed class GoalsPanel
        {
            public const float Height = 650;

            private readonly Text level;
            private readonly Text stars;
            private readonly Text[] goals = new Text[3];
            private readonly Text[] states = new Text[3];
            private readonly Image[] rows = new Image[3];
            private readonly RectTransform[] fills = new RectTransform[3];
            private readonly RectTransform levelFill;
            private readonly Text bonus;

            public GameObject Root { get; }
            public Button Close { get; }

            public GoalsPanel(RectTransform content, Action close, Action shop, Action upgrades, Action journey)
            {
                Root = content.parent.gameObject;
                var heading = Label("Goals Heading", content, "Today's goals", 38, Ink, TextAnchor.MiddleLeft,
                    Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                PlaceFromTop(heading.rectTransform, 0, 0.72f, 14, 76);
                Close = ActionButton("Close goals", content, 0.73f, 1, 0, 0, close, Mist, Ink);
                Close.GetComponentInChildren<Text>().text = "Done";
                PlaceFromTop((RectTransform)Close.transform, 0.73f, 1, 16, 76, 3, 3);
                SoftShapes.Round(Close.image, 1f);

                level = Label("Goals Level", content, "", 30, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                PlaceFromTop(level.rectTransform, 0, 0.5f, 86, 130);
                // How far the carer is to the next level, as a bar beside the level.
                var track = Box("Level Track", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(track, 0.5f, 1, 98, 118, 3, 3);
                SoftShapes.Pill(Surface(track, Mist));
                levelFill = Box("Level Fill", track, Vector2.zero, new Vector2(0, 1), Vector2.zero, Vector2.zero);
                SoftShapes.Pill(Surface(levelFill, EnergyRing));
                stars = Label("Goals Stars", content, "", 22, Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(stars, 15, 22);
                PlaceFromTop(stars.rectTransform, 0, 1, 130, 170);

                for (var i = 0; i < goals.Length; i++)
                {
                    var top = 182 + i * 96;
                    var row = Box("Goal " + i, content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    PlaceFromTop(row, 0, 1, top, top + 84, 3, 3);
                    rows[i] = Surface(row, Mist);
                    SoftShapes.Radius(rows[i], Px(18));
                    // The goal's progress fills the row from the left.
                    fills[i] = Box("Goal " + i + " Fill", row, Vector2.zero, new Vector2(0, 1), Vector2.zero, Vector2.zero);
                    SoftShapes.Radius(Surface(fills[i], Hex(0xCFE5D7)), Px(18));
                    goals[i] = Label("Goal " + i + " Text", row, "", 25, Ink, TextAnchor.MiddleLeft,
                        new Vector2(Px(14), 0), new Vector2(0.7f, 1), Vector2.zero, FontStyle.Bold);
                    goals[i].rectTransform.anchorMax = new Vector2(0.7f, 1);
                    FitText(goals[i], 16, 25);
                    states[i] = Label("Goal " + i + " State", row, "", 23, Secondary, TextAnchor.MiddleRight,
                        Vector2.zero, Vector2.one, new Vector2(-Px(14), 0), FontStyle.Bold);
                    states[i].rectTransform.anchorMin = new Vector2(0.7f, 0);
                }

                bonus = Label("Goals Bonus", content, "", 22, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(bonus, 15, 22);
                PlaceFromTop(bonus.rectTransform, 0, 1, 478, 548);
                // Spend stars on free looks; nothing here costs money.
                var shopButton = ActionButton("Open star shop", content, 0, 1 / 3f, 0, 0, shop, Butter, ButterInk);
                shopButton.GetComponentInChildren<Text>().text = "Shop";
                PlaceFromTop((RectTransform)shopButton.transform, 0, 1 / 3f, 560, 640, 3, 6);
                SoftShapes.Round(shopButton.image, 1f);
                SoftShapes.Lift(shopButton.gameObject);
                var journeyButton = ActionButton("Open journey", content, 1 / 3f, 2 / 3f, 0, 0, journey, Lilac, Ink);
                journeyButton.GetComponentInChildren<Text>().text = "Journey";
                PlaceFromTop((RectTransform)journeyButton.transform, 1 / 3f, 2 / 3f, 560, 640, 6, 6);
                SoftShapes.Round(journeyButton.image, 1f);
                SoftShapes.Lift(journeyButton.gameObject);
                var upgradesButton = ActionButton("Open upgrades", content, 2 / 3f, 1, 0, 0, upgrades, Fern, Color.white);
                upgradesButton.GetComponentInChildren<Text>().text = "Upgrades";
                PlaceFromTop((RectTransform)upgradesButton.transform, 2 / 3f, 1, 560, 640, 6, 3);
                SoftShapes.Round(upgradesButton.image, 1f);
                SoftShapes.Lift(upgradesButton.gameObject);
                Root.SetActive(false);
            }

            public void Show(CarerProgress progress, DateTimeOffset now)
            {
                level.text = $"Level {progress.Level} carer";
                var next = ProgressRules.StarsForLevel(progress.Level + 1);
                var from = ProgressRules.StarsForLevel(progress.Level);
                var reached = Mathf.Clamp01((float)(progress.LifetimeStars - from) / Math.Max(1, next - from));
                levelFill.anchorMax = new Vector2(reached, 1);
                levelFill.gameObject.SetActive(reached > 0.04f);
                stars.text = $"{progress.Stars} stars · {Math.Max(0, next - progress.LifetimeStars)} more to level {progress.Level + 1}";
                for (var i = 0; i < goals.Length; i++)
                {
                    var has = i < progress.Goals.Count;
                    rows[i].gameObject.SetActive(has);
                    if (!has)
                        continue;
                    var goal = progress.Goals[i];
                    goals[i].text = GoalText(goal.Kind, goal.Target);
                    states[i].text = goal.Done ? "Done" : $"{goal.Count} of {goal.Target}";
                    states[i].color = goal.Done ? FernDeep : Secondary;
                    rows[i].color = Mist;
                    var share = goal.Done ? 1 : (float)goal.Count / goal.Target;
                    fills[i].anchorMax = new Vector2(share, 1);
                    fills[i].gameObject.SetActive(share > 0.04f);
                }

                var fresh = ResetIn(now);
                var care = $"Care stars today: {Math.Min(progress.CareStarsToday, ProgressRules.DailyCareCap)} of {ProgressRules.DailyCareCap}.";
                bonus.text = progress.BonusTaken
                    ? $"All done today! New goals in {fresh}. {care}"
                    : $"Each goal gives {ProgressRules.GoalBonus} stars, all three {ProgressRules.AllGoalsBonus} more. " +
                      $"New goals in {fresh}. {care}";
            }
        }
    }
}
