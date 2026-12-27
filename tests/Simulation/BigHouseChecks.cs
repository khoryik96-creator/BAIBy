using System;
using System.Linq;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

// The Big House (home.bighouse): a place for eight little ones, six pets and no fish in the room, dinner, play and nap time
// for everyone by the same rules as in each pet's own room, and the family photos.
static class BigHouseChecks
{
    private static readonly DateTimeOffset Morning = new DateTimeOffset(2026, 6, 10, 9, 0, 0, TimeSpan.Zero);
    private static readonly PetSimulation Pets = new PetSimulation();

    public static void Run()
    {
        Places();
        WhoLivesThere();
        Dinner();
        OnlyWhatWasGiven();
        PlayAndNap();
        EverySpeciesHasItsCare();
        PhotoFaces();
        PhotosAreKept();
        PhotosCount();
        PhotosOfAnotherBuild();
        Console.WriteLine("Big House checks passed.");
    }

    private static PetAppearance Look(Species species)
    {
        var breed = Pets.Catalog.BreedsOf(species).First(one => one.Unlock == BreedUnlock.Free && one.AvailableNow);
        return new PetAppearance(breed.Breed, breed.DefaultCoat, null, PetAccessory.None, Outfit.Sage);
    }

    private sealed class Home
    {
        public DateTimeOffset Now = Morning;
        public readonly MemoryHouseholdStore Store = new MemoryHouseholdStore();
        public readonly FakeEntitlements Owned = new FakeEntitlements(ProductIds.BigHouse);
        public readonly HouseholdSession Session;

        public Home(params Species[] species)
        {
            Session = new HouseholdSession(new BabySimulation(TimeSpan.FromDays(3), TimeSpan.FromHours(4), TimeSpan.FromDays(7),
                TimeSpan.FromDays(12)), Pets, Store, () => Now, Owned);
            foreach (var one in species)
                Session.AdoptPet("Pet" + Session.Companions.Count, Look(one));
        }

        // The same home after a restart.
        public HouseholdSession Reopen() => new HouseholdSession(new BabySimulation(TimeSpan.FromDays(3), TimeSpan.FromHours(4),
            TimeSpan.FromDays(7), TimeSpan.FromDays(12)), Pets, Store, () => Now, Owned);

        public PetState Pet(int slot) => Session.Companions.Single(companion => companion.Slot == slot).PetState;
    }

    private static void Places()
    {
        Ensure(ProductIds.BigHouse == "home.bighouse" && ProductIds.IsKnownFamily(ProductIds.BigHouse), "its product ID is stable");
        Ensure(HouseholdRules.CapacityFor(new FakeEntitlements(ProductIds.BigHouse)) == 8, "it has a place for eight");
        Ensure(HouseholdRules.CapacityFor(new FakeEntitlements(ProductIds.BigHouse, ProductIds.HomeRooms2)) == 8, "and no more with More rooms");
        var offer = PremiumCatalog.Find(PetCatalog.Default, ProductIds.BigHouse);
        Ensure(offer != null && offer.Billing == ShopBilling.Once && offer.Shelf == ShopShelf.Rooms, "it is bought once, on the Rooms shelf");
        var rooms = PremiumCatalog.Find(PetCatalog.Default, ProductIds.HomeRooms2);
        var owner = new FakeEntitlements(ProductIds.BigHouse);
        Ensure(PremiumCatalog.Ownership(owner, rooms, PetCatalog.Default) == ShopOwnership.Included &&
               PremiumCatalog.IncludedIn(owner, rooms, PetCatalog.Default).ProductId == ProductIds.BigHouse, "More rooms is not sold on top of it");
        Ensure(PremiumCatalog.Ownership(new FakeEntitlements(ProductIds.HomeRooms2), offer, PetCatalog.Default) == ShopOwnership.NotOwned,
            "and More rooms does not hold the Big House");

        var without = new HouseholdSession(new BabySimulation(TimeSpan.FromDays(3), TimeSpan.FromHours(4), TimeSpan.FromDays(7),
            TimeSpan.FromDays(12)), Pets, new MemoryHouseholdStore(), () => Morning, NoEntitlements.Instance);
        Ensure(!without.HasBigHouse, "nobody has it to begin with");

        // A refund: the pets beyond the free rooms rest, and nobody is lost.
        var home = new Home(Species.Cat, Species.Dog, Species.Rabbit, Species.Hamster);
        Ensure(home.Session.HasBigHouse && !home.Session.HasResting, "four pets and no More rooms");
        home.Owned.Revoke(ProductIds.BigHouse);
        Ensure(!home.Session.HasBigHouse && home.Session.HasResting && home.Session.Companions.Count == 4, "after a refund two rest");
        home.Owned.Grant(ProductIds.BigHouse);
        Ensure(!home.Session.HasResting, "and a restore wakes them");
    }

