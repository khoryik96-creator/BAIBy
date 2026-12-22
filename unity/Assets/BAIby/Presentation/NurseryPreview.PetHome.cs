using BAIby.Simulation;
using BAIby.Simulation.Pets;

namespace BAIby.Presentation
{
    // How a pet is doing, in the two words that fit beside its name on Home.
    public sealed partial class NurseryPreview
    {
        // needsCare turns the dot from green.
        private static string PetMoodWord(PetState state, out bool needsCare)
        {
            const double low = 45;
            var care = state.Care;
            needsCare = true;
            if (care != null)
            {
                if (care.IsAway)
                {
                    needsCare = false;
                    return "Fine";
                }

                switch (care.Condition)
                {
                    case CareCondition.Sick: return "Poorly";
                    case CareCondition.UnderTheWeather: return "Unwell";
                    case CareCondition.Recovering: return "On the mend";
                }
            }

            if (state.Health < low)
                return "Unwell";
            // A nap is no care to give.
            needsCare = false;
            if (PetSimulation.IsNapping(state))
                return "Napping";
            needsCare = true;
            if (IsSleepy(state))
                return "Sleepy";

            bool Low(PetMeter meter) => state.HasMeter(meter) && state.Meter(meter) < low;
            if (Low(PetMeter.Fullness) || Low(PetMeter.Hay))
                return "Hungry";
            if (Low(PetMeter.Exercise))
                return state.Species == Species.Dog ? "Walk time" : "Playtime";
            if (Low(PetMeter.Water))
                return "Cloudy tank";
            if (Low(PetMeter.Bedding))
                return "Bedding time";
            if (Low(PetMeter.Litter))
                return "Tidy time";
            if (Low(PetMeter.Comfort) || Low(PetMeter.Calm))
                return state.Species == Species.Fish ? "Glass time" : "Cuddle time";
            if (Low(PetMeter.Cleanliness))
                return "Brush time";
            if (care != null && care.Mood != CareMood.Content)
                return care.Mood == CareMood.Upset ? "Grumpy" : "Restless";

            needsCare = false;
            return state.ShySkill != MotorSkill.None ? "Shy today" : "Happy";
        }
    }
}
