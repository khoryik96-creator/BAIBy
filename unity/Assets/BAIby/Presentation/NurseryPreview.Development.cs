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

        // Growth, with few words: the day and stage, a path of the milestones (a tick for each one reached, the next
        // one filling up as it gets closer, a lock for the rest), one short hint only when something helps, three
        // pastel cards with an icon each (the care rhythm, Bond with its bar, and Towers or a pet's Trust), a row of
        // little chips (the chapter, traits, journey, friends, gifts or tricks) and the tiles: a story, blocks, the
        // report and the journal for a baby, the Journal across the row for a pet.
        private sealed class DevelopmentPanel
        {
            public const float Height = 500;
            private const int MaxNodes = 4;
            private const int MaxChips = 4;
            private const float NodeSize = 54;

            public GameObject Root { get; }
            // The one short line under the path: a hint, or the last thing that happened.
            public Text Feedback { get; }
            public Button ReadStory { get; }
            public Button StackBlocks { get; }
            public Button OpenReport { get; }
            public Button OpenJournal { get; }

            private readonly Text age;
            private readonly RectTransform path;
            private readonly Image trackFill;
            private readonly RectTransform track;
            private readonly Node[] nodes = new Node[MaxNodes];
            private readonly Text bond;
            private readonly Image bondBar;
            private readonly Text rhythm;
            private readonly Text blockTowers;
            private readonly Image thirdIcon;
            private readonly Text blockAvailability;
            private readonly Text stackTitle;
            private readonly (Image Pill, Text Label, Image Mark)[] chips = new (Image, Text, Image)[MaxChips];
            private readonly RectTransform chipRow;
            private readonly Text thirdMetric;
            private bool petMode;

            private sealed class Node
            {
                public RectTransform Root;
                public Image Disc;
                public Image Ring;
                public Image Icon;
                public Text Name;
                public Text Note;
            }

            public DevelopmentPanel(RectTransform content, Action close, Action readStory, Action openBlocks,
                Action openReport, Action openJournal)
            {
                Root = content.parent.gameObject;
                var heading = SheetHeading("Development Heading", content, "Growth", Height);
                heading.rectTransform.offsetMin = new Vector2(0, Height - 66);
                SheetClose("Done", "Done", content, Height, close);

                age = Label("Development Age", content, "", 22, Secondary, TextAnchor.MiddleLeft,
                    new Vector2(0, Height - 96), new Vector2(0.72f, 0), new Vector2(0, Height - 64));
                FitText(age, 16, 22);

                // The milestone path: nodes on a soft track, the reached part in green.
                path = Box("Growth Path", content, Vector2.zero, Vector2.right, new Vector2(0, Height - 214),
                    new Vector2(0, Height - 104));
                SoftShapes.Radius(Surface(path, Mint), Px(20));
                track = Box("Growth Track", path, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, Vector2.zero);
                SoftShapes.Pill(Surface(track, WithAlpha(Color.white, 0.8f)));
                var fill = Box("Growth Track Fill", track, Vector2.zero, new Vector2(0, 1), Vector2.zero, Vector2.zero);
                trackFill = Surface(fill, Fern);
                SoftShapes.Pill(trackFill);
                for (var i = 0; i < MaxNodes; i++)
                {
                    var node = new Node();
                    node.Root = Box("Milestone " + i, path, new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, Vector2.zero);
                    var disc = Box("Disc", node.Root, new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                        new Vector2(-NodeSize / 2, -12 - NodeSize), new Vector2(NodeSize / 2, -12));
                    node.Disc = Surface(disc, Color.white);
                    SoftShapes.Disc(node.Disc);
                    node.Ring = Surface(Box("Ring", disc, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), Fern);
                    SoftShapes.Ring(node.Ring, true);
                    node.Icon = IconAt("Icon", disc, "Check", Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, 28);
                    node.Name = Label("Name", node.Root, "", 19, Ink, TextAnchor.MiddleCenter, new Vector2(2, 22),
                        new Vector2(1, 0), new Vector2(-2, 44), FontStyle.Bold);
                    FitText(node.Name, 13, 19);
                    node.Note = Label("Note", node.Root, "", 16, FernDeep, TextAnchor.MiddleCenter, new Vector2(2, 2),
                        new Vector2(1, 0), new Vector2(-2, 22), FontStyle.Bold);
                    FitText(node.Note, 12, 16);
                    nodes[i] = node;
                }

                Feedback = Label("Development Feedback", content, "", 20, Muted, TextAnchor.MiddleLeft,
                    new Vector2(4, Height - 250), Vector2.right, new Vector2(-4, Height - 218));
                FitText(Feedback, 14, 20);

                rhythm = MetricCard("Rhythm", "Rhythm Value", "Sun", content, 0, 1f / 3, Lilac, out _, out _);
                bond = MetricCard("Bond", "Bond Value", "Heart", content, 1f / 3, 2f / 3, Blush, out _, out var bondCard);
                var bar = Box("Bond Bar", bondCard, Vector2.zero, Vector2.right, new Vector2(72, 22), new Vector2(-14, 32));
                SoftShapes.Pill(Surface(bar, WithAlpha(Color.white, 0.8f)));
                bondBar = Surface(Box("Bond Bar Fill", bar, Vector2.zero, new Vector2(0, 1), Vector2.zero, Vector2.zero), BlushInk);
                SoftShapes.Pill(bondBar);
                blockTowers = MetricCard("Towers", "Towers Value", "Blocks", content, 2f / 3, 1, Butter, out thirdIcon, out _);
                thirdMetric = blockTowers.transform.parent.Find("Metric Label").GetComponent<Text>();

                chipRow = Box("Growth Chips", content, Vector2.zero, Vector2.right, new Vector2(0, 114), new Vector2(0, 156));
                for (var i = 0; i < MaxChips; i++)
                {
                    chips[i] = Pill("Growth Chip " + i, chipRow, "", Paper, Ink, FernDeep, "Star");
                    chips[i].Label.fontSize = 19;
                    chips[i].Pill.gameObject.SetActive(false);
                }

                ReadStory = Tile("Read a story", content, 0, 0.25f, "Story", Blush, readStory);
                StackBlocks = Tile("Stack blocks", content, 0.25f, 0.5f, "Blocks", Butter, openBlocks);
                OpenReport = Tile("Baby report", content, 0.5f, 0.75f, "Report", Sky, openReport);
                OpenJournal = Tile("Journal", content, 0.75f, 1, "Journal", Lilac, openJournal);
                stackTitle = StackBlocks.GetComponentInChildren<Text>();
                blockAvailability = Label("Blocks Availability", StackBlocks.transform, "Walkers",
                    16, Muted, TextAnchor.MiddleCenter, new Vector2(4, 4), Vector2.right, new Vector2(-4, 26), FontStyle.Bold);
                FitText(blockAvailability, 11, 16);
                Root.SetActive(false);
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
                stackTitle.rectTransform.offsetMin = new Vector2(stackTitle.rectTransform.offsetMin.x, state.CanWalk ? 8 : 26);
                blockAvailability.gameObject.SetActive(!state.CanWalk);
                ShowChips(chipList);
            }

            // A pet's Growth: its milestone path, rhythm, Bond and Trust (temperament's Security for pets), chips and
            // the journal. `meals` is how many on-time meals the setback's good day asks for.
            public void UpdatePet(PetState pet, string ageText, GrowthReport growth, BondRecord bonding,
                SecurityPhase trust, int meals, IReadOnlyList<(string Icon, string Text)> chipList)
            {
                SetMode(true);
                age.text = ageText;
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
                ShowChips(chipList);
            }

            // A dog's or cat's profile and tricks (PetProfile), as a chip: girl or boy, then the tricks learned or none yet.
            public static (string Icon, string Text)? TricksChip(PetState pet, PetProfile profile)
            {
                if (profile == null)
                    return null;
                var names = new List<string>();
                foreach (var trick in profile.Known(pet.Species))
                    names.Add(PetProfile.Find(trick).Name);
                var who = profile.Sex == PetSex.Girl ? "Girl" : "Boy";
                return ("Paw", who + " · " + (names.Count == 0 ? "no tricks yet" : string.Join(", ", names)));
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
                ((RectTransform)bondBar.transform).anchorMax = new Vector2(Mathf.Max(0.06f, amount / 100f), 1);
            }

            // The path: each milestone a node, the words a fourth for a baby. The next fills its ring as it nears.
            private void ShowPath(List<(string Name, bool Reached, MotorSkill Skill)> skills, GrowthReport growth,
                WordsReport words)
            {
                var count = Math.Min(MaxNodes, skills.Count + (words != null ? 1 : 0));
                var lastReached = -1;
                for (var i = 0; i < MaxNodes; i++)
                {
                    var node = nodes[i];
                    node.Root.gameObject.SetActive(i < count);
                    if (i >= count)
                        continue;
                    node.Root.anchorMin = new Vector2((float)i / count, 0);
                    node.Root.anchorMax = new Vector2((float)(i + 1) / count, 1);

                    bool reached, next, shy = false;
                    double readiness;
                    TimeSpan expected;
                    if (i < skills.Count)
                    {
                        var skill = skills[i];
                        node.Name.text = skill.Name;
                        reached = skill.Reached;
                        next = growth != null && growth.Next == skill.Skill;
                        shy = growth != null && growth.Shy == skill.Skill;
                        readiness = growth?.Readiness ?? 0;
                        expected = growth?.ExpectedIn ?? TimeSpan.Zero;
                    }
                    else
                    {
                        node.Name.text = "Words";
                        reached = words.Reached;
                        next = !reached && growth != null && growth.Next == MotorSkill.None;
                        readiness = words.Readiness;
                        expected = words.ExpectedIn;
                    }

                    if (reached)
                        lastReached = i;
                    var paused = next && growth.Paused;
                    var tone = shy ? Amber : reached ? Fern : next ? Color.white : WithAlpha(Color.white, 0.55f);
                    node.Disc.color = tone;
                    node.Ring.gameObject.SetActive(next && !paused);
                    node.Ring.fillAmount = Mathf.Clamp01((float)readiness);
                    node.Icon.sprite = Icon(shy ? "Heart" : reached ? "Check" : paused ? "Thermometer" : next ? "Growth" : "Lock");
                    node.Icon.color = reached || shy ? Color.white : next ? FernDeep : Secondary;
                    node.Name.color = reached || next ? Ink : Secondary;
                    node.Note.text = shy ? "Shy" : reached ? string.Empty : paused ? "Resting" : next ? SoonShort(expected) : string.Empty;
                    node.Note.color = shy ? Amber : FernDeep;
                }

                // The track runs from the first node's centre to the last's; the green part to the last one reached.
                var y = -12 - NodeSize / 2;
                track.anchorMin = new Vector2(0.5f / Math.Max(1, count), 1);
                track.anchorMax = new Vector2((count - 0.5f) / Math.Max(1, count), 1);
                track.offsetMin = new Vector2(0, y - 4);
                track.offsetMax = new Vector2(0, y + 4);
                track.gameObject.SetActive(count > 1);
                var share = count > 1 && lastReached > 0 ? (float)lastReached / (count - 1) : 0;
                ((RectTransform)trackFill.transform).anchorMax = new Vector2(share, 1);
                trackFill.enabled = share > 0;
            }

            // Chips sit left to right and hug their words; any that would not fit stay hidden.
            private void ShowChips(IReadOnlyList<(string Icon, string Text)> chipList)
            {
                var x = 0f;
                var room = chipRow.rect.width > 0 ? chipRow.rect.width : 960;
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
                                new Vector2(width, 42));
                            x += width + 10;
                        }
                    }

                    chip.Pill.gameObject.SetActive(shown);
                }
            }

            // The baby's tiles (story, blocks, report, journal) or a pet's Journal across the row.
            private void SetMode(bool pet)
            {
                if (petMode == pet && ReadStory.gameObject.activeSelf == !pet)
                    return;
                petMode = pet;
                ReadStory.gameObject.SetActive(!pet);
                StackBlocks.gameObject.SetActive(!pet);
                OpenReport.gameObject.SetActive(!pet);
                thirdMetric.text = pet ? "Trust" : "Towers";
                thirdIcon.sprite = Icon(pet ? "Paw" : "Blocks");
                var journalRect = (RectTransform)OpenJournal.transform;
                journalRect.anchorMin = new Vector2(pet ? 0 : 0.75f, 0);
                journalRect.offsetMin = new Vector2(pet ? 0 : 8, journalRect.offsetMin.y);
            }

            // A compact pastel tile: an icon left of its label.
            private static Button Tile(string title, RectTransform content, float left, float right, string icon, Color tint,
                Action action)
            {
                var button = ActionButton(title, content, left, right, 6, 100, action, tint, Ink);
                var rect = (RectTransform)button.transform;
                rect.offsetMin = new Vector2(left == 0 ? 0 : 8, rect.offsetMin.y);
                rect.offsetMax = new Vector2(right == 1 ? 0 : -8, rect.offsetMax.y);
                SoftShapes.Radius(button.image, Px(20));
                IconAt("Icon", button.transform, icon, Ink, new Vector2(0.5f, 1), new Vector2(0, -24), Px(18));
                var label = button.GetComponentInChildren<Text>();
                label.rectTransform.offsetMin = new Vector2(6, 8);
                label.rectTransform.offsetMax = new Vector2(-6, -46);
                FitText(label, 15, 23);
                return button;
            }

            // A pastel card: a small icon and label on top, a big value below.
            private static Text MetricCard(string label, string valueName, string icon, Transform parent, float left,
                float right, Color tint, out Image iconImage, out RectTransform card)
            {
                card = Box(label, parent, new Vector2(left, 0), new Vector2(right, 0),
                    new Vector2(left == 0 ? 0 : 8, 164), new Vector2(right == 1 ? 0 : -8, Height - 254));
                SoftShapes.Radius(Surface(card, tint), Px(20));
                iconImage = IconAt(label + " Icon", card, icon, Muted, new Vector2(0, 1), new Vector2(26, -24), 24);
                var name = Label("Metric Label", card, label, 18, Muted, TextAnchor.MiddleLeft,
                    new Vector2(44, -40), Vector2.one, new Vector2(-8, -8), FontStyle.Bold);
                name.rectTransform.anchorMin = new Vector2(0, 1);
                FitText(name, 13, 18);
                var value = Label(valueName, card, "", 30, Ink, TextAnchor.MiddleLeft,
                    new Vector2(14, 6), Vector2.right, new Vector2(-8, 48), FontStyle.Bold);
                FitText(value, 18, 30);
                return value;
            }
        }
    }
}
