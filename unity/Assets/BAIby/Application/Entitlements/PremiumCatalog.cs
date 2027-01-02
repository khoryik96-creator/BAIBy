using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.Text;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

namespace BAIby.Application
{
    // The Premium shop's shelves, in tab order. Never saved.
    public enum ShopShelf { Helpers, Pets, Looks, Rooms, Bundles }

    // Bag: used up in the game and bought again.
    public enum ShopBilling { Once, Monthly, Bag }

    // How a card is drawn: a helper's machine, one breed's portrait, a few breeds, outfit colours, a pet in its wear, a
    // room or a few rooms, the Founder pack, more home rooms, a pet showing off a Showtime trick, the Big House, or a bag of food.
    public enum ShopArt { Helper, Breed, Breeds, Outfits, PetWear, Room, Rooms, Founder, Slots, Tricks, House, Food, Hats }

    public enum ShopOwnership { NotOwned, Owned, Included }

    // One thing in the Premium shop: a store product with its shelf, words, planned price and art.
    public sealed class PremiumOffer
    {
        public PremiumOffer(string productId, ShopShelf shelf, ShopArt art, string title, string line, int cents, ShopBilling billing,
            IEnumerable<string> inside, string tag = null)
        {
            ProductId = productId ?? throw new ArgumentNullException(nameof(productId));
            Shelf = shelf;
            Art = art;
            Title = title ?? throw new ArgumentNullException(nameof(title));
            Line = line ?? string.Empty;
            Cents = cents;
            Billing = billing;
            Inside = new List<string>(inside ?? Array.Empty<string>()).AsReadOnly();
            Tag = tag;
        }

        public string ProductId { get; }
        public ShopShelf Shelf { get; }
        public ShopArt Art { get; }
        public string Title { get; }
        // A few words under the title on its card.
        public string Line { get; }
        // The planned US price in cents (docs/monetization.md); the store shows the real local one.
        public int Cents { get; }
        public ShopBilling Billing { get; }
        public bool IsUsedUp => Billing == ShopBilling.Bag;
        // What it does or holds, one short line each, for the item's page.
        public IReadOnlyList<string> Inside { get; }
        // A small chip on the card ("Save $2.98", "Supporter"), or null.
        public string Tag { get; }

        public HelperKind? Helper { get; internal set; }
        public Species? Species { get; internal set; }
        // The hats in a pack.
        public IReadOnlyList<PetHat> Hats { get; internal set; } = Array.Empty<PetHat>();
        // A second species whose shelf it is on too.
        public Species? AlsoFor { get; internal set; }
        public IReadOnlyList<PetBreed> Breeds { get; internal set; } = Array.Empty<PetBreed>();
        public IReadOnlyList<Outfit> Outfits { get; internal set; } = Array.Empty<Outfit>();
        public IReadOnlyList<NurseryTheme> Rooms { get; internal set; } = Array.Empty<NurseryTheme>();

        public string Price => PremiumCatalog.Money(Cents);
        public string PriceLine => Billing == ShopBilling.Monthly ? Price + "/mo" : Price;
    }

    // The Premium shop's catalogue (docs/monetization.md): every product the game sells, on five shelves. Helpers are
    // monthly plans, royal pellets come in bags that are used up, and everything else is bought once and kept. Nothing here is random, timed or tied to a care flow, and the
    // shop opens only from Grown-ups behind the parental gate. What a household owns comes from its entitlements; a bundle
    // or pack also covers what it holds (the helper set its three helpers, a breed pack its breeds).
    public static class PremiumCatalog
    {
        public const int HelperCents = 299;
        public const int HelperSetCents = 599;
        public const int BreedCents = 199;
        public const int SpeciesPackCents = 499;
        public const int AllBreedsCents = 1499;
        public const int ShowtimeCents = 199;
        public const int BigHouseCents = 699;
        public const int PelletsCents = 199;
        public const int SpecialPelletsCents = 99;
        // An item page shows at most this many lines of what is inside.
        public const int MaxInside = 5;

        private static readonly Species[] PetShelfOrder = { Species.Cat, Species.Dog, Species.Rabbit, Species.Hamster, Species.Fish };

        private static PetCatalog builtFor;
        private static IReadOnlyList<PremiumOffer> built;

        // Every item, shelf by shelf, in the order the shop shows them.
        public static IReadOnlyList<PremiumOffer> Items(PetCatalog catalog)
        {
            catalog = catalog ?? PetCatalog.Default;
            if (ReferenceEquals(catalog, builtFor) && built != null)
                return built;
            built = Build(catalog);
            builtFor = catalog;
            return built;
        }