    private static void WhoLivesThere()
    {
        var home = new Home(Species.Cat, Species.Fish, Species.Dog, Species.Rabbit, Species.Hamster, Species.Cat, Species.Dog);
        home.Session.Adopt("Mia");
        Ensure(home.Session.Companions.Count == 8 && home.Session.IsFull, "a baby, a fish and six pets fill the home");
        Ensure(home.Session.HousePets.Count == BigHouse.Places && home.Session.HousePets.All(pet => pet.PetState.Species != Species.Fish),
            "the six pets are in the room, without the fish and the baby");
        Throws<InvalidOperationException>(() => home.Session.CareInHouse(home.Session.Companions[1].Slot, HouseTime.Dinner), "a fish stays in its tank");
        Throws<InvalidOperationException>(() => home.Session.CareInHouse(1, HouseTime.Dinner), "a baby is no pet");

        var many = new Home(Enumerable.Repeat(Species.Cat, 7).ToArray());
        Ensure(many.Session.HousePets.Select(pet => pet.Slot).SequenceEqual(new[] { 2, 3, 4, 5, 6, 7 }), "a seventh pet keeps to its own room");
        many.Owned.Revoke(ProductIds.BigHouse);
        Ensure(many.Session.HousePets.Count == 2, "a resting pet is not in the room");
    }

    private static void Dinner()
    {
        var home = new Home(Species.Cat, Species.Dog, Species.Rabbit, Species.Hamster);
        home.Now = Morning.AddHours(6);
        foreach (var pet in home.Session.HousePets)
        {
            var slot = pet.Slot;
            var meter = Pets.Catalog.Get(pet.PetState.Species).FindVerb(BigHouse.CareAt(HouseTime.Dinner, pet.PetState.Species)[0]).Effects[0].Meter;
            var before = home.Session.PreviewPetState(slot).Meter(meter);
            var outcome = home.Session.CareInHouse(slot, HouseTime.Dinner);
            Ensure(outcome.Answer == HouseAnswer.Joined && home.Pet(slot).Meter(meter) > before, pet.PetState.Species + " has its dinner");
        }

        // The bell again at once, and again: nobody is overfed, and once full nothing changes at all.
        for (var again = 0; again < 4; again++)
            foreach (var pet in home.Session.HousePets)
                Ensure(home.Session.CareInHouse(pet.Slot, HouseTime.Dinner).Cue != PetCue.TooFull, pet.PetState.Species + " is never overfed");
        foreach (var pet in home.Session.HousePets)
        {
            var writes = home.Store.SlotStore(pet.Slot).Writes;
            var outcome = home.Session.CareInHouse(pet.Slot, HouseTime.Dinner);
            Ensure(outcome.Answer == HouseAnswer.NoNeed && home.Store.SlotStore(pet.Slot).Writes == writes, pet.PetState.Species + " is full, so nothing happens");
        }
    }

    // What a pet had plenty of was not given, so it meets no want of its own.
    private static void OnlyWhatWasGiven()
    {
        var home = new Home(Species.Rabbit);
        home.Now = Morning.AddHours(6);
        home.Session.ApplyPetCare(2, PetVerb.Hay);
        Ensure(home.Session.CareInHouse(2, HouseTime.Dinner).Given.SequenceEqual(new[] { PetVerb.Greens }), "a full rack: only the greens are given");
        while (!Pets.IsFull(home.Session.PreviewPetState(2)))
            home.Session.ApplyPetCare(2, PetVerb.Greens);
        home.Now = home.Now.AddHours(3);
        while (!Pets.IsFull(home.Session.PreviewPetState(2)))
            home.Session.ApplyPetCare(2, PetVerb.Greens);
        Ensure(home.Session.CareInHouse(2, HouseTime.Dinner).Given.SequenceEqual(new[] { PetVerb.Hay }), "a full tummy: only the hay is given");
        Ensure(home.Session.CareInHouse(2, HouseTime.Dinner).Given.Count == 0, "and plenty of both: nothing is");
        Ensure(home.Session.CareInHouse(2, HouseTime.Nap).Given.Count == 0, "a rabbit's nap is no care");
    }

