using System;
using System.Collections.Generic;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // The room's tab bar (docs/ui-and-progression-plan.md, slice 1). A room's care sheet shows one tab at a time:
    // Care (needs), Play (games, talk and photos), Grow (growth, routine) and Style (outfits and the room). Each
    // tab holds a handful of big tiles in one row, so the sheet stays short and the room stays in view. Tiles of
    // other tabs stay built but hidden (a CanvasGroup), so the rules that show or hide a tile keep working as before.
    // The header's star pill shows the household's stars and carer level and opens today's goals.
    public sealed partial class NurseryPreview
    {
        private enum RoomTab { Care = 0, Play = 1, Grow = 2, Style = 3 }

        private const float TabBarHeight = 92;

        private RoomTab roomTab;
        private readonly Dictionary<Button, RoomTab> tileTabs = new Dictionary<Button, RoomTab>();
        private TabBar careTabBar;
        private TabBar petTabBar;
        private Button starPill;
        private Text starPillCount;
        private Text starPillLevel;
        private int starPillShown = -1;
        private Image starPillDot;
        private float starPillPopAt = -1;

        private static readonly string[] TabTitles = { "Care", "Play", "Grow", "Style" };
        private static readonly string[] TabIcons = { "Heart", "Play", "Growth", "Style" };

        private void Tab(Button tile, RoomTab tab)
        {
            if (tile != null)
                tileTabs[tile] = tab;
        }

        private RoomTab TabOf(Button tile) => tile != null && tileTabs.TryGetValue(tile, out var tab) ? tab : RoomTab.Care;

        // A pet's verbs: the ones that are a game or time together are Play, the rest are Care.
        private static RoomTab TabOf(PetVerb verb)
        {
            switch (verb)
            {
                case PetVerb.Pet:
                case PetVerb.Wand:
                case PetVerb.Walk:
                case PetVerb.Fetch:
                case PetVerb.Wheel:
                case PetVerb.GentleHold:
                case PetVerb.FollowFinger:
                case PetVerb.FloorTime:
                    return RoomTab.Play;
                default:
                    return RoomTab.Care;
            }
        }

        private void PickRoomTab(RoomTab tab)
        {
            if (tab == roomTab)
                return;
            roomTab = tab;
            Clicked();
            careTabBar?.Show(roomTab);
            petTabBar?.Show(roomTab);
            LayoutCareSheet();
            LayoutPetSheet();
        }

        // A new room opens on Care.
        private void ResetRoomTab()
        {
            roomTab = RoomTab.Care;
            careTabBar?.Show(roomTab);
            petTabBar?.Show(roomTab);
        }

        // The tiles of the open tab that are shown, in order; every other tile is hidden but keeps its state.
        private List<(Button Button, float Weight)> TabTiles(IEnumerable<Button> tiles, Button wide)
        {
            var shown = new List<(Button Button, float Weight)>();
            foreach (var tile in tiles)
            {
                if (tile == null)
                    continue;
                var inTab = TabOf(tile) == roomTab;
                SetTileShown(tile, inTab);
                if (inTab && tile.gameObject.activeSelf)
                    shown.Add((tile, tile == wide ? 1.6f : 1));
            }

            return shown;
        }

        private static void SetTileShown(Button tile, bool shown)
        {
            var group = tile.GetComponent<CanvasGroup>() ?? tile.gameObject.AddComponent<CanvasGroup>();
            group.alpha = shown ? 1 : 0;
            group.blocksRaycasts = shown;
            group.interactable = shown;
        }

        // Up to five tiles share one row; more take two rows (the wider half on top). Returns the rows' height.
        private static float LayoutTabTiles(RectTransform grid, IReadOnlyList<(Button Button, float Weight)> tiles,
            float bottom, float tile, float gap)
        {
            var rows = tiles.Count > 5 ? 2 : 1;
            // Two rows of round buttons would fill the screen; they get a little smaller.
            if (rows == 2)
                tile *= 0.8f;
            var height = rows * tile + (rows - 1) * gap;
            grid.offsetMin = new Vector2(0, bottom);
            grid.offsetMax = new Vector2(0, bottom + height);
            if (rows == 1)
            {
                PlaceTileRow(tiles, 0, tiles.Count, 0, tile, gap);
            }
            else
            {
                var first = (tiles.Count + 1) / 2;
                PlaceTileRow(tiles, 0, first, tile + gap, tile, gap);
                PlaceTileRow(tiles, first, tiles.Count, 0, tile, gap);
            }

            return height;
        }

        // The header's star pill: a star, the stars to spend and the carer level. Tapping it opens today's goals.
        private void BuildStarPill()
        {
            starPill = ActionButton("Stars and level", headerCard, 0, 1, 0, 0, ShowGoalsFromRoom, StarGold, Ink);
            SoftShapes.Pill(starPill.image);
            Chunky(starPill.gameObject, StarEdge, 7);
            var label = starPill.GetComponentInChildren<Text>();
            label.gameObject.SetActive(false);
            IconAt("Star Icon", starPill.transform, "Star", Paper, new Vector2(0, 0.5f), new Vector2(34, 0), 34);
            starPillCount = Label("Star Count", starPill.transform, "0", 30, Ink, TextAnchor.MiddleLeft,
                new Vector2(56, 0), Vector2.one, new Vector2(-8, 0), FontStyle.Bold);
            starPillLevel = Label("Level", starPill.transform, "Lv 1", 20, Hex(0x6B4A00), TextAnchor.MiddleLeft,
                new Vector2(56, 0), Vector2.one, new Vector2(-8, 0), FontStyle.Bold);
            // The count's box is sized to its measured width, so it must never wrap ("26" broke into "2" over "6").
            starPillCount.horizontalOverflow = HorizontalWrapMode.Overflow;
            starPillLevel.horizontalOverflow = HorizontalWrapMode.Overflow;
            // A badge waiting to be claimed (the Journey) puts a small dot on the pill.
            var dot = Box("Claim Dot", starPill.transform, Vector2.one, Vector2.one, new Vector2(-18, -18), new Vector2(0, 0));
            starPillDot = Surface(dot, Amber);
            SoftShapes.Disc(starPillDot);
            dot.gameObject.SetActive(false);
            starPill.gameObject.SetActive(false);
        }

        // Keeps the pill's numbers current; a change gives it a little pop.
        private void UpdateStarPill()
        {
            if (starPill == null || household == null)
                return;
            var progress = household.Progress;
            if (progress.Stars != starPillShown)
            {
                if (starPillShown >= 0 && progress.Stars > starPillShown)
                    starPillPopAt = Time.unscaledTime;
                starPillShown = progress.Stars;
            }

            starPillCount.text = progress.Stars.ToString();
            starPillDot.gameObject.SetActive(Journey.Claimable(household.Journey) > 0 || household.HomeBuildable.HasValue);
            starPillLevel.text = "Lv " + progress.Level;
            var countWidth = TextWidth(starPillCount);
            starPillCount.rectTransform.offsetMax = new Vector2(-(StarPillWidth - 56 - countWidth), 0);
            starPillLevel.rectTransform.offsetMin = new Vector2(56 + countWidth + 10, 0);
        }

        private float StarPillWidth
        {
            get
            {
                if (starPillCount == null)
                    return 180;
                return Mathf.Clamp(56 + TextWidth(starPillCount) + 10 + TextWidth(starPillLevel) + 22, 150, 250);
            }
        }

        // Every frame: the pop after earning stars (a quick grow and settle).
        private void UpdateStarPillPop()
        {
            if (starPill == null)
                return;
            var t = starPillPopAt < 0 ? 1 : (Time.unscaledTime - starPillPopAt) / 0.45f;
            var scale = t >= 1 ? 1 : 1 + 0.18f * Mathf.Sin(Mathf.PI * t);
            starPill.transform.localScale = Vector3.one * scale;
        }

        private HouseholdView goalsReturn = HouseholdView.Home;

        private void ShowGoalsFromRoom()
        {
            goalsReturn = view;
            ShowGoals();
        }

        // Goals go back to the room they were opened from, or Home.
        private void CloseGoals()
        {
            var back = goalsReturn;
            goalsReturn = HouseholdView.Home;
            ReturnTo(back);
        }

        // The tab bar at the bottom of a room's panel: four icons on a soft pill track, the open one on a white pill.
        private sealed class TabBar
        {
            private readonly Image[] grounds = new Image[4];
            private readonly Text[] labels = new Text[4];
            private readonly Image[] icons = new Image[4];

            public RectTransform Root { get; }
            public Button[] Buttons { get; } = new Button[4];

            public TabBar(string objectName, Transform parent, Action<RoomTab> pick)
            {
                Root = Box(objectName, parent, Vector2.zero, Vector2.right, Vector2.zero, Vector2.zero);
                SoftShapes.Pill(Surface(Root, WithAlpha(Ink, 0.07f)));
                for (var i = 0; i < 4; i++)
                {
                    var tab = (RoomTab)i;
                    var cell = Box(TabTitles[i] + " Tab", Root, new Vector2(i / 4f, 0), new Vector2((i + 1) / 4f, 1),
                        new Vector2(6, 6), new Vector2(-6, -6));
                    grounds[i] = Surface(cell, Paper);
                    // Surfaces ignore taps by default; a tab must take them even while its ground is clear.
                    grounds[i].raycastTarget = true;
                    SoftShapes.Pill(grounds[i]);
                    SoftShapes.Lift(grounds[i].gameObject);
                    var button = cell.gameObject.AddComponent<Button>();
                    button.targetGraphic = grounds[i];
                    button.colors = Pressable();
                    button.onClick.AddListener(() => pick(tab));
                    Buttons[i] = button;
                    // Icons only: nothing to read.
                    icons[i] = IconAt("Icon", cell, TabIcons[i], Secondary, new Vector2(0.5f, 0.5f), Vector2.zero, 44);
                    labels[i] = Label("Label", cell, TabTitles[i], 23, Secondary, TextAnchor.MiddleCenter,
                        Vector2.zero, new Vector2(1, 0), new Vector2(0, 36), FontStyle.Bold);
                    labels[i].gameObject.SetActive(false);
                }
            }

            public void Show(RoomTab open)
            {
                for (var i = 0; i < 4; i++)
                {
                    var on = i == (int)open;
                    grounds[i].color = on ? Paper : new Color(1, 1, 1, 0);
                    labels[i].color = on ? FernDeep : Secondary;
                    icons[i].color = on ? Hex(0xE2523F) : WithAlpha(Ink, 0.8f);
                    var shade = grounds[i].GetComponent<UnityEngine.UI.Shadow>();
                    if (shade != null)
                        shade.enabled = on;
                }
            }

            // A red dot on a tab that holds what the pet wants (null: none), breathing with Pulse.
            private readonly Image[] dots = new Image[4];

            public void SetDot(RoomTab? tab)
            {
                for (var i = 0; i < 4; i++)
                {
                    var on = tab.HasValue && (int)tab.Value == i;
                    if (dots[i] == null)
                    {
                        if (!on)
                            continue;
                        var cell = Buttons[i].transform;
                        var rect = Box("Want dot", cell, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(14, 8),
                            new Vector2(34, 28));
                        dots[i] = Surface(rect, Hex(0xE2523F));
                        SoftShapes.Disc(dots[i]);
                        dots[i].raycastTarget = false;
                    }

                    dots[i].gameObject.SetActive(on);
                }
            }

            public void Pulse(float now)
            {
                foreach (var dot in dots)
                {
                    if (dot != null && dot.gameObject.activeSelf)
                        dot.rectTransform.localScale = Vector3.one * (1 + 0.18f * Mathf.Max(0, Mathf.Sin(now * 5)));
                }
            }

            public void Place(float bottom, float height)
            {
                Root.offsetMin = new Vector2(0, bottom);
                Root.offsetMax = new Vector2(0, bottom + height);
            }
        }
    }
}
