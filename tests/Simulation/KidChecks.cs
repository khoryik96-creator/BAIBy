using System;
using System.Collections.Generic;
using System.Linq;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

// The little kid chapter: the first school day, choosing a hobby, five practices for a showcase and a best friend,
// each celebrated once; playtime only counts once a hobby is chosen; the school and hobby moments are found by id;
// the record round-trips.
static class KidChecks
{
    public static void Run()
    {
        var record = KidRecord.Empty;
        Ensure(KidChapter.AfterPlay(record) == record, "playtime is not practice before a hobby");
        Ensure(KidChapter.Celebrate(record).Goals.Count == 0, "nothing to celebrate at first");
        var (school, afterSchool) = KidChapter.Celebrate(record.With(schoolDay: true));
        Ensure(school.SequenceEqual(new[] { KidGoal.FirstSchoolDay }), "the first school day");
        var (hobby, afterHobby) = KidChapter.Celebrate(afterSchool.With(hobby: KidChapter.HobbyFor(1)));
        Ensure(hobby.SequenceEqual(new[] { KidGoal.PickedHobby }) && afterHobby.Hobby == Hobby.Drawing, "the second choice is drawing");
        record = afterHobby;
        for (var i = 0; i < KidChapter.PracticeTimes + 2; i++)
            record = KidChapter.AfterPlay(record);
        Ensure(record.Practice == KidChapter.PracticeTimes, "practice stops counting at the showcase");
        var (show, afterShow) = KidChapter.Celebrate(record);
        Ensure(show.SequenceEqual(new[] { KidGoal.HobbyShowcase }), "five practices: the showcase");
        var (best, done) = KidChapter.Celebrate(afterShow.With(bestFriend: true));
        Ensure(best.SequenceEqual(new[] { KidGoal.BestFriend }) && KidChapter.DoneCount(done) == 4, "a best friend completes the chapter");
        Ensure(KidChapter.HobbyFor(0) == Hobby.Music && KidChapter.HobbyFor(2) == Hobby.Swimming && KidChapter.HobbyFor(5) == Hobby.None,
            "hobby choices follow the moment");

        Ensure(LifeEvents.Find(KidChapter.SchoolMoment) == LifeEvents.School && LifeEvents.Find(KidChapter.HobbyMoment) == LifeEvents.HobbyChoice,
            "the chapter moments are found by id");
        Ensure(LifeEvents.HobbyChoice.Choices.Count == 3 && LifeEvents.School.Choices.All(c => c.Outcome.Contains("{0}")), "chapter moments read well");

        const string empty = "<household version=\"1\" active=\"1\"><companions>" +
            "<companion slot=\"1\" adopted=\"639028224000000000\" /></companions><celebrations /><keepsakes /></household>";
        var manifest = HouseholdManifestCodec.Decode(empty);
        Ensure(!HouseholdManifestCodec.Encode(manifest).Contains("<kids"), "nothing is saved before the chapter");
        var back = HouseholdManifestCodec.Decode(HouseholdManifestCodec.Encode(
            manifest.WithKids(new Dictionary<int, KidRecord> { [1] = afterShow }))).Kids[1];
        Ensure(back.SchoolDay && back.Hobby == Hobby.Drawing && back.Practice == KidChapter.PracticeTimes && !back.BestFriend &&
               back.Celebrated.SequenceEqual(afterShow.Celebrated), "the chapter round-trips");
        Console.WriteLine("Kid checks passed.");
    }

    private static void Ensure(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException("Kid check failed: " + description);
    }
}
