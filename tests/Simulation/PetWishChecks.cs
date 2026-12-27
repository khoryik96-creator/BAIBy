using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

// Pet Wish (docs/gacha.md): the tiers, the shortlist rules, the welcome draw's odds, a pull's odds with the rate-up and
// both guarantees, duplicates unlocking coats and then sparkles, the sparkle exchange, and that a save draws the same
// next pet however often it is reloaded.
static class PetWishChecks
{
    private static readonly PetCatalog Catalog = PetCatalog.Default;

    public static void Run()
    {
        Tiers();
        Shortlist();
        Welcome();
        Odds();
        Pity();
        Skins();
        Exchange();
        SpendAtHome();
        Saves();
        Household();
        FreeWish();
        Console.WriteLine("Pet Wish checks passed.");
    }

    private static void Tiers()
    {
        var pool = PetWish.Pool(Catalog);
        int Count(WishTier tier) => pool.Count(b => PetWish.TierOf(b.Breed) == tier);
        Ensure(Count(WishTier.Rare) == 7 && Count(WishTier.Exotic) == 5 && Count(WishTier.SuperPremium) == 7,
            "7 Rare, 5 Exotic and 7 Super premium shipped (" + string.Join(",", pool.Select(b => b.Breed)) + ")");
        Ensure(pool.All(b => b.Species == Species.Cat || b.Species == Species.Dog), "cats and dogs only");
        Ensure(PetWish.TierOf(PetBreed.DomesticShorthair) == WishTier.Basic && PetWish.TierOf(PetBreed.MixedBreed) == WishTier.Basic &&
            !PetWish.IsWish(PetBreed.MixedBreed), "the starters are Basic");
        Ensure(PetWish.TierOf(PetBreed.Tabby) == null && PetWish.TierOf(PetBreed.Golden) == null && PetWish.TierOf(PetBreed.Koi) == null,
            "earned breeds and other species are not in the gacha");
        Ensure(PetWish.TierOf(PetBreed.Bengal) == WishTier.SuperPremium && PetWish.TierOf(PetBreed.Corgi) == WishTier.SuperPremium,
            "the Bengal and the Corgi are Super premium");
        Ensure(Catalog.AllBreeds.Where(b => b.Unlock == BreedUnlock.Premium && (b.Species == Species.Cat || b.Species == Species.Dog))
            .All(b => PetWish.IsWish(b.Breed)), "every premium cat and dog has a tier");
    }

    private static readonly PetBreed[] Good =
        { PetBreed.Corgi, PetBreed.Husky, PetBreed.Ragdoll, PetBreed.Poodle, PetBreed.Dachshund };

    private static void Shortlist()
    {
        Ensure(PetWish.ShortlistProblem(Catalog, Good) == null, "1 Super premium, 1 Exotic and 3 Rare is fine");
        Ensure(PetWish.ShortlistProblem(Catalog, Good.Take(4).ToArray()) != null, "four is too few");
        Ensure(PetWish.ShortlistProblem(Catalog, new[] { PetBreed.Corgi, PetBreed.Husky, PetBreed.Ragdoll, PetBreed.Poodle, PetBreed.Poodle }) != null,
            "no repeats");
        Ensure(PetWish.ShortlistProblem(Catalog, new[] { PetBreed.Corgi, PetBreed.Bengal, PetBreed.Ragdoll, PetBreed.Poodle, PetBreed.Dachshund }) != null,
            "two Super premiums");
        Ensure(PetWish.ShortlistProblem(Catalog, new[] { PetBreed.Corgi, PetBreed.Husky, PetBreed.Ragdoll, PetBreed.Poodle, PetBreed.Tabby }) != null,
            "an earned breed can't be shortlisted");
        Ensure(PetWish.ShortlistProblem(Catalog, null) != null, "no shortlist");
    }

