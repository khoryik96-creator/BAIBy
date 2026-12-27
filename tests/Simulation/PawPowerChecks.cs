using System;
using System.Collections.Generic;
using System.Linq;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

// Paw Power (docs/paw-power.md): birth gifts, the number itself, the jar of hearts the pets fill, levels, and the save.
static class PawPowerChecks
{
    private static readonly DateTimeOffset Start = new DateTimeOffset(2026, 1, 1, 20, 0, 0, TimeSpan.Zero);
    private static readonly PetAppearance Ginger = new PetAppearance(PetBreed.DomesticShorthair, PetCoat.Ginger, null,
        PetAccessory.Collar, Outfit.Sky);
    private static readonly PetAppearance Hamster = PetAppearance.Default(PetCatalog.Default, PetBreed.SyrianGolden);

    public static void Run()
    {
        CheckGifts();
        CheckNumber();
        CheckJar();
        CheckHousehold();
        CheckEarned();
        CheckSave();
        CheckPace();
        Console.WriteLine("Paw Power checks passed.");
    }

    private static void CheckGifts()
    {
        var a = BirthGifts.Born(12345);
        var b = BirthGifts.Born(12345);
        Ensure(a.Smarts == b.Smarts && a.Energy == b.Energy && a.Charm == b.Charm, "the same seed gives the same gifts");
        var counts = new int[BirthGifts.Best + 1];
        var perfect = 0;
        const int pets = 40000;
        for (var i = 0; i < pets; i++)
        {
            var gifts = BirthGifts.Born(PetProfile.SeedFor(Start.AddSeconds(i * 37), 2 + i % 7));
            foreach (PetStat stat in Enum.GetValues(typeof(PetStat)))
                counts[gifts.Of(stat)]++;
            if (gifts.IsPerfect)
                perfect++;
        }

        Ensure(counts.All(n => Math.Abs(n - 3 * pets / 11.0) < 3 * pets / 11.0 * 0.05), "every gift from 0 to 10 is as likely");
        // 1 in 1,331: about 30 of them here.
        Ensure(perfect > 12 && perfect < 55, "about one pet in 1,331 is perfect, not " + perfect + " in " + pets);
        Ensure(new BirthGifts(99, -3, 4).Total == 14, "gifts stay between 0 and 10");
    }

    private static void CheckNumber()
    {
        var most = new BirthGifts(10, 10, 10);
        var least = new BirthGifts(0, 0, 0);
        Ensure(PawPower.Of(most, 100, 100, 100, PawPower.MaxLevel) == PawPower.MaxPower, "a perfect pet tops out at 5,000");
        Ensure(PawPower.Of(least, 0, 0, 0, 1) == 90, "the smallest number is 90");
        for (var level = 1; level < PawPower.MaxLevel; level++)
        {
            Ensure(PawPower.Of(least, 0, 0, 0, level + 1) > PawPower.Of(least, 0, 0, 0, level), "every level makes it bigger");
            Ensure(PawPower.Cost(level + 1) > PawPower.Cost(level) || level + 1 == PawPower.MaxLevel, "every level costs more");
        }

        Ensure(PawPower.Of(least, 100, 100, 100, 50) > 0.7 * PawPower.MaxPower, "a pet with no gifts can still come close");
        Ensure(PawPower.Cost(PawPower.MaxLevel) == 0 && PawPower.Cost(1) == 30, "the first level is cheap; the last is the last");
        Ensure(PawPower.HeartsPerHour(1000, 1) == 2 * PawPower.HeartsPerHour(1000, 0) && PawPower.HeartsPerHour(1000, 0) > 0,
            "a happy pet earns twice as many, and every pet earns some");
    }

    private static void CheckJar()
    {
        var one = new Dictionary<int, double> { [2] = 10 };
        var start = Start.UtcTicks;
        var jar = HeartRecord.Empty.Fill(one, start, Start.AddHours(3).UtcTicks);
        Ensure(jar.InJar == 30 && !jar.IsFull && jar.Hours == 3, "three hours at ten an hour");
        jar = jar.Fill(one, start, Start.AddHours(48).UtcTicks);
        Ensure(jar.InJar == 90 && jar.IsFull, "the jar holds nine hours, however long it was left");
        jar = jar.Fill(one, start, Start.AddHours(1).UtcTicks);
        Ensure(jar.InJar == 90 && jar.FilledTo == Start.AddHours(1).UtcTicks, "a clock set back takes nothing away");
        var had = jar.Hearts;
        jar = jar.Collect();
        Ensure(jar.Hearts == had + 90 && jar.InJar == 0 && jar.Hours == 0, "collecting empties it");
        jar = jar.Fill(new Dictionary<int, double> { [2] = 10, [3] = 5.5 }, start, Start.AddHours(4).UtcTicks);
        Ensure(jar.InJar == 30 + 16 && jar.Without(3).InJar == 30 && jar.Without(3).Hearts == jar.Hearts + 16,
            "a pet that leaves leaves its hearts");
        Ensure(new HeartRecord(5, null, 0, null, null).Raise(2) == null, "too few hearts raise nothing");
        var raised = new HeartRecord(100, null, 0, null, null).Raise(2);
        Ensure(raised.Hearts == 70 && raised.LevelOf(2) == 2 && raised.LevelOf(3) == 1, "a level costs its hearts");
        Ensure(new HeartRecord(99999, null, 0, new Dictionary<int, int> { [2] = 50 }, null).Raise(2) == null, "fifty is the last level");
    }

