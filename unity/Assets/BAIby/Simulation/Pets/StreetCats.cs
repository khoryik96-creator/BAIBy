using System.Collections.Generic;

namespace BAIby.Simulation.Pets
{
    // The street cats (the cat motion collection's Street set): five neighbourhood cats, each drawn as itself, so the
    // breed's coats are really five cats. Oyen, the round ginger; Oyen Lean, his slim ginger cousin; Biskut, the brown
    // tabby with white socks; Susu, the white cat with a grey cap and a bobtail; and Bara, the grey and ginger tortie.
    public static class StreetCats
    {
        public static readonly IReadOnlyList<PetCoat> Coats = new[]
        {
            PetCoat.Ginger, PetCoat.Orange, PetCoat.Brown, PetCoat.White, PetCoat.Tricolor,
        };

        // Whether a breed has its neck wear drawn: not the street cats yet, so nothing is offered for them to wear.
        public static bool HasWear(PetBreed breed) => breed != PetBreed.StreetCat;

        // The cat's own name, or null for a coat that is not one of them.
        public static string Name(PetCoat coat)
        {
            switch (coat)
            {
                case PetCoat.Ginger: return "Oyen";
                case PetCoat.Orange: return "Oyen Lean";
                case PetCoat.Brown: return "Biskut";
                case PetCoat.White: return "Susu";
                case PetCoat.Tricolor: return "Bara";
                default: return null;
            }
        }

        // Its id in the cat motion collection (Street/Oyen and so on).
        public static string MotionId(PetCoat coat)
        {
            var name = Name(coat);
            return name == null ? null : "Street/" + name.Replace(" ", string.Empty);
        }

        // How it came to the rescue: one line of its own.
        public static string Story(PetCoat coat)
        {
            switch (coat)
            {
                case PetCoat.Ginger: return "Oyen ruled the hawker stalls and never said no to a snack. Now he'd like a sofa.";
                case PetCoat.Orange: return "Oyen Lean followed his big cousin everywhere, and would love a home of his own.";
                case PetCoat.Brown: return "Biskut napped on the bakery step every morning, warm as a fresh biscuit.";
                case PetCoat.White: return "Susu waited by the coffee shop for a saucer of milk and a kind word.";
                default: return "Bara kept watch from the garden wall and knows everyone in the neighbourhood.";
            }
        }
    }
}
