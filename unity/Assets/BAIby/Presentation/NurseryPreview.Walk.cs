using System;
using System.Collections.Generic;
using System.Linq;
using BAIby.Application;
using BAIby.Character;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // A walk with a cat or a dog (docs/walks.md): it trots along a path by itself, and the finger steers it, to the treats, to a
    // friend, past the stones and round the puddles, or straight through them. Nothing can go wrong; whoever splashes comes home
    // muddier. Then the mud is washed off (NurseryPreview.Wash). Only after that the care itself is done: a dog's walk, a cat's
    // playtime, and the brushing of the day for the bath.
    public sealed partial class NurseryPreview
    {
        private WalkGame walkGame;

        // When each pet came home from its last whole walk, and whether it was washed (JustHad).
        private readonly Dictionary<int, (float At, bool Clean)> walked = new Dictionary<int, (float At, bool Clean)>();

        private void BuildWalk() => walkGame = new WalkGame(this, safeArea);

        // An upset cat wants no game; a dog is never too upset for its walk, which is what calms it (CareTags.Walk).
        private static bool CanWalk(PetState state) => state != null && !IsPoorly(state) &&
            (state.Species == Species.Dog || state.Species == Species.Cat && state.Care?.Mood != CareMood.Upset);

        // A pet that can't says so at once, as with every game.
        private void StartWalk()
        {
            var companion = FindCompanion(petSlot);
            if (companion?.PetState == null || household.IsResting(petSlot))
                return;
            if (CanWalk(companion.PetState))
                ShowPetPanel(PetPanel.Walk);
            if (petPanel == PetPanel.Walk)
                walkGame.Begin(companion);
            else
                CarePet(companion.PetState.Species == Species.Dog ? PetVerb.Walk : PetVerb.Wand);
        }

        // Home again. A walk that was skipped plays in the room, as it always did.
        private void EndWalk(bool whole, bool washed)
        {
            ShowPetPanel(PetPanel.Care);
            var state = FindCompanion(petSlot)?.PetState;
            if (state == null)
                return;
            var dog = state.Species == Species.Dog;
            if (whole)
                walked[petSlot] = (Time.unscaledTime, washed);
            // (short enough to be read without opening the room's words)
            var tale = washed ? $"{state.Name} is home from a lovely walk, and squeaky clean!"
                : dog ? null
                : whole ? $"{state.Name} explored the whole path and trots home, tail up."
                : $"{state.Name} had a little walk and trots home, tail up.";
            careSaid = null;
            CarePet(dog ? PetVerb.Walk : PetVerb.Wand, instead: tale, quiet: whole, more: washed);
            // The bath repeats what was said, with whatever the walk brought besides, and adds its own news.
            if (washed)
                CarePet(PetVerb.Brush, instead: careSaid ?? tale, quiet: true);
        }

        // For ten minutes after a whole walk, what it was for needs no asking: the walk, and the bath if there was one.
        private bool JustHad(PetMeter meter) => walked.TryGetValue(petSlot, out var last) && Time.unscaledTime - last.At < 600 &&
            (meter == PetMeter.Exercise || meter == PetMeter.Cleanliness && last.Clean);

        // The phone's Back key: a walk that is over counts, and so does a bath that is; one that isn't never happened.
        private void LeaveWalk()
        {
            if (walkGame.IsOver)
                EndWalk(true, walkGame.IsWashed);
            else
                ShowPetPanel(PetPanel.Care);
        }

        private void UpdateWalk()
        {
            if (walkGame != null && walkGame.Root.activeInHierarchy)
                walkGame.Tick(Mathf.Min(Time.unscaledDeltaTime, 0.05f));
        }

        // What a walk brings home as play stars, like a round in the arcade.
        private int WalkStars(int score)
        {
            try
            {
                return household.PlayStars(WalkPlan.StarsFor(score));
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                return 0;
            }
        }

        // The glitter of a shiny pet, round its picture on a screen of its own.
        private static Glitter GlitterRound(string objectName, Transform parent) =>
            Surface(Box(objectName, parent, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero), Color.clear).gameObject.AddComponent<Glitter>();

        private sealed class WalkGame
        {
            // The path's picture (tools/trips/walk.py), in units of which a phone is 390 wide: how long it is before it starts again
            // and how high, and between which heights of it a pet walks.
            private const float Round = 780, High = 560, FarFeet = 334, NearFeet = 104;
            // What is far away starts behind the trees, and passes slower.
            private const float HillsFrom = 322, HillsHigh = 340, HillsPace = 0.16f;
            // How large a pet is on the path, of its size in its own room, and one that hops because it has no walk of its own.
            private const float Walks = 0.62f, Hops = 0.85f;
            private const float Slow = 150, Fast = 205;
            private const float PetAt = -84, PetBack = -150, PetFront = 92;

            private readonly NurseryPreview game;
            private readonly RectTransform root;
            private readonly RectTransform walk;
            private readonly Image hills, path;
            private readonly PictureShape hillsShape, pathShape;
            private readonly RectTransform stage;
            private readonly RectTransform petRoot;
            private readonly Image pet, petShadow, hat;
            private readonly Glitter glitter;
            private readonly RectTransform mudRoot;
            private readonly Image[] mud = new Image[WalkPlan.MostMud];
            private readonly RoadShape leash;
            private readonly List<Thing> things = new List<Thing>();
            private readonly List<Thing> order = new List<Thing>();
            private readonly List<Speck> specks = new List<Speck>();
            private readonly PriceTag score;
            private readonly Image progress;
            private readonly RectTransform marker;
            private readonly RectTransform trackLine;
            private readonly Button skip;
            private readonly GameObject hint;
            private readonly RectTransform hintFinger;
            private readonly GameObject card;
            private readonly Text cardTitle;
            private readonly PriceTag cardTreats, cardFriends, cardSplashes, cardStars;
            private readonly Button wash;
            private readonly WashScreen bath;
            private readonly DragPad pad;
            private readonly System.Random random = Dice.New();

            private HouseholdCompanion companion;
            private PetState state;
            private TripPictures.Walker walker;
            private PetPicture portrait;
            private PetHat wears;
            private bool crowned;
            private WalkPlan plan;
            private int next;
            private float unit = 1, width, height;
            private float gone, pace, gait, clock, waited;
            private float across, acrossTo, acrossSpeed, along, alongTo, alongSpeed;
            private float slowed, stopped, steeredAt;
            private bool steered, over;
            private int treats, friends, splashes, points;

            // Something on the path, used again for the next one once it is behind.
            private sealed class Thing
            {
                public RectTransform Root;
                public Image Picture;
                public Image Shadow;
                public WalkSpot Spot;
                public bool Taken;
                public float TakenAt;
                public float Foot;
            }

            // A drop, a heart or a sparkle that flies up and falls.
            private sealed class Speck
            {
                public Image Picture;
                public Vector2 At, Speed;
                public float Age = 9, Life = 1, Fall, Size;
            }

            public GameObject Root => root.gameObject;
            public bool IsOver => over;
            public bool IsWashed => bath.IsShown && bath.IsDone;

            public WalkGame(NurseryPreview game, Transform parent)
            {
                this.game = game;
                root = Box("Walk Screen", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                // It takes every touch on the screen, so nothing behind it does.
                Surface(Box("Walk Ground", root, Vector2.zero, Vector2.one, new Vector2(-800, -800), new Vector2(800, 800)), Hex(0x7CC46B)).raycastTarget = true;
                pad = root.gameObject.AddComponent<DragPad>();
                pad.Moved = Touch;

                walk = Box("Walk", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                hills = Surface(Box("Walk Hills", walk, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), Color.white);
                hillsShape = hills.gameObject.AddComponent<PictureShape>();
                path = Surface(Box("Walk Path", walk, Vector2.zero, Vector2.right, Vector2.zero, Vector2.zero), Color.white);
                pathShape = path.gameObject.AddComponent<PictureShape>();
                var middle = new Vector2(0.5f, 0);
                var line = Surface(Box("Walk Leash", walk, middle, middle, new Vector2(-400, 0), new Vector2(400, 800)), RedDeep);
                leash = line.gameObject.AddComponent<RoadShape>();
                stage = Box("Walk Stage", walk, middle, middle, Vector2.zero, Vector2.zero);
                for (var i = 0; i < 14; i++)
                    things.Add(NewThing(i));

                petRoot = Box("Walk Pet", stage, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
                petShadow = Oval("Walk Pet Shadow", petRoot, 0.18f);
                pet = Surface(Box("Walk Pet Picture", petRoot, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero), Color.white);
                // Mud only sticks to the pet.
                pet.gameObject.AddComponent<Mask>();
                mudRoot = Box("Walk Mud", pet.transform, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
                for (var i = 0; i < mud.Length; i++)
                    mud[i] = ArtAt("Walk Mud " + i, mudRoot, "Mud", Vector2.zero, MudAt[i], MudSize[i]);
                hat = ArtAt("Walk Hat", petRoot, "Crown", Vector2.zero, Vector2.zero, 40);
                glitter = GlitterRound("Walk Glitter", petRoot);
                for (var i = 0; i < 28; i++)
                    specks.Add(new Speck { Picture = ArtAt("Walk Speck " + i, stage, "Heart", Vector2.zero, Vector2.zero, 30) });

                var head = Box("Walk Head", walk, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-StackWidth / 2, -HeaderTop - HeaderRow), new Vector2(StackWidth / 2, -HeaderTop));
                score = new PriceTag("Walk Score", head, new Vector2(0, 0.5f), Vector2.zero);
                var track = Box("Walk Track", head, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(170, -13), new Vector2(-196, 13));
                trackLine = track;
                progress = Bar("Walk Progress", track, Fern);
                marker = ArtAt("Walk Marker", track, "Paw", new Vector2(0, 0.5f), Vector2.zero, 52).rectTransform;
                ArtAt("Walk Home", track, "House", new Vector2(1, 0.5f), new Vector2(6, 2), 54);
                skip = ActionButton("Walk skip", head, 0, 0, 0, 0, Skip, Paper, Ink);
                skip.GetComponentInChildren<Text>().text = "Skip";
                Place((RectTransform)skip.transform, new Vector2(1, 0.5f), Vector2.zero, new Vector2(140, 76));

                var tip = Box("Walk Hint", walk, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-230, -HeaderTop - HeaderRow - 116), new Vector2(230, -HeaderTop - HeaderRow - 44));
                var tipGround = Surface(tip, Paper);
                SoftShapes.Pill(tipGround);
                Edge(tipGround, 2.5f);
                Label("Walk Hint Words", tip, "Slide to steer!", 34, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                hint = tip.gameObject;
                hintFinger = ArtAt("Walk Finger", walk, "Finger", middle, Vector2.zero, 104).rectTransform;

                var box = Box("Walk Card", walk, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-300, -210), new Vector2(300, 220));
                var paper = Surface(box, Paper);
                paper.raycastTarget = true;
                SoftShapes.Radius(paper, Px(26));
                Edge(paper, 3);
                card = box.gameObject;
                cardTitle = Label("Walk Result", box, "What a walk!", 56, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                PlaceFromTop(cardTitle.rectTransform, 0, 1, 26, 104, 24, 24);
                var row = Box("Walk Counts", box, new Vector2(0, 1), Vector2.one, new Vector2(40, -184), new Vector2(-40, -120));
                cardTreats = new PriceTag("Walk Treats", Slot(row, 0), new Vector2(0.5f, 0.5f), Vector2.zero);
                cardFriends = new PriceTag("Walk Friends", Slot(row, 1), new Vector2(0.5f, 0.5f), Vector2.zero);
                cardSplashes = new PriceTag("Walk Splashes", Slot(row, 2), new Vector2(0.5f, 0.5f), Vector2.zero);
                cardStars = new PriceTag("Walk Stars", Slot(row, 3), new Vector2(0.5f, 0.5f), Vector2.zero);
                wash = ActionButton("Walk wash", box, 0, 1, 0, 0, ToTheBath, Fern, Ink);
                wash.GetComponentInChildren<Text>().fontSize = 40;
                PlaceFromTop((RectTransform)wash.transform, 0, 1, 214, 322, 44, 44);
                var later = ActionButton("Walk later", box, 0, 1, 0, 0, () => game.EndWalk(true, false), Color.clear, Secondary);
                later.GetComponentInChildren<Text>().text = "Later";
                SetRole(later.GetComponentInChildren<Text>(), TextRole.Strong);
                PlaceFromTop((RectTransform)later.transform, 0.25f, 0.75f, 336, 410);

                bath = new WashScreen(game, root, () => game.EndWalk(true, true), () => game.EndWalk(true, false));
                root.gameObject.SetActive(false);
            }

            private static readonly Color RedDeep = Hex(0xFF7F8E);

            // Who can be met on a dry path: the friends from the trips, but the fish.
            private static readonly List<TripStop> Friends = PetTrips.Stops.Where(stop => PetIds.SpeciesOf(stop.FriendBreed) != Species.Fish).ToList();

            // Where mud sticks on a pet that walks, from its feet in units of its own room, the paws first.
            private static readonly Vector2[] MudAt =
            {
                new Vector2(-34, 12), new Vector2(36, 12), new Vector2(4, 44), new Vector2(-30, 52), new Vector2(34, 50), new Vector2(-8, 66), new Vector2(54, 82)
            };
            private static readonly float[] MudSize = { 34, 34, 38, 30, 32, 28, 26 };

            private static Transform Slot(RectTransform row, int index) =>
                Box("Slot " + index, row, new Vector2(index / 4f, 0), new Vector2((index + 1) / 4f, 1), Vector2.zero, Vector2.zero);

            private static Image Oval(string objectName, Transform parent, float alpha)
            {
                var image = Surface(Box(objectName, parent, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero), WithAlpha(Ink, alpha));
                SoftShapes.Disc(image);
                image.preserveAspect = false;
                return image;
            }

            private Thing NewThing(int index)
            {
                var box = Box("Walk Thing " + index, stage, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
                var thing = new Thing { Root = box, Shadow = Oval("Shadow", box, 0.14f) };
                thing.Picture = Surface(Box("Picture", box, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero), Color.white);
                thing.Taken = true;
                box.gameObject.SetActive(false);
                return thing;
            }

            public void Begin(HouseholdCompanion who)
            {
                companion = who;
                state = who.PetState;
                var look = game.ShownPet(state.Appearance);
                walker = game.TripArtist.Walking(look, state.Stage, false);
                portrait = game.PictureOf(game.PetPortrait(state));
                wears = look.Hat;
                crowned = game.WearsCrown(who.Slot);
                glitter.Shown = state.Appearance.IsShiny;
                SetArt(hat, PetHats.ArtOf(wears));
                plan = WalkPlan.Make(random);
                next = 0;
                gone = pace = gait = clock = waited = slowed = stopped = 0;
                across = acrossTo = 0.5f;
                along = -360;
                alongTo = PetAt;
                acrossSpeed = alongSpeed = 0;
                steered = over = false;
                steeredAt = 0;
                treats = friends = splashes = points = 0;
                foreach (var thing in things)
                {
                    thing.Taken = true;
                    thing.Root.gameObject.SetActive(false);
                }

                foreach (var speck in specks)
                    speck.Age = 9;
                card.SetActive(false);
                skip.gameObject.SetActive(true);
                walk.gameObject.SetActive(true);
                bath.Hide();
                root.SetAsLastSibling();
                Count();
                // It comes from past the edge, also of a wide screen.
                if (Measure())
                    along = Mathf.Min(along, -width / 2 / unit - 110);
                Tick(0);
                skip.Select();
                Sfx("present", 0.5f);
            }

            private string TreatArt => state.Species == Species.Dog ? "Bone" : "FishBiscuit";

            private void Count() => score.Show(TreatArt, points.ToString(), Paper);

            private void Skip() => game.EndWalk(false, false);

            // The finger is where the pet should go, as far as the path goes.
            private void Touch(Vector2 at)
            {
                if (bath.IsShown)
                {
                    bath.Touch(at);
                    return;
                }

                if (over)
                    return;
                steered = true;
                acrossTo = Mathf.Clamp01((FarFeet - at.y / unit) / (FarFeet - NearFeet));
                alongTo = Mathf.Clamp(at.x / unit, PetBack, PetFront);
            }

            public void Tick(float delta)
            {
                if (bath.IsShown)
                {
                    bath.Tick(delta, pad.IsDown);
                    return;
                }

                if (!Measure())
                    return;
                clock += delta;
                var steps = walker.Look();
                // The pet's drawings are on their way; one without any hops along as its portrait.
                waited += steps == null ? delta : 0;
                if (steps != null || waited > 3)
                    Go(delta);
                Ground();
                Stand(steps);
                Things(delta);
                Specks(delta);
                Sort();
                Head();
            }

            private bool Measure()
            {
                width = root.rect.width;
                height = root.rect.height;
                if (width <= 0 || height <= 0)
                    return false;
                unit = Px(1) * Mathf.Clamp(height / Px(780), 0.5f, 1.12f);
                return true;
            }

            private void Go(float delta)
            {
                slowed = Mathf.MoveTowards(slowed, 0, delta * 1.3f);
                stopped = Mathf.Max(0, stopped - delta);
                var want = over ? 0 : stopped > 0 ? 0 : Mathf.Lerp(Slow, Fast, gone / (float)WalkPlan.Length) * (1 - 0.5f * slowed);
                pace = Mathf.MoveTowards(pace, want, delta * 900);
                gone += pace * delta;
                // (it runs on a little when it is home)
                gait += delta * Mathf.Max(0.25f, pace / Slow);
                if (!pad.IsDown && !over)
                    alongTo = Mathf.MoveTowards(alongTo, PetAt, delta * 80);
                across = Mathf.SmoothDamp(across, acrossTo, ref acrossSpeed, 0.11f, 2.4f, Mathf.Max(0.0001f, delta));
                along = Mathf.SmoothDamp(along, alongTo, ref alongSpeed, 0.22f, 520, Mathf.Max(0.0001f, delta));
                if (!over && gone >= WalkPlan.Length)
                    Arrive();
            }

            private float FootOf(double where) => Mathf.Lerp(FarFeet, NearFeet, (float)where) * unit;
            private static float DepthOf(double where) => Mathf.Lerp(0.86f, 1.08f, (float)where);

            private void Ground()
            {
                hills.sprite = Scenery("FarBall", true);
                path.sprite = Scenery("WalkPath", true);
                var wide = width + 1600;
                hills.rectTransform.offsetMin = new Vector2(-800, HillsFrom * unit);
                hills.rectTransform.offsetMax = new Vector2(800, 800);
                var up = (height + 800 - HillsFrom * unit) / (HillsHigh * unit);
                var part = wide / (Round * unit);
                hillsShape.Slide(0, new Rect(0.25f + Mathf.Repeat(gone * HillsPace / Round, 1) - part / 2, 0, part, up));
                path.rectTransform.offsetMin = new Vector2(-800, 0);
                path.rectTransform.offsetMax = new Vector2(800, High * unit);
                pathShape.Slide(0, new Rect(0.25f + Mathf.Repeat(gone / Round, 1) - part / 2, 0, part, 1));
            }

            private void Stand(IReadOnlyList<Sprite> steps)
            {
                var foot = new Vector2(along * unit, FootOf(across));
                petRoot.anchoredPosition = foot;
                var depth = DepthOf(across) * unit;
                float up = 0, turn = Mathf.Clamp(acrossSpeed * -5, -9, 9);
                var bumped = stopped > 0 ? Mathf.Sin(Mathf.Clamp01(stopped / 0.45f) * Mathf.PI) * 12 : 0;
                float dot;
                var hatted = false;
                var rect = pet.rectTransform;
                if (steps != null && steps.Count > 0)
                {
                    var hops = walker.Way != RoadPet.Going.Walks;
                    dot = depth * (hops ? Hops : Walks);
                    var index = Mathf.FloorToInt(gait / walker.Round * steps.Count) % steps.Count;
                    var step = steps[index];
                    if (hops)
                        up = Hop();
                    pet.sprite = step;
                    rect.pivot = new Vector2(step.pivot.x / step.rect.width, step.pivot.y / step.rect.height);
                    rect.sizeDelta = step.rect.size * (dot / step.pixelsPerUnit);
                    if (hops)
                    {
                        // Its portrait, cut to the pet; a dog's is turned round to look ahead (PostcardPet.Portrait).
                        hatted = HatOn(rect.sizeDelta, state.Species == Species.Dog, (up + bumped) * depth, turn);
                    }
                    else if ((crowned || wears != PetHat.None) && walker.Head(index) is Vector2 top && portrait.Sprite != null && portrait.Box.height > 0)
                    {
                        // As wide on this drawing as on its portrait.
                        var size = walker.Seat / (portrait.Sprite.rect.height * portrait.Box.height) * portrait.Sprite.rect.width * PetHats.WidthOf(wears) * dot;
                        hatted = true;
                        hat.rectTransform.sizeDelta = Vector2.one * size;
                        TiltHat(top * dot + new Vector2(0, size * PetHats.RiseOf(wears)), (up + bumped) * depth, turn);
                    }
                }
                else
                {
                    dot = depth * Walks;
                    up = Hop();
                    portrait.Stand(pet, Vector2.zero, 150 * depth * Walks, 150 * depth * Walks);
                    hatted = HatOn(portrait.Fit(150 * depth * Walks, 150 * depth * Walks), false, (up + bumped) * depth, turn);
                }

                hat.enabled = hatted;
                pet.enabled = pet.sprite != null;
                rect.anchoredPosition = new Vector2(0, (up + bumped) * depth);
                rect.localRotation = Quaternion.Euler(0, 0, turn);
                petShadow.rectTransform.sizeDelta = new Vector2(150, 18) * dot;
                petShadow.rectTransform.anchoredPosition = new Vector2(0, 2 * dot);
                var shine = (RectTransform)glitter.transform;
                shine.sizeDelta = new Vector2(170, 130) * dot;
                shine.anchoredPosition = new Vector2(0, (up + bumped) * depth + 65 * dot);

                // The paws get dusty on the way; the rest comes from the puddles.
                mudRoot.anchorMin = mudRoot.anchorMax = rect.pivot;
                mudRoot.localScale = Vector3.one * dot;
                var dirt = Dirt;
                for (var i = 0; i < mud.Length; i++)
                    if (mud[i].gameObject.activeSelf != i < dirt)
                        mud[i].gameObject.SetActive(i < dirt);

                // The leash, from its collar to the hand of whoever walks along, out of sight.
                var neck = foot + new Vector2(30 * dot, (up + bumped) * depth + 72 * dot);
                var hand = new Vector2(-width / 2 - 30, foot.y + 190 * unit);
                var slack = Mathf.Lerp(hand.y, neck.y, 0.55f) - (34 + 8 * Mathf.Sin(clock * 5)) * unit;
                leash.Set(new[] { ToLeash(hand), ToLeash(new Vector2(Mathf.Lerp(hand.x, neck.x, 0.55f), slack)), ToLeash(neck) }, 10, 3, Ink, RedDeep);
            }

            // A hat or a crown on a pet that goes along as its portrait, which is this large. False when it wears none.
            private bool HatOn(Vector2 fit, bool turned, float lift, float turn)
            {
                game.HeadOn(hat, portrait, wears, crowned, Vector2.zero, fit);
                if (!hat.enabled)
                    return false;
                var at = hat.rectTransform.anchoredPosition;
                TiltHat(turned ? new Vector2(-at.x, at.y) : at, lift, turn);
                return true;
            }

            // What is on its head leans about its feet as the pet does.
            private void TiltHat(Vector2 at, float lift, float turn)
            {
                var lean = Quaternion.Euler(0, 0, turn);
                hat.rectTransform.anchoredPosition = (Vector2)(lean * at) + new Vector2(0, lift);
                hat.rectTransform.localRotation = lean;
            }

            private int Dirt => Mathf.Min(WalkPlan.MostMud, Mathf.Min(WalkPlan.LeastMud, (int)(gone / WalkPlan.Length * 3.2)) + splashes);

            // The leash's points are measured from the middle of its rect.
            private static Vector2 ToLeash(Vector2 at) => at - new Vector2(0, 400);

            private float Hop()
            {
                var hop = Mathf.Repeat(gait / 0.62f, 1);
                return 4 * hop * (1 - hop) * 15;
            }

            private void Things(float delta)
            {
                var edge = width / 2 / unit + 90;
                while (next < plan.Spots.Count && plan.Spots[next].At - gone < edge)
                    Put(plan.Spots[next++]);
                foreach (var thing in things)
                {
                    if (!thing.Root.gameObject.activeSelf)
                        continue;
                    var at = (float)(thing.Spot.At - gone);
                    if (at < -edge || thing.Taken && clock - thing.TakenAt > 0.35f && thing.Spot.Thing != WalkThing.Puddle && thing.Spot.Thing != WalkThing.Rock && thing.Spot.Thing != WalkThing.Friend)
                    {
                        thing.Root.gameObject.SetActive(false);
                        continue;
                    }

                    var depth = DepthOf(thing.Spot.Across) * unit;
                    thing.Foot = FootOf(thing.Spot.Across);
                    thing.Root.anchoredPosition = new Vector2(at * unit, thing.Foot);
                    Draw(thing, depth);
                    if (!thing.Taken && !over && Meets(thing, at))
                        Meet(thing);
                }
            }

            private void Put(WalkSpot spot)
            {
                // (a wide screen shows more of the path at once, and needs more of them)
                var thing = things.Find(one => !one.Root.gameObject.activeSelf);
                if (thing == null)
                    things.Add(thing = NewThing(things.Count));
                thing.Spot = spot;
                thing.Taken = false;
                thing.Picture.rectTransform.localScale = Vector3.one;
                thing.Picture.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                thing.Picture.color = Color.white;
                thing.Picture.preserveAspect = true;
                if (spot.Thing == WalkThing.Friend)
                {
                    var friend = game.FriendPicture(Friends[random.Next(Friends.Count)]);
                    thing.Picture.preserveAspect = false;
                    thing.Picture.sprite = friend.Sprite;
                    friend.Stand(thing.Picture, Vector2.zero, 110 * unit, 92 * unit);
                    // It looks at who is coming.
                    thing.Picture.rectTransform.localScale = new Vector3(friend.LooksRight ? -1 : 1, 1, 1);
                }
                else
                {
                    SetArt(thing.Picture, spot.Thing == WalkThing.Treat ? TreatArt : spot.Thing.ToString());
                }

                thing.Root.gameObject.SetActive(true);
            }

            private void Draw(Thing thing, float depth)
            {
                var rect = thing.Picture.rectTransform;
                var since = thing.Taken ? clock - thing.TakenAt : 0;
                switch (thing.Spot.Thing)
                {
                    case WalkThing.Treat:
                    case WalkThing.Star:
                        var large = thing.Spot.Thing == WalkThing.Star ? 62 : 46;
                        var bob = Mathf.Sin(clock * 4 + (float)thing.Spot.At * 0.02f) * 4;
                        rect.sizeDelta = Vector2.one * large * depth;
                        rect.anchoredPosition = new Vector2(0, (large * 0.5f + 8 + bob + since * 190) * depth);
                        rect.localScale = Vector3.one * (1 + since * 1.4f);
                        thing.Picture.color = new Color(1, 1, 1, 1 - Mathf.Clamp01(since / 0.35f));
                        Under(thing, thing.Taken ? 0 : large * 0.62f, depth);
                        break;
                    case WalkThing.Puddle:
                        rect.sizeDelta = Vector2.one * 118 * depth;
                        rect.anchoredPosition = Vector2.zero;
                        rect.localScale = new Vector3(1 + 0.12f * Mathf.Clamp01(1 - since * 3) * (thing.Taken ? 1 : 0), 1, 1);
                        Under(thing, 0, depth);
                        break;
                    case WalkThing.Rock:
                        rect.sizeDelta = Vector2.one * 74 * depth;
                        rect.anchoredPosition = new Vector2(thing.Taken && since < 0.3f ? Mathf.Sin(since * 50) * 3 * depth : 0, 26 * depth);
                        Under(thing, 76, depth);
                        break;
                    default:
                        rect.anchoredPosition = new Vector2(0, thing.Taken ? Mathf.Abs(Mathf.Sin(since * 9)) * 14 * Mathf.Clamp01(1.6f - since) * depth : 0);
                        Under(thing, 84, depth);
                        break;
                }
            }

            private static void Under(Thing thing, float wide, float depth)
            {
                thing.Shadow.enabled = wide > 0;
                thing.Shadow.rectTransform.sizeDelta = new Vector2(wide, wide * 0.16f) * depth;
            }

            // Whether the pet is there: how near it is along and across the path.
            private bool Meets(Thing thing, float at)
            {
                var (wide, deep) = thing.Spot.Thing == WalkThing.Puddle ? (46f, 0.13f) : thing.Spot.Thing == WalkThing.Rock ? (50f, 0.12f)
                    : thing.Spot.Thing == WalkThing.Friend ? (74f, 0.3f) : (46f, 0.16f);
                // (its nose is in front of its feet)
                return Mathf.Abs(at - along - 10) < wide && Mathf.Abs((float)thing.Spot.Across - across) < deep;
            }

            private void Meet(Thing thing)
            {
                thing.Taken = true;
                thing.TakenAt = clock;
                points += WalkPlan.Worth(thing.Spot.Thing);
                var at = thing.Root.anchoredPosition;
                switch (thing.Spot.Thing)
                {
                    case WalkThing.Treat:
                        treats++;
                        Sfx("pop", 0.6f);
                        break;
                    case WalkThing.Star:
                        treats++;
                        Sfx("star", 0.8f);
                        Burst("Twinkle", at + new Vector2(0, 40 * unit), 7, 210, 40, 30);
                        break;
                    case WalkThing.Friend:
                        friends++;
                        slowed = 0.9f;
                        game.PetVoice(state.Species);
                        Burst("Heart", at + new Vector2(0, 70 * unit), 7, 170, 60, 34);
                        break;
                    case WalkThing.Puddle:
                        splashes++;
                        slowed = 1;
                        Sfx("bubbles", 0.7f);
                        Burst("Mud", at + new Vector2(0, 8 * unit), 10, 260, 560, 18);
                        break;
                    default:
                        stopped = 0.45f;
                        Sfx("tap", 0.9f);
                        Burst("Star", petRoot.anchoredPosition + new Vector2(40, 80) * unit, 3, 150, 260, 24);
                        break;
                }

                Count();
            }

            private void Burst(string art, Vector2 at, int count, float speed, float fall, float size)
            {
                foreach (var speck in specks)
                {
                    if (speck.Age < speck.Life)
                        continue;
                    var turn = Mathf.PI * (0.12f + 0.76f * (float)random.NextDouble());
                    speck.At = at;
                    speck.Speed = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * (speed * (0.6f + 0.6f * (float)random.NextDouble()) * unit);
                    speck.Fall = fall * unit;
                    speck.Age = 0;
                    speck.Life = 0.7f + 0.3f * (float)random.NextDouble();
                    speck.Size = size * unit * (0.7f + 0.5f * (float)random.NextDouble());
                    SetArt(speck.Picture, art);
                    if (--count <= 0)
                        return;
                }
            }

            private void Specks(float delta)
            {
                foreach (var speck in specks)
                {
                    speck.Age += delta;
                    var flies = speck.Age < speck.Life;
                    if (speck.Picture.gameObject.activeSelf != flies)
                        speck.Picture.gameObject.SetActive(flies);
                    if (!flies)
                        continue;
                    speck.Speed.y -= speck.Fall * delta;
                    speck.At += speck.Speed * delta;
                    speck.Picture.rectTransform.anchoredPosition = speck.At;
                    speck.Picture.rectTransform.sizeDelta = Vector2.one * speck.Size;
                    speck.Picture.color = new Color(1, 1, 1, Mathf.Clamp01((speck.Life - speck.Age) * 4));
                }
            }

            // What is nearer stands in front.
            private void Sort()
            {
                order.Clear();
                foreach (var thing in things)
                    if (thing.Root.gameObject.activeSelf)
                        order.Add(thing);
                // Puddles lie flat under everything.
                order.Sort((a, b) => Level(b).CompareTo(Level(a)));
                var place = 0;
                var mine = FootOf(across);
                var placed = false;
                foreach (var thing in order)
                {
                    if (!placed && Level(thing) < mine)
                    {
                        petRoot.SetSiblingIndex(place++);
                        placed = true;
                    }

                    thing.Root.SetSiblingIndex(place++);
                }

                if (!placed)
                    petRoot.SetSiblingIndex(place);
            }

            private static float Level(Thing thing) => thing.Spot.Thing == WalkThing.Puddle ? 9000 + thing.Foot : thing.Foot;

            private void Head()
            {
                var share = Mathf.Clamp01(gone / (float)WalkPlan.Length);
                var room = trackLine.rect.width - 10;
                progress.fillAmount = share;
                marker.anchoredPosition = new Vector2(5 + room * share * 0.9f, 3);
                steeredAt += steered ? Time.unscaledDeltaTime : 0;
                var teaches = !over && steeredAt < 0.5f && clock > 0.6f;
                hint.SetActive(teaches);
                hintFinger.gameObject.SetActive(teaches && !steered);
                hintFinger.anchoredPosition = new Vector2(70 * unit, FootOf(0.5f + 0.42f * Mathf.Sin(clock * 2.4f)) - 20 * unit);
            }

            private void Arrive()
            {
                over = true;
                skip.gameObject.SetActive(false);
                alongTo = -20;
                acrossTo = 0.55f;
                var stars = game.WalkStars(points);
                cardTreats.Show(TreatArt, treats.ToString(), Cream);
                cardFriends.Show("Paw", friends.ToString(), Cream);
                cardSplashes.Show("Mud", splashes.ToString(), Cream);
                cardStars.Show("Star", "+" + stars, Butter);
                wash.GetComponentInChildren<Text>().text = "Wash " + companion.Name;
                FitText(wash.GetComponentInChildren<Text>(), 26, 40);
                card.SetActive(true);
                wash.Select();
                Burst("Star", new Vector2(0, FootOf(0.2f)), 12, 320, 260, 34);
                Sfx("levelup", 0.7f);
            }

            private void ToTheBath()
            {
                walk.gameObject.SetActive(false);
                portrait = game.PictureOf(game.PetPortrait(state));
                bath.Show(portrait, WalkPlan.MudAfter(splashes), companion.Name, state.Appearance.IsShiny);
            }
        }
    }
}