    private static void Welcome()
    {
        var won = new Dictionary<WishTier, int>();
        const int runs = 20000;
        for (ulong seed = 1; seed <= runs; seed++)
        {
            var (record, breed) = PetWish.Welcome(WishRecord.Start(seed), Catalog, Good);
            var tier = PetWish.TierOf(breed).Value;
            won[tier] = won.TryGetValue(tier, out var n) ? n + 1 : 1;
            if (seed > 50)
                continue;
            Ensure(Good.Contains(breed) && record.WelcomeDone && record.CopiesOf(breed) == 1 && record.Copies.Count == 1,
                "the welcome gives one shortlisted pet");
            Ensure(record.WishList.Count == 4 && !record.WishList.Contains(breed) && record.WishList.All(Good.Contains),
                "the other four are the Wish list");
            Ensure(record.Pulls == 0 && record.SinceSuper == 0, "the welcome is not a pull");
            Ensure(Throws(() => PetWish.Welcome(record, Catalog, Good)), "one welcome per household");
            Ensure(PetWish.Welcome(WishRecord.Start(seed), Catalog, Good).Breed == breed, "the same seed welcomes the same pet");
        }

        Near(won[WishTier.SuperPremium], runs, .05, "welcome Super premium 5%");
        Near(won[WishTier.Exotic], runs, .15, "welcome Exotic 15%");
        Near(won[WishTier.Rare], runs, .80, "welcome Rares 80%");
        Ensure(Throws(() => PetWish.Welcome(WishRecord.Start(1), Catalog, Good.Take(3).ToArray())), "a bad shortlist throws");
    }

    private static void Odds()
    {
        // Many households, each pulling a few times, well clear of any guarantee.
        var tiers = new Dictionary<WishTier, int>();
        var breeds = new Dictionary<PetBreed, int>();
        var pulls = 0;
        for (ulong seed = 1; seed <= 6000; seed++)
        {
            var record = PetWish.Welcome(WishRecord.Start(seed), Catalog, Good).Record;
            for (var i = 0; i < 8; i++)
            {
                var (next, result) = PetWish.Pull(record, Catalog);
                record = next;
                pulls++;
                tiers[result.Tier] = tiers.TryGetValue(result.Tier, out var t) ? t + 1 : 1;
                breeds[result.Breed] = breeds.TryGetValue(result.Breed, out var b) ? b + 1 : 1;
            }
        }

        Near(tiers[WishTier.SuperPremium], pulls, .03, "Super premium 3%");
        Near(tiers[WishTier.Exotic], pulls, .17, "Exotic 17%");
        Near(tiers[WishTier.Rare], pulls, .80, "Rare 80%");

        // A household with exactly one Wish-listed Rare: that Rare takes half the Rare share.
        var listed = WishRecord.Restore(7, 0, 0, 0, null, 0, new[] { PetBreed.Poodle }, true);
        var poodles = 0;
        var rares = 0;
        for (ulong seed = 1; seed <= 20000; seed++)
        {
            var (_, result) = PetWish.Pull(WishRecord.Restore(seed, 0, 0, 0, null, 0, listed.WishList, true), Catalog);
            if (result.Tier != WishTier.Rare)
                continue;
            rares++;
            if (result.Breed == PetBreed.Poodle)
                poodles++;
        }

        Near(poodles, rares, .5, "a lone Wish-listed Rare gets half the Rare pulls");

        // Same save, same next pull.
        var saved = WishRecord.Restore(99, 17, 12, 3, new Dictionary<PetBreed, int> { [PetBreed.Corgi] = 2 }, 30, Good, true);
        var first = PetWish.Pull(saved, Catalog).Result;
        var again = PetWish.Pull(WishRecord.Restore(99, 17, 12, 3, new Dictionary<PetBreed, int> { [PetBreed.Corgi] = 2 }, 30, Good, true),
            Catalog).Result;
        Ensure(first.Breed == again.Breed && first.Tier == again.Tier, "reloading a save never changes the next pull");
        var ten = PetWish.PullTen(saved, Catalog);
        Ensure(ten.Results.Count == 10 && ten.Record.Pulls == 27 && ten.Results[0].Breed == first.Breed, "a ten-pull is ten pulls in order");
    }

