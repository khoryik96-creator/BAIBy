using System;
using System.Collections.Generic;
using System.Linq;
using BAIby.Application;
using BAIby.Simulation;

// Opt-in reminders (docs/care-and-growth.md, Notifications): at most two picked moments, one reminder a day each for
// the whole household, 30 minutes after the window opens and only if not done yet; 48 hours ahead and no further;
// nothing in Away mode, nap blocks or quiet hours; observational copy with no banned words.
static class ReminderChecks
{
    private static readonly CareTunables Tunables = CareTunables.Default;
    private static readonly TimeSpan Utc = TimeSpan.Zero;

    public static void Run()
    {
        NothingUnlessPicked();
        TwoMomentsADayFortyEightHoursAhead();
        DoneMomentsAreSkipped();
        AfterMidnight();
        HouseholdSharesOneReminder();
        AwayModeAndNapsAreQuiet();
        CopyIsGentle();
        ABabyIsNews();
        Saved();
        Console.WriteLine("Reminder checks passed.");
    }

    private static void NothingUnlessPicked()
    {
        var mia = new ReminderCompanion("Mia", Anchored(At(2, 6, 0), CareRoutine.Baby));
        Ensure(ReminderPlanner.Plan(At(2, 6, 0), new[] { mia }, Array.Empty<CareMoment>()).Count == 0, "off by default: nothing picked, nothing planned");
        Ensure(ReminderPlanner.Plan(At(2, 6, 0), Array.Empty<ReminderCompanion>(), new[] { CareMoment.Morning }).Count == 0,
            "no companions, nothing planned");
    }

    private static void TwoMomentsADayFortyEightHoursAhead()
    {
        var now = At(2, 6, 0);
        var mia = new ReminderCompanion("Mia", Anchored(now, CareRoutine.Baby));
        var all = ReminderPlanner.Plan(now, new[] { mia },
            new[] { CareMoment.Bedtime, CareMoment.Morning, CareMoment.Evening, CareMoment.Afternoon });
        Ensure(all.GroupBy(r => r.At.Date).All(g => g.Count() <= ReminderPlanner.MaxPerDay), "never more than two a day");
        Ensure(all.Select(r => r.Moment).Distinct().SequenceEqual(new[] { CareMoment.Morning, CareMoment.Afternoon }),
            "picking more than two keeps the first two in Grown-ups' order");

        var plan = ReminderPlanner.Plan(now, new[] { mia }, new[] { CareMoment.Morning, CareMoment.Evening });
        Ensure(plan.Count == 4, "two moments on each of two days inside 48 hours (got " + plan.Count + ")");
        Ensure(plan[0].At == At(2, 7, 30) && plan[0].Text == "Breakfast time for Mia", "breakfast, 30 minutes after it opens");
        Ensure(plan[1].At == At(2, 18, 30) && plan[1].Text == "Dinner time for Mia", "dinner, 30 minutes after it opens");
        Ensure(plan.All(r => r.At > now && r.At <= now + ReminderPlanner.Horizon), "nothing past 48 hours");
        Ensure(ReminderPlanner.Plan(At(2, 8, 0), new[] { mia }, new[] { CareMoment.Morning }).All(r => r.At > At(2, 8, 0)),
            "a moment already past is not planned");
    }

    private static void DoneMomentsAreSkipped()
    {
        var start = At(2, 6, 0);
        var care = Anchored(start, CareRoutine.Baby);
        care = CareRules.ApplyCare(CareRules.Advance(care, At(2, 7, 10), Tunables), CareTags.Meal, 50, Tunables);
        var plan = ReminderPlanner.Plan(At(2, 7, 15), new[] { new ReminderCompanion("Mia", care) }, new[] { CareMoment.Morning });
        Ensure(plan.Count > 0 && plan[0].At == At(3, 7, 30), "breakfast already given today: the next reminder is tomorrow's");
    }

