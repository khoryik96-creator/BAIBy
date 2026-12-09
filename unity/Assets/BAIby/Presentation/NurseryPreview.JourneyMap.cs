using System;
using System.Collections.Generic;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // The journey map (docs/ui-and-progression-plan.md, long-term goals): the Journey's Path page. A winding trail of a
    // companion's life, one stop at a time: done stops are green with a tick, the one ahead glows yellow, and the rest
    // wait under a lock. A row of names on top switches between companions. A baby walks Newborn to Grown up; a pet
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
                        Stops = new List<TrailMap.Stop>
                        {
                            new TrailMap.Stop("Arrival", "Home", true, $"{name} came home. The journey starts here!"),
                            new TrailMap.Stop("First trick", "Play", trick,
                                $"Care for and play with {name} every day. Their first skill on the Grow tab comes with time."),
                            new TrailMap.Stop("Grown", "Growth", pet.IsGrown,
                                $"{name} grows up with steady daily care. The Grow tab shows how close they are."),
                            new TrailMap.Stop("Adventure", "Explore", record.Adventure,
                                $"Once {name} is grown, an adventure pops up in their room. Say yes!"),
                            new TrailMap.Stop("Pet show", "Star", record.Show,
                                $"After the adventure, a pet show invite pops up in {name}'s room."),
                            new TrailMap.Stop("Best friend", "Heart", friend,
                                $"When neighbourhood pets come to play, say yes. One becomes {name}'s best friend."),
                            new TrailMap.Stop("Golden years", "Sun", PetJourney.IsSenior(pet),
                                $"From day 150, a grown {name} enjoys cosy golden years."),
                        },
                    });
                }
                else if (household.PreviewState(companion.Slot) is BabyState baby)
                {
                    var index = LifeStages.BabyIndex(baby, household.PathOf(companion.Slot) != LifePath.None);
                    var icons = new[] { "Rattle", "Plush", "Blocks", "Explore", "Talk", "Story", "Report", "Journal", "Star" };
                    var stops = new List<TrailMap.Stop>();
                    for (var i = 0; i < LifeStages.Baby.Count; i++)
                        stops.Add(new TrailMap.Stop(LifeStages.Baby[i], icons[Math.Min(i, icons.Length - 1)], i <= index,
                            $"{companion.Name} reaches {LifeStages.Baby[i]} with daily care and the chapter goals on the Grow tab."));
                    trails.Add(new TrailMap.Trail { Name = companion.Name, Stops = stops });
                }
            }

            return trails;
        }

        private sealed class TrailMap
        {
            public const int MaxTrails = 4;
            private const int MaxStops = 9;
            private const float Top = 150;
            private const float NodeSize = 64;
            private const int Steps = 4;
            private const float HintSpace = 118;
            // The trail winds left, middle, right, middle and back.
            private static readonly float[] Lanes = { 0.2f, 0.5f, 0.8f, 0.5f };

            private readonly RectTransform root;
            private readonly Button[] names = new Button[MaxTrails];
            private readonly Text[] nameLabels = new Text[MaxTrails];
            private readonly RectTransform[] nodes = new RectTransform[MaxStops];
            private readonly Image[] discs = new Image[MaxStops];
            private readonly Image[] icons = new Image[MaxStops];
            private readonly Text[] labels = new Text[MaxStops];
            private readonly Image[][] steps = new Image[MaxStops - 1][];
            private readonly Text empty;
            private readonly Text hint;
            private List<Trail> trails = new List<Trail>();
            private int shown;
            private float stride;

            public struct Stop
            {
                public string Name;
                public string Icon;
                public bool Done;
                public string How;

                public Stop(string name, string icon, bool done, string how)
                {
                    Name = name;
                    Icon = icon;
                    Done = done;
                    How = how;
                }
            }

            public struct Trail
            {
                public string Name;
                public List<Stop> Stops;
            }

            public TrailMap(RectTransform root)
            {
                this.root = root;
                // Whose trail: a row of name pills.
                for (var i = 0; i < MaxTrails; i++)
                {
                    var index = i;
                    var pill = ActionButton("Trail " + i, root, i / (float)MaxTrails, (i + 1) / (float)MaxTrails, 0, 0, () => Pick(index), Mist,
                        Secondary);
                    PlaceFromTop((RectTransform)pill.transform, i / (float)MaxTrails, (i + 1) / (float)MaxTrails, Top, Top + 56, 3, 3);
                    SoftShapes.Pill(pill.image);
                    nameLabels[i] = pill.GetComponentInChildren<Text>();
                    FitText(nameLabels[i], 14, 22);
                    names[i] = pill;
                }

                for (var i = 0; i < MaxStops - 1; i++)
                {
                    steps[i] = new Image[Steps];
                    for (var s = 0; s < Steps; s++)
                    {
                        var dot = Box("Step", root, new Vector2(0, 1), new Vector2(0, 1), new Vector2(-6, -6), new Vector2(6, 6));
                        steps[i][s] = Surface(dot, Divider);
                        SoftShapes.Disc(steps[i][s]);
                    }
                }

                for (var i = 0; i < MaxStops; i++)
                {
                    nodes[i] = Box("Stop " + i, root, new Vector2(0, 1), new Vector2(0, 1), new Vector2(-NodeSize / 2, -NodeSize / 2),
                        new Vector2(NodeSize / 2, NodeSize / 2));
                    discs[i] = Surface(nodes[i], Divider);
                    SoftShapes.Disc(discs[i]);
                    // A tap on a stop says how to get there.
                    var index = i;
                    discs[i].raycastTarget = true;
                    var tap = nodes[i].gameObject.AddComponent<Button>();
                    tap.targetGraphic = discs[i];
                    tap.colors = Pressable();
                    tap.onClick.AddListener(Clicked);
                    tap.onClick.AddListener(() => Explain(index));
                    icons[i] = IconAt("Icon", nodes[i], "Lock", Secondary, new Vector2(0.5f, 0.5f), Vector2.zero, 34);
                    labels[i] = Label("Name", nodes[i], "", 21, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                    labels[i].rectTransform.anchorMin = new Vector2(1, 0);
                    labels[i].rectTransform.anchorMax = new Vector2(1, 1);
                    labels[i].rectTransform.offsetMin = new Vector2(10, 0);
                    labels[i].rectTransform.offsetMax = new Vector2(190, 0);
                    FitText(labels[i], 14, 21);
                }

                empty = Label("No trails", root, "Adopt someone to start a journey.", 22, Secondary, TextAnchor.MiddleCenter, Vector2.zero,
                    Vector2.one, Vector2.zero);
                PlaceFromTop(empty.rectTransform, 0, 1, Top + 80, Top + 140, 3, 3);
                hint = Label("Stop hint", root, "", 23, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                FitText(hint, 16, 23);
                PlaceFromTop(hint.rectTransform, 0.02f, 0.98f, JourneyPanel.Height - HintSpace, JourneyPanel.Height - 30, 3, 3);
            }

            // The hint under the trail: the tapped stop, else the one ahead.
            private void Explain(int index)
            {
                var stops = trails.Count > 0 ? trails[shown].Stops : null;
                if (stops == null || index < 0 || index >= stops.Count)
                {
                    hint.text = "";
                    return;
                }

                var stop = stops[index];
                hint.text = stop.Done && index > 0 ? $"{stop.Name}: done!" : $"{stop.Name}: {stop.How}";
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
                Draw();
            }

            private void Draw()
            {
                for (var i = 0; i < MaxTrails; i++)
                {
                    var has = i < trails.Count && trails.Count > 1;
                    names[i].gameObject.SetActive(has);
                    if (!has)
                        continue;
                    nameLabels[i].text = trails[i].Name;
                    names[i].image.color = i == shown ? FernSoft : Mist;
                    nameLabels[i].color = i == shown ? FernDeep : Secondary;
                }

                empty.gameObject.SetActive(trails.Count == 0);
                var stops = trails.Count > 0 ? trails[shown].Stops : new List<Stop>();
                var width = root.rect.width > 0 ? root.rect.width : 690;
                var top = trails.Count > 1 ? Top + 100 : Top + 40;
                stride = Mathf.Min(110, (JourneyPanel.Height - HintSpace - 20 - top) / Mathf.Max(1, stops.Count));
                // The stop ahead: the first not yet done.
                var ahead = stops.FindIndex(stop => !stop.Done);
                Explain(ahead);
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
                    var at = Spot(i, width, top);
                    nodes[i].anchoredPosition = at;
                    var current = i == ahead;
                    discs[i].color = stop.Done ? Fern : current ? EnergyRing : Divider;
                    nodes[i].localScale = current ? Vector3.one * 1.15f : Vector3.one;
                    icons[i].sprite = Icon(stop.Done ? "Check" : current ? stop.Icon : "Lock");
                    icons[i].color = stop.Done || current ? Color.white : WithAlpha(Secondary, 0.6f);
                    labels[i].text = stop.Name;
                    labels[i].color = stop.Done || current ? Ink : Secondary;
                    // The name sits on the open side: left of a stop in the right lane, right of the others.
                    var right = Lanes[i % Lanes.Length] > 0.6f;
                    labels[i].alignment = right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
                    labels[i].rectTransform.anchorMin = new Vector2(right ? 0 : 1, 0);
                    labels[i].rectTransform.anchorMax = new Vector2(right ? 0 : 1, 1);
                    labels[i].rectTransform.offsetMin = new Vector2(right ? -200 : 10, 0);
                    labels[i].rectTransform.offsetMax = new Vector2(right ? -10 : 200, 0);
                    if (i + 1 < stops.Count)
                    {
                        var next = Spot(i + 1, width, top);
                        for (var s = 0; s < Steps; s++)
                        {
                            var dot = steps[i][s];
                            dot.rectTransform.anchoredPosition = Vector2.Lerp(at, next, (s + 1f) / (Steps + 1));
                            dot.color = stops[i + 1].Done ? Fern : Divider;
                        }
                    }
                }
            }

            private Vector2 Spot(int index, float width, float top) =>
                new Vector2(Lanes[index % Lanes.Length] * width, -(top + NodeSize / 2 + index * stride));
        }
    }
}
