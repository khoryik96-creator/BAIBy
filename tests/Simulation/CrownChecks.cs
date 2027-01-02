using System;
using System.Collections.Generic;
using System.Linq;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

// Better food, crowns and crown coins (docs/crowns.md): how many days a crown takes, how long food lasts, the coins, and the save.
static class CrownChecks
{
    private static readonly DateTimeOffset Start = new DateTimeOffset(2026, 1, 1, 8, 0, 0, TimeSpan.Zero);
    private static readonly PetAppearance Ginger = new PetAppearance(PetBreed.DomesticShorthair, PetCoat.Ginger, null,
        PetAccessory.Collar, Outfit.Sky);
    private static readonly PetAppearance Hamster = PetAppearance.Default(PetCatalog.Default, PetBreed.SyrianGolden);
    private static readonly PetAppearance Dog = PetAppearance.Default(PetCatalog.Default, PetBreed.MixedBreed);

    public static void Run()
    {
        CheckDays();
        CheckCoins();
        CheckHunger();
        CheckHousehold();
        CheckCredit();
        CheckSave();
        CheckPreview();
        CheckSkippedDays();
        CheckFeeder();
        CheckSwitch();
        Console.WriteLine("Crown checks passed.");
    }

    private static int DaysToCrown(Func<int, PetFood> food, int every = 1)
    {
        var crown = PetCrown.New;
        var fed = 0;
        for (var day = 1000; !crown.HasCrown; day += every)
        {
            crown = crown.Fed(food(fed), day, day);
            fed++;
        }

        return fed;
    }

    private static void CheckDays()
    {
        Ensure(DaysToCrown(_ => PetFood.Everyday) == 60 && DaysToCrown(_ => PetFood.Special) == 50 && DaysToCrown(_ => PetFood.Royal) == 30,
            "60 days, 50 with special pellets, 30 with royal ones");
        Ensure(DaysToCrown(_ => PetFood.Everyday, 4) == 60, "missed days only pause the count");
        Ensure(DaysToCrown(day => day < 30 ? PetFood.Everyday : PetFood.Royal) == 45, "a mix adds up fairly");
        foreach (PetFood food in Enum.GetValues(typeof(PetFood)))
            Ensure(PetCrown.New.DaysLeft(food) == DaysToCrown(_ => food), "a new pet's days left are the days it takes");

        var fed = PetCrown.New.Fed(PetFood.Everyday, 10, 1);
        Ensure(fed.Points == 5 && fed.Fed(PetFood.Everyday, 10, 2) == fed, "a day counts once");
        var better = fed.Fed(PetFood.Royal, 10, 2);
        Ensure(better.Points == 10 && better.Fed(PetFood.Special, 10, 3) == better, "at the best food it had that day");
        var back = better.Fed(PetFood.Royal, 7, 4);
        Ensure(back.Points == 10 && back.Fed(PetFood.Royal, 7, 5).Points == 10 && back.Fed(PetFood.Everyday, 8, 6).Points == 15,
            "a clock set back counts nothing, and goes on from there");
        var nearly = new PetCrown(PetCrown.Needed - 1, 10, 5, null);
        Ensure(nearly.DaysLeft(PetFood.Royal) == 1 && nearly.Fed(PetFood.Everyday, 11, 77).CoinsFrom == 77 &&
               nearly.Fed(PetFood.Everyday, 11, 77).DaysLeft(PetFood.Everyday) == 0, "the last day brings the crown at once");
    }

