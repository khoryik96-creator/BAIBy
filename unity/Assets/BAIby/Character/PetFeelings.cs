using System.Collections.Generic;
using UnityEngine;

namespace BAIby.Character
{
    // A feeling that comes and goes, shown for a couple of seconds.
    public enum PetFeeling { None, Shy, Hurt, Sore, Angry, Scared, Unsure }

    // Feelings on the pet's face (docs/pet-art-spec.md, feelings): drawn stickers (Resources/BAIby/Pets/Stickers, from
    // art/emotion-stickers) laid over the pose where its face is, found from the breed's known eyes. Shy: blush and
    // little hearts. Hurt: a sore bump, pain stars and a tear. Sore (a sick pet's wince): a plaster and a tear stream.
    // Angry: an anger mark beside the head, steam puffing out at both sides of the head, then a storm cloud. Scared: a surprise burst and "!", then a big sweat
    // drop, gloom lines and shivers. Unsure: a question mark. And while it lasts: "Z"s asleep, sparkles when excited, a
    // music note while it purrs. Each sticker sits on the rig, so it moves, flips and scales with the pet; symbols that
    // read one way round are turned back when the pet faces left.
    public sealed class PetFeelings
    {
        private const string Art = "BAIby/Pets/Stickers/";
        private const int Order = 6;

        // How a sticker moves: still with a gentle bob, springing in, falling (tears), rising and fading (hearts, notes),
        // spinning, pulsing, puffing out, or shivering side to side.
        private enum Move { Bob, Pop, Fall, Rise, Spin, Pulse, Puff, Shiver }

        // A sticker's place, from the middle between the eyes in eye spans (right and down are positive), its width in
        // eye spans, how it moves, when it shows (seconds into the feeling, and until; 0 = to the end), how strong,
        // whether it is a symbol that must not be mirrored, and whether it belongs on a face seen from the front (blush,
        // tears, steam), which a fish, drawn side on, never shows. A drawing of a pair (two cheeks, two puffs) can be
        // split: each half then goes Gap eye spans out to its own side, and the width is one half's.
        private readonly struct Sticker
        {
            public Sticker(string name, float x, float y, float size, Move move, float from = 0, float until = 0, float alpha = 1,
                bool readable = false, bool face = false, float gap = 0)
            {
                Face = face;
                Gap = gap;
                Name = name;
                X = x;
                Y = y;
                Size = size;
                Move = move;
                From = from;
                Until = until;
                Alpha = alpha;
                Readable = readable;
            }

            public string Name { get; }
            public float X { get; }
            public float Y { get; }
            public float Size { get; }
            public Move Move { get; }
            public float From { get; }
            public float Until { get; }
            public float Alpha { get; }
            public bool Readable { get; }
            public bool Face { get; }
            public float Gap { get; }
        }

        private static readonly Dictionary<PetFeeling, Sticker[]> Sets = new Dictionary<PetFeeling, Sticker[]>
        {
            [PetFeeling.Shy] = new[]
            {
                new Sticker("BlushCheeks", 0, .5f, .62f, Move.Bob, alpha: .9f, face: true, gap: .8f),
                new Sticker("TinyHearts", 1.05f, -1f, 1.3f, Move.Rise, .3f),
            },
            [PetFeeling.Hurt] = new[]
            {
                new Sticker("SoreBump", .15f, -1.1f, .9f, Move.Pop, face: true),
                new Sticker("PainStars", 0, -1.85f, 1.7f, Move.Spin),
                new Sticker("TearDrop", -.62f, .55f, .6f, Move.Fall, .25f, face: true),
            },
            [PetFeeling.Sore] = new[]
            {
                new Sticker("Bandage", .95f, -.85f, .9f, Move.Pop, face: true),
                new Sticker("TearStream", -.5f, .9f, .8f, Move.Bob, .2f, face: true),
            },
            [PetFeeling.Angry] = new[]
            {
                new Sticker("AngerMark", 1.5f, -1.2f, .85f, Move.Pulse),
                new Sticker("SteamPuffs", 0, -.15f, .95f, Move.Puff, .15f, face: true, gap: 1.65f),
                new Sticker("StormCloud", 0, -2.35f, 2f, Move.Bob, 1.1f),
            },
            [PetFeeling.Scared] = new[]
            {
                new Sticker("SurpriseBurst", .95f, -1.5f, 1.6f, Move.Pop, 0, .7f),
                new Sticker("Exclamation", .95f, -1.5f, 1.3f, Move.Pop, 0, 1.1f, readable: true),
                new Sticker("GloomLines", 0, -1.15f, 1f, Move.Bob, .5f, alpha: .7f, face: true),
                new Sticker("BigSweat", 1.05f, -.5f, .9f, Move.Fall, .5f),
                new Sticker("ShiverLines", 0, 1.3f, .9f, Move.Shiver, .5f, alpha: .9f, face: true, gap: 1.85f),
            },
            [PetFeeling.Unsure] = new[]
            {
                new Sticker("QuestionMark", 1f, -1.5f, 1.3f, Move.Pop, readable: true),
            },
        };

