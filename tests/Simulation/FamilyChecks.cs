using System;
using System.Collections.Generic;
using System.Linq;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

// Babies (docs/families.md): who can have one, what it takes from its parents, the nest, and the save.
static class FamilyChecks
{
    private static readonly DateTimeOffset Start = new DateTimeOffset(2026, 1, 1, 8, 0, 0, TimeSpan.Zero);
    private static readonly PetCatalog Catalog = PetCatalog.Default;

    public static void Run()
    {
        CheckKin();
        CheckBabies();
        CheckHousehold();
        CheckRoom();
        CheckSave();
        Console.WriteLine("Family checks passed.");
    }

    private static FamilyPet Pet(long id, PetBreed breed, PetCoat? coat = null, PetSex sex = PetSex.Girl, Trait trait = Trait.Brave,
        BirthGifts gifts = default, params long[] kin) =>
        new FamilyPet(id, "Pet " + id, new PetAppearance(breed, coat ?? Catalog.Get(breed).DefaultCoat), sex, trait, gifts, kin);

    private static void CheckKin()
    {
        FamilyPet One(long id, params long[] kin) => Pet(id, PetBreed.DomesticShorthair, kin: kin);
        var (mum, dad, other) = (One(1), One(2), One(3));
        var kitten = One(10, Parents.Of(mum, dad).Kin.ToArray());
        var brother = One(11, Parents.Of(mum, dad).Kin.ToArray());
        var half = One(12, Parents.Of(mum, other).Kin.ToArray());
        var cousin = One(13, Parents.Of(half, One(4)).Kin.ToArray());
        var grandchild = One(14, Parents.Of(kitten, other).Kin.ToArray());
        Ensure(!Families.AreFamily(mum, dad) && !Families.AreFamily(kitten, other), "strangers aren't");
        Ensure(Families.AreFamily(kitten, mum) && Families.AreFamily(dad, kitten), "a mother and her child are");
        Ensure(Families.AreFamily(kitten, brother) && Families.AreFamily(kitten, half), "brothers and sisters are, half ones too");
        Ensure(Families.AreFamily(grandchild, mum) && !Families.AreFamily(cousin, kitten), "and a grandmother is, a half cousin isn't");
        Ensure(Parents.Of(kitten, half).Kin.Take(2).SequenceEqual(new long[] { 10, 12 }) &&
               new Parents("", "", Enumerable.Range(1, 90).Select(i => (long)i).ToList()).Kin.Count == Parents.MostKin, "the parents come first, and the list ends");
    }

