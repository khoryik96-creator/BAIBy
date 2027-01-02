using System;
using System.Collections.Generic;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    public sealed partial class NurseryPreview
    {
        private DevelopmentPanel development;
        private Button developmentButton;

        // Growth, with few words: the day and stage, a line of milestones (a tick for each one reached, the next one filling
        // up as it gets closer, a lock for the rest), one short hint only when something helps, three numbers (the care
        // rhythm, Bond with its bar, and Towers or a pet's Trust), a row of little chips (the chapter, traits, journey,
        // friends, gifts or tricks) and the tiles: a story, blocks, the report and the journal for a baby, the Journal
        // across the row for a pet.
        private sealed class DevelopmentPanel
        {
            public const float Height = 640;
            private const int MaxNodes = 4;
            private const int MaxChips = 4;
            private const float Disc = 72;
            private const float HintTop = 284;
            private const float HintHeight = 66;
            private const float MetricHeight = 80;
            private const float TileHeight = 142;
            private const float PetTileHeight = 104;

            public GameObject Root { get; }
            // The one short line under the path: a hint, or the last thing that happened.
            public Text Feedback { get; }
            public Button ReadStory { get; }
            public Button StackBlocks { get; }
            public Button OpenReport { get; }
            public Button OpenJournal { get; }

            private readonly RectTransform content;
            private readonly Text age;
            private readonly Node[] nodes = new Node[MaxNodes];
            private readonly RectTransform line;
            private readonly Text bond;
            private readonly Image bondBar;
            private readonly Text rhythm;
            private readonly Text blockTowers;
            private readonly Image thirdArt;
            private readonly Text blockAvailability;
            private readonly (Image Pill, Text Label, Image Mark)[] chips = new (Image, Text, Image)[MaxChips];
            private readonly RectTransform chipRow;
            private readonly Text thirdMetric;
            private readonly RectTransform[] metrics = new RectTransform[3];
            private bool petMode;
            private bool withChips;

            // A milestone: a step with a ring round it that fills as it nears.
            private sealed class Node
            {
                public StepMark Step;
                public Image Ring;
            }

            public DevelopmentPanel(RectTransform content, Action close, Action readStory, Action openBlocks,
                Action openReport, Action openJournal)
            {
                this.content = content;
                Root = content.parent.gameObject;
                SheetTitle("Development Heading", content, "Growth", "Done", close);
                age = Label("Development Age", content, "", 26, Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one,
                    Vector2.zero, FontStyle.Bold);
                FitText(age, 20, 26);
                PlaceFromTop(age.rectTransform, 0, 1, 72, 106, 2, CloseSize + 16);

                var path = Box("Growth Path", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(path, 0, 1, 114, 114 + StepMark.Height(Disc) + 24);
                SoftShapes.Radius(Surface(path, Mist), Px(20));
                var row = Box("Growth Steps", path, Vector2.zero, Vector2.one, new Vector2(8, 8), new Vector2(-8, -16));
                StepLine("Growth Line", row, Disc, 0);
                line = (RectTransform)row.Find("Growth Line");
                for (var i = 0; i < MaxNodes; i++)
                {
                    var step = new StepMark("Milestone " + i, "Name", "Note", row, Disc);
                    var ring = Surface(Box("Ring", step.Ground.transform, Vector2.zero, Vector2.one, new Vector2(3, 3),
                        new Vector2(-3, -3)), Fern);
                    SoftShapes.Ring(ring, true);
                    ring.transform.SetAsFirstSibling();
                    nodes[i] = new Node { Step = step, Ring = ring };
                }

                Feedback = SheetNote("Development Feedback", content, HintTop, HintTop + HintHeight - 6);

                rhythm = MetricCard("Rhythm", "Rhythm Value", "Sunrise", content, out _, out metrics[0]);
                bond = MetricCard("Bond", "Bond Value", "Heart", content, out _, out metrics[1]);
                var bondCard = metrics[1];
                bond.rectTransform.offsetMin = new Vector2(70, 32);
                var bar = Box("Bond Bar", bondCard, Vector2.zero, Vector2.right, new Vector2(70, 14), new Vector2(-14, 34));
                bondBar = Bar("Bond Bar Fill", bar, Berry);
                blockTowers = MetricCard("Towers", "Towers Value", "Blocks", content, out thirdArt, out metrics[2]);
                thirdMetric = blockTowers.transform.parent.Find("Metric Label").GetComponent<Text>();
                bondCard.Find("Metric Label").gameObject.SetActive(false);

                chipRow = Box("Growth Chips", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                for (var i = 0; i < MaxChips; i++)
                {
                    chips[i] = Pill("Growth Chip " + i, chipRow, "", Paper, Ink, FernDeep, "Star");
                    chips[i].Pill.gameObject.SetActive(false);
                }

                ReadStory = CareTile("Read a story", content, "Story", "Book", readStory);
                StackBlocks = CareTile("Stack blocks", content, "Blocks", "Blocks", openBlocks);
                OpenReport = CareTile("Baby report", content, "Report", "Clipboard", openReport);
                OpenJournal = CareTile("Journal", content, "Journal", "Journal", openJournal);
                blockAvailability = TileDetail("Blocks Availability", StackBlocks);
                blockAvailability.text = "Walkers";
                Layout();
                Root.SetActive(false);
            }

            // What just happened, in the hint's place.
            public void Say(string message)
            {
                Feedback.text = message;
                Layout();
            }

            // The hint, the numbers, the chips and the tiles, one under the other: a line with nothing in it takes no room, and
            // the sheet is as tall as the rest needs.
            private void Layout()
            {
                var top = HintTop + (string.IsNullOrEmpty(Feedback.text) ? 10 : HintHeight);
                // A pet's sheet has its bond alone: what else there is to know is said where it matters.
                for (var i = 0; i < metrics.Length; i++)
                {
                    metrics[i].gameObject.SetActive(!petMode || i == 1);
                    if (petMode)
                        PlaceFromTop(metrics[i], 0, 1, top, top + MetricHeight);
                    else
                        PlaceFromTop(metrics[i], i / 3f, (i + 1) / 3f, top, top + MetricHeight, i == 0 ? 0 : 6, i == 2 ? 0 : 6);
                }

                top += MetricHeight + 12;
                if (withChips)
                {
                    PlaceFromTop(chipRow, 0, 1, top, top + 50);
                    top += 62;
                }

                var height = petMode ? PetTileHeight : TileHeight;
                var tiles = new[] { ReadStory, StackBlocks, OpenReport, OpenJournal };
                for (var i = 0; i < tiles.Length; i++)
                {
                    var rect = (RectTransform)tiles[i].transform;
                    var left = petMode ? 0 : i / 4f;
                    var right = petMode ? 1 : (i + 1) / 4f;
                    PlaceFromTop(rect, left, right, top, top + height, left == 0 ? 3 : 7, right == 1 ? 3 : 7);
                    tiles[i].GetComponent<TileFace>().Fit(petMode ? 638 : 147, height);
                }

                SetSheetHeight(content, top + height + 2);
            }

            public void UpdateDetails(BabyState state, string ageText, GrowthReport growth, BondRecord bonding,
                IReadOnlyList<(string Icon, string Text)> chipList, string chapterNext)
            {
                SetMode(false);
                age.text = ageText;
                var skills = new List<(string Name, bool Reached, MotorSkill Skill)>
                {
                    (SkillShort(MotorSkill.Sitting), state.CanSitAndReach, MotorSkill.Sitting),
                    (SkillShort(MotorSkill.Crawling), state.CanCrawl, MotorSkill.Crawling),
                    (SkillShort(MotorSkill.Walking), state.CanWalk, MotorSkill.Walking),
                };
                ShowPath(skills, growth, growth?.Words);
                var hint = GrowthHint(growth, false, 3);
                Feedback.text = hint.Length > 0 ? hint : chapterNext ?? string.Empty;
                ShowRhythm(bonding);
                ShowBond(state.Bond);
                blockTowers.text = state.BlockTowers.ToString();
                StackBlocks.interactable = state.CanWalk;
                blockAvailability.gameObject.SetActive(!state.CanWalk);
                withChips = ShowChips(chipList);
                Layout();
            }

            // A pet's Growth: its milestone path, rhythm, Bond and Trust (temperament's Security for pets), chips and
            // the journal. `meals` is how many on-time meals the setback's good day asks for.
            public void UpdatePet(PetState pet, string ageText, GrowthReport growth, BondRecord bonding,
                SecurityPhase trust, int meals, IReadOnlyList<(string Icon, string Text)> chipList)
            {
                SetMode(true);
                // (the name plate has the day and the stage)
                age.text = string.Empty;
                var skills = new List<(string Name, bool Reached, MotorSkill Skill)>();
                var profile = PetCareProfile.For(pet.Species);
                if (profile != null)
                    foreach (var skill in profile.Skills)
                        skills.Add((SkillShort(skill), pet.HasReached(skill), skill));
                ShowPath(skills, growth, null);
                Feedback.text = GrowthHint(growth, true, meals);
                ShowRhythm(bonding);
                ShowBond(pet.Bond);
                blockTowers.text = TrustWord(trust, pet.Bond);
                // (a cat's and a dog's are on their Tricks)
                withChips = ShowChips(PetProfile.HasTricks(pet.Species) ? Array.Empty<(string, string)>() : chipList);
                Layout();
            }

            // A dog's or cat's profile and tricks (PetProfile), as a chip: girl or boy, then the first tricks by name, or how
            // many it knows.
            public static (string Icon, string Text)? TricksChip(PetState pet, PetProfile profile)
            {
                if (profile == null)
                    return null;
                var names = new List<string>();
                foreach (var trick in profile.Known(pet.Species))
                    names.Add(PetProfile.Find(trick).Name);
                var who = profile.Sex == PetSex.Girl ? "Girl" : "Boy";
                return ("Paw", who + " · " + (names.Count == 0 ? "no tricks yet" : names.Count <= 2 ? string.Join(", ", names) : $"{names.Count} tricks"));
            }

            private static string TrustWord(SecurityPhase trust, double bond)
            {
                switch (trust)
                {
                    case SecurityPhase.Settled: return "Settled";
                    case SecurityPhase.Clingy: return "Wary";
                    default: return bond < 20 ? "New" : "Growing";
                }
            }

            private void ShowRhythm(BondRecord bonding)
            {
                var days = bonding?.Rhythm ?? 0;
                rhythm.text = days == 1 ? "1 day" : $"{days} days";
            }

            private void ShowBond(double value)
            {
                var amount = Mathf.Clamp(Mathf.RoundToInt((float)value), 0, 100);
                bond.text = amount.ToString();
                SetBar(bondBar, amount / 100f);
            }

            // The path: each milestone a node, the words a fourth for a baby. The next fills its ring as it nears.
            private void ShowPath(List<(string Name, bool Reached, MotorSkill Skill)> skills, GrowthReport growth,
                WordsReport words)
            {
                var count = Math.Min(MaxNodes, skills.Count + (words != null ? 1 : 0));
                for (var i = 0; i < MaxNodes; i++)
                {
                    var step = nodes[i].Step;
                    step.Root.gameObject.SetActive(i < count);
                    if (i >= count)
                        continue;
                    step.Span(i, count);

                    bool reached, next, shy = false;
                    double readiness;
                    TimeSpan expected;
                    if (i < skills.Count)
                    {
                        var skill = skills[i];
                        step.Name.text = skill.Name;
                        reached = skill.Reached;
                        next = growth != null && growth.Next == skill.Skill;
                        shy = growth != null && growth.Shy == skill.Skill;
                        readiness = growth?.Readiness ?? 0;
                        expected = growth?.ExpectedIn ?? TimeSpan.Zero;
                        SetArt(step.Art, SkillArt(skill.Skill));
                    }
                    else
                    {
                        step.Name.text = "Words";
                        reached = words.Reached;
                        next = !reached && growth != null && growth.Next == MotorSkill.None;
                        readiness = words.Readiness;
                        expected = words.ExpectedIn;
                        SetArt(step.Art, "Talk");
                    }

                    var paused = next && growth.Paused;
                    step.Show(shy ? Butter : reached ? FernSoft : Color.white, reached && !shy ? Fern : (Color?)null, !reached && !next);
                    nodes[i].Ring.gameObject.SetActive(next && !paused);
                    nodes[i].Ring.fillAmount = Mathf.Clamp01((float)readiness);
                    step.Name.color = reached || next ? Ink : Secondary;
                    step.Note.text = shy ? "Shy" : reached ? "Done" : paused ? "Resting" : next ? SoonShort(expected) : "Later";
                    step.Note.color = shy ? BlushInk : next && !paused ? FernDeep : Secondary;
                }

                // The line runs from the first milestone's centre to the last's.
                line.gameObject.SetActive(count > 1);
                line.anchorMin = new Vector2(0.5f / Math.Max(1, count), 1);
                line.anchorMax = new Vector2((count - 0.5f) / Math.Max(1, count), 1);
                line.offsetMin = new Vector2(0, line.offsetMin.y);
                line.offsetMax = new Vector2(0, line.offsetMax.y);
            }

            private static string SkillArt(MotorSkill skill)
            {
                switch (skill)
                {
                    case MotorSkill.Sitting: return "SkillSit";
                    case MotorSkill.Crawling: return "SkillCrawl";
                    case MotorSkill.Walking: return "SkillWalk";
                    default: return "Medal";
                }
            }

            // Chips sit left to right and hug their words; any that would not fit stay hidden. Returns whether any show.
            private bool ShowChips(IReadOnlyList<(string Icon, string Text)> chipList)
            {
                var x = 0f;
                var room = chipRow.rect.width > 0 ? chipRow.rect.width : 644;
                for (var i = 0; i < MaxChips; i++)
                {
                    var chip = chips[i];
                    var shown = chipList != null && i < chipList.Count && !string.IsNullOrEmpty(chipList[i].Text);
                    if (shown)
                    {
                        chip.Label.text = chipList[i].Text;
                        chip.Mark.sprite = Icon(chipList[i].Icon);
                        var width = PillWidth(chip.Label, Px(10) + 36);
                        shown = x + width <= room;
                        if (shown)
                        {
                            Place((RectTransform)chip.Pill.transform, new Vector2(0, 0.5f), new Vector2(x, 0),
                                new Vector2(width, 50));
                            x += width + 10;
                        }
                    }

                    chip.Pill.gameObject.SetActive(shown);
                }

                return x > 0;
            }

            // The baby's tiles (story, blocks, report, journal) or a pet's Journal across the row.
            private void SetMode(bool pet)
            {
                petMode = pet;
                ReadStory.gameObject.SetActive(!pet);
                StackBlocks.gameObject.SetActive(!pet);
                OpenReport.gameObject.SetActive(!pet);
                thirdMetric.text = pet ? "Trust" : "Towers";
                SetArt(thirdArt, pet ? "Paw" : "Blocks");
            }

            // A number that only informs: its picture, the value and what it counts, on a quiet ground.
            private static Text MetricCard(string label, string valueName, string art, RectTransform content,
                out Image picture, out RectTransform card)
            {
                card = Box(label, content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                SoftShapes.Radius(Surface(card, Mist), Px(18));
                picture = ArtAt(label + " Art", card, art, new Vector2(0, 0.5f), new Vector2(38, 0), 52);
                var value = Label(valueName, card, "", 31, Ink, TextAnchor.MiddleLeft,
                    new Vector2(70, 34), Vector2.one, new Vector2(-8, -4), FontStyle.Bold);
                FitText(value, 22, 31);
                var name = Label("Metric Label", card, label, 24, Secondary, TextAnchor.MiddleLeft,
                    new Vector2(70, 4), Vector2.right, new Vector2(-8, 37));
                FitText(name, 20, 24);
                return value;
            }
        }
    }
}