    // Between midnight and the 04:00 care-day start the record still holds the evening's statuses; the morning ahead
    // must still be reminded, whether or not the record has been advanced.
    private static void AfterMidnight()
    {
        var care = Anchored(At(2, 6, 0), CareRoutine.Baby);
        var late = At(3, 0, 30);
        var moments = new[] { CareMoment.Morning, CareMoment.Evening };
        foreach (var record in new[] { CareRules.Advance(care, late, Tunables), care })
        {
            var plan = ReminderPlanner.Plan(late, new[] { new ReminderCompanion("Mia", record) }, moments);
            Ensure(plan.Any(r => r.At == At(3, 7, 30)) && plan.Any(r => r.At == At(3, 18, 30)),
                "planned at 00:30, the coming breakfast and dinner are reminded");
        }

        var stale = ReminderPlanner.Plan(At(4, 5, 0), new[] { new ReminderCompanion("Mia", care) }, moments);
        Ensure(stale.Any(r => r.At == At(4, 7, 30)), "a record left on an earlier care day still plans today's moments");
    }

    private static void HouseholdSharesOneReminder()
    {
        var now = At(2, 6, 0);
        var mia = new ReminderCompanion("Mia", Anchored(now, CareRoutine.Baby));
        var pip = new ReminderCompanion("Pip", Anchored(now, CareRoutine.Cat));
        var plan = ReminderPlanner.Plan(now, new[] { mia, pip }, new[] { CareMoment.Morning });
        var today = plan.Where(r => r.At.Date == now.Date).ToList();
        Ensure(today.Count == 1, "one moment is one reminder for the household");
        Ensure(today[0].Text == "Breakfast time for Mia and Pip", "it names everyone with that moment: " + today[0].Text);
    }

    private static void AwayModeAndNapsAreQuiet()
    {
        var now = At(2, 6, 0);
        var draft = Anchored(now, CareRoutine.Baby).ToBuilder();
        draft.AwayFrom = At(2, 0, 0);
        draft.AwayUntil = At(3, 12, 0);
        var away = new ReminderCompanion("Mia", draft.Build());
        var plan = ReminderPlanner.Plan(now, new[] { away }, new[] { CareMoment.Morning, CareMoment.Evening });
        Ensure(plan.All(r => r.At >= At(3, 12, 0)), "nothing while Away mode is on");

        // A hamster's Morning and Bedtime moments are nap blocks it keeps by itself.
        var hamster = new ReminderCompanion("Nibbles", Anchored(now, CareRoutine.Hamster));
        Ensure(ReminderPlanner.Plan(now, new[] { hamster }, new[] { CareMoment.Morning, CareMoment.Bedtime }).Count == 0,
            "a nap block never asks for a reminder");
        Ensure(ReminderPlanner.Plan(now, new[] { hamster }, new[] { CareMoment.Evening })
                .All(r => r.At.TimeOfDay >= TimeSpan.FromHours(16)), "a hamster's dinner reminder comes after its nap");
    }

    private static void CopyIsGentle()
    {
        var names = new[] { "Mia" };
        var phrases = new List<string>();
        foreach (CareMoment moment in Enum.GetValues(typeof(CareMoment)))
            foreach (var core in new[] { CareTags.Meal, CareTags.Play, CareTags.Walk, CareTags.Bedtime })
                phrases.Add(ReminderPlanner.Phrase(moment, new[] { core }, names));
        phrases.Add(ReminderPlanner.Phrase(CareMoment.Afternoon, new[] { CareTags.Meal, CareTags.Walk }, new[] { "Mia", "Rex", "Pip" }));
        foreach (var phrase in phrases)
            foreach (var word in ReminderPlanner.BannedWords)
                Ensure(phrase.IndexOf(word, StringComparison.OrdinalIgnoreCase) < 0, $"\"{phrase}\" avoids \"{word}\"");
        Ensure(phrases.Last() == "Check-in time for Mia, Rex and Pip", "mixed moments read as a check-in");
    }

