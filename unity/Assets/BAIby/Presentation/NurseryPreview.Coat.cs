using System;
using BAIby.Application;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Fur grows (CoatCare): a cat's or dog's coat grows out over two weeks to a month after a trim and is drawn with
    // tufts as it does. A Trim tile appears in the care tray once the coat is getting fluffy, and once a day a grown-out
    // coat gets a gentle nudge at the top of the room.
    public sealed partial class NurseryPreview
    {
        private Button petTrimButton;
        private Text petTrimLabel;

        // How grown out the slot's coat is (always neat for a pet without trims).
        private CoatState FurOf(int slot)
        {
            var companion = FindCompanion(slot);
            var state = companion?.PetState;
            if (state == null || household == null || !CoatCare.NeedsTrims(state.Appearance.Breed))
                return CoatState.Neat;
            return CoatCare.StateOf(state.Appearance.Breed, household.TrimmedAt(slot), household.PetNow(slot));
        }

        private void BuildPetTrimTile(Species species)
        {
            petTrimButton = null;
            if (species != Species.Cat && species != Species.Dog)
                return;
            petTrimButton = CareTile("Trim fur", petVerbArea, "Trim", "Brush", Butter, TrimPetCoat);
            petTrimLabel = petTrimButton.GetComponentInChildren<Text>();
            petTrimButton.gameObject.SetActive(false);
        }

        private void PaintPetCoat(HouseholdCompanion companion)
        {
            if (petTrimButton == null)
                return;
            var state = companion.PetState;
            var fur = FurOf(companion.Slot);
            petTrimButton.gameObject.SetActive(fur != CoatState.Neat);
            if (fur == CoatState.Neat)
                return;
            petTrimLabel.text = fur == CoatState.Overgrown ? "Trim!" : "Trim";
            petTrimButton.interactable = !household.IsResting(companion.Slot);
            if (fur == CoatState.Overgrown &&
                storiesShown.Add("coat:" + companion.AdoptedAt.UtcTicks + ":" + household.PetNow(companion.Slot).ToString("yyyy-MM-dd")))
                ShowTopHint($"{state.Name}'s fur has grown into their eyes. Time for a trim!", "Brush", 5);
        }

        private void TrimPetCoat()
        {
            var companion = FindCompanion(petSlot);
            var state = companion?.PetState;
            if (state == null)
                return;
            var was = FurOf(petSlot);
            bool trimmed;
            try
            {
                trimmed = household.TrimCoat(petSlot);
            }
            catch (Exception error)
            {
                ReportFailure(error, "The trim couldn't be saved. Please try again.");
                return;
            }

            if (!trimmed)
            {
                PaintPetRoom($"{state.Name}'s coat is still neat. No trim needed yet.");
                return;
            }

            petStage.PlayCue(PetVerb.Brush);
            Sfx("snip");
            FloatHearts(5, "Star");
            var days = CoatCare.DaysToGrowOut(CoatCare.LengthOf(state.Appearance.Breed));
            var pet = state.Species == Species.Dog ? "pup" : "cat";
            PaintPetRoom(was == CoatState.Overgrown
                ? $"Snip, snip! {state.Name} can see properly again, and what a neat {pet}! The fur grows back in about {days} days."
                : $"Snip, snip! A tidy trim for {state.Name}. Fur grows back in about {days} days.");
        }
    }
}