    private static void Pity()
    {
        Ensure(PetWish.SuperChanceAfter(0) == 300 && PetWish.SuperChanceAfter(43) == 300, "3% until the 45th pull");
        Ensure(PetWish.SuperChanceAfter(44) == 900 && PetWish.SuperChanceAfter(45) == 1500, "then 6 points more a pull");
        Ensure(PetWish.SuperChanceAfter(59) == PetWish.Scale, "the 60th pull is a Super premium");

        var longest = 0;
        var longestRare = 0;
        var supers = 0;
        long total = 0;
        for (ulong seed = 1; seed <= 300; seed++)
        {
            var record = PetWish.Welcome(WishRecord.Start(seed), Catalog, Good).Record;
            var withoutSuper = 0;
            var withoutExotic = 0;
            for (var i = 0; i < 300; i++)
            {
                var (next, result) = PetWish.Pull(record, Catalog);
                Ensure(next.SinceSuper == (result.Tier == WishTier.SuperPremium ? 0 : record.SinceSuper + 1), "the Super premium counter");
                record = next;
                total++;
                withoutSuper = result.Tier == WishTier.SuperPremium ? 0 : withoutSuper + 1;
                withoutExotic = result.Tier >= WishTier.Exotic ? 0 : withoutExotic + 1;
                if (result.Tier == WishTier.SuperPremium)
                    supers++;
                longest = Math.Max(longest, withoutSuper);
                longestRare = Math.Max(longestRare, withoutExotic);
            }
        }

        Ensure(longest <= 59, "never 60 pulls without a Super premium (" + longest + ")");
        Ensure(longestRare <= 9, "never 10 pulls without an Exotic or better (" + longestRare + ")");
        var every = total / (double)supers;
        Ensure(every >= 20 && every <= 32, "a Super premium every 25 to 30 pulls or so (" + every.ToString("F1") + ")");

        var nearPity = WishRecord.Restore(5, 100, 59, 0, null, 0, null, true);
        Ensure(PetWish.Pull(nearPity, Catalog).Result.Tier == WishTier.SuperPremium && PetWish.SuperWithin(nearPity) == 1,
            "the hard guarantee");
        var exoticDue = WishRecord.Restore(5, 100, 0, 9, null, 0, null, true);
        Ensure(PetWish.Pull(exoticDue, Catalog).Result.Tier >= WishTier.Exotic && PetWish.ExoticWithin(exoticDue) == 1, "every 10th pull");
    }

    private static void Skins()
    {
        var poodle = Catalog.AllBreeds.Single(b => b.Breed == PetBreed.Poodle);
        Ensure(PetWish.SkinsUnlocked(0, 4) == 0 && PetWish.SkinsUnlocked(1, 4) == 1 && PetWish.SkinsUnlocked(5, 4) == 1 &&
            PetWish.SkinsUnlocked(6, 4) == 2 && PetWish.SkinsUnlocked(11, 4) == 3 && PetWish.SkinsUnlocked(99, 4) == 4,
            "every 5 duplicates unlock the next coat");
        var record = WishRecord.Restore(1, 0, 0, 0, new Dictionary<PetBreed, int> { [PetBreed.Poodle] = 1 }, 0, null, true);
        Ensure(PetWish.Skins(record, poodle).SequenceEqual(new[] { PetCoat.White }) && PetWish.CopiesToNextSkin(record, poodle) == 5,
            "a new pet has its basic coat only");

        // Pull until the household has drawn its Poodle five more times.
        var unlocked = new List<PetCoat>();
        var sparkles = 0;
        for (var i = 0; i < 20000 && record.CopiesOf(PetBreed.Poodle) < 30; i++)
        {
            var (next, result) = PetWish.Pull(record, Catalog);
            if (result.Breed == PetBreed.Poodle)
            {
                Ensure(!result.IsNew, "a Poodle again is a duplicate");
                if (result.NewSkin is PetCoat coat)
                    unlocked.Add(coat);
                sparkles += result.Sparkles;
            }

            record = next;
        }

        Ensure(unlocked.SequenceEqual(new[] { PetCoat.Black, PetCoat.Chocolate, PetCoat.Cream }),
            "the 6th, 11th and 16th Poodle unlock Black, Chocolate and Cream (" + string.Join(",", unlocked) + ")");
        Ensure(sparkles == (30 - 16) * PetWish.SparklesPerSpare, "every Poodle after the last coat pays 10 sparkles (" + sparkles + ")");
        Ensure(PetWish.Skins(record, poodle).Count == 4 && PetWish.CopiesToNextSkin(record, poodle) == 0, "every coat unlocked");

        // A one-coat breed's duplicates go straight to sparkles.
        var blue = WishRecord.Restore(1, 0, 0, 0, new Dictionary<PetBreed, int> { [PetBreed.RussianBlue] = 1 }, 0, null, true);
        var russian = Catalog.AllBreeds.Single(b => b.Breed == PetBreed.RussianBlue);
        Ensure(russian.Coats.Count == 1 && PetWish.CopiesToNextSkin(blue, russian) == 0, "the Russian Blue has one coat");
    }