        private static readonly Sticker Sleep = new Sticker("SleepZs", .3f, -.3f, 1.5f, Move.Rise, readable: true);
        private static readonly Sticker Sparkle = new Sticker("Sparkles", 1.1f, -1f, 1.2f, Move.Pulse);
        private static readonly Sticker Music = new Sticker("MusicNote", -1.1f, -1f, 1f, Move.Rise, readable: true);

        private static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();

        private readonly Transform rig;
        private readonly Dictionary<string, SpriteRenderer> shown = new Dictionary<string, SpriteRenderer>();
        private readonly HashSet<string> used = new HashSet<string>();

        public PetFeeling Feeling { get; private set; }
        public float Started { get; private set; } = -100;
        public float Length { get; private set; }

        public PetFeelings(Transform rig) => this.rig = rig;

        public void Feel(PetFeeling feeling, float now, float seconds)
        {
            Feeling = feeling;
            Started = now;
            Length = seconds;
        }

        public void Clear() => Feeling = PetFeeling.None;

        // It is over at this moment, or sooner.
        public void EndBy(float moment) => Length = Mathf.Min(Length, moment - Started);

        // Seconds into the feeling, or -1 when none is showing.
        public float Age(float now)
        {
            if (Feeling == PetFeeling.None)
                return -1;
            var age = now - Started;
            if (age < Length)
                return age;
            Feeling = PetFeeling.None;
            return -1;
        }

        // How strongly it shows: easing in over a moment, and out at the end.
        public float Strength(float now)
        {
            var age = Age(now);
            if (age < 0)
                return 0;
            return Mathf.Clamp01(age / .15f) * Mathf.Clamp01((Length - age) / .3f);
        }

        // Lays the stickers for this frame. The face: the eyes' middle in the awake artwork's own units (from the pose's
        // bottom middle), the span between the eyes, and, for "Z"s, the top of the resting pose. `strength`: how much of
        // the artwork they are laid on shows, from 0 to 1.
        public void Show(float now, Vector2 face, float span, Vector2 restTop, bool asleep, bool excited, bool purring,
            bool sideOn, float strength)
        {
            used.Clear();
            var age = Age(now);
            if (age >= 0 && Sets.TryGetValue(Feeling, out var set))
            {
                var fade = Strength(now) * strength;
                foreach (var sticker in set)
                {
                    if (age < sticker.From || (sticker.Until > 0 && age > sticker.Until) || (sideOn && sticker.Face))
                        continue;
                    var local = sticker.Until > 0 ? Mathf.Clamp01((sticker.Until - age) / .2f) : 1;
                    Place(sticker, face, span, age - sticker.From, now, fade * local);
                }
            }

            if (asleep)
                Place(Sleep, restTop, span, now, now, 1);
            else if (age < 0 && excited)
                Place(Sparkle, face, span, now, now, strength);
            else if (age < 0 && purring)
                Place(Music, face, span, now, now, strength);

            foreach (var pair in shown)
                if (pair.Value != null && !used.Contains(pair.Key) && pair.Value.enabled)
                    pair.Value.enabled = false;
        }

        public void Hide()
        {
            foreach (var renderer in shown.Values)
                if (renderer != null)
                    renderer.enabled = false;
        }

        private void Place(Sticker sticker, Vector2 anchor, float span, float t, float now, float alpha)
        {
            if (sticker.Gap <= 0)
            {
                Place(sticker, 0, sticker.X, anchor, span, t, now, alpha);
                return;
            }

            Place(sticker, -1, sticker.X - sticker.Gap, anchor, span, t, now, alpha);
            Place(sticker, 1, sticker.X + sticker.Gap, anchor, span, t, now, alpha);
        }

