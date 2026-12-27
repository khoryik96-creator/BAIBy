using System;
using System.Linq;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

// The rescue center: one visit a day, three visits and the pet finds a family and joins the wall, titles at 1, 3, 6
// and 10 pets helped (stars once each), nothing lapsing, and the save.
static class ShelterChecks
{
    public static void Run()
    {
        var record = ShelterRecord.Empty;
        var guest = new RescueCandidate(PetBreed.Tabby, PetCoat.Ginger, "Pip", Personality.Shy, "Pip likes <quiet> & \"calm\".");
        Ensure(Shelter.CanVisit(record, 10) && Shelter.GuestSpecies(0) == Species.Cat && Shelter.GuestSpecies(1) == Species.Dog,
            "the first guest is a cat, then a dog");
        Ensure(Shelter.GuestSeed(2) == Shelter.GuestSeed(2) && Shelter.GuestSeed(2) != Shelter.GuestSeed(3), "the same guest until it is helped");
        var (one, r1) = Shelter.Visit(record, 10, guest);
        Ensure(r1 == VisitResult.Visited && one.Visits == 1 && one.Guest == guest && !Shelter.CanVisit(one, 10), "one visit a day");
        Ensure(Shelter.Visit(one, 10, guest).Result == VisitResult.AlreadyToday, "a second visit the same day waits");
        var (two, _) = Shelter.Visit(one, 14, guest);
        Ensure(two.Visits == 2 && two.Helped == 0 && two.Guest == guest && Shelter.Celebrate(two).Record.Guest == guest, "a missed day takes nothing away");
        var (home, r3) = Shelter.Visit(two, 15, guest);
        Ensure(r3 == VisitResult.FoundFamily && home.Helped == 1 && home.Visits == 0 && home.Wall.Count == 1 && home.Wall[0].Name == "Pip" &&
               home.Guest == null,
            "the third visit finds a family and a photo for the wall");
        Ensure(Shelter.TitleWaiting(home)?.Name == "Kind helper" && Shelter.TitleNow(home) == null, "the first title waits");
        var (titled, stars, name) = Shelter.Celebrate(home);
        Ensure(stars == 15 && name == "Kind helper" && Shelter.TitleNow(titled) == "Kind helper" && Shelter.Celebrate(titled).Stars == 0 &&
               Shelter.NextTitle(titled)?.Name == "Foster friend", "a title pays once");
        var behind = Shelter.Celebrate(new ShelterRecord(6, 0, 20, null, 1));
        Ensure(behind.Stars == 25 + 40 && behind.Title == "Rescue hero" && behind.Record.Titles == 3,
            "titles reached but not yet celebrated are all paid together");
        var many = new ShelterRecord(20, 9, 3, Enumerable.Repeat(home.Wall[0], 30), 9);
        Ensure(many.Visits == Shelter.VisitsToHome - 1 && many.Wall.Count == Shelter.WallSize && many.Titles == Shelter.Titles.Count &&
               Shelter.NextTitle(many) == null, "the record keeps to its limits");

        const string empty = "<household version=\"1\" active=\"1\"><companions>" +
            "<companion slot=\"1\" adopted=\"639028224000000000\" /></companions><celebrations /><keepsakes /></household>";
        var manifest = HouseholdManifestCodec.Decode(empty);
        Ensure(!HouseholdManifestCodec.Encode(manifest).Contains("shelter"), "nothing saved before the first visit");
        var payload = HouseholdManifestCodec.Encode(manifest.WithShelter(titled));
        var back = HouseholdManifestCodec.Decode(payload).Shelter;
        Ensure(back.Helped == 1 && back.Visits == 0 && back.LastDay == 15 && back.Titles == 1 && back.Wall.Count == 1 &&
               back.Wall[0].Breed == PetBreed.Tabby && back.Wall[0].Coat == PetCoat.Ginger && back.Wall[0].Name == "Pip",
            "the rescue center round-trips: " + payload);
        var odd = HouseholdManifestCodec.Decode(payload.Replace("breed=\"101\"", "breed=\"9999\"").Replace("helped=\"1\"", "helped=\"x\""));
        Ensure(odd.Shelter.Wall.Count == 0 && odd.Shelter.Helped == 0, "an unknown breed's photo and a bad count are dropped");
        var staying = HouseholdManifestCodec.Encode(manifest.WithShelter(two));
        var kept = HouseholdManifestCodec.Decode(staying).Shelter;
        Ensure(kept.Visits == 2 && kept.Guest.Breed == guest.Breed && kept.Guest.Coat == guest.Coat && kept.Guest.Name == guest.Name &&
               kept.Guest.Personality == guest.Personality && kept.Guest.Story == guest.Story, "the guest round-trips: " + staying);
        foreach (var broken in new[] { staying.Replace("breed=\"101\"", "breed=\"9999\""), staying.Replace("personality=\"0\"", "personality=\"77\""),
                     staying.Replace("name=\"Pip\"", "name=\"\"") })
            Ensure(broken != staying && HouseholdManifestCodec.Decode(broken).Shelter is { Guest: null, Visits: 2 }, "a guest that doesn't read is left out");
        CheckGuestStays();
        Console.WriteLine("Shelter checks passed.");
    }

