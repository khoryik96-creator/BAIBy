using System;
using System.Collections.Generic;
using BAIby.Simulation;

// Memory and recall (docs/companion-mind.md): anniversaries of milestones, hard spells got through, yesterday's shared
// feeling, round numbers of days together and fond moments, from the journal alone.
static class RecallChecks
{
    private static readonly DateTimeOffset Adopted = new DateTimeOffset(2026, 3, 1, 9, 0, 0, TimeSpan.Zero);

    public static void Run()
    {
        var milestone = JournalEntry.Milestone(Adopted.AddDays(3), 4, MotorSkill.Pounce);
        var journal = Journal(JournalEntry.Arrival(Adopted), milestone);

        var anniversary = Recall.Pick(journal, Adopted.AddDays(10).AddHours(2), Adopted, 1);
        Ensure(anniversary.Kind == RecallKind.MilestoneAnniversary && anniversary.Skill == MotorSkill.Pounce && anniversary.Days == 7,
            "a week after its first pounce, it remembers");

        var hard = JournalEntry.HardDay(Adopted.AddDays(5), 6, HardSpell.Poorly, Adopted.AddDays(4), 5);
        var withHard = Journal(JournalEntry.Arrival(Adopted), hard);
        var got = false;
        for (var seed = 0; seed < 20 && !got; seed++)
            got = Recall.Pick(withHard, Adopted.AddDays(7), Adopted, seed).Kind == RecallKind.GotThrough;
        Ensure(got, "a hard spell got through is remembered in the next fortnight");
        Ensure(Recall.Pick(withHard, Adopted.AddDays(30), Adopted, 3).Kind != RecallKind.GotThrough, "and fades after it");

        var talk = Journal(JournalEntry.Arrival(Adopted), JournalEntry.Talk(Adopted.AddDays(2), 3, Feeling.Sad));
        var shared = Recall.Pick(talk, Adopted.AddDays(3).AddHours(1), Adopted, 4);
        Ensure(shared.Kind == RecallKind.SharedFeeling && shared.Feeling == Feeling.Sad, "yesterday's shared feeling comes back, gently");

        var days = Recall.Pick(Journal(JournalEntry.Arrival(Adopted)), Adopted.AddDays(10), Adopted, 5);
        Ensure(days.Kind == RecallKind.DaysTogether && days.Days == 10, "ten days together is noticed");

        var fond = Recall.Pick(journal, Adopted.AddDays(6), Adopted, 6);
        Ensure(fond.Kind == RecallKind.FondMoment && fond.Skill == MotorSkill.Pounce, "a fond moment from the journal");
        Ensure(Recall.Pick(Journal(JournalEntry.Arrival(Adopted)), Adopted.AddDays(2), Adopted, 7).Kind == RecallKind.None,
            "nothing to recall yet, nothing said");
        Ensure(Recall.Pick(journal, Adopted.AddDays(6), Adopted, 6).Skill == fond.Skill, "the same day picks the same memory");
        Console.WriteLine("Recall checks passed.");
    }

    private static JournalRecord Journal(params JournalEntry[] entries) =>
        new JournalRecord(new List<JournalEntry>(entries), DateTimeOffset.MinValue, 0, 0, 0);

    private static void Ensure(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException("Recall check failed: " + description);
    }
}