    private static void CheckHousehold()
    {
        var game = new BabySimulation(TimeSpan.FromDays(3), TimeSpan.FromHours(4), TimeSpan.FromDays(7), TimeSpan.FromDays(12));
        var pets = new PetSimulation();
        var now = Start;
        var store = new MemoryHouseholdStore();
        var household = new HouseholdSession(game, pets, store, () => now, null);
        Ensure(household.HeartsFullAt == null && household.CollectHearts().Count == 0 && household.PawOf(2) == null,
            "nobody fills the jar of an empty home");
        var pip = household.AdoptPet("Pip", Ginger).Slot;
        var card = household.PawOf(pip);
        Ensure(card.Level == 1 && card.Power >= 90 && card.Next > card.Power && card.Cost == PawPower.Cost(1) &&
               household.PawOf(pip).Power == card.Power, "a new pet has its number");
        Ensure(household.Hearts == HeartRecord.Welcome && household.CanRaise.SequenceEqual(new[] { pip }), "and enough hearts for a first level");
        Ensure(household.RaisePaw(pip) && household.PawOf(pip).Level == 2 && household.PawOf(pip).Power == card.Next &&
               household.Hearts == HeartRecord.Welcome - card.Cost, "which makes it bigger");

        // A night: seen to in the evening, collected in the morning.
        household.AdvanceAll();
        var evening = household.PreviewPetState(pip).Meters.Values.Average() / 100;
        var expected = PawPower.HeartsPerHour(household.PawOf(pip).Power, evening) * HeartRecord.FullAfter;
        Ensure(household.HeartsFullAt == now.AddHours(HeartRecord.FullAfter), "it is full in nine hours");
        now = now.AddHours(11);
        household = new HouseholdSession(game, pets, store, () => now, null);
        household.AdvanceAll();
        var writes = household.HeartJar.InJar;
        Ensure(household.HeartJar.IsFull && Math.Abs(writes - expected) < 2, $"the night counts at how it was tucked in: {writes}, not {expected}");
        var before = household.Hearts;
        var found = household.CollectHearts();
        Ensure(found.Count == 1 && found[0].Slot == pip && household.Hearts == before + found[0].Hearts && household.HeartJar.InJar == 0,
            "the morning's hearts are the household's");
        Ensure(household.CollectHearts().Count == 0, "the jar is empty then");

        var reopened = new HouseholdSession(game, pets, store, () => now, null);
        Ensure(reopened.Hearts == household.Hearts && reopened.PawOf(pip).Level == 2 && reopened.PawOf(pip).Power == household.PawOf(pip).Power,
            "hearts and levels reopen");

        // A newcomer earns from the hour it comes home, and any species does.
        now = now.AddHours(5);
        var nut = reopened.AdoptPet("Nut", Hamster).Slot;
        Ensure(!reopened.HeartJar.Jar.ContainsKey(nut) && reopened.HeartJar.Jar[pip] > 0, "a newcomer has earned nothing yet");
        now = now.AddHours(2);
        Ensure(reopened.HeartJar.Jar[nut] > 0 && reopened.PawOf(nut).Power >= 90 && reopened.PawOf(1) == null, "a hamster earns too");

        // Training makes a cat's number bigger.
        var power = reopened.PawOf(pip).Power;
        var trick = PetProfile.TricksFor(Species.Cat).First(t => reopened.ProfileOf(pip).CanLearn(t));
        reopened.Train(pip, trick.Trick, 3);
        Ensure(reopened.PawOf(pip).Power > power, "training makes the number bigger");

        // A goodbye: its hearts stay, its level goes.
        var worth = reopened.Hearts + (long)Math.Floor(reopened.HeartJar.Jar[pip]);
        reopened.SayGoodbye(pip);
        Ensure(reopened.Hearts == worth && !reopened.HeartJar.Jar.ContainsKey(pip), "what it put in the jar stays");
        now = now.AddMinutes(1);
        Ensure(reopened.PawOf(reopened.AdoptPet("Tig", Ginger).Slot).Level == 1, "a new pet in its room starts at level 1");
    }

