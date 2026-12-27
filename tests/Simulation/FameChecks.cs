using System;
using System.Collections.Generic;
using System.Linq;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

// Home Fame (docs/home-fame.md) and the Ribbon Show (docs/ribbon-show.md): the number that never drops, its titles, the week's
// theme and rivals, a whole week on stage, the ribbon, and the save.
static class FameChecks
{
    // A Monday.
    private static readonly DateTimeOffset Start = new DateTimeOffset(2026, 1, 5, 9, 0, 0, TimeSpan.FromHours(8));
    private static readonly PetCatalog Catalog = PetCatalog.Default;
    private static readonly PetAppearance Ginger = new PetAppearance(PetBreed.DomesticShorthair, PetCoat.Ginger, null, PetAccessory.None, Outfit.Sky);
    private static readonly PetAppearance Hamster = new PetAppearance(PetBreed.SyrianGolden, PetCoat.Cream, null, PetAccessory.None, Outfit.Sky);

    public static void Run()
    {
        CheckRecord();
        CheckHouseholdFame();
        CheckThemes();
        CheckRivals();
        CheckOdds();
        CheckWeek();
        CheckLeaving();
        CheckSave();
        Console.WriteLine("Home Fame and Ribbon Show checks passed.");
    }

    private static void CheckRecord()
    {
        var fame = FameRecord.Empty.Seen(new[] { (PetBreed.Tabby, 200), (PetBreed.Tabby, 150), (PetBreed.Corgi, 90) });
        Ensure(fame.Total == 290 && fame.Title == null && !fame.CanOpen && fame.Open() == null && Math.Abs(fame.Along - 290 / 300.0) < 1e-9, "the best of each breed adds up");
        Ensure(fame.Seen(new[] { (PetBreed.Tabby, 120) }) == fame, "a weaker one changes nothing");
        fame = fame.Seen(new[] { (PetBreed.Tabby, 1200) });
        Ensure(fame.Total == 1290 && fame.CanOpen, "a better one does");
        fame = fame.Open();
        Ensure(fame.Title == "Cozy Home" && fame.CanOpen && fame.Next.Title == "Happy Home" && fame.Open().Title == "Happy Home" && fame.Open().Open() == null,
            "titles open one after the other, as far as they are earned");
        for (var i = 1; i < HomeFame.Steps.Count; i++)
            Ensure(HomeFame.Steps[i].Fame > HomeFame.Steps[i - 1].Fame && HomeFame.Steps[i].Hearts > HomeFame.Steps[i - 1].Hearts &&
                   HomeFame.Steps[i].Treats >= HomeFame.Steps[i - 1].Treats, "every title takes more and gives more");
        Ensure(HomeFame.Steps.Select(step => step.Title).Distinct().Count() == HomeFame.Steps.Count, "no title comes twice");
        var breeds = Catalog.AllBreeds.Count(breed => breed.AvailableNow);
        Ensure(breeds * PawPower.MaxPower > HomeFame.Steps.Last().Fame, "the last title can be reached: " + breeds);
        var all = new FameRecord(Catalog.AllBreeds.ToDictionary(b => b.Breed, _ => 99999), 99);
        Ensure(all.Next == null && all.Along == 1 && all.Title == "Best Home Ever" && all.Best.Values.Max() == PawPower.MaxPower, "after the last title there is none");
    }

    private static HouseholdSession Open(IHouseholdStore store, Func<DateTimeOffset> now) =>
        new HouseholdSession(new BabySimulation(TimeSpan.FromDays(3), TimeSpan.FromHours(4), TimeSpan.FromDays(7), TimeSpan.FromDays(12)),
            new PetSimulation(), store, now, new FakeEntitlements(ProductIds.HomeRooms2));

    private static HouseholdSession With(MemoryHouseholdStore store, Func<DateTimeOffset> now, Func<HouseholdManifest, HouseholdManifest> change)
    {
        store.ManifestPrimary = HouseholdManifestCodec.Encode(change(HouseholdManifestCodec.Decode(store.ManifestPrimary)));
        return Open(store, now);
    }