    private static void Exchange()
    {
        var empty = WishRecord.Restore(1, 0, 0, 0, null, 99, null, true);
        Ensure(PetWish.Exchange(empty, Catalog, PetBreed.Poodle) == null, "99 sparkles can't buy a Rare");
        var rich = WishRecord.Restore(1, 0, 0, 0, null, 1000, null, true);
        var bought = PetWish.Exchange(rich, Catalog, PetBreed.Corgi).Value;
        Ensure(bought.Record.Owns(PetBreed.Corgi) && bought.Record.Sparkles == 400 && bought.Result.IsNew && bought.Result.Sparkles == -600,
            "600 sparkles buy a Super premium");
        var skin = PetWish.Exchange(bought.Record, Catalog, PetBreed.Corgi).Value;
        Ensure(skin.Result.NewSkin == PetCoat.Sable && skin.Record.Sparkles == 100 && skin.Record.CopiesOf(PetBreed.Corgi) == 6,
            "300 more buy its next coat");
        Ensure(PetWish.Exchange(skin.Record, Catalog, PetBreed.Corgi) == null, "too few sparkles for the third coat");
        var four = WishRecord.Restore(1, 0, 0, 0, new Dictionary<PetBreed, int> { [PetBreed.Corgi] = 5 }, 600, null, true);
        var corgi = Catalog.Get(PetBreed.Corgi);
        var early = PetWish.Exchange(four, Catalog, PetBreed.Corgi).Value.Record;
        Ensure(PetWish.Skins(early, corgi).Count == 2 && PetWish.CopiesToNextSkin(four, corgi) == 1 && PetWish.CopiesToNextSkin(early, corgi) == 1,
            "a bought coat leaves the repeats already found counting toward the one after it");
        var last = PetWish.Exchange(early, Catalog, PetBreed.Corgi).Value.Record;
        Ensure(PetWish.Skins(last, corgi).Count == 3 && last.Sparkles == 0 && PetWish.Offer(last, corgi) == null, "until it has them all");
        foreach (var breed in PetWish.Pool(Catalog))
        {
            var (price, coat) = PetWish.Offer(rich, breed).Value;
            var got = PetWish.Exchange(rich, Catalog, breed.Breed).Value;
            Ensure(coat == null && got.Result.IsNew && got.Record.Sparkles == 1000 - price && got.Record.CopiesOf(breed.Breed) == 1 &&
                   got.Record.Pulls == rich.Pulls && got.Record.SinceSuper == rich.SinceSuper && got.Record.SinceExotic == rich.SinceExotic,
                breed.Breed + " can be chosen for " + price + ", and no guarantee moves");
            Ensure(PetWish.Offer(got.Record, breed) is (int next, PetCoat second) ? next == price / 2 && second == breed.Coats[1] : breed.Coats.Count == 1,
                "then its next coat for half");
        }

        Ensure(PetWish.Offer(rich, Catalog.Get(PetBreed.Tabby)) == null, "an earned breed is never for sale");
        Ensure(PetWish.Exchange(rich, Catalog, PetBreed.Tabby) == null && PetWish.Exchange(rich, Catalog, PetBreed.MixedBreed) == null,
            "only Wish pets can be bought");
        var full = WishRecord.Restore(1, 0, 0, 0, new Dictionary<PetBreed, int> { [PetBreed.RussianBlue] = 3 }, 1000, null, true);
        Ensure(PetWish.Exchange(full, Catalog, PetBreed.RussianBlue) == null, "nothing left to buy for a pet with every coat");

        var odd = WishRecord.Restore(1, -5, 500, -2, new Dictionary<PetBreed, int> { [PetBreed.Tabby] = 4, [PetBreed.Corgi] = -1 }, -9,
            new[] { PetBreed.Koi, PetBreed.Corgi, PetBreed.Corgi }, false);
        Ensure(odd.Pulls == 0 && odd.SinceSuper == PetWish.HardPity - 1 && odd.SinceExotic == 0 && odd.Copies.Count == 0 && odd.Sparkles == 0 &&
            odd.WishList.SequenceEqual(new[] { PetBreed.Corgi }), "a restored record keeps only what makes sense");
        Ensure(WishRecord.Start(3).IsEmpty && !rich.IsEmpty, "a fresh record has nothing to save");
    }

