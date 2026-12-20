using System;
using System.Collections.Generic;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Little Paws Rescue (adoption story, Rescue): after choosing a species, Robin from the rescue introduces three pets
    // looking for a home, each shown by name, breed and personality. Meeting one is a small game at the pet's pace:
    // pick how to say hello; a green outline marks what it wants next, the right one brings it closer with hearts, and a
    // slip only makes it look unsure. Lines stay a few words long: the pet's face, the hearts and the hints show the rest.
    // Three steps and the pet chooses you; then it is named and welcomed home as before. "Choose a breed yourself"
    // opens the breed picker, so every breed, earned and premium, stays one tap away.
    public sealed partial class NurseryPreview
    {
        private RescuePanel rescue;
        private IReadOnlyList<RescueCandidate> rescueCandidates = Array.Empty<RescueCandidate>();
        private RescueCandidate meeting;
        // The rescue pet taken home and its personality, kept for its adoption (only while that breed is the draft).
        private (PetBreed Breed, Personality Personality)? rescuedPersonality;
        // A perfect first meeting with the pet being taken home: its bonus is paid when the adoption goes through, so
        // meeting the same pet again and again pays nothing.
        private bool rescuedPerfect;
        private MeetState meetState;

        private void BuildRescuePanel() =>
            rescue = new RescuePanel(Tray("Rescue Panel", false, RescuePanel.Height), RescueBack, MeetCandidate,
                () => { view = HouseholdView.PetAdoption; ShowPetAdoptionPage(1); }, ChooseApproach, TakeRescueHome);

        private void ShowRescue(Species species)
        {
            var adoptable = new List<BreedDefinition>();
            foreach (var breed in household.PetCatalog.BreedsOf(species))
            {
                // A Wish pet comes home from its reveal or the breed picker, in the coats it has unlocked, not from the rescue.
                if (household.CanAdoptBreed(breed.Breed) && !household.IsWishOnly(breed.Breed))
                    adoptable.Add(breed);
            }

            var seed = PetCareDays.DayNumber(household.Now) * 31L + household.Companions.Count * 7L + (int)species;
            var taken = new List<string>();
            foreach (var companion in household.Companions)
            {
                taken.Add(companion.Name);
                // A street cat renamed at adoption is still that cat: its own name counts as taken too.
                var petLook = companion.PetState?.Appearance;
                if (petLook != null && petLook.Breed == PetBreed.StreetCat && StreetCats.Name(petLook.Coat) is string own)
                    taken.Add(own);
            }
            rescueCandidates = Rescue.CandidatesFor(species, adoptable, seed, taken);
            if (rescueCandidates.Count == 0)
            {
                ShowPetAdoptionPage(1);
                return;
            }

            meeting = null;
            meetState = null;
            volunteering = false;
            rescue.Done = null;
            view = HouseholdView.Rescue;
            ApplyHouseholdView();
            title.text = "Little Paws Rescue";
            age.text = string.Empty;
            rescue.ShowList(SpeciesName(species), rescueCandidates, CandidatePortrait);
            PreviewCandidate(rescueCandidates[0], false);
            rescue.FocusFirst();
        }

        private string BreedLabel(PetBreed breed) => BreedName(breed);

        private Sprite CandidatePortrait(RescueCandidate pet) =>
            petStage.PortraitFor(new PetAppearance(pet.Breed, pet.Coat, null, PetAccessory.None, Outfit.Sage), household.PetCatalog,
                PetStage.Young);

        private void PreviewCandidate(RescueCandidate candidate, bool resting)
        {
            var look = new PetAppearance(candidate.Breed, candidate.Coat, null, PetAccessory.None, Outfit.Sage);
            petStage.ResetState();
            petStage.Show(look, household.PetCatalog, PetStage.Young, resting);
        }

        private void MeetCandidate(int index)
        {
            if (index < 0 || index >= rescueCandidates.Count)
                return;

            meeting = rescueCandidates[index];
            meetState = new MeetState(meeting.Personality);
            DisarmGesture();
            // Awake from the start: a shy pet keeps its distance and looks a little worried, but never naps.
            PreviewCandidate(meeting, false);
            petStage.SetTrust(0);
            petStage.SetMood(meeting.Personality == Personality.Shy ? -0.5f : 0);
            petStage.PlayArrival();
            rescue.ShowMeet(meeting, BreedLabel(meeting.Breed), meetState, $"Say hello to {meeting.Name}!");
        }

        private void TryApproach(Approach approach)
        {
            if (meeting == null || meetState == null || meetState.Chosen)
                return;

            var (next, outcome) = Rescue.Try(meetState, approach);
            meetState = next;
            string line;
            switch (outcome)
            {
                case MeetOutcome.Chosen:
                    PreviewCandidate(meeting, false);
                    petStage.SetTrust(2);
                    petStage.SetMood(1);
                    petStage.PlayReunion(3, 0.22f);
                    FloatHearts(6);
                    line = volunteering ? $"{meeting.Name} is so happy you came!"
                        : next.Perfect ? $"{meeting.Name} chooses you! Perfect!" : $"{meeting.Name} chooses you!";
                    break;
                case MeetOutcome.Closer:
                    PreviewCandidate(meeting, false);
                    petStage.SetTrust(Math.Min(2, next.Step));
                    petStage.SetMood(0.4f * next.Step);
                    petStage.PlayArrival();
                    FloatHearts(3);
                    // Shy and pleased: a blush and little hearts.
                    petStage.Feel(BAIby.Character.PetFeeling.Shy, 2.2f);
                    line = ApproachLine(meeting.Name, approach, true);
                    break;
                default:
                    // Not yet: it stays awake and looks unsure. The green outline already shows what it wants.
                    PreviewCandidate(meeting, false);
                    petStage.SetTrust(0);
                    petStage.SetMood(-0.8f);
                    // Not yet: a shy pet is startled, others just look unsure.
                    petStage.Feel(meeting.Personality == Personality.Shy ? BAIby.Character.PetFeeling.Scared
                        : BAIby.Character.PetFeeling.Unsure, 1.8f);
                    line = ApproachLine(meeting.Name, approach, false);
                    break;
            }

            rescue.ShowMeet(meeting, BreedLabel(meeting.Breed), meetState, line);
        }

        // A few words only: the pet's face and the hearts say the rest.
        private static string ApproachLine(string name, Approach approach, bool liked)
        {
            if (!liked)
                switch (approach)
                {
                    case Approach.SitQuietly: return "Not quiet time yet!";
                    case Approach.OfferHand: return "Not your hand yet!";
                    case Approach.Treat: return "No treat yet!";
                    case Approach.Stroke: return "No stroking yet!";
                    default: return "No toy yet!";
                }
            switch (approach)
            {
                case Approach.SitQuietly: return $"{name} creeps closer!";
                case Approach.OfferHand: return $"{name} sniffs your hand!";
                case Approach.Treat: return "Yum!";
                case Approach.Stroke: return $"{name} loves that!";
                default: return $"{name} pounces!";
            }
        }

        private void TakeRescueHome()
        {
            if (meeting == null || meetState == null || !meetState.Chosen)
                return;
            if (volunteering)
            {
                FinishShelterVisit();
                return;
            }

            draftSpecies = PetIds.SpeciesOf(meeting.Breed);
            draftBreed = meeting.Breed;
            draftCoat = meeting.Coat;
            rescuedPersonality = (meeting.Breed, meeting.Personality);
            rescuedPerfect = meetState.Perfect;
            petAdoption.NameField.text = meeting.Name;
            view = HouseholdView.PetAdoption;
            ShowPetAdoptionPage(2);
            petAdoption.Feedback.text = $"{meeting.Name} is {Rescue.Describe(meeting.Personality).ToLowerInvariant()} and ready to come home. " +
                "Keep the name or choose your own.";
        }

        private void RescueBack()
        {
            if (volunteering)
            {
                LeaveShelterVisit();
                return;
            }

            if (meeting != null)
            {
                meeting = null;
                meetState = null;
                rescue.ShowList(SpeciesName(draftSpecies), rescueCandidates, CandidatePortrait);
                PreviewCandidate(rescueCandidates[0], false);
                rescue.FocusFirst();
                return;
            }

            view = HouseholdView.PetAdoption;
            ShowPetAdoptionPage(0);
        }

        // The rescue's sheet, picture first. Choosing: the three pets as cards (portrait, name, a personality chip). Meeting:
        // three hearts for its trust, five round picture buttons for ways to say hello (a green glow on the one it wants
        // next), and Take home once it chooses you.
        private sealed class RescuePanel
        {
            public const float Height = 470;
            private static readonly Approach[] Approaches =
                { Approach.SitQuietly, Approach.OfferHand, Approach.Treat, Approach.Stroke, Approach.Toy };
            private static readonly Color HeartOff = Hex(0xEDE6F2);

            private readonly Text heading;
            private readonly Text line;
            private readonly Button[] candidates = new Button[Rescue.Candidates];
            private readonly Image[] candidatePictures = new Image[Rescue.Candidates];
            private readonly Text[] candidateNames = new Text[Rescue.Candidates];
            private readonly Image[] candidateChips = new Image[Rescue.Candidates];
            private readonly Image[] candidateIcons = new Image[Rescue.Candidates];
            private readonly Text[] candidateMoods = new Text[Rescue.Candidates];
            private readonly Button breedYourself;
            private readonly Button[] approaches = new Button[5];
            private readonly Image[] approachDiscs = new Image[5];
            private readonly RectTransform hearts;
            private readonly Image[] heartIcons = new Image[Rescue.Steps];
            private readonly Button takeHome;
            private readonly Text takeHomeLabel;

            // The end button's words for a volunteer visit (null while adopting).
            public string Done { get; set; }

            public GameObject Root { get; }
            public Button Back { get; }

            // The sheet's top edge in screen pixels (from the bottom): the room above it is where gestures start.
            public float TopScreenY
            {
                get
                {
                    var corners = new Vector3[4];
                    ((RectTransform)Root.transform).GetWorldCorners(corners);
                    return corners[1].y;
                }
            }

            public RescuePanel(RectTransform content, Action back, Action<int> meet, Action chooseBreed, Action<Approach> approach,
                Action takeHome)
            {
                Root = content.parent.gameObject;
                heading = Label("Rescue Heading", content, "", 38, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                FitText(heading, 26, 38);
                PlaceFromTop(heading.rectTransform, 0, 0.72f, 8, 66);
                Back = ActionButton("Rescue back", content, 0.73f, 1, 0, 0, back, Mist, Ink);
                Back.GetComponentInChildren<Text>().text = "Back";
                PlaceFromTop((RectTransform)Back.transform, 0.73f, 1, 12, 66, 3, 3);
                SoftShapes.Pill(Back.image);

                line = Label("Rescue Line", content, "", 26, Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                FitText(line, 18, 26);
                PlaceFromTop(line.rectTransform, 0, 1, 70, 116);

                // Choosing: three pet cards side by side.
                for (var i = 0; i < candidates.Length; i++)
                {
                    var index = i;
                    var left = i / (float)candidates.Length;
                    var right = (i + 1) / (float)candidates.Length;
                    var card = Box("Rescue pet " + i, content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    PlaceFromTop(card, left, right, 128, 384, i == 0 ? 2 : 8, i == candidates.Length - 1 ? 2 : 8);
                    var ground = Surface(card, Color.white);
                    ground.raycastTarget = true;
                    SoftShapes.Radius(ground, Px(24));
                    Chunky(card.gameObject, WithAlpha(ShadowInk, 0.14f), 8);
                    var button = card.gameObject.AddComponent<Button>();
                    button.targetGraphic = ground;
                    button.colors = Pressable();
                    button.onClick.AddListener(Clicked);
                    button.onClick.AddListener(() => meet(index));
                    card.gameObject.AddComponent<PressBounce>();
                    var stage = Box("Picture Ground", card, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    PlaceFromTop(stage, 0, 1, 10, 150, 10, 10);
                    SoftShapes.Radius(Surface(stage, Peach), Px(18));
                    candidatePictures[i] = Surface(Box("Picture", stage, Vector2.zero, Vector2.one, new Vector2(6, 2), new Vector2(-6, -6)),
                        Color.white);
                    candidatePictures[i].preserveAspect = true;
                    candidateNames[i] = Label("Name", card, "", 32, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero,
                        FontStyle.Bold);
                    FitText(candidateNames[i], 20, 32);
                    PlaceFromTop(candidateNames[i].rectTransform, 0, 1, 154, 196, 6, 6);
                    var chip = Box("Personality", card, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-84, -246), new Vector2(84, -204));
                    candidateChips[i] = Surface(chip, Lilac);
                    SoftShapes.Pill(candidateChips[i]);
                    candidateIcons[i] = IconAt("Icon", chip, "Heart", Ink, new Vector2(0, 0.5f), new Vector2(26, 0), 28);
                    candidateMoods[i] = Label("Mood", chip, "", 22, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero,
                        FontStyle.Bold);
                    FitText(candidateMoods[i], 15, 22);
                    candidateMoods[i].rectTransform.offsetMin = new Vector2(44, 0);
                    candidateMoods[i].rectTransform.offsetMax = new Vector2(-10, 0);
                    candidates[i] = button;
                }

                breedYourself = ActionButton("Rescue choose breed", content, 0, 1, 0, 0, chooseBreed, Color.clear, Fern);
                breedYourself.GetComponentInChildren<Text>().text = "Or choose a breed yourself";
                PlaceFromTop((RectTransform)breedYourself.transform, 0, 1, 396, 456, 3, 3);

                // Meeting: the trust hearts, then the five ways to say hello.
                hearts = Box("Rescue Trust", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(hearts, 0, 1, 118, 178);
                for (var i = 0; i < heartIcons.Length; i++)
                {
                    var x = (i - (heartIcons.Length - 1) / 2f) * 74;
                    heartIcons[i] = IconAt("Heart " + i, hearts, "Heart", HeartOff, new Vector2(0.5f, 0.5f), new Vector2(x, 0), 58);
                }

                for (var i = 0; i < Approaches.Length; i++)
                {
                    var kind = Approaches[i];
                    var button = CareTile("Approach " + kind, content, ApproachName(kind), ApproachIcon(kind), ApproachTint(kind),
                        () => approach(kind));
                    approaches[i] = button;
                    approachDiscs[i] = button.transform.Find("Badge").GetComponent<Image>();
                }

                this.takeHome = ActionButton("Rescue take home", content, 0, 1, 0, 0, takeHome, Coral, Color.white);
                takeHomeLabel = this.takeHome.GetComponentInChildren<Text>();
                SetRole(takeHomeLabel, TextRole.Heading);
                FitText(takeHomeLabel, 22, 34);
                PlaceFromTop((RectTransform)this.takeHome.transform, 0, 1, 362, 452, 3, 3);
                SoftShapes.Pill(this.takeHome.image);
                Chunky(this.takeHome.gameObject, CoralEdge, 9);
                this.takeHome.gameObject.AddComponent<PressBounce>();
                Root.SetActive(false);
            }

            // Lays the five hello buttons in one row once the sheet has its width.
            private void PlaceApproaches()
            {
                var row = new List<(Button, float)>();
                foreach (var button in approaches)
                    row.Add((button, 1f));
                PlaceTileRow(row, 0, row.Count, 14 + 0, 168, 8);
                foreach (var button in approaches)
                {
                    var rect = (RectTransform)button.transform;
                    // From the top of the sheet: under the hearts.
                    rect.anchorMin = new Vector2(rect.anchorMin.x, 1);
                    rect.anchorMax = new Vector2(rect.anchorMax.x, 1);
                    rect.offsetMin = new Vector2(rect.offsetMin.x, -372);
                    rect.offsetMax = new Vector2(rect.offsetMax.x, -196);
                }
            }

            private static string ApproachName(Approach approach)
            {
                switch (approach)
                {
                    case Approach.SitQuietly: return "Sit";
                    case Approach.OfferHand: return "Hand";
                    case Approach.Treat: return "Treat";
                    case Approach.Stroke: return "Stroke";
                    default: return "Toy";
                }
            }

            private static string ApproachIcon(Approach approach)
            {
                switch (approach)
                {
                    case Approach.SitQuietly: return "Soothe";
                    case Approach.OfferHand: return "Pet";
                    case Approach.Treat: return "Bowl";
                    case Approach.Stroke: return "Heart";
                    default: return "Play";
                }
            }

            private static Color ApproachTint(Approach approach)
            {
                switch (approach)
                {
                    case Approach.SitQuietly: return Lilac;
                    case Approach.OfferHand: return Peach;
                    case Approach.Treat: return Butter;
                    case Approach.Stroke: return Blush;
                    default: return Sky;
                }
            }

            private static string PersonalityIcon(Personality personality)
            {
                switch (personality)
                {
                    case Personality.Shy: return "Soothe";
                    case Personality.Playful: return "Play";
                    case Personality.Calm: return "Rest";
                    default: return "Explore";
                }
            }

            private static Color PersonalityTint(Personality personality)
            {
                switch (personality)
                {
                    case Personality.Shy: return Lilac;
                    case Personality.Playful: return Peach;
                    case Personality.Calm: return Sky;
                    default: return Butter;
                }
            }

            public void ShowList(string species, IReadOnlyList<RescueCandidate> pets, Func<RescueCandidate, Sprite> portrait)
            {
                heading.text = "Little Paws Rescue";
                line.text = "Who would you like to meet?";
                for (var i = 0; i < candidates.Length; i++)
                {
                    var has = i < pets.Count;
                    candidates[i].gameObject.SetActive(has);
                    if (!has)
                        continue;
                    var pet = pets[i];
                    candidatePictures[i].sprite = portrait(pet);
                    candidatePictures[i].enabled = candidatePictures[i].sprite != null;
                    candidateNames[i].text = pet.Name;
                    candidateChips[i].color = PersonalityTint(pet.Personality);
                    candidateIcons[i].sprite = Icon(PersonalityIcon(pet.Personality));
                    candidateIcons[i].color = TileInk(PersonalityTint(pet.Personality));
                    candidateMoods[i].text = Rescue.Describe(pet.Personality);
                    candidateMoods[i].color = TileInk(PersonalityTint(pet.Personality));
                }

                breedYourself.gameObject.SetActive(true);
                foreach (var button in approaches)
                    button.gameObject.SetActive(false);
                hearts.gameObject.SetActive(false);
                takeHome.gameObject.SetActive(false);
            }

            public void ShowMeet(RescueCandidate pet, string breed, MeetState state, string text)
            {
                heading.text = $"Meet {pet.Name}";
                line.text = text;
                foreach (var button in candidates)
                    button.gameObject.SetActive(false);
                breedYourself.gameObject.SetActive(false);
                PlaceApproaches();
                var next = state.Chosen ? (Approach?)null : Rescue.PathFor(state.Personality)[state.Step];
                for (var i = 0; i < approaches.Length; i++)
                {
                    var button = approaches[i];
                    approachDiscs[i].color = ApproachTint(Approaches[i]);
                    button.gameObject.SetActive(!state.Chosen);
                    button.interactable = !state.Chosen;
                    SetWantedRing(button, Approaches[i] == next);
                }

                hearts.gameObject.SetActive(true);
                var filled = state.Chosen ? Rescue.Steps : state.Step;
                for (var i = 0; i < heartIcons.Length; i++)
                    heartIcons[i].color = i < filled ? Coral : HeartOff;
                takeHome.gameObject.SetActive(state.Chosen);
                takeHomeLabel.text = Done ?? $"Take {pet.Name} home";
                if (state.Chosen)
                    takeHome.Select();
            }

            public void FocusFirst() => candidates[0].Select();

            // The armed approach shows in green until it is done.
            public void Highlight(Approach armed)
            {
                for (var i = 0; i < approaches.Length; i++)
                    approachDiscs[i].color = Approaches[i] == armed ? FernSoft : ApproachTint(Approaches[i]);
            }

            // The guide line while a gesture is in progress.
            public void SetLine(string text) => line.text = text;
        }
    }
}
