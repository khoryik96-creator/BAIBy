using System;
using System.Collections.Generic;
using System.Globalization;

namespace BAIby.Character
{
    // The marks on a cat's body in the reactions.
    internal enum CatPattern { Plain, Spots, Patches, Heart, Swirls, Forest, Bib, Bars, Bobtail, Mane, Points, Mask, Folds, Tortie }

    // The cut of an angry cat's eyes, and the face it pulls.
    internal enum CatEyeCut { Plain, Round, Flat, Sharp, Narrow }

    internal enum CatScowl { Hiss, Pout, Snarl, Wavy, Fangs }

    // How a cat is drawn in the reactions: the colours and shape of its body and of its angry face, from the tables of GPT's
    // program (coats, and the lists in face.cjs). The Persians and Norwegian Forest cats are not in that pack; theirs were
    // added here in the same way.
    internal sealed class CatReactionLook
    {
        // What the cats of a breed have in common. A cat with something of its own has a shape of its own.
        internal sealed class Shape
        {
            // The marks, how wide the body is, and the tail.
            public CatPattern Pattern;
            public float Build, TailWidth;
            public int Ink = 0x43241c;
            // A long coat reaches past the cheeks where the head is cut out, a plush one more so. A round face goes over into the
            // fur of its neck.
            public bool LongFur, Plush, RoundFace;
            // How large the head is drawn beside the other breeds' (taller ears need more room).
            public float Head = 1;
            // How far the cut lies under the chin.
            public float Chin;
            // The angry eyes: their cut, size, slant and lift, how far the brows show (soft ones always do), what is added to
            // the lower lid, how uneven the eyes are, and whether they shut to a line as the paw lands.
            public CatEyeCut Cut;
            public float EyeSize = 1, Slant, Lift, Brow, Under, Skew = .028f, RightLid;
            public bool SoftBrows, Squints;
            // The pupils' size and the light in them.
            public float PupilAcross = .56f, PupilDown = .51f, ShineAcross = .15f, ShineDown = .15f;
            // The mouth, how wide it is and how lively the face moves.
            public CatScowl Scowl;
            public float MouthWidth, Vigor;
            // A small face gets its nose drawn; calm brows and a wide smile take more covering up. The mouth of a dark face shows
            // a pale line.
            public bool SmallFace, Brows, WideSmile, WideMuzzle, DarkFace;
        }

