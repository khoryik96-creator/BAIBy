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
    // pick how to say hello; the tile it wants next is yellow, the right one brings it closer with hearts, and a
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
                    // Not yet: it stays awake and looks unsure. The yellow tile already shows what it wants.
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
            petAdoption.Introduce($"{meeting.Name} is {Rescue.Describe(meeting.Personality).ToLowerInvariant()} and ready to come home. " +
                "Keep the name or choose your own.");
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

        // The rescue's sheet. Choosing: the three pets as cards (picture, name, personality). Meeting: three hearts for its
        // trust, five ways to say hello (the one it wants next in yellow), and Take home once it chooses you.
        private sealed class RescuePanel
        {
            public const float Height = 488;
            private const float CardsTop = 124;
            private const float CardHeight = 262;
            private const float ApproachTop = 206;
            private const float ApproachHeight = 164;
            private static readonly Approach[] Approaches =
                { Approach.SitQuietly, Approach.OfferHand, Approach.Treat, Approach.Stroke, Approach.Toy };

            private readonly RectTransform content;
            private readonly Text heading;
            private readonly Text line;
            private readonly Button[] candidates = new Button[Rescue.Candidates];
            private readonly Image[] candidatePictures = new Image[Rescue.Candidates];
            private readonly Text[] candidateNames = new Text[Rescue.Candidates];
            private readonly Image[] candidateMoodArts = new Image[Rescue.Candidates];
            private readonly Text[] candidateMoods = new Text[Rescue.Candidates];
            private readonly Button breedYourself;
            private readonly Button[] approaches = new Button[5];
            private readonly RectTransform hearts;
            private readonly Image[] heartArts = new Image[Rescue.Steps];
            private readonly Button takeHome;
            private readonly Text takeHomeLabel;

            // The end button's words for a volunteer visit (null while adopting).
            public string Done { get; set; }

            public GameObject Root { get; }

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
                this.content = content;
                Root = content.parent.gameObject;
                heading = SheetTitle("Rescue Heading", content, "", "Rescue back", back).Title;
                line = SheetNote("Rescue Line", content, 76, 114);

                // Choosing: three pet cards side by side.
                for (var i = 0; i < candidates.Length; i++)
                {
                    var index = i;
                    var button = ActionButton("Rescue pet " + i, content, 0, 1, 0, 0, () => meet(index), Paper, Ink);
                    var card = (RectTransform)button.transform;
                    PlaceFromTop(card, i / 3f, (i + 1) / 3f, CardsTop, CardsTop + CardHeight, i == 0 ? 3 : 8, i == 2 ? 3 : 8);
                    SoftShapes.Radius(button.image, Px(20));
                    var stage = Box("Picture Ground", card, Vector2.zero, Vector2.one, new Vector2(10, 98), new Vector2(-10, -10));
                    var ground = Surface(stage, Peach);
                    SoftShapes.Radius(ground, Px(14));
                    candidatePictures[i] = Surface(Box("Picture", stage, Vector2.zero, Vector2.one, new Vector2(4, 2), new Vector2(-4, -4)),
                        Color.white);
                    candidatePictures[i].preserveAspect = true;
                    candidateNames[i] = button.GetComponentInChildren<Text>();
                    candidateNames[i].rectTransform.anchorMax = new Vector2(1, 0);
                    candidateNames[i].rectTransform.offsetMin = new Vector2(8, 50);
                    candidateNames[i].rectTransform.offsetMax = new Vector2(-8, 96);
                    FitText(candidateNames[i], 24, 36);
                    candidateMoodArts[i] = ArtAt("Mood Art", card, "Heart", new Vector2(0, 0), new Vector2(36, 30), 38);
                    candidateMoods[i] = Label("Mood", card, "", 25, Secondary, TextAnchor.MiddleLeft, new Vector2(62, 10),
                        new Vector2(1, 0), new Vector2(-8, 52), FontStyle.Bold);
                    FitText(candidateMoods[i], 20, 25);
                    candidates[i] = button;
                }

                breedYourself = ActionButton("Rescue choose breed", content, 0, 1, 0, 0, chooseBreed, Paper, Ink);
                breedYourself.GetComponentInChildren<Text>().text = "Choose a breed myself";
                FitText(breedYourself.GetComponentInChildren<Text>(), 22, 28);
                PlaceFromTop((RectTransform)breedYourself.transform, 0, 1, CardsTop + CardHeight + 24, Height, 3, 3);

                // Meeting: the trust hearts, then the five ways to say hello.
                hearts = Box("Rescue Trust", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(hearts, 0, 1, 118, 194);
                for (var i = 0; i < heartArts.Length; i++)
                    heartArts[i] = ArtAt("Heart " + i, hearts, "HeartEmpty", new Vector2(0.5f, 0.5f),
                        new Vector2((i - (heartArts.Length - 1) / 2f) * 84, 0), 72);

                for (var i = 0; i < Approaches.Length; i++)
                {
                    var kind = Approaches[i];
                    approaches[i] = CareTile("Approach " + kind, content, ApproachName(kind), ApproachArt(kind), () => approach(kind));
                    PlaceFromTop((RectTransform)approaches[i].transform, i / 5f, (i + 1) / 5f, ApproachTop, ApproachTop + ApproachHeight,
                        i == 0 ? 3 : 6, i == 4 ? 3 : 6);
                    approaches[i].GetComponent<TileFace>().Fit(116, ApproachHeight);
                }

                this.takeHome = ActionButton("Rescue take home", content, 0, 1, 0, 0, takeHome, Fern, Ink);
                takeHomeLabel = this.takeHome.GetComponentInChildren<Text>();
                FitText(takeHomeLabel, 26, 36);
                PlaceFromTop((RectTransform)this.takeHome.transform, 0, 1, ApproachTop + 4, ApproachTop + 98, 3, 3);
                SetSheetHeight(content, Height);
                Root.SetActive(false);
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

            public static string ApproachArt(Approach approach)
            {
                switch (approach)
                {
                    case Approach.SitQuietly: return "Rug";
                    case Approach.OfferHand: return "Hands";
                    case Approach.Treat: return "KibbleBowl";
                    case Approach.Stroke: return "PettingHand";
                    default: return "Ball";
                }
            }

            private static string PersonalityArt(Personality personality)
            {
                switch (personality)
                {
                    case Personality.Shy: return "Heart";
                    case Personality.Playful: return "Ball";
                    case Personality.Calm: return "Moon";
                    default: return "Star";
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
                    SetArt(candidateMoodArts[i], PersonalityArt(pet.Personality));
                    candidateMoods[i].text = Rescue.Describe(pet.Personality);
                }

                breedYourself.gameObject.SetActive(true);
                foreach (var button in approaches)
                    button.gameObject.SetActive(false);
                hearts.gameObject.SetActive(false);
                takeHome.gameObject.SetActive(false);
                SetSheetHeight(content, Height);
            }

            public void ShowMeet(RescueCandidate pet, string breed, MeetState state, string text)
            {
                heading.text = $"Meet {pet.Name}";
                line.text = text;
                foreach (var button in candidates)
                    button.gameObject.SetActive(false);
                breedYourself.gameObject.SetActive(false);
                var next = state.Chosen ? (Approach?)null : Rescue.PathFor(state.Personality)[state.Step];
                for (var i = 0; i < approaches.Length; i++)
                {
                    var button = approaches[i];
                    button.gameObject.SetActive(!state.Chosen);
                    button.interactable = !state.Chosen;
                    button.GetComponent<TileFace>().SetAsked(Approaches[i] == next);
                }

                hearts.gameObject.SetActive(true);
                var filled = state.Chosen ? Rescue.Steps : state.Step;
                for (var i = 0; i < heartArts.Length; i++)
                    SetArt(heartArts[i], i < filled ? "Heart" : "HeartEmpty");
                takeHome.gameObject.SetActive(state.Chosen);
                takeHomeLabel.text = Done ?? $"Take {pet.Name} home";
                SetSheetHeight(content, ApproachTop + (state.Chosen ? 102 : ApproachHeight + 8));
                if (state.Chosen)
                    takeHome.Select();
            }

            public void FocusFirst() => candidates[0].Select();

            // The way chosen stays yellow until its gesture is done.
            public void Highlight(Approach armed)
            {
                for (var i = 0; i < approaches.Length; i++)
                    approaches[i].GetComponent<TileFace>().SetAsked(Approaches[i] == armed);
            }

            // The guide line while a gesture is in progress.
            public void SetLine(string text) => line.text = text;
        }
    }
}