    private static void CheckHouseholdFame()
    {
        var now = Start;
        var store = new MemoryHouseholdStore();
        var home = Open(store, () => now);
        Ensure(home.Fame.IsEmpty && home.OpenFamePresent() == null && !home.ShowOpen, "an empty home has no fame");
        var pip = home.AdoptPet("Pip", Ginger).Slot;
        Ensure(home.Fame.Total == home.PawOf(pip).Power && home.Fame.Title == null, "one pet, its Paw Power");
        var two = home.AdoptPet("Tig", Ginger).Slot;
        Ensure(home.Fame.Total == Math.Max(home.PawOf(pip).Power, home.PawOf(two).Power), "a second of the same breed only counts when it is better");
        var nut = home.AdoptPet("Nut", Hamster).Slot;
        var before = home.Fame.Total;
        Ensure(before == Math.Max(home.PawOf(pip).Power, home.PawOf(two).Power) + home.PawOf(nut).Power, "another breed adds up");
        while (home.Fame.Total < 300 && home.RaisePaw(home.PawOf(pip).Power >= home.PawOf(two).Power ? pip : two))
            Ensure(home.Fame.Total > before, "and every level of the best one");

        home = With(store, () => now, m => m.WithHearts(new HeartRecord(50000, now.UtcTicks, 0, null, null)));
        while (home.Fame.Total < 300 || home.PawOf(nut).Power <= Math.Max(home.PawOf(pip).Power, home.PawOf(two).Power))
            home.RaisePaw(nut);
        var fame = home.Fame.Total;
        var hearts = home.Hearts;
        Ensure(!home.ShowOpen, "the show waits for the first title");
        var present = home.OpenFamePresent();
        Ensure(present.Step.Title == "Cozy Home" && home.Hearts == hearts + 100 && home.Fame.Title == "Cozy Home" && home.ShowOpen, "a title, its present, and the show");
        Ensure(present.TreatsFor == PetBreed.SyrianGolden && home.TreatOf(nut).Have == 2 && !home.Gate.HasMet(PetBreed.SyrianGolden) && home.Gate.FriendOf(PetBreed.SyrianGolden) == null,
            "treats for the strongest one's kind, which nobody met at the gate");
        home = Open(store, () => now);
        Ensure(home.TreatOf(nut).Have == 2 && home.Fame.Total == fame && home.Fame.Titles == 1, "all of it saved");
        home.SayGoodbye(nut);
        Ensure(home.Fame.Total == fame && Open(store, () => now).Fame.Total == fame, "the number stays when a pet leaves");
    }

    private static ShowPet Pet(PetAppearance look, int power = 1000, BirthGifts gifts = default, int smarts = 0, int energy = 0, int charm = 0, int tricks = 0) =>
        new ShowPet(100, "Pip", look, power, gifts, smarts, energy, charm, tricks);

    private static void CheckThemes()
    {
        var monday = PetCareDays.DayNumber(Start);
        var (week, day) = RibbonShow.WeekOf(monday);
        Ensure(day == 0 && RibbonShow.WeekOf(monday + 6) == (week, 6) && RibbonShow.WeekOf(monday + 7) == (week + 1, 0) && RibbonShow.WeekOf(monday - 1) == (week - 1, 6),
            "a show goes from Monday to Sunday");
        var themes = Enumerable.Range(week, 10).Select(RibbonShow.ThemeOf).ToList();
        Ensure(themes.Distinct().Count() == Enum.GetValues(typeof(ShowTheme)).Length && RibbonShow.ThemeOf(week + 10) == themes[0], "every theme has its turn");

        Ensure(RibbonShow.Fits(ShowTheme.Cats, Pet(Ginger)) && !RibbonShow.Fits(ShowTheme.Dogs, Pet(Ginger)) && !RibbonShow.Fits(ShowTheme.SmallPets, Pet(Ginger)) &&
               RibbonShow.Fits(ShowTheme.SmallPets, Pet(Hamster)), "cats, dogs and small pets");
        Ensure(!RibbonShow.Fits(ShowTheme.DressedUp, Pet(Ginger)) && RibbonShow.Fits(ShowTheme.DressedUp, Pet(new PetAppearance(PetBreed.Tabby, PetCoat.Brown, null, PetAccessory.Bow))),
            "a pet that wears something");
        var clever = Pet(Ginger, gifts: new BirthGifts(5, 10, 0), smarts: 40);
        Ensure(clever.BestAt.SequenceEqual(new[] { PetStat.Smarts }) && RibbonShow.Fits(ShowTheme.Smarts, clever) && !RibbonShow.Fits(ShowTheme.Energy, clever),
            "training counts with the gifts");
        Ensure(Pet(Ginger).BestAt.Count == 3, "equal sides all count");
        Ensure(RibbonShow.Fits(ShowTheme.Golden, Pet(new PetAppearance(PetBreed.Tabby, PetCoat.Shiny))) && !RibbonShow.Fits(ShowTheme.Golden, Pet(Ginger)) &&
               RibbonShow.Fits(ShowTheme.Tricks, Pet(Ginger, tricks: 3)) && !RibbonShow.Fits(ShowTheme.Tricks, Pet(Ginger, tricks: 2)) &&
               RibbonShow.Fits(ShowTheme.Fluffy, Pet(new PetAppearance(PetBreed.Persian, PetCoat.White))), "golden, tricks and fluffy");
        Ensure(RibbonShow.PointsFor(1000, false, 0) == 700 && RibbonShow.PointsFor(1000, false, 3) == 1000 && RibbonShow.PointsFor(1000, true, 6) == 1950 &&
               RibbonShow.PointsFor(1000, false, 99) == 1300 && RibbonShow.PointsFor(0, false, 0) == 1, "points follow the power, the theme and the marks");
    }

