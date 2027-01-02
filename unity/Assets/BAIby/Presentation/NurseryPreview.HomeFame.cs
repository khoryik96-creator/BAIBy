using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BAIby.Application;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Home Fame (docs/home-fame.md): the home's own number, on Home under its title. A tap opens the page with the best of every
    // breed that added up to it, and the present of the next title.
    public sealed partial class NurseryPreview
    {
        private FamePage famePage;
        // The title a room has already told about, so it is said once.
        private int fameTold = -1;

        private void BuildFame() => famePage = new FamePage(this, new Page("Fame Panel", pageLayer, "Fame Feedback", PageHead.Bottom), ShowHome);

        private void ShowFame()
        {
            view = HouseholdView.Fame;
            ApplyHouseholdView();
            famePage.Show();
        }

        // A word in a room when what was just done there earned the next title.
        private void TellFame()
        {
            var fame = household.Fame;
            if (!fame.CanOpen || fameTold == fame.Titles || view == HouseholdView.Home || view == HouseholdView.Fame)
                return;
            fameTold = fame.Titles;
            ShowTopHint($"Home Fame {Number(fame.Next.Fame)}! A present waits.", "Fame", 8, ShowFame);
            UpdateHomeDot();
        }

        private void OpenFamePresent()
        {
            var strongest = household.ShowPets.OrderByDescending(one => one.Pet.Power).FirstOrDefault().Pet;
            FamePresent present;
            try
            {
                present = household.OpenFamePresent();
            }
            catch (Exception error)
            {
                ReportFailure(error, "That couldn't be saved. Please try again.");
                return;
            }

            if (present == null)
                return;
            var lines = new List<(string, string, string)> { ("Heart", $"+{Number(present.Step.Hearts)} hearts", Number(household.Hearts) + " now") };
            if (present.TreatsFor is PetBreed breed)
                lines.Add(("Treat", $"+{present.Step.Treats} {BreedName(breed)} treats", household.Gate.TreatsOf(breed) + " now"));
            var first = household.Fame.Titles == 1;
            if (first)
                lines.Add(("RibbonGold", "The Ribbon Show is open!", null));
            var picture = strongest == null ? default : PictureOf(CompanionPortrait(FindCompanion(strongest.Slot)));
            meetCard ??= new MeetCard(safeArea);
            meetCard.Celebrate(picture, present.Step.Title + "!", lines, "Fame", Butter);
            famePage.Show(false);
            if (first)
                meetCard.Offer(("To the show", () =>
                {
                    CloseMeeting();
                    ShowRibbonShow();
                }), ("Later", CloseMeeting));
            else if (household.Fame.CanOpen)
                meetCard.Offer(("Next present", OpenFamePresent), ("Later", CloseMeeting));
            else
                meetCard.Offer(("Yay!", CloseMeeting), (null, null));
            UpdateHomeDot();
            UpdateMenuDots();
        }

        // Home's line of it: the number, climbing to what it has become since it was last seen, and the way to the next title.
        private sealed class FameCard
        {
            public const float Height = 76;
            private const float Lead = 72;

            private readonly NurseryPreview game;
            private readonly RectTransform root;
            private readonly Button button;
            private readonly RectTransform art;
            private readonly Text number;
            private readonly Text words;
            private readonly RectTransform track;
            private readonly Image fill;
            private readonly RectTransform present;
            private float shown = -1;
            private int total;

            public FameCard(NurseryPreview game, RectTransform parent)
            {
                this.game = game;
                button = ActionButton("Home Fame", parent, 0, 1, 0, 0, game.ShowFame, Paper, Ink);
                root = (RectTransform)button.transform;
                button.GetComponentInChildren<Text>().text = string.Empty;
                art = ArtAt("Home Fame Art", root, "Fame", new Vector2(0, 0.5f), new Vector2(32, 2), 62).rectTransform;
                number = Label("Home Fame Number", root, "", 46, Ink, TextAnchor.MiddleLeft, new Vector2(Lead, 0), Vector2.one, Vector2.zero, FontStyle.Bold);
                number.horizontalOverflow = HorizontalWrapMode.Overflow;
                words = Label("Home Fame Next", root, "", 24, Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(words, 18, 24);
                track = Box("Home Fame Bar", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                fill = Bar("Fill", track, Honey);
                present = ArtAt("Home Fame Present", root, "Present", new Vector2(1, 0.5f), new Vector2(-32, 2), 54).rectTransform;
                root.gameObject.SetActive(false);
            }

            // False until a pet has lived here.
            public bool Show()
            {
                var fame = game.household.Fame;
                root.gameObject.SetActive(fame.Total > 0);
                if (fame.Total <= 0)
                    return false;
                total = fame.Total;
                if (shown < 0)
                    shown = total;
                // A plain line of the page until a present waits; then it is a button that says so.
                button.image.color = fame.CanOpen ? Honey : WithAlpha(Paper, 0);
                Sticker(button.image, fame.CanOpen ? 3 : 0, fame.CanOpen ? 4 : 0);
                words.text = fame.CanOpen ? $"{fame.Next.Title}! Tap to open" : fame.Next == null ? "Home Fame" : $"{fame.Next.Title} at {Number(fame.Next.Fame)}";
                words.color = fame.CanOpen ? Ink : Secondary;
                fill.color = fame.CanOpen ? Fern : Honey;
                SetBar(fill, (float)fame.Along);
                present.gameObject.SetActive(fame.Next != null);
                // The bar starts where the widest the number gets ends.
                number.text = Number(total);
                var from = Lead + TextWidth(number) + 26;
                var right = fame.Next == null ? 20 : 76;
                PlaceFromTop(words.rectTransform, 0, 1, 4, 36, from, right);
                PlaceFromTop(track, 0, 1, 40, 64, from, right);
                number.text = Number((long)shown);
                return true;
            }

            public void Place(float top) => PlaceFromTop(root, 0, 1, top, top + Height, 0, 0);

            public void Tick(float now, float delta)
            {
                if (!root.gameObject.activeInHierarchy)
                    return;
                if (shown < total)
                {
                    shown = Mathf.Min(total, shown + Mathf.Max(30, (total - shown) * 3) * delta);
                    number.text = Number((long)shown);
                    art.localScale = Vector3.one * (shown < total ? 1.1f + 0.06f * Mathf.Sin(now * 20) : 1);
                }

                var beat = now % 2.4f;
                present.localRotation = Quaternion.Euler(0, 0, button.image.color == Honey && beat < 0.6f ? 9 * Mathf.Sin(beat / 0.6f * Mathf.PI * 4) : 0);
            }
        }

        // The page: the number, the next title with its present, and the best of every breed.
        private sealed class FamePage
        {
            private const float CardHeight = 432;
            private const float GridTop = CardHeight + 24 + 70;
            private const int Columns = 4;
            private const float Between = 14;
            private const float CellHeight = 226;
            private const float ClimbTime = 0.9f;

            private readonly RectTransform kept, keptFaces;

            private sealed class Cell
            {
                public Button Button;
                public Image Pet;
                public Text Unknown;
                public Text Name;
                public PriceTag Power;
                public PetBreed? Breed;
                public float Top;
            }

            private readonly NurseryPreview game;
            private readonly Page page;
            private readonly PageHead head;
            private readonly RectTransform art;
            private readonly Text title;
            private readonly Text number;
            private readonly Image fill;
            private readonly Text next;
            private readonly PriceTag hearts;
            private readonly PriceTag treats;
            private readonly Button open;
            private readonly Text breeds;
            private readonly List<Cell> cells = new List<Cell>();
            private float climbAt;
            private int total;

            public GameObject Root => page.Root;
            public Text Feedback => page.Feedback;

            public FamePage(NurseryPreview game, Page page, Action close)
            {
                this.game = game;
                this.page = page;
                page.SetFoot(48);
                head = new PageHead("Fame Heading", page.Header, "Close Home Fame", close, null);
                head.Title.text = "Home Fame";

                var card = Box("Fame Card", page.Content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(card, 0, 1, 0, CardHeight);
                var ground = Surface(card, Butter);
                SoftShapes.Radius(ground, Px(24));
                Edge(ground, 3);
                art = ArtAt("Fame Art", card, "Fame", new Vector2(0, 1), new Vector2(116, -110), 180).rectTransform;
                title = Label("Fame Title", card, "", 38, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(title, 26, 38);
                PlaceFromTop(title.rectTransform, 0, 1, 26, 78, 228, 24);
                number = Label("Fame Number", card, "", 100, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                number.horizontalOverflow = HorizontalWrapMode.Overflow;
                PlaceFromTop(number.rectTransform, 0, 1, 76, 194, 226, 0);
                var track = Box("Fame Bar", card, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(track, 0, 1, 216, 250, 30, 30);
                fill = Bar("Fill", track, Honey);
                next = Label("Fame Next", card, "", 30, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(next, 21, 30);
                PlaceFromTop(next.rectTransform, 0, 1, 262, 310, 32, 30);
                ArtAt("Fame Present", card, "Present", new Vector2(0, 0), new Vector2(68, 62), 84);
                hearts = new PriceTag("Fame Hearts", card, Vector2.zero, new Vector2(126, 62));
                treats = new PriceTag("Fame Treats", card, Vector2.zero, new Vector2(300, 62));
                open = ActionButton("Open present", card, 0, 1, 0, 0, game.OpenFamePresent, Fern, Ink);
                open.GetComponentInChildren<Text>().text = "Open";
                NurseryPreview.Place((RectTransform)open.transform, new Vector2(1, 0), new Vector2(-24, 22), new Vector2(196, 84));

                // Those who moved on.
                kept = Box("Home Keepsakes Area", page.Content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                SoftShapes.Radius(Surface(kept, Butter), Px(20));
                PlaceFromTop(Label("Home Keepsakes Heading", kept, "Keepsakes", 32, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one,
                    Vector2.zero, FontStyle.Bold).rectTransform, 0, 1, 14, KeptTop - 8, 28, 24);
                keptFaces = Box("Home keepsakes", kept, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

                breeds = Label("Fame Breeds", page.Content, "", 34, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                PlaceFromTop(breeds.rectTransform, 0, 1, CardHeight + 28, CardHeight + 80);
            }

            public void Show(bool fromTop = true)
            {
                var household = game.household;
                var fame = household.Fame;
                head.Show();
                Feedback.text = string.Empty;
                title.text = fame.Title ?? "Your home";
                if (fromTop)
                    climbAt = Time.unscaledTime;
                total = fame.Total;
                SetBar(fill, (float)fame.Along);
                next.text = fame.Next == null ? "You have every title there is!" : fame.CanOpen ? $"You earned {fame.Next.Title}!" : $"{fame.Next.Title} at {Number(fame.Next.Fame)}";
                hearts.Root.SetActive(fame.Next != null);
                treats.Root.SetActive(fame.Next != null);
                if (fame.Next != null)
                {
                    hearts.Show("Heart", Number(fame.Next.Hearts), Paper);
                    treats.Show("Treat", fame.Next.Treats.ToString(), Paper);
                }

                open.gameObject.SetActive(fame.CanOpen);

                var best = fame.Best.OrderByDescending(pair => pair.Value).ToList();
                breeds.text = "Best of every breed";
                const float width = (StackWidth - (Columns - 1) * Between) / Columns;
                for (var i = 0; i <= best.Count; i++)
                {
                    if (i == cells.Count)
                        cells.Add(NewCell(i, width));
                    var cell = cells[i];
                    var breed = i < best.Count ? best[i].Key : (PetBreed?)null;
                    cell.Button.gameObject.SetActive(true);
                    if (cell.Breed != breed || !breed.HasValue || fromTop)
                    {
                        cell.Pet.sprite = null;
                        cell.Pet.enabled = false;
                    }

                    cell.Breed = breed;
                    cell.Unknown.enabled = !breed.HasValue;
                    cell.Name.text = breed.HasValue ? BreedName(breed.Value) : "Next breed";
                    cell.Button.image.color = breed.HasValue ? Paper : Mist;
                    cell.Power.Show("Paw", breed.HasValue ? Number(best[i].Value) : "+ ?", breed.HasValue ? Butter : Paper);
                }

                for (var i = best.Count + 1; i < cells.Count; i++)
                    cells[i].Button.gameObject.SetActive(false);
                var end = cells[best.Count].Top + CellHeight + 10;
                kept.gameObject.SetActive(household.Keepsakes.Count > 0);
                for (var i = keptFaces.childCount - 1; i >= 0; i--)
                {
                    var child = keptFaces.GetChild(i);
                    child.SetParent(null, false);
                    UnityEngine.Object.Destroy(child.gameObject);
                }

                if (household.Keepsakes.Count > 0)
                {
                    var height = ShowKeepsakes(household.Keepsakes);
                    PlaceFromTop(kept, 0, 1, end + 24, end + 24 + height);
                    end += height + 34;
                }

                page.SetHeight(end);
                if (fromTop)
                    page.ScrollToTop();
                (fame.CanOpen ? open : head.Close).Select();
            }

            private Cell NewCell(int index, float width)
            {
                var column = index % Columns;
                var cell = new Cell { Top = GridTop + index / Columns * (CellHeight + 18) };
                cell.Button = ActionButton("Fame breed " + index, page.Content, 0, 1, 0, 0, () => Tell(cell), Paper, Ink);
                SoftShapes.Radius(cell.Button.image, Px(18));
                PlaceFromTop((RectTransform)cell.Button.transform, 0, 0, cell.Top, cell.Top + CellHeight, column * (width + Between), -column * (width + Between) - width);
                cell.Pet = Surface(Box("Picture", cell.Button.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero), Color.white);
                cell.Name = cell.Button.GetComponentInChildren<Text>();
                cell.Unknown = Label("Unknown", cell.Button.transform, "?", 92, Divider, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                PlaceFromTop(cell.Unknown.rectTransform, 0, 1, 62, CellHeight - 52);
                FitText(cell.Name, 18, 23);
                PlaceFromTop(cell.Name.rectTransform, 0, 1, CellHeight - 52, CellHeight - 4, 6, 6);
                cell.Power = new PriceTag("Power", cell.Button.transform, new Vector2(0.5f, 1), new Vector2(0, -36));
                return cell;
            }

            private const float KeptTop = 72;
            private const float KeptFace = 88;
            private const float KeptStep = KeptFace + 18;

            // The little ones who moved on, two to a row: how they looked, their names and the days they were here. Returns the
            // card's height.
            private float ShowKeepsakes(IReadOnlyList<Keepsake> all)
            {
                for (var i = 0; i < all.Count; i++)
                {
                    var one = all[i];
                    var name = "Keepsake " + one.Name;
                    var cell = Box(name, keptFaces, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    var top = KeptTop + i / 2 * KeptStep;
                    PlaceFromTop(cell, i % 2 * 0.5f, i % 2 * 0.5f + 0.5f, top, top + KeptFace, 24, 8);
                    var face = new FaceDisc(name + " Portrait", cell, new Vector2(0, 0.5f), new Vector2(KeptFace / 2, 0), KeptFace, Paper);
                    if (one.PetAppearance != null)
                        face.ShowPet(game.PictureOf(game.petStage.PortraitFor(game.ShownPet(one.PetAppearance), game.household.PetCatalog,
                            one.PetStage)));
                    else
                        face.ShowBaby(game.nursery.PhotoSprite(game.ShownLook(one.Appearance), (int)one.Stage, false));
                    var title = Label(name + " Name", cell, one.Name, 29, Ink, TextAnchor.LowerLeft, new Vector2(KeptFace + 16, KeptFace / 2),
                        Vector2.one, Vector2.zero, FontStyle.Bold);
                    SetRole(title, TextRole.Heading);
                    FitText(title, 20, 29);
                    FitText(Label(name + " Days", cell, $"{Day(one.AdoptedAt)} – {Day(one.FarewellAt)}", 25, Secondary, TextAnchor.UpperLeft,
                        new Vector2(KeptFace + 16, 0), new Vector2(1, 0.5f), Vector2.zero), 20, 25);
                }

                return KeptTop + (all.Count + 1) / 2 * KeptStep + 6;
            }

            private static string Day(DateTimeOffset instant) =>
                instant.ToLocalTime().ToString("MMM d", CultureInfo.InvariantCulture);

            private void Tell(Cell cell) => Feedback.text = cell.Breed.HasValue
                ? $"The strongest {BreedName(cell.Breed.Value)} you ever had. Its Paw Power counts for good."
                : "Bring home another breed and its best Paw Power adds up too.";

            public void Tick()
            {
                if (!Root.activeInHierarchy)
                    return;
                page.Tick();
                var now = Time.unscaledTime;
                var t = Mathf.Clamp01((now - climbAt) / ClimbTime);
                number.text = Number((long)Math.Round(total * (1 - Math.Pow(1 - t, 3))));
                art.localScale = Vector3.one * (1 + 0.12f * Mathf.Sin(Mathf.PI * t));
                art.localRotation = Quaternion.Euler(0, 0, 2.5f * Mathf.Sin(now * 1.8f));

                // One picture a frame, so opening the page doesn't hold the game up.
                var cell = cells.Find(one => one.Breed.HasValue && one.Button.gameObject.activeSelf && one.Pet.sprite == null && page.InView(one.Top, CellHeight));
                if (cell == null)
                    return;
                var here = game.household.Companions.Where(c => c.PetState?.Breed == cell.Breed.Value).OrderByDescending(c => game.household.PawOf(c.Slot).Power).FirstOrDefault();
                (here == null ? game.WishPicture(cell.Breed.Value) : game.PictureOf(game.CompanionPortrait(here))).Stand(cell.Pet, new Vector2(0, 54), 132, 102);
            }
        }
    }
}
