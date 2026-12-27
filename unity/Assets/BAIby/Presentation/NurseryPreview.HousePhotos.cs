using System;
using System.Collections.Generic;
using System.Globalization;
using BAIby.Application;
using BAIby.Character;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Family photos in the Big House. One tap and everyone lines up on the rug (HouseStage.Pose), the camera counts to three,
    // and the print comes out: keep it, or take another, since now and then somebody blinks. All six with their eyes open is a
    // golden one. Two that become best friends get one of their own (NurseryPreview.HouseFriends), on pink paper. The newest
    // print hangs under the stars; a tap on it leafs through those that were kept. A print is never
    // stored as a picture (FamilyPhoto): it is laid out again from the room and the pets' portraits.
    public sealed partial class NurseryPreview
    {
        private Button housePhotoTile;
        private HousePhotoView housePhotos;
        private RectTransform housePrint;
        private FamilyPrint housePrintFace;
        private float housePrintDown;
        private float housePrintCame = -1;
        // Photos in a row that somebody spoilt.
        private int spoiltPhotos;

        private const float HousePrintSide = 52 * PxUnits;
        private const float HousePrintTop = 26;

        private void BuildHousePhotos()
        {
            housePrint = Box("Family photos", header.transform, Vector2.one, Vector2.one, Vector2.zero, Vector2.zero);
            housePrint.pivot = new Vector2(0.5f, 0.5f);
            housePrintFace = new FamilyPrint(this, "Newest", housePrint, HousePrintSide, false);
            housePrintFace.Root.localRotation = Quaternion.Euler(0, 0, 3);
            housePrint.sizeDelta = housePrintFace.Size;
            var touch = Surface(housePrint, Color.clear);
            touch.raycastTarget = true;
            housePrint.gameObject.AddComponent<PressBounce>();
            var button = housePrint.gameObject.AddComponent<Button>();
            button.targetGraphic = touch;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(Clicked);
            button.onClick.AddListener(OpenHousePhotos);
            housePrint.gameObject.SetActive(false);
            housePhotos = new HousePhotoView(this, safeArea);
        }

        // While they line up and while a print is looked at nothing else is told.
        private bool AtHousePhoto => house.Posing || housePhotos.Shown;

        // Everyone to the rug, each time in another order.
        private void TakeHousePhoto()
        {
            if (house.Posing)
                return;
            LineUpForPhoto();
        }

        private void LineUpForPhoto()
        {
            var pets = household.HousePets;
            if (pets.Count == 0)
                return;
            if (!house.Holds(pets))
                house.Settle(pets);
            var looks = new List<(PetBreed, Species, PetStage)>();
            foreach (var pet in pets)
                looks.Add((pet.PetState.Appearance.Breed, pet.PetState.Species, pet.PetState.Stage));
            var mates = household.Housemates;
            var order = PhotoPlan.LineUp(looks, juiceRandom, (i, j) => mates.HeartsOf(pets[i].Slot, pets[j].Slot));
            var places = new List<(int Slot, Vector2 Spot)>();
            var slots = new List<int>();
            for (var i = 0; i < order.Length; i++)
            {
                var (breed, species, stage) = looks[order[i]];
                slots.Add(pets[order[i]].Slot);
                places.Add((pets[order[i]].Slot, PhotoPlan.Spot(i, order.Length, breed, species, stage)));
            }

            house.Pose(places, PhotoPlan.Frame(order.Length), () => ClickHousePhoto(slots));
            HideReminderHint();
            TellHouse();
        }

        // The click: everyone as it stands there, with the face it makes just then.
        private void ClickHousePhoto(IReadOnlyList<int> slots)
        {
            var there = new List<HouseholdCompanion>();
            foreach (var slot in slots)
                if (FindCompanion(slot) is HouseholdCompanion one && one.PetState != null)
                    there.Add(one);
            if (there.Count == 0)
            {
                house.Rest();
                return;
            }

            var moods = new List<(bool, bool)>();
            foreach (var one in there)
                moods.Add((IsSleepy(one.PetState) || PetSimulation.IsNapping(one.PetState), one.PetState.Care != null && one.PetState.Care.IsUnwell));
            var faces = FamilyPhoto.Faces(moods, spoiltPhotos, juiceRandom);
            var pets = new List<PhotoPet>();
            for (var i = 0; i < there.Count; i++)
                pets.Add(new PhotoPet(there[i].Name, ShownPet(there[i].PetState.Appearance), there[i].PetState.Stage, faces[i]));
            var photo = new FamilyPhoto(household.Now.UtcTicks, pets);
            spoiltPhotos = photo.Spoiler == null ? 0 : spoiltPhotos + 1;
            Sfx("camera");
            RefreshBigHouse();
            housePhotos.ShowNew(photo);
        }

        private void KeepHousePhoto()
        {
            try
            {
                household.KeepFamilyPhoto(housePhotos.Photo);
            }
            catch (Exception error)
            {
                ReportFailure(error, "The photo couldn't be saved. Please try again.");
                return;
            }

            Sfx("chime", 0.8f);
            houseProgressWaits = true;
            FlyHousePhoto();
        }

        // The print on show goes to its place under the stars.
        private void FlyHousePhoto()
        {
            ShowHousePrint();
            housePhotos.FlyTo(housePrint, housePrintFace.Root.lossyScale.x * HousePrintSide);
            // (it is not there before the print has come down)
            housePrintCame = Time.unscaledTime + HousePhotoView.Flight;
            DrawHousePrint();
            house.Rest();
            TellHouse();
            houseNewsAt = Mathf.Max(houseNewsAt, Time.unscaledTime + HousePhotoView.Flight + 0.4f);
        }

        private void RetakeHousePhoto()
        {
            housePhotos.Hide();
            LineUpForPhoto();
        }

        private void OpenHousePhotos()
        {
            if (house.Posing || household.FamilyAlbum.IsEmpty)
                return;
            CloseHouseFriends();
            HideReminderHint();
            RefreshBigHouse();
            housePhotos.Leaf(household.FamilyAlbum.Photos, 0);
        }

        // The cross, or the way back: a photo that was not kept is gone. False when none is open.
        private bool CloseHousePhoto()
        {
            if (!AtHousePhoto)
                return false;
            LeaveHousePhoto();
            RefreshBigHouse();
            return true;
        }

        private void LeaveHousePhoto()
        {
            housePhotos.Hide();
            if (house.Posing)
                house.Rest();
            ShowHousePrint();
        }

        // Hangs the newest print under the stars; nothing hangs there before the first.
        private void ShowHousePrint()
        {
            FamilyPhoto newest = null;
            foreach (var photo in household.FamilyAlbum.Photos)
                if (newest == null && !IsNews(photo))
                    newest = photo;
            var shown = view == HouseholdView.BigHouse && newest != null;
            housePrint.gameObject.SetActive(shown);
            if (shown)
                housePrintFace.Show(newest);
        }

        private void UpdateHousePhotos()
        {
            if (view != HouseholdView.BigHouse)
                return;
            housePhotos.Tick();
            DrawHousePrint();
        }

        private void DrawHousePrint()
        {
            if (!housePrint.gameObject.activeSelf)
                return;
            // Below a toast while there is one.
            var toast = reminderHint.Pill != null && reminderHint.Pill.gameObject.activeSelf;
            housePrintDown = Mathf.MoveTowards(housePrintDown, toast ? TopHintHeight + 14 : 0, Time.unscaledDeltaTime * 420);
            var size = housePrintFace.Size;
            housePrint.anchoredPosition = new Vector2(-size.x / 2 - 8, -HeaderRow - HousePrintTop - housePrintDown - size.y / 2);
            housePrintFace.Root.localScale = Vector3.one * (housePrintCame < 0 ? 1 : Time.unscaledTime < housePrintCame ? 0.001f
                : 1 + 0.16f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((Time.unscaledTime - housePrintCame) / 0.3f)));
            if (Time.unscaledTime > housePrintCame + 1)
                housePrintCame = -1;
        }

        // The names on a print from left to right; past what two lines hold, the first two and how many more.
        private static string PhotoNames(FamilyPhoto photo, Func<string, bool> fits)
        {
            var order = new List<(float X, string Name)>();
            for (var i = 0; i < photo.Pets.Count; i++)
            {
                var pet = photo.Pets[i];
                order.Add((PhotoPlan.OnPrint(i, photo.Pets.Count, pet.Look.Breed, pet.Look.Species, pet.Stage).Foot.x, pet.Name));
            }

            order.Sort((a, b) => a.X.CompareTo(b.X));
            var last = order.Count - 1;
            if (last == 0)
                return order[0].Name;
            var all = order[0].Name;
            for (var i = 1; i < last; i++)
                all += ", " + order[i].Name;
            all += " and " + order[last].Name;
            return last < 3 || fits(all) ? all : $"{order[0].Name}, {order[1].Name} and {order.Count - 2} friends";
        }

        // A square photo on its paper, with the names and the day under it when it is large.
        private sealed class FamilyPrint
        {
            private const float WordsTop = 12 * PxUnits, NameLine = 23 * PxUnits, DayLine = 20 * PxUnits, Foot = 14 * PxUnits;

            private readonly NurseryPreview game;
            private readonly float side;
            private readonly float pad;
            private readonly Image paper;
            private readonly Image backdrop;
            private readonly RectTransform picture;
            private readonly Text names;
            private readonly Text day;
            private readonly GameObject stars;
            private readonly GameObject hearts;
            private readonly List<(Image Shadow, Image Body)> places = new List<(Image, Image)>();

            // Turned and moved about its middle.
            public RectTransform Root { get; }
            public Vector2 Size { get; private set; }

            public FamilyPrint(NurseryPreview game, string objectName, Transform parent, float side, bool words)
            {
                this.game = game;
                this.side = side;
                pad = Mathf.Max(side * 0.045f, 7);
                var middle = new Vector2(0.5f, 0.5f);
                Root = Box(objectName, parent, middle, middle, Vector2.zero, Vector2.zero);
                paper = Surface(Box("Paper", Root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), Color.white);
                SoftShapes.Radius(paper, words ? Px(14) : Px(6));
                Sticker(paper, words ? 3 : 2.5f, words ? 5 : 3);
                picture = Box("Picture", paper.transform, Vector2.up, Vector2.up, new Vector2(pad, -pad - side), new Vector2(pad + side, -pad));
                backdrop = Surface(picture, Color.white);
                var window = PhotoPlan.Backdrop;
                backdrop.gameObject.AddComponent<PictureShape>().Slide(words ? Px(6) : Px(3), new Rect(window.x / HousePlan.Width,
                    1 - window.yMax / HousePlan.Height, window.width / HousePlan.Width, window.height / HousePlan.Height));
                for (var i = 0; i < FamilyPhoto.Most; i++)
                    places.Add((Part("Shadow"), Part("Pet")));
                if (words)
                {
                    names = Label(objectName + " Names", paper.transform, "", 32, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one,
                        Vector2.zero, FontStyle.Bold);
                    SetRole(names, TextRole.Strong);
                    names.lineSpacing = 0.9f;
                    day = Label(objectName + " Day", paper.transform, "", 28, Secondary, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one,
                        Vector2.zero);
                }

                // Three stars over a golden one's edge, three hearts over one of best friends.
                stars = Three("Gold", "Star");
                hearts = Three("Best Friends", "Heart");
                Fit(NameLine);

                GameObject Three(string rowName, string art)
                {
                    var row = Box(rowName, paper.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, Vector2.zero);
                    var size = side * 0.13f;
                    for (var i = -1; i <= 1; i++)
                        ArtAt(rowName + " " + art, row, art, middle, new Vector2(i * size * 1.05f, i == 0 ? size * 0.16f : 0), i == 0 ? size * 1.25f : size);
                    return row.gameObject;
                }
            }

            private Image Part(string objectName)
            {
                var image = Surface(Box(objectName, picture, Vector2.up, Vector2.up, Vector2.zero, Vector2.zero), Color.white);
                image.gameObject.SetActive(false);
                return image;
            }

            private void Fit(float lines, float spare = 0)
            {
                var high = side + 2 * pad;
                if (names != null)
                {
                    var top = side + pad + WordsTop;
                    PlaceFromTop(names.rectTransform, 0, 1, top, top + lines, pad + spare, pad + spare);
                    PlaceFromTop(day.rectTransform, 0, 1, top + lines, top + lines + DayLine, pad, pad);
                    high = top + lines + DayLine + Foot;
                }
                else
                {
                    high += pad;
                }

                Size = Root.sizeDelta = new Vector2(side + 2 * pad, high);
            }

            public void Show(FamilyPhoto photo)
            {
                backdrop.sprite = PackedPictures.Load("House/Room");
                backdrop.enabled = backdrop.sprite != null;
                paper.color = photo.BestFriends ? BestPaper : photo.IsGolden ? Honey : Color.white;
                stars.SetActive(photo.IsGolden);
                hearts.SetActive(photo.BestFriends);
                if (names != null)
                {
                    names.text = PhotoNames(photo, all =>
                    {
                        names.text = all;
                        return Measure(names, side).y <= 2.9f * names.fontSize;
                    });
                    day.text = game.household.TripClock(photo.At).ToString("d MMMM yyyy", CultureInfo.InvariantCulture);
                    if (photo.BestFriends)
                    {
                        var (one, other) = (photo.Pets[0].Look, photo.Pets[1].Look);
                        day.text = Housemates.TeamName(one.Breed, one.Species, other.Breed, other.Species) + "  ·  " + day.text;
                    }

                    day.color = photo.IsGolden || photo.BestFriends ? Ink : Secondary;
                    // (two lines about as long as each other, never one name alone on the second)
                    var spare = (side - Balance(names, side)) / 2;
                    Fit(Mathf.Max(NameLine, Measure(names, side - 2 * spare).y), spare);
                }

                // From the back to the front.
                var count = photo.Pets.Count;
                var order = new List<(int Index, Vector2 Foot, float Tall)>();
                for (var i = 0; i < count; i++)
                {
                    var pet = photo.Pets[i];
                    var (foot, tall) = PhotoPlan.OnPrint(i, count, pet.Look.Breed, pet.Look.Species, pet.Stage);
                    // One that lies asleep lies in front of those beside it.
                    if (pet.Face == PhotoFace.Asleep)
                        foot.y += 0.012f;
                    order.Add((i, foot, tall));
                }

                order.Sort((a, b) => a.Foot.y != b.Foot.y ? a.Foot.y.CompareTo(b.Foot.y) : a.Index.CompareTo(b.Index));
                for (var i = 0; i < places.Count; i++)
                {
                    var (shadow, body) = places[i];
                    var pet = i < count ? photo.Pets[order[i].Index] : null;
                    var portrait = pet == null ? null : game.petStage.PortraitFor(pet.Look, game.household.PetCatalog, pet.Stage, pet.Face);
                    shadow.gameObject.SetActive(portrait != null);
                    body.gameObject.SetActive(portrait != null);
                    if (portrait != null)
                        Stand(shadow, body, pet, portrait, order[i].Foot * new Vector2(side, -side), order[i].Tall * side);
                }
            }

            private void Stand(Image shadow, Image body, PhotoPet pet, Sprite portrait, Vector2 foot, float tall)
            {
                var box = game.petStage.PortraitBox(portrait).Box;
                // One that lies asleep is drawn to the scale of its own sitting portrait.
                var (sits, sitBox) = (portrait, box);
                if (pet.Face == PhotoFace.Asleep &&
                    game.petStage.PortraitFor(pet.Look, game.household.PetCatalog, pet.Stage) is Sprite awake && awake != null)
                    (sits, sitBox) = (awake, game.petStage.PortraitBox(awake).Box);
                var unit = tall / Mathf.Max(1, sits.rect.height * sitBox.height);
                var turned = PhotoPlan.FacesLeft(new Vector2(HousePlan.Centre + foot.x - side / 2, 0)) is bool left &&
                    left != PhotoPlan.DrawnLeft(pet.Look.Species);
                // Every sleeper is drawn with its head on the left: that comes to the outside, where nobody hides its face.
                if (pet.Face == PhotoFace.Asleep)
                    turned = foot.x > side / 2 + 1;
                // Nobody sticks out of the picture.
                var wide = portrait.rect.width * box.width * unit;
                var reach = Mathf.Min(wide / 2 + side * 0.015f, side / 2);
                foot.x = Mathf.Clamp(foot.x, reach, side - reach);
                body.sprite = portrait;
                body.rectTransform.pivot = new Vector2(box.center.x, box.yMin);
                body.rectTransform.sizeDelta = portrait.rect.size * unit;
                body.rectTransform.anchoredPosition = foot;
                body.rectTransform.localScale = new Vector3(turned ? -1 : 1, 1, 1);
                shadow.sprite = PackedPictures.Load("House/Shadow");
                shadow.color = new Color(1, 1, 1, 0.5f);
                shadow.rectTransform.sizeDelta = new Vector2(Mathf.Min(wide * 1.3f, 2 * Mathf.Min(foot.x, side - foot.x)), wide * 0.33f);
                shadow.rectTransform.anchoredPosition = foot;
            }
        }

        private static readonly Color BestPaper = Hex(0xFFC2CE);

        // A print in front of the darkened room: a new one, to keep or to take again, one of best friends, or the kept ones to
        // leaf through.
        private sealed class HousePhotoView
        {
            // How long a kept print takes to its place under the stars.
            public const float Flight = 0.45f;

            private const float Side = 306 * PxUnits;
            private const float TitleHigh = 44 * PxUnits, NoteHigh = 34 * PxUnits, ButtonHigh = 58 * PxUnits, Gap = 14 * PxUnits;
            private const float Half = 167 * PxUnits;
            private static readonly Color GoldSky = Hex(0xFFEDBC), GoldRay = Hex(0xFFE09A), BestSky = Hex(0xFFE3E6), BestRay = Hex(0xFFD0D8);

            private readonly NurseryPreview game;
            private readonly RectTransform root;
            private readonly Image dark;
            private readonly Image flash;
            private readonly RectTransform rays;
            private readonly Image rayColour;
            private readonly RectTransform column;
            private readonly Text title;
            private readonly FamilyPrint print;
            private readonly RectTransform note;
            private readonly Text noteText;
            private readonly RectTransform choice;
            private readonly RectTransform leafing;
            private readonly Text page;
            private readonly Button again, keep, newer, older, close;

            private IReadOnlyList<FamilyPhoto> kept;
            private int shown;
            private float shownAt;
            private float turn;
            // There is confetti to throw once the flash is over.
            private bool cheers;
            private float flownAt = -1;
            private Vector3 flewFrom, flewTo;
            private float flewScale, landsAt;

            public bool Shown => root.gameObject.activeSelf && flownAt < 0;
            public FamilyPhoto Photo { get; private set; }

            public HousePhotoView(NurseryPreview game, Transform layer)
            {
                this.game = game;
                root = Box("Family Photo", layer, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                dark = Surface(Box("Photo Dark", root, Vector2.zero, Vector2.one, new Vector2(-1200, -800), new Vector2(1200, 800)), WithAlpha(Ink, 0.68f));
                dark.raycastTarget = true;
                var middle = new Vector2(0.5f, 0.5f);
                column = Box("Column", root, middle, middle, Vector2.zero, Vector2.zero);
                rays = Box("Gold Rays", column, middle, middle, Vector2.zero, Vector2.zero);
                rayColour = Surface(rays, GoldRay);
                rays.gameObject.AddComponent<SunRays>();
                title = Label("Family Photo Title", column, "", 58, Paper, TextAnchor.MiddleCenter, middle, middle, Vector2.zero, FontStyle.Bold);
                SetRole(title, TextRole.Heading);
                FitText(title, 34, 58);
                print = new FamilyPrint(game, "Family Print", column, Side, true);

                note = Box("Family Photo Note", column, middle, middle, Vector2.zero, Vector2.zero);
                var pill = Surface(note, Paper);
                SoftShapes.Pill(pill);
                Edge(pill, 3);
                ArtAt("Note Star", note, "Star", new Vector2(0, 0.5f), new Vector2(Px(20), 0), Px(22));
                noteText = Label("Note Text", note, "", 28, Ink, TextAnchor.MiddleLeft, new Vector2(Px(36), 0), Vector2.one, Vector2.zero, FontStyle.Bold);
                SetRole(noteText, TextRole.Strong);
                noteText.horizontalOverflow = HorizontalWrapMode.Overflow;

                choice = Box("Photo Choice", column, middle, middle, new Vector2(-Half, 0), new Vector2(Half, ButtonHigh));
                again = ActionButton("Take it again", choice, 0, 0.5f, 0, ButtonHigh, game.RetakeHousePhoto, Paper, Ink);
                again.GetComponentInChildren<Text>().text = "Again";
                keep = ActionButton("Keep the photo", choice, 0.5f, 1, 0, ButtonHigh, () =>
                {
                    if (Photo.BestFriends)
                        game.HangBestPhoto();
                    else
                        game.KeepHousePhoto();
                }, Fern, Ink);
                foreach (var button in new[] { again, keep })
                {
                    button.GetComponentInChildren<Text>().fontSize = 38;
                    var rect = (RectTransform)button.transform;
                    rect.offsetMin += new Vector2(button == keep ? Px(4) : 0, 0);
                    rect.offsetMax -= new Vector2(button == keep ? 0 : Px(4), 0);
                }

                leafing = Box("Photo Leafing", column, middle, middle, new Vector2(-Half, 0), new Vector2(Half, ButtonHigh));
                newer = IconButton("Newer photo", leafing, "Back", () => Turn(-1), Paper);
                older = IconButton("Older photo", leafing, "Back", () => Turn(1), Paper);
                older.transform.GetChild(older.transform.childCount - 1).localScale = new Vector3(-1, 1, 1);
                Place((RectTransform)newer.transform, new Vector2(0, 0.5f), Vector2.zero, Vector2.one * StarChip.Size);
                Place((RectTransform)older.transform, new Vector2(1, 0.5f), Vector2.zero, Vector2.one * StarChip.Size);
                page = Label("Photo Page", leafing, "", 32, Paper, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                SetRole(page, TextRole.Strong);

                close = IconButton("Close photo", root, "Close", () => game.CloseHousePhoto(), Paper);
                Place((RectTransform)close.transform, new Vector2(0.5f, 1), Vector2.zero, Vector2.one * StarChip.Size);
                ((RectTransform)close.transform).anchoredPosition = new Vector2((StackWidth - StarChip.Size) / 2, -PageHead.Top);
                flash = Surface(Box("Photo Flash", root, Vector2.zero, Vector2.one, new Vector2(-1200, -800), new Vector2(1200, 800)), Color.clear);
                root.gameObject.SetActive(false);
                SettleText(root);
            }

            // The print of the moment, after the flash.
            public void ShowNew(FamilyPhoto photo)
            {
                kept = null;
                Open(photo);
                var spoiler = photo.Spoiler;
                title.text = photo.IsGolden ? "A golden photo!" : spoiler == null ? photo.Pets.Count == 1 ? "What a star!" : "Everyone smiled!"
                    : spoiler.Face == PhotoFace.Asleep ? spoiler.Name + " fell asleep!" : "Oops, " + spoiler.Name + " blinked!";
                noteText.text = photo.Pets.Count < FamilyPhoto.Most ? "Six friends make a golden photo" : "So close to gold!";
                note.gameObject.SetActive(!photo.IsGolden);
                flash.color = Color.white;
                cheers = photo.IsGolden;
                if (cheers)
                    Sfx("levelup", 0.7f);

                keep.Select();
                Tick();
            }

            // Two became best friends. Their print is kept already.
            public void ShowBest(FamilyPhoto photo)
            {
                kept = null;
                Open(photo);
                title.text = "Best friends!";
                note.gameObject.SetActive(false);
                flash.color = Color.white;
                cheers = true;
                Sfx("levelup", 0.7f);
                keep.Select();
                Tick();
            }

            public void Leaf(IReadOnlyList<FamilyPhoto> photos, int index)
            {
                kept = photos;
                shown = index;
                cheers = false;
                Open(photos[index]);
                flash.color = Color.clear;
                title.text = "Family photos";
                note.gameObject.SetActive(false);
                close.Select();
                Page(0);
            }

            private void Open(FamilyPhoto photo)
            {
                Photo = photo;
                flownAt = -1;
                turn = 0;
                shownAt = Time.unscaledTime;
                root.gameObject.SetActive(true);
                root.SetAsLastSibling();
                game.header.SetActive(false);
                print.Show(photo);
                Gild();
                choice.gameObject.SetActive(kept == null);
                again.gameObject.SetActive(!photo.BestFriends);
                keep.GetComponentInChildren<Text>().text = photo.BestFriends ? "Hooray!" : "Keep";
                ((RectTransform)keep.transform).anchorMin = new Vector2(photo.BestFriends ? 0.2f : 0.5f, 0);
                ((RectTransform)keep.transform).anchorMax = new Vector2(photo.BestFriends ? 0.8f : 1, 0);
                leafing.gameObject.SetActive(kept != null && kept.Count > 1);
                title.gameObject.SetActive(true);
                close.gameObject.SetActive(true);
            }

            private void Turn(int by)
            {
                var to = Mathf.Clamp(shown + by, 0, kept.Count - 1);
                if (to == shown)
                    return;
                shown = to;
                Photo = kept[to];
                // Only so many portraits are kept: those in the room and on the hanging print are asked for again before new ones.
                game.RefreshBigHouse();
                print.Show(Photo);
                Gild();
                Page(by);
            }

            // Behind a golden one the sun comes up, and a pink one for best friends.
            private void Gild()
            {
                var bright = Photo.IsGolden || Photo.BestFriends;
                rays.gameObject.SetActive(bright);
                rayColour.color = Photo.BestFriends ? BestRay : GoldRay;
                title.color = page.color = bright ? Ink : Paper;
            }

            private Color Ground => Photo.BestFriends ? BestSky : Photo.IsGolden ? GoldSky : WithAlpha(Ink, 0.68f);

            private void Page(int by)
            {
                turn = by;
                if (by != 0)
                    shownAt = Time.unscaledTime;
                page.text = $"{shown + 1} of {kept.Count}";
                newer.interactable = shown > 0;
                older.interactable = shown < kept.Count - 1;
                Tick();
            }

            public void Hide()
            {
                if (Shown && game.view == HouseholdView.BigHouse)
                    game.header.SetActive(true);
                flownAt = -1;
                root.gameObject.SetActive(false);
            }

            // Down to its place under the stars; `wide`: the side of the picture there.
            public void FlyTo(RectTransform place, float wide)
            {
                flownAt = Time.unscaledTime;
                flewFrom = print.Root.position;
                flewTo = place.position;
                flewScale = print.Root.localScale.x;
                landsAt = wide / Mathf.Max(0.0001f, column.lossyScale.x * Side);
                game.header.SetActive(true);
                note.gameObject.SetActive(false);
                rays.gameObject.SetActive(false);
                choice.gameObject.SetActive(false);
                title.gameObject.SetActive(false);
                close.gameObject.SetActive(false);
            }

            public void Tick()
            {
                if (!root.gameObject.activeSelf)
                    return;
                var now = Time.unscaledTime;
                if (flownAt >= 0)
                {
                    var way = Mathf.Clamp01((now - flownAt) / Flight);
                    var gone = way * way * (3 - 2 * way);
                    print.Root.position = Vector3.Lerp(flewFrom, flewTo, gone);
                    print.Root.localScale = Vector3.one * Mathf.Lerp(flewScale, landsAt, gone);
                    print.Root.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(Lean, 3, gone));
                    dark.color = WithAlpha(Ground, Ground.a * (1 - gone));
                    if (way >= 1)
                        Hide();
                    return;
                }

                dark.color = Ground;
                if (cheers && now - shownAt > 0.35f)
                {
                    cheers = false;
                    game.ThrowConfetti();
                }

                // The heading, the print, what it is worth and the buttons, in the middle of the screen.
                var noted = note.gameObject.activeSelf;
                var foot = kept == null || kept.Count > 1;
                // (the middle star or heart stands over the print's edge)
                var tip = Photo.IsGolden || Photo.BestFriends ? 20 : 0;
                var tall = TitleHigh + tip + Gap + print.Size.y + (noted ? Gap + NoteHigh : 0) + (foot ? Gap + ButtonHigh : 0);
                var room = root.rect.height - Px(24);
                // (the cross keeps its corner: past it the heading goes beside it)
                var scale = Mathf.Clamp(Mathf.Min(room / tall, (root.rect.width - Px(24)) / print.Size.x), 0.3f, 1);
                column.localScale = Vector3.one * scale;
                column.anchoredPosition = Vector2.zero;
                var top = tall / 2;
                var clear = root.rect.height / 2 - top * scale > PageHead.Bottom;
                var wide = clear ? StackWidth / 2 : (StackWidth / 2 - StarChip.Size - Px(10)) / scale;
                title.rectTransform.offsetMin = new Vector2(-Mathf.Min(wide, StackWidth / 2), top - TitleHigh);
                title.rectTransform.offsetMax = new Vector2(Mathf.Min(wide, StackWidth / 2), top);
                top -= TitleHigh + tip + Gap;
                var age = now - shownAt;
                Vector2 off;
                if (turn == 0)
                {
                    // Out of the camera, from below, a little too far and back.
                    var k = Mathf.Clamp01((age - (kept == null ? 0.12f : 0)) / 0.45f) - 1;
                    var land = 1 + 2.2f * k * k * k + 1.2f * k * k;
                    off = new Vector2(0, Mathf.LerpUnclamped(-Px(150), 0, land));
                    print.Root.localRotation = Quaternion.Euler(0, 0, Mathf.LerpUnclamped(7, Lean, land));
                    print.Root.localScale = Vector3.one * Mathf.LerpUnclamped(0.8f, 1, land);
                }
                else
                {
                    var k = 1 - Mathf.Clamp01(age / 0.22f);
                    off = new Vector2(turn * Px(60) * k * k, 0);
                    print.Root.localRotation = Quaternion.Euler(0, 0, Lean - turn * 4 * k * k);
                    print.Root.localScale = Vector3.one;
                }

                print.Root.anchoredPosition = new Vector2(0, top - print.Size.y / 2) + off;
                rays.anchoredPosition = new Vector2(0, top - print.Size.y / 2);
                // Past every corner of the screen, the notch's side included.
                rays.sizeDelta = Vector2.one * (2 * (root.rect.size.magnitude * 0.6f + 200) / scale);
                rays.localRotation = Quaternion.Euler(0, 0, now * 5 % 360);
                top -= print.Size.y;
                if (noted)
                {
                    top -= Gap;
                    var half = (Px(36) + TextWidth(noteText) + Px(18)) / 2;
                    note.offsetMin = new Vector2(-half, top - NoteHigh);
                    note.offsetMax = new Vector2(half, top);
                    note.localScale = Vector3.one * Spring((age - 0.45f) / 0.3f);
                    top -= NoteHigh;
                }

                top -= Gap;
                foreach (var row in new[] { choice, leafing })
                {
                    row.offsetMin = new Vector2(-Half, top - ButtonHigh);
                    row.offsetMax = new Vector2(Half, top);
                }

                if (kept == null)
                {
                    var white = 1 - Mathf.Clamp01((age - 0.06f) / 0.4f);
                    flash.color = new Color(1, 1, 1, white * white);
                }

                flash.enabled = flash.color.a > 0;
            }

            // How a print lies.
            private const float Lean = -2;
        }
    }
}