    private static void CheckRivals()
    {
        for (var week = 0; week < 60; week++)
        {
            var from = week % 7;
            var entry = new ShowEntry(week, from, 1000, 100, "Luna", PetBreed.Tabby, PetCoat.Brown, null);
            var rivals = RibbonShow.RivalsOf(77, entry, Catalog);
            var theme = RibbonShow.ThemeOf(week);
            Ensure(rivals.Count == 5 && rivals.Select(r => r.Name).Append("Luna").Distinct(StringComparer.OrdinalIgnoreCase).Count() == 6, "five rivals, each with its own name");
            Ensure(rivals.Select(r => r.Breed).Distinct().Count() == 5, "and of its own breed in " + theme);
            foreach (var rival in rivals)
            {
                var breed = Catalog.Get(rival.Breed);
                var look = new PetAppearance(rival.Breed, rival.Coat, null, rival.Wears);
                Ensure(breed.AvailableNow && (rival.Coat == PetCoat.Shiny || breed.OffersCoat(rival.Coat)) && Catalog.Get(breed.Species).Offers(rival.Wears), "that can be drawn");
                if (theme <= ShowTheme.DressedUp || theme == ShowTheme.Fluffy || theme == ShowTheme.Golden)
                    Ensure(RibbonShow.Fits(theme, Pet(look)), $"{rival.Breed} fits {theme}");
                Ensure(rival.Points.Take(from).All(p => p == 0) && rival.Points[from] > 0 && rival.Points.Skip(from).Count(p => p == 0) == (6 - from) / 3,
                    "they start with the home's pet, and stay away on a day in three");
            }

            Ensure(rivals.Zip(RibbonShow.RivalsOf(77, entry, Catalog), (a, b) => a.Name == b.Name && a.Breed == b.Breed && a.Points.SequenceEqual(b.Points)).All(same => same),
                "the same ones every time");
        }
    }

