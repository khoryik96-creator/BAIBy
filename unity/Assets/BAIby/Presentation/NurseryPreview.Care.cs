using System;
using System.Collections.Generic;
using BAIby.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // A room's frame (docs/interface-style.md): along the top, the way Home, the little one's name plate and the stars; at
    // the bottom, the care sheet with the open tab's name, today's goals, one line saying what just happened or what is
    // needed, the tab's tiles and the tabs. The middle is the little one's: nothing covers it but the small bubble by its
    // head that says how it feels (NurseryPreview.Thought). A need's bar sits on the tile that fills it.
    //
    // The world baby keeps its size while the canvas follows the screen, so the sheet's tiles shrink on short screens (a
    // desktop window) to keep the baby's face clear.
    public sealed partial class NurseryPreview
    {
        private const float HeaderTop = 20;
        private const float HeaderRow = 92;
        private const float HeaderGap = 18;
        private const float ChipHeight = 54;
        private const float StackWidth = 660;
        // The name plate's right end: the baby's health, or a pet's three hearts of bond.
        private const float PlateBlock = 112;

        private RectTransform headerCard;
        private Button namePlate;
        private GameObject healthBlock;
        private RectTransform careHead;
        private RectTransform careActions;
        private Text careTitle;
        private TileFace rattleTile;
        private TileFace plushTile;
        private readonly List<Button> careTiles = new List<Button>();
        private Vector2 laidOutArea = new Vector2(-1, -1);
        private string laidOutWords;

        private void BuildHeader()
        {
            var top = Box("Header", safeArea, new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                new Vector2(-StackWidth / 2, -HeaderTop - HeaderRow), new Vector2(StackWidth / 2, -HeaderTop));
            header = top.gameObject;

            homeChip = ArtButton("Home", top, "House", ShowHome, Paper);
            homeDot = Dot("Home Attention", homeChip.transform);
            homeChip.gameObject.SetActive(false);

            // The name plate. In a room a tap on it opens how the little one is growing.
            headerCard = Box("Header Card", top, new Vector2(0, 1), Vector2.one, new Vector2(0, -HeaderRow), Vector2.zero);
            var plate = Card(headerCard, Paper, Px(18));
            plate.raycastTarget = true;
            plate.gameObject.AddComponent<PressBounce>();
            namePlate = plate.gameObject.AddComponent<Button>();
            namePlate.targetGraphic = plate;
            namePlate.colors = Pressable();
            namePlate.onClick.AddListener(Clicked);
            namePlate.onClick.AddListener(OpenGrowth);
            title = Label("Baby Name", plate.transform, "Your nursery", 38, Ink, TextAnchor.MiddleLeft,
                Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
            FitText(title, 22, 38);
            age = Label("Age", plate.transform, "", 25, Secondary, TextAnchor.MiddleLeft,
                Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
            FitText(age, 20, 25);

            var block = Box("Health Block", plate.transform, new Vector2(1, 0.5f), new Vector2(1, 0.5f),
                new Vector2(-PlateBlock - 20, -20), new Vector2(-20, 20));
            healthBlock = block.gameObject;
            ArtAt("Health Heart", block, "Heart", new Vector2(0, 0.5f), new Vector2(20, 0), 42);
            health = Meter("Health", block, HealthBar);
            health.Root.anchorMin = new Vector2(0, 0.5f);
            health.Root.anchorMax = new Vector2(1, 0.5f);
            health.Root.offsetMin = new Vector2(46, -11);
            health.Root.offsetMax = new Vector2(0, 11);
            BuildStarPill(top);
            BuildPawPower(top);
            BuildCrownChip(top);
        }

        // A small berry dot on a control's corner: something waits there.
        private static Image Dot(string objectName, Transform parent)
        {
            var dot = Surface(Box(objectName, parent, Vector2.one, Vector2.one, new Vector2(-22, -22), new Vector2(10, 10)), Berry);
            SoftShapes.Disc(dot);
            Edge(dot);
            dot.gameObject.SetActive(false);
            return dot;
        }

        private void OpenGrowth()
        {
            if (view == HouseholdView.PetRoom)
                ShowPetPanel(PetPanel.Growth);
            else if (view == HouseholdView.Nursery && session?.State != null)
                ShowPanel(NurseryPanel.Development);
        }

        private void BuildCareSheet(RectTransform panel)
        {
            (careHead, careTitle, status) = RoomHeading("Care Heading", panel, "Reaction");
            newSoundNotice = BuildNewSoundNotice(careHead);
            BuildHeadingChips(careHead);

            careActions = Box("Care Actions", panel, Vector2.zero, Vector2.right, Vector2.zero, Vector2.zero);
            feedButton = CareTile("Feed", careActions, "Feed", "Bottle", () => ShowPanel(NurseryPanel.Feeding));
            sootheButton = CareTile("Soothe", careActions, "Soothe", "Pacifier", () => Care(CareAction.Soothe));
            restButton = CareTile("Rest", careActions, "Rest", "Moon", () => Care(CareAction.Rest));
            washUpButton = CareTile("Wash up", careActions, "Wash", "Tub", () => ShowPanel(NurseryPanel.Hygiene));
            satiety = TileMeter("Fullness", feedButton, FullnessBar);
            comfort = TileMeter("Comfort", sootheButton, ComfortBar);
            energy = TileMeter("Energy", restButton, EnergyBar);
            cleanliness = TileMeter("Cleanliness", washUpButton, CleanBar);
            var rattle = CareTile("Play with rattle", careActions, "Rattle", "Rattle", () => BabyGameTapped(CareAction.Play, Toy.Rattle));
            var plush = CareTile("Play with plush", careActions, "Teddy", "Teddy", () => BabyGameTapped(CareAction.Play, Toy.Plush));
            rattleTile = rattle.GetComponent<TileFace>();
            plushTile = plush.GetComponent<TileFace>();
            FavoriteHeart("Favorite rattle", rattleTile);
            FavoriteHeart("Favorite plush", plushTile);
            // Talk time, once First words are reached.
            talkButton = CareTile("Talk", careActions, "Talk", "Talk", OpenTalk);
            // Not care: a journal photo of the moment, three a day.
            photoButton = CareTile("Take a photo", careActions, "Photo", "Camera", TakePhoto);
            // The Arcade: Bubble pop, as many rounds as you like.
            var arcadeTile = CareTile("Arcade", careActions, "Arcade", "Arcade", ShowArcade);
            // Grow: growth and the journal, the routine (BuildRoutine adds it) and, in Developer mode, Next day.
            developmentButton = CareTile("Development", careActions, "Growth", "Sprout",
                () => ShowPanel(NurseryPanel.Development));
            var upgradesTile = CareTile("Upgrades", careActions, "Upgrades", "Hammer", ShowUpgrades);
            previewDayButton = CareTile("Preview next day", careActions, "Next day", "Sunrise", NextPreviewDay);
            // Style: outfits and the room.
            styleButton = CareTile("Style", careActions, "Outfit", "Onesie", () => ShowPanel(NurseryPanel.Style));
            decorButton = CareTile("Decor", careActions, "Room", "Roller", OpenDecor);
            var shopTile = CareTile("Shop", careActions, "Shop", "Bag", ShowShop);
            careTiles.AddRange(careActions.GetComponentsInChildren<Button>(true));
            talkButton.gameObject.SetActive(false);
            foreach (var tile in new[] { rattle, plush, talkButton, photoButton, arcadeTile })
                Tab(tile, RoomTab.Play);
            Tab(developmentButton, RoomTab.Grow);
            Tab(previewDayButton, RoomTab.Grow);
            Tab(upgradesTile, RoomTab.Grow);
            Tab(styleButton, RoomTab.Style);
            Tab(decorButton, RoomTab.Style);
            Tab(shopTile, RoomTab.Style);
            careTabBar = new TabBar("Care Tabs", panel, RoomTabs, tab => PickRoomTab((RoomTab)tab));
            careTabBar.Show((int)roomTab);
        }

        private Button sootheButton;
        private Button restButton;

        // The two texts at the top of a room's sheet: the open tab's name, and the line under it.
        private static (RectTransform Head, Text Title, Text Words) RoomHeading(string objectName, RectTransform panel, string words)
        {
            var head = Box(objectName, panel, Vector2.zero, Vector2.right, Vector2.zero, Vector2.zero);
            var heading = Label(objectName + " Title", head, "Care", 52, Ink, TextAnchor.MiddleLeft,
                Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
            var line = Label(words, head, "", WordsSize, Secondary, TextAnchor.UpperLeft, Vector2.zero, Vector2.one, Vector2.zero);
            return (head, heading, line);
        }

        // A tile's name, when nothing in its row is too long for it.
        private const int CaptionSize = 28;

        // An action tile: a sticker with a picture of the thing and its name. A care tile also carries the bar of the need
        // it fills (TileMeter); TileFace places them all.
        private static Button CareTile(string objectName, Transform parent, string label, string art, Action action)
        {
            var button = ActionButton(objectName, parent, 0, 1, 0, 0, action, Paper, Ink);
            SoftShapes.Radius(button.image, Px(20));
            var face = button.gameObject.AddComponent<TileFace>();
            face.Ground = button.image;
            face.Calm = Paper;
            face.Asking = Butter;
            face.Caption = button.GetComponentInChildren<Text>();
            face.Caption.text = label;
            FitText(face.Caption, 20, CaptionSize);
            face.Art = ArtAt("Art", button.transform, art, new Vector2(0.5f, 0.5f), Vector2.zero, 100);
            // It asks for attention: a "!" on its corner.
            var alert = Surface(Box("Alert", button.transform, Vector2.one, Vector2.one, new Vector2(-36, -28), new Vector2(16, 24)), Berry);
            SoftShapes.Disc(alert);
            Edge(alert);
            Label("Mark", alert.transform, "!", 34, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
            alert.gameObject.SetActive(false);
            face.Alert = alert.gameObject;
            return button;
        }

        private static NeedMeter TileMeter(string need, Button tile, Color color)
        {
            var meter = Meter(need, tile.transform, color);
            meter.On(tile.GetComponent<TileFace>());
            return meter;
        }

        // A quiet second line on a tile, such as when the next dose of medicine can go in.
        private static Text TileDetail(string objectName, Button tile)
        {
            var detail = Label(objectName, tile.transform, "", 24, Secondary, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero);
            FitText(detail, 18, 24);
            tile.GetComponent<TileFace>().Detail = detail;
            return detail;
        }

        // The heart on the favourite toy's tile.
        private static void FavoriteHeart(string objectName, TileFace tile)
        {
            var heart = ArtAt(objectName, tile.transform, "Heart", new Vector2(0, 1), new Vector2(18, -14), 52);
            tile.Heart = heart.gameObject;
            tile.Heart.SetActive(false);
        }

        private void ShowFavorite(Toy? favorite)
        {
            rattleTile.Heart.SetActive(favorite == Toy.Rattle);
            plushTile.Heart.SetActive(favorite == Toy.Plush);
        }

        // Every frame: a new screen size or safe area lays everything out again; new words fit the heading again.
        private void FitInterface()
        {
            if (safeArea == null || careActions == null)
                return;

            var area = safeArea.rect.size;
            var words = view == HouseholdView.PetRoom ? petStatus.text : status.text;
            if (area != laidOutArea)
            {
                laidOutArea = area;
                logo.Fit(area.y);
                LayoutTopStack();
                LayoutCareSheet();
                LayoutPetSheet();
            }
            else if (words != laidOutWords)
            {
                LayoutCareSheet();
                LayoutPetSheet();
            }

            laidOutWords = words;
        }

        // Home on the left, the stars on the right, the name plate between them and the condition chip under it.
        private void LayoutTopStack()
        {
            if (headerCard == null)
                return;

            PaintPawChip();
            PaintCrownChip();
            var room = homeChip.gameObject.activeSelf;
            var starsShown = starPill != null && starPill.gameObject.activeSelf;
            var starsWidth = StarPillWidth;
            PlaceInHeader((RectTransform)homeChip.transform, 0, 0, HeaderRow, HeaderRow, false);
            if (starPill != null)
                PlaceInHeader((RectTransform)starPill.transform, 0, 0, starsWidth, HeaderRow, true);
            var left = room ? HeaderRow + HeaderGap : 0;
            headerCard.offsetMin = new Vector2(left, -HeaderRow);
            headerCard.offsetMax = new Vector2(starsShown ? -starsWidth - HeaderGap : 0, 0);
            // It can be pressed only where it leads somewhere, and only then stands on a lip.
            var opens = room && view != HouseholdView.BigHouse;
            namePlate.enabled = opens;
            Sticker(namePlate.image, 3, opens ? 4 : 0);

            var baby = view == HouseholdView.Nursery && session?.State != null;
            var pet = view == HouseholdView.PetRoom;
            healthBlock.SetActive(baby);
            if (bondHearts != null)
                bondHearts.gameObject.SetActive(pet);
            var hasDay = !string.IsNullOrEmpty(age.text);
            var blockShown = baby || pet;
            title.alignment = hasDay ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
            Stretch(title.rectTransform, 24, blockShown ? PlateBlock + 30 : 24, hasDay ? 6 : 0, hasDay ? 54 : HeaderRow);
            Stretch(age.rectTransform, 24, blockShown ? PlateBlock + 30 : 24, 49, 82);

            var total = HeaderRow;
            var beside = 0f;
            if (PawChipShown)
            {
                // The pet's Paw Power, under the house.
                PlaceInHeader((RectTransform)pawChip.transform, 0, HeaderRow + 20, PawChipWidth, PawChipHeight, false);
                beside = PawChipWidth + 14;
                total += 20 + PawChipHeight;
                // and beside that its crown, or the days to it
                if (CrownChipShown)
                {
                    PlaceInHeader((RectTransform)crownChip.transform, beside, HeaderRow + 20, CrownChipWidth, PawChipHeight, false);
                    beside += CrownChipWidth + 14;
                }
            }

            if (conditionChip != null && conditionChip.gameObject.activeSelf)
            {
                // Under the plate's edge; a long one starts further left before it runs into the present's clock, and goes under
                // the Paw Power when there is no room beside it.
                var free = StackWidth - PresentTimerRoom;
                var width = Mathf.Min(PillWidth(conditionChipLabel, 60) + 8, StackWidth);
                var fits = width <= free - beside;
                if (!fits && beside > 0)
                    total += 14 + ChipHeight;
                else if (beside <= 0)
                    total += 20 + ChipHeight;
                PlaceInHeader((RectTransform)conditionChip.transform, !fits && beside > 0 ? 0 : Mathf.Max(beside, Mathf.Min(left, free - width)),
                    !fits && beside > 0 ? total - ChipHeight : HeaderRow + 20 + (beside > 0 ? (PawChipHeight - ChipHeight) / 2 : 0), width,
                    ChipHeight, false);
            }

            var root = (RectTransform)header.transform;
            root.offsetMin = new Vector2(-StackWidth / 2, -HeaderTop - total);
            root.offsetMax = new Vector2(StackWidth / 2, -HeaderTop);
        }

        // The plate of a screen that is nobody's room: its name alone, in the middle.
        private void NameScreen(string name)
        {
            title.text = name;
            age.text = string.Empty;
            LayoutTopStack();
        }

        // Places a control in the header by its distance from the header's top and its left or right edge.
        private static void PlaceInHeader(RectTransform rect, float side, float top, float width, float height, bool fromRight)
        {
            var anchor = new Vector2(fromRight ? 1 : 0, 1);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(fromRight ? -side : side, -top);
        }

        // Stretches a rect across its parent between left and right insets, between top and bottom from its top.
        private static void Stretch(RectTransform rect, float left, float right, float top, float bottom)
        {
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, -bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        // Sizes of a room's sheet at this screen height: roomy on a phone, compact in a short desktop window.
        private struct SheetMetrics
        {
            public float Tile;
            public float Tabs;
            public float Gap;
            public float Title;
        }

        private SheetMetrics Metrics()
        {
            var t = Mathf.Clamp01((safeArea.rect.height - 1120f) / 400f);
            return new SheetMetrics
            {
                Tile = Mathf.Lerp(150, 206, t),
                Tabs = Mathf.Lerp(90, 114, t),
                Gap = Mathf.Lerp(20, 28, t),
                Title = Mathf.Lerp(66, 78, t),
            };
        }

        private void LayoutCareSheet()
        {
            if (careActions == null || safeArea == null)
                return;
            previewDayButton.gameObject.SetActive(DeveloperModeOn);
            LayoutRoomSheet((RectTransform)controls.transform, careHead, careTitle, status, careActions, careTabBar,
                TabTiles(careTiles, healthButton));
        }

        // From the bottom up: the tabs, the open tab's tiles, then the heading. The sheet is as tall as they are. A room with
        // nobody in it has a heading of its own, `named`, and no tabs.
        private void LayoutRoomSheet(RectTransform sheet, RectTransform head, Text heading, Text words, RectTransform tiles,
            TabBar tabs, IReadOnlyList<(Button Button, float Weight)> shown, string named = null)
        {
            var metrics = Metrics();
            tabs.Root.gameObject.SetActive(named == null);
            tabs.Place(0, metrics.Tabs);
            var y = named == null ? metrics.Tabs + metrics.Gap : 0;
            y += LayoutTabTiles(tiles, shown, y, metrics.Tile, metrics.Gap) + metrics.Gap;
            y += LayoutRoomHeading(head, heading, named ?? RoomTabs[(int)roomTab].Label, words, y, metrics.Title);
            sheet.offsetMax = new Vector2(sheet.offsetMax.x, y + SheetChrome);
        }

        private const int WordsSize = 27;

        // The open tab's name with the chips at its right and, under them, the words on as many lines as they take. Returns
        // the heading's height.
        private float LayoutRoomHeading(RectTransform head, Text heading, string title, Text words, float bottom, float row)
        {
            const float width = 720 - 2 * SheetPad;
            heading.text = title;
            var right = 0f;
            right = PlaceChip(switchChip, head, right, row, row);
            if (newSoundNotice != null && newSoundNotice.gameObject.activeSelf && newSoundNotice.transform.parent == head)
                right = PlaceChip(newSoundNotice, head, right, row, HeadingChipWidth(newSoundNotice.GetComponentInChildren<Text>()));
            else
                right = PlaceChip(goalsChip, head, right, row, HeadingChipWidth(goalsLabel));
            Stretch(heading.rectTransform, 0, right, 0, row);

            var size = WordsSize;
            Vector2 needed;
            do
            {
                words.fontSize = size;
                needed = Measure(words, width);
                size -= 1;
            } while (needed.y > 4 * WordsSize && size >= 24);
            var line = string.IsNullOrEmpty(words.text) ? 0 : needed.y;
            // Clear of the lip the chips stand on.
            const float under = 10;
            Stretch(words.rectTransform, 0, 0, row + under, row + under + line);
            var height = row + under + line;
            head.offsetMin = new Vector2(0, bottom);
            head.offsetMax = new Vector2(0, bottom + height);
            return height;
        }

        // Places a chip in the heading's title row, after `right` units already used. Returns the new right edge.
        private static float PlaceChip(Button chip, RectTransform head, float right, float row, float width)
        {
            if (chip == null || !chip.gameObject.activeSelf || chip.transform.parent != head)
                return right;
            var rect = (RectTransform)chip.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.sizeDelta = new Vector2(width, row);
            rect.anchoredPosition = new Vector2(-right, 0);
            return right + width + 14;
        }

        private static void PlaceTileRow(IReadOnlyList<(Button Button, float Weight)> tiles, int from, int to, float bottom,
            float height, float gap)
        {
            // A pet's room has no tiles until a pet moves in.
            if (to <= from)
                return;
            var total = 0f;
            for (var i = from; i < to; i++)
                total += tiles[i].Weight;
            var width = ((RectTransform)tiles[from].Button.transform.parent).rect.width;
            var unit = (width - gap * (to - from - 1)) / total;
            // One size for every name in the row: the largest that keeps the longest one clear of its tile's outline.
            var size = (float)CaptionSize;
            for (var i = from; i < to; i++)
            {
                var face = tiles[i].Button.GetComponent<TileFace>();
                if (face != null)
                    size = Mathf.Min(size, face.Caption.fontSize * (unit * tiles[i].Weight - 2 * TileFace.Side) /
                        Mathf.Max(1, TextWidth(face.Caption)));
            }

            var x = 0f;
            for (var i = from; i < to; i++)
            {
                var rect = (RectTransform)tiles[i].Button.transform;
                var wide = unit * tiles[i].Weight;
                rect.anchorMin = rect.anchorMax = Vector2.zero;
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.sizeDelta = new Vector2(wide, height);
                rect.anchoredPosition = new Vector2(x + wide / 2, bottom + height / 2);
                var face = rect.GetComponent<TileFace>();
                if (face != null)
                {
                    FitText(face.Caption, 20, Mathf.Max(22, Mathf.FloorToInt(size)));
                    face.Fit(wide, height);
                }

                x += wide + gap;
            }
        }

        // The size a text needs at most maxWidth wide, wrapped.
        private static Vector2 Measure(Text text, float maxWidth)
        {
            var scale = Mathf.Max(0.01f, text.pixelsPerUnit);
            var generator = text.cachedTextGeneratorForLayout;
            var single = generator.GetPreferredWidth(text.text, text.GetGenerationSettings(Vector2.zero)) / scale;
            var width = Mathf.Min(Mathf.Ceil(single) + 2, maxWidth);
            var height = generator.GetPreferredHeight(text.text, text.GetGenerationSettings(new Vector2(width, 0))) / scale;
            return new Vector2(width, Mathf.Ceil(height));
        }
    }
}