    private static void PlayAndNap()
    {
        // The same care as in the pet's own room, to the last digit.
        var house = new Home(Species.Cat, Species.Dog, Species.Hamster);
        var rooms = new Home(Species.Cat, Species.Dog, Species.Hamster);
        house.Now = rooms.Now = Morning.AddHours(3);
        foreach (var time in new[] { HouseTime.Play, HouseTime.Nap })
            foreach (var pet in house.Session.HousePets)
            {
                var together = house.Session.CareInHouse(pet.Slot, time);
                var cue = PetCue.Content;
                foreach (var verb in BigHouse.CareAt(time, pet.PetState.Species))
                    cue = rooms.Session.ApplyPetCare(pet.Slot, verb).Cue;
                Ensure(together.Cue == cue && PetSaveCodec.Encode(house.Pet(pet.Slot)) == PetSaveCodec.Encode(rooms.Pet(pet.Slot)),
                    $"{pet.PetState.Species}: {time} is the care of its own room");
            }

        // A rabbit has no nap to give: it lies down with the others, and nothing is saved.
        var rabbit = new Home(Species.Rabbit);
        var writes = rabbit.Store.SlotStore(2).Writes;
        Ensure(rabbit.Session.CareInHouse(2, HouseTime.Nap).Answer == HouseAnswer.Joined && rabbit.Store.SlotStore(2).Writes == writes,
            "a rabbit simply lies down");
    }

    private static void EverySpeciesHasItsCare()
    {
        foreach (Species species in Enum.GetValues(typeof(Species)))
            foreach (HouseTime time in Enum.GetValues(typeof(HouseTime)))
            {
                var verbs = BigHouse.CareAt(time, species);
                Ensure(species != Species.Fish || verbs.Count == 0, "a fish has nothing to do there");
                foreach (var verb in verbs)
                    Ensure(Pets.Catalog.Get(species).FindVerb(verb) != null, $"{species}: {verb} is one of its cares");
                if (species != Species.Fish && time != HouseTime.Nap)
                    Ensure(verbs.Count > 0, $"{species}: {time} is for everyone");
            }
    }

    private static FamilyPhoto Photo(Home home, params PhotoFace[] faces)
    {
        var there = home.Session.HousePets;
        return new FamilyPhoto(home.Now.UtcTicks, there.Select((pet, i) => new PhotoPet(pet.Name, pet.PetState.Appearance,
            pet.PetState.Stage, i < faces.Length ? faces[i] : PhotoFace.Smile)));
    }

    private static void PhotoFaces()
    {
        var dice = new Random(5);
        var awake = Enumerable.Repeat((false, false), 6).ToList();
        int shots = 0, bad = 0, row = 0, most = 0;
        for (; shots < 3000; shots++)
        {
            var missed = FamilyPhoto.Faces(awake, row, dice).Count(face => face == PhotoFace.Blink || face == PhotoFace.Asleep);
            Ensure(missed <= 1, "at most one spoils it");
            bad += missed;
            row = missed == 0 ? 0 : row + 1;
            most = Math.Max(most, row);
        }

        Ensure(bad > shots * .25 && bad < shots * .36, $"about one in three is spoilt ({bad} of {shots})");
        Ensure(most == 2, "never three in a row");
        var mixed = new[] { (false, false), (true, false), (false, true) };
        for (var i = 0; i < 500; i++)
        {
            var faces = FamilyPhoto.Faces(mixed, 0, dice);
            Ensure(faces[0] <= PhotoFace.Wow && faces[2] == PhotoFace.Smile, "a sleepy one spoils it before the others, and a poorly one smiles");
        }

        for (var i = 0; i < 500; i++)
        {
            Ensure(FamilyPhoto.Faces(new[] { (true, true) }, 0, dice)[0] == PhotoFace.Smile, "a poorly one alone smiles, sleepy or not");
            Ensure(FamilyPhoto.Faces(new[] { (false, false), (true, true) }, 0, dice)[1] == PhotoFace.Smile, "and beside a well one too");
        }

        var six = new Home(Enumerable.Repeat(Species.Cat, 6).ToArray());
        Ensure(Photo(six).IsGolden && Photo(six, PhotoFace.Wow).IsGolden, "all six with open eyes are golden");
        Ensure(!Photo(six, PhotoFace.Blink).IsGolden && Photo(six, PhotoFace.Smile, PhotoFace.Asleep).Spoiler.Name == six.Session.HousePets[1].Name, "one that misses it is named");
        Ensure(!Photo(new Home(Enumerable.Repeat(Species.Cat, 5).ToArray())).IsGolden, "five are not enough");
        Throws<ArgumentException>(() => new FamilyPhoto(1, new PhotoPet[0]), "a photo of nobody");
        Throws<ArgumentException>(() => new FamilyPhoto(1, Photo(six).Pets.Concat(Photo(six).Pets.Take(1))), "a photo of seven");
    }

