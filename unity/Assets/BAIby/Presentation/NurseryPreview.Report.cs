using System;
using BAIby.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    public sealed partial class NurseryPreview
    {
        private ReportPanel report;

        // The baby report: each track's quality and the growth chart band, the milestones with the next one's
        // projection, interests, and Bond with a warm word for where temperament stands right now.
        private sealed class ReportPanel
        {
            public const float Height = 744;
            private readonly Text[] tracks = new Text[4];
            private readonly Text band;
            private readonly Text sitting;
            private readonly Text crawling;
            private readonly Text walking;
            private readonly Text favoriteToy;
            private readonly Text stories;
            private readonly Text blocks;
            private readonly Text bond;
            private readonly Image bondBar;
            private readonly Text temperament;
            private readonly Text heading;
            private readonly Text interests;

            public GameObject Root { get; }
            public Button Done { get; }

            public ReportPanel(RectTransform content, Action close)
            {
                Root = content.parent.gameObject;
                (heading, Done) = SheetTitle("Report Heading", content, "Baby report", "Close baby report", close);

                Section("Report Growth Section", content, 84, "Growth");
                band = Label("Report Growth Chart", content, "", 25, FernDeep, TextAnchor.MiddleRight, Vector2.zero, Vector2.one,
                    Vector2.zero, FontStyle.Bold);
                FitText(band, 20, 25);
                PlaceFromTop(band.rectTransform, 0.3f, 1, 84, 124, 0, 6);
                tracks[(int)DevelopmentTrack.Motor] = Cell("Report Moving", content, 0, 128);
                tracks[(int)DevelopmentTrack.Learning] = Cell("Report Learning", content, 1, 128);
                tracks[(int)DevelopmentTrack.Social] = Cell("Report Bonding", content, 0, 186);
                tracks[(int)DevelopmentTrack.Physical] = Cell("Report Growing", content, 1, 186);

                Section("Milestones", content, 250);
                sitting = Milestone("Sitting and reaching", "Report Sitting", "SkillSit", content, 294);
                crawling = Milestone("Crawling", "Report Crawling", "SkillCrawl", content, 344);
                walking = Milestone("First steps", "Report Walking", "SkillWalk", content, 394);

                interests = Section("Interests", content, 452);
                favoriteToy = Line("Report Favorite Toy", "Rattle", content, 496);
                stories = Line("Report Stories", "Book", content, 546);
                blocks = Line("Report Blocks", "Blocks", content, 596);

                var bondCard = Box("Report Bond", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(bondCard, 0, 1, 656, Height);
                SoftShapes.Radius(Surface(bondCard, Blush), Px(18));
                ArtAt("Bond Art", bondCard, "Heart", new Vector2(0, 0.5f), new Vector2(46, 0), 62);
                Label("Bond Label", bondCard, "Bond", 29, Ink, TextAnchor.MiddleLeft,
                    new Vector2(88, 42), Vector2.one, new Vector2(-400, -4), FontStyle.Bold);
                var bar = Box("Report Bond Bar", bondCard, new Vector2(0, 1), Vector2.one, new Vector2(180, -36), new Vector2(-140, -14));
                bondBar = Bar("Report Bond Fill", bar, Berry);
                temperament = Label("Report Temperament", bondCard, "", 24, Ink, TextAnchor.MiddleLeft,
                    new Vector2(88, 6), Vector2.right, new Vector2(-14, 42));
                FitText(temperament, 18, 24);
                bond = Label("Report Bond Value", bondCard, "", 29, Ink, TextAnchor.MiddleRight,
                    new Vector2(20, 42), Vector2.one, new Vector2(-18, -4), FontStyle.Bold);
                SetSheetHeight(content, Height);
                Root.SetActive(false);
            }

            public void UpdateDetails(BabyReport details, GrowthReport growth, string temperamentLine)
            {
                foreach (DevelopmentTrack track in Enum.GetValues(typeof(DevelopmentTrack)))
                    tracks[(int)track].text = growth == null ? string.Empty
                        : $"{TrackName(track)} · {TrackWord(track, growth.Quality(track))}";
                band.text = growth == null ? string.Empty : "Growth chart · " + BandName(growth.Band);
                SetMilestone(sitting, MotorSkill.Sitting, details.CanSitAndReach, growth);
                SetMilestone(crawling, MotorSkill.Crawling, details.CanCrawl, growth);
                SetMilestone(walking, MotorSkill.Walking, details.CanWalk, growth);
                favoriteToy.text = details.FavoriteToy is Toy favorite ? $"Favorite toy · {ToyName(favorite)}" : "No favorite toy yet";
                stories.text = details.EnjoysStories
                    ? $"Enjoys story time · {details.StorySessions} stories read"
                    : $"Stories read · {details.StorySessions}";
                blocks.text = details.EnjoysBlocks
                    ? $"Enjoys blocks · {details.BlockTowers} towers built"
                    : $"Towers built · {details.BlockTowers}";
                bond.text = $"{Mathf.RoundToInt((float)details.Bond)} / 100";
                SetBar(bondBar, (float)details.Bond / 100f);
                temperament.text = temperamentLine ?? string.Empty;
            }

            private static Text Section(string name, RectTransform content, float top, string text = null)
            {
                var section = Label(name, content, text ?? name, 33, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                PlaceFromTop(section.rectTransform, 0, 1, top, top + 40, 4, 4);
                return section;
            }

            // From the toddler years on, Interests becomes the life album (three lines), and the report is a life report.
            public void ShowAlbum(string[] album)
            {
                if (album == null)
                {
                    heading.text = "Baby report";
                    interests.text = "Interests";
                    return;
                }

                heading.text = "Life report";
                interests.text = "Life album";
                favoriteToy.text = album[0];
                stories.text = album[1];
                blocks.text = album[2];
            }

            // One track: a quiet cell in the grid of four.
            private static Text Cell(string name, RectTransform content, int column, float top)
            {
                var cell = Box(name + " Cell", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(cell, column / 2f, (column + 1) / 2f, top, top + 50, column == 0 ? 0 : 5, column == 1 ? 0 : 5);
                SoftShapes.Radius(Surface(cell, Mist), Px(14));
                var text = Label(name, cell, "", 25, Ink, TextAnchor.MiddleLeft, new Vector2(18, 0), Vector2.one, new Vector2(-10, 0));
                FitText(text, 20, 25);
                return text;
            }

            private static Text Line(string name, string art, RectTransform content, float top)
            {
                ArtAt(name + " Art", content, art, new Vector2(0, 1), new Vector2(26, -top - 24), 44);
                var text = Label(name, content, "", 25, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(text, 20, 25);
                PlaceFromTop(text.rectTransform, 0, 1, top, top + 48, 60, 0);
                return text;
            }

            private static Text Milestone(string title, string valueName, string art, RectTransform content, float top)
            {
                ArtAt(valueName + " Art", content, art, new Vector2(0, 1), new Vector2(26, -top - 24), 44);
                var name = Label(title, content, title, 25, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero);
                PlaceFromTop(name.rectTransform, 0, 0.54f, top, top + 48, 60, 0);
                FitText(name, 20, 25);
                // The status takes the right half: "Unlocked", "A bit shy", or "Likely in about 2 days".
                var value = Label(valueName, content, "", 25, Secondary, TextAnchor.MiddleRight, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                PlaceFromTop(value.rectTransform, 0.54f, 1, top, top + 48, 0, 6);
                FitText(value, 20, 25);
                return value;
            }

            private static void SetMilestone(Text status, MotorSkill skill, bool unlocked, GrowthReport growth)
            {
                status.text = MilestoneStatus(skill, unlocked, growth);
                status.color = unlocked ? FernDeep : Secondary;
            }
        }
    }
}