    // The promises in docs/ribbon-show.md, over many weeks.
    private static void CheckOdds()
    {
        int[] Places(int days, int marks, bool fits, double share = 1)
        {
            var places = new int[6];
            for (var week = 0; week < 2000; week++)
            {
                var points = Enumerable.Range(0, 7).Select(day => day < days ? RibbonShow.PointsFor((int)(1000 * share), fits, marks) : 0).ToList();
                var board = RibbonShow.Board((ulong)(week * 31 + 5), new ShowEntry(week, 0, 1000, 100, "Pip", PetBreed.Tabby, PetCoat.Brown, points), Catalog, 6);
                places[board.First(line => line.IsOurs).Place - 1]++;
            }

            return places;
        }

        var daily = Places(7, 3, false);
        var perfect = Places(7, 6, false);
        var fitting = Places(7, 3, true);
        var weaker = Places(7, 3, true, 0.75);
        var some = Places(4, 3, false);
        var once = Places(1, 3, false);
        string Show(int[] places) => string.Join(" ", places);
        Ensure(daily[0] + daily[1] > 1950 && daily[0] > 200 && daily[0] < 800, "every day, well enough: second, sometimes first: " + Show(daily));
        Ensure(perfect[0] > 1950, "every day, perfectly: first: " + Show(perfect));
        Ensure(fitting[0] > 1990, "a pet that fits wins with ordinary marks: " + Show(fitting));
        Ensure(weaker[0] + weaker[1] > 1990 && weaker[0] > daily[0], "even one three quarters as strong beats the strongest: " + Show(weaker));
        Ensure(some[3] + some[4] > 1500, "four days are about fourth: " + Show(some));
        Ensure(once[5] == 2000, "one day is last, with a ribbon all the same: " + Show(once));
        var late = Enumerable.Range(0, 2000).Count(week => RibbonShow.Board((ulong)(week * 31 + 5), new ShowEntry(week, 5, 1000, 100, "Pip", PetBreed.Tabby, PetCoat.Brown,
            new[] { 0, 0, 0, 0, 0, 1500, 1500 }), Catalog, 6).First(line => line.IsOurs).Place == 1);
        Console.WriteLine($"  ribbon show places in 2,000 weeks (1st to 6th), good marks every day {Show(daily)}, perfect {Show(perfect)}, a fitting pet {Show(fitting)}, " +
            $"a fitting one three quarters as strong {Show(weaker)}, four days {Show(some)}, one day {Show(once)}; entering on Saturday wins {late}");
        Ensure(late > 600 && late < 1500, "a pet that enters on Saturday can still win: " + late);
    }

    private static void CheckWeek()
    {
        var now = Start;
        var store = new MemoryHouseholdStore();
        var home = Open(store, () => now);
        var pip = home.AdoptPet("Pip", Ginger).Slot;
        Ensure(!home.ShowOpen && home.CanPerform(pip) == ShowWait.Closed && home.Perform(pip, 3) == null, "no show before the first title");
        home = With(store, () => now, m => m.WithFame(new FameRecord(m.Fame.Best, 1)));
        var nut = home.AdoptPet("Nut", Hamster).Slot;
        Ensure(home.ShowOpen && home.ShowEntry == null && home.ShowBoard == null && !home.ShowCalls && home.ShowPets.Count == 2, "an open show with nobody sent yet");
        Ensure(home.ShowEndsAt == new DateTimeOffset(2026, 1, 12, 0, 0, 0, Start.Offset), "until Sunday night");
        var power = home.PawOf(pip).Power;
        var fits = home.ShowPets.First(one => one.Pet.Slot == pip).Fits;
        var turn = home.Perform(pip, 6);
        Ensure(turn.Points == RibbonShow.PointsFor(power, fits, 6) && turn.PlaceBefore == null && turn.Place >= 1 && home.ShowEntry.Total == turn.Points &&
               home.ShowEntry.Strength == Math.Max(power, home.PawOf(nut).Power), "the first performance enters the pet");
        Ensure(home.CanPerform(pip) == ShowWait.Tomorrow && home.CanPerform(nut) == ShowWait.Taken && home.Perform(pip, 6) == null && home.Perform(nut, 6) == null && !home.ShowCalls,
            "one pet, once a day");
        home = Open(store, () => now);
        Ensure(home.CanPerform(pip) == ShowWait.Tomorrow && home.ShowEntry.Name == "Pip", "it is saved");
        var board = home.ShowBoard.Select(line => (line.Rival?.Name, line.Points)).ToList();
        now = now.AddDays(-3);
        Ensure(home.CanPerform(pip) == ShowWait.Tomorrow && home.ShowBoard.Select(line => (line.Rival?.Name, line.Points)).SequenceEqual(board), "a clock set back gives no second go");
        now = now.AddDays(3);
        for (var day = 1; day < 7; day++)
        {
            now = now.AddDays(1);
            Ensure(home.ShowCalls && home.CanPerform(pip) == ShowWait.None, "the stage waits every day");
            // Wednesday is missed.
            if (day != 2)
                Ensure(home.Perform(pip, 6).PlaceBefore.HasValue, "and the board tells where it stood");
        }

        var total = home.ShowEntry.Total;
        var place = home.ShowBoard.First(line => line.IsOurs).Place;
        Ensure(home.ShowEntry.Points[2] == 0 && home.TakeRibbon() == null, "no ribbon before the end");
        now = now.AddDays(30);
        home = Open(store, () => now);
        Ensure(home.ShowIsOver && home.ShowEntry == null && home.ShowCalls && home.CanPerform(pip) == ShowWait.Ribbon && home.ShowBoard.First(line => line.IsOurs).Place == place,
            "the ribbon waits as long as it takes");
        var hearts = home.Hearts;
        var prize = home.TakeRibbon();
        Ensure(prize.Place == place && prize.Entry.Total == total && prize.Hearts == RibbonShow.PrizeFor(prize.Entry, place).Hearts && home.Hearts == hearts + prize.Hearts &&
               home.TreatOf(pip).Have == prize.Treats && home.Show.Ribbons[(int)prize.Ribbon] == 1, "ribbon, hearts and treats");
        Ensure(home.TakeRibbon() == null && Open(store, () => now).TakeRibbon() == null && Open(store, () => now).Show.Ribbons.Sum() == 1, "once");
        Ensure(home.CanPerform(nut) == ShowWait.None && home.Perform(nut, 0).Points > 0, "and the next show is open to another pet");

        // The Developer's next day is one for the show too.
        home.AdvancePetPreview(nut, TimeSpan.FromDays(1));
        Ensure(home.CanPerform(nut) == ShowWait.None || home.CanPerform(nut) == ShowWait.Ribbon, "a skipped day brings the next performance");
        Ensure(Enumerable.Range(1, 4).Select(p => RibbonShow.PrizeFor(home.Show.Entry, p)).Zip(Enumerable.Range(2, 4).Select(p => RibbonShow.PrizeFor(home.Show.Entry, p)),
            (a, b) => a.Hearts >= b.Hearts && a.Treats >= b.Treats).All(ok => ok), "a better place never gives less");
    }