    // What was earned stays earned: through a relaunch, and when another pet wakes in its place.
    private static void CheckEarned()
    {
        var now = Start;
        var store = new MemoryHouseholdStore();
        HouseholdSession Open(params string[] owned) => new HouseholdSession(
            new BabySimulation(TimeSpan.FromDays(3), TimeSpan.FromHours(4), TimeSpan.FromDays(7), TimeSpan.FromDays(12)),
            new PetSimulation(), store, () => now, new FakeEntitlements(owned));
        var home = Open(ProductIds.HomeRooms2);
        var pets = new[] { "Pip", "Nut", "Bo" }.Select(name => home.AdoptPet(name, name == "Nut" ? Hamster : Ginger).Slot).ToArray();
        for (var minutes = 0; minutes < 5 * 60; minutes += 20)
        {
            now = now.AddMinutes(20);
            home.AdvanceAll();
        }

        var earned = home.HeartJar.InJar;
        var again = Open(ProductIds.HomeRooms2).HeartJar.InJar;
        Ensure(earned > 0 && again == earned, $"a relaunch keeps the hearts as they were earned: {again}, not {earned}");
        var writes = store.ManifestWrites;
        home.AdvanceAll();
        Ensure(store.ManifestWrites == writes, "nothing is written when nothing was earned");

        // With one room fewer the last one rests. The hours before a swap belong to the pets that were awake for them.
        home = Open();
        var resting = pets.Single(home.IsResting);
        var swapped = pets.First(slot => slot != resting);
        home.AdvanceAll();
        now = now.AddHours(2);
        var before = home.HeartJar.Jar;
        home.SwapResting(resting, swapped);
        var after = home.HeartJar.Jar;
        Ensure(pets.All(slot => Math.Abs((after.TryGetValue(slot, out var has) ? has : 0) - (before.TryGetValue(slot, out var had) ? had : 0)) < 1e-6),
            "a swap moves no hearts from one pet to another");
    }

    private static void CheckSave()
    {
        const string head = "<household version=\"2\" active=\"2\"><companions>" +
            "<companion slot=\"2\" adopted=\"639028224000000000\" kind=\"1\" /></companions><celebrations /><keepsakes />";
        var old = HouseholdManifestCodec.Decode(head + "</household>");
        Ensure(old.Hearts.IsEmpty && old.Hearts.Hearts == HeartRecord.Welcome && !HouseholdManifestCodec.Encode(old).Contains("<hearts"),
            "a home from before hearts opens with the welcome ones and is written as it was");
        var odd = HouseholdManifestCodec.Decode(head + "<hearts have=\"812\" filled=\"x\" hours=\"NaN\"><pet slot=\"2\" level=\"77\" jar=\"-4\" />" +
            "<pet slot=\"3\" level=\"?\" jar=\"2.5\" /><pet level=\"4\" /></hearts></household>").Hearts;
        Ensure(odd.Hearts == 812 && odd.FilledTo == null && odd.Hours == 0 && odd.LevelOf(2) == PawPower.MaxLevel && odd.LevelOf(3) == 1 &&
               odd.Jar.Count == 1 && odd.Jar[3] == 2.5, "what does not read starts again");
        var record = new HeartRecord(1234567, 639028224000000000, 4.25, new Dictionary<int, int> { [2] = 12, [4] = 1 },
            new Dictionary<int, double> { [2] = 321.25 });
        var again = HouseholdManifestCodec.Decode(HouseholdManifestCodec.Encode(old.WithHearts(record))).Hearts;
        Ensure(again.Hearts == 1234567 && again.FilledTo == 639028224000000000 && again.Hours == 4.25 && again.LevelOf(2) == 12 &&
               again.Levels.Count == 1 && again.Jar[2] == 321.25, "hearts round-trip");
    }

    // The promise in docs/paw-power.md: a few levels on the first day, about a thousand after a week, and weeks to the top.
    private static void CheckPace()
    {
        var gifts = new BirthGifts(5, 5, 5);
        var level = 1;
        var hearts = (double)HeartRecord.Welcome;
        int week = 0, top = 0, first = 0;
        for (var day = 1; day <= 200 && top == 0; day++)
        {
            var taught = Math.Min(100, 12 + day * 13 / 3);
            for (var jar = 0; jar < 2; jar++)
            {
                hearts += PawPower.HeartsPerHour(PawPower.Of(gifts, taught, taught, taught, level), 0.6) * HeartRecord.FullAfter;
                while (level < PawPower.MaxLevel && hearts >= PawPower.Cost(level))
                    hearts -= PawPower.Cost(level++);
            }

            if (day == 1)
                first = level;
            if (day == 7)
                week = PawPower.Of(gifts, taught, taught, taught, level);
            if (level == PawPower.MaxLevel)
                top = day;
        }

        Ensure(first >= 4 && first <= 8 && week > 800 && week < 1300 && top > 42 && top < 70,
            $"the pace: level {first} on day one, {week} after a week, the top on day {top}");
    }

    private static void Ensure(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException("Paw Power: " + message);
    }
}
