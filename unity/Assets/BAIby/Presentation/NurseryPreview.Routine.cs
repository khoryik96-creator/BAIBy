using System;
using System.Collections.Generic;
using System.Globalization;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // The Routine sheet (Grow): today's care windows in a row, how strict the days are (the care style) and Away mode. Copy
    // stays calm: it names what helps, never blames. A pet's room (care slice 7) shares it, with its own windows
    // (breakfast, play, dinner, nap and brush for a cat). The Routine tile says which window is open now.
    public sealed partial class NurseryPreview
    {
        private RoutineStripView routineStrip;
        private RoutinePanel routine;
        private Button routineButton;

        private void BuildRoutine()
        {
            // The Routine tile in the Grow tab, beside Growth.
            routineButton = CareTile("Open routine", careActions, "Routine", "Clock", () => ShowPanel(NurseryPanel.Routine));
            TileDetail("Routine Next", routineButton);
            careTiles.Insert(careTiles.IndexOf(developmentButton) + 1, routineButton);
            Tab(routineButton, RoomTab.Grow);
            routine = new RoutinePanel(Tray("Routine Panel", false, 378), CloseRoutine,
                ChooseCareStyle, StartAway, EndAway);
            routineStrip = routine.Strip;
        }

        private void CloseRoutine()
        {
            if (view == HouseholdView.PetRoom)
                ShowPetPanel(PetPanel.Care);
            else
                ShowPanel(NurseryPanel.Care);
        }

        private void UpdateRoutineSlots(IReadOnlyList<RoutineSlot> slots, RoutinePreset preset, bool pet = false)
        {
            routineStrip.UpdateSlots(slots, preset, pet);
            var tile = (pet ? petRoutineButton : routineButton).GetComponent<TileFace>();
            var open = OpenWindow(slots, preset, pet);
            tile.Detail.text = open ?? string.Empty;
            tile.Detail.gameObject.SetActive(open != null);
        }

        // The first window that is late or due now, such as "Snack late" or "Breakfast now", or null. A cat's timed play
        // window counts too.
        private static string OpenWindow(IReadOnlyList<RoutineSlot> slots, RoutinePreset preset, bool pet = false)
        {
            foreach (var wanted in new[] { RoutineSlotState.Overdue, RoutineSlotState.Due })
            {
                foreach (var slot in slots)
                {
                    if (slot.State == wanted && (pet || slot.Kind != RoutineSlotKind.Play) && slot.Kind != RoutineSlotKind.Wash)
                        return SlotName(slot.Kind, preset, pet) + (wanted == RoutineSlotState.Overdue ? " late" : " now");
                }
            }

            return null;
        }

        private void ChooseCareStyle(CareStyle choice)
        {
            if (view == HouseholdView.PetRoom)
            {
                ChoosePetCareStyle(choice);
                return;
            }

            try
            {
                session.SetCareStyle(choice);
            }
            catch (Exception error)
            {
                ReportFailure(error, "The care style couldn't be saved. Please try again.");
                return;
            }

            Paint(Reaction.None);
        }

        private void StartAway(TimeSpan duration)
        {
            if (view == HouseholdView.PetRoom)
            {
                StartPetAway(duration);
                return;
            }

            try
            {
                Paint(Reaction.None, session.StartAway(duration));
            }
            catch (Exception error)
            {
                ReportFailure(error, "Away mode couldn't be saved. Please try again.");
                return;
            }

            routine.EndAwayButton.Select();
        }

        private void EndAway()
        {
            if (view == HouseholdView.PetRoom)
            {
                EndPetAway();
                return;
            }

            try
            {
                Paint(Reaction.None, session.EndAway());
            }
            catch (Exception error)
            {
                ReportFailure(error, "Away mode couldn't be saved. Please try again.");
                return;
            }

            routine.FirstAwayChoice.Select();
        }

        // What the baby's health, mood, the room and Away mode ask for, or null when the needs read-out says enough.
        private static string DescribeCondition(BabyState state)
        {
            var care = state.Care;
            if (care.IsAway)
                return $"{state.Name} is fine while you're away. Needs stay steady until you're back.";
            if (care.Condition == CareCondition.Sick)
                return $"{state.Name} is poorly and resting in bed with a little fever. Feeds and cuddles help, " +
                    "and Dr. Lee will help most.";

            switch (care.Mood)
            {
                case CareMood.Upset:
                    return state.Satiety < 50
                        ? $"{state.Name} is upset and crying. A feed first, then soothing, will help."
                        : $"{state.Name} is upset and crying. Soothing will help.";
                case CareMood.Fussy:
                    if ((care.Owed & CareTags.Meal) != 0)
                        return $"{state.Name} is fussing for a missed meal. A feed will help.";
                    if ((care.Owed & CareTags.Bedtime) != 0)
                        return $"{state.Name} is fussing after missing bedtime. A rest will help.";
                    if (care.MoodCause == CareMoodCause.MealOverdue)
                        return $"{state.Name} is fussing. It's past mealtime.";
                    return $"{state.Name} is fussing. {DescribeNeeds(state)}";
            }

            switch (care.Condition)
            {
                case CareCondition.Recovering:
                    return $"{state.Name} is getting better. Medicine goes with meals: one dose at two different mealtimes.";
                case CareCondition.UnderTheWeather:
                    return $"{state.Name} is a bit under the weather: sniffly and low on energy. A visit to Dr. Lee, " +
                        "or a good day of care, will help.";
                default:
                    return DescribeShy(state) ?? (care.IsMessy ? "The nursery is getting messy. Wash up to tidy it." : null);
            }
        }

        // A cat's bedtime is its evening nap and its wash is the daily brush; a hamster's play is the wheel, its wash the
        // bedding, and its day nap a slot of its own; a dog has two walks, and its bedtime is the evening rest; a fish says
        // hello in the morning, has one sprinkle of food, glass time, lights off and a wipe of the glass; a rabbit hops about
        // at dawn, has greens at breakfast and dinner, dozes at midday, has floor time after school and a litter tidy.
        private static string SlotName(RoutineSlotKind kind, RoutinePreset preset, bool pet = false)
        {
            var fish = pet && FishShown;
            var rabbit = pet && RabbitShown;
            switch (kind)
            {
                case RoutineSlotKind.MorningMeal: return "Breakfast";
                case RoutineSlotKind.AfternoonMeal: return preset == RoutinePreset.Home ? "Lunch" : "Snack";
                case RoutineSlotKind.EveningMeal: return fish ? "Food" : "Dinner";
                case RoutineSlotKind.Play: return pet && HamsterShown ? "Wheel" : fish ? "Glass time" : rabbit ? "Floor time" : "Play";
                case RoutineSlotKind.Bedtime: return fish ? "Lights off" : pet && !DogShown ? "Nap" : "Bed";
                case RoutineSlotKind.Walk: return "Walk";
                case RoutineSlotKind.Nap: return rabbit ? "Doze" : "Day nap";
                case RoutineSlotKind.Hello: return rabbit ? "Dawn hop" : "Hello";
                default: return pet ? HamsterShown ? "Bedding" : fish ? "Wipe" : rabbit ? "Litter" : "Brush" : "Wash";
            }
        }

        // The thing each window is about.
        private static string SlotArt(RoutineSlotKind kind, bool pet)
        {
            var species = pet ? shownSpecies : (Species?)null;
            switch (kind)
            {
                case RoutineSlotKind.MorningMeal:
                case RoutineSlotKind.AfternoonMeal:
                case RoutineSlotKind.EveningMeal:
                    return species == null ? "Bottle" : species == Species.Fish ? "Flakes" : species == Species.Rabbit ? "Greens"
                        : species == Species.Hamster ? "SeedBowl" : "KibbleBowl";
                case RoutineSlotKind.Play:
                    return species == null ? "Rattle" : species == Species.Hamster ? "Wheel" : species == Species.Fish ? "Finger"
                        : species == Species.Rabbit ? "Rug" : species == Species.Dog ? "Ball" : "Wand";
                case RoutineSlotKind.Bedtime: return "Moon";
                case RoutineSlotKind.Walk: return "Leash";
                case RoutineSlotKind.Nap: return "PetBed";
                case RoutineSlotKind.Hello: return species == Species.Rabbit ? "Rug" : "Finger";
                default:
                    return species == null ? "Tub" : species == Species.Hamster ? "Bedding" : species == Species.Fish ? "Sponge"
                        : species == Species.Rabbit ? "LitterTray" : "Brush";
            }
        }

        // Today's windows in a row, joined by a line: a picture of each, its name, and when it is or how it went. The open one
        // is yellow, a late one pink, and what is done wears a tick.
        private sealed class RoutineStripView
        {
            private const float Disc = 76;
            public static float Height => StepMark.Height(Disc);

            public GameObject Root { get; }
            private readonly StepMark[] steps = new StepMark[6];

            public RoutineStripView(RectTransform root)
            {
                Root = root.gameObject;
                StepLine("Routine Line", root, Disc, 50);
                for (var i = 0; i < steps.Length; i++)
                    steps[i] = new StepMark("Routine Chip " + (i + 1), "Routine Chip Name " + (i + 1),
                        "Routine Chip State " + (i + 1), root, Disc);
            }

            public void UpdateSlots(IReadOnlyList<RoutineSlot> slots, RoutinePreset preset, bool pet = false)
            {
                var count = Mathf.Min(slots.Count, steps.Length);
                for (var i = 0; i < steps.Length; i++)
                {
                    var step = steps[i];
                    step.Root.gameObject.SetActive(i < count);
                    if (i >= count)
                        continue;

                    var slot = slots[i];
                    step.Span(i, count);
                    // Six in a row leave no room for "Breakfast": it leans out over its short neighbours.
                    var lean = count > 5 ? -7 : 1;
                    PlaceFromTop(step.Name.rectTransform, 0, 1, Disc + 5, Disc + 40, lean, lean);
                    step.Name.text = SlotName(slot.Kind, preset, pet);
                    step.Note.text = StateText(slot);
                    step.Note.color = slot.State == RoutineSlotState.Due || slot.State == RoutineSlotState.Overdue ? Ink : Secondary;
                    SetArt(step.Art, SlotArt(slot.Kind, pet));
                    step.Show(Ground(slot.State), slot.State == RoutineSlotState.OnTime ? Fern
                        : slot.State == RoutineSlotState.DoneLate ? Honey : (Color?)null, slot.State == RoutineSlotState.Missed);
                    step.Root.name = "Routine " + step.Name.text;
                }
            }

            private static string StateText(RoutineSlot slot)
            {
                switch (slot.State)
                {
                    case RoutineSlotState.Later: return slot.Open.ToString("HH:mm", CultureInfo.InvariantCulture);
                    case RoutineSlotState.Due: return slot.Kind == RoutineSlotKind.Play ? "Today" : "Now";
                    case RoutineSlotState.Overdue: return "Late";
                    case RoutineSlotState.OnTime: return "On time";
                    case RoutineSlotState.DoneLate: return "Done late";
                    case RoutineSlotState.Missed: return "Missed";
                    case RoutineSlotState.Away: return "Away";
                    case RoutineSlotState.Helped: return "Helper";
                    case RoutineSlotState.Napping: return "Napping";
                    default: return slot.Kind == RoutineSlotKind.Nap ? "Rested" : "Free";
                }
            }

            private static Color Ground(RoutineSlotState state)
            {
                switch (state)
                {
                    case RoutineSlotState.Due: return Honey;
                    case RoutineSlotState.Overdue: return Berry;
                    case RoutineSlotState.OnTime: return FernSoft;
                    case RoutineSlotState.DoneLate: return Butter;
                    case RoutineSlotState.Away:
                    case RoutineSlotState.Helped:
                    case RoutineSlotState.Napping: return Lilac;
                    case RoutineSlotState.Later: return Color.white;
                    default: return Mist;
                }
            }
        }

        // Today's windows, the care style, and Away mode; with helpers, a last row about them.
        private sealed class RoutinePanel
        {
            private static readonly (string Label, double Days)[] AwayChoices =
            {
                ("1 day", 1), ("3 days", 3), ("1 week", 7), ("2 weeks", 14),
            };

            private const float HelpersHeight = 122;

            public GameObject Root { get; }
            public RoutineStripView Strip { get; }
            public Text Summary { get; }
            public Button FirstAwayChoice { get; }
            public Button EndAwayButton { get; }
            public Button GentleButton => style.Buttons[0];
            public Button StandardButton => style.Buttons[1];
            private readonly RectTransform content;
            private readonly Segments style;
            private readonly GameObject awayChoices;
            private readonly Button awayLine;
            private readonly Text awayLabel;
            private readonly RectTransform strip, segment, styleLabel;
            private bool awayOpen, away;
            private readonly GameObject helpersRow;
            private readonly Text helpersDo;
            private readonly Text helpersDont;

            public RoutinePanel(RectTransform content, Action close, Action<CareStyle> chooseStyle,
                Action<TimeSpan> startAway, Action endAway)
            {
                this.content = content;
                Root = content.parent.gameObject;
                SheetTitle("Routine Heading", content, "Routine", "Close routine", close);

                Summary = Label("Routine Summary", content, "", 26, Secondary, TextAnchor.UpperLeft, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(Summary, 20, 26);
                PlaceFromTop(Summary.rectTransform, 0, 1, 92, 192);

                strip = Box("Routine Strip", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                Strip = new RoutineStripView(strip);

                styleLabel = Label("Routine Style Label", content, "Care style", 30, Ink, TextAnchor.MiddleLeft,
                    Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold).rectTransform;
                segment = Box("Care style Segment", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                style = new Segments(segment, new[] { ("Care style Gentle", "Gentle"), ("Care style Standard", "Standard") },
                    i => chooseStyle(i == 0 ? CareStyle.Gentle : CareStyle.Standard));

                // For a holiday: a quiet line, and its four choices once it is tapped.
                awayLine = ActionButton("Routine Away Line", content, 0, 1, 0, 0, () =>
                {
                    awayOpen = !awayOpen;
                    Lay();
                }, Color.clear, Secondary);
                awayLabel = awayLine.GetComponentInChildren<Text>();
                SetRole(awayLabel, TextRole.Strong);
                FitText(awayLabel, 20, 27);
                var choices = Box("Away Choices", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                awayChoices = choices.gameObject;
                for (var i = 0; i < AwayChoices.Length; i++)
                {
                    var days = AwayChoices[i].Days;
                    var choice = ActionButton(AwayChoices[i].Label, choices, i / 4f, (i + 1) / 4f, 0, 82,
                        () => startAway(TimeSpan.FromDays(days)), Paper, Ink);
                    choice.name = "Away " + AwayChoices[i].Label;
                    // The space between keeps the number and its unit on one line.
                    choice.GetComponentInChildren<Text>().text = AwayChoices[i].Label.Replace(' ', '\u00A0');
                    var rect = (RectTransform)choice.transform;
                    rect.offsetMin = new Vector2(i == 0 ? 3 : 7, 0);
                    rect.offsetMax = new Vector2(i == 3 ? -3 : -7, 82);
                    if (i == 0)
                        FirstAwayChoice = choice;
                }

                EndAwayButton = ActionButton("We're back", content, 0, 1, 0, 0, endAway, Fern, Ink);
                EndAwayButton.name = "End away";

                // Helpers: what the plan looks after, and what still needs the player. No shop link.
                var row = Box("Routine Helpers", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                helpersRow = row.gameObject;
                var ground = Surface(row, Mist);
                SoftShapes.Radius(ground, Px(16));
                ArtAt("Routine Helpers Art", row, "Robot", new Vector2(0, 0.5f), new Vector2(58, 0), 84);
                helpersDo = Label("Routine Helpers Do", row, "", 27, Ink, TextAnchor.LowerLeft,
                    new Vector2(114, 55), Vector2.one, new Vector2(-18, 0), FontStyle.Bold);
                FitText(helpersDo, 22, 27);
                helpersDont = Label("Routine Helpers Rest", row, "", 25, Secondary, TextAnchor.UpperLeft,
                    new Vector2(114, 0), Vector2.right, new Vector2(-18, 53));
                FitText(helpersDont, 22, 25);
                helpersRow.SetActive(false);
                Lay();
                Root.SetActive(false);
            }

            // One under the other; what has nothing to say takes no room.
            private void Lay()
            {
                var top = 96f;
                var words = !string.IsNullOrEmpty(Summary.text);
                Summary.gameObject.SetActive(words);
                if (words)
                {
                    PlaceFromTop(Summary.rectTransform, 0, 1, top, top + 100);
                    top += 112;
                }

                PlaceFromTop(strip, 0, 1, top, top + RoutineStripView.Height);
                top += RoutineStripView.Height + 24;
                PlaceFromTop(styleLabel, 0, 0.3f, top, top + 76);
                PlaceFromTop(segment, 0.3f, 1, top, top + 76);
                top += 88;
                PlaceFromTop((RectTransform)awayLine.transform, 0, 1, top, top + 66);
                top += 70;
                awayChoices.SetActive(!away && awayOpen);
                EndAwayButton.gameObject.SetActive(away);
                if (away || awayOpen)
                {
                    PlaceFromTop((RectTransform)awayChoices.transform, 0, 1, top, top + 82);
                    PlaceFromTop((RectTransform)EndAwayButton.transform, 0, 1, top, top + 82, 3, 3);
                    top += 92;
                }

                if (helpersRow.activeSelf)
                {
                    PlaceFromTop((RectTransform)helpersRow.transform, 0, 1, top, top + HelpersHeight - 14);
                    top += HelpersHeight;
                }

                SetSheetHeight(content, top);
            }

            // What they do, and what they leave to the player.
            public void ShowHelpers(string theirs, string yours)
            {
                helpersRow.SetActive(true);
                helpersDo.text = theirs;
                helpersDont.text = yours;
                Lay();
            }

            public void HideHelpers()
            {
                helpersRow.SetActive(false);
                Lay();
            }

            public void UpdateDetails(BabyState state, string summary) => UpdateFor(state.Name, state.Care, summary);

            // The same panel for a pet: its care style and Away mode.
            public void UpdateFor(string name, CareRecord care, string summary)
            {
                // Words only when something is the matter.
                Summary.text = care.Condition == CareCondition.Well ? string.Empty : summary;
                style.Show(care.Style == CareStyle.Gentle ? 0 : 1);
                away = care.IsAway;
                awayLabel.text = care.IsAway
                    ? "Away until " + care.AwayUntil.ToOffset(care.Offset).ToString("ddd HH:mm", CultureInfo.InvariantCulture) +
                      ". Nothing is missed."
                    : "Going away?";
                Lay();
            }
        }
    }
}
