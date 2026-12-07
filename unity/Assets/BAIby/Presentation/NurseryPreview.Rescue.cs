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
    // looking for a home, each with a personality and a short story. Meeting one is a small game at the pet's pace:
    // pick how to say hello; the right one brings it closer, a slip makes it back off a little and Robin gives a tip.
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
        // Misses at the current step: after two, Robin names the approach that works and its button lights up.
        private int missesThisStep;

        private void BuildRescuePanel() =>
            rescue = new RescuePanel(Tray("Rescue Panel", false, RescuePanel.Height), RescueBack, MeetCandidate,
                () => { view = HouseholdView.PetAdoption; ShowPetAdoptionPage(1); }, ChooseApproach, TakeRescueHome);

        private void ShowRescue(Species species)
        {
            var adoptable = new List<BreedDefinition>();
            foreach (var breed in household.PetCatalog.BreedsOf(species))
            {
                if (household.CanAdoptBreed(breed.Breed))
                    adoptable.Add(breed);
            }

            var seed = PetCareDays.DayNumber(household.Now) * 31L + household.Companions.Count * 7L + (int)species;
            rescueCandidates = Rescue.CandidatesFor(species, adoptable, seed);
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
            rescue.ShowList(SpeciesName(species), rescueCandidates, BreedLabel);
            PreviewCandidate(rescueCandidates[0], false);
            rescue.FocusFirst();
        }

        private string BreedLabel(PetBreed breed) => BreedName(breed);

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
            missesThisStep = 0;
            DisarmGesture();
            // Awake from the start: a shy pet keeps its distance and looks a little worried, but never naps.
            PreviewCandidate(meeting, false);
            petStage.SetTrust(0);
            petStage.SetMood(meeting.Personality == Personality.Shy ? -0.5f : 0);
            petStage.PlayArrival();
            rescue.ShowMeet(meeting, BreedLabel(meeting.Breed), meetState,
                $"{meeting.Name} is a little unsure of you. How will you say hello?");
        }

        private void TryApproach(Approach approach)
        {
            if (meeting == null || meetState == null || meetState.Chosen)
                return;

            var (next, outcome) = Rescue.Try(meetState, approach);
            meetState = next;
            string line;
            Approach? suggest = null;
            switch (outcome)
            {
                case MeetOutcome.Chosen:
                    PreviewCandidate(meeting, false);
                    petStage.SetTrust(2);
                    petStage.SetMood(1);
                    petStage.PlayReunion(3, 0.22f);
                    line = volunteering
                        ? $"{meeting.Name} is so happy you came!"
                        : next.Perfect
                            ? $"{meeting.Name} chooses you! A perfect first meeting."
                            : $"{meeting.Name} chooses you!";
                    break;
                case MeetOutcome.Closer:
                    missesThisStep = 0;
                    PreviewCandidate(meeting, false);
                    petStage.SetTrust(Math.Min(2, next.Step));
                    petStage.SetMood(0.4f * next.Step);
                    petStage.PlayArrival();
                    line = ApproachLine(meeting.Name, approach, true);
                    break;
                default:
                    // Not yet: it stays awake and looks unsure, and each miss says what happened, so every try shows.
                    missesThisStep++;
                    PreviewCandidate(meeting, false);
                    petStage.SetTrust(0);
                    petStage.SetMood(-0.8f);
                    line = ApproachLine(meeting.Name, approach, false);
                    if (missesThisStep >= 2)
                    {
                        suggest = Rescue.PathFor(meeting.Personality)[next.Step];
                        line += $" Robin whispers: try \"{RescuePanel.ApproachName(suggest.Value)}\".";
                    }
                    else
                    {
                        line += " Robin whispers: " + Rescue.Hint(meeting.Personality);
                    }

                    break;
            }

            rescue.ShowMeet(meeting, BreedLabel(meeting.Breed), meetState, line);
            if (suggest.HasValue)
                rescue.Suggest(suggest.Value);
        }

        private static string ApproachLine(string name, Approach approach, bool liked)
        {
            if (!liked)
                switch (approach)
                {
                    case Approach.SitQuietly: return $"{name} peeks at you, then looks away. Not yet.";
                    case Approach.OfferHand: return $"{name} isn't ready to sniff your hand yet.";
                    case Approach.Treat: return $"{name} sniffs the treat but won't take it yet.";
                    case Approach.Stroke: return $"{name} ducks away from your hand. Not yet.";
                    default: return $"{name} isn't in the mood to play yet.";
                }
            switch (approach)
            {
                case Approach.SitQuietly: return $"You sit quietly. {name} creeps a little closer.";
                case Approach.OfferHand: return $"{name} sniffs your hand and leans in.";
                case Approach.Treat: return $"{name} takes the treat gently. Yum!";
                case Approach.Stroke: return $"A slow stroke. {name} closes their eyes happily.";
                default: return $"{name} pounces on the toy and looks back at you, delighted.";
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
                rescue.ShowList(SpeciesName(draftSpecies), rescueCandidates, BreedLabel);
                PreviewCandidate(rescueCandidates[0], false);
                rescue.FocusFirst();
                return;
            }

            view = HouseholdView.PetAdoption;
            ShowPetAdoptionPage(0);
        }

        private sealed class RescuePanel
        {
            public const float Height = 470;
            private static readonly Approach[] Approaches =
                { Approach.SitQuietly, Approach.OfferHand, Approach.Treat, Approach.Stroke, Approach.Toy };

            private readonly Text heading;
            private readonly Text line;
            private readonly Button[] candidates = new Button[Rescue.Candidates];
            private readonly Text[] candidateLabels = new Text[Rescue.Candidates];
            private readonly Button breedYourself;
            private readonly Button[] approaches = new Button[5];
            private readonly Text trust;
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
                heading = Label("Rescue Heading", content, "", 34, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                FitText(heading, 24, 34);
                PlaceFromTop(heading.rectTransform, 0, 0.72f, 10, 66);
                Back = ActionButton("Rescue back", content, 0.73f, 1, 0, 0, back, Mist, Ink);
                Back.GetComponentInChildren<Text>().text = "Back";
                PlaceFromTop((RectTransform)Back.transform, 0.73f, 1, 12, 66, 3, 3);
                SoftShapes.Round(Back.image, 1f);

                line = Label("Rescue Line", content, "", 22, Ink, TextAnchor.UpperLeft, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(line, 15, 22);
                PlaceFromTop(line.rectTransform, 0, 1, 72, 146);

                for (var i = 0; i < candidates.Length; i++)
                {
                    var index = i;
                    var top = 152 + i * 82;
                    var button = ActionButton("Rescue pet " + i, content, 0, 1, 0, 0, () => meet(index), Peach, Ink);
                    PlaceFromTop((RectTransform)button.transform, 0, 1, top, top + 76, 3, 3);
                    var label = button.GetComponentInChildren<Text>();
                    label.alignment = TextAnchor.MiddleLeft;
                    label.rectTransform.offsetMin = new Vector2(Px(14), label.rectTransform.offsetMin.y);
                    FitText(label, 15, 22);
                    SoftShapes.Radius(button.image, Px(18));
                    SoftShapes.Lift(button.gameObject);
                    candidates[i] = button;
                    candidateLabels[i] = label;
                }

                breedYourself = ActionButton("Rescue choose breed", content, 0, 1, 0, 0, chooseBreed, Color.clear, Fern);
                breedYourself.GetComponentInChildren<Text>().text = "Or choose a breed yourself";
                PlaceFromTop((RectTransform)breedYourself.transform, 0, 1, 400, 460, 3, 3);

                for (var i = 0; i < Approaches.Length; i++)
                {
                    var kind = Approaches[i];
                    float left = i < 3 ? i / 3f : (i - 3) / 2f, right = i < 3 ? (i + 1) / 3f : (i - 2) / 2f;
                    float top = i < 3 ? 210 : 290;
                    var button = ActionButton("Approach " + kind, content, left, right, 0, 0, () => approach(kind), Mist, Ink);
                    button.GetComponentInChildren<Text>().text = ApproachName(kind);
                    FitText(button.GetComponentInChildren<Text>(), 15, 22);
                    PlaceFromTop((RectTransform)button.transform, left, right, top, top + 72, 3, 3);
                    SoftShapes.Round(button.image, 1f);
                    SoftShapes.Lift(button.gameObject);
                    approaches[i] = button;
                }

                trust = Label("Rescue Trust", content, "", 22, FernDeep, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                PlaceFromTop(trust.rectTransform, 0, 1, 152, 202);
                this.takeHome = ActionButton("Rescue take home", content, 0, 1, 0, 0, takeHome, Fern, Color.white);
                takeHomeLabel = this.takeHome.GetComponentInChildren<Text>();
                FitText(takeHomeLabel, 16, 24);
                PlaceFromTop((RectTransform)this.takeHome.transform, 0, 1, 376, 448, 3, 3);
                SoftShapes.Round(this.takeHome.image, 1f);
                SoftShapes.Lift(this.takeHome.gameObject);
                Root.SetActive(false);
            }

            public static string ApproachName(Approach approach)
            {
                switch (approach)
                {
                    case Approach.SitQuietly: return "Sit quietly";
                    case Approach.OfferHand: return "Offer a hand";
                    case Approach.Treat: return "Give a treat";
                    case Approach.Stroke: return "Gentle stroke";
                    default: return "Show a toy";
                }
            }

            public void ShowList(string species, IReadOnlyList<RescueCandidate> pets, Func<PetBreed, string> breedName)
            {
                heading.text = "Little Paws Rescue";
                line.text = $"Hi, I'm Robin! These {species.ToLowerInvariant()}s are looking for a home. Who would you like to meet?";
                for (var i = 0; i < candidates.Length; i++)
                {
                    var has = i < pets.Count;
                    candidates[i].gameObject.SetActive(has);
                    if (has)
                        candidateLabels[i].text = $"{pets[i].Name} · {breedName(pets[i].Breed)} · {Rescue.Describe(pets[i].Personality)}\n" +
                            pets[i].Story;
                }

                breedYourself.gameObject.SetActive(true);
                foreach (var button in approaches)
                    button.gameObject.SetActive(false);
                trust.gameObject.SetActive(false);
                takeHome.gameObject.SetActive(false);
            }

            public void ShowMeet(RescueCandidate pet, string breed, MeetState state, string text)
            {
                heading.text = $"Meet {pet.Name}";
                line.text = text;
                foreach (var button in candidates)
                    button.gameObject.SetActive(false);
                breedYourself.gameObject.SetActive(false);
                foreach (var button in approaches)
                {
                    button.image.color = Mist;
                    button.gameObject.SetActive(!state.Chosen);
                    button.interactable = !state.Chosen;
                }

                trust.gameObject.SetActive(true);
                trust.text = state.Chosen
                    ? $"{Rescue.Describe(pet.Personality)} {breed} · best friends"
                    : $"{Rescue.Describe(pet.Personality)} {breed} · trust {state.Step} of {Rescue.Steps}";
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
                    approaches[i].image.color = Approaches[i] == armed ? FernSoft : Mist;
            }

            // The approach Robin suggests after two misses, in butter until something is chosen.
            public void Suggest(Approach approach)
            {
                for (var i = 0; i < approaches.Length; i++)
                    approaches[i].image.color = Approaches[i] == approach ? Butter : Mist;
            }

            // The guide line while a gesture is in progress.
            public void SetLine(string text) => line.text = text;
        }
    }
}