    private static void CheckCoins()
    {
        var at = Start.UtcTicks;
        long After(double days) => Start.AddDays(days).UtcTicks;
        var crown = PetCrown.For(60, at);
        Ensure(crown.HasCrown && crown.Waiting(at) == 0 && crown.NextAt(at) == After(3), "the first coin comes after three days");
        Ensure(crown.Waiting(After(2.99)) == 0 && crown.Waiting(After(3)) == 1 && crown.Waiting(After(400)) == 133 && crown.NextAt(After(7)) == After(9),
            "one every three days, however long nobody looks");
        var home = new CrownRecord(2, new Dictionary<int, PetCrown> { [2] = crown, [3] = PetCrown.New, [4] = PetCrown.For(60, After(1)) });
        var taken = home.Collect(After(7));
        Ensure(home.Waiting(After(7)) == 4 && taken.Coins == 6 && taken.Waiting(After(7)) == 0 && taken.Of(2).NextAt(After(7)) == After(9) &&
               taken.Of(4).NextAt(After(7)) == After(10), "collecting takes them all and the next one keeps its time");
        Ensure(taken.Waiting(After(-5)) == 0 && taken.Collect(After(-5)).Of(2).NextAt(After(-5)) == After(-2),
            "a clock set back only starts the wait again");
        Ensure(home.Without(2, After(7)).Coins == 4 && !home.Without(2, After(7)).Of(2).HasCrown, "a pet that leaves leaves its coins");
        Ensure(home.Later(3).Waiting(at) == 1 && PetCrown.New.Fed(PetFood.Special, 10, 1).Later(1).Fed(PetFood.Special, 10, 1).Points == 12,
            "a skipped day is a day");
        Ensure(new CrownRecord(int.MaxValue, null).Coins == CrownRecord.MaxCoins && new CrownRecord(-3, null).IsEmpty, "coins stay in bounds");
    }

    // Better food lasts longer by day and the same by night, so nobody is too full for breakfast or dinner.
    private static void CheckHunger()
    {
        var pets = new PetSimulation();
        foreach (var look in new[] { Ginger, Dog })
        {
            var left = new Dictionary<PetFood, double>();
            foreach (PetFood food in Enum.GetValues(typeof(PetFood)))
            {
                var state = pets.Adopt("Pip", look, Start);
                Ensure(state.Food == PetFood.Everyday, "a new pet has had everyday food");
                state = pets.Care(state, PetVerb.Feed, food).State;
                Ensure(state.Food == food && state.WithAppearance(look).Food == food, "it knows what it had");
                var full = state.Meter(PetMeter.Fullness);
                var evening = pets.Step(state, Start.AddHours(8)).State;
                left[food] = full - evening.Meter(PetMeter.Fullness);
                Ensure(!pets.IsFull(evening), "it is ready for dinner");
                var stepped = state;
                for (var hour = 1; hour <= 8; hour++)
                    stepped = pets.Step(stepped, Start.AddHours(hour)).State;
                Ensure(Math.Abs(stepped.Meter(PetMeter.Fullness) - evening.Meter(PetMeter.Fullness)) < 1e-9, "looking often or once, it is as hungry");
                var fed = pets.Care(pets.Step(state, Start.AddHours(13)).State, PetVerb.Feed, food).State;
                Ensure(!pets.IsFull(pets.Step(fed, Start.AddHours(24)).State), $"and for breakfast, after {food}");
                Ensure(pets.PreviewStep(state, TimeSpan.FromHours(5)).State.Food == food, "a skipped day keeps it");
            }

            Ensure(Math.Abs(left[PetFood.Special] * 1.5 - left[PetFood.Everyday]) < 1e-6 &&
                   Math.Abs(left[PetFood.Royal] * 2 - left[PetFood.Everyday]) < 1e-6, "special pellets last half as long again, royal ones twice as long");
        }

        // Too full to eat: what it had before still counts. And another pet has no choice.
        var pip = pets.Adopt("Pip", Ginger, Start);
        while (!pets.IsFull(pip))
            pip = pets.Care(pip, PetVerb.Feed, PetFood.Royal).State;
        Ensure(pets.Care(pip, PetVerb.Feed).State.Food == PetFood.Royal, "a meal it is too full for changes nothing");
        Ensure(pets.Care(pets.Step(pip, Start.AddHours(9)).State, PetVerb.Feed).State.Food == PetFood.Everyday, "the next meal does");
        Ensure(pets.Care(pets.Adopt("Nut", Hamster, Start), PetVerb.Bowl, PetFood.Royal).State.Food == PetFood.Everyday, "a hamster has its own bowl");
    }

