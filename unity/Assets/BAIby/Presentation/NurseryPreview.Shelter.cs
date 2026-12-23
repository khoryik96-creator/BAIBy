using System;
using System.Collections.Generic;
using BAIby.Character;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // The rescue center (docs/ui-and-progression-plan.md, long-term goals): the Journey's Rescue tab. Volunteer at Little Paws
    // once a day: a meet-and-greet with the pet staying there (the same little game as an adoption). After three visits it
    // finds a family and its photo goes on the wall. The tab shows the pet staying now in its room with three hearts and a
    // Visit button, then the pets helped and the title held, then the photos.
    public sealed partial class NurseryPreview
    {
        private ShelterPage shelterPage;
        // A volunteer visit is under way in the rescue view (its end button records the visit instead of adopting).
        private bool volunteering;

        // The pet staying at the rescue now: the same one until it finds a family.
        private RescueCandidate ShelterGuest()
        {
            var helped = household.Shelter.Helped;
            var species = Shelter.GuestSpecies(helped);
            var adoptable = new List<BreedDefinition>();
            foreach (var breed in household.PetCatalog.BreedsOf(species))
            {
                if (household.CanAdoptBreed(breed.Breed))
                    adoptable.Add(breed);
            }

            // A visit adopts nothing, so with no breed of this species open yet any breed on offer can stay at the rescue
            // (otherwise the rescue would stay empty for good).
            if (adoptable.Count == 0)
                foreach (var breed in household.PetCatalog.BreedsOf(species))
                    if (breed.AvailableNow)
                        adoptable.Add(breed);

            // Never a name one of the household's own companions has.
            var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var companion in household.Companions)
                taken.Add(companion.Name ?? string.Empty);
            var guests = Rescue.CandidatesFor(species, adoptable, Shelter.GuestSeed(helped));
            foreach (var guest in guests)
                if (!taken.Contains(guest.Name))
                    return guest;
            for (var extra = 1; extra < 8; extra++)
                foreach (var guest in Rescue.CandidatesFor(species, adoptable, Shelter.GuestSeed(helped) + extra * 104729L))
                    if (!taken.Contains(guest.Name))
                        return guest;
            return guests.Count > 0 ? guests[0] : null;
        }

        private void ShowShelter()
        {
            if (shelterPage == null || household == null)
                return;
            var guest = ShelterGuest();
            Sprite Photo(PetBreed breed, PetCoat coat) =>
                petStage.PortraitFor(new PetAppearance(breed, coat, null, PetAccessory.None, Outfit.Sage), household.PetCatalog, PetStage.Young);
            shelterPage.Show(household.Shelter, guest, household.CanVisitShelter, guest == null ? null : BreedLabel(guest.Breed), Photo);
        }

        private void StartShelterVisit()
        {
            var guest = ShelterGuest();
            if (guest == null || !household.CanVisitShelter)
                return;
            volunteering = true;
            meeting = guest;
            meetState = new MeetState(guest.Personality);
            view = HouseholdView.Rescue;
            ApplyHouseholdView();
            NameScreen("Little Paws Rescue");
            DisarmGesture();
            // Little Paws, not the pet's own room: no helper machines or home things around the guest.
            petStage.SetHelpers(false, false, false, false, 0, 0);
            petStage.SetHomeProps(0);
            PreviewCandidate(guest, false);
            petStage.SetTrust(0);
            petStage.SetMood(guest.Personality == Personality.Shy ? -0.5f : 0);
            petStage.PlayArrival();
            var visit = household.Shelter.Visits + 1;
            rescue.Done = "Say goodbye for today";
            rescue.ShowMeet(guest, BreedLabel(guest.Breed), meetState,
                visit == 1 ? $"Say hello to {guest.Name}!" : $"{guest.Name} remembers you! Visit {visit} of {Shelter.VisitsToHome}");
        }

        // The visit's end: counted, and on the third a family takes the pet home.
        private void FinishShelterVisit()
        {
            var guest = meeting;
            volunteering = false;
            meeting = null;
            meetState = null;
            string news;
            var (hearts, art) = (0, "Heart");
            try
            {
                var (result, earned, stars) = household.VisitShelter(new ShelterPhoto(guest.Breed, guest.Coat, guest.Name));
                if (result == VisitResult.FoundFamily)
                {
                    hearts = 10;
                    Sfx("levelup", 0.8f);
                    news = earned != null
                        ? $"{guest.Name} found a family! You're a {earned}: +{stars} stars."
                        : $"{guest.Name} found a family! Their photo is on the wall.";
                }
                else
                {
                    (hearts, art) = (4, "Paw");
                    news = $"{guest.Name} loved your visit. See you tomorrow!";
                }
            }
            catch (Exception error)
            {
                // Said on the rescue page, which opens next.
                Debug.LogException(error);
                news = "That visit couldn't be saved. Please try again.";
            }

            view = HouseholdView.Badges;
            ShowJourney(4);
            RestoreRoomAfterVisit();
            // On the page: what floats over a screen goes when the screen does.
            if (hearts > 0)
                FloatHearts(hearts, art);
            journeyPanel.Feedback.text = news;
            ShowProgressNews();
            UpdateStarPill();
        }

        // Back from a visit: nothing counted, back to the rescue page.
        private void LeaveShelterVisit()
        {
            volunteering = false;
            meeting = null;
            meetState = null;
            view = HouseholdView.Badges;
            ShowJourney(4);
            RestoreRoomAfterVisit();
        }

        // Back from Little Paws: the household's own pet behind the Journey gets its machines and home things again.
        private void RestoreRoomAfterVisit() => UpdateHelperMachines(household?.Active?.PetState);

        private sealed class ShelterPage
        {
            private const float GuestHeight = 528;
            private const float RoomBottom = 178;
            private const float HelpedTop = GuestHeight + 40;
            private const float HelpedHeight = 150;
            private const float WallTop = HelpedTop + HelpedHeight + 28;
            private const int Photos = 6;
            private const float PhotoHeight = 262;

            private readonly Text helped;
            private readonly Text titleLine;
            private readonly Image titleFill;
            private readonly Image guestPicture;
            private readonly Text guestName;
            private readonly Text guestBreed;
            private readonly Image[] hearts = new Image[Shelter.VisitsToHome];
            private readonly Button visit;
            private readonly Text visitLabel;
            private readonly Image[] photos = new Image[Photos];
            private readonly Text[] photoNames = new Text[Photos];
            private readonly GameObject[] frames = new GameObject[Photos];
            private readonly GameObject emptyWall;

            // How tall the tab is with the photos on the wall.
            public float Height { get; private set; } = WallTop + 240;

            public ShelterPage(RectTransform root, Action startVisit)
            {
                // The pet staying now, at home in Little Paws.
                var guest = Box("Guest", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(guest, 0, 1, 8, 8 + GuestHeight);
                var card = Card(guest, Paper, Px(26), 5);
                var rim = Px(3) - 0.6f;
                var room = Box("Little Paws Room", card.transform, Vector2.zero, Vector2.one, new Vector2(rim, RoomBottom - Px(26)),
                    new Vector2(-rim, -rim));
                var picture = Surface(room, Color.white);
                picture.sprite = PackedPictures.Room(NurseryTheme.Peach);
                picture.gameObject.AddComponent<PictureShape>().Set(Px(26) - rim, new Vector2(0.5f, 0.3f));
                // The card's paper covers the picture's lower round corners, so the room ends in a straight line.
                Surface(Box("Little Paws Paper", card.transform, Vector2.zero, Vector2.right, new Vector2(rim + 2, RoomBottom - Px(26) - 2),
                    new Vector2(-rim - 2, RoomBottom)), Paper);
                Surface(Box("Little Paws Line", card.transform, Vector2.zero, Vector2.right, new Vector2(rim, RoomBottom - 3),
                    new Vector2(-rim, RoomBottom + 3)), Ink);
                guestPicture = Surface(Box("Guest Portrait", card.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero),
                    Color.white);
                guestName = Label("Guest Name", card.transform, "", 43, Ink, TextAnchor.LowerLeft, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                FitText(guestName, 28, 43);
                guestBreed = Label("Guest line", card.transform, "", 26, Secondary, TextAnchor.UpperLeft, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(guestBreed, 21, 26);
                for (var i = 0; i < hearts.Length; i++)
                    hearts[i] = ArtAt("Visit " + (i + 1), card.transform, "HeartEmpty", Vector2.zero, new Vector2(58 + i * 62, 48), 58);

                visit = ActionButton("Shelter visit", card.transform, 0, 1, 0, 0, startVisit, Fern, Ink);
                var rect = (RectTransform)visit.transform;
                rect.anchorMin = new Vector2(0.55f, 0);
                rect.anchorMax = new Vector2(1, 0);
                rect.offsetMin = new Vector2(0, 46);
                rect.offsetMax = new Vector2(-24, 140);
                visitLabel = visit.GetComponentInChildren<Text>();
                FitText(visitLabel, 24, 34);

                // Pets helped, with the title held and how far the next one is.
                var score = Box("Helped", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(score, 0, 1, HelpedTop, HelpedTop + HelpedHeight);
                SoftShapes.Radius(Surface(score, Butter), Px(22));
                ArtAt("Helped Art", score, "Medal", new Vector2(0, 0.5f), new Vector2(74, 0), 104);
                helped = Label("Count", score, "", 37, Ink, TextAnchor.LowerLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(helped, 26, 37);
                PlaceFromTop(helped.rectTransform, 0, 1, 12, 60, 144, 24);
                titleLine = Label("Title", score, "", 26, Secondary, TextAnchor.UpperLeft, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(titleLine, 21, 26);
                PlaceFromTop(titleLine.rectTransform, 0, 1, 60, 98, 144, 24);
                var track = Box("Track", score, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(track, 0, 1, 104, 128, 142, 28);
                titleFill = Bar("Fill", track, Honey);

                // The photo wall: the newest six, pinned up a little askew.
                for (var i = 0; i < Photos; i++)
                {
                    var column = i % 3;
                    var top = WallTop + i / 3 * (PhotoHeight + 26);
                    var frame = Box("Photo " + i, root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    PlaceFromTop(frame, column / 3f, (column + 1) / 3f, top, top + PhotoHeight, column == 0 ? 6 : 12, column == 2 ? 6 : 12);
                    frame.localRotation = Quaternion.Euler(0, 0, new[] { -2f, 1.5f, -1.2f, 1.8f, -1.6f, 2f }[i]);
                    var paper = Surface(frame, Paper);
                    SoftShapes.Radius(paper, Px(8));
                    Edge(paper, 2.5f);
                    var ground = Surface(Box("Picture", frame, Vector2.zero, Vector2.one, new Vector2(16, 60), new Vector2(-16, -16)), Sky);
                    SoftShapes.Radius(ground, Px(4));
                    photos[i] = Surface(Box("Pet", ground.transform, Vector2.zero, Vector2.one, new Vector2(6, 4), new Vector2(-6, -4)), Color.white);
                    photos[i].preserveAspect = true;
                    photoNames[i] = Label("Name", frame, "", 28, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero,
                        FontStyle.Bold);
                    photoNames[i].rectTransform.anchorMax = Vector2.right;
                    photoNames[i].rectTransform.offsetMin = new Vector2(8, 8);
                    photoNames[i].rectTransform.offsetMax = new Vector2(-8, 58);
                    FitText(photoNames[i], 20, 28);
                    frames[i] = frame.gameObject;
                }

                var none = Box("Empty wall", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(none, 0, 1, WallTop, WallTop + 190);
                SoftShapes.Dashed(Surface(none, Hex(0xC9AD8C)), Px(22));
                ArtAt("Empty wall Art", none, "Camera", new Vector2(0, 0.5f), new Vector2(92, 0), 104).color = new Color(1, 1, 1, 0.5f);
                var words = Label("Empty wall Text", none, "The pets you help find a family will smile at you from here.", 27, Secondary,
                    TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero);
                words.rectTransform.offsetMin = new Vector2(170, 12);
                words.rectTransform.offsetMax = new Vector2(-30, -12);
                emptyWall = none.gameObject;
            }

            public void Show(ShelterRecord record, RescueCandidate guest, bool canVisit, string breed, Func<PetBreed, PetCoat, Sprite> photo)
            {
                var left = Shelter.VisitsToHome - record.Visits;
                guestName.text = guest == null ? "No one is staying" : guest.Name;
                guestBreed.text = guest == null ? "Look in again tomorrow." : left == 1 ? $"{breed} · 1 more visit" : $"{breed} · {left} visits to go";
                PlaceFromTop(guestName.rectTransform, 0, 0.55f, GuestHeight - RoomBottom + 8, GuestHeight - RoomBottom + 60, 30, 8);
                PlaceFromTop(guestBreed.rectTransform, 0, 0.55f, GuestHeight - RoomBottom + 60, GuestHeight - RoomBottom + 98, 30, 8);
                var sprite = guest == null ? null : photo(guest.Breed, guest.Coat);
                guestPicture.enabled = sprite != null;
                if (sprite != null)
                {
                    guestPicture.sprite = sprite;
                    var size = sprite.rect.size;
                    var rect = guestPicture.rectTransform;
                    rect.pivot = new Vector2(0.5f, 0);
                    rect.sizeDelta = size * Mathf.Min(290 / size.x, (GuestHeight - RoomBottom - 24) / size.y);
                    rect.anchoredPosition = new Vector2(0, RoomBottom + 10);
                }

                for (var i = 0; i < hearts.Length; i++)
                {
                    SetArt(hearts[i], i < record.Visits ? "Heart" : "HeartEmpty");
                    hearts[i].gameObject.SetActive(guest != null);
                }

                visit.gameObject.SetActive(guest != null);
                visit.interactable = canVisit;
                visit.image.color = canVisit ? Fern : Mist;
                visitLabel.color = canVisit ? Ink : Secondary;
                visitLabel.text = canVisit ? "Visit today" : "Back tomorrow";

                helped.text = record.Helped == 0 ? "Help your first pet" : record.Helped == 1 ? "1 pet helped" : $"{record.Helped} pets helped";
                var now = Shelter.TitleNow(record);
                var next = Shelter.NextTitle(record);
                titleLine.text = next.HasValue
                    ? $"{next.Value.Helped - record.Helped} more to be a {next.Value.Name}"
                    : $"You hold every title: {now}";
                var from = 0;
                foreach (var title in Shelter.Titles)
                    if (title.Helped <= record.Helped)
                        from = title.Helped;
                SetBar(titleFill, next.HasValue ? (record.Helped - from) / (float)Math.Max(1, next.Value.Helped - from) : 1);

                for (var i = 0; i < Photos; i++)
                {
                    var has = i < record.Wall.Count;
                    frames[i].SetActive(has);
                    if (!has)
                        continue;
                    var shot = record.Wall[i];
                    photos[i].sprite = photo(shot.Breed, shot.Coat);
                    photos[i].enabled = photos[i].sprite != null;
                    photoNames[i].text = shot.Name;
                }

                emptyWall.SetActive(record.Wall.Count == 0);
                var rows = Mathf.Max(1, (Math.Min(record.Wall.Count, Photos) + 2) / 3);
                Height = record.Wall.Count == 0 ? WallTop + 206 : WallTop + rows * (PhotoHeight + 26);
            }
        }
    }
}
