using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BAIby.Simulation.Pets;

namespace BAIby.Character
{
    // The reactions of a Persian or a Norwegian Forest Cat as GPT painted them: sixteen pictures of the whole cat, and which one
    // shows where in every thirtieth of a second. The other cats are drawn from their design instead (CatReactionRig). A pack
    // (art/cat-swats/README.md) is a breed in one length of fur: every coat shares its pictures, each a PNG of 256 colours with
    // a list of colours for every coat, and a kitten is the grown cat smaller, in places of its own.
    internal sealed class CatReactionPack
    {
        // The pictures' own scale: a cat stands in a cell this large, and a picture has so many pixels to one of the cell's.
        public const float Cell = 176, Sharpness = 4;
        private const float PerSecond = 30;
        private const int Colours = 256, ListAt = 41, List = Colours * 3;

        private struct Place
        {
            public byte Picture;
            public float GrownX, GrownY, YoungX, YoungY;
        }

        private readonly List<string> coats = new List<string>();
        private byte[][] pictures;
        // The colours of every coat, for each picture.
        private byte[][][] lists;
        private readonly Place[][] places = new Place[CatReactions.Count][];
        private float kitten;

        public int Count => pictures.Length;
        public IReadOnlyList<string> Coats => coats;

        public static bool Has(PetBreed breed) => breed == PetBreed.Persian || breed == PetBreed.NorwegianForestCat;

        // The pack of a breed that has them.
        public static string FileOf(PetBreed breed, CoatState fur) => breed + "-" + fur + ".bytes";

        // Reads a pack, or throws an InvalidDataException for anything else.
        public static CatReactionPack Read(byte[] file)
        {
            try
            {
                using (var reader = new BinaryReader(new MemoryStream(file), Encoding.UTF8))
                    return new CatReactionPack(reader);
            }
            catch (Exception exception) when (exception is IOException || exception is ArgumentException)
            {
                throw new InvalidDataException("the pack is cut short.", exception);
            }
        }

        private CatReactionPack(BinaryReader reader)
        {
            if (reader.ReadInt32() != 0x54415753 || reader.ReadByte() != 1)
                throw new InvalidDataException("this is not a pack of reactions.");
            kitten = reader.ReadSingle();
            for (int i = 0, count = reader.ReadByte(); i < count; i++)
                coats.Add(reader.ReadString());
            pictures = new byte[reader.ReadByte()][];
            lists = new byte[pictures.Length][][];
            for (var i = 0; i < pictures.Length; i++)
            {
                pictures[i] = Take(reader, reader.ReadInt32());
                if (pictures[i].Length < ListAt + List + 4 || Encoding.ASCII.GetString(pictures[i], ListAt - 4, 4) != "PLTE" ||
                    pictures[i][ListAt - 6] != List >> 8 || pictures[i][ListAt - 5] != (List & 255))
                    throw new InvalidDataException("a picture has no list of " + Colours + " colours.");
                lists[i] = new byte[coats.Count][];
                for (var c = 0; c < coats.Count; c++)
                    lists[i][c] = Take(reader, List);
            }

            for (var move = 0; move < places.Length; move++)
            {
                places[move] = new Place[reader.ReadByte()];
                for (var i = 0; i < places[move].Length; i++)
                {
                    places[move][i] = new Place
                    {
                        Picture = reader.ReadByte(), GrownX = reader.ReadInt16() / 100f, GrownY = reader.ReadInt16() / 100f,
                        YoungX = reader.ReadInt16() / 100f, YoungY = reader.ReadInt16() / 100f,
                    };
                    if (places[move][i].Picture >= pictures.Length)
                        throw new InvalidDataException("a move asks for a picture that is not there.");
                }

                if (places[move].Length != (int)Math.Round(CatReactions.Length((CatReaction)move) * PerSecond))
                    throw new InvalidDataException("a move is not as long as it plays.");
            }
        }

        private static byte[] Take(BinaryReader reader, int count)
        {
            var bytes = count < 0 ? null : reader.ReadBytes(count);
            if (bytes == null || bytes.Length != count)
                throw new EndOfStreamException();
            return bytes;
        }

        // How large a cat's pictures are beside a grown one's.
        public float Size(bool young) => young ? kitten : 1;

        // The picture of a moment, and where the middle of its lower edge is from the cat's feet, in the cell's pixels: to the
        // right and up. GPT drew every other frame of a phone; between two of the same picture it glides.
        public (int Picture, float X, float Y) At(CatReaction reaction, float time, bool young)
        {
            var all = places[(int)reaction];
            float at = Math.Max(0, Math.Min(all.Length - 1, time * PerSecond)), part = at - (int)at;
            var one = all[(int)at];
            var two = all[Math.Min(all.Length - 1, (int)at + 1)];
            if (two.Picture != one.Picture)
                part = 0;
            float x = young ? one.YoungX : one.GrownX, y = young ? one.YoungY : one.GrownY;
            return (one.Picture, x + ((young ? two.YoungX : two.GrownX) - x) * part, y + ((young ? two.YoungY : two.GrownY) - y) * part);
        }

        // A picture as a PNG in a coat's colours, turned into a palette's by `dye`, all but the eyes; null for a coat it does not
        // have.
        public byte[] Picture(int index, string coat, Func<Tint, Tint> dye = null)
        {
            var place = coats.IndexOf(coat);
            if (place < 0)
                return null;
            var png = (byte[])pictures[index].Clone();
            var colours = lists[index][place];
            for (var i = 0; i < List; i += 3)
            {
                var tint = new Tint(colours[i], colours[i + 1], colours[i + 2]);
                if (dye != null && !InEye(tint))
                    tint = dye(tint);
                (png[ListAt + i], png[ListAt + i + 1], png[ListAt + i + 2]) = (tint.R, tint.G, tint.B);
            }

            var check = Check(png, ListAt - 4, List + 4);
            for (var i = 0; i < 4; i++)
                png[ListAt + List + i] = (byte)(check >> 24 - 8 * i);
            return png;
        }

        // The eyes are the only vivid thing on the pale coats that a palette goes over (PaletteDye.Over).
        private static bool InEye(Tint tint)
        {
            int most = Math.Max(tint.R, Math.Max(tint.G, tint.B)), least = Math.Min(tint.R, Math.Min(tint.G, tint.B));
            return most > 110 && most - least > most * .62f;
        }

        // The checksum of a part of a PNG (CRC-32).
        private static uint Check(byte[] bytes, int from, int count)
        {
            var check = 0xffffffffu;
            for (var i = from; i < from + count; i++)
            {
                check ^= bytes[i];
                for (var bit = 0; bit < 8; bit++)
                    check = (check & 1) == 0 ? check >> 1 : check >> 1 ^ 0xedb88320u;
            }

            return ~check;
        }
    }
}
