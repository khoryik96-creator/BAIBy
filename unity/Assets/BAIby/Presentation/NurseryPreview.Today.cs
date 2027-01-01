using System;
using BAIby.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Home's line of today's three goals (docs/ui-and-progression-plan.md): each with its picture, how far along it is and,
    // once done, a tick. A tap opens the goals, which say them in words.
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
            public const float Height = 112;
            private const float Inner = 24, First = 142, Step = 132, Disc = 70;

            private readonly RectTransform root;
            private readonly Image[] discs = new Image[3];
            private readonly Image[] arts = new Image[3];
            private readonly Image[] ticks = new Image[3];
            private readonly Text[] counts = new Text[3];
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

                var heading = Label("Today Title", body, "Today", 36, Ink, TextAnchor.MiddleLeft, new Vector2(Inner, 0), Vector2.up, new Vector2(First - 8, 0),
                    FontStyle.Bold);
                FitText(heading, 26, 36);
                for (var i = 0; i < discs.Length; i++)
                {
                    var x = First + i * Step;
                    var circle = Box("Today Goal " + i, body, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x, -Disc / 2), new Vector2(x + Disc, Disc / 2));
                    discs[i] = Surface(circle, Cream);
                    SoftShapes.Disc(discs[i]);
                    Edge(discs[i], 2.5f);
                    arts[i] = ArtAt("Art", circle, "Heart", new Vector2(0.5f, 0.5f), Vector2.zero, 48);
                    ticks[i] = IconAt("Tick", circle, "Check", Ink, new Vector2(0.5f, 0.5f), Vector2.zero, 42);
                    counts[i] = Label("Count", body, "", 27, Ink, TextAnchor.MiddleLeft, new Vector2(x + Disc + 7, 0), Vector2.up, new Vector2(x + Step, 0),
                        FontStyle.Bold);
                    counts[i].horizontalOverflow = HorizontalWrapMode.Overflow;
                }

                reward = Label("Today Reward", body, "", 27, Secondary, TextAnchor.MiddleRight, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                star = ArtAt("Today Reward Star", body, "Star", new Vector2(1, 0.5f), new Vector2(-Inner - 16, 1), 38);
            }

            public void Place(float top) => PlaceFromTop(root, 0, 1, top, top + Height);

            public void Show(CarerProgress progress, DateTimeOffset now)
            {
                for (var i = 0; i < discs.Length; i++)
                {
                    var goal = i < progress.Goals.Count ? progress.Goals[i] : null;
                    discs[i].gameObject.SetActive(goal != null);
                    counts[i].gameObject.SetActive(goal != null && !goal.Done);
                    if (goal == null)
                        continue;
                    discs[i].color = goal.Done ? Fern : Cream;
                    SetArt(arts[i], GoalArt(goal.Kind));
                    arts[i].enabled = arts[i].enabled && !goal.Done;
                    ticks[i].enabled = goal.Done;
                    counts[i].text = $"{goal.Count}/{goal.Target}";
                }

                // What finishing all three brings; then when the next ones come.
                reward.text = progress.BonusTaken ? ResetIn(now) : $"+{ProgressRules.AllGoalsBonus}";
                star.gameObject.SetActive(!progress.BonusTaken);
                reward.rectTransform.offsetMax = new Vector2(-Inner - (progress.BonusTaken ? 0 : 40), 0);
            }
        }
    }
}