    // Between two visits breeds open and names are given: the pet that remembers you is still the one you met.
    private static void CheckGuestStays()
    {
        var now = new DateTimeOffset(2026, 3, 4, 9, 0, 0, TimeSpan.Zero);
        var store = new MemoryHouseholdStore();
        HouseholdSession Open(bool everyBreed) =>
            new HouseholdSession(new BabySimulation(TimeSpan.FromDays(3), TimeSpan.FromHours(8), TimeSpan.FromDays(7), TimeSpan.FromDays(14)),
                new PetSimulation(), store, () => now, null) { UnlockEarnedBreeds = everyBreed };

        var home = Open(false);
        home.AdoptPet("Biscuit", PetAppearance.Default(PetCatalog.Default, PetBreed.MixedBreed));
        for (var helped = 0; helped < 4; helped++)
        {
            home = Open(false);
            var met = home.ShelterGuest();
            Ensure(home.Shelter.Helped == helped && home.Shelter.Guest == null && PetIds.SpeciesOf(met.Breed) == Shelter.GuestSpecies(helped),
                "the next guest is there: " + met.Breed);
            Ensure(!home.NamesAtHome().Contains(met.Name), "with a name of its own");
            var other = Open(true).ShelterGuest();
            Ensure(helped > 0 || other.Breed != met.Breed, "with every breed open somebody else would stay there");
            Ensure(home.VisitShelter(met).Result == VisitResult.Visited, "a first visit");
            for (var visit = 2; visit <= Shelter.VisitsToHome; visit++)
            {
                now = now.AddDays(1);
                home = Open(true);
                if (helped == 0 && visit == 2)
                    home.AdoptPet(met.Name, PetAppearance.Default(PetCatalog.Default, PetBreed.MixedBreed));
                var again = home.ShelterGuest();
                Ensure(again.Breed == met.Breed && again.Coat == met.Coat && again.Name == met.Name && again.Personality == met.Personality &&
                       again.Story == met.Story, $"visit {visit} is to {met.Name} too, not {again.Name}");
                home.VisitShelter(again);
            }

            Ensure(home.Shelter.Helped == helped + 1 && home.Shelter.Wall[0].Name == met.Name && home.Shelter.Wall[0].Breed == met.Breed,
                "and it is the one that finds a family");
            now = now.AddDays(1);
        }

        // A save from before the guest was kept: its next visit keeps it.
        store.ManifestPrimary = HouseholdManifestCodec.Encode(HouseholdManifestCodec.Decode(store.ManifestPrimary)
            .WithShelter(new ShelterRecord(4, 1, PetCareDays.DayNumber(now) - 1, null, 3)));
        home = Open(false);
        var old = home.ShelterGuest();
        home.VisitShelter(old);
        Ensure(Open(true).ShelterGuest().Name == old.Name && Open(true).Shelter.Visits == 2, "an older save keeps its guest from the next visit on");
    }

    private static void Ensure(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException("Shelter check failed: " + description);
    }
}
