using System;
using System.Collections.Generic;
using System.Linq;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

// The garden gate (docs/garden-gate.md): who comes and when, treats, the friends book, the shiny coat, and the save.
static class GateChecks
{
    private static readonly DateTimeOffset Start = new DateTimeOffset(2026, 1, 1, 20, 0, 0, TimeSpan.Zero);
    private static readonly PetCatalog Catalog = PetCatalog.Default;
    private static readonly PetBreed[] Home = { PetBreed.Tabby, PetBreed.Corgi };
    private static readonly PetAppearance Ginger = new PetAppearance(PetBreed.DomesticShorthair, PetCoat.Ginger, null,
        PetAccessory.Collar, Outfit.Sky);

    public static void Run()
    {
        CheckArrivals();
        CheckWho();
        CheckTreats();
        CheckHousehold();
        CheckWishPet();
        CheckSave();
        CheckPace();
        Console.WriteLine("Garden gate checks passed.");
    }

    private static GateRecord Come(GateRecord gate, DateTimeOffset now, bool wishes = true, int strongest = 500) =>
        GardenGate.Arrive(gate, Catalog, Home, strongest, wishes, Start.UtcTicks, now.UtcTicks);

    private static void CheckArrivals()
    {
        var gate = GateRecord.Start(77);
        Ensure(Come(gate, Start.AddHours(7.9)).Waiting.Count == 0, "nobody comes before eight hours");
        Ensure(GardenGate.NextAt(gate, Start.UtcTicks) == Start.AddHours(8).UtcTicks, "the first comes eight hours after the first pet");
        var one = Come(gate, Start.AddHours(9));
        Ensure(one.Waiting.Count == 1 && one.Count == 1 && GardenGate.NextAt(one, 0) == Start.AddHours(16).UtcTicks, "then one every eight hours");
        Ensure(Come(one, Start.AddHours(10)) == one, "nothing changes in between");
        var full = Come(one, Start.AddDays(30));
        Ensure(full.Waiting.Count == 3 && full.Count == 3 && GardenGate.NextAt(full, 0) == null && Come(full, Start.AddDays(60)) == full,
            "three wait, for as long as it takes, and nobody else comes");
        Ensure(Same(full.Waiting[0], one.Waiting[0]), "who came first is still there");
        var met = GardenGate.Meet(full, 1, Start.AddDays(31).UtcTicks);
        Ensure(met.Waiting.Count == 2 && Same(met.Waiting[1], full.Waiting[2]) && Come(met, Start.AddDays(31).AddHours(7)).Waiting.Count == 2 &&
               Come(met, Start.AddDays(31).AddHours(8)).Waiting.Count == 3, "a full gate's next one sets out when there is room");
        var again = Come(Come(gate, Start.AddHours(8)), Start.AddHours(16));
        Ensure(Same(again.Waiting[0], one.Waiting[0]) && Same(again.Waiting[1], full.Waiting[1]), "looking often or once, the same ones come");
        var back = Come(one, Start.AddHours(-20));
        Ensure(back.Waiting.Count == 1 && GardenGate.NextAt(back, 0) == Start.AddHours(-12).UtcTicks, "a clock set back only starts the wait again");
        Ensure(Come(gate.Earlier(24, Start.UtcTicks), Start).Waiting.Count == 3, "a skipped day brings them all");
    }

    private static bool Same(GateVisitor a, GateVisitor b) => a.Breed == b.Breed && a.Coat == b.Coat && a.Gifts.Equals(b.Gifts);

