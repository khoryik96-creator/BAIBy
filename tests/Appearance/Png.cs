using System;
using System.IO;
using System.IO.Compression;

namespace BAIby.Tests.Appearance
{
    // A minimal PNG reader for the shipped art: 8-bit RGBA or 8-bit palette (the drawn art), not interlaced. Returns
    // top-down RGBA rows.
    internal static class Png
    {
        // The width and height in a PNG's header.
        public static (int Width, int Height) Size(string path)
        {
            var head = new byte[24];
            using (var stream = File.OpenRead(path))
                stream.Read(head, 0, head.Length);
            return Size(head);
        }

        public static (int Width, int Height) Size(byte[] head)
        {
            int Int(int at) => (head[at] << 24) | (head[at + 1] << 16) | (head[at + 2] << 8) | head[at + 3];
            return (Int(16), Int(20));
        }

        public static byte[] Read(string path, int width, int height) => Read(File.ReadAllBytes(path), width, height, path);

        public static byte[] Read(byte[] bytes, int width, int height, string path = "the picture")
        {
            var data = new MemoryStream();
            int w = 0, h = 0, kind = 6;
            byte[] palette = null, alpha = null;
            for (var offset = 8; offset < bytes.Length;)
            {
                var length = (bytes[offset] << 24) | (bytes[offset + 1] << 16) | (bytes[offset + 2] << 8) | bytes[offset + 3];
                var type = System.Text.Encoding.ASCII.GetString(bytes, offset + 4, 4);
                if (type == "IHDR")
                {
                    w = Big(bytes, offset + 8);
                    h = Big(bytes, offset + 12);
                    kind = bytes[offset + 17];
                    if (bytes[offset + 16] != 8 || (kind != 6 && kind != 3) || bytes[offset + 20] != 0)
                        throw new InvalidDataException(path + " is not 8-bit RGBA or palette without interlacing.");
                }
                else if (type == "PLTE")
                {
                    palette = new byte[length];
                    Array.Copy(bytes, offset + 8, palette, 0, length);
                }
                else if (type == "tRNS")
                {
                    alpha = new byte[length];
                    Array.Copy(bytes, offset + 8, alpha, 0, length);
                }
                else if (type == "IDAT")
                {
                    data.Write(bytes, offset + 8, length);
                }

                offset += 12 + length;
            }

            if (w != width || h != height)
                throw new InvalidOperationException(path + " is " + w + "x" + h + ", not " + width + "x" + height + ".");

            data.Position = 0;
            var raw = new MemoryStream();
            using (var inflate = new ZLibStream(data, CompressionMode.Decompress))
                inflate.CopyTo(raw);
            if (kind == 6)
                return Unfilter(raw.ToArray(), w, h, 4);
            if (palette == null)
                throw new InvalidDataException(path + " has no palette.");
            var indices = Unfilter(raw.ToArray(), w, h, 1);
            var rgba = new byte[w * h * 4];
            for (var i = 0; i < indices.Length; i++)
            {
                var entry = indices[i];
                rgba[i * 4] = palette[entry * 3];
                rgba[i * 4 + 1] = palette[entry * 3 + 1];
                rgba[i * 4 + 2] = palette[entry * 3 + 2];
                rgba[i * 4 + 3] = alpha != null && entry < alpha.Length ? alpha[entry] : (byte)255;
            }

            return rgba;
        }

        private static int Big(byte[] bytes, int offset) =>
            (bytes[offset] << 24) | (bytes[offset + 1] << 16) | (bytes[offset + 2] << 8) | bytes[offset + 3];

        private static byte[] Unfilter(byte[] raw, int width, int height, int bpp)
        {
            var stride = width * bpp;
            var output = new byte[stride * height];
            for (var y = 0; y < height; y++)
            {
                var filter = raw[y * (stride + 1)];
                var line = y * (stride + 1) + 1;
                for (var x = 0; x < stride; x++)
                {
                    int a = x >= bpp ? output[y * stride + x - bpp] : 0;
                    int b = y > 0 ? output[(y - 1) * stride + x] : 0;
                    int c = x >= bpp && y > 0 ? output[(y - 1) * stride + x - bpp] : 0;
                    int value = raw[line + x];
                    switch (filter)
                    {
                        case 1: value += a; break;
                        case 2: value += b; break;
                        case 3: value += (a + b) / 2; break;
                        case 4: value += Paeth(a, b, c); break;
                    }

                    output[y * stride + x] = (byte)value;
                }
            }

            return output;
        }

        private static int Paeth(int a, int b, int c)
        {
            int p = a + b - c, pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
            return pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
        }
    }
}