        // One shelf; on the Pets shelf, one species (all of them when species is null).
        public static IReadOnlyList<PremiumOffer> Shelf(PetCatalog catalog, ShopShelf shelf, Species? species = null)
        {
            var items = new List<PremiumOffer>();
            foreach (var item in Items(catalog))
                if (item.Shelf == shelf && (shelf != ShopShelf.Pets || species == null || item.Species == species || item.AlsoFor == species))
                    items.Add(item);
            return items.AsReadOnly();
        }

        // The species with premium breeds for sale, in shelf order.
        public static IReadOnlyList<Species> PetSpecies(PetCatalog catalog)
        {
            var species = new List<Species>();
            foreach (var kind in PetShelfOrder)
                foreach (var item in Items(catalog))
                    if (item.Shelf == ShopShelf.Pets && item.Species == kind)
                    {
                        species.Add(kind);
                        break;
                    }
            return species.AsReadOnly();
        }

        public static PremiumOffer Find(PetCatalog catalog, string productId)
        {
            foreach (var item in Items(catalog))
                if (item.ProductId == productId)
                    return item;
            return null;
        }

        public static ShopOwnership Ownership(IEntitlements entitlements, PremiumOffer item, PetCatalog catalog)
        {
            if (entitlements == null || item == null)
                return ShopOwnership.NotOwned;
            if (entitlements.Owns(item.ProductId))
                return ShopOwnership.Owned;
            if (IncludedIn(entitlements, item, catalog) != null)
                return ShopOwnership.Included;
            // A retired bundle the household bought (Every breed) still covers what it held.
            catalog = catalog ?? PetCatalog.Default;
            var everyBreed = entitlements.Owns(PetIds.AllBreedsPackProductId);
            if (everyBreed && item.Art == ShopArt.Breeds && item.ProductId != PetIds.AllBreedsPackProductId)
                return ShopOwnership.Included;
            if (item.Art == ShopArt.Breed && item.Breeds.Count == 1)
                foreach (var product in catalog.ProductsGranting(item.Breeds[0]))
                    if (product != item.ProductId && entitlements.Owns(product))
                        return ShopOwnership.Included;
            return ShopOwnership.NotOwned;
        }

        // The bundle or pack the household owns that already holds this item, or null.
        public static PremiumOffer IncludedIn(IEntitlements entitlements, PremiumOffer item, PetCatalog catalog)
        {
            if (entitlements == null || item == null)
                return null;
            catalog = catalog ?? PetCatalog.Default;
            // The Big House opens every place in the home, so two more rooms would add nothing.
            if (item.ProductId == ProductIds.HomeRooms2 && entitlements.Owns(ProductIds.BigHouse))
                return Find(catalog, ProductIds.BigHouse);
            if (item.Helper is HelperKind kind && kind != HelperKind.Rest && item.ProductId != ProductIds.HelperSet &&
                entitlements.Owns(ProductIds.HelperSet))
                return Find(catalog, ProductIds.HelperSet);
            if (item.Art == ShopArt.Breed && item.Breeds.Count == 1)
                foreach (var product in catalog.ProductsGranting(item.Breeds[0]))
                    if (product != item.ProductId && entitlements.Owns(product))
                        return Find(catalog, product);
            if (item.Art == ShopArt.Breeds && item.ProductId != PetIds.AllBreedsPackProductId &&
                entitlements.Owns(PetIds.AllBreedsPackProductId))
                return Find(catalog, PetIds.AllBreedsPackProductId);
            return null;
        }

        // Owned outright or through a bundle.
        public static bool IsOwned(IEntitlements entitlements, PremiumOffer item, PetCatalog catalog) =>
            Ownership(entitlements, item, catalog) != ShopOwnership.NotOwned;

        // What a bundle holds that is also sold on its own: the helper set's three helpers, a pack's breeds.
        public static IReadOnlyList<PremiumOffer> Parts(PremiumOffer item, PetCatalog catalog)
        {
            var parts = new List<PremiumOffer>();
            if (item == null)
                return parts.AsReadOnly();
            foreach (var other in Items(catalog))
            {
                if (item.ProductId == ProductIds.HelperSet && other.Helper is HelperKind kind && kind != HelperKind.Rest)
                    parts.Add(other);
                else if (item.Art == ShopArt.Breeds && other.Art == ShopArt.Breed && item.Breeds.Contains(other.Breeds[0]))
                    parts.Add(other);
            }

            return parts.AsReadOnly();
        }

