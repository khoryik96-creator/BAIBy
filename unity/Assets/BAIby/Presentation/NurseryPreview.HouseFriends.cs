using System;
using System.Collections.Generic;
using BAIby.Application;
using BAIby.Character;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Friends in the Big House (Housemates). Friends opens a sheet with everyone's face: pick one and its hearts with each of
    // the others show, pick another and the two have a playdate in the room (HouseStage.Playdate). Dinner, play and nap time
    // bring two closer as well. Three hearts make best friends: their photo comes out by itself, on pink paper, and they are
    // seen together from then on. Friendship is for show; it brings no stars and no care.
    public sealed partial class NurseryPreview
    {
        private Button houseFriendsTile;
        private FriendSheet friendSheet;
        // Who is picked, or -1.
        private int pickedFriend = -1;
        // New hearts to tell once the room is quiet, best friends with their photo.
        private readonly Queue<(FriendStep Step, string First, string Second, FamilyPhoto Photo)> friendNews =
            new Queue<(FriendStep, string, string, FamilyPhoto)>();

        // A playtest flag on a Web preview URL (?friends=fast): friendships do not wait for tomorrow.
        private static bool QuickFriends
        {
            get
            {
#if UNITY_WEBGL || UNITY_EDITOR || DEVELOPMENT_BUILD
                var url = UnityEngine.Application.absoluteURL ?? string.Empty;
                var at = url.IndexOf("friends=fast", StringComparison.Ordinal);
                return at > 0 && (url[at - 1] == '?' || url[at - 1] == '&');
#else
                return false;
#endif
            }
        }

        private void BuildHouseFriends() => friendSheet = new FriendSheet(this);

        // The sheet is open, so a tap on a pet in the room picks it.
        private bool PickingFriends => friendSheet != null && friendSheet.Root.activeSelf;

        private bool IsPicked(int slot) => pickedFriend == slot && PickingFriends;

        private void OpenHouseFriends()
        {
            var pets = household.HousePets;
            if (house.Posing || pets.Count == 0)
                return;
            if (pets.Count == 1)
            {
                ShowTopHint($"{pets[0].Name} would love a friend!", "Heart", 5, household.CanAdoptPet ? StartPetAdoption : (Action)null);
                return;
            }

            if (house.OnPlaydate || house.Now != null)
                house.Rest();
            // Between two there is nothing to pick.
            pickedFriend = pets.Count == 2 && household.PlaydatesLeft > 0 ? pets[0].Slot : -1;
            HideReminderHint();
            friendSheet.Root.SetActive(true);
            houseDock.gameObject.SetActive(false);
            friendSheet.Show();
            TellHouse();
        }

        // False when it is not open.
        private bool CloseHouseFriends()
        {
            if (!PickingFriends)
                return false;
            friendSheet.Root.SetActive(false);
            pickedFriend = -1;
            houseDock.gameObject.SetActive(view == HouseholdView.BigHouse);
            return true;
        }

        private void PickFriend(int slot)
        {
            var one = FindCompanion(slot);
            if (one?.PetState == null)
                return;
            if (pickedFriend == slot)
            {
                pickedFriend = -1;
                friendSheet.Show();
                return;
            }

            // The first one, or another look at who likes whom when the picked one has played.
            if (pickedFriend < 0 || FindCompanion(pickedFriend) == null || !household.CanPlaydate(pickedFriend) || NeedsRest(pickedFriend))
            {
                pickedFriend = slot;
                Sfx("pop", 0.5f);
                friendSheet.Show();
                return;
            }

            if (!household.CanPlaydate(slot))
                ShowTopHint($"{one.Name} has played today. Tomorrow again!", "Moon", 4);
            else if (NeedsRest(slot))
                ShowTopHint($"{one.Name} needs a rest first.", "Thermometer", 4);
            else
                StartPlaydate(pickedFriend, slot);
        }

        private bool NeedsRest(int slot) => FindCompanion(slot)?.PetState?.Care is CareRecord care && care.IsUnwell;

        private void StartPlaydate(int first, int second)
        {
            FriendStep step;
            try
            {
                step = household.Playdate(first, second);
            }
            catch (Exception error)
            {
                ReportFailure(error, "The playdate couldn't be saved. Please try again.");
                return;
            }

            CloseHouseFriends();
            HideReminderHint();
            NoteFriends(step);
            Sfx("giggle", 0.9f);
            house.Playdate(step, () => RefreshBigHouse());
            RefreshBigHouse();
        }

        // Those who joined in at a call: whether that brought two of them closer.
        private FriendStep ShareInHouse(HouseTime time, IReadOnlyList<int> joined)
        {
            try
            {
                var step = household.ShareInHouse(time, joined);
                NoteFriends(step);
                return step;
            }
            catch (Exception error)
            {
                // Their care is saved; they come closer another time.
                Debug.LogWarning("The friendship couldn't be saved: " + error.Message);
                return null;
            }
        }

        // A new heart is told later. The photo of best friends is kept at once, so leaving early loses nothing.
        private void NoteFriends(FriendStep step)
        {
            if (step == null || !step.NewHeart || !(FindCompanion(step.First) is HouseholdCompanion one) ||
                !(FindCompanion(step.Second) is HouseholdCompanion other))
                return;
            FamilyPhoto photo = null;
            if (step.BecameBest)
            {
                photo = BestFriendsPhoto(one, other);
                friendNews.Enqueue((step, one.Name, other.Name, photo));
                try
                {
                    household.KeepFamilyPhoto(photo);
                }
                catch (Exception error)
                {
                    Debug.LogWarning("The photo of best friends couldn't be saved: " + error.Message);
                }

                return;
            }

            friendNews.Enqueue((step, one.Name, other.Name, null));
        }

        private FamilyPhoto BestFriendsPhoto(HouseholdCompanion one, HouseholdCompanion other)
        {
            var two = new[] { one, other };
            var pets = new List<PhotoPet>();
            var looks = new List<(PetBreed, Species, PetStage)>();
            foreach (var pet in two)
                looks.Add((pet.PetState.Appearance.Breed, pet.PetState.Species, pet.PetState.Stage));
            foreach (var i in PhotoPlan.LineUp(looks, juiceRandom))
                pets.Add(new PhotoPet(two[i].Name, ShownPet(two[i].PetState.Appearance), two[i].PetState.Stage,
                    pets.Count == 0 && !NeedsRest(two[i].Slot) ? PhotoFace.Wow : PhotoFace.Smile));
            return new FamilyPhoto(household.Now.UtcTicks, pets, true);
        }

        // Its photo has not been shown yet, so it does not hang under the stars either.
        private bool IsNews(FamilyPhoto photo)
        {
            foreach (var news in friendNews)
                if (news.Photo != null && news.Photo.At == photo.At && photo.BestFriends)
                    return true;
            return false;
        }

        // Once the hearts have shown and what is being told has been read: before the rest of the day's news.
        private void TellFriendNews()
        {
            if (friendNews.Count == 0 || view != HouseholdView.BigHouse || AtHousePhoto || PickingFriends || house.Bonding ||
                house.OnPlaydate || house.Now != null && !house.AllAsleep || Time.unscaledTime < houseNewsAt)
                return;
            var (step, first, second, photo) = friendNews.Dequeue();
            if (photo != null)
            {
                HideReminderHint();
                housePhotos.ShowBest(photo);
                return;
            }

            ShowTopHint(step.Hearts == 1 ? $"{first} and {second} are friends now!" : $"{first} and {second} are good friends now!", "Heart", 4);
            houseNewsAt = Time.unscaledTime + 4.2f;
        }

        private void HangBestPhoto()
        {
            Sfx("chime", 0.8f);
            FlyHousePhoto();
        }

        private void ShowFriendsBadge()
        {
            var pets = household.HousePets;
            if (pets.Count < 2)
            {
                Badge(houseFriendsTile, null, Paper);
                return;
            }

            var now = household.Now;
            Badge(houseFriendsTile, ActionClock.Photos(household.PlaydatesLeft, now), now);
        }

        // Everyone's face in one row, over the lower part of the room.
        private sealed class FriendSheet
        {
            private const float TitleHigh = 66, Face = 92, PickedFace = 104, NameHigh = 34, HeartSize = 27;

            private sealed class Place
            {
                public Button Button;
                public CanvasGroup Group;
                public RectTransform Rect;
                public FaceDisc Disc;
                public Text Name;
                public RectTransform Hearts;
                public readonly Image[] Fills = new Image[Housemates.MostHearts];
                public Image Mark;
                public Image MarkArt;
                public int Slot;
            }

            private readonly NurseryPreview game;
            private readonly RectTransform row;
            private readonly Text title;
            private readonly List<Place> places = new List<Place>();

            public GameObject Root { get; }

            public FriendSheet(NurseryPreview game)
            {
                this.game = game;
                var tray = game.Tray("Friends Sheet", false, TitleHigh + 18 + PickedFace + 6 + NameHigh);
                Root = tray.parent.gameObject;
                title = Label("Friends Title", tray, "", 40, Ink, TextAnchor.MiddleLeft, Vector2.up, Vector2.one, Vector2.zero, FontStyle.Bold);
                title.rectTransform.anchorMin = Vector2.up;
                title.rectTransform.offsetMin = new Vector2(4, -TitleHigh);
                title.rectTransform.offsetMax = new Vector2(-TitleHigh - 16, 0);
                SetRole(title, TextRole.Heading);
                var close = IconButton("Close friends", tray, "Close", () =>
                {
                    game.CloseHouseFriends();
                    game.TellHouse();
                }, Paper);
                Place((RectTransform)close.transform, Vector2.one, new Vector2(8, 10), Vector2.one * 82);
                row = Box("Friends Row", tray, Vector2.zero, Vector2.right, Vector2.zero, new Vector2(0, PickedFace + 6 + NameHigh));
                for (var i = 0; i < BigHouse.Places; i++)
                    places.Add(Build(i));
                Root.SetActive(false);
            }

            private Place Build(int index)
            {
                var place = new Place { Rect = Box("Friend " + (index + 1), row, Vector2.zero, Vector2.up, Vector2.zero, Vector2.zero) };
                var touch = Surface(place.Rect, Color.clear);
                touch.raycastTarget = true;
                place.Group = place.Rect.gameObject.AddComponent<CanvasGroup>();
                place.Rect.gameObject.AddComponent<PressBounce>();
                place.Button = place.Rect.gameObject.AddComponent<Button>();
                place.Button.targetGraphic = touch;
                place.Button.transition = Selectable.Transition.None;
                place.Button.onClick.AddListener(Clicked);
                place.Button.onClick.AddListener(() => game.PickFriend(place.Slot));
                var top = new Vector2(0.5f, 1);
                place.Disc = new FaceDisc("Friend Face", place.Rect, top, new Vector2(0, -PickedFace / 2), Face, Butter);
                place.Name = Label("Friend Name", place.Rect, "", 26, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.right, Vector2.zero, FontStyle.Bold);
                place.Name.rectTransform.offsetMax = new Vector2(0, NameHigh);
                place.Name.horizontalOverflow = HorizontalWrapMode.Overflow;
                SetRole(place.Name, TextRole.Strong);
                place.Hearts = Box("Friend Hearts", place.Rect, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero);
                place.Hearts.anchoredPosition = new Vector2(0, NameHigh / 2);
                for (var i = 0; i < place.Fills.Length; i++)
                    place.Fills[i] = HeartAt(place.Hearts, i, new Vector2((i - 1) * (HeartSize + 1), 0), HeartSize);
                place.Mark = Surface(Box("Friend Mark", place.Rect, top, top, new Vector2(Face / 2 - 34, -PickedFace + 2), new Vector2(Face / 2 + 6, -PickedFace + 42)),
                    Paper);
                SoftShapes.Disc(place.Mark);
                Edge(place.Mark, 2.5f);
                place.MarkArt = ArtAt("Mark Art", place.Mark.transform, "Moon", new Vector2(0.5f, 0.5f), Vector2.zero, 27);
                return place;
            }

            // Everyone's face, and what there is to know about the picked one.
            public void Show()
            {
                var pets = game.household.HousePets;
                var mates = game.household.Housemates;
                var picked = game.pickedFriend < 0 ? null : game.FindCompanion(game.pickedFriend);
                var waits = picked != null && (!game.household.CanPlaydate(picked.Slot) || game.NeedsRest(picked.Slot));
                var ready = 0;
                foreach (var pet in pets)
                    if (game.household.CanPlaydate(pet.Slot) && !game.NeedsRest(pet.Slot))
                        ready++;
                title.text = picked == null ? ready > 1 ? "Who plays together?"
                        : game.household.PlaydatesLeft > 0 ? "Friends need a rest first" : "All played out for today!"
                    : game.NeedsRest(picked.Slot) ? picked.Name + " needs a rest" : waits ? picked.Name + " has played today" : picked.Name + " and who?";
                title.fontSize = 40;
                Shorten(title, 28, row.rect.width - TitleHigh - 20);

                var step = row.rect.width / Mathf.Max(4, pets.Count);
                for (var i = 0; i < places.Count; i++)
                {
                    var place = places[i];
                    place.Rect.gameObject.SetActive(i < pets.Count);
                    if (i >= pets.Count)
                        continue;
                    var pet = pets[i];
                    var isPicked = picked != null && pet.Slot == picked.Slot;
                    place.Slot = pet.Slot;
                    place.Button.name = "Pick " + pet.Name;
                    var middle = row.rect.width / 2 + (i - (pets.Count - 1) / 2f) * step;
                    place.Rect.offsetMin = new Vector2(middle - step / 2, 0);
                    place.Rect.offsetMax = new Vector2(middle + step / 2, 0);
                    place.Disc.ShowPet(game.PictureOf(game.CompanionPortrait(pet)));
                    place.Disc.Ground.color = isPicked ? Fern : picked != null && mates.AreBest(picked.Slot, pet.Slot) ? Berry : Butter;
                    place.Disc.Ground.transform.localScale = Vector3.one * (isPicked ? PickedFace / Face : 1);
                    var hearts = picked != null && !isPicked;
                    place.Name.gameObject.SetActive(!hearts);
                    place.Hearts.gameObject.SetActive(hearts);
                    if (hearts)
                    {
                        var close = (float)mates.Closeness(picked.Slot, pet.Slot);
                        for (var h = 0; h < place.Fills.Length; h++)
                            place.Fills[h].fillAmount = HeartFill(close - h);
                    }
                    else
                    {
                        place.Name.text = pet.Name;
                        place.Name.fontSize = 26;
                        Shorten(place.Name, 24, step - 6);
                    }

                    // One that has played, or is not well, is quieter, and says why.
                    var unwell = game.NeedsRest(pet.Slot);
                    var played = !game.household.CanPlaydate(pet.Slot);
                    place.Mark.gameObject.SetActive(unwell || played);
                    if (unwell || played)
                        SetArt(place.MarkArt, unwell ? "Thermometer" : "Moon");
                }
            }
        }
    }
}