    // Who comes, over many visitors: the shares promised in the doc.
    private static void CheckWho()
    {
        const int visitors = 30000;
        (Dictionary<WishTier, int> Tiers, int Home, int Shiny, int Longest) Count(int strongest, bool wishes)
        {
            var tiers = new Dictionary<WishTier, int> { [WishTier.Basic] = 0, [WishTier.Rare] = 0, [WishTier.Exotic] = 0, [WishTier.SuperPremium] = 0 };
            int home = 0, shiny = 0, since = 0, longest = 0;
            var gate = GateRecord.Start(4242);
            var now = Start;
            for (var i = 0; i < visitors; i++)
            {
                now = now.AddHours(8);
                gate = GardenGate.Arrive(gate, Catalog, new[] { PetBreed.WinterWhite }, strongest, wishes, Start.UtcTicks, now.UtcTicks);
                var visitor = gate.Waiting.Single();
                Ensure(Catalog.Get(visitor.Breed).AvailableNow && Catalog.Get(visitor.Breed).OffersCoat(visitor.Coat), "every visitor can be drawn");
                Ensure(visitor.IsShiny || !PetWish.IsWish(visitor.Breed) || visitor.Coat == Catalog.Get(visitor.Breed).Coats[0], "a Wish pet comes in its first coat");
                Ensure(!visitor.IsShiny || visitor.Breed != PetBreed.StreetCat, "a street cat keeps its own coat");
                if (visitor.Breed == PetBreed.WinterWhite)
                    home++;
                else
                    tiers[visitor.Tier]++;
                since = visitor.IsShiny ? 0 : since + 1;
                longest = Math.Max(longest, since);
                shiny += visitor.IsShiny ? 1 : 0;
                gate = new GateRecord(gate.Seed, gate.Count, gate.SinceShiny, gate.LastAt, null, null);
            }

            return (tiers, home, shiny, longest);
        }

        void Near(int count, double share, string what) =>
            Ensure(Math.Abs(count - share * visitors) < 4 * Math.Sqrt(share * visitors) + 1, $"{what}: {count} in {visitors}");
        var small = Count(0, true);
        Near(small.Home, 0.4, "a breed that lives here");
        Near(small.Tiers[WishTier.Rare], 0.6 * 0.08, "Rare for a small number");
        Near(small.Tiers[WishTier.Exotic], 0.6 * 0.02, "Exotic for a small number");
        Near(small.Tiers[WishTier.SuperPremium], 0.6 * 0.005, "Super premium for a small number");
        Ensure(small.Longest < GardenGate.ShinyWithin && small.Shiny > visitors / 128.0 && small.Shiny < visitors / 85.0,
            $"about one in 128 is shiny, and one within 200: {small.Shiny}, {small.Longest}");
        var big = Count(PawPower.MaxPower, true);
        Near(big.Tiers[WishTier.Rare], 0.6 * 0.16, "Rare at the top");
        Near(big.Tiers[WishTier.Exotic], 0.6 * 0.06, "Exotic at the top");
        Near(big.Tiers[WishTier.SuperPremium], 0.6 * 0.02, "Super premium at the top");
        var early = Count(0, false);
        Ensure(early.Tiers[WishTier.Rare] + early.Tiers[WishTier.Exotic] + early.Tiers[WishTier.SuperPremium] == 0, "no Wish pet comes before Pet Wish");
        Ensure(GardenGate.Book(Catalog).Count >= 29 && GardenGate.Book(Catalog).Distinct().Count() == GardenGate.Book(Catalog).Count, "the book has every cat and dog");
    }

    private static void CheckTreats()
    {
        var gifts = new BirthGifts(7, 3, 3);
        Ensure(GardenGate.TreatRaises(gifts) == PetStat.Energy && GardenGate.Treated(gifts).Equals(new BirthGifts(7, 4, 3)), "a treat raises the smallest gift");
        var total = 0;
        for (gifts = new BirthGifts(0, 0, 0); !gifts.IsPerfect; gifts = GardenGate.Treated(gifts))
        {
            var cost = GardenGate.TreatCost(gifts);
            Ensure(cost > 0 && GardenGate.TreatCost(GardenGate.Treated(gifts)) >= cost || GardenGate.Treated(gifts).IsPerfect, "the closer, the more");
            total += cost;
        }

        Ensure(total == 15 + 10 + 15 + 15 + 16 && GardenGate.TreatCost(gifts) == 0, "every pet can become perfect: " + total);
        var friend = new Dictionary<PetBreed, GateFriend> { [PetBreed.Tabby] = new GateFriend(4, default, false, 2) };
        var gate = new GateRecord(1, 4, 4, null, null, friend);
        Ensure(GardenGate.Pay(gate, PetBreed.Tabby, new BirthGifts(6, 6, 6)).FriendOf(PetBreed.Tabby).Treats == 0 &&
               GardenGate.Pay(gate, PetBreed.Tabby, new BirthGifts(7, 7, 7)) == null && GardenGate.Pay(gate, PetBreed.Corgi, default) == null &&
               GardenGate.Pay(gate, PetBreed.Tabby, new BirthGifts(10, 10, 10)) == null, "treats are paid by breed, and only when there are enough");
    }

