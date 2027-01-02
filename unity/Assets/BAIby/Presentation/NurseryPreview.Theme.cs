using System;
using System.Collections.Generic;
using BAIby.Character;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // The interface style, "Sticker book" (docs/interface-style.md): drawn like the art, with a cocoa outline and a chunky
    // lip under everything you can press. Tokens, type, shapes, icons and the building blocks every screen shares. Sizes
    // are canvas units; the canvas is 720 units wide on a phone, so one mockup pixel at the 390 px target is Px(1) = 1.85
    // units.
    public sealed partial class NurseryPreview
    {
        // Ground, paper and ink. Ink is the art's own cocoa outline: text, icons, outlines and lips.
        private static readonly Color Cream = Hex(0xFFF1DC);
        private static readonly Color Paper = Hex(0xFFFBF3);
        private static readonly Color Ink = Hex(0x4A2F22);
        private static readonly Color Secondary = Hex(0x6E4E3C);
        // Quiet wells on paper (fields, tracks, rows that only inform) and marks still to come.
        private static readonly Color Mist = Hex(0xFFF1DC);
        private static readonly Color Divider = Hex(0xEBD5B8);
        // Full-strength sticker colours, always with Ink on them. Each means one thing: Fern is the main action, Honey is
        // chosen (and stars and wishes), Berry asks for attention, Azure and Grape are the Rare and Exotic ranks.
        private static readonly Color Fern = Hex(0x8CD17D);
        private static readonly Color Honey = Hex(0xFFCF4A);
        private static readonly Color Berry = Hex(0xFF9AAE);
        private static readonly Color Azure = Hex(0x9BD7FF);
        private static readonly Color Grape = Hex(0xC9B2FF);
        // Royal pellets alone: a purple ground in a gold line (RoyalCard).
        private static readonly Color Royal = Hex(0xB79DF6);
        private static readonly Color RoyalGold = Hex(0xE3A021);
        // Special pellets alone: a sea-blue ground in a deep blue line.
        private static readonly Color Ocean = Hex(0xA6DBF7);
        private static readonly Color OceanDeep = Hex(0x3F8EC9);
        // The same families as soft grounds, and the green and the red dark enough to read as text.
        private static readonly Color FernSoft = Hex(0xDFF3D6);
        private static readonly Color FernDeep = Hex(0x35692C);
        private static readonly Color Butter = Hex(0xFFE7A8);
        private static readonly Color Blush = Hex(0xFFDCE2);
        private static readonly Color Sky = Hex(0xDAF0FF);
        private static readonly Color Lilac = Hex(0xEBE2FF);
        private static readonly Color Peach = Hex(0xFFE0CC);
        private static readonly Color Mint = Hex(0xD6F3E2);
        private static readonly Color ButterInk = Hex(0x5E3F10);
        private static readonly Color BlushInk = Hex(0x96293D);
        // A need's own colour, on every bar that shows it.
        private static readonly Color FullnessBar = Hex(0xFF8A5C);
        private static readonly Color ComfortBar = Hex(0xB99BFF);
        private static readonly Color EnergyBar = Hex(0xFFC83D);
        private static readonly Color CleanBar = Hex(0x6CC3F5);
        private static readonly Color HealthBar = Hex(0x7BCB6B);

        // Canvas units per mockup pixel at the 390 px phone target.
        private const float PxUnits = 720f / 390f;
        private const float SheetTopPad = 34;
        private const float SheetBottomPad = 40;
        private const float SheetChrome = SheetTopPad + SheetBottomPad;
        // A sheet's contents sit this far in from the screen's sides.
        private const float SheetPad = 38;
        // How wide they are together, and how far in a page's contents sit.
        private const float SheetInside = 720 - 2 * SheetPad;
        private const float PagePad = (720 - StackWidth) / 2;

        private static float Px(float pixels) => pixels * PxUnits;

        // The same design pixels (a 390-point-wide phone) in screen pixels, for sums with screen positions such as the
        // pet's rect on screen; Px is in canvas units, which differ from screen pixels on most phones.
        private static float ScreenPx(float pixels) => pixels * Screen.width / 390f;

        private static Color Hex(int rgb) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1);

        private static Color WithAlpha(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        // Makes a shape a sticker: a cocoa outline inside its edge and a solid lip under it (mockup pixels). The rule for
        // the whole interface: what you can press stands on a lip; what you can only read has none.
        private static void Sticker(Component shape, float outline = 3, float lip = 4, bool roundBottom = true)
        {
            var sticker = shape.GetComponent<StickerShape>();
            if (sticker == null)
                sticker = shape.gameObject.AddComponent<StickerShape>();
            sticker.Set(Px(outline), Px(lip), Ink, roundBottom);
            // The lip hangs below the shape's own box, and a tap on it counts too.
            var graphic = shape.GetComponent<Graphic>();
            if (graphic != null)
                graphic.raycastPadding = new Vector4(0, -Px(lip), 0, 0);
        }

        // The look of the best there is, for royal pellets and nothing else.
        private static void RoyalCard(Image card, float lip)
        {
            card.color = Royal;
            Sticker(card, 3.5f, lip);
            card.GetComponent<StickerShape>().Set(Px(3.5f), Px(lip), RoyalGold);
        }

        // The same for the special pellets, in sea blue.
        private static void SpecialCard(Image card, float lip)
        {
            card.color = Ocean;
            Sticker(card, 3, lip);
            card.GetComponent<StickerShape>().Set(Px(3), Px(lip), OceanDeep);
        }

        // The look of a food: royal, special or the ordinary paper card.
        private static void PelletCard(Image card, PetFood food, float lip)
        {
            if (food == PetFood.Royal)
                RoyalCard(card, lip);
            else if (food == PetFood.Special)
                SpecialCard(card, lip);
            else
                Sticker(card, 3, lip);
        }

        // An outline with no lip, for chips, badges, bars and pictures.
        private static void Edge(Component shape, float outline = 2.5f) => Sticker(shape, outline, 0);

        // Headings, names, numbers and buttons use Baloo 2; body text Nunito Bold; small labels Nunito ExtraBold.
        private enum TextRole { Body, Strong, Heading }

        private static class Typeface
        {
            private static readonly Dictionary<TextRole, Font> Loaded = new Dictionary<TextRole, Font>();
            private static Font fallback;

            public static Font For(TextRole role)
            {
                if (Loaded.TryGetValue(role, out var font))
                    return font;

                var path = role == TextRole.Heading ? "BAIby/Fonts/Baloo2-ExtraBold"
                    : role == TextRole.Strong ? "BAIby/Fonts/Nunito-ExtraBold" : "BAIby/Fonts/Nunito-Bold";
                font = Resources.Load<Font>(path);
                if (font == null)
                    Debug.LogWarning($"Missing interface font {path}; using the built-in font.");
                Loaded[role] = font;
                return font;
            }

            public static Font Fallback
            {
                get
                {
                    if (fallback == null)
                        fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    return fallback;
                }
            }
        }

        private static void SetRole(Text text, TextRole role)
        {
            var font = Typeface.For(role);
            if (font != null)
            {
                text.font = font;
                text.fontStyle = FontStyle.Normal;
            }
            else
            {
                text.font = Typeface.Fallback;
                text.fontStyle = role == TextRole.Body ? FontStyle.Normal : FontStyle.Bold;
            }
        }

        // Single lines never vanish when a font's line is taller than its box; best-fit text keeps truncating so it
        // shrinks to fit instead of spilling. Call after building texts that set resizeTextForBestFit.
        private static void SettleText(Transform root)
        {
            foreach (var text in root.GetComponentsInChildren<Text>(true))
                text.verticalOverflow = text.resizeTextForBestFit ? VerticalWrapMode.Truncate : VerticalWrapMode.Overflow;
        }

        // Makes a line fit: smaller first, then with its end cut off.
        private static void Shorten(Text text, int smallest, float room)
        {
            while (text.fontSize > smallest && TextWidth(text) > room)
                text.fontSize--;
            var words = text.text;
            for (var length = words.Length - 1; length > 0 && TextWidth(text) > room; length--)
                if (!char.IsHighSurrogate(words[length - 1]))
                    text.text = words.Substring(0, length).TrimEnd() + "…";
        }

        private static void FitText(Text text, int min, int max)
        {
            text.fontSize = max;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = min;
            text.resizeTextMaxSize = max;
            text.verticalOverflow = VerticalWrapMode.Truncate;
        }

        private static Sprite Icon(string name)
        {
            if (!Icons.TryGetValue(name, out var sprite))
            {
                sprite = Resources.Load<Sprite>("BAIby/UI/Icons/" + name);
                if (sprite == null)
                    Debug.LogWarning($"Missing interface icon {name}.");
                Icons[name] = sprite;
            }

            return sprite;
        }

        private static readonly Dictionary<string, Sprite> Icons = new Dictionary<string, Sprite>();

        // The interface's own pictures (tools/ui/render_stickers.py), drawn like the pets' things: a cocoa outline and flat
        // colours. An icon says what a control does; a picture shows the thing itself.
        private static Sprite Art(string name)
        {
            if (!Arts.TryGetValue(name, out var sprite))
            {
                sprite = Resources.Load<Sprite>("BAIby/UI/Stickers/" + name);
                if (sprite == null)
                    Debug.LogWarning($"Missing interface picture {name}.");
                Arts[name] = sprite;
            }

            return sprite;
        }

        private static readonly Dictionary<string, Sprite> Arts = new Dictionary<string, Sprite>();

        // A picture the art ships as packed data (a helper machine, a hat), by its path under Resources/BAIby.
        private static Sprite PackedArt(string path) => PackedPictures.Load(path);

        // A square picture centred on a point of its parent, in its own colours.
        private static Image ArtAt(string objectName, Transform parent, string art, Vector2 anchor, Vector2 offset, float size)
        {
            var rect = Box(objectName, parent, anchor, anchor, offset - Vector2.one * size / 2, offset + Vector2.one * size / 2);
            var image = Surface(rect, Color.white);
            SetArt(image, art);
            return image;
        }

        private static void SetArt(Image image, string art)
        {
            image.sprite = Art(art);
            image.preserveAspect = true;
            image.enabled = image.sprite != null;
        }

        // A square icon centred on a point of its parent, tinted.
        private static Image IconAt(string objectName, Transform parent, string icon, Color color, Vector2 anchor,
            Vector2 offset, float size)
        {
            var rect = Box(objectName, parent, anchor, anchor, offset - Vector2.one * size / 2, offset + Vector2.one * size / 2);
            var image = Surface(rect, color);
            image.sprite = Icon(icon);
            image.preserveAspect = true;
            image.enabled = image.sprite != null;
            return image;
        }

        // A card: a rounded surface as a sticker. Returns the surface; its parent is the card's root.
        private static Image Card(RectTransform root, Color color, float radius, float lip = 4)
        {
            var surface = Surface(Box("Surface", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), color);
            SoftShapes.Radius(surface, radius);
            Sticker(surface, 3, lip);
            return surface;
        }

        // A progress bar: an outlined track (pixels tall by its rect) with a fill that grows from the left. The fill is a
        // filled image, so any amount keeps the track's round left end.
        private static Image Bar(string objectName, RectTransform track, Color colour, float outline = 2)
        {
            var ground = Surface(track, Color.white);
            SoftShapes.Pill(ground);
            Edge(ground, outline);
            var inset = Px(outline) - 0.5f;
            var fill = Surface(Box(objectName, track, Vector2.zero, Vector2.one, new Vector2(inset, inset),
                new Vector2(-inset, -inset)), colour);
            SoftShapes.Filled(fill);
            fill.fillAmount = 0;
            return fill;
        }

        // Sets a bar's fill, never thinner than a sliver once it has started.
        private static void SetBar(Image fill, float share) =>
            fill.fillAmount = share <= 0 ? 0 : Mathf.Lerp(0.07f, 1, Mathf.Clamp01(share));

        // Makes a sheet tall enough for content that is height units tall; what hangs from its top moves with it.
        private static void SetSheetHeight(RectTransform content, float height)
        {
            var sheet = (RectTransform)content.parent;
            sheet.offsetMax = new Vector2(sheet.offsetMax.x, height + SheetChrome);
        }

        // The title at the top of a bottom sheet whose content is height units tall, left of its close button.
        private static Text SheetHeading(string objectName, RectTransform content, string text, float height)
        {
            var heading = Label(objectName, content, text, 48, Ink, TextAnchor.MiddleLeft,
                new Vector2(0, height - 80), new Vector2(1, 0), new Vector2(-CloseSize - 16, height), FontStyle.Bold);
            FitText(heading, 32, 48);
            return heading;
        }

        // The title row of a sheet laid out from its top: the title, and the cross that closes it.
        private static (Text Title, Button Close) SheetTitle(string objectName, RectTransform content, string text, string closeName,
            Action close)
        {
            var heading = Label(objectName, content, text, 48, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero,
                FontStyle.Bold);
            FitText(heading, 32, 48);
            PlaceFromTop(heading.rectTransform, 0, 1, 0, 78, 0, CloseSize + 16);
            var button = IconButton(closeName, content, "Close", close, Mist);
            Place((RectTransform)button.transform, Vector2.one, new Vector2(0, 4), new Vector2(CloseSize, CloseSize));
            return (heading, button);
        }

        // Every sheet closes the same way: the cross in its top right corner.
        private const float CloseSize = 84;

        private static Button SheetClose(string objectName, RectTransform content, float height, Action close)
        {
            var button = IconButton(objectName, content, "Close", close, Mist);
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(1, 0);
            rect.pivot = new Vector2(1, 1);
            rect.sizeDelta = new Vector2(CloseSize, CloseSize);
            rect.anchoredPosition = new Vector2(0, height + 4);
            return button;
        }

        // A small rounded chip with a dot or an icon and a label, such as the condition chip.
        private static (Image Pill, Text Label, Image Mark) Pill(string objectName, Transform parent, string text, Color background,
            Color foreground, Color mark, string icon = null)
        {
            var root = Box(objectName, parent, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            var pill = Surface(root, background);
            SoftShapes.Pill(pill);
            Edge(pill);
            Image marker;
            if (icon != null)
                marker = IconAt(objectName + " Icon", root, icon, mark, new Vector2(0, 0.5f), new Vector2(Px(10) + 15, 0), 30);
            else
            {
                marker = Surface(Box(objectName + " Dot", root, new Vector2(0, 0.5f), new Vector2(0, 0.5f),
                    new Vector2(Px(10), -Px(5)), new Vector2(Px(20), Px(5))), mark);
                SoftShapes.Disc(marker);
                Edge(marker, 2);
            }

            var label = Label(objectName + " Label", root, text, 24, foreground, TextAnchor.MiddleLeft,
                new Vector2(icon != null ? Px(10) + 36 : Px(26), 0), Vector2.one, new Vector2(-Px(10), 0), FontStyle.Bold);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            return (pill, label, marker);
        }

        // The width a pill needs for its label, so it hugs its text.
        private static float PillWidth(Text label, float lead) => lead + TextWidth(label) + Px(12);

        // A label's single-line width at its own font size, ignoring best fit.
        internal static float TextWidth(Text label)
        {
            if (string.IsNullOrEmpty(label.text))
                return 0;

            var settings = label.GetGenerationSettings(Vector2.zero);
            settings.resizeTextForBestFit = false;
            var width = label.cachedTextGeneratorForLayout.GetPreferredWidth(label.text, settings) /
                Mathf.Max(0.01f, label.pixelsPerUnit);
            if (float.IsNaN(width) || width <= 0)
                width = label.text.Length * label.fontSize * 0.6f;
            return Mathf.Ceil(width);
        }

        // Places a rect by distances from its parent's edges.
        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }

        // Soft, anti-aliased shapes generated once at runtime: rounded cards, outlines, pills, discs and rings. Sliced
        // sprites keep any radius crisp at any size; Sticker and Edge give a shape its cocoa outline.
        private static class SoftShapes
        {
            private const int CardSize = 96;
            private const float CardRadius = 40;
            private const int DiscSize = 96;
            private const int RingSize = 128;
            private const float RingThickness = 18;

            private static Sprite card;
            private static Sprite cardOutline;
            private static Sprite disc;
            private static Sprite discTrim;
            private static Sprite ring;
            private static Sprite dashed;

            public static void Radius(Image image, float units)
            {
                if (card == null)
                    card = Create("Card", CardSize, CardRadius, 0, CardRadius + 2);
                Slice(image, card, CardRadius / Mathf.Max(1, units));
            }

            // A bar's fill: round ends, cut straight at its fillAmount (StickerShape draws it).
            public static void Filled(Image image)
            {
                if (card == null)
                    card = Create("Card", CardSize, CardRadius, 0, CardRadius + 2);
                image.sprite = card;
                image.type = Image.Type.Filled;
                image.fillMethod = Image.FillMethod.Horizontal;
                image.fillOrigin = (int)Image.OriginHorizontal.Left;
                image.preserveAspect = false;
                var shape = image.GetComponent<StickerShape>();
                if (shape == null)
                    shape = image.gameObject.AddComponent<StickerShape>();
                shape.Set(0, 0, Ink);
            }

            // Fully round ends; the sprite's radius follows the shorter side at layout.
            public static void Pill(Image image)
            {
                if (card == null)
                    card = Create("Card", CardSize, CardRadius, 0, CardRadius + 2);
                Slice(image, card, 0.5f);
            }

            // A selection ring for a card of the given radius; thicker on larger radii, about 2 to 3 mockup px.
            public static void Outline(Image image, float radius = 30)
            {
                if (cardOutline == null)
                    cardOutline = Create("Card outline", CardSize, CardRadius, 6, CardRadius + 2);
                Slice(image, cardOutline, CardRadius / Mathf.Max(1, radius));
            }

            // A rounded outline whose straight edges tile as dashes, for cards that add something.
            public static void Dashed(Image image, float radius = 48)
            {
                if (dashed == null)
                    dashed = Create("Dashed card", CardSize, CardRadius, 4, CardRadius + 2, dashedEdges: true);
                image.sprite = dashed;
                image.type = Image.Type.Tiled;
                image.fillCenter = false;
                image.pixelsPerUnitMultiplier = CardRadius / Mathf.Max(1, radius);
            }

            public static void Disc(Image image) => Circle(image, ref disc, "Disc", 0);

            public static void Trim(Image image) => Circle(image, ref discTrim, "Disc trim", 18);

            // A ring for the need meters; as a filled image it sweeps clockwise from the top.
            public static void Ring(Image image, bool filled)
            {
                if (ring == null)
                    ring = Create("Ring", RingSize, RingSize / 2f, RingThickness, 0);
                image.sprite = ring;
                image.preserveAspect = true;
                if (!filled)
                {
                    image.type = Image.Type.Simple;
                    return;
                }

                image.type = Image.Type.Filled;
                image.fillMethod = Image.FillMethod.Radial360;
                image.fillOrigin = (int)Image.Origin360.Top;
                image.fillClockwise = true;
            }

            // A small control raised on a thinner outline and lip than a full button's.
            public static void Lift(GameObject target) => Sticker(target.transform, 2.5f, 3);

            private static void Slice(Image image, Sprite sprite, float multiplier)
            {
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
                image.fillCenter = true;
                image.preserveAspect = false;
                image.pixelsPerUnitMultiplier = multiplier;
            }

            private static void Circle(Image image, ref Sprite sprite, string name, float thickness)
            {
                if (sprite == null)
                    sprite = Create(name, DiscSize, DiscSize / 2f, thickness, 0);
                image.sprite = sprite;
                image.type = Image.Type.Simple;
                image.preserveAspect = true;
            }

            private static Sprite Create(string name, int size, float radius, float thickness, float border,
                bool dashedEdges = false)
            {
                var pixels = new Color32[size * size];
                var half = size / 2f;
                for (var y = 0; y < size; y++)
                {
                    for (var x = 0; x < size; x++)
                    {
                        var px = x + 0.5f - half;
                        var py = y + 0.5f - half;
                        var alpha = Coverage(RoundedDistance(px, py, half, radius));
                        if (thickness > 0)
                            alpha -= Coverage(RoundedDistance(px, py, half - thickness, Mathf.Max(0, radius - thickness)));
                        if (dashedEdges)
                            alpha *= DashMask(x, y, size, border);
                        pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255));
                    }
                }

                return Build(name, size, pixels, border);
            }

            private static Sprite Build(string name, int size, Color32[] pixels, float border)
            {
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    name = name,
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave
                };
                texture.SetPixels32(pixels);
                texture.Apply(false, true);
                var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0,
                    SpriteMeshType.FullRect, new Vector4(border, border, border, border));
                sprite.name = name;
                sprite.hideFlags = HideFlags.HideAndDontSave;
                return sprite;
            }

            private static float RoundedDistance(float x, float y, float halfExtent, float radius)
            {
                var qx = Mathf.Abs(x) - (halfExtent - radius);
                var qy = Mathf.Abs(y) - (halfExtent - radius);
                var outside = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude;
                return outside + Mathf.Min(Mathf.Max(qx, qy), 0) - radius;
            }

            private static float Coverage(float distance) => Mathf.Clamp01(0.5f - distance);

            // The straight middle of each edge is the tiled part of the sprite; drawing half of it keeps
            // one dash per tile. Corners stay solid.
            private static float DashMask(int x, int y, int size, float border)
            {
                var start = Mathf.RoundToInt(border);
                var end = size - start;
                var period = end - start;
                var along = x >= start && x < end ? x - start : y >= start && y < end ? y - start : -1;
                if (along < 0 || period <= 0)
                    return 1;

                return along >= period / 4 && along < period * 3 / 4 ? 1 : 0;
            }
        }
    }
}