        private static Shape Bengal => new Shape { Pattern = CatPattern.Spots, Build = .72f, TailWidth = 53, Cut = CatEyeCut.Sharp,
            Squints = true, EyeSize = 1.02f, Slant = .39f, Lift = .46f, Brow = .28f, Scowl = CatScowl.Hiss, MouthWidth = .81f, Vigor = .95f };
        private static Shape British => new Shape { Pattern = CatPattern.Plain, Build = .97f, TailWidth = 88, Ink = 0x39272b, Plush = true,
            Chin = 6, Cut = CatEyeCut.Round, EyeSize = .98f, Slant = .31f, Lift = .607f, Brow = .16f, SoftBrows = true, PupilAcross = .63f,
            PupilDown = .54f, ShineAcross = .204f, ShineDown = .23f, Scowl = CatScowl.Pout, MouthWidth = .71f, Vigor = .6f };
        private static Shape Calico(float skew) => new Shape { Pattern = CatPattern.Patches, Build = .76f, TailWidth = 62, Skew = skew,
            EyeSize = .98f, Slant = .3f, Lift = .61f, Brow = .36f, Scowl = CatScowl.Snarl, MouthWidth = .66f, Vigor = .85f };
        private static Shape Domestic => new Shape { Pattern = CatPattern.Heart, Build = .64f, TailWidth = 47, Ink = 0x39272b, SmallFace = true,
            Brows = true, WideMuzzle = true, Cut = CatEyeCut.Flat, EyeSize = 1.09f, Slant = .32f, Lift = .63f, Brow = .35f, Scowl = CatScowl.Wavy,
            MouthWidth = 1.04f, Vigor = .83f };
        private static Shape Coon => new Shape { Pattern = CatPattern.Swirls, Build = .84f, TailWidth = 100, LongFur = true, Chin = 3,
            Cut = CatEyeCut.Flat, EyeSize = 1.05f, Slant = .39f, Lift = .255f, Brow = .22f, Under = -.075f, Squints = true,
            PupilAcross = .54f, PupilDown = .43f, Scowl = CatScowl.Fangs, MouthWidth = .94f, Vigor = .92f };
        private static Shape Forest => new Shape { Pattern = CatPattern.Forest, Build = .84f, TailWidth = 100, LongFur = true, Head = .9f, Chin = 3,
            Cut = CatEyeCut.Sharp, EyeSize = 1.02f, Slant = .36f, Lift = .5f, Brow = .26f, Squints = true, Scowl = CatScowl.Fangs,
            MouthWidth = .84f, Vigor = .9f };
        private static Shape Persian => new Shape { Pattern = CatPattern.Mane, Build = .99f, TailWidth = 106, LongFur = true, Plush = true,
            RoundFace = true, Chin = 5, Cut = CatEyeCut.Round, Slant = .33f, Lift = .597f, Brow = .2f, SoftBrows = true, PupilAcross = .63f, PupilDown = .54f,
            ShineAcross = .204f, ShineDown = .23f, Scowl = CatScowl.Pout, MouthWidth = .74f, Vigor = .62f };
        private static Shape Ragdoll => new Shape { Pattern = CatPattern.Points, Build = .89f, TailWidth = 97, LongFur = true, Chin = 3,
            Cut = CatEyeCut.Round, Slant = .41f, Lift = .677f, Brow = .27f, SoftBrows = true, RightLid = .105f, PupilAcross = .63f,
            PupilDown = .54f, ShineAcross = .204f, ShineDown = .23f, Scowl = CatScowl.Wavy, MouthWidth = .7f, Vigor = .85f };
        private static Shape Russian => new Shape { Pattern = CatPattern.Plain, Build = .61f, TailWidth = 39, Ink = 0x39272b,
            Cut = CatEyeCut.Narrow, EyeSize = .99f, Slant = .37f, Lift = .46f, Brow = .21f, Scowl = CatScowl.Snarl, MouthWidth = .74f,
            Vigor = .85f };
        private static Shape Siamese => new Shape { Pattern = CatPattern.Mask, Build = .61f, TailWidth = 39, Ink = 0x39272b, Chin = 1.5f,
            Cut = CatEyeCut.Narrow, EyeSize = 1.12f, Slant = .35f, Lift = .42f, Brow = .15f, Scowl = CatScowl.Hiss, MouthWidth = .83f,
            Vigor = .95f };
        private static Shape Sphynx => new Shape { Pattern = CatPattern.Folds, Build = .62f, TailWidth = 33, Ink = 0x39272b,
            Cut = CatEyeCut.Round, EyeSize = 1.01f, Slant = .31f, Lift = .58f, Brow = .31f, Scowl = CatScowl.Wavy, MouthWidth = .69f,
            Vigor = .77f };
        private static Shape Tabby => new Shape { Pattern = CatPattern.Bars, Build = .66f, TailWidth = 47, Cut = CatEyeCut.Sharp,
            EyeSize = 1.03f, Slant = .4f, Lift = .56f, Brow = .24f, Scowl = CatScowl.Snarl, MouthWidth = .79f, Vigor = .96f };
        private static Shape Tuxedo => new Shape { Pattern = CatPattern.Bib, Build = .77f, TailWidth = 65, DarkFace = true,
            Cut = CatEyeCut.Flat, EyeSize = 1.03f, Slant = .195f, Lift = .395f, Brow = .23f, Under = -.075f, PupilAcross = .54f,
            PupilDown = .43f, Scowl = CatScowl.Pout, MouthWidth = .87f, Vigor = .72f };
        private static Shape Bara => new Shape { Pattern = CatPattern.Tortie, Build = 1, TailWidth = 95, WideMuzzle = true,
            Cut = CatEyeCut.Flat, EyeSize = .99f, Slant = .26f, Lift = .355f, Brow = .28f, Under = -.075f, Skew = .115f, PupilAcross = .54f,
            PupilDown = .43f, Scowl = CatScowl.Pout, MouthWidth = .92f, Vigor = .58f };
        private static Shape Biskut => new Shape { Pattern = CatPattern.Bars, Build = .9f, TailWidth = 64, WideSmile = true,
            Cut = CatEyeCut.Sharp, EyeSize = 1.05f, Slant = .35f, Lift = .55f, Brow = .23f, Squints = true, Scowl = CatScowl.Snarl,
            MouthWidth = .77f, Vigor = .94f };
        private static Shape Oyen => new Shape { Pattern = CatPattern.Bars, Build = 1, TailWidth = 78, WideSmile = true, EyeSize = 1.03f,
            Slant = .39f, Lift = .5f, Brow = .28f, Scowl = CatScowl.Hiss, MouthWidth = .9f, Vigor = .98f };
        private static Shape OyenLean => new Shape { Pattern = CatPattern.Bars, Build = .8f, TailWidth = 61, WideSmile = true,
            Cut = CatEyeCut.Sharp, EyeSize = 1.03f, Slant = .36f, Lift = .55f, Brow = .28f, Squints = true, Scowl = CatScowl.Fangs,
            MouthWidth = .82f, Vigor = 1 };
        private static Shape Susu => new Shape { Pattern = CatPattern.Bobtail, Build = .72f, TailWidth = 58, Brows = true, Cut = CatEyeCut.Round,
            EyeSize = .97f, Slant = .32f, Lift = .597f, Brow = .27f, PupilAcross = .63f, PupilDown = .54f, ShineAcross = .204f,
            ShineDown = .23f, Scowl = CatScowl.Wavy, MouthWidth = .83f, Vigor = .79f };