    private static void Saves()
    {
        const string empty = "<household version=\"1\" active=\"1\"><companions>" +
            "<companion slot=\"1\" adopted=\"639028224000000000\" /></companions><celebrations /><keepsakes /></household>";
        var manifest = HouseholdManifestCodec.Decode(empty);
        Ensure(manifest.Wish == null && !HouseholdManifestCodec.Encode(manifest).Contains("<wish"), "nothing saved before the welcome");
        Ensure(!HouseholdManifestCodec.Encode(manifest.WithWish(WishRecord.Start(4))).Contains("<wish"), "a fresh record is not saved");

        var record = PetWish.PullTen(PetWish.Welcome(WishRecord.Start(18446744073709551000UL), Catalog, Good).Record, Catalog).Record;
        var payload = HouseholdManifestCodec.Encode(manifest.WithWish(record));
        var back = HouseholdManifestCodec.Decode(payload).Wish;
        Ensure(back != null && back.Seed == record.Seed && back.Pulls == 10 && back.SinceSuper == record.SinceSuper &&
            back.SinceExotic == record.SinceExotic && back.Sparkles == record.Sparkles && back.WelcomeDone &&
            back.WishList.SequenceEqual(record.WishList) && back.Copies.SequenceEqual(record.Copies), "the record round-trips: " + payload);
        Ensure(PetWish.Pull(back, Catalog).Result.Breed == PetWish.Pull(record, Catalog).Result.Breed, "and draws the same next pet");

        var wish = XElement.Parse(payload).Element("wish");
        wish.Add(new XElement("pet", new XAttribute("breed", 9999), new XAttribute("copies", 3)),
            new XElement("pet", new XAttribute("breed", (int)PetBreed.Tabby), new XAttribute("copies", 3)));
        wish.SetAttributeValue("pulls", "lots");
        wish.SetAttributeValue("list", "x 101 " + (int)PetBreed.Corgi);
        var odd = HouseholdManifestCodec.Decode(ReplaceWish(payload, wish)).Wish;
        Ensure(odd.Pulls == 0 && !odd.Owns(PetBreed.Tabby) && odd.Copies.Count == record.Copies.Count, "unknown breeds and bad numbers are dropped");
        Ensure(odd.WishList.All(PetWish.IsWish), "the Wish list keeps Wish breeds only");
        wish.SetAttributeValue("seed", "-1");
        Ensure(HouseholdManifestCodec.Decode(ReplaceWish(payload, wish)).Wish == null, "a record without a seed is not used");
    }

