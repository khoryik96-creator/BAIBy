using System;
using System.Linq;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

// Rescue & Raise milestone 1: a dog's or cat's profile (sex, trait, stats, tricks), training sessions, the daily limit,
// stars for a trick learned, and the save.
static class ProfileChecks
{
    private static readonly DateTimeOffset Start = new DateTimeOffset(2026, 1, 1, 8, 0, 0, TimeSpan.Zero);
    private static readonly PetAppearance Ginger = new PetAppearance(PetBreed.DomesticShorthair, PetCoat.Ginger, null,
        PetAccessory.Collar, Outfit.Sky);

    public static void Run()
    {
        CheckBorn();
        CheckTraining();
        CheckHousehold();
        Console.WriteLine("Pet profile checks passed.");
    }

    private static void CheckBorn()
    {
        var a = PetProfile.Born(12345);
        var b = PetProfile.Born(12345);
        Ensure(a.Sex == b.Sex && a.Trait == b.Trait && a.Points(PetStat.Smarts) == b.Points(PetStat.Smarts) &&
               a.Points(PetStat.Charm) == b.Points(PetStat.Charm), "the same seed gives the same pet");
        int girls = 0, boys = 0;
        var traits = new int[5];
        for (long seed = 0; seed < 400; seed++)
        {
            var p = PetProfile.Born(PetProfile.SeedFor(Start.AddMinutes(seed * 7), 2));
            if (p.Sex == PetSex.Girl) girls++; else boys++;
            traits[(int)p.Trait]++;
            foreach (PetStat stat in Enum.GetValues(typeof(PetStat)))
                Ensure(p.Points(stat) >= 0 && p.Points(stat) <= 25 && p.Stars(stat) >= 1 && p.Stars(stat) <= 2,
                    "a newborn's stats are one or two stars");
            Ensure(p.Stars(PetProfile.Favours(p.Trait)) == 2, "the trait's stat starts a star up");
            Ensure(p.SessionsLeft(9) == PetProfile.SessionsPerDay && p.Known(Species.Dog).Count == 0, "nothing trained yet");
        }

        Ensure(girls > 120 && boys > 120 && traits.All(n => n > 30), $"girls and boys, and every trait, turn up ({girls}/{boys})");
        Ensure(PetProfile.HasTricks(Species.Dog) && PetProfile.HasTricks(Species.Cat) && !PetProfile.HasTricks(Species.Fish),
            "dogs and cats learn tricks");
        Ensure(PetProfile.TricksFor(Species.Dog, false).Count == 9 && PetProfile.TricksFor(Species.Cat, false).Count == 10 &&
               PetProfile.TricksFor(Species.Dog).All(t => t.Stars >= 1 && t.Stars <= 5), "each species has its tricks");
        Ensure(PetProfile.TricksFor(Species.Dog).Count(t => t.Stars == 1) >= 2 &&
               PetProfile.TricksFor(Species.Cat).Count(t => t.Stars == 1) >= 2, "a new pet can start on a few tricks");
    }

