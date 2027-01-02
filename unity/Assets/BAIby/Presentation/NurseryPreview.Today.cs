using System;
using BAIby.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Today's three goals (docs/ui-and-progression-plan.md): each with its picture, how far along it is and, once done, a tick.
    // They are behind the stars, on every page.
    public sealed partial class NurseryPreview
    {
        // A goal's own picture, wherever it shows.
        private static string GoalArt(GoalKind kind)
        {
            switch (kind)
            {
                case GoalKind.OnTime: return "Clock";
                case GoalKind.Meals: return "KibbleBowl";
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
    }
}