    // Rewrites how often the saved household has found a breed.
    private static void SetCopies(MemoryHouseholdStore store, PetBreed breed, int copies)
    {
        var root = XElement.Parse(store.ManifestPrimary);
        root.Element("wish").Elements("pet").Single(e => (int)e.Attribute("breed") == (int)breed).SetAttributeValue("copies", copies);
        store.ManifestPrimary = store.ManifestBackup = root.ToString(SaveOptions.DisableFormatting);
    }

    private static string ReplaceWish(string payload, XElement wish)
    {
        var root = XElement.Parse(payload);
        root.Element("wish").ReplaceWith(wish);
        return root.ToString(SaveOptions.DisableFormatting);
    }

    private static void Household()
    {
        var game = new BabySimulation(TimeSpan.FromDays(3), TimeSpan.FromHours(8), TimeSpan.FromDays(7), TimeSpan.FromDays(14));
        var pets = new PetSimulation();
        var now = new DateTimeOffset(2026, 3, 4, 9, 0, 0, TimeSpan.Zero);
        var store = new MemoryHouseholdStore();
        var household = new HouseholdSession(game, pets, store, () => now, null);
        household.AdoptPet("Biscuit", PetAppearance.Default(Catalog, PetBreed.MixedBreed));
        Ensure(!household.CanAdoptBreed(PetBreed.Corgi), "no Corgi yet");
        Ensure(household.PullWithStars(false).Status == WishPullStatus.NoWelcome, "pulls wait for the welcome");

        var won = household.WishWelcome(Good);
        Ensure(household.CanAdoptBreed(won) && household.Wish.WelcomeDone, "the welcomed pet can be adopted");
        var definition = Catalog.AllBreeds.Single(b => b.Breed == won);
        Ensure(household.CoatsFor(won).SequenceEqual(new[] { definition.DefaultCoat }), "in its basic coat only");
        Ensure(household.CoatsFor(PetBreed.MixedBreed).Count == 5, "a Basic breed keeps every coat");
        Ensure(household.IsWishOnly(won) && !household.IsWishOnly(PetBreed.MixedBreed) && !household.IsWishOnly(PetBreed.Tabby),
            "only a Wish breed not bought the old way is limited to its basic look");

        var reopened = new HouseholdSession(game, pets, store, () => now, null);
        Ensure(reopened.Wish.Seed == household.Wish.Seed && reopened.Wish.WelcomeDone && reopened.CanAdoptBreed(won),
            "the welcome is saved before it is shown");
        Ensure(Throws(() => reopened.WishWelcome(Good)), "and can't be drawn again");

        Ensure(reopened.PullWithStars(false).Status == WishPullStatus.NotEnoughStars, "a pull costs stars");
        var root = XElement.Parse(store.ManifestPrimary);
        root.Element("progress")?.Remove();
        root.Add(new XElement("progress", new XAttribute("stars", 1000), new XAttribute("lifetime", 1000),
            new XAttribute("day", PetCareDays.DayNumber(now)), new XAttribute("today", 0), new XAttribute("bonus", false),
            new XAttribute("goals", "")));
        store.ManifestPrimary = store.ManifestBackup = root.ToString(SaveOptions.DisableFormatting);
        var rich = new HouseholdSession(game, pets, store, () => now, null);
        Ensure(rich.Progress.Stars == 1000, "a household with 1000 stars");
        var one = rich.PullWithStars(false);
        Ensure(one.Status == WishPullStatus.Done && one.Results.Count == 1 && rich.Progress.Stars == 950 && rich.Wish.Pulls == 1,
            "one pull for 50 stars");
        var ten = rich.PullWithStars(true);
        Ensure(ten.Status == WishPullStatus.Done && ten.Results.Count == 10 && rich.Progress.Stars == 500 && rich.Wish.Pulls == 11,
            "ten pulls for 450");
        Ensure(ten.Results.Any(r => r.Tier >= WishTier.Exotic), "a ten-pull has an Exotic or better");

        var after = new HouseholdSession(game, pets, store, () => now, null);
        Ensure(after.Progress.Stars == 500 && after.Wish.Pulls == 11 && after.Wish.Copies.SequenceEqual(rich.Wish.Copies),
            "pulls and stars are saved together");

        store.FailManifestWrites = true;
        Ensure(Throws(() => after.PullWithStars(false)) && after.Progress.Stars == 500 && after.Wish.Pulls == 11,
            "a pull that can't be saved takes nothing and gives nothing");
        store.FailManifestWrites = false;

        // The welcomed pet comes home in its basic coat and can change into another once finding it again has unlocked it.
        var basic = PetAppearance.Default(Catalog, won).WithAccessory(PetAccessory.None);
        var second = definition.Coats[1];
        var pet = after.AdoptPet("Truffle", basic);
        Ensure(after.CoatChoices(pet.Slot).SequenceEqual(new[] { definition.DefaultCoat }), "one coat to choose from");
        Ensure(Throws(() => after.SetPetAppearance(pet.Slot, basic.WithCoat(second))), "a coat not found yet can't be put on");
        SetCopies(store, won, 1 + PetWish.CopiesPerSkin);
        var found = new HouseholdSession(game, pets, store, () => now, null);
        Ensure(found.CoatChoices(pet.Slot).SequenceEqual(definition.Coats.Take(2)), "five more finds unlock the next coat");
        found.SetPetAppearance(pet.Slot, basic.WithCoat(second));
        var dressed = new HouseholdSession(game, pets, store, () => now, null).Companions.Single(c => c.Slot == pet.Slot);
        Ensure(dressed.PetState.Appearance.Coat == second, "and the pet at home keeps it on");
    }

