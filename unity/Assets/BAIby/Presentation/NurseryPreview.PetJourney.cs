using System;
using System.Collections.Generic;
using BAIby.Application;
using BAIby.Simulation.Pets;
using UnityEngine;

namespace BAIby.Presentation
{
    // The pet's journey after it grows up (docs/life-journey.md): an adventure in its own way, the pet show, a best
    // friend, and its golden years from day 150 ("Senior dog", "Wise old cat"): slower, cosier, loved just the same.
    // Each goal pays stars once; Growth shows the journey.
    public sealed partial class NurseryPreview
    {
        private string NotePetJourney(HouseholdCompanion companion)
        {
            var state = companion?.PetState;
            if (state == null || household == null)
                return null;
            IReadOnlyList<PetJourneyGoal> goals;
            try
            {
                goals = household.NotePetJourney(companion.Slot);
            }
            catch (Exception error)
            {
                Debug.LogWarning("The pet's journey couldn't be saved: " + error.Message);
                return null;
            }

            if (goals.Count == 0)
                return null;
            var lines = new List<string>();
            foreach (var goal in goals)
            {
                switch (goal)
                {
                    case PetJourneyGoal.Adventure: lines.Add($"{state.Name}'s first big adventure! One for the journal."); break;
                    case PetJourneyGoal.PetShow: lines.Add($"A ribbon for {state.Name}! It's going on the shelf."); break;
                    case PetJourneyGoal.BestFriend: lines.Add($"{state.Name} has a best friend in the neighbourhood!"); break;
                    case PetJourneyGoal.GoldenYears:
                        lines.Add($"{state.Name} is in their golden years: a little slower, a lot cosier, and loved just the same.");
                        break;
                }
            }

            FloatHearts(8, "Star");
            ShowProgressNews();
            return string.Join(" ", lines);
        }

        // The stage title with the golden years: "Senior dog", "Wise old cat".
        private static string PetLifeTitle(PetState state)
        {
            if (!PetJourney.IsSenior(state))
                return PetStageTitle(state.Species, state.Stage);
            switch (state.Species)
            {
                case Species.Cat: return "Wise old cat";
                case Species.Dog: return "Senior dog";
                case Species.Rabbit: return "Senior bunny";
                case Species.Hamster: return "Old timer";
                case Species.Fish: return "Wise old fish";
                default: return "Senior";
            }
        }

    }
}