    private static void CheckTraining()
    {
        var p = new PetProfile(PetSex.Boy, Trait.Curious, 0, 0, 0, null, long.MinValue, 0);
        Ensure(p.Train(Species.Cat, PetTrick.DogSit, 3, 5) == null, "a cat cannot learn a dog's trick");
        var one = p.Train(Species.Dog, PetTrick.DogSit, 3, 5);
        Ensure(one.Points == 7 && one.Profile.Points(PetStat.Smarts) == 7 && one.Profile.PracticeOf(PetTrick.DogSit) == 3 &&
               !one.Learned && one.Profile.SessionsLeft(5) == 2, "three good tries: practice, points (trait doubles) and a bonus");
        var two = one.Profile.Train(Species.Dog, PetTrick.DogSit, 2, 5);
        Ensure(two.Learned && two.Profile.Knows(PetTrick.DogSit) && two.Points == 4 &&
               two.Profile.Known(Species.Dog).SequenceEqual(new[] { PetTrick.DogSit }), "five good tries learn the trick");
        var three = two.Profile.Train(Species.Dog, PetTrick.DogSit, 3, 5);
        Ensure(!three.Learned && three.Profile.SessionsLeft(5) == 0, "practising a known trick still trains, and uses a session");
        Ensure(three.Profile.Train(Species.Dog, PetTrick.DogPaw, 3, 5) == null, "three sessions a day");
        Ensure(three.Profile.SessionsLeft(6) == 3 && three.Profile.Train(Species.Dog, PetTrick.DogPaw, 1, 6) != null,
            "a new day brings new sessions");
        Ensure(three.Profile.Points(PetStat.Smarts) == 18 && three.Profile.Stars(PetStat.Smarts) == 1, "18 points is still one star");

        var shy = new PetProfile(PetSex.Girl, Trait.Gentle, 0, 0, 0, null, long.MinValue, 0);
        var beg = PetProfile.Find(PetTrick.DogBeg);
        Ensure(!shy.CanLearn(beg), "Beg needs two stars of Charm");
        var tried = shy.Train(Species.Dog, PetTrick.DogBeg, 3, 1);
        Ensure(tried.Profile.PracticeOf(PetTrick.DogBeg) == 0 && tried.Profile.Points(PetStat.Charm) == 7,
            "before the stars, trying trains the stat but not the trick");
        var ready = new PetProfile(PetSex.Girl, Trait.Gentle, 0, 0, 19, null, long.MinValue, 0);
        var star = ready.Train(Species.Dog, PetTrick.DogSit, 0, 1);
        Ensure(!star.StarUp && star.Points == 0, "no good tries, no points");
        var up = ready.Train(Species.Dog, PetTrick.CatLoaf, 1, 1);
        Ensure(up == null, "a dog cannot do a cat's trick");
        var charm = ready.Train(Species.Dog, PetTrick.DogBeg, 1, 1);
        Ensure(charm.StarUp && charm.Profile.Stars(PetStat.Charm) == 2 && charm.Profile.PracticeOf(PetTrick.DogBeg) == 0,
            "a stat that crosses 20 gains a star (the trick waits for the next session)");

        var full = new PetProfile(PetSex.Girl, Trait.Brave, 500, -4, 100, null, 3, 99);
        Ensure(full.Points(PetStat.Smarts) == 100 && full.Points(PetStat.Energy) == 0 && full.Stars(PetStat.Smarts) == 5 &&
               full.SessionsLeft(3) == 0, "a profile keeps to its limits");
    }

    private static void CheckHousehold()
    {
        var game = new BabySimulation(TimeSpan.FromDays(3), TimeSpan.FromHours(4), TimeSpan.FromDays(7), TimeSpan.FromDays(12));
        var pets = new PetSimulation();
        var now = Start;
        var store = new MemoryHouseholdStore();
        var household = new HouseholdSession(game, pets, store, () => now, null);
        var pip = household.AdoptPet("Pip", Ginger);
        var born = household.ProfileOf(pip.Slot);
        Ensure(born != null && household.ProfileOf(pip.Slot).Sex == born.Sex && household.ProfileOf(1) == null,
            "a cat has its born profile; an empty slot has none");
        Ensure(!store.ManifestPrimary.Contains("<profiles"), "nothing is saved before training");
        var trick = PetProfile.TricksFor(Species.Cat).First(t => born.CanLearn(t));
        var starsBefore = household.Progress.Stars;
        household.Train(pip.Slot, trick.Trick, 3);
        var result = household.Train(pip.Slot, trick.Trick, 3);
        Ensure(result.Learned && household.ProfileOf(pip.Slot).Knows(trick.Trick), "the cat learns a trick");
        Ensure(household.Progress.Stars == starsBefore + HouseholdSession.TrickStars, "a trick learned pays stars");
        Ensure(store.ManifestPrimary.Contains("<profiles"), "training saves the profile");

        var reopened = new HouseholdSession(game, pets, store, () => now, null);
        var back = reopened.ProfileOf(pip.Slot);
        Ensure(back.Knows(trick.Trick) && back.Sex == born.Sex && back.Trait == born.Trait && back.SessionsLeft(reopened.TrainingDay(pip.Slot)) == 1 &&
               back.Points(trick.Stat) == household.ProfileOf(pip.Slot).Points(trick.Stat), "the profile reopens");

        reopened.SayGoodbye(pip.Slot);
        var tig = reopened.AdoptPet("Tig", Ginger);
        Ensure(tig.Slot == pip.Slot && reopened.ProfileOf(tig.Slot).Known(Species.Cat).Count == 0,
            "a new pet in the same room starts its own profile");

        const string empty = "<household version=\"2\" active=\"2\"><companions>" +
            "<companion slot=\"2\" adopted=\"639028224000000000\" kind=\"1\" /></companions><celebrations /><keepsakes />" +
            "<profiles><profile slot=\"2\" sex=\"1\" trait=\"3\" smarts=\"40\" energy=\"x\" charm=\"5\" day=\"7\" sessions=\"1\" practice=\"0:5\" />" +
            "<profile slot=\"3\" sex=\"1\" trait=\"3\" smarts=\"40\" energy=\"9\" charm=\"5\" day=\"7\" sessions=\"1\" practice=\"0:5 999:2 1:x 2:3\" />" +
            "</profiles></household>";
        var decoded = HouseholdManifestCodec.Decode(empty);
        Ensure(!decoded.Profiles.ContainsKey(2) && decoded.Profiles.TryGetValue(3, out var three) && three.Knows(PetTrick.DogSit) &&
               three.PracticeOf(PetTrick.DogShake) == 3 && three.Practice.Count == 2 && three.Sex == PetSex.Boy &&
               three.Trait == Trait.Curious, "a bad profile is dropped and unknown tricks are skipped");
        var again = HouseholdManifestCodec.Decode(HouseholdManifestCodec.Encode(decoded)).Profiles[3];
        Ensure(again.Points(PetStat.Smarts) == 40 && again.Points(PetStat.Energy) == 9 && again.TrainedDay == 7 &&
               again.SessionsThatDay == 1 && again.PracticeOf(PetTrick.DogShake) == 3, "a profile round-trips");
        CheckShowtime();
    }

