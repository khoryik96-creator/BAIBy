using System;
using System.Collections.Generic;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Life events (docs/life-journey.md): about once a day, opening the pet's room shows a little moment with two or
    // three choices. No choice is wrong; each grows a trait, and Growth says who the pet is becoming.
    public sealed partial class NurseryPreview
    {
        private LifeEventPanel lifeEvent;
        private LifeEvent shownEvent;
        private int eventSlot = -1;

        private void BuildLifeEventPanel() =>
            lifeEvent = new LifeEventPanel(Tray("Life Event Panel", false, LifeEventPanel.Height), ChooseLifeEvent, LaterLifeEvent);

        private void ApplyLifeEvent() =>
            lifeEvent?.Root.SetActive(shownEvent != null &&
                ((view == HouseholdView.PetRoom && petPanel == PetPanel.Moment) ||
                 (view == HouseholdView.Nursery && activePanel == NurseryPanel.Moment)));

        private void LaterLifeEvent()
        {
            shownEvent = null;
            if (view == HouseholdView.Nursery)
                ShowPanel(NurseryPanel.Care);
            else
                ShowPetPanel(PetPanel.Care);
        }

        // Opens today's moment, once per visit day, when nothing else needs saying first (a pet's room or the nursery).
        private bool TryOpenLifeEvent(HouseholdCompanion companion)
        {
            if (lifeEvent == null || companion == null || momentsWait)
                return false;
            if (companion.PetState != null ? !companion.PetSession.HasCare : companion.State == null)
                return false;
            var happening = household.TodaysLifeEvent(companion.Slot);
            if (happening == null ||
                !storiesShown.Add("moment:" + companion.AdoptedAt.UtcTicks + ":" + household.PetNow(companion.Slot).ToString("yyyy-MM-dd")))
                return false;
            shownEvent = happening;
            eventSlot = companion.Slot;
            var friendIndex = household.FriendIndexFor(companion.Slot, happening);
            Sfx("chime", 0.6f);
            lifeEvent.Show(happening, companion.Name, household.FriendInText(companion.Slot, happening),
                friendIndex < 0 ? string.Empty : Friends.ShortName(household.FriendName(companion.Slot, friendIndex)));
            if (companion.PetState != null)
                ShowPetPanel(PetPanel.Moment);
            else
                ShowPanel(NurseryPanel.Moment);
            return true;
        }

        private void ChooseLifeEvent(int choice)
        {
            var companion = FindCompanion(eventSlot);
            if (companion == null || shownEvent == null)
                return;
            string outcome;
            try
            {
                outcome = household.AnswerLifeEvent(eventSlot, shownEvent.Id, choice);
            }
            catch (Exception error)
            {
                ReportFailure(error, "That couldn't be saved. Please try again.");
                return;
            }

            var trait = shownEvent.Choices[choice].Trait;
            var answeredSocial = shownEvent.Social;
            var answeredId = shownEvent.Id;
            shownEvent = null;
            FloatHearts(5);
            var line = outcome == null ? null : outcome + $" {companion.Name} is growing up {TraitWord(trait)}.";
            if (companion.PetState == null)
            {
                ShowPanel(NurseryPanel.Care);
                Paint(Reaction.None); // Growth picks up the new trait
                // A playdate is a toddler's first friend.
                var chapter = (answeredSocial == SocialKind.Playdate ? NoteToddler(friend: true) : null) ?? NoteTeen() ?? NoteKid() ?? NoteSchool();
                if (line != null)
                    status.text = chapter != null ? line + " " + chapter : line;
                if (answeredId == GrownUpChapter.PathMoment)
                {
                    status.text = GraduationLine(companion.Name, household.PathOf(eventSlot));
                    FloatHearts(12, "Star");
                    ShowProgressNews();
                }

                return;
            }

            petPanel = PetPanel.Care;
            var journey = NotePetJourney(companion);
            PaintPetRoom(journey != null && line != null ? line + " " + journey : line ?? journey);
            // The pet acts the choice out: a pounce for the hidden toy, kneading for the blanket, a curious bat.
            if (companion.Slot == petSlot && petStage != null)
                petStage.ActOut(trait);
        }

        // The Growth sheet's chips: a few words each, with an icon. Empty ones are skipped.
        private List<(string Icon, string Text)> GrowthChips(int slot, BabyState baby, HouseholdCompanion companion)
        {
            var chips = new List<(string Icon, string Text)>();
            if (household == null || slot < 0)
                return chips;
            var pet = companion?.PetState;
            if (pet != null && DevelopmentPanel.TricksChip(pet, household.ProfileOf(slot)) is (string, string) tricks)
                chips.Add(tricks);
            if (baby != null && ChapterChip(baby, slot) is string chapter)
                chips.Add(("Star", chapter));
            if (pet != null && household.PersonalityOf(slot) is Personality personality)
                chips.Add(("Paw", Rescue.Describe(personality)));
            var leading = LifeEvents.Leading(household.TraitsOf(slot).Points);
            if (leading.Count > 0)
            {
                var words = new List<string>();
                foreach (var trait in leading)
                    words.Add(TraitWord(trait));
                var line = string.Join(" · ", words);
                chips.Add(("Sun", char.ToUpperInvariant(line[0]) + line.Substring(1)));
            }

            if (pet != null && pet.IsGrown)
            {
                var done = household.JourneyOf(slot).Celebrated.Count;
                chips.Add(("Explore", done >= 4 ? "Journey done" : $"Journey {done}/4"));
            }

            var friends = household.FriendsOf(slot).Count;
            if (friends > 0)
                chips.Add(("Heart", friends == 1 ? "1 friend" : $"{friends} friends"));
            if (pet != null)
            {
                var gifts = household.GiftsFrom(slot).Count;
                if (gifts > 0)
                    chips.Add(("Gift", gifts == 1 ? "1 gift" : $"{gifts} gifts"));
            }

            return chips;
        }

        // What is left in a child's chapter, in a few words: "Next: foods 2/3 · potty 3/5 · a first friend".
        private string ChapterNext(BabyState state, int slot)
        {
            if (household == null || slot < 0)
                return string.Empty;
            var left = new List<string>();
            if (TeenChapter.IsTeen(state))
            {
                var teen = household.TeenOf(slot);
                if (teen.Passion == Passion.None) left.Add("a passion");
                if (!teen.Job) left.Add("a first job");
                if (!teen.Talked) left.Add("a talk");
                if (!teen.Dance) left.Add("the dance");
            }
            else if (SchoolChapter.IsSchoolKid(state))
            {
                var school = household.SchoolOf(slot);
                if (school.Homework < SchoolChapter.HomeworkTimes) left.Add($"homework {school.Homework}/{SchoolChapter.HomeworkTimes}");
                if (!school.Bike) left.Add("the bike");
                if (!school.TalentShow) left.Add("the talent show");
                if (!school.MadeUp) left.Add("making up");
            }
            else if (KidChapter.IsLittleKid(state))
            {
                var kid = household.KidOf(slot);
                if (!kid.SchoolDay) left.Add("first school day");
                else if (kid.Hobby == Hobby.None) left.Add("a hobby");
                else if (kid.Practice < KidChapter.PracticeTimes) left.Add($"{HobbyWord(kid.Hobby)} {kid.Practice}/{KidChapter.PracticeTimes}");
                if (!kid.BestFriend) left.Add("a best friend");
            }
            else if (ToddlerChapter.IsToddler(state))
            {
                var toddler = household.ToddlerOf(slot);
                if (!ToddlerChapter.Done(ToddlerGoal.NewFoods, toddler)) left.Add($"foods {toddler.Foods.Count}/{ToddlerChapter.FoodCount}");
                if (!ToddlerChapter.Done(ToddlerGoal.PottyTrained, toddler)) left.Add($"potty {toddler.Potty}/{ToddlerChapter.PottyTimes}");
                if (!ToddlerChapter.Done(ToddlerGoal.FirstFriend, toddler)) left.Add("a first friend");
            }

            return left.Count == 0 ? string.Empty : "Next: " + string.Join(" · ", left);
        }

        // The chapter a child is in and its goals done: "Toddler 2/4".
        private string ChapterChip(BabyState state, int slot)
        {
            if (TeenChapter.IsTeen(state))
                return $"Teen {TeenChapter.DoneCount(household.TeenOf(slot))}/{Enum.GetValues(typeof(TeenGoal)).Length}";
            if (SchoolChapter.IsSchoolKid(state))
                return $"School {SchoolChapter.DoneCount(household.SchoolOf(slot))}/{Enum.GetValues(typeof(SchoolGoal)).Length}";
            if (KidChapter.IsLittleKid(state))
                return $"Little kid {KidChapter.DoneCount(household.KidOf(slot))}/{Enum.GetValues(typeof(KidGoal)).Length}";
            if (ToddlerChapter.IsToddler(state))
                return $"Toddler {ToddlerChapter.DoneCount(household.ToddlerOf(slot))}/{Enum.GetValues(typeof(ToddlerGoal)).Length}";
            return null;
        }

        // "Brave and gentle so far." for Growth (empty before the first choice).
        private string TraitLine(int slot)
        {
            var leading = LifeEvents.Leading(household.TraitsOf(slot).Points);
            if (leading.Count == 0)
                return string.Empty;
            var words = new List<string>();
            foreach (var trait in leading)
                words.Add(TraitWord(trait));
            var line = string.Join(" and ", words) + " so far.";
            return char.ToUpperInvariant(line[0]) + line.Substring(1) + " ";
        }

        private static string TraitWord(Trait trait)
        {
            switch (trait)
            {
                case Trait.Brave: return "brave";
                case Trait.Gentle: return "gentle";
                case Trait.Friendly: return "friendly";
                case Trait.Curious: return "curious";
                case Trait.Playful: return "playful";
                default: return "kind";
            }
        }

        // A little moment: what happens, and what the little one could do about it.
        private sealed class LifeEventPanel
        {
            public const float Height = 498;
            private const float ChoicesTop = 212;
            private const float ChoiceStep = 98;
            private readonly RectTransform content;
            private readonly Text text;
            private readonly Button[] choices = new Button[3];
            private readonly Text[] labels = new Text[3];
            // What went wrong with a choice, under the choices; the sheet has no room for it until then.
            private readonly Text feedback;
            private float end;

            public GameObject Root { get; }

            public LifeEventPanel(RectTransform content, Action<int> choose, Action later)
            {
                this.content = content;
                Root = content.parent.gameObject;
                SheetTitle("Moment Heading", content, "A little moment", "Moment later", later);
                text = Label("Moment Text", content, "", 28, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(text, 21, 28);
                PlaceFromTop(text.rectTransform, 0, 1, 84, 200, 4, 4);
                for (var i = 0; i < choices.Length; i++)
                {
                    var index = i;
                    choices[i] = ActionButton("Moment choice " + (i + 1), content, 0, 1, 0, 0, () => choose(index), Paper, Ink);
                    labels[i] = choices[i].GetComponentInChildren<Text>();
                    FitText(labels[i], 22, 30);
                    PlaceFromTop((RectTransform)choices[i].transform, 0, 1, ChoicesTop + i * ChoiceStep,
                        ChoicesTop + i * ChoiceStep + 82, 3, 3);
                }

                feedback = SheetNote("Moment Feedback", content, Height, Height + 60);
                Root.SetActive(false);
            }

            public void Say(string message)
            {
                feedback.text = message;
                PlaceFromTop(feedback.rectTransform, 0, 1, end + 8, end + 68, 4, 4);
                SetSheetHeight(content, end + 68);
            }

            // friend: the friend's name in the moment's text; pal: just the name, for the choices.
            public void Show(LifeEvent happening, string name, string friend, string pal)
            {
                var culture = System.Globalization.CultureInfo.InvariantCulture;
                text.text = string.Format(culture, happening.Text, name, friend);
                for (var i = 0; i < choices.Length; i++)
                {
                    var shown = i < happening.Choices.Count;
                    choices[i].gameObject.SetActive(shown);
                    if (shown)
                        labels[i].text = string.Format(culture, happening.Choices[i].Label, name, pal);
                }

                feedback.text = string.Empty;
                end = ChoicesTop + Math.Min(choices.Length, happening.Choices.Count) * ChoiceStep - 10;
                SetSheetHeight(content, end);
            }
        }
    }
}
