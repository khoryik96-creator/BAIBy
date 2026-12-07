using System;
using BAIby.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // The dream home (docs/ui-and-progression-plan.md, long-term goals): the Journey's Home page. A little house of six
    // rooms under a roof; each room fills with colour once built, the one the goals have opened shows Build, and the
    // rest wait under a lock. One line and a bar say how far the next room is.
    public sealed partial class NurseryPreview
    {
        private DreamHomePage dreamHomePage;

        // A tap on a room: builds it when the goals have opened it; otherwise says what it brings or when it opens.
        private void TapHomeArea(HomeArea area)
        {
            if (household.HomeBuildable != area)
            {
                dreamHomePage.Feedback.text = DreamHome.IsBuilt(household.HomeBuilt, area)
                    ? $"{DreamHome.Name(area)}: {DreamHome.Gift(area).ToLowerInvariant()} in the pets' rooms."
                    : $"{DreamHome.Name(area)} opens at {DreamHome.GoalsFor(area)} goals.";
                return;
            }

            try
            {
                if (household.BuildHomeArea() is HomeArea built)
                {
                    FloatHearts(8, "Home");
                    Sfx("levelup", 0.8f);
                    dreamHomePage.Feedback.text = $"{DreamHome.Name(built)} built! {DreamHome.Gift(built)} for the pets.";
                    ShowUnlock(built);
                }
            }
            catch (Exception error)
            {
                ReportFailure(error, "That room couldn't be saved. Please try again.");
                return;
            }

            ShowDreamHome();
            UpdateStarPill();
            RefreshHomeProps();
        }

        // The props in every pet's room: one for each area built. A Web preview can show more with ?home=N (display
        // only; nothing is saved), to look at a room with them all.
        private void RefreshHomeProps() => petStage?.SetHomeProps(Math.Max(household?.HomeBuilt ?? 0, PreviewHome));

        private static int? previewHome;

        private static int PreviewHome
        {
            get
            {
                if (previewHome.HasValue)
                    return previewHome.Value;
                previewHome = 0;
#if UNITY_WEBGL || UNITY_EDITOR || DEVELOPMENT_BUILD
                var url = UnityEngine.Application.absoluteURL ?? string.Empty;
                var at = url.IndexOf("home=", StringComparison.Ordinal);
                if (at > 0 && (url[at - 1] == '?' || url[at - 1] == '&') && at + 5 < url.Length &&
                    int.TryParse(url.Substring(at + 5, 1), out var shown))
                    previewHome = DreamHome.Clamp(shown);
#endif
                return previewHome.Value;
            }
        }

        private void ShowDreamHome() => dreamHomePage?.Show(household.HomeBuilt, household.GoalsMet);

        private sealed class DreamHomePage
        {
            private const float Top = 150;
            private const float RoofHeight = 120;
            private const float RoomHeight = 176;
            // Where each area sits: bottom row first (garden, pool), then the playroom and kitchen, then up under the roof.
            private static readonly Vector2Int[] Cells =
            {
                new Vector2Int(0, 2), new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(0, 0), new Vector2Int(1, 2),
                new Vector2Int(1, 0),
            };

            private static readonly Color Roof = Hex(0xE8A598);
            private static readonly Color Walls = Hex(0xFFF8EC);

            private readonly Image[] grounds = new Image[DreamHome.Count];
            private readonly Image[] icons = new Image[DreamHome.Count];
            private readonly Text[] names = new Text[DreamHome.Count];
            private readonly GameObject[] builds = new GameObject[DreamHome.Count];
            private readonly Text line;
            private readonly RectTransform fill;

            public Text Feedback { get; }

            public DreamHomePage(RectTransform root, Action<HomeArea> tap)
            {
                // The roof: a wide soft rhombus whose top half shows above the walls.
                var roofHolder = Box("Roof", root, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, Vector2.zero);
                roofHolder.anchoredPosition = new Vector2(0, -(Top + RoofHeight + 6));
                roofHolder.localScale = new Vector3(2f, 0.68f, 1);
                var roof = Box("Roof shape", roofHolder, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-124, -124),
                    new Vector2(124, 124));
                roof.localRotation = Quaternion.Euler(0, 0, 45);
                SoftShapes.Radius(Surface(roof, Roof), Px(22));
                var chimney = Box("Chimney", root, new Vector2(0.72f, 1), new Vector2(0.72f, 1), new Vector2(-22, -(Top + 96)),
                    new Vector2(22, -(Top + 24)));
                SoftShapes.Radius(Surface(chimney, Roof), Px(8));
                chimney.SetAsFirstSibling();

                var walls = Box("Walls", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(walls, 0.04f, 0.96f, Top + RoofHeight, Top + RoofHeight + 3 * RoomHeight + 24);
                SoftShapes.Radius(Surface(walls, Walls), Px(22));

                for (var i = 0; i < DreamHome.Count; i++)
                {
                    var area = DreamHome.Areas[i];
                    var cell = Cells[i];
                    var top = 12 + cell.y * RoomHeight;
                    var room = Box(DreamHome.Name(area), walls, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    PlaceFromTop(room, cell.x * 0.5f, (cell.x + 1) * 0.5f, top, top + RoomHeight - 12, cell.x == 0 ? 12 : 6,
                        cell.x == 0 ? 6 : 12);
                    grounds[i] = Surface(room, Mist);
                    grounds[i].raycastTarget = true;
                    SoftShapes.Radius(grounds[i], Px(18));
                    var button = room.gameObject.AddComponent<Button>();
                    button.targetGraphic = grounds[i];
                    button.colors = Pressable();
                    button.onClick.AddListener(() => tap(area));
                    icons[i] = IconAt("Icon", room, AreaIcon(area), Ink, new Vector2(0.5f, 1), new Vector2(0, -58), 62);
                    names[i] = Label("Name", room, DreamHome.Name(area), 22, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one,
                        Vector2.zero, FontStyle.Bold);
                    FitText(names[i], 15, 22);
                    names[i].rectTransform.anchorMax = new Vector2(1, 0);
                    names[i].rectTransform.offsetMin = new Vector2(8, 10);
                    names[i].rectTransform.offsetMax = new Vector2(-8, 46);
                    // The room the goals have opened: a Build pill where its name would be.
                    var pill = Box("Build", room, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-62, 8), new Vector2(62, 50));
                    SoftShapes.Pill(Surface(pill, Fern));
                    Label("Label", pill, "Build", 22, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero,
                        FontStyle.Bold);
                    builds[i] = pill.gameObject;
                }

                var under = Top + RoofHeight + 3 * RoomHeight + 44;
                line = Label("Next room", root, "", 24, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(line, 16, 24);
                PlaceFromTop(line.rectTransform, 0.04f, 0.96f, under, under + 40, 4, 4);
                var track = Box("Track", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(track, 0.04f, 0.96f, under + 48, under + 62, 4, 4);
                SoftShapes.Pill(Surface(track, Divider));
                fill = Box("Fill", track, Vector2.zero, new Vector2(0, 1), Vector2.zero, Vector2.zero);
                SoftShapes.Pill(Surface(fill, Fern));
                Feedback = Label("Home feedback", root, "", 22, Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(Feedback, 15, 22);
                PlaceFromTop(Feedback.rectTransform, 0.04f, 0.96f, under + 70, under + 112, 4, 4);
            }

            public void Show(int built, long goals)
            {
                var buildable = DreamHome.Buildable(built, goals);
                for (var i = 0; i < DreamHome.Count; i++)
                {
                    var area = DreamHome.Areas[i];
                    var done = DreamHome.IsBuilt(built, area);
                    var ready = buildable == area;
                    grounds[i].color = done ? Tint(area) : ready ? FernSoft : Mist;
                    icons[i].sprite = Icon(done || ready ? AreaIcon(area) : "Lock");
                    icons[i].color = done ? Ink : ready ? FernDeep : WithAlpha(Secondary, 0.55f);
                    names[i].color = done ? Ink : Secondary;
                    names[i].gameObject.SetActive(!ready);
                    builds[i].SetActive(ready);
                }

                var next = DreamHome.Next(goals);
                if (buildable.HasValue)
                    line.text = $"Tap {DreamHome.Name(buildable.Value)} to build it!";
                else if (next.HasValue)
                    line.text = $"{DreamHome.Name(next.Value)}: {goals} / {DreamHome.GoalsFor(next.Value)} goals";
                else
                    line.text = "Your dream home is all built!";
                var from = next.HasValue && (int)next.Value > 0 ? DreamHome.GoalsFor(DreamHome.Areas[(int)next.Value - 1]) : 0;
                var share = next.HasValue
                    ? Mathf.Clamp01((float)(goals - from) / Math.Max(1, DreamHome.GoalsFor(next.Value) - from))
                    : 1f;
                fill.anchorMax = new Vector2(share, 1);
                fill.gameObject.SetActive(share > 0.03f);
            }

            private static string AreaIcon(HomeArea area)
            {
                switch (area)
                {
                    case HomeArea.Garden: return "Sun";
                    case HomeArea.Playroom: return "Blocks";
                    case HomeArea.Kitchen: return "Bowl";
                    case HomeArea.Bedroom: return "Rest";
                    case HomeArea.Pool: return "Bath";
                    default: return "Explore";
                }
            }

            internal static Color Tint(HomeArea area)
            {
                switch (area)
                {
                    case HomeArea.Garden: return Leaf;
                    case HomeArea.Playroom: return Lilac;
                    case HomeArea.Kitchen: return Peach;
                    case HomeArea.Bedroom: return Sky;
                    case HomeArea.Pool: return Mint;
                    default: return Butter;
                }
            }
        }
    }
}
