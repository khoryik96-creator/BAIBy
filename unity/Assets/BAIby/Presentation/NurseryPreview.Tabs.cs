using System;
using System.Collections.Generic;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // The room's tab bar (docs/ui-and-progression-plan.md, slice 1). A room's care sheet shows one tab at a time:
    // Care (one tile for each need), Play (games, talk and photos), Grow (growth, routine) and Style (outfits and the
    // room). Each tab holds a handful of big tiles in one row, so the sheet stays short and the room stays in view. Tiles
    // of other tabs stay built but hidden (a CanvasGroup), so the rules that show or hide a tile keep working as before.
    // The header's star pill shows the stars to spend and opens today's goals.
    public sealed partial class NurseryPreview
    {
        private enum RoomTab { Care = 0, Play = 1, Grow = 2, Style = 3 }

        private RoomTab roomTab;
        private readonly Dictionary<Button, RoomTab> tileTabs = new Dictionary<Button, RoomTab>();
        private TabBar careTabBar;
        private TabBar petTabBar;
        private Button starPill;
        private Text starPillCount;
        private int starPillShown = -1;
        private Image starPillDot;
        private float starPillPopAt = -1;

        private static readonly (string Name, string Label, string Icon)[] RoomTabs =
        {
            ("Care Tab", "Care", "Heart"), ("Play Tab", "Play", "Play"), ("Grow Tab", "Grow", "Growth"), ("Style Tab", "Style", "Style")
        };

        private void Tab(Button tile, RoomTab tab)
        {
            if (tile != null)
                tileTabs[tile] = tab;
        }

        private RoomTab TabOf(Button tile) => tile != null && tileTabs.TryGetValue(tile, out var tab) ? tab : RoomTab.Care;

        // A pet's verbs: the ones that are a game or time together are Play, the rest are Care. A verb that is the best
        // way to fill a need is Care whatever it is (BuildPetVerbs), so every need has its tile there.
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
            careTabBar?.Show((int)roomTab);
            petTabBar?.Show((int)roomTab);
            LayoutCareSheet();
            LayoutPetSheet();
        }

        // A new room opens on Care.
        private void ResetRoomTab()
        {
            roomTab = RoomTab.Care;
            careTabBar?.Show((int)roomTab);
            petTabBar?.Show((int)roomTab);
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
                    shown.Add((tile, tile == wide ? 1.4f : 1));
            }

            return shown;
        }

        private static void SetTileShown(Button tile, bool shown)
        {
            // Not with ??: in the Editor a missing component is not a real null.
            if (!tile.TryGetComponent(out CanvasGroup group))
                group = tile.gameObject.AddComponent<CanvasGroup>();
            group.alpha = shown ? 1 : 0;
            group.blocksRaycasts = shown;
            group.interactable = shown;
        }

        // Up to five tiles share one row; more take two rows (the wider half on top). Returns the rows' height.
        private static float LayoutTabTiles(RectTransform grid, IReadOnlyList<(Button Button, float Weight)> tiles,
            float bottom, float tile, float gap)
        {
            var rows = tiles.Count > 5 ? 2 : 1;
            // Two rows of tiles would fill the screen; they get a little smaller.
            if (rows == 2)
                tile *= 0.8f;
            var height = rows * tile + (rows - 1) * gap;
            grid.offsetMin = new Vector2(0, bottom);
            grid.offsetMax = new Vector2(0, bottom + height);
            if (rows == 1)
            {
                // Five tiles stand closer, so each is still wide enough for its name.
                PlaceTileRow(tiles, 0, tiles.Count, 0, tile, tiles.Count > 4 ? Mathf.Min(gap, 12) : gap);
            }
            else
            {
                var first = (tiles.Count + 1) / 2;
                PlaceTileRow(tiles, 0, first, tile + gap, tile, gap);
                PlaceTileRow(tiles, first, tiles.Count, 0, tile, gap);
            }

            return height;
        }

        // The header's star pill: the stars to spend. Tapping it opens today's goals.
        private void BuildStarPill(RectTransform top)
        {
            starPill = Chunk("Stars and level", top, ShowGoalsFromRoom, Butter);
            ArtAt("Star Icon", starPill.transform, "Star", new Vector2(0, 0.5f), new Vector2(42, 1), 50);
            starPillCount = Label("Star Count", starPill.transform, "0", 36, Ink, TextAnchor.MiddleLeft,
                new Vector2(StarPillLead, 0), Vector2.one, Vector2.zero, FontStyle.Bold);
            // The count's box is sized to its measured width, so it must never wrap ("26" broke into "2" over "6").
            starPillCount.horizontalOverflow = HorizontalWrapMode.Overflow;
            // A badge waiting to be claimed (the Journey) puts a small dot on the pill.
            starPillDot = Dot("Claim Dot", starPill.transform);
            starPill.gameObject.SetActive(false);
        }

        private const float StarPillLead = 72;

        // Keeps the pill's number current; a change gives it a little pop.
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
        }

        private float StarPillWidth =>
            starPillCount == null ? 130 : Mathf.Clamp(StarPillLead + TextWidth(starPillCount) + 26, 118, 230);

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

        // A row of tabs on one bar, each a line icon over its name and the open one a yellow chip: a room's tabs, the main menu
        // and the Journey's pages.
        private sealed class TabBar
        {
            private readonly Image[] grounds;
            private readonly Text[] labels;
            private readonly Image[] icons;
            private readonly Image[] dots;

            public RectTransform Root { get; }
            public Button[] Buttons { get; }

            // Each tab's object name, its word and its icon.
            public TabBar(string objectName, Transform parent, IReadOnlyList<(string Name, string Label, string Icon)> tabs, Action<int> pick,
                int word = 26)
            {
                var count = tabs.Count;
                Buttons = new Button[count];
                grounds = new Image[count];
                labels = new Text[count];
                icons = new Image[count];
                dots = new Image[count];
                Root = Box(objectName, parent, Vector2.zero, Vector2.right, Vector2.zero, Vector2.zero);
                var bar = Surface(Root, Cream);
                SoftShapes.Radius(bar, Px(22));
                Sticker(bar);
                for (var i = 0; i < count; i++)
                {
                    var tab = i;
                    var cell = Box(tabs[i].Name, Root, new Vector2(i / (float)count, 0), new Vector2((i + 1f) / count, 1),
                        new Vector2(i == 0 ? 11 : 4, 11), new Vector2(i == count - 1 ? -11 : -4, -11));
                    grounds[i] = Surface(cell, Honey);
                    // Surfaces ignore taps by default; a tab must take them even while its ground is clear.
                    grounds[i].raycastTarget = true;
                    SoftShapes.Radius(grounds[i], Px(16));
                    Edge(grounds[i]);
                    var button = cell.gameObject.AddComponent<Button>();
                    button.targetGraphic = grounds[i];
                    button.colors = Pressable();
                    button.onClick.AddListener(() => pick(tab));
                    Buttons[i] = button;
                    icons[i] = IconAt("Icon", cell, tabs[i].Icon, Ink, new Vector2(0.5f, 1), Vector2.zero, 44);
                    labels[i] = Label("Label", cell, tabs[i].Label, word, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one,
                        Vector2.zero, FontStyle.Bold);
                    SetRole(labels[i], TextRole.Heading);
                    dots[i] = Surface(Box("Want dot", cell, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(16, -30),
                        new Vector2(44, -2)), Berry);
                    SoftShapes.Disc(dots[i]);
                    Edge(dots[i]);
                    dots[i].gameObject.SetActive(false);
                }
            }

            public void Show(int open)
            {
                for (var i = 0; i < Buttons.Length; i++)
                {
                    var on = i == open;
                    // Clear, the ground hides its outline too.
                    grounds[i].color = WithAlpha(Honey, on ? 1 : 0);
                    labels[i].color = on ? Ink : Secondary;
                    icons[i].color = on ? Ink : Secondary;
                }
            }

            // A dot on a tab that holds something waiting; the pet's wish breathes with Pulse.
            public void SetDot(int tab, bool on) => dots[tab].gameObject.SetActive(on);

            // A dot on this tab alone (null: on none).
            public void SetDot(RoomTab? tab)
            {
                for (var i = 0; i < dots.Length; i++)
                    SetDot(i, tab.HasValue && (int)tab.Value == i);
            }

            public void Pulse(float now)
            {
                foreach (var dot in dots)
                {
                    if (dot.gameObject.activeSelf)
                        dot.rectTransform.localScale = Vector3.one * (1 + 0.18f * Mathf.Max(0, Mathf.Sin(now * 5)));
                }
            }

            // Under the title at the top of a page.
            public void PlaceInHeader(float top, float height)
            {
                Place(0, height);
                Root.anchorMin = Vector2.up;
                Root.anchorMax = Vector2.one;
                Root.offsetMin = new Vector2(0, -top - height);
                Root.offsetMax = new Vector2(0, -top);
                Root.GetComponent<Image>().color = Paper;
            }

            public void Place(float bottom, float height)
            {
                Root.offsetMin = new Vector2(0, bottom);
                Root.offsetMax = new Vector2(0, bottom + height);
                // The icon over the name, together in the middle of the chip.
                var inside = height - 22;
                var icon = Mathf.Min(44, inside * 0.5f);
                const float word = 30;
                var top = (inside - icon - word) / 2;
                for (var i = 0; i < Buttons.Length; i++)
                {
                    icons[i].rectTransform.offsetMin = new Vector2(-icon / 2, -top - icon);
                    icons[i].rectTransform.offsetMax = new Vector2(icon / 2, -top);
                    Stretch(labels[i].rectTransform, 0, 0, top + icon, top + icon + word);
                }
            }
        }
    }
}
