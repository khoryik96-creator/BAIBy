using System;
using System.Collections.Generic;
using System.Globalization;
using BAIby.Simulation.Pets;

namespace BAIby.Character
{
    // The list of where the cats' faces lie in their portraits (Resources/BAIby/CatMotion/ReactionFaces.txt, which says what the
    // numbers are). A cat with no line of its own has no reactions.
    internal static class CatReactionFaces
    {
        public const string Path = "BAIby/CatMotion/ReactionFaces";

        // `design` is Breed/Coat, or a street cat's own name (Street/Oyen).
        public static string Key(string design, CoatState fur, PetStage stage) => design + "/" + fur + "/" + stage;

        public static Dictionary<string, CatReactionFace.Marks> Parse(string text)
        {
            var faces = new Dictionary<string, CatReactionFace.Marks>(StringComparer.Ordinal);
            foreach (var raw in (text ?? string.Empty).Split('\n'))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line[0] == '#')
                    continue;
                var parts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length != 12 && parts.Length != 16 && parts.Length != 20)
                    throw new FormatException("A cat's face takes 11, 15 or 19 numbers: " + line);
                var n = new float[19];
                for (var i = 1; i < parts.Length; i++)
                    if (!float.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out n[i - 1]))
                        throw new FormatException("Not a number in: " + line);
                if (!(n[0] < n[2] && n[6] > n[5] && n[5] > n[1] && n[7] > 0 && n[8] > 0))
                    throw new FormatException("A face has a left and a right eye above its nose, and the nose above its chin: " + line);
                faces[parts[0]] = new CatReactionFace.Marks
                {
                    LeftX = n[0], LeftY = n[1], RightX = n[2], RightY = n[3], NoseX = n[4], NoseY = n[5], Chin = n[6], Eye = n[7],
                    Pixel = n[8], Left = n[9], Top = n[10],
                    NeckLeftX = n[11], NeckLeftY = n[12], NeckRightX = n[13], NeckRightY = n[14],
                    TailTopX = n[15], TailTopY = n[16], TailX = n[17], TailY = n[18],
                };
            }

            return faces;
        }
    }
}