    private static HouseholdSession Open(IHouseholdStore store, Func<DateTimeOffset> now) =>
        new HouseholdSession(new BabySimulation(TimeSpan.FromDays(3), TimeSpan.FromHours(4), TimeSpan.FromDays(7), TimeSpan.FromDays(12)),
            new PetSimulation(), store, now, null);

    // A home whose gate has these waiting.
    private static HouseholdSession With(MemoryHouseholdStore store, Func<DateTimeOffset> now, bool welcomed, params GateVisitor[] visitors)
    {
        var manifest = HouseholdManifestCodec.Decode(store.ManifestPrimary);
        if (welcomed)
            manifest = manifest.WithWish(WishRecord.Restore(5, 0, 0, 0, null, 0, null, true));
        store.ManifestPrimary = HouseholdManifestCodec.Encode(manifest.WithGate(new GateRecord(9, 3, 3, now().UtcTicks, visitors, manifest.Gate?.Friends)));
        return Open(store, now);
    }

    private static void CheckHousehold()
    {
        var now = Start;
        var store = new MemoryHouseholdStore();
        var household = Open(store, () => now);
        Ensure(!household.SettleGate() && !household.GateOpen && household.NextVisitorAt == null, "nobody comes to an empty home");
        var pip = household.AdoptPet("Pip", Ginger).Slot;
        Ensure(household.GateOpen && !household.SettleGate() && household.NextVisitorAt == now.AddHours(8), "the first is on its way");
        now = now.AddHours(8);
        Ensure(household.SettleGate() && household.Gate.Waiting.Count == 1 && !household.SettleGate(), "and comes");
        var shadow = household.Gate.Waiting[0];
        household = Open(store, () => now);
        Ensure(Same(household.Gate.Waiting.Single(), shadow), "it is saved before anybody sees it");

        // One of Pip's own kind, with a treat for Pip; and a Siamese that can then move in, the best of the two that came.
        household = With(store, () => now, false, new GateVisitor(PetBreed.DomesticShorthair, PetCoat.Gray, new BirthGifts(1, 2, 3)),
            new GateVisitor(PetBreed.Siamese, PetCoat.Seal, new BirthGifts(10, 10, 9)), new GateVisitor(PetBreed.Siamese, PetCoat.Blue, new BirthGifts(0, 0, 1)));
        Ensure(!household.CanAdoptBreed(PetBreed.Siamese) && household.TreatOf(pip).Have == 0 && !household.GiveTreat(pip), "no treats yet");
        var own = household.MeetVisitor(0);
        Ensure(own.IsNew && !own.Unlocked && own.Treats == 1 && own.Wish == null && household.TreatOf(pip).Have == 1, "one of Pip's kind leaves a treat for Pip");
        var siamese = household.MeetVisitor(0);
        Ensure(siamese.Unlocked && siamese.IsNew && household.CanAdoptBreed(PetBreed.Siamese) && household.IsBreedUnlocked(PetBreed.Siamese),
            "a kind that came can live here");
        var second = household.MeetVisitor(0);
        Ensure(!second.IsNew && !second.Unlocked && household.Gate.FriendOf(PetBreed.Siamese).Met == 2 &&
               household.Gate.FriendOf(PetBreed.Siamese).Best.Total == 29 && household.MeetVisitor(0) == null, "the book keeps the best");

        household = Open(store, () => now);
        var before = household.PawOf(pip);
        var treat = household.TreatOf(pip);
        if (treat.Cost == 1)
        {
            Ensure(treat.CanGive && household.GiveTreat(pip) && household.PawOf(pip).Gifts.Total == before.Gifts.Total + 1 &&
                   household.PawOf(pip).Power == treat.Power && treat.Power > before.Power && household.TreatOf(pip).Have == 0, "a treat makes a gift grow");
        }

        var grown = household.PawOf(pip).Gifts;
        household = Open(store, () => now);
        Ensure(household.PawOf(pip).Gifts.Equals(grown), "and it stays grown");
        var mei = household.AdoptPet("Mei", new PetAppearance(PetBreed.Siamese, PetCoat.Seal, null, PetAccessory.None, Outfit.Sky)).Slot;
        Ensure(household.PawOf(mei).Gifts.Total >= 29, "the best that came is the one that moves in");
        household = Open(store, () => now);
        Ensure(household.PawOf(mei).Gifts.Total >= 29 && household.PawOf(mei).Level == 1, "and is the same one after a reload");
        household.SayGoodbye(mei);
        now = now.AddMinutes(3);
        Ensure(household.AdoptPet("Tig", Ginger).Slot == mei && !household.PawOf(mei).Gifts.Equals(new BirthGifts(10, 10, 9)), "the next pet in that room has its own");

        // Shiny: the coat is every pet's of that breed, and nobody else's.
        household = With(store, () => now, false, new GateVisitor(PetBreed.DomesticShorthair, PetCoat.Shiny, new BirthGifts(5, 5, 5)));
        Ensure(!household.CanShine(pip), "no glitter before a shiny one comes");
        var look = household.PreviewPetState(pip).Appearance.WithCoat(PetCoat.Shiny);
        Throws(() => household.SetPetAppearance(pip, look), "and it can't be put on");
        var shiny = household.MeetVisitor(0);
        Ensure(shiny.ShinyCoat && shiny.Treats == GardenGate.ShinyTreats && household.CanShine(pip) && !household.CoatChoices(pip).Contains(PetCoat.Shiny), "a shiny one gives its breed the glitter");
        Ensure(household.HomecomingCoats(PetBreed.DomesticShorthair).Contains(PetCoat.Shiny) && !household.HomecomingCoats(PetBreed.Siamese).Contains(PetCoat.Shiny),
            "and to the next of its breed that moves in");
        Throws(() => household.AdoptPet("Goldie", new PetAppearance(PetBreed.Siamese, PetCoat.Shiny, null, PetAccessory.None, Outfit.Sky)),
            "but to no other breed");
        household.SetPetAppearance(pip, look);
        var worn = Open(store, () => now).PreviewPetState(pip).Appearance;
        Ensure(worn.IsShiny && worn.Coat == PetCoat.Ginger && look.Coat == PetCoat.Ginger, "which is saved, and leaves the pet its own colour");
        household.SetPetAppearance(pip, worn.WithShiny(false));
        Ensure(!household.PreviewPetState(pip).Appearance.IsShiny && household.PreviewPetState(pip).Appearance.Coat == PetCoat.Ginger, "and comes off again");
        household.SayGoodbye(pip);
        pip = household.AdoptPet("Star", new PetAppearance(PetBreed.DomesticShorthair, PetCoat.Shiny)).Slot;
        worn = household.PreviewPetState(pip).Appearance;
        Ensure(worn.IsShiny && worn.Coat == Catalog.Get(PetBreed.DomesticShorthair).DefaultCoat && Catalog.EffectiveCoat(new PetAppearance(PetBreed.Shiba, PetCoat.Shiny)) == Catalog.Get(PetBreed.Shiba).DefaultCoat,
            "a shiny one that moves in has a colour of its breed, never gold");
    }

