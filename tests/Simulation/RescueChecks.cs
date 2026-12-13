using System;
using System.Linq;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

// Little Paws Rescue (adoption story): three candidates from the breeds the household can adopt, with distinct
// names, a personality and a story, the same for the same seed; and a meet-and-greet at the pet's pace that nobody
// can fail.
static class RescueChecks
{
    public static void Run()
    {
        Candidates();
        MeetAndGreet();
        Console.WriteLine("Rescue checks passed.");
    }

    private static void Candidates()
    {
        var catalog = PetCatalog.Default;
        foreach (Species species in Enum.GetValues(typeof(Species)))
        {
            var free = catalog.BreedsOf(species).Where(b => b.Unlock == BreedUnlock.Free).ToList();
            var all = catalog.BreedsOf(species).ToList();
            for (long seed = 1; seed < 40; seed++)
            {
                var some = Rescue.CandidatesFor(species, free, seed);
                Ensure(some.Count == Rescue.Candidates, $"{species}: three candidates even with one free breed");
                Ensure(some.All(c => free.Any(b => b.Breed == c.Breed)), $"{species}: only breeds the household can adopt");
                Ensure(some.Select(c => c.Name).Distinct().Count() == Rescue.Candidates, $"{species}: distinct names");
                Ensure(some.All(c => catalog.Get(c.Breed).Coats.Contains(c.Coat) || catalog.Get(c.Breed).Coats.Count == 0),
                    $"{species}: a coat the breed has");
                Ensure(some.All(c => c.Story.Contains(c.Name)), $"{species}: each story is about its pet");
                Ensure(some.Select(c => c.Story.Replace(c.Name, "#")).Distinct().Count() == Rescue.Candidates, $"{species}: no two share a story");
                var again = Rescue.CandidatesFor(species, free, seed);
                Ensure(again.Select(c => (c.Breed, c.Coat, c.Name, c.Personality)).SequenceEqual(some.Select(c => (c.Breed, c.Coat, c.Name, c.Personality))),
                    $"{species}: the same seed, the same visit");
                var wide = Rescue.CandidatesFor(species, all, seed);
                Ensure(wide.All(c => catalog.Get(c.Breed).AvailableNow), $"{species}: nothing that is not here yet");
            }

            Ensure(Rescue.CandidatesFor(species, Array.Empty<BreedDefinition>(), 1).Count == 0, "no breeds, no candidates");
        }

        // A street cat already home is not offered again: another street cat comes instead, and none once all are home.
        var cats = catalog.BreedsOf(Species.Cat).Where(b => b.AvailableNow).ToList();
        var oyen = StreetCats.Name(PetCoat.Ginger);
        var allStreet = StreetCats.Coats.Select(StreetCats.Name).ToList();
        for (long seed = 1; seed < 200; seed++)
        {
            var visit = Rescue.CandidatesFor(Species.Cat, cats, seed, new[] { oyen, "Milo" });
            Ensure(visit.All(c => c.Name != oyen), "no second Oyen while Oyen is home");
            Ensure(visit.Where(c => c.Breed == PetBreed.StreetCat).All(c => c.Coat != PetCoat.Ginger && c.Name == StreetCats.Name(c.Coat)),
                "another street cat, with its own name");
            Ensure(Rescue.CandidatesFor(Species.Cat, cats, seed, allStreet).All(c => c.Breed != PetBreed.StreetCat),
                "every street cat home: none offered");
        }

        var personalities = Enumerable.Range(0, 200)
            .Select(seed => Rescue.PersonalityOf(PetCatalog.Default.BreedsOf(Species.Cat)[0], seed)).Distinct().Count();
        Ensure(personalities >= 3, "personalities vary (" + personalities + ")");
    }

    private static void MeetAndGreet()
    {
        foreach (Personality personality in Enum.GetValues(typeof(Personality)))
        {
            var path = Rescue.PathFor(personality);
            Ensure(path.Count == Rescue.Steps && path.Distinct().Count() == Rescue.Steps, personality + ": three different steps");

            var state = new MeetState(personality);
            MeetOutcome outcome = MeetOutcome.Closer;
            foreach (var approach in path)
                (state, outcome) = Rescue.Try(state, approach);
            Ensure(outcome == MeetOutcome.Chosen && state.Perfect, personality + ": its pace wins it over, perfectly");

            state = new MeetState(personality);
            var wrong = Enum.GetValues(typeof(Approach)).Cast<Approach>().First(a => a != path[0]);
            (state, outcome) = Rescue.Try(state, wrong);
            Ensure(outcome == MeetOutcome.BackedOff && state.Step == 0 && state.Slips == 1, personality + ": a slip only backs off");
            foreach (var approach in path)
                (state, outcome) = Rescue.Try(state, approach);
            Ensure(state.Chosen && !state.Perfect, personality + ": it still chooses you after a slip");
            Ensure(Rescue.Try(state, wrong).Outcome == MeetOutcome.Chosen, personality + ": once chosen, it stays chosen");
        }
    }

    private static void Ensure(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException("Rescue check failed: " + description);
    }
}
