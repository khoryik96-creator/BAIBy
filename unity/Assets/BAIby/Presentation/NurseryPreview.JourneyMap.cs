using System;
using System.Collections.Generic;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // The journey map (docs/ui-and-progression-plan.md, long-term goals): the Journey's Paths tab. A winding trail of a
    // companion's life, one stop at a time: done stops are green with a tick, the one ahead is yellow and named on the card
    // above, and the rest are still pale. A row of faces switches between companions. A baby walks Newborn to Grown up; a pet
    // walks Arrival, First trick, Grown, Adventure, Pet show, Best friend and Golden years.
    public sealed partial class NurseryPreview
    {
        private TrailMap trailMap;

        // Every awake, readable companion's trail, in household order (up to four).
        private List<TrailMap.Trail> Trails()
        {
            var trails = new List<TrailMap.Trail>();
            foreach (var companion in household.Companions)
            {
                if (trails.Count >= TrailMap.MaxTrails || !companion.IsReadable)
                    continue;
                if (companion.IsPet && household.PreviewPetState(companion.Slot) is PetState pet)
                {
                    var record = household.JourneyOf(companion.Slot);
                    var trick = false;
                    var profile = PetCareProfile.For(pet.Species);
                    if (profile != null)
                        foreach (var skill in profile.Skills)
                            trick |= pet.HasReached(skill);
                    var friend = false;
                    foreach (var goal in record.Celebrated)
                        friend |= goal == PetJourneyGoal.BestFriend;
                    var name = companion.Name;
                    trails.Add(new TrailMap.Trail
                    {
                        Name = name,
                        Pet = PictureOf(CompanionPortrait(companion)),
                        Stops = new List<TrailMap.Stop>
                        {
                            new TrailMap.Stop("Arrival", "House", true, $"{name} came home. The journey starts here!"),
                            new TrailMap.Stop("First trick", "Hoop", trick,
                                $"Care for and play with {name} every day. Their first skill on the Grow tab comes with time."),
                            new TrailMap.Stop("Grown", "Sprout", pet.IsGrown,
                                $"{name} grows up with steady daily care. The Grow tab shows how close they are."),
                            new TrailMap.Stop("Adventure", "Map", record.Adventure,
                                $"Once {name} is grown, an adventure pops up in their room. Say yes!"),
                            new TrailMap.Stop("Pet show", "Trophy", record.Show,
                                $"After the adventure, a pet show invite pops up in {name}'s room."),
                            new TrailMap.Stop("Best friend", "Heart", friend,
                                $"When neighbourhood pets come to play, say yes. One becomes {name}'s best friend."),
                            new TrailMap.Stop("Golden years", "Sunrise", PetJourney.IsSenior(pet),
                                $"From day 150, a grown {name} enjoys cosy golden years."),
                        },
                    });
                }
                else if (household.PreviewState(companion.Slot) is BabyState baby)
                {
                    var index = LifeStages.BabyIndex(baby, household.PathOf(companion.Slot) != LifePath.None);
                    var arts = new[] { "Baby", "SkillSit", "SkillCrawl", "SkillWalk", "Blocks", "Ball", "Book", "Music", "Crown" };
                    var stops = new List<TrailMap.Stop>();
                    for (var i = 0; i < LifeStages.Baby.Count; i++)
                        stops.Add(new TrailMap.Stop(LifeStages.Baby[i], arts[Math.Min(i, arts.Length - 1)], i <= index,
                            $"{companion.Name} reaches {LifeStages.Baby[i]} with daily care and the chapter goals on the Grow tab."));
                    trails.Add(new TrailMap.Trail { Name = companion.Name, Baby = CompanionPortrait(companion), Stops = stops });
                }
            }

            return trails;
        }

        private sealed class TrailMap
        {
            public const int MaxTrails = 4;
            private const int MaxStops = 9;
            private const float NamesHeight = 98;
            private const float NextHeight = 176;
            private const float NodeSize = 112;
            private const float Stride = 156;
            private const int Steps = 4;
            // The trail winds left, middle, right, middle and back.
            private static readonly float[] Lanes = { 0.14f, 0.42f, 0.7f, 0.42f };

            private readonly Button[] names = new Button[MaxTrails];
            private readonly Text[] nameLabels = new Text[MaxTrails];
            private readonly FaceDisc[] faces = new FaceDisc[MaxTrails];
            private readonly RectTransform next;
            private readonly Image nextArt;
            private readonly Text nextTitle;
            private readonly Text hint;
            private readonly RectTransform[] nodes = new RectTransform[MaxStops];
            private readonly Image[] discs = new Image[MaxStops];
            private readonly Image[] arts = new Image[MaxStops];
            private readonly Image[] ticks = new Image[MaxStops];
            private readonly Text[] labels = new Text[MaxStops];
            private readonly Text[] notes = new Text[MaxStops];
            private readonly Image[][] steps = new Image[MaxStops - 1][];
            private readonly GameObject empty;
            private readonly Action<string> tell;
            private readonly Action resized;
            private List<Trail> trails = new List<Trail>();
            private int shown;

            // How tall the tab is for the trail on show.
            public float Height { get; private set; } = NextHeight;

            public struct Stop
            {
                public string Name;
                public string Art;
                public bool Done;
                public string How;

                public Stop(string name, string art, bool done, string how)
                {
                    Name = name;
                    Art = art;
                    Done = done;
                    How = how;
                }
            }

            public struct Trail
            {
                public string Name;
                // A baby's portrait, or the pet's.
                public Sprite Baby;
                public PetPicture Pet;
                public List<Stop> Stops;
            }

            // tell shows a line about a stop; resized is called when the trail on show changes its length.
            public TrailMap(RectTransform root, Action<string> tell, Action resized)
            {
                this.tell = tell;
                this.resized = resized;
                // Whose trail: a row of faces and names, the one on show yellow.
                for (var i = 0; i < MaxTrails; i++)
                {
                    var index = i;
                    names[i] = ActionButton("Trail " + i, root, 0, 1, 0, 0, () => Pick(index), Paper, Ink);
                    SoftShapes.Radius(names[i].image, Px(20));
                    faces[i] = new FaceDisc("Trail Face " + i, names[i].transform, new Vector2(0, 0.5f), new Vector2(46, 0), 66, Sky);
                    nameLabels[i] = names[i].GetComponentInChildren<Text>();
                    nameLabels[i].rectTransform.offsetMin = new Vector2(84, 0);
                    nameLabels[i].rectTransform.offsetMax = new Vector2(-10, 0);
                    nameLabels[i].alignment = TextAnchor.MiddleLeft;
                    FitText(nameLabels[i], 20, 30);
                }

                next = Box("Next Stop", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                SoftShapes.Radius(Surface(next, Butter), Px(22));
                nextArt = ArtAt("Next Art", next, "Star", new Vector2(0, 0.5f), new Vector2(76, 0), 108);
                nextTitle = Label("Next Title", next, "", 35, Ink, TextAnchor.LowerLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(nextTitle, 26, 35);
                PlaceFromTop(nextTitle.rectTransform, 0, 1, 14, 62, 146, 22);
                hint = Label("Stop hint", next, "", 26, Secondary, TextAnchor.UpperLeft, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(hint, 21, 26);
                PlaceFromTop(hint.rectTransform, 0, 1, 64, NextHeight - 12, 146, 22);

                for (var i = 0; i < MaxStops - 1; i++)
                {
                    steps[i] = new Image[Steps];
                    for (var s = 0; s < Steps; s++)
                    {
                        steps[i][s] = Surface(Box("Step", root, Vector2.up, Vector2.up, new Vector2(-9, -9), new Vector2(9, 9)), Divider);
                        SoftShapes.Disc(steps[i][s]);
                    }
                }

                for (var i = 0; i < MaxStops; i++)
                {
                    // A tap on a stop says how to get there.
                    var index = i;
                    nodes[i] = Box("Stop " + i, root, Vector2.up, Vector2.up, Vector2.one * -NodeSize / 2, Vector2.one * NodeSize / 2);
                    discs[i] = Surface(nodes[i], Divider);
                    SoftShapes.Disc(discs[i]);
                    Sticker(discs[i], 3, 4);
                    discs[i].raycastTarget = true;
                    nodes[i].gameObject.AddComponent<PressBounce>();
                    var tap = nodes[i].gameObject.AddComponent<Button>();
                    tap.targetGraphic = discs[i];
                    tap.colors = Pressable();
                    tap.onClick.AddListener(Clicked);
                    tap.onClick.AddListener(() => Explain(index));
                    arts[i] = ArtAt("Art", nodes[i], "Star", new Vector2(0.5f, 0.5f), Vector2.zero, 74);
                    ticks[i] = ChosenMark("Tick", nodes[i], 42);
                    labels[i] = Label("Name", nodes[i], "", 32, Ink, TextAnchor.LowerLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                    notes[i] = Label("Note", nodes[i], "", 25, Secondary, TextAnchor.UpperLeft, Vector2.zero, Vector2.one, Vector2.zero);
                }

                var none = Box("No trails", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(none, 0, 1, 8, 8 + NextHeight);
                SoftShapes.Radius(Surface(none, Butter), Px(22));
                Label("No trails Text", none, "Adopt someone to start a journey.", 28, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one,
                    Vector2.zero);
                empty = none.gameObject;
            }

            private void Explain(int index)
            {
                var stop = trails[shown].Stops[index];
                tell(stop.Done && index > 0 ? $"{stop.Name}: done!" : stop.How);
            }

            public void Show(List<Trail> trails)
            {
                this.trails = trails ?? new List<Trail>();
                shown = Mathf.Clamp(shown, 0, Mathf.Max(0, this.trails.Count - 1));
                Draw();
            }

            private void Pick(int index)
            {
                shown = index;
                tell(string.Empty);
                Draw();
            }

            private void Draw()
            {
                var several = trails.Count > 1;
                for (var i = 0; i < MaxTrails; i++)
                {
                    var has = several && i < trails.Count;
                    names[i].gameObject.SetActive(has);
                    if (!has)
                        continue;
                    // Two or three share the row in halves or thirds.
                    PlaceFromTop((RectTransform)names[i].transform, i / (float)trails.Count, (i + 1f) / trails.Count, 8, 8 + NamesHeight - 10,
                        i == 0 ? 0 : 7, i == trails.Count - 1 ? 0 : 7);
                    nameLabels[i].text = trails[i].Name;
                    names[i].image.color = i == shown ? Honey : Paper;
                    if (trails[i].Baby != null)
                        faces[i].ShowBaby(trails[i].Baby);
                    else
                        faces[i].ShowPet(trails[i].Pet);
                }

                empty.SetActive(trails.Count == 0);
                var stops = trails.Count > 0 ? trails[shown].Stops : new List<Stop>();
                // The stop ahead: the first not yet done.
                var ahead = stops.FindIndex(stop => !stop.Done);
                var top = several ? NamesHeight + 26f : 8;
                next.gameObject.SetActive(stops.Count > 0);
                if (stops.Count > 0)
                {
                    PlaceFromTop(next, 0, 1, top, top + NextHeight);
                    SetArt(nextArt, ahead >= 0 ? stops[ahead].Art : "Trophy");
                    nextTitle.text = ahead >= 0 ? "Next: " + stops[ahead].Name : "The whole path, done!";
                    hint.text = ahead >= 0 ? stops[ahead].How : $"{trails[shown].Name} has been everywhere on this map.";
                }

                top += NextHeight + 40;
                for (var i = 0; i < MaxStops; i++)
                {
                    var has = i < stops.Count;
                    nodes[i].gameObject.SetActive(has);
                    if (i < MaxStops - 1)
                        foreach (var dot in steps[i])
                            dot.gameObject.SetActive(has && i + 1 < stops.Count);
                    if (!has)
                        continue;
                    var stop = stops[i];
                    var at = Spot(i, top);
                    nodes[i].anchoredPosition = at;
                    var current = i == ahead;
                    discs[i].color = stop.Done ? FernSoft : current ? Honey : Cream;
                    SetArt(arts[i], stop.Art);
                    arts[i].color = new Color(1, 1, 1, stop.Done || current ? 1 : 0.4f);
                    ticks[i].gameObject.SetActive(stop.Done);
                    labels[i].text = stop.Name;
                    labels[i].color = stop.Done || current ? Ink : Secondary;
                    notes[i].text = current ? "Up next" : string.Empty;
                    // The name sits on the open side: left of a stop in the right lane, right of the others.
                    var right = Lanes[i % Lanes.Length] > 0.6f;
                    foreach (var text in new[] { labels[i], notes[i] })
                    {
                        var isName = text == labels[i];
                        text.alignment = !isName ? (right ? TextAnchor.UpperRight : TextAnchor.UpperLeft)
                            : current ? (right ? TextAnchor.LowerRight : TextAnchor.LowerLeft) : right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
                        text.rectTransform.anchorMin = new Vector2(right ? 0 : 1, isName && current ? 0.5f : 0);
                        text.rectTransform.anchorMax = new Vector2(right ? 0 : 1, isName ? 1 : 0.5f);
                        text.rectTransform.offsetMin = new Vector2(right ? -320 : 20, 0);
                        text.rectTransform.offsetMax = new Vector2(right ? -20 : 320, 0);
                    }

                    if (i + 1 < stops.Count)
                    {
                        var after = Spot(i + 1, top);
                        for (var s = 0; s < Steps; s++)
                        {
                            var dot = steps[i][s];
                            // Between the two discs, not under them.
                            dot.rectTransform.anchoredPosition = Vector2.Lerp(at, after, 0.32f + 0.12f * s);
                            dot.color = stops[i + 1].Done ? Fern : Divider;
                        }
                    }
                }

                Height = top + Mathf.Max(0, stops.Count) * Stride;
                resized();
            }

            private static Vector2 Spot(int index, float top) =>
                new Vector2(Lanes[index % Lanes.Length] * StackWidth, -(top + NodeSize / 2 + index * Stride));
        }
    }
}