    private static void CheckWishPet()
    {
        var now = Start;
        var store = new MemoryHouseholdStore();
        Open(store, () => now).AdoptPet("Pip", Ginger);
        var corgi = new GateVisitor(PetBreed.Corgi, Catalog.Get(PetBreed.Corgi).Coats[0], new BirthGifts(4, 4, 4));
        var household = With(store, () => now, false, corgi);
        Ensure(household.MeetVisitor(0).Wish == null && !household.CanAdoptBreed(PetBreed.Corgi) && household.Wish.IsEmpty,
            "a Wish pet that comes before Pet Wish has begun only leaves its treat");
        household = With(store, () => now, true, corgi, corgi);
        var pulls = household.Wish.Pulls;
        var first = household.MeetVisitor(0);
        Ensure(first.Unlocked && first.Wish.IsNew && household.Wish.CopiesOf(PetBreed.Corgi) == 1 && household.CanAdoptBreed(PetBreed.Corgi) &&
               household.Wish.Pulls == pulls && household.Wish.SinceSuper == 0, "a Wish pet that comes counts as one found, and moves no guarantee");
        household.MeetVisitor(0);
        Ensure(Open(store, () => now).Wish.CopiesOf(PetBreed.Corgi) == 2, "and is saved");
    }

    private static void CheckSave()
    {
        const string head = "<household version=\"2\" active=\"2\"><companions>" +
            "<companion slot=\"2\" adopted=\"639028224000000000\" kind=\"1\" /></companions><celebrations /><keepsakes />";
        var old = HouseholdManifestCodec.Decode(head + "</household>");
        Ensure(old.Gate == null && !HouseholdManifestCodec.Encode(old).Contains("<gate"), "a home from before the gate is written as it was");
        var odd = HouseholdManifestCodec.Decode(head + "<gate seed=\"12\" count=\"x\"><visitor breed=\"9999\" coat=\"1\" gifts=\"1 2 3\" />" +
            "<visitor breed=\"101\" coat=\"5\" gifts=\"1 2\" /><friend breed=\"101\" met=\"3\" best=\"4 99 6\" shiny=\"1\" treats=\"-2\" /></gate></household>").Gate;
        Ensure(odd.Seed == 12 && odd.Count == 0 && odd.Waiting.Count == 1 && odd.Waiting[0].Gifts.Total == 0 && odd.HasShiny(PetBreed.Tabby) &&
               odd.FriendOf(PetBreed.Tabby).Best.Total == 20 && odd.FriendOf(PetBreed.Tabby).Treats == 0, "what does not read starts again");
        Ensure(HouseholdManifestCodec.Decode(head + "<gate seed=\"?\" /></household>").Gate == null, "a gate without a seed is a new one");
        var gate = new GateRecord(ulong.MaxValue, 41, 17, 639028224000000000, new[] { new GateVisitor(PetBreed.Shiba, PetCoat.Shiny, new BirthGifts(9, 0, 10)) },
            new Dictionary<PetBreed, GateFriend> { [PetBreed.Beagle] = new GateFriend(6, new BirthGifts(8, 7, 6), true, 11) });
        var hearts = new HeartRecord(5, null, 0, null, null, new Dictionary<int, BirthGifts> { [2] = new BirthGifts(3, 0, 10) });
        var again = HouseholdManifestCodec.Decode(HouseholdManifestCodec.Encode(old.WithGate(gate).WithHearts(hearts)));
        Ensure(again.Gate.Seed == ulong.MaxValue && again.Gate.Count == 41 && again.Gate.SinceShiny == 17 && again.Gate.LastAt == 639028224000000000 &&
               Same(again.Gate.Waiting.Single(), gate.Waiting[0]) && again.Gate.FriendOf(PetBreed.Beagle).Treats == 11 && again.Gate.HasShiny(PetBreed.Beagle) &&
               again.Gate.FriendOf(PetBreed.Beagle).Best.Equals(new BirthGifts(8, 7, 6)) && again.Hearts.Gifts[2].Equals(new BirthGifts(3, 0, 10)), "the gate round-trips");
    }

