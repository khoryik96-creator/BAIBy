using System;
using System.Collections.Generic;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // The rescue center (docs/ui-and-progression-plan.md, long-term goals): the Journey's Rescue page. Volunteer at
    // Little Paws once a day: a meet-and-greet with the pet staying there (the same little game as an adoption). After
    // three visits it finds a family and its photo goes on the wall. The page shows the pets helped and the title held,
    // the pet staying now with three visit dots and a Visit button, and the newest photos.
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
            journeyPanel.Root.SetActive(false);
            volunteering = true;
            meeting = guest;
            meetState = new MeetState(guest.Personality);
            missesThisStep = 0;
            view = HouseholdView.Rescue;
            ApplyHouseholdView();
            title.text = "Little Paws Rescue";
            age.text = string.Empty;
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
                visit == 1 ? $"Robin: {guest.Name} is new here and a little unsure. Say hello gently."
                    : $"Robin: {guest.Name} remembers you! Visit {visit} of {Shelter.VisitsToHome}.");
        }

        // The visit's end: counted, and on the third a family takes the pet home.
        private void FinishShelterVisit()
        {
            var guest = meeting;
            volunteering = false;
            meeting = null;
            meetState = null;
            string news;
            try
            {
                var (result, earned, stars) = household.VisitShelter(new ShelterPhoto(guest.Breed, guest.Coat, guest.Name));
                if (result == VisitResult.FoundFamily)
                {
                    FloatHearts(10, "Heart");
                    Sfx("levelup", 0.8f);
                    news = earned != null
                        ? $"{guest.Name} found a family! You're a {earned}: +{stars} stars."
                        : $"{guest.Name} found a family! Their photo is on the wall.";
                }
                else
                {
                    FloatHearts(4, "Paw");
                    news = $"{guest.Name} loved your visit. See you tomorrow!";
                }
            }
            catch (Exception error)
            {
                ReportFailure(error, "That visit couldn't be saved. Please try again.");
                news = string.Empty;
            }

            view = HouseholdView.Badges;
            ShowJourney(4);
            RestoreRoomAfterVisit();
            shelterPage.Feedback.text = news;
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
            private const float Top = 150;
            private const int Photos = 6;

            private readonly Text helped;
            private readonly Text titleLine;
            private readonly Text guestLine;
            private readonly Image[] visitDots = new Image[Shelter.VisitsToHome];
            private readonly Button visit;
            private readonly Text visitLabel;
            private readonly Image[] photos = new Image[Photos];
            private readonly Text[] photoNames = new Text[Photos];
            private readonly GameObject[] frames = new GameObject[Photos];
            private readonly Text emptyWall;

            public Text Feedback { get; }

            public ShelterPage(RectTransform root, Action startVisit)
            {
                // Pets helped, big, with the title held and the next one.
                var score = Box("Helped", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(score, 0, 1, Top, Top + 130, 3, 3);
                SoftShapes.Radius(Surface(score, Blush), Px(18));
                IconAt("Icon", score, "Paw", BlushInk, new Vector2(0, 0.5f), new Vector2(58, 0), 64);
                helped = Label("Count", score, "", 46, BlushInk, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                helped.rectTransform.anchorMin = new Vector2(0, 0.42f);
                helped.rectTransform.offsetMin = new Vector2(110, 0);
                helped.rectTransform.offsetMax = new Vector2(-16, -8);
                FitText(helped, 26, 46);
                titleLine = Label("Title", score, "", 22, BlushInk, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero);
                titleLine.rectTransform.anchorMax = new Vector2(1, 0.42f);
                titleLine.rectTransform.offsetMin = new Vector2(110, 12);
                titleLine.rectTransform.offsetMax = new Vector2(-16, 0);
                FitText(titleLine, 15, 22);

                // The pet staying now: its name, three visit dots and the Visit button.
                var guest = Box("Guest", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(guest, 0, 1, Top + 146, Top + 300, 3, 3);
                SoftShapes.Radius(Surface(guest, Mist), Px(18));
                guestLine = Label("Guest line", guest, "", 24, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                guestLine.rectTransform.anchorMin = new Vector2(0, 1);
                guestLine.rectTransform.offsetMin = new Vector2(20, -58);
                guestLine.rectTransform.offsetMax = new Vector2(-16, -10);
                FitText(guestLine, 16, 24);
                for (var i = 0; i < visitDots.Length; i++)
                {
                    var dot = Box("Visit " + (i + 1), guest, Vector2.zero, Vector2.zero, new Vector2(24 + i * 44, 26), new Vector2(56 + i * 44, 58));
                    visitDots[i] = Surface(dot, Divider);
                    SoftShapes.Disc(visitDots[i]);
                }

                visit = ActionButton("Shelter visit", guest, 0.45f, 1, 0, 0, startVisit, Fern, Color.white);
                var rect = (RectTransform)visit.transform;
                rect.anchorMin = new Vector2(0.45f, 0);
                rect.anchorMax = new Vector2(1, 0);
                rect.offsetMin = new Vector2(0, 16);
                rect.offsetMax = new Vector2(-14, 76);
                SoftShapes.Round(visit.image, 1f);
                visitLabel = visit.GetComponentInChildren<Text>();
                FitText(visitLabel, 15, 22);

                // The photo wall: the newest six, in two rows of three.
                for (var i = 0; i < Photos; i++)
                {
                    var column = i % 3;
                    var top = Top + 366 + i / 3 * 206;
                    var frame = Box("Photo " + i, root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    PlaceFromTop(frame, column / 3f, (column + 1) / 3f, top, top + 194, column == 0 ? 3 : 6, column == 2 ? 3 : 6);
                    SoftShapes.Radius(Surface(frame, Paper), Px(16));
                    SoftShapes.Lift(frame.gameObject);
                    var picture = Box("Picture", frame, Vector2.zero, Vector2.one, new Vector2(10, 46), new Vector2(-10, -10));
                    SoftShapes.Radius(Surface(picture, Sky), Px(12));
                    photos[i] = Surface(Box("Pet", picture, Vector2.zero, Vector2.one, new Vector2(6, 4), new Vector2(-6, -6)), Color.white);
                    photos[i].preserveAspect = true;
                    photoNames[i] = Label("Name", frame, "", 20, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                    photoNames[i].rectTransform.anchorMax = new Vector2(1, 0);
                    photoNames[i].rectTransform.offsetMin = new Vector2(6, 6);
                    photoNames[i].rectTransform.offsetMax = new Vector2(-6, 44);
                    FitText(photoNames[i], 14, 20);
                    frames[i] = frame.gameObject;
                }

                emptyWall = Label("Empty wall", root, "Pets you help find a family hang here.", 22, Secondary, TextAnchor.MiddleCenter,
                    Vector2.zero, Vector2.one, Vector2.zero);
                PlaceFromTop(emptyWall.rectTransform, 0, 1, Top + 370, Top + 440, 3, 3);
                FitText(emptyWall, 15, 22);
                Feedback = Label("Shelter feedback", root, "", 22, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero);
                PlaceFromTop(Feedback.rectTransform, 0, 1, Top + 306, Top + 356, 3, 3);
                FitText(Feedback, 15, 22);
            }

            public void Show(ShelterRecord record, RescueCandidate guest, bool canVisit, string breed, Func<PetBreed, PetCoat, Sprite> photo)
            {
                helped.text = record.Helped == 1 ? "1 pet helped" : $"{record.Helped} pets helped";
                var now = Shelter.TitleNow(record);
                var next = Shelter.NextTitle(record);
                titleLine.text = next.HasValue
                    ? (now != null ? now + " · " : "") + $"{next.Value.Name} at {next.Value.Helped}"
                    : now ?? string.Empty;

                guestLine.text = guest == null ? "No one is staying today" : $"{guest.Name} · {breed}";
                for (var i = 0; i < visitDots.Length; i++)
                    visitDots[i].color = i < record.Visits ? Fern : Divider;
                visit.gameObject.SetActive(guest != null);
                visit.interactable = canVisit;
                visit.image.color = canVisit ? Fern : Divider;
                visitLabel.color = canVisit ? Color.white : Secondary;
                visitLabel.text = canVisit && guest != null ? $"Visit {guest.Name}" : "Back tomorrow";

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

                emptyWall.gameObject.SetActive(record.Wall.Count == 0);
            }
        }
    }
}