    private static void CheckBabies()
    {
        const int many = 6000;
        List<Newborn> Litter(FamilyPet mother, FamilyPet father, ulong seed = 77) =>
            Enumerable.Range(0, many).Select(born => Families.Draw(seed, born, Catalog, mother, father)).ToList();
        double Share(List<Newborn> all, Func<Newborn, bool> which) => all.Count(which) / (double)all.Count;
        bool Near(double share, double wanted) => Math.Abs(share - wanted) < 0.03;

        var mum = Pet(1, PetBreed.DomesticShorthair, PetCoat.Ginger, PetSex.Girl, Trait.Brave, new BirthGifts(9, 2, 10));
        var dad = Pet(2, PetBreed.Persian, null, PetSex.Boy, Trait.Gentle, new BirthGifts(4, 6, 10));
        var litter = Litter(mum, dad);
        Ensure(litter.Zip(Litter(mum, dad), (a, b) => a.Breed == b.Breed && a.Coat == b.Coat && a.Gifts.Equals(b.Gifts) && a.Sex == b.Sex).All(same => same),
            "the same seed gives the same baby");
        Ensure(Near(Share(litter, b => b.Breed == mum.Look.Breed), 0.5) && litter.All(b => b.Breed == mum.Look.Breed || b.Breed == dad.Look.Breed), "either's breed");
        Ensure(Near(Share(litter, b => b.Sex == PetSex.Girl), 0.5) && Near(Share(litter, b => b.Trait == Trait.Brave), 0.5) &&
               litter.All(b => b.Trait == Trait.Brave || b.Trait == Trait.Gentle), "a girl or a boy, with a parent's character");
        Ensure(litter.All(b => b.IsShiny || Catalog.Get(b.Breed).OffersCoat(b.Coat)), "in a coat of its breed");
        Ensure(Math.Abs(Share(litter, b => b.IsShiny) - 1 / 32.0) < 0.01, "one in 32 shiny");
        Ensure(litter.All(b => b.Gifts.Charm == 10 && new[] { 4, 5, 9, 10 }.Contains(b.Gifts.Smarts) && new[] { 2, 3, 6, 7 }.Contains(b.Gifts.Energy)),
            "each gift from one or the other, sometimes a point better, never past the best");
        Ensure(Near(Share(litter, b => b.Gifts.Smarts == 5 || b.Gifts.Smarts == 10), 0.25) && Near(Share(litter, b => b.Gifts.Smarts >= 9), 0.5), "one in four better");
        foreach (PetStat stat in Enum.GetValues(typeof(PetStat)))
        {
            var (least, most) = Families.GiftRange(mum.Gifts, dad.Gifts, stat);
            Ensure(litter.Min(b => b.Gifts.Of(stat)) == least && litter.Max(b => b.Gifts.Of(stat)) == most, "the page tells what it can have");
        }

        // The same breed: mostly the parents' coats.
        var gingerDad = Pet(3, PetBreed.DomesticShorthair, PetCoat.Ginger, PetSex.Boy);
        var alike = Litter(mum, gingerDad);
        Ensure(Share(alike, b => b.Coat == PetCoat.Ginger) > 0.8 && alike.Any(b => b.Coat != PetCoat.Ginger && !b.IsShiny), "the parents' coat, now and then another");

        // A dyed coat isn't born with, a shiny one helps, and two help more.
        var dyed = Pet(4, PetBreed.DomesticShorthair, Enum.GetValues(typeof(PetCoat)).Cast<PetCoat>().First(Drops.IsPaletteCoat), PetSex.Boy);
        Ensure(Litter(mum, dyed).All(b => !Drops.IsPaletteCoat(b.Coat)), "never dyed");
        var (star, starDad) = (Pet(5, PetBreed.DomesticShorthair, PetCoat.Shiny), Pet(6, PetBreed.DomesticShorthair, PetCoat.Shiny, PetSex.Boy));
        Ensure(Near(Share(Litter(star, gingerDad), b => b.IsShiny), 1 / 8.0) && Near(Share(Litter(star, starDad), b => b.IsShiny), 0.25), "shiny parents help");

        // Street cats keep a street cat's coat, and no other breed has one.
        var street = Pet(7, PetBreed.StreetCat, null, PetSex.Boy);
        var mixed = Litter(star, street);
        Ensure(mixed.Where(b => b.Breed == PetBreed.StreetCat).All(b => b.Coat == street.Look.Coat) && mixed.Any(b => b.Breed == PetBreed.StreetCat), "a street kitten looks like its parent");

        // Every pair of every breed has babies that can live here.
        foreach (var species in new[] { Species.Cat, Species.Dog })
        {
            var breeds = Catalog.BreedsOf(species).ToList();
            foreach (var a in breeds)
            foreach (var b in breeds)
            {
                for (var born = 0; born < 12; born++)
                {
                    var baby = Families.Draw(5, born, Catalog, Pet(8, a.Breed), Pet(9, b.Breed, null, PetSex.Boy));
                    Catalog.ValidateChoice(new PetAppearance(baby.Breed, baby.Coat));
                }
            }
        }
    }

    private static HouseholdSession Home(MemoryHouseholdStore store, Func<DateTimeOffset> now, bool rooms = true) =>
        new HouseholdSession(new BabySimulation(TimeSpan.FromDays(3), TimeSpan.FromHours(4), TimeSpan.FromDays(7), TimeSpan.FromDays(12)),
            new PetSimulation(), store, now, rooms ? new FakeEntitlements(ProductIds.HomeRooms2) : null);

