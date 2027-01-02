using System;
using System.Collections.Generic;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    public sealed partial class NurseryPreview
    {
        // The bath after a walk (docs/walks.md): the pet stands in the tub, a sponge at the finger rubs the mud off and leaves
        // foam, and the shower rinses that away. As long as it takes; "Later" is always there.
        private sealed class WashScreen
        {
            private enum Step { Scrub, Rinse, Done }

            // The room's picture (tools/trips/walk.py) and where its mat lies, from its lower edge, in the picture's units.
            private const float RoomWide = 600, RoomHigh = 1000, MatAt = 95;
            private const float TubWide = 380, TubHigh = 210, Rim = 122;
            // How near the finger has to be to a spot, and how far it has to rub over one, in units of a phone 390 wide.
            private const float Near = 44, Rub = 150, NearFoam = 60;
            private const int MostFoam = 16;

            private readonly NurseryPreview game;
            private readonly Action washed;
            private readonly RectTransform root;
            private readonly Image room, tubBack, tubFront;
            private readonly RectTransform petRoot;
            private readonly Image pet;
            private readonly Glitter glitter;
            private readonly Image[] mud = new Image[WalkPlan.MostMud];
            private readonly float[] left = new float[WalkPlan.MostMud];
            private readonly RectTransform foamRoot;
            private readonly List<(Image Picture, float Size)> foam = new List<(Image, float)>();
            private readonly float[] froth = new float[MostFoam];
            private readonly Image tool;
            private readonly List<(Image Picture, float Phase)> drops = new List<(Image, float)>();
            private readonly Text title, tip;
            private readonly Image fill;
            private readonly Button later;
            private readonly List<(Image Picture, Vector2 At, float Delay)> sparkles = new List<(Image, Vector2, float)>();

            private PetPicture picture;
            private Step step;
            private int spots;
            private float unit = 1, clock, doneAt, rubbed, soundAt;
            private Vector2 finger, body, size;
            private bool touched;
            private string name;

            // Where the mud is, as shares of the pet's own width and height from the middle of its feet, and how large.
            private static readonly (Vector2 At, float Size)[] Spots =
            {
                (new Vector2(-0.15f, 0.2f), 0.19f), (new Vector2(0.17f, 0.22f), 0.18f), (new Vector2(0.02f, 0.42f), 0.2f), (new Vector2(-0.2f, 0.4f), 0.15f),
                (new Vector2(0.2f, 0.44f), 0.16f), (new Vector2(-0.1f, 0.66f), 0.15f), (new Vector2(0.12f, 0.8f), 0.13f)
            };

            public bool IsShown => root.gameObject.activeSelf;
            public bool IsDone => step == Step.Done;

            public WashScreen(NurseryPreview game, Transform parent, Action washed, Action skipped)
            {
                this.game = game;
                this.washed = washed;
                root = Box("Wash Screen", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                Surface(Box("Wash Wall", root, Vector2.zero, Vector2.one, new Vector2(-800, 0), new Vector2(800, 800)), Hex(0xE3F5FC));
                Surface(Box("Wash Floor", root, Vector2.zero, Vector2.right, new Vector2(-800, -800), new Vector2(800, 60)), Hex(0xCBE9F0));
                room = Surface(Box("Wash Room", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero), Color.white);
                var middle = new Vector2(0.5f, 0);
                tubBack = Surface(Box("Wash Tub Back", root, middle, middle, Vector2.zero, Vector2.zero), Color.white);
                petRoot = Box("Wash Pet", root, middle, middle, Vector2.zero, Vector2.zero);
                pet = Surface(Box("Wash Pet Picture", petRoot, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero), Color.white);
                pet.gameObject.AddComponent<Mask>();
                for (var i = 0; i < mud.Length; i++)
                    mud[i] = ArtAt("Wash Mud " + i, pet.transform, "Mud", Vector2.zero, Vector2.zero, 60);
                glitter = GlitterRound("Wash Glitter", petRoot);
                foamRoot = Box("Wash Foam", root, middle, middle, Vector2.zero, Vector2.zero);
                for (var i = 0; i < MostFoam; i++)
                    foam.Add((ArtAt("Wash Foam " + i, foamRoot, "Foam", Vector2.zero, Vector2.zero, 60), 0));
                tubFront = Surface(Box("Wash Tub Front", root, middle, middle, Vector2.zero, Vector2.zero), Color.white);
                for (var i = 0; i < 9; i++)
                {
                    var drop = Surface(Box("Wash Drop " + i, root, middle, middle, Vector2.zero, Vector2.zero), Hex(0x8CCBFA));
                    SoftShapes.Pill(drop);
                    drops.Add((drop, i / 9f));
                }

                for (var i = 0; i < 9; i++)
                    sparkles.Add((ArtAt("Wash Sparkle " + i, root, "Twinkle", middle, Vector2.zero, 60), new Vector2((i * 0.37f % 1 - 0.5f) * 1.3f, 0.15f + i * 0.61f % 1 * 0.9f), i * 0.09f));
                tool = ArtAt("Wash Tool", root, "Sponge", middle, Vector2.zero, 130);

                var head = Box("Wash Head", root, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-StackWidth / 2, -HeaderTop - 150), new Vector2(StackWidth / 2, -HeaderTop));
                var plate = Card(head, Paper, Px(18), 0);
                title = Label("Wash Title", plate.transform, "", 42, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(title, 26, 42);
                PlaceFromTop(title.rectTransform, 0, 1, 12, 70, 28, 190);
                tip = Label("Wash Tip", plate.transform, "", 29, Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(tip, 22, 29);
                PlaceFromTop(tip.rectTransform, 0, 1, 66, 104, 28, 190);
                var track = Box("Wash Track", plate.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(track, 0, 1, 112, 132, 28, 28);
                fill = Bar("Wash Fill", track, Azure);
                later = ActionButton("Wash later", plate.transform, 0, 0, 0, 0, () => skipped(), Mist, Ink);
                later.GetComponentInChildren<Text>().text = "Later";
                Place((RectTransform)later.transform, Vector2.one, new Vector2(-18, -18), new Vector2(150, 74));
                root.gameObject.SetActive(false);
            }

            public void Hide() => root.gameObject.SetActive(false);

            public void Show(PetPicture look, int spotsOfMud, string petName, bool shiny)
            {
                (picture, spots, name) = (look, spotsOfMud, petName);
                glitter.Shown = shiny;
                step = Step.Scrub;
                clock = doneAt = rubbed = soundAt = 0;
                fill.fillAmount = 0;
                touched = false;
                for (var i = 0; i < mud.Length; i++)
                {
                    left[i] = i < spots ? 1 : 0;
                    mud[i].gameObject.SetActive(i < spots);
                }

                for (var i = 0; i < foam.Count; i++)
                {
                    froth[i] = 0;
                    foam[i].Picture.gameObject.SetActive(false);
                }

                title.text = "Wash " + name;
                root.gameObject.SetActive(true);
                later.gameObject.SetActive(true);
                Tell();
                Tick(0, false);
                later.Select();
                Sfx("bubbles", 0.6f);
            }

            private void Tell()
            {
                tip.text = step == Step.Scrub ? "Rub the mud off." : step == Step.Rinse ? "Now rinse the foam away." : "Squeaky clean!";
                SetArt(tool, step == Step.Rinse ? "Shower" : "Sponge");
            }

            // The finger came down or moved.
            public void Touch(Vector2 at)
            {
                var moved = touched ? (at - finger).magnitude / unit : 0;
                finger = at;
                touched = true;
                if (step == Step.Scrub)
                    Scrub(Mathf.Min(moved, 60));
            }

            private Vector2 SpotAt(int index) => body + Vector2.Scale(Spots[index].At, size);

            private void Scrub(float moved)
            {
                for (var i = 0; i < spots; i++)
                    if (left[i] > 0 && (SpotAt(i) - finger).magnitude < (Near + Spots[i].Size * size.y / unit * 0.3f) * unit)
                        left[i] = Mathf.Max(0, left[i] - moved / Rub);
                var on = Mathf.Abs(finger.x - body.x) < size.x * 0.5f && finger.y > body.y && finger.y < body.y + size.y;
                if (!on)
                    return;
                rubbed += moved;
                if (rubbed > 46)
                {
                    rubbed = 0;
                    Lather(finger);
                }
            }

            private void Lather(Vector2 at)
            {
                if (clock > soundAt)
                {
                    soundAt = clock + 0.45f;
                    Sfx("bubbles", 0.35f);
                }

                for (var i = 0; i < foam.Count; i++)
                {
                    if (froth[i] > 0)
                        continue;
                    froth[i] = 1;
                    var turn = i * 2.4f;
                    foam[i].Picture.rectTransform.anchoredPosition = at + new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * 14 * unit;
                    foam[i] = (foam[i].Picture, (46 + i * 7 % 24) * unit);
                    foam[i].Picture.gameObject.SetActive(true);
                    return;
                }
            }

            public void Tick(float delta, bool down)
            {
                clock += delta;
                Layout();
                // A finger that only rests on a spot cleans it too, slowly.
                if (down && step == Step.Scrub)
                    Scrub(50 * delta);
                if (down && step == Step.Rinse)
                    for (var i = 0; i < foam.Count; i++)
                        if (froth[i] > 0 && (foam[i].Picture.rectTransform.anchoredPosition - finger - new Vector2(0, -30 * unit)).magnitude < NearFoam * unit)
                            froth[i] = Mathf.Max(0, froth[i] - delta * 3.2f);

                float dirt = 0, suds = 0;
                for (var i = 0; i < spots; i++)
                {
                    dirt += left[i];
                    mud[i].color = new Color(1, 1, 1, Mathf.Clamp01(left[i] * 1.6f));
                    mud[i].rectTransform.localScale = Vector3.one * Mathf.Lerp(0.55f, 1, left[i]);
                }

                for (var i = 0; i < foam.Count; i++)
                {
                    suds += froth[i];
                    var shown = froth[i] > 0;
                    if (foam[i].Picture.gameObject.activeSelf != shown)
                        foam[i].Picture.gameObject.SetActive(shown);
                    if (!shown)
                        continue;
                    foam[i].Picture.rectTransform.sizeDelta = Vector2.one * (foam[i].Size * (0.6f + 0.4f * froth[i]) * (1 + 0.04f * Mathf.Sin(clock * 3 + i)));
                    foam[i].Picture.color = new Color(1, 1, 1, Mathf.Clamp01(froth[i] * 1.5f));
                }

                if (step == Step.Scrub && dirt <= 0)
                    Rinse();
                else if (step == Step.Rinse && suds <= 0)
                    Finish();
                var share = step == Step.Scrub ? 0.6f * (1 - dirt / Mathf.Max(1, spots)) : step == Step.Rinse ? 0.6f + 0.4f * (1 - suds / rinseFrom) : 1;
                fill.fillAmount = Mathf.MoveTowards(fill.fillAmount, share, delta * 2);
                Tool(down);
                Shine();
                if (step == Step.Done && clock - doneAt > 2.1f)
                    washed();
            }

            private float rinseFrom = 1;

            private void Rinse()
            {
                step = Step.Rinse;
                // There is always something to rinse.
                for (var i = 0; i < spots && i < 5; i++)
                    Lather(SpotAt(i));
                rinseFrom = 0;
                foreach (var one in froth)
                    rinseFrom += one;
                rinseFrom = Mathf.Max(1, rinseFrom);
                touched = false;
                Sfx("star", 0.7f);
                Tell();
            }

            private void Finish()
            {
                step = Step.Done;
                doneAt = clock;
                later.gameObject.SetActive(false);
                Sfx("levelup", 0.7f);
                game.PetVoice(picture.Sprite != null && game.FindCompanion(game.petSlot)?.PetState is PetState state ? state.Species : Species.Dog);
                Tell();
            }

            // The sponge or the shower is at the finger, and shows what to do until there is one.
            private void Tool(bool down)
            {
                tool.enabled = step != Step.Done;
                var at = finger;
                if (!touched && !down)
                {
                    var swing = Mathf.Sin(clock * 3);
                    at = body + new Vector2(swing * size.x * 0.34f, size.y * (step == Step.Scrub ? 0.32f : 0.75f) + Mathf.Cos(clock * 6) * 8 * unit);
                }

                var large = (step == Step.Rinse ? 96 : 78) * unit;
                tool.rectTransform.sizeDelta = Vector2.one * large;
                // The shower is held over what it rinses.
                tool.rectTransform.anchoredPosition = at + (step == Step.Rinse ? new Vector2(8, 44) * unit : Vector2.zero);
                tool.rectTransform.localRotation = Quaternion.Euler(0, 0, step == Step.Scrub ? Mathf.Sin(clock * 9) * (down ? 10 : 4) : 0);
                var rains = step == Step.Rinse && (down || !touched);
                for (var i = 0; i < drops.Count; i++)
                {
                    var (drop, phase) = drops[i];
                    drop.enabled = rains;
                    if (!rains)
                        continue;
                    var fall = Mathf.Repeat(clock * 1.9f + phase, 1);
                    drop.rectTransform.sizeDelta = new Vector2(5, 15) * unit;
                    drop.rectTransform.anchoredPosition = at + new Vector2(-30 + i * 37 % 60, 26 - fall * 110) * unit;
                    drop.color = WithAlpha(Hex(0x8CCBFA), 1 - fall * 0.7f);
                }
            }

            private void Shine()
            {
                foreach (var (sparkle, at, delay) in sparkles)
                {
                    var age = clock - doneAt - delay;
                    var on = step == Step.Done && age > 0;
                    sparkle.enabled = on;
                    if (!on)
                        continue;
                    var beat = Mathf.Abs(Mathf.Sin(age * 3.2f));
                    sparkle.rectTransform.anchoredPosition = body + Vector2.Scale(at, size);
                    sparkle.rectTransform.sizeDelta = Vector2.one * 46 * unit * beat;
                }
            }

            private void Layout()
            {
                var width = root.rect.width;
                var height = root.rect.height;
                if (width <= 0 || height <= 0)
                    return;
                unit = Px(1) * Mathf.Clamp(height / Px(780), 0.5f, 1.12f);
                room.sprite = Scenery("WashRoom");
                tubBack.sprite = Scenery("WashTubBack");
                tubFront.sprite = Scenery("WashTubFront");
                room.enabled = room.sprite != null;
                // (a little over the edges, where a phone's screen is not for buttons)
                var cover = Mathf.Max((width + 4) / RoomWide, (height + 120) / RoomHigh);
                room.rectTransform.sizeDelta = new Vector2(RoomWide, RoomHigh) * cover;
                // A wide screen shows less of the room's height: its mat, and the tub on it, stay in sight.
                var middle = height / 2 - RoomHigh * cover / 2 + (MatAt + 4) * cover;
                var foot = Mathf.Max(middle, 40 * unit);
                room.rectTransform.anchoredPosition = new Vector2(0, foot - middle);
                var tub = 300 * unit / TubWide;
                foreach (var part in new[] { tubBack, tubFront })
                {
                    part.rectTransform.sizeDelta = new Vector2(TubWide, TubHigh) * tub;
                    part.rectTransform.anchoredPosition = new Vector2(0, foot + TubHigh * tub / 2);
                }

                body = new Vector2(0, foot + (Rim - 12) * tub);
                var most = Mathf.Min(270 * unit, height - body.y - HeaderTop - 190);
                size = picture.Fit(250 * unit, most);
                var hop = step == Step.Done ? Mathf.Abs(Mathf.Sin((clock - doneAt) * 6)) * 12 * Mathf.Clamp01(1.6f - clock + doneAt) * unit : 0;
                petRoot.anchoredPosition = body + new Vector2(0, hop);
                picture.Stand(pet, Vector2.zero, 250 * unit, most);
                var shine = (RectTransform)glitter.transform;
                shine.sizeDelta = size;
                shine.anchoredPosition = new Vector2(0, size.y / 2);
                var breath = 1 + 0.008f * Mathf.Sin(clock * 2.4f);
                pet.rectTransform.localScale = new Vector3(2 - breath, breath, 1);
                for (var i = 0; i < mud.Length; i++)
                {
                    var spot = mud[i].rectTransform;
                    spot.anchorMin = spot.anchorMax = pet.rectTransform.pivot;
                    spot.anchoredPosition = Vector2.Scale(Spots[i].At, size);
                    spot.sizeDelta = Vector2.one * (Spots[i].Size * size.y);
                }
            }
        }
    }
}
