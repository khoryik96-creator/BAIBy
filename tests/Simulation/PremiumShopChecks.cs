using System;
using System.Linq;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

// The Premium shop's catalogue: every product the game grants is on a shelf once, with a price and what is inside;
// helpers are the only monthly plans; and bundles and packs cover what they hold.
static class PremiumShopChecks
{
    public static void Run()
    {
        var catalog = PetCatalog.Default;
        var problems = PremiumCatalog.Problems(catalog);
        Ensure(problems.Count == 0, "the shop lists every product once: " + string.Join("; ", problems));
        foreach (ShopShelf shelf in Enum.GetValues(typeof(ShopShelf)))
            Ensure(PremiumCatalog.Shelf(catalog, shelf).Count > 0, shelf + " has something on it");
        Ensure(PremiumCatalog.Shelf(catalog, ShopShelf.Helpers).All(item => item.Billing == ShopBilling.Monthly && item.Helper != null),
            "helpers are monthly plans");
        Ensure(PremiumCatalog.PetSpecies(catalog).Count >= 4 && PremiumCatalog.PetSpecies(catalog)[0] == Species.Cat, "pets by species, cats first");
        foreach (var species in PremiumCatalog.PetSpecies(catalog))
        {
            var shelf = PremiumCatalog.Shelf(catalog, ShopShelf.Pets, species);
            // Premium cats and dogs come from Pet Wish (docs/gacha.md): their shelf is the royal pellets and the Showtime tricks.
            if (species == Species.Dog || species == Species.Cat)
            {
                Ensure(shelf.Count == 3 && shelf[0].ProductId == ProductIds.RoyalPellets && shelf[0].Price == "$1.99" && shelf[1].ProductId == ProductIds.SpecialPellets &&
                       shelf[1].Price == "$0.99" && shelf[2].Art == ShopArt.Tricks && shelf[2].Price == "$1.99",
                    species + ": only pellets and Showtime tricks, the breeds come from Pet Wish");
                continue;
            }

            Ensure(shelf[0].Art == ShopArt.Breeds && shelf.Skip(1).All(item => item.Art == ShopArt.Breed && item.Breeds.Count == 1),
                species + ": the pack first, then each breed");
            Ensure(shelf.Count <= 14, species + " fits one shelf");
        }

        var bags = PremiumCatalog.Items(catalog).Where(item => item.IsUsedUp).ToList();
        Ensure(bags.Count == 2 && bags.All(bag => bag.Billing == ShopBilling.Bag && bag.Line.StartsWith("30 ") && !DeveloperUnlocks.Products(catalog).Contains(bag.ProductId) &&
               PremiumCatalog.Ownership(new FakeEntitlements(ProductIds.HelperSet), bag, catalog) == ShopOwnership.NotOwned),
            "the two pellets are the only things that are used up");
        var hats = PremiumCatalog.Shelf(catalog, ShopShelf.Looks).Where(item => item.Art == ShopArt.Hats).ToList();
        Ensure(hats.Count == 4 && hats.All(pack => pack.Hats.Count == 4 && pack.Hats.All(hat => CosmeticCatalog.PackFor(CosmeticCatalog.HatId(hat)).ProductId == pack.ProductId)) &&
               hats.SelectMany(pack => pack.Hats).OrderBy(hat => (int)hat).SequenceEqual(Enum.GetValues(typeof(PetHat)).Cast<PetHat>().Skip(1)),
            "every hat is in one pack, and each pack holds what it shows");
        Ensure(PremiumCatalog.Money(299) == "$2.99" && PremiumCatalog.Money(1499) == "$14.99" &&
               PremiumCatalog.Find(catalog, ProductIds.HelperFeeder).PriceLine == "$2.99/mo", "prices read as dollars");
        Ensure(PremiumCatalog.Find(catalog, ProductIds.HelperSet).Tag == "Save $2.98", "the set shows its saving");

        var feeder = PremiumCatalog.Find(catalog, ProductIds.HelperFeeder);
        var bed = PremiumCatalog.Find(catalog, ProductIds.HelperRest);
        var none = new FakeEntitlements();
        Ensure(PremiumCatalog.Ownership(none, feeder, catalog) == ShopOwnership.NotOwned, "nothing owned at first");
        Ensure(PremiumCatalog.Ownership(new FakeEntitlements(ProductIds.HelperFeeder), feeder, catalog) == ShopOwnership.Owned, "owned outright");
        var set = new FakeEntitlements(ProductIds.HelperSet);
        Ensure(PremiumCatalog.Ownership(set, feeder, catalog) == ShopOwnership.Included &&
               PremiumCatalog.IncludedIn(set, feeder, catalog).ProductId == ProductIds.HelperSet &&
               PremiumCatalog.Ownership(set, bed, catalog) == ShopOwnership.NotOwned, "the set covers its three helpers, not the bed");

        var rabbits = PremiumCatalog.Shelf(catalog, ShopShelf.Pets, Species.Rabbit);
        var rabbitPack = rabbits[0];
        var angora = rabbits.First(item => item.Art == ShopArt.Breed && item.Breeds[0] == PetBreed.Angora);
        Ensure(PremiumCatalog.Ownership(new FakeEntitlements(rabbitPack.ProductId), angora, catalog) == ShopOwnership.Included,
            "the rabbit pack covers the Angora");
        var all = new FakeEntitlements(PetIds.AllBreedsPackProductId);
        Ensure(PremiumCatalog.Ownership(all, angora, catalog) == ShopOwnership.Included &&
               PremiumCatalog.Ownership(all, rabbitPack, catalog) == ShopOwnership.Included, "an old every-breed purchase covers breeds and packs");
        Ensure(PremiumCatalog.Words("BorderCollie") == "Border collie" && angora.Inside[0].StartsWith("Coats: "), "names read as words");

        // The premium cats and dogs, their packs and "Every breed" are retired: not in the shop, but still granted.
        foreach (var product in new[] { "breed.cat.ragdoll", "breed.dog.corgi", "breed.cat.persian", "breedpack.cat", "breedpack.dog",
                     PetIds.AllBreedsPackProductId })
            Ensure(PremiumCatalog.Find(catalog, product) == null && PremiumCatalog.Retired(catalog, product) &&
                   DeveloperUnlocks.Products(catalog).Contains(product), product + " is retired but still granted");
        Ensure(!PremiumCatalog.Retired(catalog, "breed.rabbit.angora") && !PremiumCatalog.Retired(catalog, "breedpack.rabbit"),
            "other species' breeds are still sold");
        Console.WriteLine("Premium shop checks passed.");
    }

    private static void Ensure(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException("Premium shop check failed: " + description);
    }
}
