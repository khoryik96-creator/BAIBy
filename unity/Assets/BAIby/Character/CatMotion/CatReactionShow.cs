using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BAIby.Character
{
    // Plays a cat's reactions (CatReactions) in the pet room, laid over its sitting portrait. Each picture is drawn when it is
    // needed (CatReactionRig), so a reaction needs no download and fits every coat, age, length of fur and thing a cat wears.
    internal sealed class CatReactionShow
    {
        // A cat to play: its portrait with nothing on (RGBA, rows from the bottom), what it wears on a clear picture of the same
        // size or null, its colours, where its face lies, and its coat: 0 trimmed, 1 fluffy, 2 overgrown.
        public sealed class Cat
        {
            public byte[] Portrait, Worn;
            public int Width, Height, Coat;
            public bool Young;
            public CatReactionLook Look;
            public CatReactionFace.Marks Marks;
        }

        // How large the pictures are: the first is as sharp as the portrait is on a phone, and a device too slow for one size
        // gets the next.
        private static readonly int[] Sizes = { 640, 480, 360 };
        // The seconds a picture takes there at least, and those it takes at most where every frame gets a new one, or a larger
        // size is worth a try again. Otherwise there is one for every other frame of a phone, as many as GPT drew.
        private const float TooSlow = .014f, Quick = .006f, Pause = 1 / 34f;
        // A first few pictures are drawn unseen, to know how long one takes.
        private const int Rehearsals = 3, Ready = 3 + Rehearsals;
        // A reaction that is broken off is gone after this.
        private const float BreakOff = .1f;
        // Beside the drawing (its lines' colour), so its edges are not filtered to black.
        private static readonly Tint Beside = new Tint(67, 36, 28);

        private static int size;
        private static double cost;

        private readonly CatReactionRig rig = new CatReactionRig();
        private readonly SpriteRenderer layer;
        private PaintCanvas canvas;
        private uint[] pixels;
        private Texture2D texture;
        private Sprite sprite;

        // Getting a cat ready, one step a frame: 0 nobody asked for it yet, then the next step to do, `Ready`, or -1 for a cat
        // that has no reactions.
        private int step;
        private Func<Cat> find;
        private Cat cat;
        // One unit of the drawing, in the portrait's own units.
        private float unit;

        private CatReaction move, next;
        private bool playing, mirrored, follows, waiting;
        private float started, drawn, stopped, amount;

        public CatReactionShow(Transform parent, int order)
        {
            layer = new GameObject("Cat reaction").AddComponent<SpriteRenderer>();
            layer.transform.SetParent(parent, false);
            layer.sortingOrder = order;
            layer.enabled = false;
        }

        // In the middle of a reaction, and not one that is breaking off.
        public bool Playing => playing && stopped < 0;

        // It sits down again: another reaction may follow on (Follow).
        public bool Ending(float now) => Playing && !waiting && now - started >= CatReactions.Calms(move) &&
            now - started < CatReactions.Sits(move);

        // The cat may soon react: it is made ready meanwhile (Prepare, each frame), so its first reaction starts without a hitch.
        // `finder` finds the cat, or null for one that has no reactions.
        public void Expect(Func<Cat> finder)
        {
            if (step != 0)
                return;
            find = finder;
            step = 1;
        }

        public void Prepare()
        {
            if (step <= 0 || step >= Ready)
                return;
            try
            {
                if (step == 1)
                {
                    cat = find();
                    find = null;
                }
                else if (step == 2)
                {
                    Dress();
                    cat = null;
                }
                else
                {
                    var took = Draw(CatReaction.SeatedTriple, .3f * (step - 2), false, 1);
                    cost = step == 3 ? took : Math.Min(cost, took);
                }

                step = step == 1 && cat == null ? -1 : step + 1;
            }
            catch (Exception exception)
            {
                GiveUp(exception);
            }
        }

        // Starts a reaction. `mirror`: to the right, where it goes to the left by itself. False for a cat that has none.
        public bool Play(CatReaction reaction, float now, bool mirror)
        {
            while (step > 0 && step < Ready)
                Prepare();
            if (step != Ready)
                return false;
            (mirrored, follows) = (mirror, false);
            Start(reaction, now);
            return true;
        }

        // Another one right after the one that is ending, to the same side: it starts where that one sits down, without the
        // portrait in between. Returns the seconds until then.
        public float Follow(CatReaction reaction, float now)
        {
            (next, waiting) = (reaction, true);
            return Mathf.Max(0, started + CatReactions.Sits(move) - now);
        }

        private void Start(CatReaction reaction, float now)
        {
            if (cost < Quick && size > 0)
            {
                size--;
                cost *= 1.7;
            }

            for (; cost > TooSlow && size < Sizes.Length - 1; cost *= .6)
                size++;
            (move, started, stopped, playing, waiting) = (reaction, now, -1, true, false);
            drawn = -100;
        }

        // Breaks it off: the portrait is back at once, under what is left of the reaction.
        public void Stop(float now)
        {
            if (!Playing)
                return;
            amount = Shown(now).Reaction;
            stopped = now;
        }

        // It is gone at once.
        public void End()
        {
            playing = false;
            layer.enabled = false;
        }

        // Another cat, or the same one in other clothes: nothing is ready for it.
        public void Forget()
        {
            End();
            step = 0;
            find = null;
            cat = null;
        }

        // How much shows of the reaction and of the portrait under it, from 0 to 1.
        public (float Reaction, float Portrait) Shown(float now)
        {
            if (!playing)
                return (0, 1);
            if (stopped >= 0)
                return (amount * Mathf.Clamp01(1 - (now - stopped) / BreakOff), 1);
            var (reaction, portrait, _) = CatReactions.Blend(move, now - started, follows);
            return (reaction, portrait);
        }

        // How far the cat has gone to the side and off the floor, in the portrait's own units.
        public Vector2 Moved(float now) => playing ? new Vector2(rig.Travel, rig.Air) * (unit * Shown(now).Reaction) : Vector2.zero;

        // Draws the moment. `alpha`: how much of the portrait there would be without the reaction.
        public void Show(float now, float alpha)
        {
            if (!playing)
                return;
            if (waiting && stopped < 0 && now - started >= CatReactions.Sits(move))
            {
                follows = true;
                Start(next, now);
            }

            var shown = Shown(now).Reaction;
            if (now - started > .01f && shown <= 0)
            {
                End();
                return;
            }

            if (stopped < 0 && now - drawn >= (cost < Quick ? 0 : Pause))
            {
                try
                {
                    var at = now - started;
                    var settle = CatReactions.Blend(move, at, follows).Settle;
                    cost += (Draw(move, Mathf.Min(at, CatReactions.Length(move)), mirrored, settle) - cost) * .15;
                    drawn = now;
                }
                catch (Exception exception)
                {
                    GiveUp(exception);
                    return;
                }
            }

            layer.color = new Color(1, 1, 1, shown * alpha);
            layer.enabled = shown * alpha > 0;
        }

        public void Destroy()
        {
            Forget();
            Discard();
        }

        // The head cut from the portrait, sharp enough for the largest picture, and the place of the drawing over the portrait.
        private void Dress()
        {
            const float scale = 640 / 320f * 1.25f;
            rig.Face.Prepare(cat.Look, cat.Marks, cat.Young, cat.Coat > 0, cat.Portrait, cat.Width, cat.Height, scale);
            if (cat.Worn != null)
                rig.Face.Wear(cat.Worn, cat.Width, cat.Height, scale);
            rig.Dress(cat.Look, cat.Young, cat.Coat);
            // The portrait stands on the middle of its lower edge, and the drawing on the cat's feet.
            var (pixel, left, top) = CatReactionRig.Place(cat.Marks);
            unit = 1 / (pixel * PixelsPerUnit);
            layer.transform.localPosition = new Vector3((CatReactionRig.FootX - left) * unit - cat.Width / (2 * PixelsPerUnit),
                cat.Height / PixelsPerUnit - (CatReactionRig.FootY - top) * unit, 0);
        }

        private const float PixelsPerUnit = 100;

        // Draws one moment into the texture. Returns the seconds that took.
        private double Draw(CatReaction reaction, float at, bool mirror, float settle)
        {
            var from = Time.realtimeSinceStartupAsDouble;
            var side = Sizes[size];
            if (canvas == null || canvas.Width != side)
            {
                Discard();
                canvas = new PaintCanvas(side, side);
                pixels = new uint[side * side];
                texture = new Texture2D(side, side, TextureFormat.RGBA32, false)
                {
                    name = "Cat reaction", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp,
                };
                sprite = Sprite.Create(texture, new Rect(0, 0, side, side),
                    new Vector2(CatReactionRig.FootX, CatReactionRig.Square - CatReactionRig.FootY) / CatReactionRig.Square, PixelsPerUnit, 0,
                    SpriteMeshType.FullRect, Vector4.zero, false);
                sprite.name = texture.name;
                layer.sprite = sprite;
            }

            rig.Draw(canvas, reaction, at, mirror, settle);
            canvas.Read(pixels, Beside);
            texture.SetPixelData(pixels, 0);
            texture.Apply(false);
            var scale = CatReactionRig.Square * unit * PixelsPerUnit / side;
            layer.transform.localScale = new Vector3(scale, scale, 1);
            return Time.realtimeSinceStartupAsDouble - from;
        }

        private void GiveUp(Exception exception)
        {
            Debug.LogWarning("This cat's reactions could not be drawn, so it only looks cross: " + exception.Message);
            End();
            step = -1;
            cat = null;
        }

        private void Discard()
        {
            layer.sprite = null;
            if (sprite != null)
                Object.Destroy(sprite);
            if (texture != null)
                Object.Destroy(texture);
            sprite = null;
            texture = null;
            canvas = null;
            pixels = null;
        }
    }
}
