using System;
using System.Collections;
using System.Collections.Generic;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;

namespace BAIby.Character
{
    // The walking drawings of one small pet in the Big House: the same poses as CatWalk's, from the 1x sheets, each cut to
    // what is drawn of it. Six pets are there at once, so what matters is what each takes: about 3 MB to fetch and 10 MB on
    // the phone for a cat (a third of that for a dog), where the 2x art of a pet in its own room takes six times as much.
    // At the size they are drawn there the two look the same.
    //
    // The first sheet is enough to walk, sit, wash and sleep; a cat's others (a stretch, a yawn, a run) follow when they come.
    internal sealed class HouseArt
    {
        private const int Cell = CatWalk.Cell;
        private const int CellHeight = CatWalk.CellHeight;
        // Where the floor is in a cell, from its bottom, and the middle a pet turns about.
        private const int Floor = CatWalk.FloorLine;
        private const int Middle = Cell / 2;
        private const byte Drawn = 10;
        // The seconds between two tries of a sheet; the last again and again, for as long as the pet is there.
        private static readonly float[] Waits = { 1, 3, 8, 20, 30 };

        // One sheet is taken apart at a time, whoever's it is: decoding six at once would stop the game for a second.
        private static HouseArt cutting;

        private readonly MonoBehaviour host;
        private readonly Sprite[] frames = new Sprite[CatWalk.FirstMoment + CatWalk.MomentFrames];
        private readonly List<UnityEngine.Object> assets = new List<UnityEngine.Object>();
        private bool gone;

        public HouseArt(MonoBehaviour host, CatWalk.Entry entry)
        {
            this.host = host;
            Entry = entry;
            host.StartCoroutine(Load());
        }

        public CatWalk.Entry Entry { get; }
        public bool IsDog => Entry.dog;
        public bool Young => Entry.stage == "Young";
        public bool Ready { get; private set; }
        public bool HasActions { get; private set; }
        public bool HasMoments { get; private set; }

        // How tall and long it stands, and how tall it sits, in the sheet's pixels.
        public float StandHeight { get; private set; }
        public float StandLength { get; private set; }
        public float SeatHeight { get; private set; }

        public Sprite Frame(int index) => index >= 0 && index < frames.Length ? frames[index] : null;

        public void Dispose()
        {
            gone = true;
            if (cutting == this)
                cutting = null;
            foreach (var asset in assets)
                UnityEngine.Object.Destroy(asset);
            assets.Clear();
            Array.Clear(frames, 0, frames.Length);
            Ready = HasActions = HasMoments = false;
        }

        private IEnumerator Load()
        {
            var done = false;
            if (IsDog)
            {
                yield return Sheet(Entry.file, CatWalk.DogColumns, CatWalk.DogFrames, 0, 0, () => done = true);
            }
            else
            {
                // The edge under each walk and stand drawing's belly is tidied, as in the pet's own room.
                yield return Sheet(Entry.file, 6, CatWalk.BaseFrames, 0, CatWalk.StandFrame + 1, () => done = true);
            }

            if (gone || !done)
                yield break;
            int stand = IsDog ? 4 : CatWalk.StandFrame, seat = IsDog ? 20 : 34;
            StandHeight = Above(stand);
            StandLength = frames[stand].rect.width;
            SeatHeight = Above(seat);
            Ready = true;
            if (IsDog)
                yield break;
            yield return Sheet(Entry.actionFile, 3, CatWalk.ActionFrames, CatWalk.BaseFrames, 0, () => HasActions = true);
            if (!gone)
                yield return Sheet(Entry.momentFile, 4, CatWalk.MomentFrames, CatWalk.FirstMoment, 0, () => HasMoments = true);
        }

        private float Above(int frame) => frames[frame].rect.height - frames[frame].pivot.y;

        // Fetches a sheet, again after a while when it does not come, and cuts it up.
        private IEnumerator Sheet(string file, int columns, int count, int first, int mend, Action done)
        {
            if (string.IsNullOrEmpty(file))
                yield break;
            byte[] data = null;
            for (var round = 0; data == null; round++)
            {
                if (round > 0)
                    yield return new WaitForSecondsRealtime(Waits[Math.Min(round, Waits.Length) - 1]);
                if (gone)
                    yield break;
                yield return CatWalk.Fetch(file, got => data = got, IsDog);
                if (gone)
                    yield break;
            }

            // (one whose scene has gone never finishes)
            while (cutting != null && cutting != this && cutting.host != null)
                yield return null;
            if (gone)
                yield break;
            cutting = this;
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = "Big House sheet " + file };
            var rows = (count + columns - 1) / columns;
            var fine = texture.LoadImage(data, false) && texture.width >= columns * Cell && texture.height >= rows * CellHeight;
            if (fine)
            {
                yield return null;
                if (mend > 0 && !gone)
                    SheetRepair.Mend(texture, columns, Cell, CellHeight, mend);
            }

            var pixels = fine && !gone ? texture.GetPixels32() : null;
            var width = texture.width;
            var height = texture.height;
            UnityEngine.Object.Destroy(texture);
            for (var i = 0; pixels != null && i < count; i++)
            {
                if (i % 6 == 0)
                    yield return null;
                if (gone)
                    break;
                Cut(pixels, width, i % columns * Cell, height - (i / columns + 1) * CellHeight, first + i);
            }

            if (cutting == this)
                cutting = null;
            if (gone)
                yield break;
            if (fine)
                done();
            else
                Debug.LogWarning("The Big House could not use the motion sheet " + file + ".");
        }

        // One cell, cut to what is drawn in it, with a clear pixel around so its edge stays soft.
        private void Cut(Color32[] pixels, int width, int left, int bottom, int frame)
        {
            int x0 = Cell, x1 = -1, y0 = CellHeight, y1 = -1;
            for (var y = 0; y < CellHeight; y++)
            {
                var row = (bottom + y) * width + left;
                for (var x = 0; x < Cell; x++)
                {
                    if (pixels[row + x].a < Drawn)
                        continue;
                    if (x < x0)
                        x0 = x;
                    if (x > x1)
                        x1 = x;
                    if (y < y0)
                        y0 = y;
                    y1 = y;
                }
            }

            if (x1 < 0)
                (x0, x1, y0, y1) = (Middle, Middle, Floor, Floor);
            int w = x1 - x0 + 3, h = y1 - y0 + 3;
            var part = new Color32[w * h];
            for (var y = 0; y < h - 2; y++)
                Array.Copy(pixels, (bottom + y0 + y) * width + left + x0, part, (y + 1) * w + 1, w - 2);
            CatWalk.Colour(part, Entry.Dye);
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "Big House pose " + frame, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            assets.Add(texture);
            texture.SetPixels32(part);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, w, h),
                new Vector2((Middle - x0 + 1) / (float)w, (Floor - y0 + 1) / (float)h), CatWalk.PixelsPerUnit, 0, SpriteMeshType.FullRect);
            sprite.name = texture.name;
            assets.Add(sprite);
            frames[frame] = sprite;
        }
    }
}
