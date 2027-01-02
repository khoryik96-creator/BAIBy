using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using BAIby.Simulation.Pets;
using Unity.Collections;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace BAIby.Character
{
    // Paints the pictures of pet trips (docs/pet-trips.md) while the game runs: the postcards, each with the household's own
    // pet on it as it was that day, the places, and a pet on its way with its backpack on. Look at a picture in every frame it
    // should show: it is painted when nothing before it waits, a little in each frame, and it is kept while somebody looks.
    // What nobody looks at any more is not painted, and goes when newer pictures need the room.
    public sealed class TripPictures
    {
        // How long a picture waits for the pet's own drawings (seconds) before its portrait stands in for them.
        private const float Patience = 5;
        // How much painting goes into one frame, in milliseconds.
        private const double Share = 8;

        // Something that is painted when it is looked at.
        public abstract class Item
        {
            private readonly TripPictures owner;
            // When somebody last looked, as a frame's number, and since when without a break.
            private int looked = -10;

            private protected Item(TripPictures owner) => this.owner = owner;

            private protected TripPictures Owner => owner;
            internal float Since { get; private set; }
            internal int LastLook => looked;
            internal bool IsLookedAt => looked >= Time.frameCount - 2;
            // It could not be painted, and is not tried again.
            internal bool Failed { get; set; }

            private protected void Ask()
            {
                if (!IsLookedAt)
                    Since = Time.unscaledTime;
                looked = Time.frameCount;
                if (!IsPainted && !Failed)
                    owner.Wake();
            }

            internal abstract bool IsPainted { get; }
            // Items of a kind share a room for so many; what is painted first has the lowest rank.
            internal abstract int Rank { get; }
            internal abstract int Room { get; }
            // Whether it can be painted now: false while the pet's own drawings are on their way.
            internal abstract bool IsReady();
            internal abstract IEnumerator Paint();
            internal abstract void Drop();
        }

        // A postcard, or a place on an ordinary day.
        public sealed class Page : Item
        {
            private readonly TripPlace place;
            // Null for a place without a pet.
            private readonly TripCard? card;
            private readonly PetAppearance pet;
            private readonly PetStage stage;
            private readonly bool small;
            private Sprite sprite;
            private PostcardPlan plan;
            private MotionDrawings.Drawing drawing;

            internal Page(TripPictures owner, TripPlace place, TripCard? card, PetAppearance pet, PetStage stage, bool small)
                : base(owner)
            {
                this.place = place;
                this.card = card;
                this.pet = pet;
                this.stage = stage;
                this.small = small;
            }

            // The picture, or null while it is being painted.
            public Sprite Look()
            {
                Ask();
                return sprite;
            }

            internal override bool IsPainted => sprite != null;
            internal override int Rank => small ? 2 : 1;
            // A big one takes 4 MB, a small one a quarter of one.
            internal override int Room => small ? 60 : 3;

            internal override bool IsReady()
            {
                drawing = null;
                if (card == null)
                {
                    plan = Owner.Plans.Usual(place);
                    return true;
                }

                var pose = pet.Species == Species.Dog ? PostcardPose.Dog
                    : pet.Species == Species.Cat ? PostcardPose.Cat : PostcardPose.Still;
                plan = Owner.Plans.Of(place, card.Value, pose);
                if (plan.Frame < 0)
                    return true;
                var ready = Owner.drawings.TryGet(PetVisuals.MotionOf(pet, Owner.catalog, stage), plan.FrameFor(pet.Breed), Owner.pets.Motion,
                    !small, Owner.Plans.FramesFor(pet.Breed, pose), out drawing);
                if (!ready && Time.unscaledTime - Since < Patience)
                    return false;
                if (drawing == null)
                    plan = Owner.Plans.Of(place, card.Value, PostcardPose.Still);
                return true;
            }

            internal override IEnumerator Paint()
            {
                PostcardPet on = null;
                if (card != null)
                {
                    on = drawing != null ? PostcardPet.InMotion(drawing.Picture, drawing.FootX, drawing.FootY, drawing.Detail)
                        : Owner.PortraitOf(pet, stage, plan.Asleep, plan.Crowned);
                    yield return null;
                }

                if (Owner.things == null || Owner.thingsOf != place)
                {
                    Owner.things = new PictureSheet(TripArt.Read("BAIby/Trips/" + place + "Things"), Owner.Plans.Things(place));
                    Owner.thingsOf = place;
                    yield return null;
                }

                if (!small || !Owner.smallScenes.TryGetValue(plan.Scene, out var behind))
                {
                    if (Owner.sceneName != plan.Scene)
                    {
                        Owner.scene = TripArt.Read("BAIby/Trips/" + plan.Scene);
                        Owner.sceneName = plan.Scene;
                        yield return null;
                    }

                    behind = Owner.scene;
                    if (small)
                    {
                        Owner.smallScenes[plan.Scene] = behind = behind.Shrunk(PostcardPainting.Shrink);
                        yield return null;
                    }
                }

                var painting = new PostcardPainting(plan, behind, Owner.things, on, small);
                while (painting.Step())
                    yield return null;
                sprite = Upload(painting.Picture, plan.Scene + (card == null ? string.Empty : " " + card), new Vector2(.5f, .5f), 100);
            }

            internal override void Drop()
            {
                Release(sprite);
                sprite = null;
            }

            public override string ToString() => (small ? "a small picture of " : "a picture of ") + place + (card == null ? "" : ", " + card);
        }

        // A pet on its way.
        public sealed class Walker : Item
        {
            // The drawings of a dog's walk and every fourth of a cat's, and how long one round of them takes (seconds).
            private static readonly int[] DogWalk = { 0, 1, 2, 3 }, CatWalks = { 0, 4, 8, 12, 16, 20, 24, 28 };
            private const float DogRound = .8f, CatRound = 1;

            private readonly PetAppearance pet;
            private readonly PetStage stage;
            private readonly bool packed;
            private readonly List<RoadPet.Step> walk = new List<RoadPet.Step>();
            private Sprite[] steps;

            internal Walker(TripPictures owner, PetAppearance pet, PetStage stage, bool packed)
                : base(owner)
            {
                this.pet = pet;
                this.stage = stage;
                this.packed = packed;
            }

            // How tall it sits, in the units of its steps.
            public float Seat => HousePlan.SeatOf(pet.Breed, pet.Species, stage);

            // Where the top of its head is in a step, from its feet and in the same units, for what it has on; null where that isn't
            // known.
            public Vector2? Head(int step)
            {
                var entry = Way == RoadPet.Going.Walks ? PetVisuals.MotionOf(pet, Owner.catalog, stage) : null;
                return CrownSpots.Of(entry, (pet.Species == Species.Dog ? DogWalk : CatWalks)[step]) * CatWalk.PixelsPerUnit;
            }

            // The pictures of its steps, to the right, or null while they are being painted. Each is pivoted where it stands,
            // and a unit of theirs is a pixel of a screen 390 wide.
            public IReadOnlyList<Sprite> Look()
            {
                Ask();
                return steps;
            }

            public RoadPet.Going Way { get; private set; }

            // How long one round of its steps takes, in seconds.
            public float Round => pet.Species == Species.Dog ? DogRound : CatRound;

            internal override bool IsPainted => steps != null;
            internal override int Rank => 0;
            internal override int Room => 1;

            internal override bool IsReady()
            {
                walk.Clear();
                var frames = pet.Species == Species.Dog ? DogWalk : CatWalks;
                var entry = PetVisuals.MotionOf(pet, Owner.catalog, stage);
                if (entry == null)
                    return true;
                foreach (var frame in frames)
                {
                    var ready = Owner.drawings.TryGet(entry, frame, Owner.pets.Motion, true, frames, out var drawing);
                    if (!ready && Time.unscaledTime - Since < Patience)
                        return false;
                    if (drawing == null)
                    {
                        walk.Clear();
                        return true;
                    }

                    walk.Add(new RoadPet.Step(drawing.Picture, drawing.FootX, drawing.FootY, drawing.Detail));
                }

                return true;
            }

            internal override IEnumerator Paint()
            {
                var pieces = packed ? TripArt.Presents : null;
                yield return null;
                var road = walk.Count > 0 ? RoadPet.Walking(walk, pieces)
                    : RoadPet.Still(pet.Species, Owner.PortraitOf(pet, stage, false, false), pieces);
                walk.Clear();
                yield return null;
                var made = new Sprite[road.Steps.Count];
                for (var i = 0; i < made.Length; i++)
                {
                    var step = road.Steps[i];
                    made[i] = Upload(step, pet.Breed + " on the way " + i,
                        new Vector2((float)(road.FootX / step.Width), 1 - (float)(road.FootY / step.Height)), road.Detail);
                    yield return null;
                }

                Way = road.Way;
                steps = made;
            }

            internal override void Drop()
            {
                foreach (var step in steps)
                    Release(step);
                steps = null;
            }

            public override string ToString() => pet.Breed + " on its way";
        }

        private readonly MonoBehaviour host;
        private readonly PetVisuals pets;
        private readonly PetCatalog catalog;
        private readonly MotionDrawings drawings;
        private readonly Dictionary<(TripPlace, TripCard?, PetAppearance, PetStage, bool), Page> pages =
            new Dictionary<(TripPlace, TripCard?, PetAppearance, PetStage, bool), Page>();
        private readonly Dictionary<(PetAppearance, PetStage, bool), Walker> walkers = new Dictionary<(PetAppearance, PetStage, bool), Walker>();
        private readonly List<Item> items = new List<Item>();
        private bool awake;

        private PostcardPlans plans;
        // What the last picture was painted from: the next one is often of the same place, or of the same pet.
        private string sceneName;
        private Picture scene;
        private readonly Dictionary<string, Picture> smallScenes = new Dictionary<string, Picture>();
        private TripPlace thingsOf;
        private PictureSheet things;
        private (PetAppearance Pet, PetStage Stage, bool Asleep) portraitOf;
        private PostcardPet portrait;
        private Picture bowlBack, bowlFront;

        // `host` runs the painting and has to stay active; `pets` draws the portraits.
        public TripPictures(MonoBehaviour host, PetVisuals pets, PetCatalog catalog)
        {
            this.host = host;
            this.pets = pets;
            this.catalog = catalog;
            drawings = new MotionDrawings(host);
        }

        // A postcard, 1200 x 840 pixels, or small, 300 x 210. Best friends is the friend's postcard again.
        public Page Postcard(Postcard card, bool small) =>
            PageOf(card.Place, card.Card == TripCard.BestFriends ? TripCard.Friend : card.Card, card.Look, card.Stage, small);

        // A place on an ordinary day, as big as a postcard.
        public Page Place(TripPlace place, bool small) => PageOf(place, null, null, PetStage.Grown, small);

        // A pet on its way.
        public Walker Walking(PetAppearance pet, PetStage stage, bool packed = true)
        {
            if (!walkers.TryGetValue((pet, stage, packed), out var walker))
                items.Add(walkers[(pet, stage, packed)] = walker = new Walker(this, pet, stage, packed));
            return walker;
        }

        private Page PageOf(TripPlace place, TripCard? card, PetAppearance pet, PetStage stage, bool small)
        {
            var key = (place, card, pet, stage, small);
            if (!pages.TryGetValue(key, out var page))
                items.Add(pages[key] = page = new Page(this, place, card, pet, stage, small));
            return page;
        }

        private PostcardPlans Plans => plans ?? (plans = PostcardPlans.Parse(TripArt.ReadText(PostcardPlans.Path)));

        private void Wake()
        {
            if (awake || host == null || !host.isActiveAndEnabled)
                return;
            awake = true;
            host.StartCoroutine(Work());
        }

        private IEnumerator Work()
        {
            var watch = new Stopwatch();
            // The frame that asked goes on first: opening a page is work enough.
            yield return null;
            while (TryPick(out var next))
            {
                // Somebody looks, but the drawings are still on their way.
                if (next == null)
                {
                    yield return null;
                    continue;
                }

                var painting = next.Paint();
                watch.Restart();
                while (true)
                {
                    try
                    {
                        if (!painting.MoveNext())
                            break;
                    }
                    catch (Exception error)
                    {
                        next.Failed = true;
                        Debug.LogWarning(next + " could not be painted: " + error.Message);
                        break;
                    }

                    if (watch.Elapsed.TotalMilliseconds < Share)
                        continue;
                    yield return null;
                    watch.Restart();
                }

                MakeRoom(next);
                yield return null;
            }

            // What was only needed for painting goes: the next picture may be hours away.
            scene = null;
            sceneName = null;
            things = null;
            portrait = null;
            smallScenes.Clear();
            drawings.Rest();
            awake = false;
        }

        // The next one to paint: by rank, and then the one looked at longest. False when nobody waits for anything.
        private bool TryPick(out Item next)
        {
            next = null;
            var waiting = false;
            foreach (var item in items)
            {
                if (item.IsPainted || item.Failed || !item.IsLookedAt)
                    continue;
                waiting = true;
                if (next != null && (item.Rank > next.Rank || item.Rank == next.Rank && item.Since >= next.Since))
                    continue;
                if (IsReady(item))
                    next = item;
            }

            return waiting;
        }

        private static bool IsReady(Item item)
        {
            try
            {
                return item.IsReady();
            }
            catch (Exception error)
            {
                item.Failed = true;
                Debug.LogWarning(item + " could not be painted: " + error.Message);
                return false;
            }
        }

        // A pet as its portrait shows it, a fish in the bowl it travels in.
        private PostcardPet PortraitOf(PetAppearance pet, PetStage stage, bool asleep, bool crowned)
        {
            // Two things don't fit between its ears.
            if (crowned && pet.Accessory == PetAccessory.Bow)
                pet = pet.WithAccessory(PetAccessory.None);
            var wanted = (pet, stage, asleep);
            if (portrait != null && portraitOf.Equals(wanted))
                return portrait;
            var picture = pets.PictureOf(pet, catalog, stage, asleep, out var eyes);
            portrait = pet.Species != Species.Fish ? PostcardPet.Portrait(pet.Species, stage, picture, eyes)
                : PostcardPet.InBowl(stage, picture, bowlBack ?? (bowlBack = TripArt.Read("BAIby/Trips/BowlBack")),
                    bowlFront ?? (bowlFront = TripArt.Read("BAIby/Trips/BowlFront")));
            portraitOf = wanted;
            return portrait;
        }

        private static Sprite Upload(Picture picture, string name, Vector2 pivot, float pixelsPerUnit)
        {
            if (picture.Order != PixelRowOrder.BottomUp)
                throw new ArgumentException("A texture's rows run from the bottom up.", nameof(picture));
            var texture = new Texture2D(picture.Width, picture.Height, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            NativeArray<byte>.Copy(picture.Pixels, 0, texture.GetPixelData<byte>(0), 0, picture.Pixels.Length);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, picture.Width, picture.Height), pivot, pixelsPerUnit, 0,
                SpriteMeshType.FullRect);
            sprite.name = name;
            return sprite;
        }

        private static void Release(Sprite sprite)
        {
            if (sprite == null)
                return;
            Object.Destroy(sprite.texture);
            Object.Destroy(sprite);
        }

        // Lets go of those of its kind that were looked at longest ago, when there are too many and nobody looks at them now.
        private void MakeRoom(Item newest)
        {
            while (true)
            {
                var kept = 0;
                Item oldest = null;
                foreach (var item in items)
                {
                    if (item.Rank != newest.Rank || !item.IsPainted)
                        continue;
                    kept++;
                    if (item != newest && !item.IsLookedAt && (oldest == null || item.LastLook < oldest.LastLook))
                        oldest = item;
                }

                if (oldest == null || kept <= newest.Room)
                    return;
                oldest.Drop();
            }
        }
    }
}
