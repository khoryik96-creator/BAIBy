using System;
using BAIby.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // The household's full-screen pages and the menu that joins them (docs/interface-style.md): Home, the Journey, Pet Wish
    // and the Star shop, each one tap from the others. A sheet opened from a page lies over it, with the page shaded behind,
    // so nothing opened from Home ever looks like it left Home.
    public sealed partial class NurseryPreview
    {
        private const float MenuHeight = 122;
        private const float MenuBottom = 30;
        // What a page leaves free at its end, so its last card scrolls clear of the menu.
        private const float MenuRoom = MenuBottom + MenuHeight + 36;

        private static readonly (string Name, string Label, string Icon)[] MenuTabs =
        {
            ("Menu Home", "Home", "Home"), ("Menu Journey", "Journey", "Flag"), ("Menu Wish", "Wish", "Sparkle"), ("Menu Shop", "Shop", "Shop")
        };

        private RectTransform pageLayer;
        private GameObject pageShade;
        private GameObject menuRoot;
        private GameObject menuGround;
        private TabBar menu;
        // The page a sheet lies over; Nursery while it lies over a room.
        private HouseholdView pageBehind = HouseholdView.Nursery;

        private static bool IsPage(HouseholdView view) =>
            view == HouseholdView.Home || view == HouseholdView.Badges || view == HouseholdView.Wish || view == HouseholdView.Shop ||
            view == HouseholdView.Premium || view == HouseholdView.Trip || view == HouseholdView.Friends || view == HouseholdView.Fame || view == HouseholdView.Show ||
            view == HouseholdView.Family;

        // Sheets that open over whatever was on screen: a room or a page.
        private static bool IsSheet(HouseholdView view)
        {
            switch (view)
            {
                case HouseholdView.Goodbye:
                case HouseholdView.Gate:
                case HouseholdView.MoreRooms:
                case HouseholdView.Settings:
                case HouseholdView.Helpers:
                case HouseholdView.Looks:
                case HouseholdView.Reminders:
                case HouseholdView.Goals:
                case HouseholdView.Journal:
                case HouseholdView.Wake:
                case HouseholdView.Arcade:
                case HouseholdView.Upgrades:
                case HouseholdView.Offer:
                    return true;
                default:
                    return false;
            }
        }

        private bool PageShown(HouseholdView page) => view == page || (IsSheet(view) && pageBehind == page);

        // The layer every page sits on, behind the sheets made after it.
        private void BuildPageLayer() =>
            pageLayer = Box("Pages", safeArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

        // The menu and the shade lie over the pages; call once every page is built.
        private void BuildMenu()
        {
            var root = Box("Main Menu", pageLayer, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-StackWidth / 2, MenuBottom),
                new Vector2(StackWidth / 2, MenuBottom + MenuHeight));
            menuRoot = root.gameObject;
            // What scrolls ends behind the menu, never in a strip under it.
            menuGround = Surface(Box("Main Menu Ground", root, Vector2.zero, new Vector2(1, 0.5f), new Vector2(-1200, -800), new Vector2(1200, 0)), Cream).gameObject;
            menu = new TabBar("Main Menu Bar", root, MenuTabs, PickMenu);
            menu.Place(0, MenuHeight);
            menu.Root.GetComponent<Image>().color = Paper;

            var shade = Surface(Box("Page Shade", pageLayer, Vector2.zero, Vector2.one, new Vector2(-800, -800), new Vector2(800, 800)),
                WithAlpha(Ink, 0.55f));
            shade.raycastTarget = true;
            var away = shade.gameObject.AddComponent<Button>();
            away.targetGraphic = shade;
            away.transition = Selectable.Transition.None;
            away.onClick.AddListener(GoBack);
            pageShade = shade.gameObject;
            pageShade.SetActive(false);
        }

        private void PickMenu(int tab)
        {
            Clicked();
            switch (tab)
            {
                case 0:
                    if (view != HouseholdView.Home)
                        ShowHome();
                    break;
                case 1:
                    if (view != HouseholdView.Badges)
                        ShowJourney();
                    break;
                case 2:
                    if (view != HouseholdView.Wish)
                        ShowWish();
                    break;
                default:
                    if (view != HouseholdView.Shop)
                        ShowShop();
                    break;
            }
        }

        // Whether a page has a cross to close it: the menu leads everywhere, but not back to the room the page was opened from,
        // and there is no menu before anyone lives here (ApplyPages).
        private bool NeedsClose(HouseholdView back) => back != HouseholdView.Home || household.Companions.Count == 0;

        // The room to go back to from a page opened now, also through Today's goals or another page; Home when no room led here.
        private HouseholdView WayBack()
        {
            var from = view == HouseholdView.Goals ? goalsReturn : view;
            if (from == HouseholdView.Shop)
                from = shopReturn;
            else if (from == HouseholdView.Badges)
                from = journeyReturn;
            else if (from == HouseholdView.Wish)
                from = wishReturn;
            else if (from == HouseholdView.Trip)
                from = tripReturn;
            return from == HouseholdView.Nursery || from == HouseholdView.PetRoom || from == HouseholdView.BigHouse ? from : HouseholdView.Home;
        }

        // Shows the page the view is on or lies over, its place in the menu and what waits elsewhere.
        private void ApplyPages()
        {
            var page = PageShown(HouseholdView.Home) ? 0 : PageShown(HouseholdView.Badges) ? 1 : PageShown(HouseholdView.Wish) ? 2
                : PageShown(HouseholdView.Shop) ? 3 : PageShown(HouseholdView.Premium) ? 4 : PageShown(HouseholdView.Trip) ? 5
                : PageShown(HouseholdView.Friends) || PageShown(HouseholdView.Fame) || PageShown(HouseholdView.Show) ||
                PageShown(HouseholdView.Family) ? 6 : -1;
            // Choosing pets to wish for and finding them fill the screen, as trips do, and the grown-ups' shop is not a child's
            // to wander in and out of; before anyone lives here there is nowhere else to go.
            var inMenu = page >= 0 && page < 4 && !(page == 2 && wishMode != WishMode.Home) && household != null &&
                household.Companions.Count > 0;
            menuRoot.SetActive(inMenu);
            // (Home is the room, down to the bottom of the screen)
            menuGround.SetActive(page != 0);
            pageShade.SetActive(page >= 0 && !IsPage(view));
            if (!inMenu)
                return;
            menu.Show(page);
            UpdateMenuDots();
        }

        // A dot on Home while a pet on a trip has a question or a bag to open, somebody is at the gate, a title waits or the show has
        // the home's pet to come on stage, on the Journey while a badge or a room of the dream
        // home is ready, and on Wish while a free wish waits.
        private void UpdateMenuDots()
        {
            if (menu == null || household == null)
                return;
            menu.SetDot(0, (TripCalls || BabyCalls || WaitingAtGate > 0 || FameOrShowCalls) && !PageShown(HouseholdView.Home));
            menu.SetDot(1, Journey.Claimable(household.Journey) > 0 || household.HomeBuildable.HasValue);
            menu.SetDot(2, household.FreeWishes > 0);
        }

        // The stars to spend, on a yellow chip; a tap opens today's goals.
        private sealed class StarChip
        {
            public const float Size = 86;

            private readonly RectTransform root;
            private readonly Text count;

            public StarChip(string objectName, Transform parent, Action tap)
            {
                root = (RectTransform)Chunk(objectName, parent, tap, Butter).transform;
                ArtAt(objectName + " Star", root, "Star", new Vector2(0, 0.5f), new Vector2(43, 1), 50);
                count = Label(objectName + " Count", root, "", 36, Ink, TextAnchor.MiddleLeft, new Vector2(StarPillLead, 0), Vector2.one,
                    Vector2.zero, FontStyle.Bold);
                count.horizontalOverflow = HorizontalWrapMode.Overflow;
            }

            // Placed from its parent's top right corner; returns how wide it is.
            public float Show(int stars, float right, float top)
            {
                count.text = stars.ToString(System.Globalization.CultureInfo.InvariantCulture);
                var width = Mathf.Clamp(StarPillLead + TextWidth(count) + 26, 124, 230);
                Place(root, Vector2.one, new Vector2(-right, -top), new Vector2(width, Size));
                return width;
            }
        }

        // A page's title row: what the page is, the stars to spend (unless there is nothing for them there) and, when a room
        // opened it, the cross back to that room.
        private sealed class PageHead
        {
            public const float Top = 24;
            // Where what follows the title row starts.
            public const float Bottom = Top + StarChip.Size + 24;

            private readonly StarChip stars;

            public Text Title { get; }
            public Button Close { get; }

            public PageHead(string objectName, RectTransform header, string closeName, Action close, Action goals)
            {
                Title = Label(objectName, header, "", 55, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                FitText(Title, 32, 55);
                if (goals != null)
                    stars = new StarChip(objectName + " Stars", header, goals);
                Close = IconButton(closeName, header, "Close", close, Paper);
                Place((RectTransform)Close.transform, Vector2.one, new Vector2(0, -Top), new Vector2(StarChip.Size, StarChip.Size));
            }

            public void Show(int starCount = 0, bool canClose = true)
            {
                Close.gameObject.SetActive(canClose);
                var right = canClose ? StarChip.Size + 14 : 0;
                if (stars != null)
                    right += stars.Show(starCount, right, Top) + 20;
                PlaceFromTop(Title.rectTransform, 0, 1, Top, Top + StarChip.Size, 0, right);
            }
        }

        // A pet's portrait with the part of it the pet fills: breeds differ in how much air they have above their ears.
        private readonly struct PetPicture
        {
            private readonly Rect box;
            private readonly float head;
            private readonly Vector3 eye;

            public Sprite Sprite { get; }

            // Where the top of its head is, as shares of the picture.
            public Vector2 Seat { get; }

            public PetPicture(Sprite sprite, Rect box, float head, Vector3 eye, Vector2 seat) =>
                (Sprite, this.box, this.head, this.eye, Seat) = (sprite, box, head, eye, seat);

            // The part of the picture the pet fills, and how far across that its head is; a head to the right looks there.
            public Rect Box => box;
            public float Head => box.width > 0 ? Mathf.Clamp01((head - box.xMin) / box.width) : 0.5f;
            public bool LooksRight => Head > 0.5f;

            // The size of the pet itself when it is as large as fits.
            public Vector2 Fit(float width, float height)
            {
                if (Sprite == null || box.width <= 0 || box.height <= 0)
                    return Vector2.zero;
                var size = Vector2.Scale(Sprite.rect.size, box.size);
                return size * Mathf.Min(width / size.x, height / size.y);
            }

            // As large as fits a width and a height, its feet in the middle of the given point of the image's anchor.
            public void Stand(Image image, Vector2 feet, float width, float height)
            {
                image.sprite = Sprite;
                image.enabled = Sprite != null;
                if (Sprite == null)
                    return;
                var size = Sprite.rect.size;
                var rect = image.rectTransform;
                rect.pivot = new Vector2(box.center.x, box.yMin);
                rect.sizeDelta = size * Mathf.Min(width / (size.x * box.width), height / (size.y * box.height));
                rect.anchoredPosition = feet;
            }

            // The square of the picture that holds its face, as PictureShape's focus and zoom.
            public (Vector2 Focus, float Zoom) Face()
            {
                var size = Sprite.rect.size;
                // A fish's face is round its one eye, which looks ahead.
                var fish = eye.z > 0;
                var side = fish ? eye.z * size.x * 3.2f : Mathf.Min(box.height * size.y * 0.66f, box.width * size.x);
                var square = new Vector2(side / size.x, side / size.y);
                var corner = fish ? new Vector2(eye.x - square.x * 0.62f, eye.y - square.y * 0.56f)
                    : new Vector2(head - square.x / 2, box.yMax + square.y * 0.07f - square.y);
                return (new Vector2(Mathf.Clamp01(corner.x / Mathf.Max(0.001f, 1 - square.x)),
                    Mathf.Clamp01(corner.y / Mathf.Max(0.001f, 1 - square.y))), Mathf.Max(1, Mathf.Min(size.x, size.y) / side));
            }
        }

        private PetPicture PictureOf(Sprite portrait)
        {
            var (box, head, eye) = petStage.PortraitBox(portrait);
            return new PetPicture(portrait, box, head, eye, petStage.PortraitCrown(portrait));
        }

        // Someone's face on a round chip, cut from their portrait.
        private sealed class FaceDisc
        {
            private readonly Image picture;
            private readonly PictureShape shape;
            private readonly float size;

            public Image Ground { get; }

            public FaceDisc(string objectName, Transform parent, Vector2 anchor, Vector2 offset, float size, Color ground)
            {
                this.size = size;
                Ground = Surface(Box(objectName, parent, anchor, anchor, offset - Vector2.one * size / 2, offset + Vector2.one * size / 2),
                    ground);
                SoftShapes.Disc(Ground);
                Edge(Ground);
                var rim = Px(2.5f) - 0.6f;
                picture = Surface(Box(objectName + " Face", Ground.transform, Vector2.zero, Vector2.one, new Vector2(rim, rim),
                    new Vector2(-rim, -rim)), Color.white);
                // (nobody's yet)
                picture.enabled = false;
                shape = picture.gameObject.AddComponent<PictureShape>();
            }

            // A baby's head is at the top of its portrait.
            public void ShowBaby(Sprite portrait)
            {
                picture.enabled = portrait != null;
                picture.sprite = portrait;
                shape.Set(size / 2, new Vector2(0.5f, 1), 1.35f);
            }

            // Glitter round a shiny pet's face.
            public void Sparkle(bool shiny)
            {
                if (!Ground.TryGetComponent<Glitter>(out var glitter) && shiny)
                    glitter = Ground.gameObject.AddComponent<Glitter>();
                if (glitter != null)
                    glitter.Shown = shiny;
            }

            public void Fade(float alpha) => picture.color = new Color(1, 1, 1, alpha);

            public void ShowPet(PetPicture pet)
            {
                picture.enabled = pet.Sprite != null;
                picture.sprite = pet.Sprite;
                if (pet.Sprite == null)
                    return;
                var (focus, zoom) = pet.Face();
                shape.Set(size / 2, focus, zoom);
            }
        }

        // One page on the cream ground, over the whole screen: a header that stays and content that scrolls under it.
        private sealed class Page
        {
            private readonly RectTransform viewport;
            private readonly RectTransform noteCard;
            private readonly GameObject note;
            // What the page leaves free at its end: the menu's room, or that of its own button.
            private float foot = MenuRoom;
            private string said;
            private float saidAt;
            private float? glideTo;

            public GameObject Root { get; }
            // As wide as the content, at the top of the screen.
            public RectTransform Header { get; }
            public RectTransform Content { get; }
            // What just happened, on a card over the menu; it goes once there was time to read it.
            public Text Feedback { get; }
            public bool NoteShows => note.activeSelf;

            public Page(string objectName, Transform layer, string feedbackName, float headerHeight = 0)
            {
                var root = Box(objectName, layer, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                Root = root.gameObject;
                var ground = Surface(Box("Page Ground", root, Vector2.zero, Vector2.one, new Vector2(-800, -800), new Vector2(800, 800)),
                    Cream);
                ground.raycastTarget = true;

                viewport = Box("Page Viewport", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var catcher = Surface(viewport, Color.clear);
                catcher.raycastTarget = true;
                viewport.gameObject.AddComponent<RectMask2D>();
                Content = Box("Content", viewport, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-StackWidth / 2, -1200),
                    new Vector2(StackWidth / 2, 0));
                Content.pivot = new Vector2(0.5f, 1);
                // (moving the pivot moved it down)
                Content.anchoredPosition = Vector2.zero;
                var scroll = Root.AddComponent<ScrollRect>();
                scroll.viewport = viewport;
                scroll.content = Content;
                scroll.horizontal = false;
                scroll.vertical = true;
                scroll.movementType = ScrollRect.MovementType.Elastic;
                scroll.scrollSensitivity = 30;
                scroll.inertia = true;

                Header = Box("Page Header", root, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-StackWidth / 2, 0),
                    new Vector2(StackWidth / 2, 0));
                SetHeader(headerHeight);

                var card = noteCard = Box("Page Note", root, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero);
                SetFoot(MenuRoom);
                note = card.gameObject;
                var paper = Surface(card, Butter);
                SoftShapes.Radius(paper, Px(18));
                Edge(paper);
                Feedback = Label(feedbackName, card, "", 27, Ink, TextAnchor.MiddleCenter, new Vector2(24, 8), Vector2.one,
                    new Vector2(-24, -8));
                FitText(Feedback, 21, 27);
                note.SetActive(false);
                Root.SetActive(false);
            }

            // For a page that lies over the room itself: no ground of its own, and nothing that scrolls.
            public void OverRoom()
            {
                Root.transform.Find("Page Ground").gameObject.SetActive(false);
                Root.GetComponent<ScrollRect>().enabled = false;
                viewport.GetComponent<Image>().raycastTarget = false;
            }

            // The room the header takes; the content scrolls from there down, and on under the screen's bottom edge.
            public void SetHeader(float height)
            {
                Header.offsetMin = new Vector2(-StackWidth / 2, -height);
                viewport.offsetMax = new Vector2(0, -height);
                // With no header the content may slide under the status bar too.
                viewport.GetComponent<RectMask2D>().padding = new Vector4(-800, -400, -800, height > 0 ? 0 : -400);
            }

            // How tall the content is, menu aside.
            public void SetHeight(float height) => Content.sizeDelta = new Vector2(Content.sizeDelta.x, height + foot);

            // For a page whose own button takes the menu's place; call before SetHeight.
            public void SetFoot(float height)
            {
                foot = height;
                noteCard.offsetMin = new Vector2(-StackWidth / 2, foot - 20);
                noteCard.offsetMax = new Vector2(StackWidth / 2, foot + 66);
            }

            public void ScrollToTop()
            {
                glideTo = null;
                Content.anchoredPosition = Vector2.zero;
            }

            // For a page that is read from its end upward: down to its end, or as far as leaves this height of the content in view.
            public void ScrollToEnd(float top)
            {
                glideTo = null;
                Content.anchoredPosition = new Vector2(0, Mathf.Max(0, Mathf.Min(top, Content.rect.height - viewport.rect.height)));
            }

            // Whether any of this part of the content is on screen, or about to be.
            public bool InView(float top, float height)
            {
                const float near = 160;
                var from = Content.anchoredPosition.y;
                return top + height > from - near && top < from + viewport.rect.height + near;
            }

            // Scrolls gently until this height of the content is at the top, or as near as the page's end allows.
            public void GlideTo(float top) => glideTo = top;

            // Every frame.
            public void Tick()
            {
                var says = !string.IsNullOrEmpty(Feedback.text);
                if (says && !ReferenceEquals(said, Feedback.text))
                    (said, saidAt) = (Feedback.text, Time.unscaledTime);
                else if (says && Time.unscaledTime - saidAt > 3.5f + said.Length * 0.06f)
                {
                    Feedback.text = said = string.Empty;
                    says = false;
                }

                if (note.activeSelf != says)
                    note.SetActive(says);
                if (!(glideTo is float goal))
                    return;
                goal = Mathf.Clamp(goal, 0, Mathf.Max(0, Content.rect.height - viewport.rect.height));
                var at = Mathf.Lerp(Content.anchoredPosition.y, goal, 1 - Mathf.Exp(-14 * Time.unscaledDeltaTime));
                if (Mathf.Abs(at - goal) < 1)
                    (at, glideTo) = (goal, null);
                Content.anchoredPosition = new Vector2(Content.anchoredPosition.x, at);
            }
        }
    }
}
