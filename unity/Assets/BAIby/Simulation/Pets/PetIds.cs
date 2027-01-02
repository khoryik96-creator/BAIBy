using System;

namespace BAIby.Simulation.Pets
{
    // Saved values are stable content IDs. Append new members; never renumber or remove one.
    // tests/content-ids.test.mjs snapshots every member.
    public enum Species { Cat = 0, Dog = 1, Fish = 2, Rabbit = 3, Hamster = 4 }

    // Breeds use a block of 100 IDs per species ((species ID + 1) x 100: Cat 100+, Dog 200+, Fish 300+, Rabbit 400+,
    // Hamster 500+), so a saved breed always names its species. Later breeds take the next free
    // ID in their species block.
    public enum PetBreed
    {
        DomesticShorthair = 100,
        Tabby = 101,
        Tuxedo = 102,
        Siamese = 103,
        Calico = 104,
        Ragdoll = 105,
        MaineCoon = 106,
        Bengal = 107,
        BritishShorthair = 108,
        RussianBlue = 109,
        Sphynx = 110,
        // Five street cats from the neighbourhood, each its own drawing, told apart by coat (StreetCats).
        StreetCat = 111,
        // The Pet Wish breeds (art/pet-wish-five): drawn from the start, sold one by one in the shop.
        Persian = 112,
        NorwegianForestCat = 113,

        MixedBreed = 200,
        Golden = 201,
        Beagle = 202,
        Shiba = 203,
        Corgi = 204,
        Poodle = 205,
        Dachshund = 206,
        Husky = 207,
        Samoyed = 208,
        Pomeranian = 209,
        Dalmatian = 210,
        BorderCollie = 211,
        FrenchBulldog = 212,
        ShihTzu = 213,
        Pekingese = 214,

        Goldfish = 300,
        Guppy = 301,
        Betta = 302,
        NeonTetraSchool = 303,
        Angelfish = 304,
        Koi = 305,
        Clownfish = 306,
        Discus = 307,

        Dutch = 400,
        NetherlandDwarf = 401,
        HollandLop = 402,
        Lionhead = 403,
        Angora = 404,
        Rex = 405,
        FlemishGiant = 406,
        Harlequin = 407,

        SyrianGolden = 500,
        WinterWhite = 501,
        Roborovski = 502,
        TeddyBear = 503,
        Panda = 504,
        Sapphire = 505,
        Campbells = 506,
    }

    // Every pet meter across all species. A species uses a subset; Health is always present.
    public enum PetMeter
    {
        Fullness = 0, Energy = 1, Comfort = 2, Cleanliness = 3, Health = 4,
        Exercise = 5, Bedding = 6, Water = 7, Calm = 8, Hay = 9, Litter = 10,
    }

    // Care verbs. A verb shared by several species keeps one ID; its effect is per species. FollowFinger (P4) is the
    // fish's together time: a finger traced along the glass, which the fish follows.
    public enum PetVerb
    {
        Feed = 0, Pet = 1, Wand = 2, Brush = 3, Nap = 4,
        Walk = 5, Fetch = 6, Rest = 7,
        Bowl = 8, Wheel = 9, FluffBedding = 10, GentleHold = 11,
        SprinkleFood = 12, WipeGlass = 13, WaterChange = 14,
        Hay = 15, Greens = 16, Groom = 17, FloorTime = 18, Litter = 19,
        FollowFinger = 20,
    }

    public enum PetMoment
    {
        Kneading = 0, Purring = 1, BringsToy = 2, ReunionGreeting = 3,
        CheekPouches = 4, SwimsToGlass = 5, Binky = 6,
    }

    // Main coat colours offered per breed. A breed that later drops a coat still decodes it
    // and renders its default coat instead.
    public enum PetCoat
    {
        Cream = 0, Ginger = 1, Gray = 2, Black = 3, White = 4, Brown = 5, Golden = 6, Silver = 7,
        Blue = 8, Seal = 9, Lilac = 10, Red = 11, Sable = 12, Tan = 13, Fawn = 14, Orange = 15,
        Yellow = 16, Purple = 17, Chocolate = 18, Tricolor = 19,
        // Palette coats (rare presents, Drops): any breed can wear one once the household has its palette.
        Bubblegum = 20, Mint = 21, Lavender = 22, Sky = 23, Sunset = 24,
        // The French Bulldog's brindle and the Shih Tzu's two-colour coats.
        Brindle = 25, GoldAndWhite = 26, BlackAndWhite = 27, LiverAndWhite = 28,
        // The garden gate's shiny coat: gold, for every pet of a breed the household has met a shiny one of (GardenGate).
        Shiny = 29,
    }

    // What a pet wears. The accent uses the baby outfit palette. Medal to Crystal are presents from the friends a pet meets
    // on its trips (PetTrips): any pet can wear one once the household has it, each in its own colours.
    public enum PetAccessory
    {
        None = 0, Collar = 1, Bandana = 2, Bow = 3, TankCastle = 4,
        Medal = 5, BellCollar = 6, Scarf = 7, WaterLily = 8, Sunglasses = 9, Garland = 10, LeafBow = 11, Pearls = 12, Crystal = 13,
    }

