using BAIby.Application;
using BAIby.Simulation.Pets;

namespace BAIby.Presentation
{
    // Rituals (docs/companion-mind.md): the first visit of the morning (06:00 to 11:00, the pet's own time) opens with
    // its morning hello, and the first visit of the evening (19:00 to 23:00) with a goodnight. Each once a day, in the
    // species' own way, when nothing else needs saying.
    public sealed partial class NurseryPreview
    {
        private bool TryRitual(HouseholdCompanion companion, out string line)
        {
            line = null;
            var state = companion?.PetState;
            if (state?.Care == null || household == null)
                return false;
            var local = household.PetNow(companion.Slot).ToOffset(state.Care.Offset);
            var morning = local.Hour >= 6 && local.Hour < 11;
            var evening = local.Hour >= 19 && local.Hour < 23;
            if (!morning && !evening)
                return false;
            if (!storiesShown.Add("ritual:" + companion.AdoptedAt.UtcTicks + ":" + local.ToString("yyyy-MM-dd") + (morning ? ":am" : ":pm")))
                return false;
            line = morning ? MorningHello(state.Name, state.Species) : Goodnight(state.Name, state.Species);
            return true;
        }

        private static string MorningHello(string name, Species species)
        {
            switch (species)
            {
                case Species.Dog: return $"Good morning! {name} does the morning wiggle: a big stretch, a yawn and a waggy tail just for you.";
                case Species.Cat: return $"Good morning! {name} stretches long, blinks slowly at you and gives a little chirp hello.";
                case Species.Rabbit: return $"Good morning! {name} is up with the dawn, nose twitching, ready for greens.";
                case Species.Hamster: return $"Good morning! {name} is curling up after a busy night. Sleep tight, little one.";
                case Species.Fish: return $"Good morning! {name} swims a happy loop to say hello as the light comes on.";
                default: return $"Good morning, {name}!";
            }
        }

        private static string Goodnight(string name, Species species)
        {
            switch (species)
            {
                case Species.Dog: return $"Evening! {name} brings you a toy, then circles three times on the bed. Our goodnight ritual.";
                case Species.Cat: return $"Evening! {name} kneads the blanket and purrs. Time for the goodnight cuddle.";
                case Species.Rabbit: return $"Evening! {name} does a sunset zoom around the pen before settling down.";
                case Species.Hamster: return $"Evening! {name} pops out of the nest, wide awake. The night shift starts now!";
                case Species.Fish: return $"Evening! {name} drifts to the plants, ready for lights out.";
                default: return $"Goodnight, {name}!";
            }
        }
    }
}