    // A girl and a boy, whatever the adoptions gave: their adoption's time decides.
    private static (int Girl, int Boy) Pair(HouseholdSession home, ref DateTimeOffset now, PetBreed breed)
    {
        var (girl, boy) = (0, 0);
        for (var i = 0; girl == 0 || boy == 0; i++)
        {
            now = now.AddSeconds(1);
            var slot = home.AdoptPet("Pet " + i, PetAppearance.Default(Catalog, breed)).Slot;
            var isGirl = home.ProfileOf(slot).Sex == PetSex.Girl;
            if (isGirl && girl == 0)
                girl = slot;
            else if (!isGirl && boy == 0)
                boy = slot;
            else
                home.SayGoodbye(slot);
        }

        return (girl, boy);
    }

    private static void Grow(HouseholdSession home, ref DateTimeOffset now, params int[] slots)
    {
        for (var day = 0; day < 60 && slots.Any(slot => home.Companions.First(c => c.Slot == slot).PetState.Stage != PetStage.Grown); day++)
        {
            foreach (var hours in new[] { 0, 6, 5, 13 })
            {
                now = now.AddHours(hours);
                home.AdvanceAll();
                foreach (var slot in slots)
                foreach (var verb in new[] { PetVerb.Feed, PetVerb.Brush, PetVerb.Wand, PetVerb.Fetch, PetVerb.Walk, PetVerb.Nap, PetVerb.Rest, PetVerb.Litter })
                {
                    if (home.PetCatalog.Get(home.Companions.First(c => c.Slot == slot).PetState.Species).Verbs.Any(v => v.Verb == verb))
                        home.ApplyPetCare(slot, verb);
                }
            }
        }
    }