    private static void CheckHousehold()
    {
        var now = Start;
        var store = new MemoryHouseholdStore();
        HouseholdSession Open() => new HouseholdSession(new BabySimulation(TimeSpan.FromDays(3), TimeSpan.FromHours(4), TimeSpan.FromDays(7),
            TimeSpan.FromDays(12)), new PetSimulation(), store, () => now, new FakeEntitlements(ProductIds.HomeRooms2));
        var home = Open();
        var pip = home.AdoptPet("Pip", Ginger).Slot;
        var nut = home.AdoptPet("Nut", Hamster).Slot;
        var card = home.CrownOf(pip);
        Ensure(card.Crown.Points == 0 && !card.HasCrown && card.HasChoice && !card.FedToday && card.NextCoinAt == null &&
               !home.CrownOf(nut).HasChoice && home.CrownOf(1) == null, "a new pet starts at nothing");

        Ensure(home.FeedPet(pip, PetFood.Special).Result == FeedResult.NeedsBag && home.CrownOf(pip).Crown.Points == 0, "no bag, no special pellets");
        Ensure(home.FeedPet(nut, PetFood.Everyday).Result == FeedResult.NoChoice, "a hamster has no choice");
        home.PlayStars(60);
        Ensure(home.FeedPet(pip, PetFood.Royal).Result == FeedResult.NeedsBag && home.CrownOf(pip).Crown.Points == 0, "stars buy no pellets");
        Ensure(home.ReceiveBag(ProductIds.RoyalPellets, "a payment") && home.BowlsOf(PetFood.Royal) == Pantry.BowlsPerBag, "a bag from the grown-ups' shop does");
        var had = home.Progress.Stars;
        var lifetime = home.Progress.LifetimeStars;
        var fed = home.FeedPet(pip, PetFood.Royal);
        var earned = home.Progress.LifetimeStars - lifetime;
        Ensure(fed.Result == FeedResult.Fed && home.Progress.Stars == had + earned && home.BowlsOf(PetFood.Royal) == Pantry.BowlsPerBag - 1, "a royal bowl costs a bowl, no stars");
        card = home.CrownOf(pip);
        Ensure(card.Crown.Points == 10 && card.FedToday && card.TodaysBest == PetFood.Royal && home.PreviewPetState(pip).Food == PetFood.Royal, "and counts for ten");

        // Too full: no stars, no day.
        Ensure(!home.IsTooFull(pip) || home.FeedPet(pip, PetFood.Everyday).Outcome.Cue == PetCue.TooFull, "the game knows a full pet");
        while (home.FeedPet(pip, PetFood.Everyday).Outcome.Cue != PetCue.TooFull)
        {
        }

        Ensure(home.IsTooFull(pip), "and says so before it is fed");
        var left = home.BowlsOf(PetFood.Royal);
        var points = home.CrownOf(pip).Crown.Points;
        var full = home.FeedPet(pip, PetFood.Royal);
        Ensure(full.Outcome.Cue == PetCue.TooFull && home.BowlsOf(PetFood.Royal) == left && home.CrownOf(pip).Crown.Points == points, "a pet that is too full costs nothing");

        // Every other pet gets there on its own food; play is no meal.
        home.ApplyPetCare(nut, PetVerb.Wheel);
        Ensure(home.CrownOf(nut).Crown.Points == 0, "play is no meal");
        home.ApplyPetCare(nut, PetVerb.Bowl);
        Ensure(home.CrownOf(nut).Crown.Points == 5, "a hamster's bowl counts");

        // Day by day, through relaunches, to the crown and its first coins: one visit in the morning, when a hamster naps and is
        // often still full from the day before.
        var days = 1;
        while (!home.HasCrown(nut) && days < 100)
        {
            now = now.AddDays(1);
            if (days % 7 == 0)
                home = Open();
            home.AdvanceAll();
            home.ApplyPetCare(nut, PetVerb.Bowl);
            days++;
        }

        Ensure(days == 60 && home.NewCrowns.SequenceEqual(new[] { nut }), $"sixty days of bowls: {days}");
        home = Open();
        Ensure(home.HasCrown(nut) && home.NewCrowns.Count == 1, "the news waits for the player");
        home.SeeCrown(nut);
        home = Open();
        Ensure(home.HasCrown(nut) && home.NewCrowns.Count == 0 && home.CrownOf(nut).NextCoinAt == now.AddDays(3), "and is told once");
        Ensure(home.CollectCrownCoins().Count == 0 && home.CrownCoinsWaiting == 0, "no coin yet");
        now = now.AddDays(10);
        home = Open();
        var found = home.CollectCrownCoins();
        Ensure(found.Count == 1 && found[0] == (nut, 3) && home.CrownCoins == 3 && home.CollectCrownCoins().Count == 0, "three after ten days");

        // A write that fails gives and takes nothing.
        now = now.AddDays(3);
        store.FailManifestWrites = true;
        try
        {
            home.CollectCrownCoins();
            Ensure(false, "the failure is told");
        }
        catch (System.IO.IOException)
        {
        }

        store.FailManifestWrites = false;
        Ensure(home.CrownCoins == 3 && home.CrownCoinsWaiting == 1, "a failed write collects nothing");

        // The playtest's next day: one that wasn't fed counts as one that was, and the day after can be fed by hand.
        points = home.CrownOf(pip).Crown.Points;
        Ensure(!home.CrownOf(pip).FedToday, "not fed yet");
        home.AdvancePetPreview(pip, TimeSpan.FromDays(1));
        home.FeedPet(pip, PetFood.Everyday);
        home.AdvancePetPreview(pip, TimeSpan.FromDays(1));
        home.FeedPet(pip, PetFood.Everyday);
        Ensure(home.CrownOf(pip).Crown.Points == Math.Min(PetCrown.Needed, Math.Max(points + 15, 5 * home.PreviewPetState(pip).Age.Days + 5)), "a skipped day counts, and so does the one it leads to");

        var coins = home.CrownCoins + home.CrownCoinsWaiting;
        home.SayGoodbye(nut);
        Ensure(home.CrownCoins == coins && coins >= 4, "a goodbye leaves its coins");
        var next = home.AdoptPet("Tig", Hamster).Slot;
        Ensure(home.CrownOf(next).Crown.Points == 0, "a new pet in its room starts again");
        Ensure(Open().CrownOf(next).Crown.Points == 0 && Open().CrownCoins == coins, "and reopens so");
    }