        // One sticker, or one half of a split one (half -1 is the drawing's left half, 1 its right).
        private void Place(Sticker sticker, int half, float x, Vector2 anchor, float span, float t, float now, float alpha)
        {
            var key = half == 0 ? sticker.Name : sticker.Name + (half < 0 ? " left" : " right");
            var renderer = Renderer(key, sticker.Name, half);
            if (renderer == null || alpha <= .01f)
                return;
            used.Add(key);
            var at = anchor + new Vector2(x * span, -sticker.Y * span);
            var width = sticker.Size * span;
            var scale = 1f;
            var angle = 0f;
            var fade = 1f;
            switch (sticker.Move)
            {
                case Move.Bob:
                    at.y += Mathf.Sin(now * 2.4f) * span * .04f;
                    break;
                case Move.Pop:
                {
                    var k = Mathf.Clamp01(t / .3f) - 1;
                    scale = Mathf.Max(.01f, 1 + 2.7f * k * k * k + 1.7f * k * k);
                    at.y += Mathf.Sin(now * 2.6f) * span * .04f;
                    break;
                }
                case Move.Fall:
                {
                    var loop = t % 1.3f / 1.3f;
                    at.y -= loop * span * .55f;
                    fade = loop < .75f ? 1 : 1 - (loop - .75f) / .25f;
                    scale = Mathf.Clamp01(loop / .15f);
                    break;
                }
                case Move.Rise:
                {
                    var loop = t % 1.8f / 1.8f;
                    at.y += loop * span * .7f;
                    at.x += Mathf.Sin(loop * Mathf.PI * 2) * span * .08f;
                    fade = loop < .2f ? loop / .2f : loop > .7f ? 1 - (loop - .7f) / .3f : 1;
                    scale = .7f + .3f * loop;
                    break;
                }
                case Move.Spin:
                    angle = -now * 140f;
                    break;
                case Move.Pulse:
                    scale = 1 + .12f * Mathf.Sin(now * 9f);
                    break;
                case Move.Puff:
                {
                    var loop = t % .9f / .9f;
                    scale = .75f + .4f * loop;
                    fade = loop < .6f ? 1 : 1 - (loop - .6f) / .4f;
                    break;
                }
                case Move.Shiver:
                    at.x += Mathf.Sin(now * 55f) * span * .03f;
                    break;
            }

            var natural = Mathf.Max(.0001f, renderer.sprite.bounds.size.x);
            var size = width / natural * scale;
            // A symbol keeps reading the right way round when the rig is mirrored.
            var flip = sticker.Readable && rig.localScale.x < 0 ? -1 : 1;
            var place = renderer.transform;
            place.localPosition = new Vector3(at.x, at.y, 0);
            place.localScale = new Vector3(size * flip, size, 1);
            place.localRotation = Quaternion.Euler(0, 0, angle);
            renderer.color = new Color(1, 1, 1, sticker.Alpha * alpha * fade);
            if (!renderer.enabled)
                renderer.enabled = true;
        }

        private SpriteRenderer Renderer(string key, string name, int half)
        {
            if (shown.TryGetValue(key, out var renderer))
                return renderer;
            var sprite = Load(name);
            if (sprite != null && half != 0)
                sprite = Half(name, sprite, half);
            if (sprite == null)
            {
                shown[key] = null;
                return null;
            }

            renderer = new GameObject("Feeling " + key).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(rig, false);
            renderer.sprite = sprite;
            renderer.sortingOrder = Order;
            renderer.enabled = false;
            shown[key] = renderer;
            return renderer;
        }

        // The left or right half of a pair drawing, centred on its own middle.
        private static Sprite Half(string name, Sprite whole, int half)
        {
            var key = name + (half < 0 ? " left" : " right");
            if (Sprites.TryGetValue(key, out var sprite))
                return sprite;
            var rect = whole.textureRect;
            var width = rect.width / 2;
            sprite = Sprite.Create(whole.texture, new Rect(rect.x + (half < 0 ? 0 : width), rect.y, width, rect.height),
                new Vector2(.5f, .5f), whole.pixelsPerUnit);
            sprite.name = key;
            Sprites[key] = sprite;
            return sprite;
        }

        private static Sprite Load(string name)
        {
            if (Sprites.TryGetValue(name, out var sprite))
                return sprite;
            sprite = Resources.Load<Sprite>(Art + name);
            if (sprite == null)
                Debug.LogWarning("Missing feeling sticker Resources/" + Art + name + ".png.");
            Sprites[name] = sprite;
            return sprite;
        }
    }
}
