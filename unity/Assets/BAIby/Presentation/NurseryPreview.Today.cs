using System;
using BAIby.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Home's Today card (docs/ui-and-progression-plan.md): the carer level with a bar to the next one, today's three
    // goals each with its own bar, and when they start again. Tapping it opens Today's goals.
    public sealed partial class NurseryPreview
    {
        private sealed class TodayCard
        {
            public const float Height = 236;
            private const float Inner = 26;

            private readonly RectTransform root;
            private readonly Text level;
            private readonly Text stars;
            private readonly RectTransform levelFill;
            private readonly Text[] goalLabels = new Text[3];
            private readonly RectTransform[] goalFills = new RectTransform[3];
            private readonly GameObject[] goalCells = new GameObject[3];
            private readonly Text footer;

            public TodayCard(RectTransform parent, Action open)
            {
                root = Box("Home Today", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var surface = Card(root, Paper, Px(22), 0.06f);
                surface.raycastTarget = true;
                var button = surface.gameObject.AddComponent<Button>();
                button.targetGraphic = surface;
                button.colors = Pressable();
                button.onClick.AddListener(() => open());
                var body = (RectTransform)surface.transform;

                Label("Today Title", body, "Today", 33, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold).rectTransform.Place(Inner, 18, 0.5f, 62);
                level = Label("Today Level", body, "", 24, Secondary, TextAnchor.MiddleRight, Vector2.zero, Vector2.one,
                    Vector2.zero, FontStyle.Bold);
                level.rectTransform.PlaceRight(Inner, 18, 0.5f, 62);
                stars = level;

                var track = Box("Today Level Track", body, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                track.PlaceWide(Inner, 70, 86);
                SoftShapes.Pill(Surface(track, Mist));
                levelFill = Box("Today Level Fill", track, Vector2.zero, new Vector2(0, 1), Vector2.zero, Vector2.zero);
                SoftShapes.Pill(Surface(levelFill, EnergyRing));

                for (var i = 0; i < 3; i++)
                {
                    var cell = Box("Today Goal " + i, body, new Vector2(i / 3f, 1), new Vector2((i + 1) / 3f, 1),
                        new Vector2(i == 0 ? Inner : 8, -180), new Vector2(i == 2 ? -Inner : -8, -102));
                    goalCells[i] = cell.gameObject;
                    SoftShapes.Radius(Surface(cell, Mist), Px(14));
                    goalFills[i] = Box("Fill", cell, Vector2.zero, new Vector2(0, 1), Vector2.zero, Vector2.zero);
                    SoftShapes.Radius(Surface(goalFills[i], Hex(0xCFE5D7)), Px(14));
                    goalLabels[i] = Label("Label", cell, "", 22, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one,
                        Vector2.zero, FontStyle.Bold);
                    FitText(goalLabels[i], 15, 22);
                }

                footer = Label("Today Footer", body, "", 21, Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(footer, 14, 21);
                footer.rectTransform.PlaceWide(Inner, 190, 226);
            }

            public void Place(float top) => PlaceFromTop(root, 0, 1, top, top + Height);

            public void Show(CarerProgress progress, DateTimeOffset now)
            {
                stars.text = $"Level {progress.Level} · {progress.Stars} stars";
                var from = ProgressRules.StarsForLevel(progress.Level);
                var next = ProgressRules.StarsForLevel(progress.Level + 1);
                var reached = Mathf.Clamp01((float)(progress.LifetimeStars - from) / Math.Max(1, next - from));
                levelFill.anchorMax = new Vector2(reached, 1);
                levelFill.gameObject.SetActive(reached > 0.04f);
                for (var i = 0; i < 3; i++)
                {
                    var has = i < progress.Goals.Count;
                    goalCells[i].SetActive(has);
                    if (!has)
                        continue;
                    var goal = progress.Goals[i];
                    var share = goal.Done ? 1 : (float)goal.Count / goal.Target;
                    goalFills[i].anchorMax = new Vector2(share, 1);
                    goalFills[i].gameObject.SetActive(share > 0.04f);
                    goalLabels[i].text = goal.Done ? ShortGoal(goal.Kind) + " done" : $"{ShortGoal(goal.Kind)} {goal.Count}/{goal.Target}";
                    goalLabels[i].color = goal.Done ? FernDeep : Ink;
                }

                var left = ActionClock.Countdown(ActionClock.NextDay(now) - now);
                footer.text = progress.BonusTaken
                    ? $"All done today! New goals in {left}."
                    : $"{Math.Max(0, next - progress.LifetimeStars)} stars to level {progress.Level + 1} · new goals in {left}";
            }

            private static string ShortGoal(GoalKind kind)
            {
                switch (kind)
                {
                    case GoalKind.OnTime: return "On time";
                    case GoalKind.Meals: return "Meals";
                    case GoalKind.Play: return "Play";
                    case GoalKind.Together: return "Cuddles";
                    case GoalKind.Tidy: return "Tidy";
                    case GoalKind.Bedtime: return "Bedtime";
                    default: return "Photo";
                }
            }
        }
    }

    // Small placement helpers for the Today card: insets from the card's edges, distances from its top.
    internal static class TodayPlacement
    {
        public static void Place(this RectTransform rect, float left, float top, float rightAnchor, float bottom)
        {
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(rightAnchor, 1);
            rect.offsetMin = new Vector2(left, -bottom);
            rect.offsetMax = new Vector2(0, -top);
        }

        public static void PlaceRight(this RectTransform rect, float right, float top, float leftAnchor, float bottom)
        {
            rect.anchorMin = new Vector2(leftAnchor, 1);
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(0, -bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        public static void PlaceWide(this RectTransform rect, float inset, float top, float bottom)
        {
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, -bottom);
            rect.offsetMax = new Vector2(-inset, -top);
        }
    }
}
