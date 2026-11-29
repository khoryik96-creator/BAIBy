using System;
using System.Linq;

namespace BAIby.Simulation
{
    // What a little one remembers out loud (docs/companion-mind.md, memory and recall). Saved as numbers: append only.
    public enum RecallKind { None = 0, MilestoneAnniversary = 1, GotThrough = 2, SharedFeeling = 3, FondMoment = 4, DaysTogether = 5 }

    public readonly struct RecallMoment
    {
        public RecallKind Kind { get; }
        public MotorSkill Skill { get; }
        public int Days { get; }
        public Feeling Feeling { get; }
        public PhotoMoment Photo { get; }

        public RecallMoment(RecallKind kind, MotorSkill skill = MotorSkill.Sitting, int days = 0, Feeling feeling = Feeling.Happy,
            PhotoMoment photo = PhotoMoment.Calm)
        {
            Kind = kind;
            Skill = skill;
            Days = days;
            Feeling = feeling;
            Photo = photo;
        }

        public static readonly RecallMoment None = new RecallMoment(RecallKind.None);
    }

    // Picks one memory to bring up from the journal, so the little one shows it knows you and your shared history:
    // a milestone's anniversary (7 or 30 days, a year), a hard spell you got it through, a feeling you shared in Talk
    // time yesterday (the feeling only; what was typed is never kept), a fond moment from a photo or milestone, or a
    // round number of days together. Pure and deterministic for a given day; the caller decides how often to ask.
    public static class Recall
    {
        public static RecallMoment Pick(JournalRecord journal, DateTimeOffset now, DateTimeOffset adopted, int seed)
        {
            if (journal == null)
                throw new ArgumentNullException(nameof(journal));

            var entries = journal.Entries;
            int DaysSince(DateTimeOffset at) => (int)Math.Floor((now - at).TotalDays);

            // 1. A milestone's anniversary: a week, a month or a year ago today.
            foreach (var entry in entries.Where(e => e.Kind == JournalKind.Milestone).Reverse())
            {
                var days = DaysSince(entry.At);
                if (days == 7 || days == 30 || days == 365)
                    return new RecallMoment(RecallKind.MilestoneAnniversary, entry.Skill, days);
            }

            // 2. A hard spell it got through in the last fortnight (the journal writes it when it ends).
            var hard = entries.LastOrDefault(e => e.Kind == JournalKind.HardDay && e.Spell == HardSpell.Poorly);
            if (hard != null && DaysSince(hard.At) >= 1 && DaysSince(hard.At) <= 14 && Roll(seed, 1) < 0.6)
                return new RecallMoment(RecallKind.GotThrough, days: DaysSince(hard.At));

            // 3. A feeling shared yesterday in Talk time.
            var talk = entries.LastOrDefault(e => e.Kind == JournalKind.Talk);
            if (talk != null && DaysSince(talk.At) == 1)
                return new RecallMoment(RecallKind.SharedFeeling, days: 1, feeling: talk.Feeling);

            // 4. A round number of days together.
            var together = DaysSince(adopted);
            if (together > 0 && (together == 10 || together == 50 || together % 100 == 0))
                return new RecallMoment(RecallKind.DaysTogether, days: together);

            // 5. A fond moment: a milestone or a lively photo from at least two days ago.
            var fond = entries.Where(e => DaysSince(e.At) >= 2 &&
                    (e.Kind == JournalKind.Milestone ||
                     (e.Kind == JournalKind.Photo && (e.Moment == PhotoMoment.Playing || e.Moment == PhotoMoment.Cuddle ||
                                                      e.Moment == PhotoMoment.Story || e.Moment == PhotoMoment.Blocks))))
                .ToList();
            if (fond.Count == 0)
                return RecallMoment.None;
            var pick = fond[(int)(Roll(seed, 2) * fond.Count) % fond.Count];
            return pick.Kind == JournalKind.Milestone
                ? new RecallMoment(RecallKind.FondMoment, pick.Skill, DaysSince(pick.At))
                : new RecallMoment(RecallKind.FondMoment, days: DaysSince(pick.At), photo: pick.Moment);
        }

        private static double Roll(int seed, int salt)
        {
            unchecked
            {
                var x = (uint)(seed * 2654435761u) ^ (uint)(salt * 40503);
                x ^= x >> 15;
                x *= 2246822519u;
                x ^= x >> 13;
                return (x % 10000) / 10000.0;
            }
        }
    }
}