        // A bundle's tag from what the store really charges ("Save 33%"), in any currency; null when it saves nothing or a
        // price isn't known. Any other tag ("New", "Supporter") stays as it is.
        public static string SavingTag(PremiumOffer item, PetCatalog catalog, Func<string, StorePrice> priceOf)
        {
            var parts = Parts(item, catalog);
            if (parts.Count == 0)
                return item?.Tag;
            var whole = priceOf(item.ProductId);
            var apart = 0m;
            foreach (var part in parts)
            {
                var price = priceOf(part.ProductId);
                if (price == null || whole == null)
                    return null;
                apart += price.Amount;
            }

            var percent = apart > 0 ? (int)((apart - whole.Amount) * 100 / apart) : 0;
            return percent > 0 ? $"Save {percent}%" : null;
        }

        // The single plans a household already pays for that this bundle holds too: they have to be stopped by hand in the
        // app store, or they are paid for twice.
        public static IReadOnlyList<PremiumOffer> PlansPaidTwice(IEntitlements entitlements, PremiumOffer item, PetCatalog catalog)
        {
            var twice = new List<PremiumOffer>();
            foreach (var part in Parts(item, catalog))
                if (part.Billing == ShopBilling.Monthly && entitlements != null && entitlements.Owns(part.ProductId))
                    twice.Add(part);
            return twice.AsReadOnly();
        }

        // "$2.99".
        public static string Money(int cents) => "$" + (cents / 100m).ToString("0.00", CultureInfo.InvariantCulture);

        // "DomesticShorthair" reads as "Domestic shorthair".
        public static string Words(string name)
        {
            var text = new StringBuilder(name.Length + 4);
            for (var i = 0; i < name.Length; i++)
            {
                var character = name[i];
                if (i > 0 && char.IsUpper(character))
                {
                    text.Append(' ');
                    character = char.ToLowerInvariant(character);
                }

                text.Append(character);
            }

            return text.ToString();
        }

        public static string SpeciesPlural(Species species)
        {
            switch (species)
            {
                case Species.Cat: return "Cats";
                case Species.Dog: return "Dogs";
                case Species.Rabbit: return "Rabbits";
                case Species.Hamster: return "Hamsters";
                case Species.Fish: return "Fish";
                default: return "Pets";
            }
        }

        private static string SpeciesWord(Species species) => species == Species.Fish ? "fish" : SpeciesPlural(species).ToLowerInvariant().TrimEnd('s');

        // Everything wrong with the catalogue: a product missing from the shop, sold twice, badly named or unpriced.
        public static IReadOnlyList<string> Problems(PetCatalog catalog)
        {
            catalog = catalog ?? PetCatalog.Default;
            var problems = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var known = new HashSet<string>(DeveloperUnlocks.Products(catalog), StringComparer.Ordinal);
            foreach (var item in Items(catalog))
            {
                if (!seen.Add(item.ProductId))
                    problems.Add($"{item.ProductId} is in the shop twice.");
                if (!ProductIds.IsKnownFamily(item.ProductId))
                    problems.Add($"{item.ProductId} is not a catalogue product ID.");
                if (!item.IsUsedUp && !known.Contains(item.ProductId))
                    problems.Add($"{item.ProductId} is not a product this build grants.");
                if (item.IsUsedUp && known.Contains(item.ProductId))
                    problems.Add($"{item.ProductId} is used up, so it can't be granted.");
                if (item.Cents <= 0)
                    problems.Add($"{item.ProductId} has no price.");
                if (string.IsNullOrWhiteSpace(item.Title) || item.Inside.Count == 0 || item.Inside.Count > MaxInside)
                    problems.Add($"{item.ProductId} needs a title and one to {MaxInside} lines of what is inside.");
                if ((item.Billing == ShopBilling.Monthly) != item.ProductId.StartsWith("helper.", StringComparison.Ordinal))
                    problems.Add($"{item.ProductId}: only helpers are monthly plans.");
            }

            foreach (var product in known)
            {
                var breed = BreedFor(catalog, product);
                if (!seen.Contains(product) && (breed == null || breed.AvailableNow) && !Retired(catalog, product))
                    problems.Add($"{product} is sold but not in the shop.");
            }

            return problems.AsReadOnly();
        }