    // A pet from before crowns keeps the days it was fully cared for.
    private static void CheckCredit()
    {
        Ensure(PetCrown.For(0, 5).Points == 0 && PetCrown.For(12, 5).Points == 60 && !PetCrown.For(59, 5).HasCrown &&
               PetCrown.For(60, 5).CoinsFrom == 5 && PetCrown.For(5000, 5).HasCrown, "every day of full care is worth a day's food");
        var now = Start;
        var store = new MemoryHouseholdStore();
        HouseholdSession Open() => new HouseholdSession(new BabySimulation(TimeSpan.FromDays(3), TimeSpan.FromHours(4), TimeSpan.FromDays(7),
            TimeSpan.FromDays(12)), new PetSimulation(), store, () => now, null);
        var home = Open();
        var bo = home.AdoptPet("Bo", Dog).Slot;
        for (var day = 0; day < 6; day++)
        {
            foreach (var (hour, verbs) in new[] { (8, new[] { PetVerb.Feed, PetVerb.Fetch, PetVerb.Walk }), (19, new[] { PetVerb.Feed, PetVerb.Walk }), (21, new[] { PetVerb.Rest }) })
            {
                now = Start.AddDays(day).AddHours(hour - 8);
                home.AdvanceAll();
                foreach (var verb in verbs)
                    home.ApplyPetCare(bo, verb);
            }
        }

        now = Start.AddDays(6);
        home.AdvanceAll();
        var cared = home.Companions.Single().PetState.Bonding.TotalCareDays;
        Ensure(cared >= 4, $"the dog had good days: {cared}");
        // The home as an older build wrote it.
        store.ManifestPrimary = System.Text.RegularExpressions.Regex.Replace(store.ManifestPrimary, "<crowns.*?</crowns>", "");
        Ensure(!store.ManifestPrimary.Contains("<crowns"), "an older home has no crowns");
        home = Open();
        cared = home.Companions.Single().PetState.Bonding.TotalCareDays;
        Ensure(home.CrownOf(bo).Crown.Points == 5 * cared, "its good days count");
        home.ApplyPetCare(bo, PetVerb.Feed);
        Ensure(Open().CrownOf(bo).Crown.Points == 5 * cared + 5, "and are kept from then on");
    }

