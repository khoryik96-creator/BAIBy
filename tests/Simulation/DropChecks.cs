using System;
using System.Collections.Generic;
using System.Linq;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

// Presents (Drops): one every two to four hours worth 1 to 5 stars; seven days in a row with every bar at 75% or more
// give a 50% chance of a rare present (30 stars, or for a pet 5% of the time a palette coat); it all round-trips.
static class DropChecks
{
    private static readonly DateTimeOffset Start = new DateTimeOffset(2026, 3, 1, 9, 0, 0, TimeSpan.Zero);

    public static void Run()
    {
        var record = DropRecord.Start(Start);
        Ensure(!Drops.DropReady(record, 5, Start.AddHours(1.9)), "no present in the first two hours");
        Ensure(Drops.DropReady(record, 5, Start.AddHours(4)), "a present within four hours");
        var amounts = new HashSet<int>();
        var at = Start;
        for (var i = 0; i < 200; i++)
        {
            at = at.AddHours(4);
            var found = Drops.Collect(record, 5, at, true, new List<PetCoat>());
            Ensure(found.Kind == DropKind.Stars && found.Stars >= 1 && found.Stars <= 5, "an everyday present is 1 to 5 stars");
            amounts.Add(found.Stars);
            Ensure(Drops.Collect(found.Record, 5, at, true, null).Kind == DropKind.None, "one present at a time");
            record = found.Record;
        }

        Ensure(amounts.Count == 5, "every amount from 1 to 5 turns up");

        var day = 1000L;
        var run = DropRecord.Start(Start);
        for (var i = 0; i < 6; i++)
            run = Drops.NoteDay(run, 5, day + i, true);
        Ensure(run.Streak == 6 && !run.RareWaiting, "six good days build the run");
        Ensure(Drops.NoteDay(run, 5, day + 5, true) == run, "the same day counts once");
        Ensure(Drops.NoteDay(run, 5, day + 6, false) == run, "a low bar does not count the day");
        Ensure(Drops.NoteDay(run, 5, day + 8, true).Streak == 1, "a gap starts the run again");

        var wins = 0;
        var palettes = 0;
        var stars30 = 0;
        for (var seed = 0; seed < 4000; seed++)
        {
            var r = DropRecord.Start(Start);
            for (var i = 0; i < Drops.StreakDays; i++)
                r = Drops.NoteDay(r, seed, day + i, true);
            Ensure(r.Streak == 0, "the run starts over after the seventh day");
            if (!r.RareWaiting)
                continue;
            wins++;
            Ensure(Drops.DropReady(r, seed, Start), "a rare present is ready at once");
            var found = Drops.Collect(r, seed, Start, true, new List<PetCoat>());
            if (found.Kind == DropKind.Palette)
            {
                palettes++;
                Ensure(Drops.IsPaletteCoat(found.Palette), "a palette is a palette coat");
            }
            else
            {
                Ensure(found.Kind == DropKind.RareStars && found.Stars == Drops.RareStars, "otherwise 30 stars");
                stars30++;
            }

            Ensure(Drops.Collect(r, seed, Start, false, null).Kind != DropKind.Palette, "a baby's rare present is stars");
            Ensure(Drops.Collect(r, seed, Start, true, Drops.PaletteCoats.ToList()).Kind == DropKind.RareStars,
                "with every palette owned it is stars");
        }

        Ensure(wins > 1700 && wins < 2300, "about half of the seven-day runs give a rare present: " + wins);
        Ensure(palettes > 40 && palettes < 160, "about 5% of rare presents are palettes: " + palettes);

        Ensure(new PetDefinitionsProbe().AnyBreedWearsPalettes(), "every breed can wear a palette coat");

        const string empty = "<household version=\"1\" active=\"1\"><companions>" +
            "<companion slot=\"1\" adopted=\"639028224000000000\" /></companions><celebrations /><keepsakes /></household>";
        var manifest = HouseholdManifestCodec.Decode(empty);
        Ensure(!HouseholdManifestCodec.Encode(manifest).Contains("drops"), "nothing is saved before the first present");
        var saved = new DropRecord(Start.UtcTicks, 3, 4, day, true);
        var payload = HouseholdManifestCodec.Encode(manifest.WithDrops(new Dictionary<int, DropRecord> { [1] = saved },
            new[] { PetCoat.Mint, PetCoat.Ginger }));
        var back = HouseholdManifestCodec.Decode(payload);
        var d = back.Drops[1];
        Ensure(d.LastDropTicks == saved.LastDropTicks && d.Count == 3 && d.Streak == 4 && d.LastGoodDay == day && d.RareWaiting,
            "a drop record round-trips");
        Ensure(back.Palettes.Count == 1 && back.Palettes[0] == PetCoat.Mint, "only palette coats are kept as palettes");
        PaletteWear();
        Console.WriteLine("Drop checks passed.");
    }

    // A palette that was won can be put on any pet but a street cat, whose coat is who it is.
    private static void PaletteWear()
    {
        var store = new MemoryHouseholdStore();
        var game = new BabySimulation(TimeSpan.FromDays(3), TimeSpan.FromHours(8), TimeSpan.FromDays(7), TimeSpan.FromDays(14));
        var pets = new PetSimulation();
        var household = new HouseholdSession(game, pets, store, () => Start, null);
        var look = PetAppearance.Default(pets.Catalog, PetBreed.MixedBreed);
        var dog = household.AdoptPet("Biscuit", look);
        var own = pets.Catalog.Get(PetBreed.MixedBreed).Coats;
        Ensure(household.CoatChoices(dog.Slot).SequenceEqual(own), "before the first palette a dog has its own coats");

        store.ManifestPrimary = store.ManifestBackup = HouseholdManifestCodec.Encode(HouseholdManifestCodec.Decode(store.ManifestPrimary)
            .WithDrops(new Dictionary<int, DropRecord>(), new[] { PetCoat.Mint }));
        household = new HouseholdSession(game, pets, store, () => Start, null);
        Ensure(household.CoatChoices(dog.Slot).SequenceEqual(own.Append(PetCoat.Mint)), "then the palette too");
        household.SetPetAppearance(dog.Slot, look.WithCoat(PetCoat.Mint));
        Ensure(new HouseholdSession(game, pets, store, () => Start, null).Companions.Single(c => c.Slot == dog.Slot).PetState.Appearance.Coat ==
            PetCoat.Mint, "a palette stays on");
        var lavender = false;
        try { household.SetPetAppearance(dog.Slot, look.WithCoat(PetCoat.Lavender)); }
        catch (InvalidOperationException) { lavender = true; }
        Ensure(lavender, "one that was not won does not go on");
    }

    private sealed class PetDefinitionsProbe
    {
        public bool AnyBreedWearsPalettes()
        {
            foreach (var breed in PetCatalog.Default.AllBreeds)
            {
                if (!Drops.PaletteCoats.All(breed.OffersCoat))
                    return false;
            }

            return true;
        }
    }

    private static void Ensure(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException("Drop check failed: " + description);
    }
}