    // The promise in docs/garden-gate.md: with one pet at home and every visitor met, about seven weeks of treats make it perfect.
    private static void CheckPace()
    {
        var days = new List<int>();
        for (var home = 0; home < 200; home++)
        {
            var gate = GateRecord.Start((ulong)(home * 7919 + 3));
            var gifts = new BirthGifts(5, 5, 5);
            var now = Start;
            var day = 0;
            while (!gifts.IsPerfect && day < 400)
            {
                day++;
                now = now.AddDays(1);
                gate = GardenGate.Arrive(gate, Catalog, new[] { PetBreed.Tabby }, 1000, true, Start.UtcTicks, now.UtcTicks);
                while (gate.Waiting.Count > 0)
                    gate = GardenGate.Meet(gate, 0, now.UtcTicks);
                for (var paid = GardenGate.Pay(gate, PetBreed.Tabby, gifts); paid != null; paid = GardenGate.Pay(gate, PetBreed.Tabby, gifts))
                {
                    gate = paid;
                    gifts = GardenGate.Treated(gifts);
                }
            }

            days.Add(day);
        }

        days.Sort();
        Ensure(days[100] > 30 && days[100] < 60, "an ordinary pet is perfect after about seven weeks, not " + days[100] + " days");
    }

    private static void Throws(Action act, string message)
    {
        try
        {
            act();
        }
        catch (Exception)
        {
            return;
        }

        throw new InvalidOperationException("Garden gate: " + message);
    }

    private static void Ensure(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException("Garden gate: " + message);
    }
}