    // The sparkle page's side of it: what the household is offered, that it is saved, and that nothing is sold twice.
    private static void SpendAtHome()
    {
        var game = new BabySimulation(TimeSpan.FromDays(3), TimeSpan.FromHours(8), TimeSpan.FromDays(7), TimeSpan.FromDays(14));
        var pets = new PetSimulation();
        var now = new DateTimeOffset(2026, 3, 4, 9, 0, 0, TimeSpan.Zero);
        var store = new MemoryHouseholdStore();
        new HouseholdSession(game, pets, store, () => now, null).AdoptPet("Biscuit", PetAppearance.Default(Catalog, PetBreed.MixedBreed));
        store.ManifestPrimary = store.ManifestBackup = HouseholdManifestCodec.Encode(HouseholdManifestCodec.Decode(store.ManifestPrimary)
            .WithWish(WishRecord.Restore(5, 0, 0, 0, null, 1000, null, true)));
        var home = new HouseholdSession(game, pets, store, () => now, null);
        Ensure(home.SparkleOffer(PetBreed.Corgi) == (600, null) && home.SparkleOffer(PetBreed.MixedBreed) == null && !home.CanAdoptBreed(PetBreed.Corgi),
            "a Corgi can be chosen");
        store.FailManifestWrites = true;
        Ensure(Throws(() => home.ExchangeSparkles(PetBreed.Corgi)) && home.Wish.Sparkles == 1000 && !home.Wish.Owns(PetBreed.Corgi),
            "a choice that can't be saved costs nothing");
        store.FailManifestWrites = false;
        Ensure(home.ExchangeSparkles(PetBreed.Corgi).IsNew && home.CanAdoptBreed(PetBreed.Corgi) && home.CoatsFor(PetBreed.Corgi).Count == 1,
            "it can come home, in its basic coat");
        home = new HouseholdSession(game, pets, store, () => now, null);
        Ensure(home.Wish.Sparkles == 400 && home.SparkleOffer(PetBreed.Corgi) == (300, PetCoat.Sable), "and is saved; its next coat is half the price");
        Ensure(home.ExchangeSparkles(PetBreed.Corgi).NewSkin == PetCoat.Sable && home.CoatsFor(PetBreed.Corgi).Contains(PetCoat.Sable) &&
               home.Wish.Sparkles == 100 && home.ExchangeSparkles(PetBreed.Corgi) == null && home.Wish.Sparkles == 100, "the coat is there to wear");

        var owner = new HouseholdSession(game, pets, store, () => now, new FakeEntitlements(Catalog.ProductsGranting(PetBreed.Poodle).First()));
        Ensure(owner.CoatsFor(PetBreed.Poodle).Count == 4 && owner.SparkleOffer(PetBreed.Poodle) == null &&
               owner.ExchangeSparkles(PetBreed.Poodle) == null && owner.Wish.Sparkles == 100, "a breed owned the old way has it all: nothing is sold");
    }

