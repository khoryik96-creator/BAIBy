using System;
using System.Linq;
using BAIby.Application;
using BAIby.Simulation.Pets;

// The rescue center: one visit a day, three visits and the pet finds a family and joins the wall, titles at 1, 3, 6
// and 10 pets helped (stars once each), nothing lapsing, and the save.
static class ShelterChecks
{
    public static void Run()
    {
        var record = ShelterRecord.Empty;
        var guest = new ShelterPhoto(PetBreed.Tabby, PetCoat.Ginger, "Pip");
        Ensure(Shelter.CanVisit(record, 10) && Shelter.GuestSpecies(0) == Species.Cat && Shelter.GuestSpecies(1) == Species.Dog,
            "the first guest is a cat, then a dog");
        Ensure(Shelter.GuestSeed(2) == Shelter.GuestSeed(2) && Shelter.GuestSeed(2) != Shelter.GuestSeed(3), "the same guest until it is helped");
        var (one, r1) = Shelter.Visit(record, 10, guest);
        Ensure(r1 == VisitResult.Visited && one.Visits == 1 && !Shelter.CanVisit(one, 10), "one visit a day");
        Ensure(Shelter.Visit(one, 10, guest).Result == VisitResult.AlreadyToday, "a second visit the same day waits");
        var (two, _) = Shelter.Visit(one, 14, guest);
        Ensure(two.Visits == 2 && two.Helped == 0, "a missed day takes nothing away");
        var (home, r3) = Shelter.Visit(two, 15, guest);
        Ensure(r3 == VisitResult.FoundFamily && home.Helped == 1 && home.Visits == 0 && home.Wall.Count == 1 && home.Wall[0].Name == "Pip",
            "the third visit finds a family and a photo for the wall");
        Ensure(Shelter.TitleWaiting(home)?.Name == "Kind helper" && Shelter.TitleNow(home) == null, "the first title waits");
        var (titled, stars, name) = Shelter.Celebrate(home);
        Ensure(stars == 15 && name == "Kind helper" && Shelter.TitleNow(titled) == "Kind helper" && Shelter.Celebrate(titled).Stars == 0 &&
               Shelter.NextTitle(titled)?.Name == "Foster friend", "a title pays once");
        var behind = Shelter.Celebrate(new ShelterRecord(6, 0, 20, null, 1));
        Ensure(behind.Stars == 25 + 40 && behind.Title == "Rescue hero" && behind.Record.Titles == 3,
            "titles reached but not yet celebrated are all paid together");
        var many = new ShelterRecord(20, 9, 3, Enumerable.Repeat(guest, 30), 9);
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
        Console.WriteLine("Shelter checks passed.");
    }

    private static void Ensure(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException("Shelter check failed: " + description);
    }
}
