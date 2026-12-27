using System;
using System.Collections;
using System.Collections.Generic;
using BAIby.Simulation.Pets;
using UnityEngine;

namespace BAIby.Character
{
    // Single drawings of a dog's or a cat's motion collection as pictures to paint with, for what is made apart from its room:
    // a postcard, or its steps along a road. They come from the room when it shows this very pet (at 2x, usually), and
    // otherwise from the plain sheet that has them, fetched once and cut up at once: a whole sheet takes 5 to 15 MB, a drawing
    // about a tenth of one.
    internal sealed class MotionDrawings
    {
        internal sealed class Drawing
        {
            internal Drawing(Picture picture, double footX, double footY, int detail)
            {
                Picture = picture;
                FootX = footX;
                FootY = footY;
                Detail = detail;
            }

            // The drawing, cut close.
            public Picture Picture { get; }
            // Where the pet's feet are (the middle of its cell, on the floor), in the picture's pixels from its top left.
            public double FootX { get; }
            public double FootY { get; }
            // How many times its plain size of 340 x 240 it has.
            public int Detail { get; }
        }

        private sealed class Looks
        {
            public CatWalk.Entry Entry;
            public readonly Dictionary<int, Drawing> Plain = new Dictionary<int, Drawing>();
            public readonly Dictionary<int, Drawing> Sharp = new Dictionary<int, Drawing>();
            // The numbers of the drawings asked for so far.
            public readonly HashSet<int> Wanted = new HashSet<int>();
            // The sheets on their way, and those that did not come.
            public readonly HashSet<string> Coming = new HashSet<string>();
            public readonly HashSet<string> Missing = new HashSet<string>();
        }

        // How many pets' drawings are kept: a family's, about.
        private const int Kept = 4;

        private readonly MonoBehaviour host;
        // The pet used last comes first.
        private readonly List<Looks> looks = new List<Looks>();
        // The frame of the last drawing read back: one takes long enough for one frame.
        private int readBack = -1;

        public MotionDrawings(MonoBehaviour host) => this.host = host;

        // A drawing of a look, or null where there is none or it could not be fetched. False while it is on its way: ask again.
        // `room` is the room's own sheets, `sharp` waits for them while they load, and `also` are the numbers of the drawings
        // that will be asked for next.
        public bool TryGet(CatWalk.Entry entry, int frame, CatWalk room, bool sharp, IEnumerable<int> also, out Drawing drawing)
        {
            drawing = null;
            if (entry == null || frame < 0)
                return true;
            var known = Of(entry);
            known.Wanted.Add(frame);
            known.Wanted.UnionWith(also);
            if (known.Sharp.TryGetValue(frame, out drawing))
                return true;
            if (room != null && room.Ready && room.Shown == entry && room.Frame(frame) is Sprite sprite)
            {
                if (readBack == Time.frameCount)
                    return false;
                readBack = Time.frameCount;
                known.Sharp[frame] = drawing = ReadBack(sprite, room.IsHd ? PackedFrames.Scale : 1);
                return true;
            }

            if (sharp && room != null && room.IsLoading(entry))
                return false;
            if (known.Plain.TryGetValue(frame, out drawing))
                return true;
            var sheet = SheetOf(entry, frame);
            if (string.IsNullOrEmpty(sheet.File) || known.Missing.Contains(sheet.File))
                return true;
            if (known.Coming.Add(sheet.File))
                host.StartCoroutine(Fetch(known, sheet));
            return false;
        }

        // Nothing is being painted: drops the big drawings, which the room has too. A sheet that could not be fetched gets
        // another chance when it is asked for again (back online).
        public void Rest()
        {
            foreach (var known in looks)
            {
                known.Sharp.Clear();
                known.Missing.Clear();
            }
        }

        private Looks Of(CatWalk.Entry entry)
        {
            var at = looks.FindIndex(known => known.Entry == entry);
            var found = at < 0 ? new Looks { Entry = entry } : looks[at];
            if (at == 0)
                return found;
            if (at > 0)
                looks.RemoveAt(at);
            looks.Insert(0, found);
            if (looks.Count > Kept)
                looks.RemoveAt(looks.Count - 1);
            return found;
        }