    private static void CheckHousehold()
    {
        var now = Start;
        var store = new MemoryHouseholdStore();
        var home = Home(store, () => now);
        var (girl, boy) = Pair(home, ref now, PetBreed.DomesticShorthair);
        Ensure(home.FamilyOf(girl).Wait == FamilyWait.NoCrown && home.FamilyOf(girl).DaysToCrown == 60 && home.CanMakeNest(girl, boy) == NestWait.Pair &&
               !home.MakeNest(girl, boy) && home.FamilyOf(1) == null && home.ParentsOf(girl) == null, "no crown, no baby");
        home.PreviewFamilies(false);
        Ensure(home.FamilyOf(girl).Wait == FamilyWait.TooYoung, "a kitten is too young");
        Grow(home, ref now, girl, boy);
        Ensure(home.FamilyOf(girl).Wait == FamilyWait.None && home.FamilyOf(boy).Wait == FamilyWait.None,
            $"two grown pets with crowns can: {home.FamilyOf(girl).Wait}, {home.FamilyOf(boy).Wait}");
        Ensure(HouseholdSession.CanPair(home.FamilyOf(girl), home.FamilyOf(boy)) == PairWait.None && home.CanMakeNest(girl, girl) == NestWait.Pair, "not one alone");
        var coins = home.CrownCoins;
        Ensure(coins >= 2 * Families.Price && home.CanMakeNest(boy, girl) == NestWait.None, "there are coins");

        // A write that fails makes no nest and costs nothing.
        store.FailManifestWrites = true;
        try
        {
            home.MakeNest(boy, girl);
            Ensure(false, "the failure is told");
        }
        catch (System.IO.IOException)
        {
        }

        store.FailManifestWrites = false;
        Ensure(home.Nest == null && home.CrownCoins == coins && home.FamilyOf(girl).Wait == FamilyWait.None, "a failed write makes no nest");

        Ensure(home.MakeNest(boy, girl) && home.CrownCoins == coins - Families.Price && home.BabyComesAt == now.AddDays(1) && !home.BabyIsHere, "the baby comes tomorrow");
        var baby = home.Nest.Baby;
        Ensure(home.Nest.Parents.Mother == home.Companions.First(c => c.Slot == girl).Name && home.CanMakeNest(girl, boy) == NestWait.Taken &&
               home.FamilyOf(girl).Wait == FamilyWait.Break && home.FamilyOf(boy).BreakEnds == now.AddDays(14), "the girl is the mother, and both have a break");
        home = Home(store, () => now);
        Ensure(home.Nest.Baby.Breed == baby.Breed && home.Nest.Baby.Coat == baby.Coat && home.Nest.Baby.Gifts.Equals(baby.Gifts) && home.Nest.Baby.Sex == baby.Sex,
            "it is the same baby after a relaunch");

        // A note when it comes, only when a grown-up asked for one.
        Ensure(!home.BabyReminder && home.PlanReminders(now).Count == 0, "no note unless a grown-up wants one");
        home.SetBabyReminder(true);
        home = Home(store, () => now);
        var note = home.PlanReminders(now).Single();
        Ensure(home.BabyReminder && note.IsBaby && note.At == ReminderPlanner.BabyNoteAt(home.BabyComesAt.Value) && note.Text.Contains("kitten"), "a note when the kitten comes: " + note.Text);
        store.FailManifestWrites = true;
        try
        {
            home.SetBabyReminder(false);
            Ensure(false, "the failure is told");
        }
        catch (System.IO.IOException)
        {
        }

        store.FailManifestWrites = false;
        Ensure(home.BabyReminder, "a switch that isn't saved stays where it was");
        try
        {
            home.WelcomeBaby("Early");
            Ensure(false, "not before its time");
        }
        catch (InvalidOperationException)
        {
        }

        // A parent that leaves changes nothing for the baby.
        now = now.AddDays(1);
        var fatherName = home.Companions.First(c => c.Slot == boy).Name;
        home.SayGoodbye(boy);
        home = Home(store, () => now);
        Ensure(home.BabyIsHere && home.CanWelcomeBaby && home.FamilyPets.Count == 1, "it is here");
        var kitten = home.WelcomeBaby("Dot").Slot;
        home = Home(store, () => now);
        var state = home.Companions.First(c => c.Slot == kitten).PetState;
        var profile = home.ProfileOf(kitten);
        Ensure(home.PlanReminders(now).Count == 0, "nobody is told about a baby that has moved in");
        Ensure(home.Nest == null && state.Name == "Dot" && state.Breed == baby.Breed && (baby.Coat == PetCoat.Shiny ? state.Appearance.IsShiny : state.Appearance.Coat == baby.Coat && !state.Appearance.IsShiny) && state.Stage == PetStage.Young &&
               profile.Sex == baby.Sex && profile.Trait == baby.Trait && home.PawOf(kitten).Gifts.Equals(baby.Gifts), "it moves in as it was born");
        Ensure(profile.Points(PetProfile.Favours(baby.Trait)) >= PetProfile.PointsPerStar && home.KnownTricks(kitten).Count == 0, "with a star in what its character is good at");
        Ensure(home.ParentsOf(kitten).Father == fatherName && home.CrownOf(kitten).Crown.Points == 0 &&
               home.FamilyOf(kitten).Pet.Kin.Contains(home.FamilyOf(girl).Pet.Id), "its family is known, and it starts its own crown");
        Ensure(Families.AreFamily(home.FamilyOf(kitten).Pet, home.FamilyOf(girl).Pet), "so it can't have a baby with its mother");
        Ensure(!baby.IsShiny || home.Gate.HasShiny(baby.Breed), "a shiny one is in the book");

        // The break ends by itself; the playtest's next day counts too.
        home.AdvancePetPreview(girl, TimeSpan.FromDays(1));
        Ensure(home.FamilyOf(girl).BreakEnds == now.AddDays(12), "a skipped day is a day");
        now = now.AddDays(12);
        Ensure(home.FamilyOf(girl).BreakEnds == null, "the break is over");
        home.SayGoodbye(kitten);
        Ensure(home.ParentsOf(kitten) == null, "a goodbye takes its page along");
    }