    // What a pet has on its head (docs/hats.md), besides what it wears round its neck. Saved by ID; append only.
    public enum PetHat
    {
        None = 0, PartyHat = 1, TopHat = 2, Propeller = 3, StarBand = 4, FlowerCrown = 5, StrawHat = 6, Sunflower = 7, Strawberry = 8,
        Beanie = 9, SantaHat = 10, Antlers = 11, Beret = 12, WizardHat = 13, Halo = 14, Unicorn = 15, Tiara = 16,
    }

    public enum PetStage { Young = 0, Grown = 1 }
    public enum BondTier { Acquainted = 0, Trusting = 1, BestFriends = 2 }
    public enum BreedUnlock { Free = 0, Earned = 1, Premium = 2 }
    public enum BreedArtTier { Recolor = 0, Overlay = 1, NewSilhouette = 2 }

    // The per-species goal ladder for earned breeds. The n-th earned breed of a species uses goal n.
    public enum EarnedGoal { FirstFullCareDay = 0, Bond40 = 1, RaisedToGrown = 2, SevenOnTimeCareDays = 3 }

    // How a pet answered care. A species with a care profile uses the ladder's answers too: too full, swatting the
    // toy away when grumpy, too poorly to play, bored of the same game, medicine and the vet, and a shy skill back.
    // Napping: no longer given (a napping pet used to sleep on through play); WokeUp: care during a hamster's or rabbit's
    // day nap wakes it gently, and the care goes ahead (CareRules.IsNapping: it stays up a while). NewTrick: a
    // dog's game of fetch taught it a trick (P3, DogTricks). IgnoredFlakes: a full fish leaves the extra flakes, which
    // cloud the water slightly (its overfeeding, P4).
    public enum PetCue
    {
        Content = 0, IgnoredFlakes = 1, TooFull = 2, PushesToyAway = 3, TooPoorly = 4, Bored = 5, MedicineTaken = 6,
        MedicineNotNow = 7, MedicineDone = 8, VetVisited = 9, VetAllClear = 10, SkillBack = 11, Napping = 12, NewTrick = 13,
        WokeUp = 14,
    }

    public static class PetIds
    {
        public const int BreedBlockSize = 100;

        public static bool IsDefined(Species species) => Enum.IsDefined(typeof(Species), species);
        public static bool IsDefined(PetBreed breed) => Enum.IsDefined(typeof(PetBreed), breed);

        public static int BreedBlockStart(Species species) => ((int)species + 1) * BreedBlockSize;

        // The species whose block holds this breed ID, whether or not the breed is defined yet.
        public static bool TrySpeciesOfBlock(int breedId, out Species species)
        {
            species = (Species)(breedId / BreedBlockSize - 1);
            return breedId >= BreedBlockSize && IsDefined(species);
        }

        public static Species SpeciesOf(PetBreed breed)
        {
            if (!IsDefined(breed) || !TrySpeciesOfBlock((int)breed, out var species))
                throw new ArgumentOutOfRangeException(nameof(breed));

            return species;
        }

        // Lowercase key used in product and special coat IDs, for example breed.dog.corgi.
        public static string Key(Species species)
        {
            switch (species)
            {
                case Species.Cat: return "cat";
                case Species.Dog: return "dog";
                case Species.Fish: return "fish";
                case Species.Rabbit: return "rabbit";
                case Species.Hamster: return "hamster";
                default: throw new ArgumentOutOfRangeException(nameof(species));
            }
        }

        public static string BreedProductId(Species species, string breedKey) => $"breed.{Key(species)}.{breedKey}";

        // Breed packs (docs/monetization.md): one per species, and one for every species.
        public const string AllBreedsPackProductId = "breedpack.all";

        public static string BreedPackProductId(Species species) => $"breedpack.{Key(species)}";

        // Store product IDs allow lowercase letters, digits, underscores and periods.
        public static bool IsIdSegment(string value)
        {
            if (string.IsNullOrEmpty(value))
                return false;

            foreach (var character in value)
            {
                if (!(character >= 'a' && character <= 'z') && !(character >= '0' && character <= '9') && character != '_')
                    return false;
            }

            return true;
        }

        // The special coat of a shiny pet: its own colour, with glitter around it (docs/garden-gate.md).
        public static string ShinyId(Species species) => $"coat.{Key(species)}.shiny";

        // A special coat is a named pattern for one species, for example coat.cat.tortoiseshell.
        public static bool IsSpecialCoatId(string id, Species species)
        {
            var prefix = $"coat.{Key(species)}.";
            return id != null && id.StartsWith(prefix, StringComparison.Ordinal) && IsIdSegment(id.Substring(prefix.Length));
        }
    }
}