    private static void CheckSave()
    {
        const string head = "<household version=\"2\" active=\"2\"><companions>" +
            "<companion slot=\"2\" adopted=\"639028224000000000\" kind=\"1\" /></companions><celebrations /><keepsakes />";
        var old = HouseholdManifestCodec.Decode(head + "</household>");
        Ensure(old.Crowns.IsEmpty && !HouseholdManifestCodec.Encode(old).Contains("<crowns"), "a home from before crowns is written as it was");
        var odd = HouseholdManifestCodec.Decode(head + "<crowns coins=\"-4\"><pet slot=\"2\" points=\"9999\" day=\"x\" worth=\"70\" /><pet slot=\"3\" />" +
            "<pet points=\"4\" /><pet slot=\"4\" points=\"20\" seen=\"1\" /></crowns></household>").Crowns;
        Ensure(odd.Coins == 0 && odd.Pets.Count == 2 && odd.Of(2).Points == PetCrown.Needed && !odd.Of(2).HasCrown && !odd.Of(4).Seen &&
               odd.Of(2).Fed(PetFood.Everyday, 5, 5).HasCrown, "what does not read starts again");
        var record = new CrownRecord(41, new Dictionary<int, PetCrown>
        {
            [2] = new PetCrown(300, 739000, 6, 639028224000000000, true), [3] = new PetCrown(35, 738999, 10, null), [5] = PetCrown.New,
        });
        var again = HouseholdManifestCodec.Decode(HouseholdManifestCodec.Encode(old.WithCrowns(record))).Crowns;
        bool Same(PetCrown a, PetCrown b) => a.Points == b.Points && a.Day == b.Day && a.DayPoints == b.DayPoints && a.CoinsFrom == b.CoinsFrom && a.Seen == b.Seen;
        Ensure(again.Coins == 41 && again.Pets.Count == 3 && record.Pets.All(pair => Same(pair.Value, again.Of(pair.Key))), "crowns round-trip");

        var pets = new PetSimulation();
        var plain = PetSaveCodec.Encode(pets.Adopt("Pip", Ginger, Start));
        Ensure(!plain.Contains("food="), "everyday food is not written");
        var royal = PetSaveCodec.Encode(pets.Care(pets.Adopt("Pip", Ginger, Start), PetVerb.Feed, PetFood.Royal).State);
        Ensure(PetSaveCodec.Decode(royal).Food == PetFood.Royal && PetSaveCodec.Encode(PetSaveCodec.Decode(royal)) == royal, "its food round-trips");
        Ensure(PetSaveCodec.Decode(royal.Replace("food=\"2\"", "food=\"9\"")).Food == PetFood.Everyday &&
               PetSaveCodec.Decode(royal.Replace("food=\"2\"", "food=\"?\"")).Food == PetFood.Everyday, "a food this build doesn't know is everyday food");
    }

    // The playtest's address: one meal from the crown, and a coin for those who have it.
    private static void CheckPreview()
    {
        var now = Start;
        var home = new HouseholdSession(new BabySimulation(TimeSpan.FromDays(3), TimeSpan.FromHours(4), TimeSpan.FromDays(7),
            TimeSpan.FromDays(12)), new PetSimulation(), new MemoryHouseholdStore(), () => now, new FakeEntitlements(ProductIds.HomeRooms2));
        var pip = home.AdoptPet("Pip", Ginger).Slot;
        home.PreviewCrowns();
        Ensure(!home.HasCrown(pip) && home.CrownOf(pip).Crown.DaysLeft(PetFood.Everyday) == 1 && home.NewCrowns.Count == 0, "one meal to go");
        now = now.AddHours(8);
        home.AdvanceAll();
        home.ApplyPetCare(pip, PetVerb.Feed);
        Ensure(home.HasCrown(pip) && home.NewCrowns.Count == 1 && home.CrownCoinsWaiting == 0, "and there it is");
        home.PreviewCrowns();
        Ensure(home.HasCrown(pip) && home.CrownCoinsWaiting == 1, "a coin at once");
    }

