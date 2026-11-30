using System;
using System.Collections.Generic;
using System.Linq;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

// The teen chapter: its moments come in order (passion, first job, a talk, the dance); the dance is with friends
// unless a parent allowed the crush storyline; answers record the goals, each celebrated once; it round-trips with
// the parent's choice, which is off by default.
static class TeenChecks
{
    public static void Run()
    {
        var record = TeenRecord.Empty;
        Ensure(TeenChapter.DueMoment(record, false) == TeenChapter.PassionMoment, "a passion comes first");
        record = TeenChapter.Answered(record, TeenChapter.PassionMoment, 1);
        Ensure(record.Passion == Passion.Art, "the second choice is art");
        Ensure(TeenChapter.DueMoment(record, false) == TeenChapter.JobMoment, "then a first job");
        record = TeenChapter.Answered(record, TeenChapter.JobMoment, 0);
        Ensure(TeenChapter.DueMoment(record, false) == TeenChapter.TalkMoment, "then a talk");
        record = TeenChapter.Answered(record, TeenChapter.TalkMoment, 2);
        Ensure(TeenChapter.DueMoment(record, false) == TeenChapter.DanceMoment, "the dance with friends by default");
        Ensure(TeenChapter.DueMoment(record, true) == TeenChapter.CrushMoment, "the shy crush only when a parent allowed it");
        var (goals, celebrated) = TeenChapter.Celebrate(record);
        Ensure(goals.SequenceEqual(new[] { TeenGoal.Passion, TeenGoal.FirstJob, TeenGoal.TalkedItThrough }), "three goals so far");
        record = TeenChapter.Answered(celebrated, TeenChapter.CrushMoment, 0);
        var (dance, done) = TeenChapter.Celebrate(record);
        Ensure(dance.SequenceEqual(new[] { TeenGoal.SchoolDance }) && TeenChapter.DoneCount(done) == 4 &&
               TeenChapter.DueMoment(done, true) == null, "either dance completes the chapter");
        Ensure(TeenChapter.Answered(done, "pet.thunder", 0) == done, "other moments leave the chapter alone");
        foreach (var id in new[] { TeenChapter.PassionMoment, TeenChapter.JobMoment, TeenChapter.TalkMoment, TeenChapter.DanceMoment, TeenChapter.CrushMoment })
        {
            var e = LifeEvents.Find(id);
            Ensure(e != null && e.Choices.Count == 3 && e.Choices.All(c => c.Outcome.Contains("{0}") || id == TeenChapter.TalkMoment),
                "a teen moment reads well: " + id);
        }

        const string empty = "<household version=\"1\" active=\"1\"><companions>" +
            "<companion slot=\"1\" adopted=\"639028224000000000\" /></companions><celebrations /><keepsakes /></household>";
        var manifest = HouseholdManifestCodec.Decode(empty);
        Ensure(!manifest.TeenCrush && !HouseholdManifestCodec.Encode(manifest).Contains("teens"), "the crush storyline is off by default");
        var back = HouseholdManifestCodec.Decode(HouseholdManifestCodec.Encode(
            manifest.WithTeens(new Dictionary<int, TeenRecord> { [1] = celebrated }, true)));
        Ensure(back.TeenCrush && back.Teens[1].Passion == Passion.Art && back.Teens[1].Job && back.Teens[1].Talked && !back.Teens[1].Dance &&
               back.Teens[1].Celebrated.SequenceEqual(celebrated.Celebrated), "the chapter and the parent's choice round-trip");
        Console.WriteLine("Teen checks passed.");
    }

    private static void Ensure(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException("Teen check failed: " + description);
    }
}