    private static void CheckLeaving()
    {
        var now = Start;
        var store = new MemoryHouseholdStore();
        var home = Open(store, () => now);
        var pip = home.AdoptPet("Pip", Ginger).Slot;
        var nut = home.AdoptPet("Nut", Hamster).Slot;
        home = With(store, () => now, m => m.WithFame(new FameRecord(m.Fame.Best, 1)));
        home.Perform(pip, 3);
        home.SayGoodbye(pip);
        Ensure(home.ShowEntry == null && Open(store, () => now).CanPerform(nut) == ShowWait.None, "when its pet moves out another can enter");
        home.Perform(nut, 3);

        // A pet that is out can't be on stage; the others wait their turn, and it goes on when it is back.
        var trips = new MemoryHouseholdStore();
        var out1 = Open(trips, () => now);
        var max = out1.AdoptPet("Max", Ginger).Slot;
        out1 = With(trips, () => now, m => m.WithFame(new FameRecord(m.Fame.Best, 1)).WithHomeBuilt(8));
        out1.Perform(max, 3);
        now = now.AddDays(1);
        Ensure(out1.PackTrip(max, TripSnack.Apple, TripToy.Ball) != null && out1.CanPerform(max) == ShowWait.Out && !out1.ShowCalls && out1.Perform(max, 6) == null, "not while it is out");
        now = now.AddHours(8);
        out1.SettleTrip();
        Ensure(out1.CanPerform(max) == ShowWait.None && out1.ShowCalls && out1.Perform(max, 6) != null, "but when it is back");
        now = now.AddDays(7);
        home.SayGoodbye(nut);
        Ensure(home.ShowIsOver && home.ShowOpen && Open(store, () => now).TakeRibbon().Entry.Name == "Nut", "a ribbon that was won stays");

        // A goodbye the game was closed in the middle of is finished at the next launch, and the show with it.
        var cut = new MemoryHouseholdStore();
        home = Open(cut, () => now);
        var bo = home.AdoptPet("Bo", Ginger).Slot;
        var kit = home.AdoptPet("Kit", Hamster).Slot;
        home = With(cut, () => now, m => m.WithFame(new FameRecord(m.Fame.Best, 1)));
        home.Perform(bo, 3);
        InterruptGoodbye(cut, home, bo);
        home = Open(cut, () => now);
        Ensure(home.ShowEntry == null && home.CanPerform(kit) == ShowWait.None, "a goodbye that was interrupted leaves the show too");
        home.Perform(kit, 3);
        now = now.AddDays(7);
        InterruptGoodbye(cut, home, kit);
        Ensure(Open(cut, () => now).TakeRibbon()?.Entry.Name == "Kit", "but not a ribbon it had won");

        // Home only looks ahead at its pets, so one that fell ill while the game stood open is not sent on stage.
        var ill = new MemoryHouseholdStore();
        home = Open(ill, () => now);
        var moe = home.AdoptPet("Moe", Ginger).Slot;
        home = With(ill, () => now, m => m.WithFame(new FameRecord(m.Fame.Best, 1)));
        Ensure(home.CanPerform(moe) == ShowWait.None, "a healthy pet can go on");
        // (only while somebody is there, so in small steps)
        for (var steps = 0; steps < 6 * 24 * 14 && home.PreviewPetState(moe).Care.Condition != CareCondition.Sick; steps++)
        {
            home.AdvanceAll();
            now = now.AddMinutes(10);
        }

        Ensure(home.PreviewPetState(moe).Care.Condition == CareCondition.Sick && home.Companions.Single().PetState.Care.Condition != CareCondition.Sick,
            "it falls ill between two saves");
        Ensure(home.CanPerform(moe) == ShowWait.Poorly && home.Perform(moe, 6) == null, "a pet that has fallen ill since stays off the stage");
    }