    // A playtest that only skips days: each one counts as a day of everyday food, once, for the pet whose days they are.
    private static void CheckSkippedDays()
    {
        var now = Start;
        var store = new MemoryHouseholdStore();
        HouseholdSession Open() => new HouseholdSession(new BabySimulation(TimeSpan.FromDays(3), TimeSpan.FromHours(4), TimeSpan.FromDays(7),
            TimeSpan.FromDays(12)), new PetSimulation(), store, () => now, new FakeEntitlements(ProductIds.HomeRooms2));
        var home = Open();
        var pip = home.AdoptPet("Pip", Ginger).Slot;
        var nut = home.AdoptPet("Nut", Dog).Slot;
        home.FeedPet(pip, PetFood.Everyday);
        Ensure(home.CrownOf(pip).Crown.DaysLeft(PetFood.Everyday) == 59, "one day is fed");
        home.AdvancePetPreview(pip, TimeSpan.FromDays(1));
        Ensure(home.CrownOf(pip).Crown.DaysLeft(PetFood.Everyday) == 58 && home.CrownOf(pip).FedToday, "a day that was fed counts once, and the new one counts too");
        int Shown() => home.PreviewPetState(pip).Age.Days + 1;
        while (Shown() < 59)
            home.AdvancePetPreview(pip, TimeSpan.FromDays(1));
        Ensure(!home.HasCrown(pip) && home.CrownOf(pip).Crown.DaysLeft(PetFood.Everyday) == 1, "day 59 is not enough");
        home.AdvancePetPreview(pip, TimeSpan.FromDays(1));
        Ensure(Shown() == 60, "the room says day 60");
        home = Open();
        Ensure(home.HasCrown(pip) && home.NewCrowns.SequenceEqual(new[] { pip }), "on day 60 it has its crown");
        Ensure(home.CrownOf(nut).Crown.Points == 0, "the others' days didn't pass");
        home.AdvancePetPreview(pip, TimeSpan.FromDays(7));
        Ensure(home.CrownOf(pip).Waiting == 2, "and skipped days bring its coins");

        // A pet whose days were skipped before that counted, as an older build left it: the next day settles it.
        for (var day = 1; day < 62; day++)
            home.AdvancePetPreview(nut, TimeSpan.FromDays(1));
        store.ManifestPrimary = System.Text.RegularExpressions.Regex.Replace(store.ManifestPrimary, $"<pet slot=\"{nut}\" points=[^>]*>", $"<pet slot=\"{nut}\" points=\"40\" />");
        home = Open();
        Ensure(!home.HasCrown(nut) && home.CrownOf(nut).Crown.Points == 40, "skipped days that never counted");
        home.AdvancePetPreview(nut, TimeSpan.FromDays(1));
        Ensure(home.HasCrown(nut), "catch up with the next one");

        // On royal pellets it is there in thirty days, and its bag is empty then.
        var kit = Open().AdoptPet("Kit", Ginger).Slot;
        home = Open();
        home.SwitchFood(kit, PetFood.Royal);
        home.ReceiveBag(ProductIds.RoyalPellets, "for the playtest");
        while (home.PreviewPetState(kit).Age.Days + 1 < 30)
            home.AdvancePetPreview(kit, TimeSpan.FromDays(1));
        Ensure(home.HasCrown(kit) && home.BowlsOf(PetFood.Royal) == 0, "thirty days of royal pellets");
    }