        // A product no longer sold that still counts for a household that bought it: a premium cat or dog, their packs and
        // "Every breed" (they come from Pet Wish now, docs/gacha.md).
        public static bool Retired(PetCatalog catalog, string product)
        {
            catalog = catalog ?? PetCatalog.Default;
            if (product == PetIds.AllBreedsPackProductId || product == PetIds.BreedPackProductId(Species.Cat) ||
                product == PetIds.BreedPackProductId(Species.Dog))
                return true;
            var breed = BreedFor(catalog, product);
            return breed != null && PetWish.IsWish(breed.Breed);
        }

        private static BreedDefinition BreedFor(PetCatalog catalog, string product)
        {
            foreach (var breed in catalog.AllBreeds)
                if (breed?.ProductId == product)
                    return breed;
            return null;
        }

        private static IReadOnlyList<PremiumOffer> Build(PetCatalog catalog)
        {
            const string Care = "Hands-on care still earns all the stars and bond";
            const string Monthly = "Monthly plan · cancel any time in the app store";
            var items = new List<PremiumOffer>
            {
                new PremiumOffer(ProductIds.HelperFeeder, ShopShelf.Helpers, ShopArt.Helper, "Auto feeder", "Keeps the bowl filled",
                    HelperCents, ShopBilling.Monthly,
                    new[] { "Serves a meal when the hunger bar runs low", "Its feeder stands in every pet's room", Care, Monthly })
                { Helper = HelperKind.Feeder },
                new PremiumOffer(ProductIds.HelperPlay, ShopShelf.Helpers, ShopArt.Helper, "Ball launcher", "Plays when they're bored",
                    HelperCents, ShopBilling.Monthly,
                    new[] { "Cheers up the happy bar up to 3 times a day", "Puffs a ball now and then in the room", Care, Monthly })
                { Helper = HelperKind.Play },
                new PremiumOffer(ProductIds.HelperTidy, ShopShelf.Helpers, ShopArt.Helper, "Tidy robot", "Tidies and grooms",
                    HelperCents, ShopBilling.Monthly,
                    new[] { "Freshens the clean bar up to 3 times a day", "A full bath stays hands-on", Care, Monthly })
                { Helper = HelperKind.Tidy },
                new PremiumOffer(ProductIds.HelperRest, ShopShelf.Helpers, ShopArt.Helper, "Cosy bed", "Rests when they're tired",
                    HelperCents, ShopBilling.Monthly,
                    new[] { "Tops up energy up to 3 times a day, never at night", "A bed with a moon night light", Care, Monthly })
                { Helper = HelperKind.Rest },
            };

            // Bags of pellets, on the cats' and the dogs' shelf alike.
            items.Add(new PremiumOffer(ProductIds.RoyalPellets, ShopShelf.Pets, ShopArt.Food, "Royal pellets",
                $"{Pantry.BowlsPerBag} bowls for cats and dogs", PelletsCents, ShopBilling.Bag,
                new[]
                {
                    "Keeps a pet full 2x longer", "A royal day counts double for the crown",
                    "Used up as you feed · kept on this device",
                }, "Best")
            { Species = Species.Cat, AlsoFor = Species.Dog });
            items.Add(new PremiumOffer(ProductIds.SpecialPellets, ShopShelf.Pets, ShopArt.Food, "Special pellets",
                $"{Pantry.BowlsPerBag} bowls for cats and dogs", SpecialPelletsCents, ShopBilling.Bag,
                new[]
                {
                    "Keeps a pet full 1.5x longer", "The crown comes in 50 days, not 60",
                    "Used up as you feed · kept on this device",
                }, "New")
            { Species = Species.Cat, AlsoFor = Species.Dog });

            // Pets: each species' pack, its Showtime tricks (dogs and cats), then its premium breeds. Premium cats and dogs
            // come from Pet Wish (docs/gacha.md), so their breeds and packs are no longer sold: a household that bought one
            // keeps it, and their shelf holds the Showtime tricks.
            foreach (var species in PetShelfOrder)
            {
                var wished = species == Species.Cat || species == Species.Dog;
                var breeds = new List<BreedDefinition>();
                foreach (var breed in catalog.BreedsOf(species))
                    if (breed.Unlock == BreedUnlock.Premium && breed.ProductId != null && breed.AvailableNow && !PetWish.IsWish(breed.Breed))
                        breeds.Add(breed);
                if (breeds.Count == 0 && !wished)
                    continue;

                foreach (var pack in catalog.AllPacks)
                {
                    if (wished || pack?.ProductId == null || pack.Species != species)
                        continue;
                    var names = new List<string>();
                    foreach (var breed in pack.Breeds)
                        names.Add(Words(breed.ToString()));
                    var save = pack.Breeds.Count * BreedCents - SpeciesPackCents;
                    items.Add(new PremiumOffer(pack.ProductId, ShopShelf.Pets, ShopArt.Breeds, "Every " + SpeciesWord(species),
                        $"All {pack.Breeds.Count} premium {SpeciesPlural(species).ToLowerInvariant()}", SpeciesPackCents, ShopBilling.Once,
                        new[]
                        {
                            string.Join(", ", names), $"Adopt as many {SpeciesPlural(species).ToLowerInvariant()} as you like",
                            "Breeds added later are sold on their own", "Yours to keep",
                        }, save > 0 ? "Save " + Money(save) : null)
                    { Species = species, Breeds = pack.Breeds });
                }

                var showtime = PetProfile.ShowtimeProduct(species);
                if (showtime != null)
                {
                    var names = new List<string>();
                    foreach (var trick in PetProfile.TricksFor(species, true))
                        names.Add(trick.Name);
                    BreedDefinition face = null;
                    foreach (var breed in catalog.BreedsOf(species))
                        if (breed.Unlock == BreedUnlock.Free && breed.AvailableNow)
                        {
                            face = breed;
                            break;
                        }

                    items.Add(new PremiumOffer(showtime, ShopShelf.Pets, ShopArt.Tricks, "Showtime tricks",
                        $"{names.Count} new tricks for every {SpeciesWord(species)}", ShowtimeCents, ShopBilling.Once,
                        new[]
                        {
                            string.Join(", ", names), $"Teach them in Tricks, like every other trick",
                            $"For every {SpeciesWord(species)} in your home", "Yours to keep",
                        }, "New")
                    { Species = species, Breeds = face != null ? new[] { face.Breed } : Array.Empty<PetBreed>() });
                }

                foreach (var breed in breeds)
                {
                    var coats = new List<string>();
                    foreach (var coat in breed.Coats)
                        coats.Add(Words(coat.ToString()));
                    items.Add(new PremiumOffer(breed.ProductId, ShopShelf.Pets, ShopArt.Breed, Words(breed.Breed.ToString()),
                        "Premium " + SpeciesWord(species), BreedCents, ShopBilling.Once,
                        new[]
                        {
                            (coats.Count == 1 ? "Coat: " : "Coats: ") + string.Join(", ", coats),
                            $"Cared for like every other {SpeciesWord(species)}", "Adopt as many as you like", "Yours to keep",
                        })
                    { Species = species, Breeds = new[] { breed.Breed } });
                }
            }

            items.Add(new PremiumOffer(CosmeticCatalog.CozyKnits, ShopShelf.Looks, ShopArt.Outfits, "Cozy knits", "4 outfits and a beanie", 199,
                ShopBilling.Once, new[] { "Oatmeal, Berry, Moss and Fog knits", "A pom-pom beanie", "For every baby in the home", "Yours to keep" })
            { Outfits = new[] { Outfit.OatmealKnit, Outfit.BerryKnit, Outfit.MossKnit, Outfit.FogKnit } });
            items.Add(new PremiumOffer(CosmeticCatalog.GardenParty, ShopShelf.Looks, ShopArt.Outfits, "Garden party", "4 outfits and a sun hat",
                199, ShopBilling.Once,
                new[] { "Rosebud, Marigold, Garden mint and Bluebell", "A straw sun hat", "For every baby in the home", "Yours to keep" })
            { Outfits = new[] { Outfit.Rosebud, Outfit.Marigold, Outfit.GardenMint, Outfit.Bluebell } });
            items.Add(new PremiumOffer(CosmeticCatalog.CatBandanasBows, ShopShelf.Looks, ShopArt.PetWear, "Bandanas & bows", "For every cat",
                199, ShopBilling.Once,
                new[] { "A bandana and a bow for every cat", "Butter, Lilac and Terracotta colours", "The colours suit every pet's wear",
                    "Yours to keep" })
            { Species = Species.Cat, Outfits = new[] { Outfit.Butter, Outfit.Lilac, Outfit.Terracotta } });

            void Hats(string product, string title, string line, string first, string second, params PetHat[] hats) =>
                items.Add(new PremiumOffer(product, ShopShelf.Looks, ShopArt.Hats, title, line, 199, ShopBilling.Once,
                    new[] { first, second, "For every pet in your home", "Yours to keep" }, "New") { Hats = hats });
            Hats(CosmeticCatalog.PartyHats, "Party hats", "4 hats for any day", "Party hat and top hat", "Propeller cap and star boppers",
                PetHat.PartyHat, PetHat.TopHat, PetHat.Propeller, PetHat.StarBand);
            Hats(CosmeticCatalog.MagicHats, "Magic hats", "4 hats with a little magic", "Wizard hat and halo", "Unicorn horn and tiara",
                PetHat.WizardHat, PetHat.Halo, PetHat.Unicorn, PetHat.Tiara);
            Hats(CosmeticCatalog.GardenHats, "Garden hats", "4 hats for sunny days", "Flower crown and straw hat", "Sunflower and strawberry cap",
                PetHat.FlowerCrown, PetHat.StrawHat, PetHat.Sunflower, PetHat.Strawberry);
            Hats(CosmeticCatalog.WinterHats, "Winter hats", "4 hats for cold days", "Pom-pom beanie and Santa hat", "Antlers and beret",
                PetHat.Beanie, PetHat.SantaHat, PetHat.Antlers, PetHat.Beret);

            items.Add(new PremiumOffer(ProductIds.BigHouse, ShopShelf.Rooms, ShopArt.House, "The Big House", "One big room for all your pets",
                BigHouseCents, ShopBilling.Once,
                new[]
                {
                    $"Up to {BigHouse.Places} pets together (fish keep their tank)", "Dinner, play and nap time for everyone at once",
                    $"Room for {HouseholdRules.PetSlots} pets in your home", "Yours to keep",
                }, "New"));
            items.Add(new PremiumOffer(CosmeticCatalog.CloudNursery, ShopShelf.Rooms, ShopArt.Room, "Cloud nursery", "Sky blue with soft clouds",
                199, ShopBilling.Once, new[] { "Painted clouds and a cloud-white rug", "For the nursery and every pet room", "Yours to keep" })
            { Rooms = new[] { NurseryTheme.CloudNursery } });
            items.Add(new PremiumOffer(CosmeticCatalog.Starlight, ShopShelf.Rooms, ShopArt.Room, "Starlight", "Twilight and golden stars",
                199, ShopBilling.Once, new[] { "A sprinkle of golden stars and a lavender rug", "For the nursery and every pet room", "Yours to keep" })
            { Rooms = new[] { NurseryTheme.Starlight } });
            items.Add(new PremiumOffer(CosmeticCatalog.StorybookRooms, ShopShelf.Rooms, ShopArt.Rooms, "Storybook rooms", "3 painted rooms",
                299, ShopBilling.Once,
                new[] { "Rainy reading room", "Orchard cottage", "Tidepool studio", "For the nursery and every pet room", "Yours to keep" })
            { Rooms = new[] { NurseryTheme.RainyReadingRoom, NurseryTheme.OrchardCottage, NurseryTheme.TidepoolStudio } });
            items.Add(new PremiumOffer(ProductIds.HomeRooms2, ShopShelf.Rooms, ShopArt.Slots, "More rooms", "Room for 2 more", 299,
                ShopBilling.Once, new[] { "Two more rooms in your home, four in all", "A pet in each", "Yours to keep" }));

            var setSave = 3 * HelperCents - HelperSetCents;
            items.Add(new PremiumOffer(ProductIds.HelperSet, ShopShelf.Bundles, ShopArt.Helper, "Helper set", "Feeder, launcher and robot",
                HelperSetCents, ShopBilling.Monthly,
                new[] { "The auto feeder, ball launcher and tidy robot", "The cosy bed is sold on its own", Care, Monthly },
                "Save " + Money(setSave)));
            // "Every breed" held the premium cats and dogs, which now come from Pet Wish, so it is no longer sold; a household
            // that bought it keeps every breed in it.

            items.Add(new PremiumOffer(CosmeticCatalog.Founder, ShopShelf.Bundles, ShopArt.Founder, "Founder pack", "Support the game", 499,
                ShopBilling.Once,
                new[] { "The Fern & gold outfit", "The Golden hour room", "A Founder badge on your home", "Thank you for helping BAIby grow" },
                "Supporter")
            { Outfits = new[] { Outfit.FernGold }, Rooms = new[] { NurseryTheme.GoldenHour } });
            return items.AsReadOnly();
        }
    }
}