    // Showtime tricks: six for each species, sold as its pack; the household trains and shows them only while it owns it.
    private static void CheckShowtime()
    {
        foreach (var species in new[] { Species.Dog, Species.Cat })
        {
            var everyday = PetProfile.TricksFor(species, false);
            var showtime = PetProfile.TricksFor(species, true);
            Ensure(everyday.Count >= 9 && everyday.All(t => !t.Premium) && showtime.Count == 6 &&
                   showtime.All(t => t.ProductId == PetProfile.ShowtimeProduct(species) && t.Stars == 1),
                species + " has six Showtime tricks in its pack, ready to learn once owned");
        }

        Ensure(PetProfile.ShowtimeProduct(Species.Rabbit) == null && ProductIds.IsKnownFamily(PetProfile.DogShowtime) &&
               ProductIds.IsKnownFamily(PetProfile.CatShowtime), "only dogs and cats have Showtime packs, with catalogue IDs");

        var game = new BabySimulation(TimeSpan.FromDays(3), TimeSpan.FromHours(4), TimeSpan.FromDays(7), TimeSpan.FromDays(12));
        var pets = new PetSimulation();
        var now = Start;
        var store = new MemoryHouseholdStore();
        var free = new HouseholdSession(game, pets, store, () => now, null);
        var pip = free.AdoptPet("Pip", Ginger);
        Ensure(!free.OwnsShowtime(Species.Cat) && !free.OwnsTrick(PetTrick.CatPlayDead) && free.OwnsTrick(PetTrick.CatStretch) &&
               free.Train(pip.Slot, PetTrick.CatPlayDead, 3) == null && free.ProfileOf(pip.Slot).PracticeOf(PetTrick.CatPlayDead) == 0,
            "without the pack, a Showtime trick can't be trained");

        var paid = new HouseholdSession(game, pets, store, () => now, new FakeEntitlements(PetProfile.CatShowtime));
        Ensure(paid.OwnsShowtime(Species.Cat) && !paid.OwnsShowtime(Species.Dog), "the cat pack is for cats");
        paid.Train(pip.Slot, PetTrick.CatPlayDead, 3);
        var learned = paid.Train(pip.Slot, PetTrick.CatPlayDead, 3);
        Ensure(learned.Learned && paid.KnownTricks(pip.Slot).Contains(PetTrick.CatPlayDead), "with the pack, the cat learns Play dead");

        var refunded = new HouseholdSession(game, pets, store, () => now, null);
        Ensure(refunded.ProfileOf(pip.Slot).Knows(PetTrick.CatPlayDead) && !refunded.KnownTricks(pip.Slot).Contains(PetTrick.CatPlayDead),
            "without the pack it stops doing the trick, and keeps what it learned for if the pack comes back");
    }

    private static void Ensure(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException("Pet profile check failed: " + description);
    }
}
