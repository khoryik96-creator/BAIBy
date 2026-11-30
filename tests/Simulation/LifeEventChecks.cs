using System;
using System.Collections.Generic;
using System.Linq;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

// Life events: every moment has two or three choices that each grow a trait; every species has a few; about two days
// in three bring one, never the same twice running; traits add up, lead in order and round-trip.
static class LifeEventChecks
{
    public static void Run()
    {
        foreach (var e in LifeEvents.All)
        {
            Ensure(e.Choices.Count >= 2 && e.Choices.Count <= 3, "two or three choices: " + e.Id);
            Ensure(e.Text.Contains("{0}") && e.Choices.All(c => c.Outcome.Contains("{0}") && c.Label.Length > 0), "named lines: " + e.Id);
            Ensure(e.Choices.Select(c => c.Trait).Distinct().Count() == e.Choices.Count, "each choice grows a different trait: " + e.Id);
            Ensure(string.Format(e.Text, "Pip", "Sam").Length > 0 && e.Choices.All(c => string.Format(c.Label, "Pip", "Sam").Length > 0 &&
                string.Format(c.Outcome, "Pip", "Sam").Length > 0), "the text formats: " + e.Id);
            Ensure(e.Social == SocialKind.None || e.Text.Contains("{1}"), "a social moment names the friend: " + e.Id);
        }

        foreach (var e in LifeEvents.BabyEvents)
        {
            Ensure(e.Choices.Count >= 2 && e.Choices.Count <= 3 && e.Text.Contains("{0}") && e.Choices.All(c => c.Outcome.Contains("{0}")),
                "a baby moment has named choices: " + e.Id);
            Ensure(e.Choices.Select(c => c.Trait).Distinct().Count() == e.Choices.Count, "different traits: " + e.Id);
            Ensure(string.Format(e.Text, "Pip", "Sam").Length > 0 && e.Choices.All(c => string.Format(c.Label, "Pip", "Sam").Length > 0 &&
                string.Format(c.Outcome, "Pip", "Sam").Length > 0), "a baby moment formats: " + e.Id);
            Ensure(LifeEvents.Find(e.Id) == e, "a baby moment is found by id: " + e.Id);
        }

        var all = LifeEvents.All.Concat(LifeEvents.BabyEvents).Select(e => e.Id).ToList();
        Ensure(all.Distinct().Count() == all.Count, "ids are unique");
        var babyDays = 0;
        for (long day = 1000; day < 1300; day++)
        {
            var e = LifeEvents.ForBaby(3, day, null, skill => true);
            if (e != null)
            {
                babyDays++;
                Ensure(LifeEvents.BabyEvents.Contains(e), "a baby gets baby moments");
            }

            var newborn = LifeEvents.ForBaby(3, day, null, skill => false);
            Ensure(newborn == null || newborn.Needs == MotorSkill.None, "a newborn only gets moments for any age");
        }

        Ensure(babyDays > 160 && babyDays < 240, "a baby has a moment about two days in three: " + babyDays);
        foreach (Species species in Enum.GetValues(typeof(Species)))
            Ensure(LifeEvents.All.Count(e => e.HappensTo(species)) >= 2, "every species has moments: " + species);

        var days = 0;
        string last = null;
        for (long day = 1000; day < 1300; day++)
        {
            var e = LifeEvents.For(Species.Dog, 11, day, last);
            if (e == null)
                continue;
            days++;
            Ensure(e.HappensTo(Species.Dog), "a dog's moment fits a dog");
            Ensure(e.Id != last, "never the same moment twice running");
            last = e.Id;
        }

        Ensure(days > 160 && days < 240, "about two days in three: " + days);

        var record = TraitRecord.Empty.Answer(5, "pet.thunder", Trait.Gentle).Answer(6, "dog.puddle", Trait.Playful)
            .Answer(7, "pet.visitor", Trait.Gentle);
        Ensure(record.Points[Trait.Gentle] == 2 && record.Points[Trait.Playful] == 1 && record.LastDay == 7 && record.LastId == "pet.visitor",
            "answers add up");
        var leading = LifeEvents.Leading(record.Points);
        Ensure(leading.Count == 2 && leading[0] == Trait.Gentle && leading[1] == Trait.Playful, "the strongest traits lead");
        Ensure(LifeEvents.Leading(TraitRecord.Empty.Points).Count == 0, "no traits before the first choice");

        const string empty = "<household version=\"1\" active=\"1\"><companions>" +
            "<companion slot=\"1\" adopted=\"639028224000000000\" /></companions><celebrations /><keepsakes /></household>";
        var manifest = HouseholdManifestCodec.Decode(empty);
        Ensure(!HouseholdManifestCodec.Encode(manifest).Contains("traits"), "nothing is saved before the first moment");
        var payload = HouseholdManifestCodec.Encode(manifest.WithTraits(new Dictionary<int, TraitRecord> { [1] = record }));
        var back = HouseholdManifestCodec.Decode(payload).Traits[1];
        Ensure(back.LastDay == 7 && back.LastId == "pet.visitor" && back.Points[Trait.Gentle] == 2 && back.Points[Trait.Playful] == 1,
            "traits round-trip");
        Ensure(HouseholdManifestCodec.Decode(payload.Replace("1:2", "77:2")).Traits[1].Points.Count == 1, "an unknown trait is dropped");
        Console.WriteLine("Life event checks passed.");
    }

    private static void Ensure(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException("Life event check failed: " + description);
    }
}
