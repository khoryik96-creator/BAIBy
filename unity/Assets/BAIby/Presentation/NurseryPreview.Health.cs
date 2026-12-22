using System;
using System.Globalization;
using BAIby.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // The health axis on screen (care slice 3, docs/care-and-growth.md): a condition chip under the name plate, a
    // Doctor or Medicine tile in the care sheet, and Dr. Lee's sheet with the three recovery steps. A cat (care slice 7)
    // shares the chip and the sheet, which becomes the vet's (Dr. Rosa) in the pet room. The baby's own
    // look (a paler tint, a droop, the bed and quilt, and a small bubble) comes from NurseryVisuals.SetCondition.
    // Copy stays calm: it says what helps, never blames, and never frightens.
    public sealed partial class NurseryPreview
    {
        private Image conditionChip;
        private Text conditionChipLabel;
        private Image conditionIcon;
        private Button previewDayButton;
        private Button healthButton;
        private DoctorPanel doctor;

        private void BuildHealth(RectTransform careSheet)
        {
            // Under the name plate (LayoutTopStack places it).
            var chip = Box("Condition Chip", header.transform, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            conditionChip = Surface(chip, Butter);
            SoftShapes.Pill(conditionChip);
            Edge(conditionChip);
            conditionIcon = IconAt("Condition Chip Icon", chip, "Thermometer", ButterInk, new Vector2(0, 0.5f),
                new Vector2(34, 0), 32);
            conditionChipLabel = Label("Condition Chip Label", chip, "", 25, Ink, TextAnchor.MiddleLeft,
                new Vector2(58, 0), Vector2.one, new Vector2(-18, 0), FontStyle.Bold);
            FitText(conditionChipLabel, 20, 25);
            chip.gameObject.SetActive(false);

            // Shown only when there is something to do for the baby's health; then it leads the Care tab.
            healthButton = CareTile("Doctor", careActions, "Doctor", "DoctorKit", UseHealthAction);
            TileDetail("Health Action Caption", healthButton);
            healthButton.gameObject.SetActive(false);
            careTiles.Add(healthButton);
            BuildHaircutTile();

            doctor = new DoctorPanel(Tray("Doctor Panel", false, 378), CloseDoctor, VisitDoctorOrVet);
        }

        // The sheet is the baby's doctor in the nursery and the vet in a pet's room.
        private void CloseDoctor()
        {
            if (view == HouseholdView.PetRoom)
                ShowPetPanel(PetPanel.Care);
            else
                ShowPanel(NurseryPanel.Care);
        }

        private void VisitDoctorOrVet()
        {
            if (view == HouseholdView.PetRoom)
                VisitVet();
            else
                VisitDoctor();
        }

        private void UseHealthAction()
        {
            if (session.CanVisitDoctor)
                ShowPanel(NurseryPanel.Doctor);
            else if (session.State.Care.Condition == CareCondition.Recovering)
                Care(CareAction.Medicine);
        }

        private void VisitDoctor()
        {
            (Reaction Reaction, bool UnlockedSitting, bool UnlockedCrawling, bool UnlockedWalking) result;
            try
            {
                result = session.VisitDoctor();
            }
            catch (Exception error)
            {
                ReportFailure(error, "The visit couldn't be saved. Please try again.");
                return;
            }

            Paint(result.Reaction, (result.UnlockedSitting, result.UnlockedCrawling, result.UnlockedWalking));
            doctor.Done.Select();
        }

        // The chip, the health tile and the doctor's sheet for the baby on screen.
        private void UpdateHealthControls(BabyState state, Reaction reaction, string reactionText)
        {
            var care = state.Care;
            ShowHealthChip(ChipFor(care, session.MedicineCourse, false));
            var doctorOffered = session.CanVisitDoctor;
            var recovering = care.Condition == CareCondition.Recovering;
            healthButton.gameObject.SetActive(doctorOffered || recovering);
            if (doctorOffered)
            {
                healthButton.name = "Doctor";
                SetTile(healthButton, "Doctor", "DoctorKit", "Free visit");
            }
            else if (recovering)
            {
                healthButton.name = "Medicine";
                // Always tappable: outside a meal the tap says when the next dose can go in.
                SetTile(healthButton, "Medicine", "Medicine", MedicineCaption(session.Medicine, state));
            }

            var doctorReaction = reaction == Reaction.DoctorVisited || reaction == Reaction.DoctorAllClear;
            doctor.UpdateDetails(state, doctorOffered, doctorReaction ? reactionText : null, session.MedicineCourse);
        }

        // The chip that says how the little one's health is; none while it is well.
        private void ShowHealthChip((string Text, Color Background, Color Ink) chip)
        {
            conditionChip.gameObject.SetActive(chip.Text != null);
            if (chip.Text == null)
                return;
            conditionChipLabel.text = chip.Text;
            conditionChip.color = chip.Background;
            conditionChipLabel.color = chip.Ink;
            conditionIcon.color = chip.Ink;
        }

        // Other views share the header.
        private void HideHealthChip()
        {
            if (conditionChip != null)
                conditionChip.gameObject.SetActive(false);
        }

        // A tile's name, picture and the line under it.
        private static void SetTile(Button tile, string caption, string art, string detail)
        {
            var face = tile.GetComponent<TileFace>();
            face.Caption.text = caption;
            SetArt(face.Art, art);
            face.Detail.text = detail;
        }

        private static (string Text, Color Background, Color Ink) ChipFor(CareRecord care, int course, bool pet)
        {
            switch (care.Condition)
            {
                case CareCondition.UnderTheWeather: return ("Under the weather", Butter, ButterInk);
                case CareCondition.Sick: return (pet ? "Sick — needs the vet" : "Sick — needs the doctor", Blush, BlushInk);
                case CareCondition.Recovering:
                    return ($"Recovering · medicine {Math.Min(care.MedicineDoses, course)} of {course}", FernSoft, FernDeep);
                default: return (null, Mist, Ink);
            }
        }

        // Why the Medicine tile can or can't be used right now.
        private static string MedicineCaption(MedicineState medicine, BabyState state)
        {
            switch (medicine)
            {
                case MedicineState.Ready: return "Ready now";
                case MedicineState.GivenThisMeal: return "Next meal";
                default: return "At " + NextMeal(state);
            }
        }

        // "snack 14:00", or "breakfast" when today's meals are over.
        private static string NextMeal(BabyState state)
        {
            foreach (var slot in BabySimulation.Routine(state))
            {
                var meal = slot.Kind == RoutineSlotKind.MorningMeal || slot.Kind == RoutineSlotKind.AfternoonMeal ||
                    slot.Kind == RoutineSlotKind.EveningMeal;
                if (meal && slot.Open > state.TimeCheckpoint)
                    return SlotName(slot.Kind, state.Care.Preset).ToLowerInvariant() + " " +
                        slot.Open.ToString("HH:mm", CultureInfo.InvariantCulture);
            }

            return "breakfast";
        }

        // Reactions of the health axis, or null for the others.
        private string DescribeHealthReaction(BabyState state, Reaction reaction)
        {
            var name = state.Name;
            switch (reaction)
            {
                case Reaction.TooPoorly:
                    return $"{name} feels too poorly for that and stays snuggled in bed. Feeds, cuddles and Dr. Lee will help.";
                case Reaction.DoctorVisited:
                    return $"Dr. Lee listens, checks a temperature and says {name} needs rest and medicine. " +
                        "One dose with two different meals will help.";
                case Reaction.DoctorAllClear:
                    return $"Dr. Lee listens, checks a temperature and says {name} is doing fine. " +
                        "Regular meals and naps will keep it that way.";
                case Reaction.MedicineTaken:
                    return $"{name} takes the medicine with a brave little face. Dose {state.Care.MedicineDoses} of " +
                        $"{session.MedicineCourse}; the next one goes with another meal.";
                case Reaction.MedicineDone:
                    return $"{name} takes the last dose and feels much better. Well again!";
                case Reaction.MedicineNotNow:
                    switch (BabySimulation.Medicine(state))
                    {
                        case MedicineState.GivenThisMeal:
                            return $"{name} already had medicine with this meal. The next dose goes with another meal.";
                        case MedicineState.WaitForMeal:
                            return $"Medicine goes with a meal. The next dose is at {NextMeal(state)}.";
                        default:
                            return $"{name} is well and doesn't need any medicine.";
                    }
                default:
                    return null;
            }
        }

        // Dr. Lee's sheet: who and what, the three steps to well again, and Visit Dr. Lee.
        private sealed class DoctorPanel
        {
            private const float Height = 452;
            private const float Disc = 72;
            private const float VisitTop = 376;
            private const float VisitBottom = VisitTop + 88;

            private readonly RectTransform content;
            private readonly StepMark[] steps = new StepMark[3];
            private readonly Text heading;
            private readonly Text visitTitle;

            public GameObject Root { get; }
            public Button Visit { get; }
            public Button Done { get; }
            public Text Scene { get; }
            public Text Feedback { get; }

            public DoctorPanel(RectTransform content, Action close, Action visit)
            {
                this.content = content;
                Root = content.parent.gameObject;
                (heading, Done) = SheetTitle("Doctor Heading", content, "Dr. Lee", "Close doctor", close);

                ArtAt("Doctor Art", content, "DoctorKit", new Vector2(0, 1), new Vector2(56, -148), 112);
                Scene = Label("Doctor Scene", content, "", 27, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(Scene, 20, 27);
                PlaceFromTop(Scene.rectTransform, 0, 1, 88, 208, 130, 0);

                var row = Box("Doctor Steps", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(row, 0, 1, 220, 220 + StepMark.Height(Disc));
                StepLine("Doctor Line", row, Disc, 100);
                for (var i = 0; i < steps.Length; i++)
                {
                    steps[i] = new StepMark("Doctor Step " + (i + 1), "Doctor Step Label " + (i + 1), "Doctor Step Note " + (i + 1),
                        row, Disc);
                    steps[i].Span(i, steps.Length);
                    SetArt(steps[i].Art, i == 0 ? "DoctorKit" : "Medicine");
                }

                steps[1].Name.text = "Medicine";
                steps[1].Note.text = "with a meal";

                Visit = ActionButton("Visit Dr. Lee", content, 0, 1, 0, 0, visit, Fern, Ink);
                Visit.name = "Visit doctor";
                PlaceFromTop((RectTransform)Visit.transform, 0, 1, VisitTop, VisitBottom, 3, 3);
                visitTitle = Visit.GetComponentInChildren<Text>();
                Feedback = SheetNote("Doctor Feedback", content, VisitTop, Height);
                Root.SetActive(false);
            }

            // What went wrong: in the note's place, or under the button while a visit is offered.
            public void Say(string message)
            {
                Feedback.text = message;
                Feedback.gameObject.SetActive(true);
                if (!Visit.gameObject.activeSelf)
                    return;
                PlaceFromTop(Feedback.rectTransform, 0, 1, VisitBottom + 14, VisitBottom + 80, 4, 4);
                SetSheetHeight(content, VisitBottom + 80);
            }

            // Before the visit the sheet invites; after it, it keeps Dr. Lee's words until it closes. The steps follow the
            // recovery: the current one is yellow, finished ones wear a tick.
            public void UpdateDetails(BabyState state, bool offered, string outcome, int course) =>
                UpdateFor(state.Name, state.Care, offered, outcome, course, false);

            // The same sheet for a pet: the vet, Dr. Rosa, sees it in its basket.
            public void UpdateFor(string name, CareRecord care, bool offered, string outcome, int course, bool pet)
            {
                var doctorName = pet ? VetName : "Dr. Lee";
                heading.text = pet ? VetName + ", the vet" : "Dr. Lee";
                visitTitle.text = $"Visit {doctorName} · free";
                Visit.name = pet ? "Visit vet" : "Visit doctor";
                steps[0].Name.text = "Visit";
                steps[0].Note.text = doctorName;
                Visit.gameObject.SetActive(offered);
                Feedback.gameObject.SetActive(!offered);
                PlaceFromTop(Feedback.rectTransform, 0, 1, VisitTop, Height, 4, 4);
                var recovering = care.Condition == CareCondition.Recovering;
                var current = offered ? 0 : recovering ? 1 + Math.Min(care.MedicineDoses, 1) : -1;
                for (var i = 0; i < steps.Length; i++)
                {
                    var finished = !offered && recovering && i < current;
                    steps[i].Show(i == current ? Honey : finished ? FernSoft : Color.white, finished ? Fern : (Color?)null);
                }

                steps[2].Name.text = course > 2 ? "More doses" : "Medicine";
                steps[2].Note.text = course > 2 ? "with meals" : "next meal";
                SetSheetHeight(content, offered ? VisitBottom : Height);
                if (offered)
                {
                    Scene.text = care.Condition == CareCondition.Sick
                        ? $"{name} is poorly and resting {(pet ? HamsterShown ? "curled up in the nest" : FishShown ? "quietly by the plants" : RabbitShown ? "tucked in the hutch" : "curled up in a basket" : "in bed")}. " +
                          $"{doctorName} can see {name} right now."
                        : $"{name} is a little under the weather. {doctorName} can see {name} right now.";
                    return;
                }

                if (outcome != null)
                    Scene.text = outcome;
                else if (!Root.activeSelf)
                    Scene.text = $"{name} is well looked after. {doctorName} is here whenever {name} feels poorly.";
                Feedback.text = recovering
                    ? "Medicine is in the Care tab. Give it at mealtimes."
                    : "Visits are always free and only take a moment.";
            }
        }
    }
}
