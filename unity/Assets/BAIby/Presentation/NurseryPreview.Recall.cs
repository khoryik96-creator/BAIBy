using BAIby.Application;
using BAIby.Simulation;

namespace BAIby.Presentation
{
    // Memory and recall (docs/companion-mind.md): once a day, when nothing else needs saying, the room opens with the
    // little one remembering something you shared (Recall picks it from the journal). It says it in its own voice.
    public sealed partial class NurseryPreview
    {
        private bool TryRecall(HouseholdCompanion companion, out string line)
        {
            line = null;
            if (companion == null || household == null)
                return false;
            var journal = companion.IsPet ? companion.PetSession?.Journal : companion.Session?.Journal;
            if (journal == null)
                return false;

            var now = companion.IsPet ? household.PetNow(companion.Slot) : household.Now;
            if (!storiesShown.Add("recall:" + companion.AdoptedAt.UtcTicks + ":" + now.ToString("yyyy-MM-dd")))
                return false;
            var seed = (int)(now.Date.Ticks / System.TimeSpan.TicksPerDay) ^ companion.Slot * 977;
            var memory = Recall.Pick(journal, now, companion.AdoptedAt, seed);
            line = RecallLine(companion.Name, memory, companion.IsPet);
            return line != null;
        }

        private static string RecallLine(string name, RecallMoment memory, bool pet)
        {
            var me = name;
            switch (memory.Kind)
            {
                case RecallKind.MilestoneAnniversary:
                    var when = memory.Days == 7 ? "A week ago today" : memory.Days == 30 ? "A month ago today" : "A year ago today";
                    return $"{when}, {me} first managed {SkillGerund(memory.Skill)}. You were there!";
                case RecallKind.GotThrough:
                    return pet
                        ? $"{me} remembers being poorly, and how you looked after them. Feeling strong now!"
                        : $"\"Remember when I was poorly? You stayed with me. I feel brave now.\"";
                case RecallKind.SharedFeeling:
                    return $"\"Yesterday you felt {FeelingWord(memory.Feeling)}. I hope today feels kinder. I'm here.\"";
                case RecallKind.DaysTogether:
                    return $"{memory.Days} days together today! {me} is so glad you're here.";
                case RecallKind.FondMoment:
                    if (memory.Skill != MotorSkill.Sitting && memory.Skill != MotorSkill.None)
                        return $"{me} keeps thinking about the day they first tried {SkillGerund(memory.Skill)}. Show you again?";
                    switch (memory.Photo)
                    {
                        case PhotoMoment.Playing: return $"{me} remembers your big game the other day. Again?";
                        case PhotoMoment.Cuddle: return $"{me} still remembers that cosy cuddle. One more?";
                        case PhotoMoment.Story: return $"\"Can we read that story again? The one from the other day!\"";
                        case PhotoMoment.Blocks: return $"\"Remember my big tower? I want to build an even bigger one!\"";
                        default: return null;
                    }
                default:
                    return null;
            }
        }
    }
}
