using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Building blocks the sheets and pages share (docs/interface-style.md): either-or choices, a row that offers one thing
    // with its picture, a card that shows a thing to pick, and a step on a line of steps.
    public sealed partial class NurseryPreview
    {
        // A row of choices in one track, the chosen one a yellow chip: the tabs of a sheet or a page, and either-or choices.
        private sealed class Segments
        {
            private readonly Image[] grounds;
            private readonly Text[] labels;

            public RectTransform Root { get; }
            public Button[] Buttons { get; }

            // Each choice's object name and its label; what stands under the words may be wider than they are.
            public Segments(RectTransform root, IReadOnlyList<(string Name, string Label)> choices, Action<int> pick, int size = 28,
                float under = 0)
            {
                Root = root;
                var track = Surface(root, Mist);
                SoftShapes.Radius(track, Px(18));
                Edge(track);
                var count = choices.Count;
                Buttons = new Button[count];
                grounds = new Image[count];
                labels = new Text[count];
                for (var i = 0; i < count; i++)
                {
                    var index = i;
                    var cell = Box(choices[i].Name, root, new Vector2(i / (float)count, 0), new Vector2((i + 1f) / count, 1),
                        new Vector2(i == 0 ? 8 : 3, 8), new Vector2(i == count - 1 ? -8 : -3, -8));
                    grounds[i] = Surface(cell, Honey);
                    grounds[i].raycastTarget = true;
                    SoftShapes.Radius(grounds[i], Px(14));
                    Edge(grounds[i]);
                    // The whole height of the track and a little more: a finger is taller than the pill.
                    grounds[i].raycastPadding = new Vector4(0, -16, 0, -16);
                    var button = cell.gameObject.AddComponent<Button>();
                    button.targetGraphic = grounds[i];
                    button.colors = Pressable();
                    button.onClick.AddListener(Clicked);
                    button.onClick.AddListener(() => pick(index));
                    Buttons[i] = button;
                    labels[i] = Label("Label", cell, choices[i].Label, size, Ink, TextAnchor.MiddleCenter, new Vector2(3, 0), Vector2.one,
                        new Vector2(-3, 0), FontStyle.Bold);
                    SetRole(labels[i], TextRole.Heading);
                    FitText(labels[i], 20, size);
                }

                Share(root.rect.width, under);
                Show(0);
            }

            // The cells are equal, unless a word would fill its own: then each is as wide as its word and an equal part of
            // the room that is left.
            private void Share(float track, float under)
            {
                const float room = 34;
                float Wide(Text label) => Mathf.Max(under, TextWidth(label));
                float words = 0, longest = 0;
                foreach (var label in labels)
                {
                    words += Wide(label);
                    longest = Mathf.Max(longest, Wide(label));
                }

                if (longest + room <= track / labels.Length || words >= track)
                    return;
                var spare = (track - words) / labels.Length;
                float at = 0;
                foreach (var label in labels)
                {
                    var cell = (RectTransform)label.transform.parent;
                    cell.anchorMin = new Vector2(at / track, 0);
                    at += Wide(label) + spare;
                    cell.anchorMax = new Vector2(at / track, 1);
                }
            }

            public void Show(int chosen)
            {
                for (var i = 0; i < Buttons.Length; i++)
                {
                    // Clear, the ground hides its outline too.
                    grounds[i].color = WithAlpha(Honey, i == chosen ? 1 : 0);
                    labels[i].color = i == chosen ? Ink : Secondary;
                }
            }
        }

        // One thing to do: its picture, its name and a quiet line of what it gives. A full-width sticker, named for its
        // title; the line is "<title> Effects".
        private static Button ChoiceRow(RectTransform content, string title, string effects, string art, float top, float height,
            Action action)
        {
            var button = ActionButton(title, content, 0, 1, 0, 0, action, Paper, Ink);
            PlaceFromTop((RectTransform)button.transform, 0, 1, top, top + height, 3, 3);
            SoftShapes.Radius(button.image, Px(20));
            var picture = Mathf.Min(height - 24, 92);
            ArtAt(title + " Art", button.transform, art, new Vector2(0, 0.5f), new Vector2(30 + picture / 2, 0), picture);
            var lead = 30 + picture + 22;
            var label = button.GetComponentInChildren<Text>();
            label.alignment = TextAnchor.LowerLeft;
            label.rectTransform.anchorMin = new Vector2(0, 0.5f);
            label.rectTransform.offsetMin = new Vector2(lead, -4);
            label.rectTransform.offsetMax = new Vector2(-18, -10);
            FitText(label, 24, 34);
            var details = Label(title + " Effects", button.transform, effects, 25, Secondary, TextAnchor.UpperLeft,
                new Vector2(lead, 6), new Vector2(1, 0.5f), new Vector2(-18, -6));
            FitText(details, 20, 25);
            return button;
        }

        private const float IconGap = 12;

        // A line icon before a button's word, the two centred together.
        private static Image WithIcon(Button button, string icon, float size = 40)
        {
            var label = button.GetComponentInChildren<Text>();
            label.rectTransform.offsetMin += new Vector2(size + IconGap, 0);
            var image = IconAt(button.name + " Icon", button.transform, icon, label.color, new Vector2(0.5f, 0.5f), Vector2.zero, size);
            CentreIcon(label, image);
            return image;
        }

        // Again after the button's word has changed.
        private static void CentreIcon(Text label, Image icon) =>
            icon.rectTransform.anchoredPosition = new Vector2(-(IconGap + TextWidth(label)) / 2, 1);

        // The tick on the corner of what is chosen; its card turns yellow too.
        private static Image ChosenMark(string objectName, Transform card, float size = 40)
        {
            var mark = Surface(Box(objectName, card, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-size + 6, -6),
                new Vector2(6, size - 6)), Fern);
            SoftShapes.Disc(mark);
            Edge(mark, 2);
            IconAt("Check", mark.transform, "Check", Ink, new Vector2(0.5f, 0.5f), Vector2.zero, size * 0.6f);
            return mark;
        }

        // A small outlined tag of a picture and a few words: a price in stars, "Yours", "Level 3".
        private sealed class PriceTag
        {
            public const float Height = 50;
            private const float Lead = 54;

            public GameObject Root => root.gameObject;

            private readonly RectTransform root;
            private readonly Image ground;
            private readonly Image art;
            private readonly Text words;
            private readonly Vector2 anchor;
            private readonly Vector2 offset;

            // The offset is of the tag's middle from its anchor, or of its left or right end for an anchor on that side.
            public PriceTag(string objectName, Transform parent, Vector2 anchor, Vector2 offset)
            {
                this.anchor = anchor;
                this.offset = offset;
                root = Box(objectName, parent, anchor, anchor, Vector2.zero, Vector2.zero);
                ground = Surface(root, Butter);
                SoftShapes.Pill(ground);
                Edge(ground, 2);
                art = ArtAt("Tag Art", root, "Star", new Vector2(0, 0.5f), new Vector2(31, 1), 36);
                words = Label("Tag Label", root, "", 28, Ink, TextAnchor.MiddleLeft, new Vector2(Lead, 0), Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                words.horizontalOverflow = HorizontalWrapMode.Overflow;
            }

            // A null picture leaves the words alone, as for a price in money.
            public void Show(string picture, string text, Color colour, bool faint = false)
            {
                var lead = picture == null ? 24 : Lead;
                art.gameObject.SetActive(picture != null);
                if (picture != null)
                    SetArt(art, picture);
                art.color = new Color(1, 1, 1, faint ? 0.55f : 1);
                words.rectTransform.offsetMin = new Vector2(lead, 0);
                words.text = text;
                words.color = faint ? Secondary : Ink;
                ground.color = colour;
                var width = lead + TextWidth(words) + (picture == null ? 24 : 20);
                root.offsetMin = new Vector2(offset.x - anchor.x * width, offset.y - Height / 2);
                root.offsetMax = new Vector2(offset.x + (1 - anchor.x) * width, offset.y + Height / 2);
            }

            // A price: green once there are stars enough.
            public void ShowPrice(int stars, bool enough) => Show("Star", stars.ToString(), enough ? Fern : Cream, !enough);
        }

        // A little tag on a card's top edge: a price, a level, a number of days.
        private static (Image Ground, Text Label, Image Star) Tag(string objectName, Transform card, string labelName)
        {
            var root = Box(objectName, card, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, Vector2.zero);
            var ground = Surface(root, Butter);
            SoftShapes.Pill(ground);
            Edge(ground, 2);
            var star = ArtAt(objectName + " Star", root, "Star", new Vector2(0, 0.5f), new Vector2(20, 0), 28);
            var label = Label(labelName, root, "", 24, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero,
                FontStyle.Bold);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            return (ground, label, star);
        }

        private static void ShowTag((Image Ground, Text Label, Image Star) tag, string text, Color ground, bool star = false)
        {
            tag.Ground.gameObject.SetActive(text != null);
            if (text == null)
                return;
            tag.Ground.color = ground;
            tag.Label.text = text;
            tag.Star.gameObject.SetActive(star);
            tag.Label.rectTransform.offsetMin = new Vector2(star ? 26 : 0, 0);
            var rect = tag.Ground.rectTransform;
            rect.sizeDelta = new Vector2(TextWidth(tag.Label) + (star ? 48 : 26), 38);
            rect.anchoredPosition = new Vector2(0, -2);
        }

        // The crown on the corner of a special look: one from a pack the family doesn't have. It can still be tried on, so there
        // is never a lock here, nor a price or a way to a shop. The word the crown stands for is there too, unseen.
        private static GameObject CrownMark(string objectName, Transform card, string labelName)
        {
            var mark = ArtAt(objectName, card, "Crown", Vector2.one, new Vector2(-13, -7), 46);
            mark.rectTransform.localRotation = Quaternion.Euler(0, 0, -14);
            Label(labelName, mark.transform, "Special", 24, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero).enabled = false;
            return mark.gameObject;
        }

        // A button that shows its choice as a picture or a colour, with its name underneath.
        private sealed class PictureCaption
        {
            private readonly GameObject crown;
            private readonly Image picture;
            private readonly Image swatch;
            private readonly Text caption;

            public PictureCaption(Button button)
            {
                caption = button.GetComponentInChildren<Text>();
                caption.rectTransform.anchorMin = Vector2.zero;
                caption.rectTransform.anchorMax = new Vector2(1, 0);
                caption.rectTransform.offsetMin = new Vector2(12, 8);
                caption.rectTransform.offsetMax = new Vector2(-12, 40);
                FitText(caption, 18, 26);
                picture = Surface(Box(button.name + " Picture", button.transform, Vector2.zero, Vector2.one, new Vector2(10, 40),
                    new Vector2(-10, -8)), Color.white);
                picture.preserveAspect = true;
                picture.enabled = false;
                swatch = Surface(Box(button.name + " Swatch", button.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(-32, -14), new Vector2(32, 50)), Color.white);
                SoftShapes.Disc(swatch);
                Edge(swatch);
                swatch.gameObject.SetActive(false);
                crown = CrownMark(button.name + " Special", button.transform, button.name + " Special Label");
                crown.SetActive(false);
            }

            public void Show(string text, Sprite sprite, Color? colour, bool special = false)
            {
                crown.SetActive(special);
                caption.text = text;
                picture.sprite = sprite;
                picture.enabled = sprite != null && colour == null;
                swatch.gameObject.SetActive(colour.HasValue);
                if (colour is Color shade)
                    swatch.color = shade;
            }
        }

        // A row of little steps from a corner of a card, for levels and practice: ShowPips fills the first few.
        private static Image[] Pips(Transform card, int count, Vector2 corner, float width)
        {
            var pips = new Image[count];
            for (var i = 0; i < count; i++)
            {
                var left = corner.x + i * (width + 8);
                pips[i] = Surface(Box("Pip " + i, card, Vector2.zero, Vector2.zero, new Vector2(left, corner.y),
                    new Vector2(left + width, corner.y + 20)), Paper);
                SoftShapes.Pill(pips[i]);
                Edge(pips[i], 2);
            }

            return pips;
        }

        // Fewer than none hides the row. The step under way is a paler yellow.
        private static void ShowPips(Image[] pips, int full, Color colour, bool underWay = false)
        {
            for (var i = 0; i < pips.Length; i++)
            {
                pips[i].gameObject.SetActive(full >= 0);
                pips[i].color = i < full ? colour : underWay && i == full ? Butter : Paper;
            }
        }

        // A quick game's bar: a pin sweeps over it, and a tap counts while the pin is in the green.
        private sealed class TimingBar
        {
            private readonly float width;
            private readonly float middle;
            private readonly RectTransform zone;
            private readonly RectTransform pin;
            private float zoneAt;

            public RectTransform Root { get; }
            public bool InZone => pin.anchorMin.x >= zoneAt && pin.anchorMin.x <= zoneAt + width;
            // In the yellow heart of the zone.
            public bool InMiddle => Mathf.Abs(pin.anchorMin.x - zoneAt - width / 2) <= middle * width / 2;

            // middle: how much of the zone is its heart, for a game that tells good from perfect.
            public TimingBar(string prefix, RectTransform bar, float width, float middle = 0)
            {
                this.width = width;
                this.middle = middle;
                Root = bar;
                var ground = Surface(bar, Color.white);
                SoftShapes.Pill(ground);
                Edge(ground, 3);
                zone = Box(prefix + " Zone", bar, Vector2.zero, new Vector2(width, 1), new Vector2(0, 5), new Vector2(0, -5));
                var green = Surface(zone, Fern);
                SoftShapes.Pill(green);
                Edge(green, 0);
                if (middle > 0)
                    Surface(Box(prefix + " Middle", zone, new Vector2(0.5f - middle / 2, 0), new Vector2(0.5f + middle / 2, 1), Vector2.zero, Vector2.zero), Honey);
                pin = Box(prefix + " Marker", bar, new Vector2(0, -0.2f), new Vector2(0, 1.2f), new Vector2(-9, 0), new Vector2(9, 0));
                var marker = Surface(pin, middle > 0 ? Berry : Honey);
                SoftShapes.Pill(marker);
                Edge(marker);
            }

            public void MoveZone(System.Random random)
            {
                zoneAt = 0.1f + (float)random.NextDouble() * (0.8f - width);
                zone.anchorMin = new Vector2(zoneAt, 0);
                zone.anchorMax = new Vector2(zoneAt + width, 1);
            }

            // Sweeps the pin back and forth.
            public void Sweep(float distance)
            {
                var position = Mathf.PingPong(distance, 1f);
                pin.anchorMin = new Vector2(position, pin.anchorMin.y);
                pin.anchorMax = new Vector2(position, pin.anchorMax.y);
            }
        }

        private enum RowEnd { None, Arrow, Switch }

        // One line of a list to press: a picture, a title over a quiet line and, at its end, a switch or an arrow.
        private sealed class ListRow
        {
            public const float Height = 92;
            public const float Step = Height + 18;

            private readonly RectTransform track;
            private readonly Image trackGround;
            private readonly RectTransform knob;
            private readonly Text state;
            private readonly Transform arrow;

            public Button Button { get; }
            public Image Art { get; }
            public Text Title { get; }
            public Text Detail { get; }

            public ListRow(string objectName, RectTransform content, string art, string title, string detail, Action action,
                RowEnd end = RowEnd.Arrow)
            {
                Button = ActionButton(objectName, content, 0, 1, 0, 0, action, Paper, Ink);
                SoftShapes.Radius(Button.image, Px(18));
                var row = (RectTransform)Button.transform;
                Title = Button.GetComponentInChildren<Text>();
                Title.alignment = TextAnchor.LowerLeft;
                FitText(Title, 24, 31);
                Detail = Label(objectName + " Detail", row, "", 24, Secondary, TextAnchor.UpperLeft, Vector2.zero, Vector2.one,
                    Vector2.zero);
                FitText(Detail, 20, 24);
                Art = ArtAt(objectName + " Art", row, art, new Vector2(0, 0.5f), new Vector2(52, 0), 66);
                if (end == RowEnd.Arrow)
                {
                    arrow = IconAt(objectName + " Arrow", row, "Back", Ink, new Vector2(1, 0.5f), new Vector2(-36, 0), 34).transform;
                    SetOpen(false);
                }

                if (end == RowEnd.Switch)
                {
                    track = Box(objectName + " Switch", row, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-132, -28),
                        new Vector2(-20, 28));
                    trackGround = Surface(track, Divider);
                    SoftShapes.Pill(trackGround);
                    Edge(trackGround);
                    knob = Box(objectName + " Knob", track, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    var button = Surface(knob, Color.white);
                    SoftShapes.Disc(button);
                    Edge(button);
                    state = Label(objectName + " Switch Label", row, "", 24, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one,
                        Vector2.zero, FontStyle.Bold);
                    FitText(state, 18, 24);
                }

                Lead = end == RowEnd.Switch ? 146 : end == RowEnd.Arrow ? 64 : 18;
                Show(title, detail);
            }

            // How much of the row's right end its switch or arrow takes.
            private float Lead { get; }

            public void Show(string title, string detail)
            {
                Title.text = title;
                Detail.text = detail;
                var one = string.IsNullOrEmpty(detail);
                Title.alignment = one ? TextAnchor.MiddleLeft : TextAnchor.LowerLeft;
                Title.rectTransform.offsetMin = new Vector2(100, one ? 0 : Height * 0.49f);
                Title.rectTransform.offsetMax = new Vector2(-Lead, one ? 0 : -6);
                Detail.rectTransform.offsetMin = new Vector2(100, 4);
                Detail.rectTransform.offsetMax = new Vector2(-Lead, -Height * 0.51f);
            }

            public void Place(float top) => PlaceFromTop((RectTransform)Button.transform, 0, 1, top, top + Height, 3, 3);

            // For a row that unfolds something under it: the arrow points down while that is open.
            public void SetOpen(bool open) => arrow.localRotation = Quaternion.Euler(0, 0, open ? 90 : 180);

            public void SetSwitch(bool on)
            {
                track.gameObject.SetActive(true);
                trackGround.color = on ? Fern : Divider;
                knob.anchorMin = new Vector2(on ? 1 : 0, 0);
                knob.anchorMax = new Vector2(on ? 1 : 0, 1);
                knob.offsetMin = new Vector2(on ? -56 : 0, 0);
                knob.offsetMax = new Vector2(on ? 0 : 56, 0);
                state.text = on ? "On" : "Off";
                PlaceState(on ? -128 : -80, on ? -72 : -24);
            }

            // Words in the switch's place, for something that cannot be switched yet.
            public void SetSwitch(string instead)
            {
                track.gameObject.SetActive(false);
                state.text = instead;
                PlaceState(-150, -22);
            }

            private void PlaceState(float left, float right)
            {
                var rect = state.rectTransform;
                rect.anchorMin = new Vector2(1, 0);
                rect.anchorMax = Vector2.one;
                rect.offsetMin = new Vector2(left, 0);
                rect.offsetMax = new Vector2(right, 0);
                state.transform.SetAsLastSibling();
            }
        }

        // The quiet line at the bottom of a sheet: what just happened, or what could.
        private static Text SheetNote(string objectName, RectTransform content, float top, float bottom)
        {
            var note = Label(objectName, content, "", 26, Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero);
            FitText(note, 20, 26);
            PlaceFromTop(note.rectTransform, 0, 1, top, bottom, 4, 4);
            return note;
        }

        // A row of cards that scrolls sideways under the sheet's edges; a card cut off there shows that more follow.
        private sealed class Strip
        {
            private readonly RectTransform view;
            private readonly RectTransform slide;
            private readonly float pad;
            // How much of it shows at once.
            private readonly float room;

            // Cards are placed from its top left corner; the first one is in line with the rest of the sheet.
            public RectTransform Cards { get; }

            // The row runs `pad` past both sides of what it is on, to the edges of a phone's screen.
            public Strip(string objectName, RectTransform sheet, float top, float bottom, float pad = SheetPad, float room = 720)
            {
                this.pad = pad;
                this.room = room;
                view = Box(objectName, sheet, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                Move(top, bottom);
                Surface(view, Color.clear).raycastTarget = true;
                // Tags and lips stand out over the row's edges.
                view.gameObject.AddComponent<RectMask2D>().padding = new Vector4(0, -20, 0, -26);
                slide = Box("Slide", view, Vector2.zero, Vector2.up, Vector2.zero, Vector2.zero);
                slide.pivot = new Vector2(0, 0.5f);
                Cards = Box("Cards", slide, Vector2.zero, Vector2.one, new Vector2(pad, 0), new Vector2(-pad, 0));
                var scroll = view.gameObject.AddComponent<RowScroll>();
                scroll.viewport = view;
                scroll.content = slide;
                scroll.horizontal = true;
                scroll.vertical = false;
                scroll.movementType = ScrollRect.MovementType.Elastic;
                scroll.scrollSensitivity = 30;
                scroll.inertia = true;
            }

            public void Move(float top, float bottom) => PlaceFromTop(view, 0, 1, top, bottom, -pad, -pad);

            // How wide the cards are together; the row starts from its first one again, unless it is to stay where it is.
            public void SetWidth(float width, bool start = true)
            {
                slide.sizeDelta = new Vector2(width + 2 * pad, 0);
                if (start)
                    slide.anchoredPosition = Vector2.zero;
            }

            // Brings a card into view, with a piece of the next one.
            public void Reveal(float left, float width)
            {
                const float peek = 56;
                var at = Mathf.Clamp(-slide.anchoredPosition.x, left + width + 2 * pad + peek - room, left - peek);
                slide.anchoredPosition = new Vector2(-Mathf.Clamp(at, 0, Mathf.Max(0, slide.sizeDelta.x - room)), 0);
            }
        }

        // A step on a line of steps: a picture on a disc, with a tick once it is done, its name and a quiet line under it.
        // The routine's windows, the way back to well and the milestones all read this way.
        private sealed class StepMark
        {
            public RectTransform Root { get; }
            public Image Ground { get; }
            public Image Art { get; }
            public Image Tick { get; }
            public Text Name { get; }
            public Text Note { get; }

            public StepMark(string objectName, string nameOf, string noteOf, RectTransform row, float disc)
            {
                Root = Box(objectName, row, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var ground = Box("Disc", Root, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-disc / 2, -disc),
                    new Vector2(disc / 2, 0));
                Ground = Surface(ground, Paper);
                SoftShapes.Disc(Ground);
                Edge(Ground);
                Art = ArtAt("Art", ground, "Heart", new Vector2(0.5f, 0.5f), Vector2.zero, disc * 0.7f);
                Tick = Surface(Box("Tick", ground, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-28, -6), new Vector2(8, 30)), Fern);
                SoftShapes.Disc(Tick);
                Edge(Tick, 2);
                IconAt("Check", Tick.transform, "Check", Ink, new Vector2(0.5f, 0.5f), Vector2.zero, 22);
                Name = Label(nameOf, Root, "", 25, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(Name, 18, 25);
                PlaceFromTop(Name.rectTransform, 0, 1, disc + 5, disc + 40, 1, 1);
                Note = Label(noteOf, Root, "", 24, Secondary, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(Note, 18, 24);
                PlaceFromTop(Note.rectTransform, 0, 1, disc + 38, disc + 71, 1, 1);
            }

            // The height of a row of steps whose discs are this tall.
            public static float Height(float disc) => disc + 71;

            // Its share of the row.
            public void Span(int index, int count)
            {
                Root.anchorMin = new Vector2(index / (float)count, 0);
                Root.anchorMax = new Vector2((index + 1f) / count, 1);
                Root.offsetMin = Root.offsetMax = Vector2.zero;
            }

            public void Show(Color ground, Color? tick, bool faded = false)
            {
                Ground.color = ground;
                Tick.gameObject.SetActive(tick.HasValue);
                if (tick.HasValue)
                    Tick.color = tick.Value;
                Art.color = new Color(1, 1, 1, faded ? 0.4f : 1);
            }
        }

        // The line that joins a row of steps, behind their discs.
        private static void StepLine(string objectName, RectTransform row, float disc, float inset) =>
            Surface(Box(objectName, row, new Vector2(0, 1), Vector2.one, new Vector2(inset, -disc / 2 - 3),
                new Vector2(-inset, -disc / 2 + 3)), Divider);
    }
}