        // Every design: its shape, and the colours of its fur, marks, bib, paws, tail and irises, measured on its portrait.
        private static readonly Dictionary<string, (Func<Shape> Shape, string Colours)> Designs =
            new Dictionary<string, (Func<Shape>, string)>
            {
                ["Bengal/Brown"] = (() => Bengal, "c48b5a 5a3a27 f7e6c8 f8e8d0 c48b5a de9244"),
                ["Bengal/Golden"] = (() => Bengal, "ec9c4c 6d3418 fbe4c8 fde3c6 ec9c4c e99426"),
                ["Bengal/Silver"] = (() => Bengal, "b9bcc9 55525e eef0f4 f0f1f5 b9bcc9 dd9a4e"),
                ["BritishShorthair/Blue"] = (() => British, "968b94 6d6269 a0959d 9a8f97 968b94 e9a748"),
                ["BritishShorthair/Cream"] = (() => British, "e6c89b ac8a62 f1d9b1 ecd0a4 e6c89b eaae51"),
                ["BritishShorthair/Silver"] = (() => British, "bcbec4 868a91 c8cad0 c2c4ca b6b8be df9f4c"),
                ["Calico/Cream"] = (() => Calico(.028f), "f9e8d8 9b8189 fdf0e4 fdf0e4 e9b98c dcb341"),
                ["Calico/Tricolor"] = (() => Calico(.115f), "fae7d6 45332e fdf0e4 fdf0e4 dc8442 f4c865"),
                ["DomesticShorthair/Black"] = (() => Domestic, "535160 393844 535160 dccfc2 535160 bcc679"),
                ["DomesticShorthair/Cream"] = (() => Domestic, "e7cda8 c3a27f e9d0ac e9decf e7cda8 b19c52"),
                ["DomesticShorthair/Ginger"] = (() => Domestic, "db9156 b06c42 dd955b e3d4c4 db9156 c79346"),
                ["DomesticShorthair/Gray"] = (() => Domestic, "716c6d 4a4546 716c6d dccfc2 716c6d bdcd79"),
                ["DomesticShorthair/White"] = (() => Domestic, "e5e3e5 d0c4bd eae8ea e4dcd4 e3e1e3 a88246"),
                ["MaineCoon/Brown"] = (() => Coon, "c18a6c 6a3c2b f9dcc0 fde3cb 8e4c39 d99a52"),
                ["MaineCoon/Red"] = (() => Coon, "dd8a5a a04d2a fbdab4 fde4c8 b44f2a d99250"),
                ["MaineCoon/Silver"] = (() => Coon, "b1a8ae 5f5864 f0f1f5 f1f2f6 7c7581 e7ae61"),
                ["NorwegianForestCat/Brown"] = (() => Forest, "cf8348 673a24 fbe8cf fdeeda 7e4629 a9c93c"),
                ["NorwegianForestCat/Red"] = (() => Forest, "f0903f b54e1a fde6c4 fdeed9 cb5a22 a9c93c"),
                ["NorwegianForestCat/Silver"] = (() => Forest, "b4ada9 584a48 f6ecdf f8f0e6 75686a a9c93c"),
                ["Persian/Black"] = (() => Persian, "47393d 2c2325 5a4a4e 4c3e42 47393d d0702a"),
                ["Persian/Blue"] = (() => Persian, "6c7797 4a5371 7d8aa8 6f7a9a 6c7797 d0702a"),
                ["Persian/Cream"] = (() => Persian, "f8cb7c c98747 fddc9b fad186 f5c070 d0702a"),
                ["Persian/White"] = (() => Persian, "faeadb e0b899 fff6ec fdf0e3 f6dfca dc8634"),
                ["Ragdoll/Blue"] = (() => Ragdoll, "f0f1f3 58607a fbfaf8 fbfaf8 626a86 5fc5ed"),
                ["Ragdoll/Lilac"] = (() => Ragdoll, "f4eaeb 87707f fbf4f3 fefafa 8a7181 73c6ec"),
                ["Ragdoll/Seal"] = (() => Ragdoll, "f8e0cc 5c382a fef0e1 fdf6ec 583528 51c2ed"),
                ["RussianBlue/Blue"] = (() => Russian, "8e94a7 646a7c aeb3c2 8e93a6 858b9e a4ce56"),
                ["Siamese/Blue"] = (() => Siamese, "e5e8ee 4e5064 f3f4f6 4a4c60 50526a 71d6fa"),
                ["Siamese/Lilac"] = (() => Siamese, "f0e5e9 7a6070 fbf4f5 765d6d 7a6070 75cdf2"),
                ["Siamese/Seal"] = (() => Siamese, "f5d8be 4c2c21 fbe8d3 49291f 4a2b20 54c8f0"),
                ["Sphynx/Black"] = (() => Sphynx, "86747e 5c4952 93828b 87757f 806e78 e99e43"),
                ["Sphynx/Cream"] = (() => Sphynx, "f8c7b1 c3856c fbd6c5 f7c3ac f0b69f e6a347"),
                ["Sphynx/Gray"] = (() => Sphynx, "c5b8c0 93818b d3c7ce c5b7bf bfb1b9 eba856"),
                ["Street/Bara"] = (() => Bara, "9a8a8b f2bc96 f8dac6 9f8f90 998989 9db170"),
                ["Street/Biskut"] = (() => Biskut, "b27b59 4e3326 f4cda9 f6dabf b27b59 9aa846"),
                ["Street/Oyen"] = (() => Oyen, "fa9932 b04e1d fbcf9a fa9932 fa9932 e59135"),
                ["Street/OyenLean"] = (() => OyenLean, "fa922a ab4a15 fbcf9a fa932b fa922a e99e31"),
                ["Street/Susu"] = (() => Susu, "fcefe5 695650 fdf3ea fdf3ea 5c4c49 94bba3"),
                ["Tabby/Brown"] = (() => Tabby, "ec9f57 6a3a22 fbd9ad ea9d56 ea9d56 bcc765"),
                ["Tabby/Ginger"] = (() => Tabby, "f0b579 ad673d fcdfb6 eeb177 eeb177 bcc765"),
                ["Tabby/Silver"] = (() => Tabby, "c4c8d1 55464a eef0f4 c8cbd4 c4c8d1 bcc765"),
                ["Tuxedo/Black"] = (() => Tuxedo, "463839 2b2022 faf0e7 fbf2ea 433536 dcb959"),
                ["Tuxedo/Gray"] = (() => Tuxedo, "757079 4d484f faf0e8 fbf2ea 6c6770 dfc051"),
            };