    // The nest holds a room, and a baby that has none waits.
    private static void CheckRoom()
    {
        var now = Start;
        var store = new MemoryHouseholdStore();
        var home = Home(store, () => now);
        var (girl, boy) = Pair(home, ref now, PetBreed.MixedBreed);
        Grow(home, ref now, girl, boy);
        home.PreviewFamilies();
        while (home.CanAdoptPet)
        {
            now = now.AddSeconds(1);
            home.AdoptPet("Nut", PetAppearance.Default(Catalog, PetBreed.SyrianGolden));
        }

        Ensure(home.FamilyOf(girl).Wait == FamilyWait.None && home.CanMakeNest(girl, boy) == NestWait.NoRoom, "a full home has no room for a nest");
        var last = home.Companions.Last().Slot;
        home.SayGoodbye(last);
        Ensure(home.CanAdoptPet && home.MakeNest(girl, boy) && !home.CanAdoptPet && !home.CanAdopt && home.IsFull, "the nest takes the last room");
        now = now.AddDays(3);
        // Fewer rooms: the baby waits, and nothing is lost.
        var small = Home(store, () => now, false);
        Ensure(small.BabyIsHere && !small.CanWelcomeBaby, "it waits for a room");
        home = Home(store, () => now);
        Ensure(home.CanWelcomeBaby && home.WelcomeBaby("Pup").Slot > 0 && home.IsFull, "and moves in when there is one");
        home.PreviewFamilies();
        Ensure(home.CrownCoins == 2 * Families.Price && home.FamilyOf(girl).Wait != FamilyWait.Break && home.FamilyPets.All(card => card.Wait != FamilyWait.TooYoung),
            "the playtest's coins, and everyone is grown");
        Ensure(Home(store, () => now).FamilyPets.All(card => card.Wait != FamilyWait.TooYoung), "also after loading");
    }

    private static void CheckSave()
    {
        const string head = "<household version=\"2\" active=\"2\"><companions>" +
            "<companion slot=\"2\" adopted=\"639028224000000000\" kind=\"1\" /></companions><celebrations /><keepsakes />";
        var old = HouseholdManifestCodec.Decode(head + "</household>");
        Ensure(old.Families.IsEmpty && !HouseholdManifestCodec.Encode(old).Contains("<families"), "a home without a family is written as it was");
        var record = new FamilyRecord(4, new Nest(new Newborn(PetBreed.Persian, PetCoat.Shiny, PetSex.Boy, Trait.Playful, new BirthGifts(3, 10, 7)),
                new Parents("Miso \"M\"", "Otto & co", new long[] { 639028224000000001, 639028224000000002 }), Start.AddDays(9).UtcTicks),
            new Dictionary<int, Parents> { [2] = new Parents("Ma", "Pa", null) }, new Dictionary<int, long> { [2] = Start.AddDays(90).UtcTicks });
        var again = HouseholdManifestCodec.Decode(HouseholdManifestCodec.Encode(old.WithFamilies(record))).Families;
        var (a, b) = (record.Nest, again.Nest);
        Ensure(again.Born == 4 && b.ReadyAt == a.ReadyAt && b.Baby.Breed == a.Baby.Breed && b.Baby.IsShiny && b.Baby.Sex == a.Baby.Sex && b.Baby.Trait == a.Baby.Trait &&
               b.Baby.Gifts.Equals(a.Baby.Gifts) && b.Parents.Mother == a.Parents.Mother && b.Parents.Father == a.Parents.Father && b.Parents.Kin.SequenceEqual(a.Parents.Kin) &&
               again.ParentsOf(2).Father == "Pa" && again.Breaks[2] == record.Breaks[2], "families round-trip");
        var odd = HouseholdManifestCodec.Decode(head + "<families born=\"-2\"><nest ready=\"5\" breed=\"9999\" coat=\"1\" sex=\"0\" trait=\"0\" gifts=\"1 1 1\" />" +
            "<child mother=\"x\" /><child slot=\"2\" kin=\"7 x -3\" /><break slot=\"2\" until=\"x\" /></families></household>").Families;
        Ensure(odd.Born == 0 && odd.Nest == null && odd.Children.Count == 1 && odd.ParentsOf(2).Kin.SequenceEqual(new long[] { 7 }) && odd.Breaks.Count == 0,
            "what does not read is left out");

        // A clock set back makes no wait longer.
        var at = Start.UtcTicks;
        Ensure(a.ComesAt(at) == at + Families.Nesting.Ticks && record.BreakEnds(2, at) == at + Families.Break.Ticks, "a clock set back");
    }

    private static void Ensure(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException("Families: " + message);
    }
}
