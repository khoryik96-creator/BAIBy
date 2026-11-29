using System;
using System.Collections.Generic;
using System.Linq;
using BAIby.Application;
using BAIby.Simulation;

// The toddler chapter: meals add foods, nappy changes become potty times, a playdate makes a first friend; each goal is
// celebrated once; the record round-trips.
static class ToddlerChecks
{
    public static void Run()
    {
        var record = ToddlerRecord.Empty;
        var (first, after) = ToddlerChapter.Celebrate(record);
        Ensure(first.SequenceEqual(new[] { ToddlerGoal.FirstSentence }), "becoming a toddler celebrates the first sentence");
        Ensure(ToddlerChapter.Celebrate(after).Goals.Count == 0, "and only once");

        record = after;
        foreach (Food food in Enum.GetValues(typeof(Food)))
        {
            record = ToddlerChapter.AfterCare(record, CareAction.Feed, food);
            record = ToddlerChapter.AfterCare(record, CareAction.Feed, food);
        }

        Ensure(record.Foods.Count == ToddlerChapter.FoodCount, "each food counts once");
        var (foods, afterFoods) = ToddlerChapter.Celebrate(record);
        Ensure(foods.SequenceEqual(new[] { ToddlerGoal.NewFoods }), "every food tried completes the foods goal");

        record = afterFoods;
        for (var i = 0; i < ToddlerChapter.PottyTimes - 1; i++)
            record = ToddlerChapter.AfterCare(record, CareAction.ChangeDiaper, Food.Milk);
        Ensure(ToddlerChapter.Celebrate(record).Goals.Count == 0, "four potty times are not yet trained");
        record = ToddlerChapter.AfterCare(record, CareAction.ChangeDiaper, Food.Milk);
        record = ToddlerChapter.AfterCare(record, CareAction.ChangeDiaper, Food.Milk);
        Ensure(record.Potty == ToddlerChapter.PottyTimes, "potty times stop counting at the goal");
        var (potty, afterPotty) = ToddlerChapter.Celebrate(record);
        Ensure(potty.SequenceEqual(new[] { ToddlerGoal.PottyTrained }), "five potty times: trained");

        var (friend, done) = ToddlerChapter.Celebrate(ToddlerChapter.WithFriend(afterPotty));
        Ensure(friend.SequenceEqual(new[] { ToddlerGoal.FirstFriend }) && ToddlerChapter.DoneCount(done) == 4, "a playdate completes the chapter");
        Ensure(ToddlerChapter.AfterCare(done, CareAction.Play, Food.Milk) == done, "other care leaves the chapter alone");

        const string empty = "<household version=\"1\" active=\"1\"><companions>" +
            "<companion slot=\"1\" adopted=\"639028224000000000\" /></companions><celebrations /><keepsakes /></household>";
        var manifest = HouseholdManifestCodec.Decode(empty);
        Ensure(!HouseholdManifestCodec.Encode(manifest).Contains("toddlers"), "nothing is saved before the chapter");
        var saved = new ToddlerRecord(new[] { Food.Banana, Food.Oats }, 3, true, new[] { ToddlerGoal.FirstSentence, ToddlerGoal.FirstFriend });
        var back = HouseholdManifestCodec.Decode(HouseholdManifestCodec.Encode(
            manifest.WithToddlers(new Dictionary<int, ToddlerRecord> { [1] = saved }))).Toddlers[1];
        Ensure(back.Foods.SequenceEqual(saved.Foods) && back.Potty == 3 && back.Friend &&
               back.Celebrated.SequenceEqual(saved.Celebrated), "the chapter round-trips");
        Console.WriteLine("Toddler checks passed.");
    }

    private static void Ensure(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException("Toddler check failed: " + description);
    }
}