    // The game closes after the goodbye was marked and before the pet's record is gone.
    private static void InterruptGoodbye(MemoryHouseholdStore store, HouseholdSession home, int slot)
    {
        store.FailDeletes = true;
        try
        {
            home.SayGoodbye(slot);
        }
        catch (System.IO.IOException)
        {
        }

        store.FailDeletes = false;
    }

    private static void CheckSave()
    {
        const string head = "<household version=\"2\" active=\"2\"><companions>" +
            "<companion slot=\"2\" adopted=\"639028224000000000\" kind=\"1\" /></companions><celebrations /><keepsakes />";
        var old = HouseholdManifestCodec.Decode(head + "</household>");
        Ensure(old.Fame.IsEmpty && old.Show == null && !HouseholdManifestCodec.Encode(old).Contains("<fame") && !HouseholdManifestCodec.Encode(old).Contains("<show"),
            "a home from before the show is written as it was");
        var show = new ShowRecord(ulong.MaxValue, new ShowEntry(105000, 2, 812, 101, "Zoë & <Bo>", PetBreed.Beagle, PetCoat.Tricolor, new[] { 0, 0, 700, 0, 900, 0, 0 }), new[] { 1, 0, 3, 12 }, 4);
        var fame = new FameRecord(new Dictionary<PetBreed, int> { [PetBreed.Beagle] = 812, [PetBreed.Koi] = 90 }, 2);
        var again = HouseholdManifestCodec.Decode(HouseholdManifestCodec.Encode(old.WithFame(fame).WithShow(show)));
        var entry = again.Show.Entry;
        Ensure(again.Fame.Total == 902 && again.Fame.Titles == 2 && again.Show.Seed == ulong.MaxValue && again.Show.Skipped == 4 && again.Show.Ribbons.SequenceEqual(new[] { 1, 0, 3, 12 }) &&
               entry.Week == 105000 && entry.From == 2 && entry.Strength == 812 && entry.Slot == 101 && entry.Name == "Zoë & <Bo>" && entry.Breed == PetBreed.Beagle &&
               entry.Coat == PetCoat.Tricolor && entry.Points.SequenceEqual(show.Entry.Points), "both round-trip");
        var odd = HouseholdManifestCodec.Decode(head + "<fame titles=\"many\"><best breed=\"9999\" power=\"5\" /><best breed=\"101\" power=\"-4\" /><best breed=\"102\" power=\"70000\" /></fame>" +
            "<show seed=\"3\" ribbons=\"2 x\"><entry week=\"7\" slot=\"2\" breed=\"9999\" points=\"5\" /></show></household>");
        Ensure(odd.Fame.Total == PawPower.MaxPower && odd.Fame.Titles == 0 && odd.Show.Entry == null && odd.Show.Ribbons.SequenceEqual(new[] { 2, 0, 0, 0 }), "what does not read is left out");
        Ensure(HouseholdManifestCodec.Decode(head + "<show seed=\"?\" ribbons=\"1\" /></household>").Show == null, "a show without a seed is a new one");
    }

    private static void Ensure(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException("Home Fame and Ribbon Show: " + message);
    }
}