    private static void FreeWish()
    {
        Ensure(PetWish.FreeWishes(WishRecord.Start(1), 100) == 0, "no free wish before the welcome");
        var welcomed = PetWish.Welcome(WishRecord.Start(1), Catalog, Good).Record;
        Ensure(PetWish.FreeWishes(welcomed, 100) == 1, "one free wish right after the welcome");
        var used = PetWish.PullFree(welcomed, Catalog, 100).Value.Record;
        Ensure(used.Pulls == welcomed.Pulls + 1 && PetWish.FreeWishes(used, 100) == 0 && PetWish.PullFree(used, Catalog, 100) == null,
            "one a day");
        Ensure(PetWish.FreeWishes(used, 101) == 1 && PetWish.FreeWishes(used, 102) == 2 && PetWish.FreeWishes(used, 103) == 3 &&
            PetWish.FreeWishes(used, 130) == PetWish.FreeWishBank, "missed days wait, up to 3");
        var banked = PetWish.PullFree(used, Catalog, 110).Value.Record;
        Ensure(PetWish.FreeWishes(banked, 110) == 2, "using one of three leaves two");
        var saved = HouseholdManifestCodec.Decode(HouseholdManifestCodec.Encode(HouseholdManifestCodec.Decode(
            "<household version=\"1\" active=\"1\"><companions><companion slot=\"1\" adopted=\"639028224000000000\" /></companions><celebrations /><keepsakes /></household>").WithWish(banked))).Wish;
        Ensure(saved.FreeDay == 110 && saved.FreeBank == 2, "the free-wish bank is saved");

        var game = new BabySimulation(TimeSpan.FromDays(3), TimeSpan.FromHours(8), TimeSpan.FromDays(7), TimeSpan.FromDays(14));
        var pets = new PetSimulation();
        var now = new DateTimeOffset(2026, 3, 4, 9, 0, 0, TimeSpan.Zero);
        var store = new MemoryHouseholdStore();
        var household = new HouseholdSession(game, pets, store, () => now, null);
        household.AdoptPet("Biscuit", PetAppearance.Default(Catalog, PetBreed.MixedBreed));
        Ensure(household.FreeWishes == 0 && household.PullFree().Status == WishPullStatus.NoWelcome, "free wishes wait for the welcome");
        household.WishWelcome(Good);
        var free = household.PullFree();
        Ensure(free.Status == WishPullStatus.Done && free.Results.Count == 1 && household.Progress.Stars == 0 && household.FreeWishes == 0,
            "a free wish costs no stars");
        Ensure(household.PullFree().Status == WishPullStatus.NoFreeWish, "and the next waits for tomorrow");
        now = now.AddDays(1);
        var tomorrow = new HouseholdSession(game, pets, store, () => now, null);
        Ensure(tomorrow.FreeWishes == 1 && tomorrow.Wish.Pulls == 1, "a new free wish the next day, and the first is saved");
    }

    private static void Near(int count, int of, double expected, string description)
    {
        var share = count / (double)of;
        var tolerance = Math.Max(.006, expected * .12);
        Ensure(Math.Abs(share - expected) <= tolerance, description + " (" + share.ToString("P2") + ")");
    }

    private static bool Throws(Action action)
    {
        try
        {
            action();
            return false;
        }
        catch (Exception)
        {
            return true;
        }
    }

    private static void Ensure(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException("Pet Wish check failed: " + description);
    }
}
