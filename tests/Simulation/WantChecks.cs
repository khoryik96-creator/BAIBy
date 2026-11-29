using System;
using System.Collections.Generic;
using System.Linq;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

// Wants and gifts (PetWants): a pet wants one of its favourites in most waking stretches, never at night; the same
// stretch always wants the same thing; a met want brings a gift about half the time; the shelf round-trips.
static class WantChecks
{
    public static void Run()
    {
        var morning = new DateTimeOffset(2026, 3, 2, 9, 0, 0, TimeSpan.Zero);
        Ensure(!PetWants.TryWant(Species.Dog, 42, morning.AddHours(-6), out _), "no wants at night");
        var wants = 0;
        var gifts = 0;
        var seen = new HashSet<PetVerb>();
        for (var day = 0; day < 60; day++)
        foreach (var hour in new[] { 8, 12, 16 })
        {
            var at = morning.Date.AddDays(day).AddHours(hour);
            var local = new DateTimeOffset(at, TimeSpan.Zero);
            if (!PetWants.TryWant(Species.Dog, 42, local, out var verb))
                continue;
            wants++;
            seen.Add(verb);
            Ensure(PetWants.Favourites(Species.Dog).Contains(verb), "a want is one of its favourites");
            Ensure(PetWants.TryWant(Species.Dog, 42, local.AddHours(3), out var again) && again == verb,
                "the same stretch wants the same thing");
            if (PetWants.GiftFor(Species.Dog, 42, PetWants.StretchOf(local)) != PetGift.None)
                gifts++;
        }

        Ensure(wants > 100 && wants < 170, "most waking stretches have a want: " + wants);
        Ensure(seen.Count == 3, "every favourite comes up");
        Ensure(gifts > wants / 4 && gifts < wants * 3 / 4, "about half the met wants bring a gift: " + gifts);
        foreach (Species species in Enum.GetValues(typeof(Species)))
            Ensure(PetWants.Gifts(species).All(g => g != PetGift.None && PetWants.GiftName(g) != "something"), "every gift has a name");

        const string empty = "<household version=\"1\" active=\"1\"><companions>" +
            "<companion slot=\"1\" adopted=\"639028224000000000\" /></companions><celebrations /><keepsakes /></household>";
        var manifest = HouseholdManifestCodec.Decode(empty);
        Ensure(!HouseholdManifestCodec.Encode(manifest).Contains("gifts"), "nothing is saved before the first want");
        var shelf = new[] { new GiftRecord(1, PetGift.Stick, morning.UtcTicks), new GiftRecord(1, PetGift.Acorn, morning.AddHours(4).UtcTicks) };
        var payload = HouseholdManifestCodec.Encode(manifest.WithGifts(shelf, new Dictionary<int, long> { [1] = 77 }));
        var back = HouseholdManifestCodec.Decode(payload);
        Ensure(back.Gifts.Count == 2 && back.Gifts[0].Gift == PetGift.Stick && back.Gifts[1].Gift == PetGift.Acorn && back.WantsMet[1] == 77,
            "the shelf and the met want round-trip");
        Ensure(HouseholdManifestCodec.Decode(payload.Replace("kind=\"4\"", "kind=\"999\"")).Gifts.Count == 1, "an unknown gift is dropped");
        var many = Enumerable.Range(0, PetWants.MaxGifts + 5).Select(i => new GiftRecord(1, PetGift.Leaf, morning.UtcTicks + i));
        Ensure(manifest.WithGifts(many, new Dictionary<int, long>()).Gifts.Count == PetWants.MaxGifts, "the shelf keeps the newest gifts");
        // A personality leans the wants: a playful dog wants fetch more often than a calm one does.
        int Count(Personality personality, PetVerb verb)
        {
            var n = 0;
            for (var day = 0; day < 200; day++)
            foreach (var hour in new[] { 8, 12, 16 })
            {
                var local = new DateTimeOffset(morning.Date.AddDays(day).AddHours(hour), TimeSpan.Zero);
                if (PetWants.TryWant(Species.Dog, 7, local, out var v, personality) && v == verb)
                    n++;
            }

            return n;
        }

        Ensure(Count(Personality.Playful, PetVerb.Fetch) > Count(Personality.Calm, PetVerb.Fetch) * 3 / 2,
            "a playful dog wants fetch more often");
        Ensure(PetWants.Leaning(Species.Cat, Personality.Calm) == PetVerb.Brush && PetWants.Leaning(Species.Dog, Personality.Curious) == PetVerb.Walk,
            "each personality has a leaning");
        var minds = HouseholdManifestCodec.Decode(HouseholdManifestCodec.Encode(
            manifest.WithPersonalities(new Dictionary<int, Personality> { [1] = Personality.Shy })));
        Ensure(minds.Personalities[1] == Personality.Shy, "a personality round-trips");
        Ensure(!HouseholdManifestCodec.Encode(manifest).Contains("personalities"), "nothing is saved without one");
        Console.WriteLine("Want checks passed.");
    }

    private static void Ensure(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException("Want check failed: " + description);
    }
}
