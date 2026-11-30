using System;
using System.Collections.Generic;
using System.Linq;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

// The school kid chapter: the bike moment comes first, the talent show after two homework sessions; five homework
// sessions bring the report card; making up counts; each goal once; the moments are found; the record round-trips.
static class SchoolChecks
{
    public static void Run()
    {
        var record = SchoolRecord.Empty;
        Ensure(SchoolChapter.DueMoment(record) == SchoolChapter.BikeMoment, "the bike comes first");
        record = record.With(bike: true);
        Ensure(SchoolChapter.DueMoment(record) == null, "no talent show before some homework");
        record = SchoolChapter.AfterHomework(SchoolChapter.AfterHomework(record));
        Ensure(SchoolChapter.DueMoment(record) == SchoolChapter.ShowMoment, "the talent show after two homework sessions");
        var (bike, afterBike) = SchoolChapter.Celebrate(record);
        Ensure(bike.SequenceEqual(new[] { SchoolGoal.RodeABike }), "riding a bike is celebrated");
        record = afterBike;
        for (var i = 0; i < SchoolChapter.HomeworkTimes; i++)
            record = SchoolChapter.AfterHomework(record);
        Ensure(record.Homework == SchoolChapter.HomeworkTimes, "homework stops counting at the report card");
        var (report, afterReport) = SchoolChapter.Celebrate(record);
        Ensure(report.SequenceEqual(new[] { SchoolGoal.ReportCard }), "five homework sessions: the report card");
        var (rest, done) = SchoolChapter.Celebrate(afterReport.With(talentShow: true, madeUp: true));
        Ensure(rest.SequenceEqual(new[] { SchoolGoal.TalentShow, SchoolGoal.MadeUp }) && SchoolChapter.DoneCount(done) == 4,
            "the talent show and making up complete the chapter");
        Ensure(SchoolChapter.Celebrate(done).Goals.Count == 0, "each goal once");
        Ensure(LifeEvents.Find(SchoolChapter.BikeMoment) == LifeEvents.Bike && LifeEvents.Find(SchoolChapter.ShowMoment) == LifeEvents.TalentShow,
            "the chapter moments are found by id");

        const string empty = "<household version=\"1\" active=\"1\"><companions>" +
            "<companion slot=\"1\" adopted=\"639028224000000000\" /></companions><celebrations /><keepsakes /></household>";
        var manifest = HouseholdManifestCodec.Decode(empty);
        Ensure(!HouseholdManifestCodec.Encode(manifest).Contains("schoolkids"), "nothing is saved before the chapter");
        var back = HouseholdManifestCodec.Decode(HouseholdManifestCodec.Encode(
            manifest.WithSchoolKids(new Dictionary<int, SchoolRecord> { [1] = afterReport }))).SchoolKids[1];
        Ensure(back.Homework == SchoolChapter.HomeworkTimes && back.Bike && !back.TalentShow && !back.MadeUp &&
               back.Celebrated.SequenceEqual(afterReport.Celebrated), "the chapter round-trips");
        Console.WriteLine("School checks passed.");
    }

    private static void Ensure(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException("School check failed: " + description);
    }
}