        public Shape Body { get; private set; }
        public Tint Fur { get; private set; }
        public Tint Mark { get; private set; }
        public Tint Bib { get; private set; }
        public Tint Paw { get; private set; }
        public Tint Tail { get; private set; }
        public Tint Iris { get; private set; }
        public Tint Ink { get; private set; }
        // The heart on the chest, and the nose of a small face.
        public Tint Heart { get; private set; }
        public Tint Nose { get; private set; }
        // Turns the colours of its fur, and of the light and shade on it, into a palette's; null for a coat of its own.
        public Func<Tint, Tint> Dye { get; private set; }

        public static IEnumerable<string> Ids => Designs.Keys;

        // How a design (Breed/Coat, as in the motion art's catalog) is drawn, or null for one that has no reactions.
        public static CatReactionLook For(string id, Func<Tint, Tint> dye = null)
        {
            if (id == null || !Designs.TryGetValue(id, out var design))
                return null;
            var c = Array.ConvertAll(design.Colours.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries),
                x => Tint.Of(int.Parse(x, NumberStyles.HexNumber, CultureInfo.InvariantCulture)));
            var white = id == "DomesticShorthair/White";
            var look = new CatReactionLook
            {
                Body = design.Shape(), Fur = c[0], Mark = c[1], Bib = c[2], Paw = c[3], Tail = c[4], Iris = c[5], Dye = dye,
                Heart = Tint.Of(white ? 0xc5b5ad : 0xf8e8d7),
                Nose = Tint.Of(id == "DomesticShorthair/Black" ? 0xb47573 : 0x6a4036),
            };
            look.Ink = Tint.Of(white ? 0x887372 : id == "DomesticShorthair/Cream" ? 0x785134 : look.Body.Ink);
            return look;
        }
    }
}
