using System;
using BAIby.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Home's card of today's three goals (docs/ui-and-progression-plan.md): each with its picture, how far along it is and,
    // once done, a tick. A tap opens the goals.
    public sealed partial class NurseryPreview
    {
        // A goal's own picture, wherever it shows.
        private static string GoalArt(GoalKind kind)
        {
            switch (kind)
            {
                case GoalKind.OnTime: return "Clock";
                case GoalKind.Meals: return "Bottle";
                case GoalKind.Play: return "Ball";
                case GoalKind.Together: return "Heart";
                case GoalKind.Tidy: return "Sponge";
                case GoalKind.Bedtime: return "Moon";
                default: return "Camera";
            }
        }

        // One goal on a line: its picture on a disc (a tick on green once done), what to do, a bar and a count.
        private sealed class GoalRow
        {
            public const float Height = 72;

            private readonly RectTransform root;
            private readonly Image disc;
            private readonly Image art;
            private readonly Image tick;
            private readonly Text words;
            private readonly Image fill;
            private readonly Text count;

            public GoalRow(string objectName, RectTransform parent)
            {
                root = Box(objectName, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var circle = Box(objectName + " Disc", root, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, -Height / 2),
                    new Vector2(Height, Height / 2));
                disc = Surface(circle, Cream);
                SoftShapes.Disc(disc);
                Edge(disc, 2.5f);
                art = ArtAt(objectName + " Art", circle, "Heart", new Vector2(0.5f, 0.5f), Vector2.zero, 50);
                tick = IconAt(objectName + " Tick", circle, "Check", Ink, new Vector2(0.5f, 0.5f), Vector2.zero, 44);
                words = Label(objectName + " Text", root, "", 28, Ink, TextAnchor.LowerLeft, new Vector2(Height + 20, Height / 2 - 6),
                    Vector2.one, new Vector2(-84, 2), FontStyle.Bold);
                FitText(words, 22, 28);
                var track = Box(objectName + " Bar", root, Vector2.zero, Vector2.right, new Vector2(Height + 18, 7), new Vector2(-84, 27));
                fill = Bar("Fill", track, Fern);
                count = Label(objectName + " State", root, "", 30, Ink, TextAnchor.MiddleRight, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
            }

            public void Place(float top, float inset) => PlaceFromTop(root, 0, 1, top, top + Height, inset, inset);

            public void Show(DailyGoal goal)
            {
                root.gameObject.SetActive(goal != null);
                if (goal == null)
                    return;
                disc.color = goal.Done ? Fern : Cream;
                SetArt(art, GoalArt(goal.Kind));
                art.enabled = art.enabled && !goal.Done;
                tick.enabled = goal.Done;
                words.text = GoalText(goal.Kind, goal.Target);
                SetBar(fill, goal.Done ? 1 : (float)goal.Count / goal.Target);
                count.text = $"{goal.Count}/{goal.Target}";
            }
        }

        private sealed class TodayCard
        {
            public const float Height = 384;
            private const float Inner = 28;

            private readonly RectTransform root;
            private readonly GoalRow[] goals = new GoalRow[3];
            private readonly Text reward;
            private readonly Image star;

            public TodayCard(RectTransform parent, Action open)
            {
                root = Box("Home Today", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var surface = Card(root, Paper, Px(22));
                surface.raycastTarget = true;
                surface.gameObject.AddComponent<PressBounce>();
                var button = surface.gameObject.AddComponent<Button>();
                button.targetGraphic = surface;
                button.colors = Pressable();
                button.onClick.AddListener(Clicked);
                button.onClick.AddListener(() => open());
                var body = (RectTransform)surface.transform;

                var heading = Label("Today Title", body, "Today's goals", 41, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one,
                    Vector2.zero, FontStyle.Bold);
                PlaceFromTop(heading.rectTransform, 0, 0.56f, 20, 78, Inner);
                reward = Label("Today Reward", body, "", 26, Secondary, TextAnchor.MiddleRight, Vector2.zero, Vector2.one, Vector2.zero);
                star = ArtAt("Today Reward Star", body, "Star", Vector2.one, new Vector2(-Inner - 14, -48), 36);
                for (var i = 0; i < goals.Length; i++)
                {
                    goals[i] = new GoalRow("Today Goal " + i, body);
                    goals[i].Place(92 + i * (GoalRow.Height + 18), Inner);
                }
            }

            public void Place(float top) => PlaceFromTop(root, 0, 1, top, top + Height);

            public void Show(CarerProgress progress, DateTimeOffset now)
            {
                for (var i = 0; i < goals.Length; i++)
                    goals[i].Show(i < progress.Goals.Count ? progress.Goals[i] : null);
                // What finishing all three brings; then when the next ones come.
                reward.text = progress.BonusTaken ? $"New ones in {ResetIn(now)}" : $"Finish all: {ProgressRules.AllGoalsBonus}";
                star.gameObject.SetActive(!progress.BonusTaken);
                PlaceFromTop(reward.rectTransform, 0.5f, 1, 20, 78, 0, Inner + (progress.BonusTaken ? 0 : 38));
            }
        }
    }
}