        // The plain sheet a drawing is on: its file, how many drawings are side by side, the first one's number and how many.
        private static (string File, int Columns, int First, int Count) SheetOf(CatWalk.Entry entry, int frame) =>
            entry.dog ? (entry.file, CatWalk.DogColumns, 0, CatWalk.DogFrames)
            : frame < CatWalk.BaseFrames ? (entry.file, 6, 0, CatWalk.BaseFrames)
            : frame < CatWalk.FirstMoment ? (entry.actionFile, 3, CatWalk.BaseFrames, CatWalk.ActionFrames)
            : (entry.momentFile, 4, CatWalk.FirstMoment, CatWalk.MomentFrames);

        private static IEnumerator Fetch(Looks known, (string File, int Columns, int First, int Count) sheet)
        {
            byte[] bytes = null;
            yield return CatWalk.Fetch(sheet.File, got => bytes = got, known.Entry.dog);
            try
            {
                if (bytes == null)
                    throw new InvalidOperationException("it did not arrive.");
                var whole = TripArt.Read(bytes, sheet.File);
                foreach (var frame in known.Wanted)
                    if (frame >= sheet.First && frame < sheet.First + sheet.Count)
                        known.Plain[frame] = Cut(whole, sheet.Columns, frame - sheet.First, !known.Entry.dog && frame <= CatWalk.StandFrame,
                            known.Entry.Dye);
            }
            catch (Exception error)
            {
                known.Missing.Add(sheet.File);
                Debug.LogWarning("The motion sheet " + sheet.File + " could not be used for a picture: " + error.Message);
            }
            finally
            {
                known.Coming.Remove(sheet.File);
            }
        }

        // Cuts a drawing out of a plain sheet. `ragged`: a walking or standing cat, whose belly needs tidying (SheetRepair).
        // `dye`: a palette coat's, or null.
        private static Drawing Cut(Picture sheet, int columns, int index, bool ragged, SideDye dye)
        {
            var cell = new PictureBox(index % columns * CatWalk.Cell, index / columns * CatWalk.CellHeight, CatWalk.Cell, CatWalk.CellHeight);
            if (cell.Left + cell.Width > sheet.Width || cell.Top + cell.Height > sheet.Height)
                throw new InvalidOperationException("it has no drawing " + index + ".");
            var whole = new Picture(cell.Width, cell.Height, PixelRowOrder.TopDown);
            whole.Lay(sheet, cell, 0, 0);
            if (ragged)
                Tidy(whole);
            var drawn = whole.Drawn(whole.All, 0);
            if (drawn.IsEmpty)
                throw new InvalidOperationException("its drawing " + index + " is empty.");
            var picture = new Picture(drawn.Width, drawn.Height, PixelRowOrder.TopDown);
            picture.Lay(whole, drawn, 0, 0);
            dye?.Colour(picture.Pixels);
            return new Drawing(picture, PostcardPet.FrameFootX - drawn.Left, PostcardPet.FrameFootY - drawn.Top, 1);
        }

        private static void Tidy(Picture cell)
        {
            var bytes = cell.Pixels;
            var pixels = new Color32[cell.Width * cell.Height];
            for (var i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32(bytes[i * 4], bytes[i * 4 + 1], bytes[i * 4 + 2], bytes[i * 4 + 3]);
            if (!SheetRepair.TidyCell(pixels, cell.Width, cell.Height))
                return;
            for (var i = 0; i < pixels.Length; i++)
            {
                bytes[i * 4] = pixels[i].r;
                bytes[i * 4 + 1] = pixels[i].g;
                bytes[i * 4 + 2] = pixels[i].b;
                bytes[i * 4 + 3] = pixels[i].a;
            }
        }

        // A drawing on the graphics card back as pixels: the room's sheets can't be read directly.
        private static Drawing ReadBack(Sprite sprite, int detail)
        {
            var area = sprite.rect;
            int width = (int)area.width, height = (int)area.height;
            var sheet = sprite.texture;
            var target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
            var before = RenderTexture.active;
            var copy = new Texture2D(width, height, TextureFormat.RGBA32, false) { name = "Motion drawing" };
            try
            {
                Graphics.Blit(sheet, target, new Vector2(area.width / sheet.width, area.height / sheet.height),
                    new Vector2(area.x / sheet.width, area.y / sheet.height));
                RenderTexture.active = target;
                copy.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
                var picture = new Picture(NurseryVisuals.ReadRgba(copy, width * height), width, height, PixelRowOrder.BottomUp);
                return new Drawing(picture, sprite.pivot.x, height - sprite.pivot.y, detail);
            }
            finally
            {
                RenderTexture.active = before;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.DestroyImmediate(copy);
            }
        }
    }
}
