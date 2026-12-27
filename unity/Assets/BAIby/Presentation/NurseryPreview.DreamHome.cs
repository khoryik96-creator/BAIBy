using System;
using BAIby.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // The dream home (docs/ui-and-progression-plan.md, long-term goals): the Journey's House tab. A little house of six rooms
    // under a red roof; a room fills with colour and its own thing once built, the one the goals have opened shows Build, and
    // the rest are still pale. A card under the house says how far the next room is.
    public sealed partial class NurseryPreview
    {
        private DreamHomePage dreamHomePage;

        // A tap on a room: builds it when the goals have opened it; otherwise says what it brings or when it opens.
        private void TapHomeArea(HomeArea area)
        {
            if (household.HomeBuildable != area)
            {
                journeyPanel.Feedback.text = AreaTip(area, household.HomeBuilt, household.GoalsMet);
                return;
            }

            try
            {
                if (household.BuildHomeArea() is HomeArea built)
                {
                    FloatHearts(8, "House");
                    Sfx("levelup", 0.8f);
                    journeyPanel.Feedback.text = TripGift(built) is (string, string, string) trips
                        ? $"{DreamHome.Name(built)} built! {DreamHome.Gift(built)}, and {trips.Item1}."
                        : $"{DreamHome.Name(built)} built! {DreamHome.Gift(built)} for the pets.";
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

        // The house as it is now, on what to do next for the room being worked toward.
        private void ShowDreamHome()
        {
            if (dreamHomePage != null)
            {
                dreamHomePage.Show(household.HomeBuilt, household.GoalsMet);
                var aim = GoalTarget(household.HomeBuilt, household.GoalsMet);
                dreamHomePage.Tip.text = aim.HasValue ? AreaTip(aim.Value.Area, household.HomeBuilt, household.GoalsMet) : "";
            }

            journeyPanel?.SetRoomReady(household.HomeBuildable.HasValue);
            UpdateMenuDots();
        }

        private sealed class DreamHomePage
        {
            private const float RoofHeight = 211;
            private const float WallsTop = 182;
            private const float RoomHeight = 176;
            private const float RoomGap = 14;
            private const float WallsHeight = 3 * RoomHeight + 2 * RoomGap + 58;
            private const float NextTop = WallsTop + WallsHeight + 34;
            public const float Height = NextTop + 176 + 24 + 92;

            // Where each area sits: bottom row first (garden, pool), then the playroom and kitchen, then up under the roof.
            private static readonly Vector2Int[] Cells =
            {
                new Vector2Int(0, 2), new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(0, 0), new Vector2Int(1, 2),
                new Vector2Int(1, 0),
            };

            private readonly Room[] rooms = new Room[DreamHome.Count];
            private readonly Text title;
            private readonly Text count;
            private readonly Image fill;

            // What to do next, under the bar.
            public Text Tip { get; }

            private sealed class Room
            {
                public Image Ground;
                public Image Floor;
                public Image Art;
                public Image Lock;
                public RectTransform Tag;
                public Image TagGround;
                public Text Name;
            }

            public DreamHomePage(RectTransform root, Action<HomeArea> tap, Action showRoad)
            {
                var walls = Box("Walls", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(walls, 0, 1, WallsTop, WallsTop + WallsHeight, 34, 34);
                var brick = Surface(walls, Paper);
                SoftShapes.Radius(brick, Px(12));
                Sticker(brick, 3, 5);
                for (var i = 0; i < DreamHome.Count; i++)
                    rooms[i] = BuildRoom(walls, i, tap);
                var roof = Surface(Box("Roof", root, Vector2.up, Vector2.one, new Vector2(0, -RoofHeight), Vector2.zero), Color.white);
                SetArt(roof, "Roof");

                // The next room: how many goals it needs and the first step toward them.
                var card = Box("Next Room", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(card, 0, 1, NextTop, NextTop + 176);
                SoftShapes.Radius(Surface(card, Butter), Px(22));
                title = Label("Next room", card, "", 35, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(title, 26, 35);
                PlaceFromTop(title.rectTransform, 0, 0.62f, 12, 60, 28);
                count = Label("Next room goals", card, "", 26, Secondary, TextAnchor.MiddleRight, Vector2.zero, Vector2.one, Vector2.zero);
                PlaceFromTop(count.rectTransform, 0.5f, 1, 12, 60, 0, 28);
                var track = Box("Track", card, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(track, 0, 1, 66, 92, 26, 26);
                fill = Bar("Fill", track, Fern);
                Tip = Label("Home feedback", card, "", 26, Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(Tip, 21, 26);
                PlaceFromTop(Tip.rectTransform, 0, 1, 98, 168, 28, 28);

                var road = ActionButton("Open road", root, 0, 1, 0, 0, showRoad, Paper, Ink);
                road.GetComponentInChildren<Text>().text = "Walk the whole road";
                PlaceFromTop((RectTransform)road.transform, 0.14f, 0.86f, NextTop + 200, NextTop + 200 + 82);
                WithIcon(road, "Path");
            }

            private static Room BuildRoom(RectTransform walls, int index, Action<HomeArea> tap)
            {
                var area = DreamHome.Areas[index];
                var cell = Cells[index];
                var room = new Room();
                var top = 40 + cell.y * (RoomHeight + RoomGap);
                var root = Box(DreamHome.Name(area), walls, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(root, cell.x * 0.5f, (cell.x + 1) * 0.5f, top, top + RoomHeight, cell.x == 0 ? 20 : RoomGap / 2,
                    cell.x == 0 ? RoomGap / 2 : 20);
                room.Ground = Surface(root, Cream);
                room.Ground.raycastTarget = true;
                SoftShapes.Radius(room.Ground, Px(14));
                Edge(room.Ground, 2.5f);
                // The floor its thing stands on, cut to the room's round corners.
                var rim = Px(2.5f) - 0.6f;
                room.Floor = Surface(Box("Floor", root, Vector2.zero, Vector2.one, new Vector2(rim, rim), new Vector2(-rim, -rim)), Divider);
                SetArt(room.Floor, "RoomFloor");
                room.Floor.gameObject.AddComponent<PictureShape>().Set(Px(14) - rim, new Vector2(0.5f, 0));
                room.Art = Surface(Box("Art", root, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-66, 40), new Vector2(66, 172)),
                    Color.white);
                room.Art.sprite = AreaArt(area);
                room.Art.preserveAspect = true;
                room.Lock = ArtAt("Lock", root, "Lock", new Vector2(1, 1), new Vector2(-32, -34), 44);
                room.Tag = Box("Sign", root, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-96, 10), new Vector2(96, 56));
                room.TagGround = Surface(room.Tag, Paper);
                SoftShapes.Pill(room.TagGround);
                Edge(room.TagGround, 2);
                room.Name = Label("Name", room.Tag, "", 27, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                SetRole(room.Name, TextRole.Heading);
                root.gameObject.AddComponent<PressBounce>();
                var button = root.gameObject.AddComponent<Button>();
                button.targetGraphic = room.Ground;
                button.colors = Pressable();
                button.onClick.AddListener(Clicked);
                button.onClick.AddListener(() => tap(area));
                return room;
            }

            public void Show(int built, long goals)
            {
                var buildable = DreamHome.Buildable(built, goals);
                for (var i = 0; i < DreamHome.Count; i++)
                {
                    var area = DreamHome.Areas[i];
                    var done = DreamHome.IsBuilt(built, area);
                    var ready = buildable == area;
                    var room = rooms[i];
                    room.Ground.color = done ? Tint(area) : ready ? Butter : Cream;
                    room.Floor.color = done || ready ? Hex(0xF0C894) : Divider;
                    // A room still to come is a shadow of its thing.
                    room.Art.color = done ? Color.white : ready ? new Color(1, 1, 1, 0.9f) : WithAlpha(Ink, 0.16f);
                    room.Lock.enabled = !done && !ready;
                    room.Name.text = ready ? "Build it!" : DreamHome.Name(area);
                    room.Name.color = done || ready ? Ink : Secondary;
                    room.TagGround.color = ready ? Fern : done ? Paper : Cream;
                    // What can be built stands on a lip; a name only names.
                    Sticker(room.TagGround, 2, ready ? 4 : 0);
                }

                var next = DreamHome.Next(goals);
                title.text = buildable.HasValue ? $"{DreamHome.Name(buildable.Value)} is ready!"
                    : next.HasValue ? "Next: " + DreamHome.Name(next.Value) : "Your dream home is done!";
                count.text = buildable.HasValue || !next.HasValue ? string.Empty : $"{goals} of {DreamHome.GoalsFor(next.Value)} goals";
                var from = next.HasValue && (int)next.Value > 0 ? DreamHome.GoalsFor(DreamHome.Areas[(int)next.Value - 1]) : 0;
                SetBar(fill, buildable.HasValue || !next.HasValue ? 1
                    : Mathf.Clamp01((float)(goals - from) / Math.Max(1, DreamHome.GoalsFor(next.Value) - from)));
            }

            internal static Color Tint(HomeArea area)
            {
                switch (area)
                {
                    case HomeArea.Garden: return Mint;
                    case HomeArea.Playroom: return Lilac;
                    case HomeArea.Kitchen: return Peach;
                    case HomeArea.Bedroom: return Sky;
                    case HomeArea.Pool: return Hex(0xC9EEF4);
                    default: return FernSoft;
                }
            }
        }
    }
}
