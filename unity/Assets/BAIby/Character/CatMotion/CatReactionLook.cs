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
    // program (coats, and the lists in face.cjs). The Persians and Norwegian Forest cats are not in that pack: GPT drew a few
    // small pictures of theirs by hand (art/pet-wish-five), and they are made to look like those here.
    internal sealed class CatReactionLook
    {
        // What the cats of a breed have in common. A cat with something of its own has a shape of its own.
        internal sealed class Shape
        {
            // The marks, how wide the body is, and the tail.
            public CatPattern Pattern;
            public float Build, TailWidth;
            public int Ink = 0x43241c;
            // A long coat reaches past the cheeks where the head is cut out, a plush one more so.
            public bool LongFur, Plush;
            // The fur of the very longest coats: the ruff that hangs down over the chest and the tail are cut out of the portrait
            // like the head, and the body gets a shaggy edge, which stands off this far.
            public Cuts Grown, Young;
            public float Shag;
            public bool TailInFront;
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

        // The lines a long coat's portrait is cut along, measured from the middle of its face and its chin.
        internal sealed class Cuts
        {
            // Round the head and under the ruff; and between the two, under the cheeks from the right to the left.
            public PaintPath Ruff, Cheeks;
            // Round the tail, from the place where it lies on the floor beside the paws.
            public PaintPath Tail;
            // Where the tail comes out of the body, and how far to the sides the ruff goes.
            public float RootX, RootY, Wide;
            // Whether the tail lies over one side of the ruff, which is then made up from the other side.
            public bool Hidden;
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
        private static Shape Forest => new Shape { Pattern = CatPattern.Forest, Build = .84f, LongFur = true, Head = .9f,
            Grown = ForestGrown, Young = ForestYoung, Shag = 11, Chin = 3,
            Cut = CatEyeCut.Sharp, EyeSize = 1.02f, Slant = .36f, Lift = .5f, Brow = .26f, Scowl = CatScowl.Pout, MouthWidth = .7f, Vigor = .9f };
        private static Shape Persian => new Shape { Pattern = CatPattern.Mane, Build = .99f, LongFur = true, Plush = true,
            Grown = PersianGrown, Young = PersianYoung, Shag = 15, TailInFront = true, Chin = 5,
            Cut = CatEyeCut.Round, Slant = .33f, Lift = .597f, Brow = .2f, SoftBrows = true, PupilAcross = .63f, PupilDown = .54f,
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

        private static readonly Cuts ForestGrown = new Cuts
        {
            Ruff = PaintPath.Of(
                "M110 -130 L110 -3 L45.3 3 L44.9 6.5 L43.1 9.6 L40.5 7.6 L40.5 14 L38.4 22.6 L35.5 19 L34.1 17.6 L34.1 22.5 " +
                "L31.7 30.4 L23.9 36.9 L22.9 35.6 L20.9 38.2 L13.9 45.2 L10.5 48.6 L8.9 54 L8.2 60 L4.3 69.6 L0.3 75.4 L-2.1 68 " +
                "L-3.9 59.4 L-6.7 52 L-8.5 45.4 L-13.9 42.9 L-19.5 38 L-22.7 36.9 L-30.3 34.4 L-35.7 27.8 L-36.5 21.4 L-41.1 23.4 " +
                "L-48.1 21.9 L-51.7 17.6 L-110 17.6 L-110 -130Z"),
            Cheeks = PaintPath.Of(
                "M44.5 -3 Q36 -1 29 3 Q27 1 26 0 Q20 3 13 6 Q12 3 11 2 Q5 4 0 7 Q-4 4 -10 2.5 Q-13 5 -17 7 Q-19 3 -22 1 " +
                "Q-27 3 -33 4 Q-36 0 -48.5 -4"),
            Tail = PaintPath.Of(
                "M24.5 100.5 Q22.5 96 20.8 92.5 Q19.2 89 19 85.5 Q18.9 82 19.6 78 Q20.3 74 21.9 69.8 Q23.5 65.5 24.9 62 " +
                "Q26.3 58.5 26.9 55.2 Q27.5 52 28.5 49 Q29.5 46 29.5 40 Q29.5 34 31.2 30.2 Q33 26.5 35.8 23.8 Q38.6 21 39.8 17.5 " +
                "Q41 14 42.8 9.2 Q44.6 4.4 47 3.4 L88.9 1 L88.9 108 L42 108 Q28 107 24.5 100.5Z"),
            RootX = 38, RootY = 20, Wide = 40,
        };

        private static readonly Cuts ForestYoung = new Cuts
        {
            Ruff = PaintPath.Of(
                "M110 -130 L110 -0.5 L43 1.5 L42 5.5 L40.4 7.1 L36.6 5.9 L36.6 11.5 L34.9 19.1 L31 15.3 L30.8 20.1 L28.6 25.3 " +
                "L22.8 28.5 L21.6 27.5 L19.8 30.7 L13 35.7 L11.4 37.5 L10.6 42.1 L8.8 47.9 L4.8 54.3 L0.8 58.7 L-1.4 53.1 " +
                "L-3 47.3 L-5.8 41.1 L-9.4 32.9 L-18.8 29.5 L-20.4 28.1 L-28.8 24.5 L-31.1 17.9 L-31.1 16.1 L-39 17.5 L-42.8 14.5 " +
                "L-110 14.5 L-110 -130Z"),
            Cheeks = PaintPath.Of(
                "M41.5 -3 Q34 -1 27 3.5 Q25 1 24 0 Q18 4 12 6.5 Q11 4 10 3 Q5 5 0 8 Q-4 5 -9 3 Q-12 5.5 -16 7 Q-18 4 -20 1.5 " +
                "Q-25 4 -31 4.5 Q-34 1 -43 -1"),
            Tail = PaintPath.Of(
                "M21.5 76 Q19.4 72 18.2 69.3 Q17 66.5 17.3 64.2 Q17.6 62 19 58 Q20.4 54 21.8 50 Q23.2 46 23.7 43.8 " +
                "Q24.2 41.5 24.8 39 Q25.4 36.5 26 34 Q26.6 31.5 27.1 28.5 Q27.6 25.5 29.3 23.5 Q31 21.5 33.3 20.1 " +
                "Q35.6 18.6 36.3 15.3 Q37 12 39.3 8.7 Q41.6 5.4 44 4.6 L81 1.5 L81 83.5 L38 83.5 Q25 82.5 21.5 76Z"),
            RootX = 35, RootY = 17, Wide = 33,
        };

        private static readonly Cuts PersianGrown = new Cuts
        {
            Ruff = PaintPath.Of(
                "M110 -130 L110 18.5 L64.5 19.5 L61.5 24.9 L58.3 26.1 L56.7 30.3 L46.3 37.5 L43.7 40.3 L33.9 45.9 L21.9 47.7 " +
                "L16.3 51.9 L10.7 57.9 L2.3 66.1 L-1.5 59.9 L-3.5 53.9 L-9.3 49.5 L-16.1 48.5 L-26.1 47.9 L-35.1 43.4 L-42.1 40.5 " +
                "L-46.5 36.5 L-50.1 32.7 L-56.1 30.3 L-60.6 30.5 L-65.5 26.5 L-69.3 23.9 L-73.1 23.9 L-76.5 21.5 L-110 19.5 " +
                "L-110 -130Z"),
            Cheeks = PaintPath.Of(
                "M60 -8 Q58 0 49 3.5 Q36 6 22 1 Q14 4 9 9 Q6 5 2 4 Q0 8 -4 11 Q-6 6 -11 3.5 Q-16 8 -21 9 Q-20 5 -19 3 " +
                "Q-28 7 -36 6.5 Q-42 9 -50 9 Q-60 5 -66 -4.5"),
            Tail = PaintPath.Of(
                "M-23.7 98.1 Q-19.9 94.5 -18.4 91.8 Q-16.9 89.1 -16.6 83.8 Q-16.3 78.5 -17.4 73.5 Q-18.5 68.5 -20.5 65 " +
                "Q-22.5 61.5 -24.8 58.5 Q-27.1 55.5 -30.4 53.4 Q-33.6 51.3 -39.5 49.5 L-39.8 48.6 Q-42.1 42.1 -44.6 39.1 " +
                "Q-47.1 36.1 -50.4 34.1 Q-53.6 32.1 -57.4 31.2 Q-61.1 30.3 -66.5 29 Q-72 27.6 -76.2 30 Q-80.4 32.4 -83.7 37 " +
                "L-101.1 38 L-101.1 101.5 L-26.1 101.5Z"),
            RootX = -58, RootY = 36, Wide = 66,
        };

        private static readonly Cuts PersianYoung = new Cuts
        {
            Ruff = PaintPath.Of(
                "M110 -130 L110 9.5 L63.3 9.5 L60.5 13.1 L59.1 16.7 L54.1 18.5 L53.7 22.9 L50.1 29.4 L42.6 32.7 L38.5 37.4 " +
                "L29.9 39.5 L26.5 41.7 L19.1 42.7 L14.1 46.9 L6.9 55.4 L2.1 48.9 L-1.3 44.4 L-8.1 42.5 L-19.1 42.7 L-26.5 41.7 " +
                "L-29.9 39.5 L-38.5 37.4 L-42.6 32.7 L-50.1 29.4 L-53.7 22.9 L-54.1 18.5 L-59.1 16.7 L-62.1 12.3 L-66.1 11.5 " +
                "L-71.1 14.9 L-74.5 13.9 L-110 12.5 L-110 -130Z"),
            Cheeks = PaintPath.Of(
                "M59.5 -6.5 Q57 1 48 3 Q36 7 23 3 Q16 5 10 10 Q7 6 3 4 Q1 8 -3 11 Q-5 6 -9 4 Q-14 8 -19 10 Q-18 8 -17 7 " +
                "Q-26 12 -36 10.5 Q-42 11 -52 11 Q-61 8 -65 -1"),
            Tail = PaintPath.Of(
                "M-18.7 71.7 Q-16.1 69.5 -14.7 67.3 Q-13.2 65.1 -12.7 61.3 Q-12.2 57.5 -12.9 53.8 Q-13.7 50.1 -15.1 47 " +
                "Q-16.5 43.9 -18.3 41.2 Q-20.1 38.5 -22.6 35.9 Q-25.1 33.3 -28.4 31.7 Q-31.7 30.1 -37.7 29.3 L-38.1 28.4 " +
                "Q-40.9 20.5 -43 17.8 Q-45.1 15.1 -47.9 13.7 Q-50.7 12.3 -54.4 11.8 Q-58.1 11.3 -61.6 11.9 Q-65.1 12.5 -68 14.2 " +
                "Q-70.9 16 -73.7 18.5 Q-76.4 21 -80 27 L-92 30 L-92 75.5 L-20.1 75.5Z"),
            RootX = -52, RootY = 18, Wide = 60, Hidden = true,
        };

        // Every design: its shape, and the colours of its fur, marks, bib, paws, tail and irises, measured on its portrait. A shaggy
        // coat has a line and a shade of its own too.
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
                ["NorwegianForestCat/Brown"] = (() => Forest, "cf8348 673a24 fbe8cf fdeeda 7e4629 a9c93c 391504 6b2c10"),
                ["NorwegianForestCat/Red"] = (() => Forest, "f0903f b54e1a fde6c4 fdeed9 cb5a22 a9c93c 4b1b05 9c3206"),
                ["NorwegianForestCat/Silver"] = (() => Forest, "b4ada9 584a48 f6ecdf f8f0e6 75686a a9c93c 3a190c 5f4a4c"),
                ["Persian/Black"] = (() => Persian, "47393d 2c2325 5a4a4e 4c3e42 47393d d0702a 2a1a1c 150710"),
                ["Persian/Blue"] = (() => Persian, "6c7797 4a5371 7d8aa8 6f7a9a 6c7797 d0702a 4a2016 1c1a30"),
                ["Persian/Cream"] = (() => Persian, "f8cb7c c98747 fddc9b fad186 f5c070 d0702a 5b2309 c46a28"),
                ["Persian/White"] = (() => Persian, "faeadb e0b899 fff6ec fdf0e3 f6dfca dc8634 5b2309 db8348"),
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
        // The outline, and what the fur turns to in the shade.
        public Tint Ink { get; private set; }
        public Tint Shade { get; private set; }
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
            look.Ink = c.Length > 6 ? c[6] : Tint.Of(white ? 0x887372 : id == "DomesticShorthair/Cream" ? 0x785134 : look.Body.Ink);
            look.Shade = c.Length > 7 ? c[7] : look.Ink;
            return look;
        }
    }
}
