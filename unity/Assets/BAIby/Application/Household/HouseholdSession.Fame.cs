using System;
using System.Linq;
using BAIby.Simulation.Pets;

namespace BAIby.Application
{
    // What a new title brought.
    public sealed class FamePresent
    {
        public FamePresent(FameStep step, PetBreed? treatsFor)
        {
            Step = step;
            TreatsFor = treatsFor;
        }

        public FameStep Step { get; }
        // The breed its treats are for; null when no pet lives here, and then there are none.
        public PetBreed? TreatsFor { get; }
    }

    // Home Fame (docs/home-fame.md), the household's side.
    public sealed partial class HouseholdSession
    {
        private FameRecord fame = FameRecord.Empty;

        // As it is now, with every pet that lives here.
        public FameRecord Fame => fame.Seen(companions.Where(c => c.PetState != null)
            .Select(c => (c.PetState.Breed, PowerOf(c.Slot, GiftsOf(c.Slot), hearts.LevelOf(c.Slot)))));

        // Takes the next title and its present; null while it isn't earned.
        public FamePresent OpenFamePresent()
        {
            var before = (fame, hearts, gate);
            var now = Fame;
            var next = now.Open();
            if (next == null)
                return null;
            var strongest = GateHosts().OrderByDescending(c => PawOf(c.Slot).Power).FirstOrDefault()?.PetState.Breed;
            fame = next;
            Pay(now.Next.Hearts, strongest, now.Next.Treats);
            WriteOr(() => (fame, hearts, gate) = before);
            return new FamePresent(now.Next, strongest);
        }

        private void Pay(long more, PetBreed? breed, int treats)
        {
            hearts = FilledHearts().Earn(more);
            if (breed.HasValue)
                gate = Gate.WithTreats(breed.Value, treats);
        }

        private void WriteOr(Action undo)
        {
            try
            {
                WriteManifest();
            }
            catch
            {
                undo();
                throw;
            }
        }
    }
}
