using System;
using System.Collections.Generic;
using System.Linq;

namespace BAIby.Simulation
{
    // What a Star Shop item is. Saved by ID; append only.
    public enum ShopKind { Outfit = 0, PetColour = 1 }

    public sealed class ShopItem
    {
        public string Id { get; }
        public string Name { get; }
        public ShopKind Kind { get; }
        public Outfit Look { get; }
        public int Price { get; }
        public int Level { get; }

        public ShopItem(string id, string name, ShopKind kind, Outfit look, int price, int level)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Kind = kind;
            Look = look;
            Price = price > 0 ? price : throw new ArgumentOutOfRangeException(nameof(price));
            Level = Math.Max(1, level);
        }
    }

    public enum ShopResult { Bought, AlreadyOwned, NeedsLevel, NeedsStars, Unknown }

    // The Star Shop: stars earned through care buy free-game looks (never anything sold for money, which stays in
    // its packs). Each item has a price and the carer level that opens it, so there is always a next thing to save for.
    // Buying spends stars only; the carer level counts lifetime stars, so it never goes down.
    public static class StarShop
    {
        public static readonly IReadOnlyList<ShopItem> Items = new[]
        {
            new ShopItem("shop.wear-color.peach", "Peach collar colour", ShopKind.PetColour, Outfit.Peach, 30, 1),
            new ShopItem("shop.wear-color.seafoam", "Seafoam collar colour", ShopKind.PetColour, Outfit.Seafoam, 40, 2),
            new ShopItem("shop.outfit.cocoa", "Cocoa outfit", ShopKind.Outfit, Outfit.Cocoa, 60, 2),
            new ShopItem("shop.wear-color.plum", "Plum collar colour", ShopKind.PetColour, Outfit.Plum, 50, 3),
            new ShopItem("shop.outfit.cherry", "Cherry outfit", ShopKind.Outfit, Outfit.Cherry, 90, 4),
            new ShopItem("shop.wear-color.sunny", "Sunny collar colour", ShopKind.PetColour, Outfit.Sunny, 60, 4),
            new ShopItem("shop.outfit.denim", "Denim outfit", ShopKind.Outfit, Outfit.Denim, 120, 6),
        };

        public static ShopItem Find(string id) => Items.FirstOrDefault(item => item.Id == id);

        // The shop item that sells an outfit, if any.
        public static ShopItem ForOutfit(Outfit outfit) =>
            Items.FirstOrDefault(item => item.Kind == ShopKind.Outfit && item.Look == outfit);

        public static ShopItem ForPetColour(Outfit colour) =>
            Items.FirstOrDefault(item => item.Kind == ShopKind.PetColour && item.Look == colour);

        public static ShopResult Check(CarerProgress progress, IReadOnlyCollection<string> owned, string id)
        {
            var item = Find(id);
            if (item == null)
                return ShopResult.Unknown;
            if (owned != null && owned.Contains(id))
                return ShopResult.AlreadyOwned;
            if (progress.Level < item.Level)
                return ShopResult.NeedsLevel;
            if (progress.Stars < item.Price)
                return ShopResult.NeedsStars;
            return ShopResult.Bought;
        }

        // Spends the stars; the lifetime count (and so the level) is unchanged.
        public static (CarerProgress Progress, ShopResult Result) Buy(CarerProgress progress, IReadOnlyCollection<string> owned, string id)
        {
            if (progress == null)
                throw new ArgumentNullException(nameof(progress));
            var result = Check(progress, owned, id);
            if (result != ShopResult.Bought)
                return (progress, result);
            var item = Find(id);
            return (new CarerProgress(progress.Stars - item.Price, progress.LifetimeStars, progress.Day, progress.CareStarsToday,
                progress.Goals, progress.BonusTaken, progress.PlayStarsToday), ShopResult.Bought);
        }
    }
}