    // A kitten's or puppy's coming: at once by day, the next morning when it comes in the evening or at night.
    private static void ABabyIsNews()
    {
        Ensure(ReminderPlanner.BabyNoteAt(At(2, 7, 0)) == At(2, 7, 0) && ReminderPlanner.BabyNoteAt(At(2, 20, 0)) == At(2, 20, 0), "told when it comes");
        Ensure(ReminderPlanner.BabyNoteAt(At(2, 20, 1)) == At(3, 8, 0) && ReminderPlanner.BabyNoteAt(At(3, 2, 0)) == At(3, 8, 0), "never at night");
        var now = At(2, 6, 0);
        var mia = new ReminderCompanion("Mia", Anchored(now, CareRoutine.Baby));
        var note = Reminder.BabyIsHere(At(2, 15, 0), "kitten");
        Ensure(ReminderPlanner.BannedWords.All(word => note.Text.IndexOf(word, StringComparison.OrdinalIgnoreCase) < 0), "said gently: " + note.Text);
        var plan = ReminderPlanner.Plan(now, new[] { mia }, Array.Empty<CareMoment>(), null, note);
        Ensure(plan.Count == 1 && plan[0].IsBaby && plan[0].IsNews && !plan[0].IsTrip, "by itself");
        plan = ReminderPlanner.Plan(now, new[] { mia }, new[] { CareMoment.Morning, CareMoment.Evening }, null, note);
        Ensure(plan.Count(r => r.At.Date == now.Date) == 2 && plan.Count(r => r.IsBaby) == 1, "one of the two a day");
        plan = ReminderPlanner.Plan(now, new[] { mia }, new[] { CareMoment.Morning }, Reminder.HomeAgain(At(2, 16, 0), "Mochi"), note);
        Ensure(plan.Where(r => r.At.Date == now.Date).All(r => r.IsNews), "with a trip's it makes two");
        Ensure(ReminderPlanner.Plan(At(2, 15, 0), new[] { mia }, Array.Empty<CareMoment>(), null, note).Count == 0, "never after");
        var draft = Anchored(now, CareRoutine.Baby).ToBuilder();
        draft.AwayFrom = At(2, 0, 0);
        draft.AwayUntil = At(3, 12, 0);
        Ensure(ReminderPlanner.Plan(now, new[] { new ReminderCompanion("Mia", draft.Build()) }, Array.Empty<CareMoment>(), null, note).Count == 0, "nothing in Away mode");
    }

    // The picked moments live in the household manifest only while some are picked; an unknown moment is dropped.
    private static void Saved()
    {
        const string empty = "<household version=\"1\" active=\"1\"><companions>" +
            "<companion slot=\"1\" adopted=\"639028224000000000\" /></companions>" +
            "<celebrations /><keepsakes /></household>";
        var manifest = HouseholdManifestCodec.Decode(empty);
        Ensure(manifest.ReminderMoments.Count == 0, "reminders are off by default");
        Ensure(!HouseholdManifestCodec.Encode(manifest).Contains("reminders"), "nothing is saved while they are off");
        Ensure(!manifest.BabyReminder && !manifest.TripReminder, "nor are the notes for a baby and a trip on");
        var told = HouseholdManifestCodec.Decode(HouseholdManifestCodec.Encode(manifest.WithBabyReminder(true)));
        Ensure(told.BabyReminder && !told.TripReminder && told.ReminderMoments.Count == 0 && told.WithTalkTyping(true).BabyReminder, "the baby's note is saved by itself");
        Ensure(!HouseholdManifestCodec.Encode(told.WithBabyReminder(false)).Contains("reminders"), "and leaves nothing behind");
        var picked = manifest.WithReminderMoments(new[] { CareMoment.Bedtime, CareMoment.Morning, CareMoment.Evening });
        Ensure(picked.ReminderMoments.SequenceEqual(new[] { CareMoment.Morning, CareMoment.Evening }),
            "at most two, in Grown-ups' order");
        var payload = HouseholdManifestCodec.Encode(picked);
        Ensure(payload.Contains("<reminders at=\"0 2\" />"), "saved as moment numbers: " + payload);
        Ensure(HouseholdManifestCodec.Decode(payload).ReminderMoments.SequenceEqual(picked.ReminderMoments), "the picks round-trip");
        var newer = payload.Replace("at=\"0 2\"", "at=\"0 9\"");
        Ensure(HouseholdManifestCodec.Decode(newer).ReminderMoments.SequenceEqual(new[] { CareMoment.Morning }),
            "a moment a newer build added is dropped");
    }

    // A ledger past its first-day grace, so windows from `at` onwards count.
    private static CareRecord Anchored(DateTimeOffset at, CareRoutine routine)
    {
        var draft = CareRules.Start(at, Tunables, routine).ToBuilder();
        draft.ExcusedUntil = at;
        return draft.Build();
    }

    private static DateTimeOffset At(int day, int hour, int minute) => new DateTimeOffset(2026, 3, day, hour, minute, 0, Utc);

    private static void Ensure(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException("Reminder check failed: " + description);
    }
}
