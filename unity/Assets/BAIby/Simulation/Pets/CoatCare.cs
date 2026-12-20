using System;

namespace BAIby.Simulation.Pets
{
    // How long a breed's fur grows.
    public enum CoatLength { Hairless = 0, Short = 1, Medium = 2, Long = 3 }

    // How a coat looks now: freshly trimmed, getting fluffy, or grown out and in its eyes.
    public enum CoatState { Neat = 0, Fluffy = 1, Overgrown = 2 }

    // Fur grows (a believable little detail): a cat's or dog's coat grows out after its last trim, faster for long
    // coats (about two weeks) than short ones (about a month), and a hairless Sphynx never needs one. A grown-out coat
    // gets in the pet's eyes and tangles, so a trim is part of looking after it. Rabbits, hamsters and fish have no trims.
    // Pure: the household keeps when each pet was last trimmed (it starts at adoption).
    public static class CoatCare
    {
        public static CoatLength LengthOf(PetBreed breed)
        {
            switch (breed)
            {
                case PetBreed.Sphynx:
                    return CoatLength.Hairless;
                case PetBreed.Ragdoll:
                case PetBreed.MaineCoon:
                case PetBreed.Golden:
                case PetBreed.Poodle:
                case PetBreed.Samoyed:
                case PetBreed.Pomeranian:
                case PetBreed.BorderCollie:
                case PetBreed.Persian:
                case PetBreed.NorwegianForestCat:
                case PetBreed.ShihTzu:
                case PetBreed.Pekingese:
                    return CoatLength.Long;
                case PetBreed.MixedBreed:
                case PetBreed.Shiba:
                case PetBreed.Corgi:
                case PetBreed.Husky:
                case PetBreed.Calico:
                case PetBreed.Tabby:
                    return CoatLength.Medium;
                default:
                    var species = PetIds.SpeciesOf(breed);
                    return species == Species.Cat || species == Species.Dog ? CoatLength.Short : CoatLength.Hairless;
            }
        }

        public static bool NeedsTrims(PetBreed breed) => LengthOf(breed) != CoatLength.Hairless;

        // Days from a trim until the coat is fully grown out.
        public static int DaysToGrowOut(CoatLength length)
        {
            switch (length)
            {
                case CoatLength.Long: return 14;
                case CoatLength.Medium: return 21;
                case CoatLength.Short: return 30;
                default: return int.MaxValue;
            }
        }

        // 0 just trimmed, 1 fully grown out (and more past it), from the time since the last trim.
        public static double Growth(PetBreed breed, DateTimeOffset trimmed, DateTimeOffset now)
        {
            var length = LengthOf(breed);
            if (length == CoatLength.Hairless || now <= trimmed)
                return 0;
            return (now - trimmed).TotalDays / DaysToGrowOut(length);
        }

        public static CoatState StateOf(double growth) =>
            growth >= 1 ? CoatState.Overgrown : growth >= 0.6 ? CoatState.Fluffy : CoatState.Neat;

        public static CoatState StateOf(PetBreed breed, DateTimeOffset trimmed, DateTimeOffset now) =>
            StateOf(Growth(breed, trimmed, now));

        // A trim is offered once the coat is getting fluffy (a neat coat has nothing to trim).
        public static bool CanTrim(PetBreed breed, DateTimeOffset trimmed, DateTimeOffset now) =>
            NeedsTrims(breed) && StateOf(breed, trimmed, now) != CoatState.Neat;

        // Whole days until the coat starts getting fluffy again (0 when it already is).
        public static int DaysUntilFluffy(PetBreed breed, DateTimeOffset trimmed, DateTimeOffset now)
        {
            if (!NeedsTrims(breed))
                return int.MaxValue;
            var left = 0.6 * DaysToGrowOut(LengthOf(breed)) - Math.Max(0, (now - trimmed).TotalDays);
            return left <= 0 ? 0 : (int)Math.Ceiling(left);
        }
    }
}
