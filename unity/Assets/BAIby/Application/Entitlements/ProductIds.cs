using System;
using System.Collections.Generic;

namespace BAIby.Application
{
    // Store product IDs from docs/monetization.md. They are saved in the entitlement cache as text, so
    // an ID is never renamed once a build that sells it ships.
    public static class ProductIds
    {
        // "More rooms": two extra household rooms.
        public const string HomeRooms2 = "home.rooms2";

        // "The Big House": one large room where up to six pets are together, and a place in the home for each (BigHouse).
        public const string BigHouse = "home.bighouse";

        // Helpers (docs/monetization.md): each on its own, or the household set of all three.
        public const string HelperFeeder = "helper.feeder";
        public const string HelperPlay = "helper.play";
        public const string HelperTidy = "helper.tidy";
        // The rest helper for the Energy bar (added after the first three; the set includes it).
        public const string HelperRest = "helper.rest";
        public const string HelperSet = "helper.set";

        // Bags of pellets for cats and dogs (Pantry). They are used up, so they are never owned: no entitlement, no Restore.
        public const string RoyalPellets = "food.royal-pellets";
        public const string SpecialPellets = "food.special-pellets";

        // Showtime trick packs (Rescue & Raise): six more tricks for every dog, or every cat.
        public const string DogShowtime = BAIby.Simulation.Pets.PetProfile.DogShowtime;
        public const string CatShowtime = BAIby.Simulation.Pets.PetProfile.CatShowtime;

        public static IReadOnlyList<string> TrickProducts { get; } = Array.AsReadOnly(new[] { CatShowtime, DogShowtime });

        // Every helper product, the set last.
        public static IReadOnlyList<string> HelperProducts { get; } =
            Array.AsReadOnly(new[] { HelperFeeder, HelperPlay, HelperTidy, HelperRest, HelperSet });

        // Product families in the premium catalogue, for example breed.dog.corgi or helper.set. A cached
        // grant from a family this build does not know yet is kept untouched for a newer build.
        private static readonly string[] Families =
        {
            "home.", "breed.", "breedpack.", "helper.", "look.", "coat.", "room.", "habitat.", "furniture.",
            "petwear.", "toy.", "sound.", "album.", "species.", "supporter.", "tricks.", "food."
        };

        public const int MaxLength = 64;

        public static IReadOnlyList<string> KnownFamilies => Array.AsReadOnly(Families);

        // Lower-case letters, digits, dots, dashes and underscores, in at least two dot-separated parts.
        public static bool IsWellFormed(string productId)
        {
            if (string.IsNullOrEmpty(productId) || productId.Length > MaxLength)
                return false;

            var dot = productId.IndexOf('.');
            if (dot <= 0 || productId[productId.Length - 1] == '.' || productId.Contains(".."))
                return false;

            foreach (var character in productId)
            {
                var allowed = (character >= 'a' && character <= 'z') || (character >= '0' && character <= '9') ||
                    character == '.' || character == '-' || character == '_';
                if (!allowed)
                    return false;
            }

            return true;
        }

        public static bool IsKnownFamily(string productId)
        {
            if (!IsWellFormed(productId))
                return false;

            foreach (var family in Families)
            {
                if (productId.StartsWith(family, StringComparison.Ordinal) && productId.Length > family.Length)
                    return true;
            }

            return false;
        }
    }
}