    private static void PhotosAreKept()
    {
        var home = new Home(Species.Cat, Species.Dog, Species.Rabbit);
        Ensure(home.Session.FamilyAlbum.IsEmpty && !home.Store.ManifestPrimary.Contains("family-photos"), "nothing is saved before the first photo");
        home.Session.KeepFamilyPhoto(Photo(home, PhotoFace.Wow, PhotoFace.Blink));
        var kept = home.Reopen().FamilyAlbum.Photos.Single();
        Ensure(kept.At == home.Now.UtcTicks && kept.Spoiler.Name == home.Session.HousePets[1].Name && kept.Pets[0].Face == PhotoFace.Wow &&
               kept.Pets.Select(pet => pet.Look.Species).SequenceEqual(new[] { Species.Cat, Species.Dog, Species.Rabbit }) &&
               kept.Pets.All(pet => pet.Look.Coat == Look(pet.Look.Species).Coat && pet.Stage == PetStage.Young), "it is the same photo after a restart");

        // It outlives the pets on it.
        home.Session.SayGoodbye(2);
        Ensure(home.Reopen().FamilyAlbum.Photos.Single().Pets.Count == 3, "someone who left stays on it");

        for (var i = 1; i <= FamilyAlbum.Size + 3; i++)
        {
            home.Now = Morning.AddHours(i);
            home.Session.KeepFamilyPhoto(Photo(home));
        }

        var all = home.Reopen().FamilyAlbum.Photos;
        Ensure(all.Count == FamilyAlbum.Size && all[0].At == home.Now.UtcTicks && all[^1].At == Morning.AddHours(4).UtcTicks, "the newest 24, the newest first");
    }

    private static void PhotosCount()
    {
        var home = new Home(Species.Cat);
        long Stars() => home.Session.Progress.LifetimeStars;
        bool Pays()
        {
            var before = Stars();
            home.Session.KeepFamilyPhoto(Photo(home));
            return Stars() > before;
        }

        Ensure(Enumerable.Range(1, 5).All(i => Pays() == i <= FamilyAlbum.CountedPerDay), "three a day bring stars");
        home.Now = Morning.AddDays(1);
        Ensure(Pays(), "and again the next day");

        // A full disk: the album, the stars and the save are as they were.
        home.Now = Morning.AddDays(2);
        var (stars, saved) = (Stars(), home.Store.ManifestPrimary);
        home.Store.FailManifestWrites = true;
        Throws<Exception>(() => home.Session.KeepFamilyPhoto(Photo(home)), "it says when it can't be saved");
        home.Store.FailManifestWrites = false;
        Ensure(home.Session.FamilyAlbum.Photos.Count == 6 && Stars() == stars && home.Store.ManifestPrimary == saved, "and nothing was kept");
    }

    // A later build's breeds, coats, faces and clothes.
    private static void PhotosOfAnotherBuild()
    {
        var home = new Home(Species.Cat, Species.Dog);
        home.Session.KeepFamilyPhoto(Photo(home));
        home.Now = Morning.AddHours(1);
        home.Session.KeepFamilyPhoto(Photo(home, PhotoFace.Blink));
        var text = home.Store.ManifestPrimary;
        FamilyAlbum With(string old, string changed)
        {
            var at = text.IndexOf(old, text.IndexOf("<family-photos", StringComparison.Ordinal), StringComparison.Ordinal);
            Ensure(at > 0, "the save holds " + old);
            return HouseholdManifestCodec.Decode(text[..at] + changed + text[(at + old.Length)..]).FamilyAlbum;
        }

        Ensure(With("face=\"3\"", "face=\"77\"").Photos[0].Pets[0].Face == PhotoFace.Smile, "an unknown face smiles");
        Ensure(With("accessory=\"0\"", "accessory=\"900\"").Photos[0].Pets[0].Look.Accessory == PetAccessory.None, "an unknown thing to wear is taken off");
        Ensure(With($"breed=\"{(int)Look(Species.Cat).Breed}\"", "breed=\"9000\"").Photos.Single().At == Morning.UtcTicks,
            "a photo with an unknown breed is left out, the others stay");
        Ensure(With("at=\"", "at=\"-").Photos.Count == 1, "so is one from no day at all");
    }

    private static void Ensure(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException("Big House: " + description);
    }

    private static void Throws<TException>(Action attempt, string description) where TException : Exception
    {
        try
        {
            attempt();
        }
        catch (TException)
        {
            return;
        }

        throw new InvalidOperationException("Big House: expected " + typeof(TException).Name + ": " + description);
    }
}