    // The auto feeder gives what is in the pet's bowl, and a day it fed the pet counts: once, and one bowl of the better food.
    private static void CheckFeeder()
    {
        var now = Start;
        var store = new MemoryHouseholdStore();
        var home = new HouseholdSession(new BabySimulation(TimeSpan.FromDays(3), TimeSpan.FromHours(4), TimeSpan.FromDays(7), TimeSpan.FromDays(12)),
            new PetSimulation(), store, () => now, new FakeEntitlements(ProductIds.HelperFeeder));
        var pip = home.AdoptPet("Pip", Ginger).Slot;
        void Days(int days)
        {
            for (var hour = 0; hour < 24 * days; hour += 6)
            {
                // Somebody looks in and brushes it, but leaves the feeding to the machine.
                home.ApplyPetCare(pip, PetVerb.Brush);
                home.StockPetFeeder(pip);
                now = now.AddHours(6);
                home.AdvanceAll();
            }
        }

        Days(6);
        var points = home.CrownOf(pip).Crown.Points;
        Ensure(points >= 20 && points <= 35 && points % 5 == 0, $"the feeder's days count: {points} points");
        home.ReceiveBag(ProductIds.SpecialPellets, "a bag");
        home.SwitchFood(pip, PetFood.Special);
        Days(4);
        var bowls = Pantry.BowlsPerBag - home.BowlsOf(PetFood.Special);
        Ensure(bowls >= 2 && bowls <= 5 && home.CrownOf(pip).Crown.Points == points + 6 * bowls, $"a bowl of the better food for each day: {bowls}, {home.CrownOf(pip).Crown.Points} points");
        Ensure(home.PreviewPetState(pip).Food == PetFood.Special, "and it keeps the pet full for longer, as by hand");
    }

    // The switch between the three foods: remembered for each pet, and everyday food while its bag is empty.
    private static void CheckSwitch()
    {
        var now = Start;
        var store = new MemoryHouseholdStore();
        HouseholdSession Open() => new HouseholdSession(new BabySimulation(TimeSpan.FromDays(3), TimeSpan.FromHours(4), TimeSpan.FromDays(7),
            TimeSpan.FromDays(12)), new PetSimulation(), store, () => now, new FakeEntitlements(ProductIds.HomeRooms2));
        var home = Open();
        var pip = home.AdoptPet("Pip", Ginger).Slot;
        var bo = home.AdoptPet("Bo", Dog).Slot;
        var nut = home.AdoptPet("Nut", Hamster).Slot;
        Ensure(!store.ManifestPrimary.Contains("<pantry"), "a home without pellets writes none");
        Ensure(home.FoodOf(pip) == PetFood.Everyday && home.BowlOf(pip) == PetFood.Everyday, "everyone starts on everyday food");
        home.SwitchFood(pip, PetFood.Special);
        home.SwitchFood(nut, PetFood.Royal);
        home = Open();
        Ensure(home.FoodOf(pip) == PetFood.Special && home.BowlOf(pip) == PetFood.Everyday && home.FoodOf(bo) == PetFood.Everyday && home.FoodOf(nut) == PetFood.Everyday,
            "the switch is its own, is kept, and waits for a bag; a hamster has none");
        Ensure(home.ReceiveBag(ProductIds.SpecialPellets, "one") && home.ReceiveBag(ProductIds.SpecialPellets, "one") && home.BowlsOf(PetFood.Special) == 30 &&
               home.BowlsOf(PetFood.Royal) == 0 && home.BowlOf(pip) == PetFood.Special && home.BowlOf(bo) == PetFood.Everyday, "its bag fills its bowl, once");
        home.FeedPet(pip, home.BowlOf(pip));
        home = Open();
        Ensure(home.BowlsOf(PetFood.Special) == 29 && home.CrownOf(pip).Crown.Points == 6, "and a meal takes one");
        home.SwitchFood(pip, PetFood.Everyday);
        Ensure(Open().FoodOf(pip) == PetFood.Everyday && Open().BowlsOf(PetFood.Special) == 29, "back to everyday food, the bag stays");
        home.SwitchFood(pip, PetFood.Royal);
        home.SayGoodbye(pip);
        Ensure(home.FoodOf(home.AdoptPet("Tig", Ginger).Slot) == PetFood.Everyday, "a new pet in its room starts on everyday food");
        var old = HouseholdManifestCodec.Decode("<household version=\"2\" active=\"2\"><companions><companion slot=\"2\" adopted=\"639028224000000000\" kind=\"1\" /></companions><celebrations /><keepsakes />" +
            "<pantry royal=\"12\" bags=\"abc\"><pet slot=\"2\" food=\"9\" /><pet slot=\"3\" food=\"1\" /></pantry></household>").Pantry;
        Ensure(old.Royal == 12 && old.Special == 0 && old.FoodOf(2) == PetFood.Everyday && old.FoodOf(3) == PetFood.Special && old.Has("abc"), "an older bag, and a food this build doesn't know");
    }

    private static void Ensure(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException("Crowns: " + message);
    }
}
