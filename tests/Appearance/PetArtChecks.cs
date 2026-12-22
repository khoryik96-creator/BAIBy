using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using BAIby.Character;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

namespace BAIby.Tests.Appearance
{
    // The cat, hamster, dog, fish and rabbit layouts, palettes and compositing (tools/pets/README.md), checked against the
    // shipped art.
    internal static class PetArtChecks
    {
        private static readonly string CatFolder = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..",
            "unity", "Assets", "Resources", "BAIby", "Pets", "Cat"));
        private static readonly string HamsterFolder = Path.GetFullPath(Path.Combine(CatFolder, "..", "Hamster"));
        private static readonly string DogFolder = Path.GetFullPath(Path.Combine(CatFolder, "..", "Dog"));
        private static readonly string FishFolder = Path.GetFullPath(Path.Combine(CatFolder, "..", "Fish"));
        private static readonly string RabbitFolder = Path.GetFullPath(Path.Combine(CatFolder, "..", "Rabbit"));
        // Dogs drawn by hand only, with no composed (procedural) art.
        private static readonly PetBreed[] DrawnOnlyDogs =
            { PetBreed.Dachshund, PetBreed.FrenchBulldog, PetBreed.ShihTzu, PetBreed.Pekingese };

        public static void Run(Action<bool, string> check)
        {
            DrawnArt(check);
            Eyes(check);
            Mouths(check);
            GrownOutFaces(check);
            PaletteCoats(check);
            var layout = LoadLayout();
            LayoutCoversEveryCatBreed(layout, check);
            PaletteFollowsTheContract(layout, check);
            ComposesEveryPoseFromTheShippedArt(layout, check);
            CalicoDarkPatchesKeepTheirColor(layout, check);
            InvalidLayoutsAreRejected(check);
            Hamster(LoadLayout(HamsterFolder), check);
            Dog(LoadLayout(DogFolder), check);
            Fish(LoadLayout(FishFolder), check);
            Rabbit(LoadLayout(RabbitFolder), check);
        }

        // Blinks (PetEyes): every listed breed and awake pose has drawings, its two eye boxes sit side by side inside the
        // canvas, and closing the eyes changes only the pixels around them, in either row order.
        private static void Eyes(Action<bool, string> check)
        {
            var root = Path.GetFullPath(Path.Combine(CatFolder, "..", "..", "PetArt"));
            var eyes = PetEyes.Parse(File.ReadAllText(Path.Combine(root, "Eyes.txt")));
            check(eyes.Count >= 70, "eyes are known for most drawn breeds (" + eyes.Count + ")");
            check(eyes.Keys.All(k => !k.StartsWith("Fish/")), "fish have no eyelids, so they never blink");
            var painted12 = new HashSet<string>(eyes.Keys.Take(12)) { "Dog/Poodle/GrownAwake" };
            SideBySide(eyes, check, (pair, check) =>
            {
                var (parts, coats) = PoseOf(root, pair.Key);
                var pose = parts[parts.Length - 1];
                check(pose.EndsWith("Awake") && coats.Length > 0, pair.Key + " is a drawn awake pose");
                if (coats.Length == 0)
                    return false;
                var file = Path.Combine(coats[0], pose + ".bytes");
                var size = Png.Size(file);
                var (left, right) = (pair.Value[0], pair.Value[1]);
                check(left.Right < right.Left && left.Left >= 0 && left.Top >= 0 && right.Right < size.Width &&
                    Math.Max(left.Bottom, right.Bottom) < size.Height, pair.Key + " has a left and a right eye on the canvas");
                if (!painted12.Contains(pair.Key))
                    return false;
                var pixels = Png.Read(file, size.Width, size.Height);
                foreach (var face in (PetEyes.Face[])Enum.GetValues(typeof(PetEyes.Face)))
                foreach (var bottomUp in new[] { false, true })
                {
                    var source = bottomUp ? Flip(pixels, size.Width, size.Height) : pixels;
                    var closed = (byte[])source.Clone();
                    PetEyes.Paint(closed, size.Width, size.Height, pair.Value, bottomUp, face);
                    int inside = 0, outside = 0;
                    for (var y = 0; y < size.Height; y++)
                        for (var x = 0; x < size.Width; x++)
                        {
                            var i = ((bottomUp ? size.Height - 1 - y : y) * size.Width + x) * 4;
                            if (closed[i] == source[i] && closed[i + 1] == source[i + 1] && closed[i + 2] == source[i + 2] &&
                                closed[i + 3] == source[i + 3]) continue;
                            if (Near(left, x, y) || Near(right, x, y)) inside++;
                            else outside++;
                        }
                    check(inside > 0 && outside == 0, pair.Key + " paints a " + face + " face on its eyes and nothing else (" + inside + ", " + outside +
                        (bottomUp ? ", bottom-up)" : ")"));
                }

                return true;
            });

            // Drawings of a pose's eyes closed or for a feeling: each belongs to a pose with known eyes, is its size,
            // matches it everywhere but round the eyes, and faces painted with it change only the eyes, in either row
            // order.
            var faceNames = ((PetEyes.Face[])Enum.GetValues(typeof(PetEyes.Face))).ToDictionary(f => f.ToString());
            var drawnFaces = Directory.GetFiles(root, "*Awake*.bytes", SearchOption.AllDirectories)
                .Where(f => !Path.GetFileName(f).EndsWith("Awake.bytes")).ToArray();
            check(drawnFaces.Count(f => f.EndsWith("Closed.bytes")) >= 26, "some breeds have their eyes drawn closed");
            SideBySide(drawnFaces, check, (file, check) =>
            {
                var coatFolder = Path.GetDirectoryName(file);
                var name = Path.GetFileNameWithoutExtension(file);
                var at = name.IndexOf("Awake", StringComparison.Ordinal) + "Awake".Length;
                var pose = name.Substring(0, at);
                check(faceNames.TryGetValue(name.Substring(at), out var drawnFace), file.Substring(root.Length) + " is drawn for a face");
                var breedFolder = Path.GetDirectoryName(coatFolder);
                var key = PetEyes.Key(Path.GetFileName(Path.GetDirectoryName(breedFolder)), Path.GetFileName(breedFolder), pose);
                var poseFile = Path.Combine(coatFolder, pose + ".bytes");
                check(eyes.ContainsKey(key) && File.Exists(poseFile) && File.Exists(file + ".meta"),
                    file.Substring(root.Length) + " belongs to a pose with known eyes");
                if (!eyes.TryGetValue(key, out var boxes) || !File.Exists(poseFile))
                    return false;
                var size = Png.Size(poseFile);
                check(Png.Size(file) == size, file.Substring(root.Length) + " is its pose's size");
                if (Png.Size(file) != size)
                    return false;
                var pose0 = Png.Read(poseFile, size.Width, size.Height);
                var shut = Png.Read(file, size.Width, size.Height);
                var (left, right) = (boxes[0], boxes[1]);
                var stray = 0;
                for (var y = 0; y < size.Height; y++)
                    for (var x = 0; x < size.Width; x++)
                    {
                        var i = (y * size.Width + x) * 4;
                        if (shut[i + 3] >= 128 && Math.Abs(shut[i] - pose0[i]) + Math.Abs(shut[i + 1] - pose0[i + 1]) +
                            Math.Abs(shut[i + 2] - pose0[i + 2]) > 18 && !Near(left, x, y) && !Near(right, x, y))
                            stray++;
                    }
                check(stray == 0, file.Substring(root.Length) + " changes only the eyes (" + stray + ")");
                foreach (var bottomUp in new[] { false, true })
                {
                    var source = bottomUp ? Flip(pose0, size.Width, size.Height) : pose0;
                    var art = bottomUp ? Flip(shut, size.Width, size.Height) : shut;
                    var all = (PetEyes.Face[])Enum.GetValues(typeof(PetEyes.Face));
                    var painted = drawnFace == PetEyes.Face.Closed
                        ? PetEyes.PaintFaces(source, size.Width, size.Height, boxes, bottomUp, all, art)
                        : PetEyes.PaintFaces(source, size.Width, size.Height, boxes, bottomUp, all, null,
                            new Dictionary<PetEyes.Face, byte[]> { [drawnFace] = art });
                    for (var f = 0; f < all.Length; f++)
                    {
                        int inside = 0, outside = 0;
                        for (var y = 0; y < size.Height; y++)
                            for (var x = 0; x < size.Width; x++)
                            {
                                var i = ((bottomUp ? size.Height - 1 - y : y) * size.Width + x) * 4;
                                if (painted[f][i] == source[i] && painted[f][i + 1] == source[i + 1] &&
                                    painted[f][i + 2] == source[i + 2] && painted[f][i + 3] == source[i + 3]) continue;
                                if (Near(left, x, y) || Near(right, x, y)) inside++;
                                else outside++;
                            }
                        check(inside > 0 && outside == 0, file.Substring(root.Length) + " paints a " + all[f] +
                            " face on its eyes and nothing else (" + inside + ", " + outside + (bottomUp ? ", bottom-up)" : ")"));
                    }
                }

                return true;
            });

            var wrongSize = false;
            try { PetEyes.PaintFaces(new byte[16], 2, 2, null, false, new[] { PetEyes.Face.Closed }, new byte[4]); }
            catch (ArgumentException) { wrongSize = true; }
            check(wrongSize, "a closed-eyes drawing of another size is rejected");

            check(PetEyes.Parse("# none\n\n").Count == 0, "an empty eye list is fine");
            var threw = false;
            try { PetEyes.Parse("Cat/Tabby/GrownAwake 1 2 3"); }
            catch (FormatException) { threw = true; }
            check(threw, "a short eye line is rejected");
            var most = PetEyes.Parse("Hamster/Panda/GrownAwake 1 2 3 4 5 6 7 8 most=1.05");
            check(most["Hamster/Panda/GrownAwake"][0].Most == 1.05 && most["Hamster/Panda/GrownAwake"][1].Most == 1.05,
                "an eye line may say how far its eyes reach");
            threw = false;
            try { PetEyes.Parse("Hamster/Panda/GrownAwake 1 2 3 4 5 6 7 8 most=3"); }
            catch (FormatException) { threw = true; }
            check(threw, "an eye's reach stays near the eye");
            var options = PetEyes.Parse("Dog/Shiba/GrownAwake 1 2 3 4 5 6 7 8 lid=1.5,-0.6,0,-1.6 split brow=10,11,12,13")["Dog/Shiba/GrownAwake"];
            check(options[0].LidSpot && options[0].LidX == 1.5 && options[0].LidY == -.6 && options[1].LidX == 0 && options[1].LidY == -1.6,
                "a lid spot may differ for the right eye");
            check(options[0].Split && options[1].Split, "an eye line may say its eyes sit between two patches");
            check(options[0].BrowX == 10 && options[0].BrowY == 11 && options[1].BrowX == 12 && options[1].BrowY == 13,
                "an eye line may say where its drawn brows are");
            var mirrored = PetEyes.Parse("Dog/Beagle/YoungAwake 1 2 3 4 5 6 7 8 lid=0.3,-1.6")["Dog/Beagle/YoungAwake"];
            check(mirrored[1].LidX == .3 && mirrored[1].LidY == -1.6 && !mirrored[0].Split, "one lid spot serves both eyes");
            check(!mirrored[0].Under && PetEyes.Parse("Dog/Beagle/YoungAwake 1 2 3 4 5 6 7 8 split under")["Dog/Beagle/YoungAwake"][1].Under,
                "an eye line may say a closed eye's lower half takes the fur under it");
            foreach (var bad in new[] { "lid=1", "lid=1,2,3", "lid=9,0", "brow=1,2", "brow=-1,2,3,4", "split split", "under under", "most=1.1 most=1.2", "what" })
            {
                threw = false;
                try { PetEyes.Parse("Dog/Shiba/GrownAwake 1 2 3 4 5 6 7 8 " + bad); }
                catch (FormatException) { threw = true; }
                check(threw, "a bad eye option is rejected: " + bad);
            }
        }

        // A face line's key, split, and the coat folders it covers: "Species/Breed/Pose" is every coat of the breed (in
        // name order), "Species/Breed/Coat/Pose" one coat drawn as a cat of its own (the street cats), and
        // "Species/Breed/Coat/Fur/Pose" one coat grown out.
        private static (string[] Parts, string[] Coats) PoseOf(string root, string key)
        {
            var parts = key.Split('/');
            if (parts.Length < 3 || parts.Length > 5)
                return (parts, new string[0]);
            var breedFolder = Path.Combine(root, parts[0], parts[1]);
            var coats = parts.Length > 3
                ? new[] { Path.Combine(breedFolder, Path.Combine(parts.Skip(2).Take(parts.Length - 3).ToArray())) }.Where(Directory.Exists).ToArray()
                : Directory.Exists(breedFolder)
                    ? Directory.GetDirectories(breedFolder).Where(d => Path.GetFileName(d) != "Wear").OrderBy(d => d).ToArray()
                    : new string[0];
            return (parts, coats);
        }

        // Feeling mouths (PetMouths): every listed breed and awake pose has drawings and known eyes, its mouth and nose
        // sit on the canvas under the eyes, every species with mouths has a drawn mouth for each feeling, and painting
        // one changes only the muzzle, never the nose, in either row order.
        private static void Mouths(Action<bool, string> check)
        {
            var root = Path.GetFullPath(Path.Combine(CatFolder, "..", "..", "PetArt"));
            var mouths = PetMouths.Parse(File.ReadAllText(Path.Combine(root, "Mouths.txt")));
            var eyes = PetEyes.Parse(File.ReadAllText(Path.Combine(root, "Eyes.txt")));
            check(mouths.Count >= 70, "mouths are known for most drawn breeds (" + mouths.Count + ")");
            var faces = ((PetEyes.Face[])Enum.GetValues(typeof(PetEyes.Face))).Where(PetMouths.Shows).ToArray();
            check(faces.Length == 7 && !PetMouths.Shows(PetEyes.Face.Happy) && !PetMouths.Shows(PetEyes.Face.Excited) &&
                !PetMouths.Shows(PetEyes.Face.Closed), "happy, excited and closed faces keep the drawn smile");
            var stickers = new Dictionary<string, byte[]>();
            foreach (var species in mouths.Keys.Select(k => k.Split('/')[0]).Distinct())
                foreach (var face in faces)
                {
                    var file = Path.Combine(root, PetMouths.StickerPath(species, face) + ".bytes");
                    var drawn = File.Exists(file) && Png.Size(file) == (PetMouths.StickerSize, PetMouths.StickerSize);
                    check(drawn, species + " has a drawn " + face + " mouth");
                    if (drawn)
                        stickers[species + "_" + face] = Png.Read(file, PetMouths.StickerSize, PetMouths.StickerSize);
                }

            var painted = 0;
            foreach (var pair in mouths)
            {
                var (parts, coats) = PoseOf(root, pair.Key);
                var spot = pair.Value;
                // A grown-out coat may have a mouth line and no eye line of its own: its eyes are where its breed's are.
                check(eyes.TryGetValue(pair.Key, out var box) ||
                    (parts.Length == 5 && eyes.TryGetValue(PetEyes.Key(parts[0], parts[1], parts[4]), out box)), pair.Key + " has known eyes");
                check(coats.Length > 0, pair.Key + " is a drawn pose");
                if (coats.Length == 0 || box == null)
                    continue;
                var file = Path.Combine(coats[0], parts[parts.Length - 1] + ".bytes");
                var size = Png.Size(file);
                check(spot.Right < size.Width && spot.Bottom < size.Height && spot.Top > Math.Max(box[0].Top, box[1].Top) &&
                    spot.NoseLeft < spot.NoseRight && spot.NoseTop < spot.NoseBottom && spot.NoseLeft >= spot.Left - 20 &&
                    spot.NoseRight <= spot.Right + 20, pair.Key + " has its mouth and nose on the canvas, under its eyes");
                if (painted >= 10 && pair.Key != "Dog/Dalmatian/GrownAwake" && pair.Key != "Dog/Corgi/YoungAwake")
                    continue;
                var pixels = Png.Read(file, size.Width, size.Height);
                foreach (var bottomUp in new[] { false, true })
                {
                    var source = bottomUp ? Flip(pixels, size.Width, size.Height) : pixels;
                    var cover = PetMouths.Prepare(source, size.Width, size.Height, spot, bottomUp, box);
                    check(cover != null, pair.Key + " has fur round its mouth to cover it with");
                    if (cover == null || !stickers.TryGetValue(parts[0] + "_Sad", out var sad))
                        continue;
                    var sadWidth = PetMouths.InkWidth(sad);
                    foreach (var face in new[] { PetEyes.Face.Sad, PetEyes.Face.Scared })
                    {
                        var sticker = stickers[parts[0] + "_" + face];
                        if (bottomUp)
                            sticker = Flip(sticker, PetMouths.StickerSize, PetMouths.StickerSize);
                        var face2 = (byte[])source.Clone();
                        PetMouths.Paint(face2, size.Width, size.Height, spot, cover, sticker, sadWidth, bottomUp);
                        int inside = 0, outside = 0, nose = 0;
                        int w = spot.Right - spot.Left, h = spot.Bottom - spot.Top;
                        for (var y = 0; y < size.Height; y++)
                            for (var x = 0; x < size.Width; x++)
                            {
                                var i = ((bottomUp ? size.Height - 1 - y : y) * size.Width + x) * 4;
                                if (face2[i] == source[i] && face2[i + 1] == source[i + 1] && face2[i + 2] == source[i + 2] &&
                                    face2[i + 3] == source[i + 3]) continue;
                                if (x > spot.NoseLeft + 2 && x < spot.NoseRight - 2 && y > spot.NoseTop + 2 && y < spot.NoseBottom - 3)
                                    nose++;
                                if (x >= spot.Left - w / 2 && x <= spot.Right + w / 2 && y >= spot.NoseTop && y <= spot.Bottom + h)
                                    inside++;
                                else
                                    outside++;
                            }
                        check(inside > 0 && outside == 0 && nose == 0, pair.Key + " paints a " + face + " mouth on its muzzle and leaves its nose (" +
                            inside + ", " + outside + ", " + nose + (bottomUp ? ", bottom-up)" : ")"));
                    }
                }

                painted++;
            }

            // A dark muzzle on a paler face is covered with its own fur, and the cheeks beside it keep theirs.
            var masks = 0;
            foreach (var pair in mouths.Where(m => m.Value.FurX >= 0))
            {
                var (parts, coats) = PoseOf(root, pair.Key);
                var spot = pair.Value;
                if (!eyes.TryGetValue(pair.Key, out var box))
                    box = eyes[PetEyes.Key(parts[0], parts[1], parts[parts.Length - 1])];
                foreach (var coat in coats)
                {
                    var file = Path.Combine(coat, parts[parts.Length - 1] + ".bytes");
                    var size = Png.Size(file);
                    var pixels = Png.Read(file, size.Width, size.Height);
                    var sad = stickers[parts[0] + "_Sad"];
                    var face = (byte[])pixels.Clone();
                    PetMouths.Paint(face, size.Width, size.Height, spot, PetMouths.Prepare(pixels, size.Width, size.Height, spot, false,
                        box), sad, PetMouths.InkWidth(sad), false);
                    double Light(byte[] from, int x, int y)
                    {
                        var i = (y * size.Width + x) * 4;
                        return .299 * from[i] + .587 * from[i + 1] + .114 * from[i + 2];
                    }

                    var limit = Light(pixels, spot.FurX, spot.FurY) + 45;
                    int dark = 0, paled = 0, cheeks = 0, darkened = 0;
                    for (var y = spot.Top; y <= spot.Bottom; y++)
                        for (var x = spot.Left; x <= spot.Right; x++)
                        {
                            double before = Light(pixels, x, y), after = Light(face, x, y);
                            if (before <= limit)
                            {
                                dark++;
                                paled += after > limit ? 1 : 0;
                            }
                            else if (before > limit + 40 && y > spot.Bottom - 15 && (x < spot.Left + 15 || x > spot.Right - 15))
                            {
                                cheeks++;
                                darkened += after <= limit ? 1 : 0;
                            }
                        }
                    var said = pair.Key + " " + Path.GetFileName(coat);
                    check(dark > 2000 && paled < dark / 50, said + " keeps its dark muzzle with a sad mouth (" + paled + " of " + dark + " paled)");
                    check(darkened <= cheeks / 20, said + " keeps the cheeks beside its muzzle (" + darkened + " of " + cheeks + " darkened)");
                    masks++;
                }
            }

            check(masks >= 8, "a dark-masked breed names its muzzle's fur (" + masks + ")");

            check(PetMouths.Parse("# none\n\n").Count == 0, "an empty mouth list is fine");
            var good = PetMouths.Parse("Cat/Tabby/GrownAwake 10 40 50 60 nose=20,20,40,35")["Cat/Tabby/GrownAwake"];
            check(good.Left == 10 && good.Top == 40 && good.Right == 50 && good.Bottom == 60 && good.NoseLeft == 20 && good.NoseTop == 20 &&
                good.NoseRight == 40 && good.NoseBottom == 35 && good.FurX < 0, "a mouth line gives its mouth and nose");
            var masked = PetMouths.Parse("Dog/Boxer/GrownAwake 10 40 50 60 nose=20,20,40,35 fur=30,65")["Dog/Boxer/GrownAwake"];
            check(masked.FurX == 30 && masked.FurY == 65 && masked.NoseBottom == 35, "and may name a spot of the muzzle's own fur");
            foreach (var bad in new[] { "10 40 50", "10 40 50 60", "10 40 50 60 nose=1,2,3", "10 40 50 60 nose=20,20,40,70",
                         "50 40 10 60 nose=20,20,40,35", "-1 40 50 60 nose=20,20,40,35", "10 40 50 60 nose=20,20,40,35 what",
                         "10 40 50 60 nose=20,20,40,35 fur=1", "10 40 50 60 nose=20,20,40,35 fur=-1,2", "10 40 50 60 nose=20,20,40,35 fur=1,2 fur=1,2" })
            {
                var threw = false;
                try { PetMouths.Parse("Cat/Tabby/GrownAwake " + bad); }
                catch (FormatException) { threw = true; }
                check(threw, "a bad mouth line is rejected: " + bad);
            }
        }

        // A grown-out coat (Fluffy, Overgrown) is a drawing of its own, so its face can sit a little elsewhere than on the
        // trimmed drawing: where its line (or its breed's, if it has none) says its eyes and mouth are, it looks like the
        // trimmed drawing does there. Lines are measured by tools/pets/eyes/groomed.py.
        private static void GrownOutFaces(Action<bool, string> check)
        {
            var root = Path.GetFullPath(Path.Combine(CatFolder, "..", "..", "PetArt"));
            var eyes = PetEyes.Parse(File.ReadAllText(Path.Combine(root, "Eyes.txt")));
            var mouths = PetMouths.Parse(File.ReadAllText(Path.Combine(root, "Mouths.txt")));
            var used = SideBySide(eyes.Where(e => e.Key.Split('/').Length < 5), check, (pair, said) =>
            {
                var found = new List<string>();
                var (parts, coats) = PoseOf(root, pair.Key);
                var pose = parts[parts.Length - 1];
                foreach (var coat in coats)
                {
                    Drawing trimmed = null;
                    foreach (var fur in new[] { CoatState.Fluffy, CoatState.Overgrown })
                    {
                        var file = Path.Combine(coat, fur.ToString(), pose + ".bytes");
                        if (!File.Exists(file))
                            continue;
                        trimmed ??= new Drawing(Path.Combine(coat, pose + ".bytes"));
                        var grown = new Drawing(file);
                        var key = PetEyes.Key(parts[0], parts[1] + "/" + Path.GetFileName(coat) + "/" + fur, pose);
                        found.Add(key);
                        var boxes = eyes.TryGetValue(key, out var own) ? own : pair.Value;
                        for (var side = 0; side < 2; side++)
                        {
                            PetEyes.Box from = pair.Value[side], to = boxes[side];
                            var alike = trimmed.Alike(from.Left, from.Top, from.Right, from.Bottom, grown, to.Left, to.Top, to.Right, to.Bottom);
                            said(alike >= .65, key + " has its " + (side == 0 ? "left" : "right") + " eye where its line says (" + alike.ToString("0.00") + ")");
                        }

                        if (mouths.TryGetValue(pair.Key, out var smile))
                        {
                            // Down to the lips: a grown-out pet may have its tongue out where the trimmed one has not.
                            var shown = mouths.TryGetValue(key, out var ownSmile) ? ownSmile : smile;
                            var alike = trimmed.Alike(smile.Left, smile.NoseTop, smile.Right, smile.NoseBottom + 8,
                                grown, shown.Left, shown.NoseTop, shown.Right, shown.NoseBottom + 8);
                            said(alike >= .6, key + " has its nose and mouth where its line says (" + alike.ToString("0.00") + ")");
                        }
                    }
                }

                return found;
            }).SelectMany(found => found).ToHashSet();

            check(used.Count >= 300, "grown-out coats have their own drawings (" + used.Count + ")");
            foreach (var key in eyes.Keys.Concat(mouths.Keys).Where(k => k.Split('/').Length == 5 && !used.Contains(k)))
                check(false, key + " is a grown-out drawing");
        }

        // Runs a slow check for many things at once, and reports what it found in their order.
        private static List<TResult> SideBySide<T, TResult>(IEnumerable<T> things, Action<bool, string> check,
            Func<T, Action<bool, string>, TResult> run)
        {
            var results = things.AsParallel().AsOrdered().Select(thing =>
            {
                var lines = new List<(bool Passed, string Label)>();
                return (Result: run(thing, (passed, label) => lines.Add((passed, label))), Lines: lines);
            }).ToList();
            foreach (var (passed, label) in results.SelectMany(r => r.Lines))
                check(passed, label);
            return results.Select(r => r.Result).ToList();
        }

        // A drawing's brightness, over white paper.
        private sealed class Drawing
        {
            private readonly int width, height;
            private readonly byte[] pixels;

            public Drawing(string file)
            {
                (width, height) = Png.Size(file);
                pixels = Png.Read(file, width, height);
            }

            // How alike a part of this drawing and a part of another are, from -1 to 1 (their correlation), whatever their
            // sizes. A little of what is round the parts is looked at too.
            public double Alike(int left, int top, int right, int bottom, Drawing other, int otherLeft, int otherTop, int otherRight, int otherBottom)
            {
                const int Steps = 32;
                double sa = 0, sb = 0, saa = 0, sbb = 0, sab = 0;
                for (var j = 0; j < Steps; j++)
                    for (var i = 0; i < Steps; i++)
                    {
                        double u = -.15 + 1.3 * i / (Steps - 1), v = -.15 + 1.3 * j / (Steps - 1);
                        var a = At(left + u * (right - left), top + v * (bottom - top));
                        var b = other.At(otherLeft + u * (otherRight - otherLeft), otherTop + v * (otherBottom - otherTop));
                        sa += a;
                        sb += b;
                        saa += a * a;
                        sbb += b * b;
                        sab += a * b;
                    }

                const double N = Steps * Steps;
                return (sab - sa * sb / N) / Math.Sqrt(Math.Max(1e-9, (saa - sa * sa / N) * (sbb - sb * sb / N)));
            }

            private double At(double x, double y)
            {
                var i = (Math.Max(0, Math.Min(height - 1, (int)Math.Round(y))) * width + Math.Max(0, Math.Min(width - 1, (int)Math.Round(x)))) * 4;
                var alpha = pixels[i + 3] / 255.0;
                return (.299 * pixels[i] + .587 * pixels[i + 1] + .114 * pixels[i + 2]) * alpha + 255 * (1 - alpha);
            }
        }

        // Palette coats (PaletteDye): every breed's drawing can be dyed in every palette. The fur takes the palette's
        // colour; its shape, its lines and its eyes stay as drawn, in either row order, and a painted face takes the colour too.
        private static void PaletteCoats(Action<bool, string> check)
        {
            var root = Path.GetFullPath(Path.Combine(CatFolder, "..", "..", "PetArt"));
            var eyes = PetEyes.Parse(File.ReadAllText(Path.Combine(root, "Eyes.txt")));
            var dyedBreeds = SideBySide(PetCatalog.Default.AllBreeds, check, (breed, said) => DyesWell(breed, root, eyes, said)).Count(d => d);
            check(dyedBreeds >= 35, "most breeds are drawn (" + dyedBreeds + ")");
            var some = new byte[16];
            Throws<ArgumentException>(() => PaletteDye.Over(PetBreed.Tabby, new PetCoat[0]), "a breed without coats can't be dyed", check);
            Throws<ArgumentException>(() => PaletteDye.FurLight(new byte[3], PetBreed.Tabby), "a drawing to dye is RGBA", check);
            Throws<ArgumentException>(() => PaletteDye.Dyed(some, 3, 2, PetBreed.Tabby, PetPalette.FallbackCoat(PetCoat.Mint), .8, null, false),
                "a drawing of another size can't be dyed", check);
            Throws<ArgumentException>(() => PaletteDye.DyeFace(new byte[8], some, some, PetBreed.Tabby, PetPalette.FallbackCoat(PetCoat.Mint), .8, false),
                "nor a face of another size", check);
        }

        // Whether the breed is drawn, and if it is, that its drawing dyes well.
        private static bool DyesWell(BreedDefinition breed, string root, Dictionary<string, PetEyes.Box[]> eyes, Action<bool, string> check)
        {
            var over = PaletteDye.Over(breed.Breed, breed.Coats);
            check(breed.Coats.Contains(over), breed.Breed + " is dyed over one of its own coats");
            var file = Path.Combine(root, breed.Species.ToString(), breed.Breed.ToString(), over.ToString(), "YoungAwake.bytes");
            if (!File.Exists(file))
                return false;
            var (width, height) = Png.Size(file);
            var pixels = Png.Read(file, width, height);
            eyes.TryGetValue(PetEyes.Key(breed.Species.ToString(), breed.Breed.ToString(), "YoungAwake"), out var boxes);
            var light = PaletteDye.FurLight(pixels, breed.Breed);
            check(light >= .3 && light <= 1, breed.Breed + " has fur a dye shows on (" + light.ToString("0.00") + ")");

            // What stays as drawn (the lines, and the eyes), and the fur of the coat's own shade, which becomes the palette's
            // colour (paler fur fades to white, and what is pink stays pink).
            List<int> kept = new List<int>(), main = new List<int>();
            for (var y = 0; y < height; y++)
                for (var x = 0; x < width; x++)
                {
                    var i = (y * width + x) * 4;
                    if (pixels[i + 3] < 200)
                        continue;
                    var luma = (.299 * pixels[i] + .587 * pixels[i + 1] + .114 * pixels[i + 2]) / 255;
                    if (luma < .19 || (boxes != null && (Middle(boxes[0], x, y) || Middle(boxes[1], x, y))))
                        kept.Add(i);
                    else if (luma < light + .006 && luma > light - .04 && !Pink(pixels, i) && (boxes == null || (!Near(boxes[0], x, y) && !Near(boxes[1], x, y))))
                        main.Add(i);
                }

            foreach (var palette in Drops.PaletteCoats)
            {
                var colour = PetPalette.FallbackCoat(palette);
                var dyed = PaletteDye.Dyed(pixels, width, height, breed.Breed, colour, light, boxes, false);
                var shape = 0;
                for (var i = 3; i < pixels.Length; i += 4)
                    shape += dyed[i] == pixels[i] ? 0 : 1;
                var changed = kept.Count(i => !Same(dyed, pixels, i));
                var taken = main.Count(i => Math.Abs(dyed[i] - colour.R) + Math.Abs(dyed[i + 1] - colour.G) + Math.Abs(dyed[i + 2] - colour.B) < 60);
                check(shape == 0 && changed == 0, breed.Breed + " in " + palette + " keeps its shape, lines and eyes (" + shape + ", " + changed + ")");
                check(main.Count > 50 && taken > main.Count * .8, breed.Breed + " in " + palette + " has fur of that colour (" + taken + " of " + main.Count + ")");
            }

            var mint = PetPalette.FallbackCoat(PetCoat.Mint);
            var down = PaletteDye.Dyed(pixels, width, height, breed.Breed, mint, light, boxes, false);
            var up = PaletteDye.Dyed(Flip(pixels, width, height), width, height, breed.Breed, mint, light, boxes, true);
            check(Flip(up, width, height).SequenceEqual(down), breed.Breed + " is dyed the same in either row order");
            if (boxes == null)
                return true;
            var closed = (byte[])pixels.Clone();
            PetEyes.Paint(closed, width, height, boxes, false, PetEyes.Face.Closed);
            var painted = (byte[])closed.Clone();
            PaletteDye.DyeFace(painted, pixels, down, breed.Breed, mint, light, false);
            int stray = 0, lid = 0, minted = 0;
            for (var i = 0; i < painted.Length; i += 4)
            {
                if (Same(closed, pixels, i))
                    stray += Same(painted, down, i) && painted[i + 3] == down[i + 3] ? 0 : 1;
                else if ((.299 * closed[i] + .587 * closed[i + 1] + .114 * closed[i + 2]) / 255 is var luma && luma < light + .006 &&
                    luma > light - .1 && !Pink(closed, i))
                {
                    lid++;
                    minted += painted[i + 1] > painted[i] ? 1 : 0;
                }
            }

            check(stray == 0, breed.Breed + " blinks on its dyed drawing (" + stray + ")");
            check(lid == 0 || minted > lid * .8, breed.Breed + " has mint lids in mint (" + minted + " of " + lid + ")");
            return true;
        }

        // An inner ear, a nose or a blush: redder than fur, and not orange.
        private static bool Pink(byte[] pixels, int i)
        {
            int r = pixels[i], g = pixels[i + 1], b = pixels[i + 2];
            return r - g > r * .1 && g - b < (r - g) * .6;
        }

        private static bool Same(byte[] a, byte[] b, int i) => a[i] == b[i] && a[i + 1] == b[i + 1] && a[i + 2] == b[i + 2];

        // Well inside an eye.
        private static bool Middle(PetEyes.Box box, int x, int y)
        {
            double dx = (x - (box.Left + box.Right) / 2.0) / (box.Right - box.Left), dy = (y - (box.Top + box.Bottom) / 2.0) / (box.Bottom - box.Top);
            return dx * dx + dy * dy < .2;
        }

        private static bool Near(PetEyes.Box box, int x, int y)
        {
            double cx = (box.Left + box.Right) / 2.0, cy = (box.Top + box.Bottom) / 2.0;
            double rx = (box.Right - box.Left) / 2.0 * PetEyes.Reach + 4, ry = (box.Bottom - box.Top) / 2.0 * PetEyes.Reach + 4;
            return Math.Abs(x - cx) <= rx && Math.Abs(y - cy) <= ry;
        }

        private static byte[] Flip(byte[] pixels, int width, int height)
        {
            var flipped = new byte[pixels.Length];
            for (var y = 0; y < height; y++)
                Array.Copy(pixels, y * width * 4, flipped, (height - 1 - y) * width * 4, width * 4);
            return flipped;
        }

        // Hand-drawn art (DrawnPetArt, docs/pet-art-spec.md): every catalog coat is drawn in all four poses on its
        // species' canvases; every breed with neck wear has
        // each piece drawn for every pose; laying wear on in an accent colour changes only where the wear is.
        private static void DrawnArt(Action<bool, string> check)
        {
            var root = Path.GetFullPath(Path.Combine(CatFolder, "..", "..", "PetArt"));
            var catalog = PetCatalog.Default;
            var drawn = 0;
            var wearChecked = 0;
            var furDrawn = 0;
            foreach (var species in new[] { Species.Cat, Species.Dog, Species.Fish, Species.Rabbit, Species.Hamster })
            {
                var layout = LoadLayout(Path.GetFullPath(Path.Combine(CatFolder, "..", species.ToString())));
                var offers = catalog.Get(species).Accessories.Where(a => a != PetAccessory.None && a != PetAccessory.TankCastle).ToArray();
                foreach (var breed in catalog.BreedsOf(species))
                {
                    foreach (var coat in breed.Coats)
                    {
                        var folder = Path.Combine(root, species.ToString(), breed.Breed.ToString(), coat.ToString());
                        check(Directory.Exists(folder), "drawn art for " + breed.Breed + " " + coat);
                        if (!Directory.Exists(folder))
                            continue;
                        foreach (var pose in new[] { "YoungAwake", "YoungRest", "GrownAwake", "GrownRest" })
                        {
                            check(layout.TryGetPoseSize(layout.ShownPose(breed.Breed, pose), out var w, out var h), "a canvas for " + pose);
                            var pixels = Png.Read(Path.Combine(folder, pose + ".bytes"), w, h);
                            var visible = 0;
                            for (var k = 3; k < pixels.Length; k += 4)
                                if (pixels[k] > 127) visible++;
                            check(visible > w * h / 12, "a visible " + breed.Breed + " " + coat + " " + pose);
                            drawn++;
                            // A coat that grows out may have Fluffy and Overgrown drawings of the pose on the same canvas.
                            // The pet never looks smaller as its fur grows: each state's outline is at least as wide and tall
                            // as the one before (within 4%; wispy fur can cover less area, so area is not compared).
                            // They ship for every such coat or for none (the game then draws the procedural fringe).
                            if ((species == Species.Cat || species == Species.Dog) && CoatCare.NeedsTrims(breed.Breed))
                            {
                                var before = Outline(pixels, w, h);
                                foreach (var fur in new[] { CoatState.Fluffy, CoatState.Overgrown })
                                {
                                    var furPath = Path.Combine(folder, fur.ToString(), pose + ".bytes");
                                    if (!File.Exists(furPath))
                                        continue;
                                    var size = Outline(Png.Read(furPath, w, h), w, h);
                                    check(size.Width >= before.Width * 0.96 && size.Height >= before.Height * 0.96,
                                        breed.Breed + " " + coat + " " + fur + " " + pose + " is no smaller (" + size + " after " + before + ")");
                                    before = size;
                                    furDrawn++;
                                }
                            }
                            // The street cats have no wear drawn yet (StreetCats.HasWear), so none is offered them.
                            if (coat != breed.Coats[0] && !(breed.Breed == PetBreed.DomesticShorthair) || !StreetCats.HasWear(breed.Breed))
                                continue;
                            foreach (var accessory in offers)
                            {
                                var wearPath = Path.Combine(root, species.ToString(), breed.Breed.ToString(), "Wear", accessory.ToString(), pose + ".bytes");
                                check(File.Exists(wearPath), breed.Breed + " wears a " + accessory + " in " + pose);
                                if (!File.Exists(wearPath))
                                    continue;
                                var wear = Png.Read(wearPath, w, h);
                                var dressed = (byte[])pixels.Clone();
                                var accent = AppearancePalette.OutfitAccent(Outfit.Sky, layout.Reference.Region(3));
                                DrawnPetArt.Wear(dressed, wear, accent);
                                var changed = 0;
                                var outside = 0;
                                for (var k = 0; k < pixels.Length; k += 4)
                                {
                                    var differs = dressed[k] != pixels[k] || dressed[k + 1] != pixels[k + 1] || dressed[k + 2] != pixels[k + 2];
                                    if (differs) changed++;
                                    if (differs && wear[k + 3] == 0) outside++;
                                }

                                check(changed > 0 && outside == 0, breed.Breed + " " + accessory + " shows in " + pose + " and only there");
                                wearChecked++;
                            }
                        }
                    }
                }
            }

            check(drawn == 624, "624 drawn poses (" + drawn + ")");
            check(furDrawn == 0 || furDrawn == 648, "all 648 grown-out fur poses or none (" + furDrawn + ")");
            check(wearChecked > 300, "wear laid on every drawn breed (" + wearChecked + ")");
        }

        // P5: every rabbit breed ships; each composes from the shipped art in every pose with its ears (its markings
        // overlay) and a collar, the Flemish giant on its own larger base, and the Harlequin's half face and bands keep
        // their own dark color. The pen is a habitat the rabbit stands in, its haze slot the scattered hay.
        private static void Rabbit(PetLayout layout, Action<bool, string> check)
        {
            check(layout.YoungScale > 0 && layout.YoungScale < layout.GrownScale, "a young rabbit is drawn smaller than a grown one");
            var pen = layout.Habitat;
            check(pen != null && pen.Swim == 0, "the rabbit stands in its pen");
            check(pen?.Haze != null && pen.Castle == null, "the pen has its scattered hay and no castle");
            if (pen != null)
            {
                foreach (var path in new[] { pen.Back, pen.Front, pen.Haze })
                    check(Png.Read(Path.Combine(RabbitFolder, path + ".bytes"), pen.Width, pen.Height).Length > 0,
                        "the pen layer " + path + " is the declared size");
            }

            check(layout.HasOwnBase(PetBreed.FlemishGiant), "the Flemish giant has its own base");
            check(!layout.HasOwnBase(PetBreed.Dutch), "other rabbits share the base");
            layout.TryGetPoseSize("GrownAwake", out var plainWidth, out var plainHeight);
            layout.TryGetPoseSize("FlemishGiantGrownAwake", out var giantWidth, out var giantHeight);
            check(giantWidth > plainWidth && giantHeight > plainHeight, "the Flemish giant is drawn larger");
            var composer = new PetComposer(layout);
            var loads = new List<string>();
            PetArtSource source = (path, width, height) =>
            {
                loads.Add(path);
                return Png.Read(Path.Combine(RabbitFolder, path + ".bytes"), width, height);
            };
            foreach (var breed in PetCatalog.Default.BreedsOf(Species.Rabbit))
            {
                check(breed.AvailableNow, breed.Breed + " ships with the rabbit");
                foreach (var coat in breed.Coats)
                    check(layout.TryGetCoat(breed.Breed, coat, out _), "the rabbit palette lists " + breed.Breed + " " + coat);
                foreach (PetStage stage in Enum.GetValues(typeof(PetStage)))
                {
                    foreach (var resting in new[] { false, true })
                    {
                        var pose = PetLayout.PoseName(stage, resting);
                        var shown = layout.ShownPose(breed.Breed, pose);
                        check(layout.TryGetOverlay(PetLayout.MarkingsPath(breed.Breed, pose), out var ears) && ears.Pose == shown,
                            breed.Breed + " " + pose + " has its ears over its own base");
                        loads.Clear();
                        var pixels = composer.Compose(breed.Breed, breed.DefaultCoat, PetAccessory.Collar, Outfit.Sky, pose, source,
                            PixelRowOrder.TopDown, out var width, out var height);
                        var visible = 0;
                        for (var i = 3; i < width * height * 4; i += 4)
                            if (pixels[i] > 0)
                                visible++;
                        check(visible > width * height / 5, breed.Breed + " " + pose + " composes a visible rabbit");
                        var marked = breed.Breed == PetBreed.Harlequin ? 4 : 2;
                        check(loads.Count == 4 + marked, breed.Breed + " " + pose + " loads base, ears, markings and collar (" +
                            string.Join(", ", loads) + ")");
                        check(loads[0] == PetLayout.BasePath(shown), breed.Breed + " " + pose + " sits on " + shown);
                        check(loads.Contains(PetLayout.AccessoryPath(PetAccessory.Collar, shown)), breed.Breed + " " + pose + " wears its collar");
                    }
                }
            }

            var harlequin = (byte[])composer.Compose(PetBreed.Harlequin, PetCoat.Tricolor, PetAccessory.None, Outfit.Sage, "YoungAwake",
                source, PixelRowOrder.TopDown, out var w, out _).Clone();
            layout.TryGetOverlay(PetLayout.DarkMarkingsPath(PetBreed.Harlequin, "YoungAwake"), out var bands);
            var bandPixels = Png.Read(Path.Combine(RabbitFolder, bands.Path + ".bytes"), bands.Width, bands.Height);
            var bandRegions = Png.Read(Path.Combine(RabbitFolder, bands.Path + "Regions.bytes"), bands.Width, bands.Height);
            AppearanceRecolor.Recolor(bandPixels, bandRegions, bands.Width * bands.Height, layout.Reference,
                PetPalette.DarkTargets(layout, PetBreed.Harlequin, PetCoat.Tricolor, Outfit.Sage));
            var matched = 0;
            var opaque = 0;
            for (var y = 0; y < bands.Height; y++)
            {
                for (var x = 0; x < bands.Width; x++)
                {
                    var at = (y * bands.Width + x) * 4;
                    if (bandPixels[at + 3] != 255)
                        continue;
                    opaque++;
                    var target = ((bands.YFromTop + y) * w + bands.X + x) * 4;
                    if (harlequin[target] == bandPixels[at] && harlequin[target + 1] == bandPixels[at + 1] &&
                        harlequin[target + 2] == bandPixels[at + 2])
                        matched++;
                }
            }

            check(opaque > 0 && matched > opaque * 9 / 10, "the Harlequin's bands keep their own recolor (" + matched + "/" + opaque + ")");
            var black = PetPalette.Targets(layout, PetBreed.Dutch, PetCoat.Black, Outfit.Sage);
            check(black.Region(1).R > 240, "a Dutch rabbit's markings are white");
        }

        // P4: every fish breed ships, each composes from the shipped art in every pose with its fins (its markings
        // overlay), the Neon tetra school on its own base, and the Koi's patches keep their own dark color. The tank is a
        // habitat the fish swims in, with its haze and castle layers; the tank castle has no pose art.
        private static void Fish(PetLayout layout, Action<bool, string> check)
        {
            check(layout.YoungScale > 0 && layout.YoungScale < layout.GrownScale, "a young fish is drawn smaller than a grown one");
            var tank = layout.Habitat;
            check(tank != null && tank.Swim > 0 && tank.Swim < tank.Height - tank.Floor, "the fish swims in its tank");
            check(LoadLayout(HamsterFolder).Habitat.Swim == 0, "a hamster stands on its cage floor");
            check(tank?.Haze != null && tank.Castle != null, "the tank has its haze and castle layers");
            if (tank != null)
            {
                foreach (var path in new[] { tank.Back, tank.Front, tank.Haze, tank.Castle })
                    check(Png.Read(Path.Combine(FishFolder, path + ".bytes"), tank.Width, tank.Height).Length > 0,
                        "the tank layer " + path + " is the declared size");
            }

            check(PetLayout.AccessoryPath(PetAccessory.TankCastle, "YoungAwake") == null, "the tank castle is no pose art");
            check(layout.HasOwnBase(PetBreed.NeonTetraSchool), "the Neon tetra school has its own base");
            check(!layout.HasOwnBase(PetBreed.Goldfish), "other fish share the base");
            var dark = new[] { PetBreed.NeonTetraSchool, PetBreed.Angelfish, PetBreed.Koi, PetBreed.Clownfish };
            var composer = new PetComposer(layout);
            var loads = new List<string>();
            PetArtSource source = (path, width, height) =>
            {
                loads.Add(path);
                return Png.Read(Path.Combine(FishFolder, path + ".bytes"), width, height);
            };
            foreach (var breed in PetCatalog.Default.BreedsOf(Species.Fish))
            {
                check(breed.AvailableNow, breed.Breed + " ships with the fish");
                foreach (var coat in breed.Coats)
                    check(layout.TryGetCoat(breed.Breed, coat, out _), "the fish palette lists " + breed.Breed + " " + coat);
                foreach (PetStage stage in Enum.GetValues(typeof(PetStage)))
                {
                    foreach (var resting in new[] { false, true })
                    {
                        var pose = PetLayout.PoseName(stage, resting);
                        var shown = layout.ShownPose(breed.Breed, pose);
                        check(layout.TryGetOverlay(PetLayout.MarkingsPath(breed.Breed, pose), out var fins) && fins.Pose == shown,
                            breed.Breed + " " + pose + " has its fins over its own base");
                        loads.Clear();
                        var pixels = composer.Compose(breed.Breed, breed.DefaultCoat, PetAccessory.TankCastle, Outfit.Sky, pose, source,
                            PixelRowOrder.TopDown, out var width, out var height);
                        var visible = 0;
                        for (var i = 3; i < width * height * 4; i += 4)
                            if (pixels[i] > 0)
                                visible++;
                        check(visible > width * height / 5, breed.Breed + " " + pose + " composes a visible fish");
                        var marked = Array.IndexOf(dark, breed.Breed) >= 0 ? 4 : 2;
                        check(loads.Count == 2 + marked, breed.Breed + " " + pose + " loads base, fins and markings, no wear (" +
                            string.Join(", ", loads) + ")");
                        check(loads[0] == PetLayout.BasePath(shown), breed.Breed + " " + pose + " swims on " + shown);
                    }
                }
            }

            var koi = (byte[])composer.Compose(PetBreed.Koi, PetCoat.White, PetAccessory.None, Outfit.Sage, "GrownAwake",
                source, PixelRowOrder.TopDown, out var w, out _).Clone();
            layout.TryGetOverlay(PetLayout.DarkMarkingsPath(PetBreed.Koi, "GrownAwake"), out var patches);
            var patchPixels = Png.Read(Path.Combine(FishFolder, patches.Path + ".bytes"), patches.Width, patches.Height);
            var patchRegions = Png.Read(Path.Combine(FishFolder, patches.Path + "Regions.bytes"), patches.Width, patches.Height);
            AppearanceRecolor.Recolor(patchPixels, patchRegions, patches.Width * patches.Height, layout.Reference,
                PetPalette.DarkTargets(layout, PetBreed.Koi, PetCoat.White, Outfit.Sage));
            var matched = 0;
            var opaque = 0;
            for (var y = 0; y < patches.Height; y++)
            {
                for (var x = 0; x < patches.Width; x++)
                {
                    var at = (y * patches.Width + x) * 4;
                    if (patchPixels[at + 3] != 255)
                        continue;
                    opaque++;
                    var target = ((patches.YFromTop + y) * w + patches.X + x) * 4;
                    if (koi[target] == patchPixels[at] && koi[target + 1] == patchPixels[at + 1] && koi[target + 2] == patchPixels[at + 2])
                        matched++;
                }
            }

            check(opaque > 0 && matched > opaque * 9 / 10, "the Koi's patches keep their own recolor (" + matched + "/" + opaque + ")");
            var orange = PetPalette.Targets(layout, PetBreed.Goldfish, PetCoat.Orange, Outfit.Sage);
            check(orange.Region(0).R > orange.Region(0).B, "the goldfish is orange");
        }

        // P3: every dog breed but the Dachshund ships; each composes from the shipped art in every pose with its ears
        // (its markings overlay) and a collar, the Corgi on its own short-legged base, and the Beagle's saddle and the
        // Dalmatian's spots keep their own dark color.
        private static void Dog(PetLayout layout, Action<bool, string> check)
        {
            check(layout.YoungScale > 0 && layout.YoungScale < layout.GrownScale, "a puppy is drawn smaller than a grown dog");
            check(layout.Habitat == null, "a dog lives in the room as it is");
            check(layout.HasOwnBase(PetBreed.Corgi), "the Corgi has its own base");
            check(!layout.HasOwnBase(PetBreed.MixedBreed) && !LoadLayout().HasOwnBase(PetBreed.Tabby), "other breeds share the base");
            check(layout.ShownPose(PetBreed.Corgi, "YoungAwake") == "CorgiYoungAwake", "the Corgi's pose");
            layout.TryGetPoseSize("YoungAwake", out _, out var plainHeight);
            layout.TryGetPoseSize("CorgiYoungAwake", out _, out var corgiHeight);
            check(corgiHeight < plainHeight, "the Corgi sits lower on its short legs");
            var dark = new[] { PetBreed.Beagle, PetBreed.Dalmatian };
            var composer = new PetComposer(layout);
            var loads = new List<string>();
            PetArtSource source = (path, width, height) =>
            {
                loads.Add(path);
                return Png.Read(Path.Combine(DogFolder, path + ".bytes"), width, height);
            };
            foreach (var breed in PetCatalog.Default.BreedsOf(Species.Dog))
            {
                // The Dachshund and the Pet Wish dogs have no composed art; they ship with their hand-drawn art (DrawnArt
                // checks it).
                var shipped = Array.IndexOf(DrawnOnlyDogs, breed.Breed) < 0;
                check(breed.AvailableNow, breed.Breed + " ships with the dog");
                if (!shipped)
                {
                    check(!layout.TryGetOverlay(PetLayout.MarkingsPath(breed.Breed, "YoungAwake"), out _),
                        "the " + breed.Breed + " has no composed art");
                    continue;
                }

                foreach (var coat in breed.Coats)
                    check(layout.TryGetCoat(breed.Breed, coat, out _), "the dog palette lists " + breed.Breed + " " + coat);
                foreach (PetStage stage in Enum.GetValues(typeof(PetStage)))
                {
                    foreach (var resting in new[] { false, true })
                    {
                        var pose = PetLayout.PoseName(stage, resting);
                        var shown = layout.ShownPose(breed.Breed, pose);
                        check(layout.TryGetOverlay(PetLayout.MarkingsPath(breed.Breed, pose), out var ears) && ears.Pose == shown,
                            breed.Breed + " " + pose + " has its ears over its own base");
                        loads.Clear();
                        var pixels = composer.Compose(breed.Breed, breed.DefaultCoat, PetAccessory.Collar, Outfit.Sky, pose, source,
                            PixelRowOrder.TopDown, out var width, out var height);
                        var visible = 0;
                        for (var i = 3; i < width * height * 4; i += 4)
                            if (pixels[i] > 0)
                                visible++;
                        check(visible > width * height / 4, breed.Breed + " " + pose + " composes a visible dog");
                        var marked = Array.IndexOf(dark, breed.Breed) >= 0 ? 4 : 2;
                        check(loads.Count == 4 + marked, breed.Breed + " " + pose + " loads base, ears, markings and collar (" +
                            string.Join(", ", loads) + ")");
                        check(loads[0] == PetLayout.BasePath(shown), breed.Breed + " " + pose + " stands on " + shown);
                        check(loads.Contains(PetLayout.AccessoryPath(PetAccessory.Collar, shown)), breed.Breed + " " + pose + " wears its collar");
                    }
                }
            }

            var dalmatian = (byte[])composer.Compose(PetBreed.Dalmatian, PetCoat.White, PetAccessory.None, Outfit.Sage, "YoungAwake",
                source, PixelRowOrder.TopDown, out var w, out _).Clone();
            layout.TryGetOverlay(PetLayout.DarkMarkingsPath(PetBreed.Dalmatian, "YoungAwake"), out var spots);
            var spotPixels = Png.Read(Path.Combine(DogFolder, spots.Path + ".bytes"), spots.Width, spots.Height);
            var spotRegions = Png.Read(Path.Combine(DogFolder, spots.Path + "Regions.bytes"), spots.Width, spots.Height);
            AppearanceRecolor.Recolor(spotPixels, spotRegions, spots.Width * spots.Height, layout.Reference,
                PetPalette.DarkTargets(layout, PetBreed.Dalmatian, PetCoat.White, Outfit.Sage));
            var matched = 0;
            var opaque = 0;
            for (var y = 0; y < spots.Height; y++)
            {
                for (var x = 0; x < spots.Width; x++)
                {
                    var at = (y * spots.Width + x) * 4;
                    if (spotPixels[at + 3] != 255)
                        continue;
                    opaque++;
                    var target = ((spots.YFromTop + y) * w + spots.X + x) * 4;
                    if (dalmatian[target] == spotPixels[at] && dalmatian[target + 1] == spotPixels[at + 1] &&
                        dalmatian[target + 2] == spotPixels[at + 2])
                        matched++;
                }
            }

            check(opaque > 0 && matched > opaque * 9 / 10, "the Dalmatian's spots keep their own recolor (" + matched + "/" + opaque + ")");
            var tan = PetPalette.Targets(layout, PetBreed.MixedBreed, PetCoat.Tan, Outfit.Sage);
            check(tan.Region(0).Equals(layout.Reference.Region(0)), "the reference coat is the mixed breed's tan");
        }

        private static PetLayout LoadLayout(string folder = null)
        {
            var options = new JsonSerializerOptions { IncludeFields = true };
            var data = JsonSerializer.Deserialize<PetLayoutData>(File.ReadAllText(Path.Combine(folder ?? CatFolder, "layout.json")), options);
            return PetLayout.FromData(data);
        }

        // P2: every hamster breed ships (the Teddy bear's long coat included), each composes from the shipped art in
        // every pose with its tiny bow, and the dorsal stripe and Panda patches keep their own dark color.
        private static void Hamster(PetLayout layout, Action<bool, string> check)
        {
            check(layout.YoungScale > 0 && layout.YoungScale < layout.GrownScale, "a young hamster is drawn smaller than a grown one");
            check(layout.Habitat != null && layout.Habitat.Floor > 0 && layout.Habitat.Floor < layout.Habitat.Height,
                "the hamster lives in its habitat");
            check(LoadLayout().Habitat == null, "the cat has no habitat");
            foreach (var path in new[] { layout.Habitat.Back, layout.Habitat.Front })
                check(Png.Read(Path.Combine(HamsterFolder, path + ".bytes"), layout.Habitat.Width, layout.Habitat.Height).Length > 0,
                    "the habitat layer " + path + " is the declared size");
            var striped = new[] { PetBreed.WinterWhite, PetBreed.Sapphire, PetBreed.Campbells, PetBreed.Panda };
            foreach (var breed in PetCatalog.Default.BreedsOf(Species.Hamster))
            {
                check(breed.AvailableNow, breed.Breed + " ships with the hamster");
                foreach (var coat in breed.Coats)
                    check(layout.TryGetCoat(breed.Breed, coat, out _), "the hamster palette lists " + breed.Breed + " " + coat);
            }

            var composer = new PetComposer(layout);
            var loads = new List<string>();
            PetArtSource source = (path, width, height) =>
            {
                loads.Add(path);
                return Png.Read(Path.Combine(HamsterFolder, path + ".bytes"), width, height);
            };
            foreach (var breed in PetCatalog.Default.BreedsOf(Species.Hamster))
            {
                foreach (PetStage stage in Enum.GetValues(typeof(PetStage)))
                {
                    foreach (var resting in new[] { false, true })
                    {
                        var pose = PetLayout.PoseName(stage, resting);
                        check(layout.TryGetOverlay(PetLayout.AccessoryPath(PetAccessory.Bow, pose), out _), "the hamster's bow has a " + pose + " overlay");
                        loads.Clear();
                        var pixels = composer.Compose(breed.Breed, breed.DefaultCoat, PetAccessory.Bow, Outfit.Blush, pose, source,
                            PixelRowOrder.TopDown, out var width, out var height);
                        var visible = 0;
                        for (var i = 3; i < width * height * 4; i += 4)
                            if (pixels[i] > 0)
                                visible++;
                        check(visible > width * height / 4, breed.Breed + " " + pose + " composes a visible hamster");
                        var marked = breed.Breed == PetBreed.SyrianGolden ? 0 : 2;
                        check(loads.Count == 4 + marked, breed.Breed + " " + pose + " loads base, markings and bow (" + string.Join(", ", loads) + ")");
                        check(layout.IsDarkOverlay(PetLayout.DarkMarkingsPath(breed.Breed, pose)) == Array.IndexOf(striped, breed.Breed) >= 0,
                            breed.Breed + " " + pose + " has a dark overlay only for the stripe or patches");
                    }
                }
            }

            // The Panda's patches are recolored once with its dark color, like Calico's.
            var panda = (byte[])composer.Compose(PetBreed.Panda, PetCoat.White, PetAccessory.None, Outfit.Sage, "YoungAwake",
                source, PixelRowOrder.TopDown, out var w, out var h).Clone();
            layout.TryGetOverlay(PetLayout.DarkMarkingsPath(PetBreed.Panda, "YoungAwake"), out var overlay);
            var dark = Png.Read(Path.Combine(HamsterFolder, overlay.Path + ".bytes"), overlay.Width, overlay.Height);
            var darkRegions = Png.Read(Path.Combine(HamsterFolder, overlay.Path + "Regions.bytes"), overlay.Width, overlay.Height);
            AppearanceRecolor.Recolor(dark, darkRegions, overlay.Width * overlay.Height, layout.Reference,
                PetPalette.DarkTargets(layout, PetBreed.Panda, PetCoat.White, Outfit.Sage));
            var matched = 0;
            var opaque = 0;
            for (var y = 0; y < overlay.Height; y++)
            {
                for (var x = 0; x < overlay.Width; x++)
                {
                    var source0 = (y * overlay.Width + x) * 4;
                    if (dark[source0 + 3] != 255)
                        continue;
                    opaque++;
                    var target = ((overlay.YFromTop + y) * w + overlay.X + x) * 4;
                    if (panda[target] == dark[source0] && panda[target + 1] == dark[source0 + 1] && panda[target + 2] == dark[source0 + 2])
                        matched++;
                }
            }

            check(opaque > 0 && matched > opaque * 9 / 10, "the Panda's patches keep their own recolor (" + matched + "/" + opaque + ")");
            var golden = PetPalette.Targets(layout, PetBreed.SyrianGolden, PetCoat.Golden, Outfit.Sage);
            check(golden.Region(0).Equals(layout.Reference.Region(0)), "the reference coat is the Syrian golden");
        }

        private static void LayoutCoversEveryCatBreed(PetLayout layout, Action<bool, string> check)
        {
            check(layout.YoungScale > 0 && layout.YoungScale < layout.GrownScale, "a kitten is drawn smaller than a grown cat");
            foreach (PetStage stage in Enum.GetValues(typeof(PetStage)))
            {
                foreach (var resting in new[] { false, true })
                {
                    var pose = PetLayout.PoseName(stage, resting);
                    check(layout.TryGetPoseSize(pose, out _, out _), "the cat layout has the " + pose + " pose");
                    foreach (var accessory in new[] { PetAccessory.Collar, PetAccessory.Bandana, PetAccessory.Bow })
                        check(layout.TryGetOverlay(PetLayout.AccessoryPath(accessory, pose), out _),
                            "the " + accessory + " has a " + pose + " overlay");
                    foreach (var breed in new[] { PetBreed.Tabby, PetBreed.Tuxedo, PetBreed.Siamese, PetBreed.Calico })
                        check(layout.TryGetOverlay(PetLayout.MarkingsPath(breed, pose), out _), breed + " has " + pose + " markings");
                    check(layout.IsDarkOverlay(PetLayout.DarkMarkingsPath(PetBreed.Calico, pose)), "Calico has dark " + pose + " patches");
                    check(!layout.TryGetOverlay(PetLayout.MarkingsPath(PetBreed.DomesticShorthair, pose), out _),
                        "the free starter is the plain base");
                }
            }

            check(PetLayout.AccessoryPath(PetAccessory.None, "YoungAwake") == null, "no accessory has no art path");
            foreach (var breed in PetCatalog.Default.BreedsOf(Species.Cat))
            {
                // Premium breeds and hand-drawn ones (the street cats) need no procedural palette.
                if (breed.Unlock == BreedUnlock.Premium || breed.Art == BreedArtTier.NewSilhouette)
                    continue;
                foreach (var coat in breed.Coats)
                    check(layout.TryGetCoat(breed.Breed, coat, out _), "the palette lists " + breed.Breed + " " + coat);
            }
        }

        private static void PaletteFollowsTheContract(PetLayout layout, Action<bool, string> check)
        {
            var ginger = PetPalette.Targets(layout, PetBreed.DomesticShorthair, PetCoat.Ginger, Outfit.Sage);
            check(ginger.Region(0).Equals(layout.Reference.Region(0)), "the reference coat is the Domestic shorthair Ginger");
            check(ginger.Region(3).Equals(layout.Reference.Region(3)), "a Sage collar keeps the drawn accent");
            check(PetPalette.Targets(layout, PetBreed.DomesticShorthair, PetCoat.Ginger, Outfit.Sky).Region(3)
                .Equals(AppearancePalette.OutfitAccent(Outfit.Sky, layout.Reference.Region(3))), "a collar uses the outfit accent palette");
            check(layout.TryGetEyes("Blue", out var blue) &&
                PetPalette.Targets(layout, PetBreed.Siamese, PetCoat.Seal, Outfit.Sage).Region(2).Equals(blue), "a Siamese has blue eyes");

            // The Sphynx (a new silhouette, not drawn yet) has no palette entry and falls back to the generic coat;
            // the premium breeds that ship have their own colours and markings.
            var sphynx = PetPalette.CoatColors(layout, PetBreed.Sphynx, PetCoat.Gray);
            check(sphynx.Main.Equals(PetPalette.FallbackCoat(PetCoat.Gray)), "a breed missing from the palette uses the generic coat");
            var bengal = PetPalette.CoatColors(layout, PetBreed.Bengal, PetCoat.Golden);
            check(!bengal.Main.Equals(PetPalette.FallbackCoat(PetCoat.Golden)), "the Bengal has its own spotted coat colours");
            check(bengal.Secondary.R < bengal.Main.R && bengal.Secondary.G < bengal.Main.G, "the generic secondary is deeper");
            var calico = PetPalette.DarkTargets(layout, PetBreed.Calico, PetCoat.Tricolor, Outfit.Sage);
            check(calico.Region(1).Equals(PetPalette.CoatColors(layout, PetBreed.Calico, PetCoat.Tricolor).Dark),
                "dark targets put the dark color in G");
            foreach (PetCoat coat in Enum.GetValues(typeof(PetCoat)))
                PetPalette.FallbackCoat(coat);
            check(true, "every coat has a generic color");
        }

        private static void ComposesEveryPoseFromTheShippedArt(PetLayout layout, Action<bool, string> check)
        {
            var composer = new PetComposer(layout);
            var loads = new List<string>();
            PetArtSource source = (path, width, height) =>
            {
                loads.Add(path);
                return Png.Read(Path.Combine(CatFolder, path + ".bytes"), width, height);
            };

            foreach (var breed in new[] { PetBreed.DomesticShorthair, PetBreed.Tabby, PetBreed.Tuxedo, PetBreed.Siamese, PetBreed.Calico, PetBreed.Bengal })
            {
                var definition = PetCatalog.Default.Get(breed);
                foreach (PetStage stage in Enum.GetValues(typeof(PetStage)))
                {
                    foreach (var resting in new[] { false, true })
                    {
                        var pose = PetLayout.PoseName(stage, resting);
                        loads.Clear();
                        var pixels = composer.Compose(breed, definition.DefaultCoat, PetAccessory.Collar, Outfit.Sky, pose, source,
                            PixelRowOrder.TopDown, out var width, out var height);
                        var visible = 0;
                        for (var i = 3; i < width * height * 4; i += 4)
                            if (pixels[i] > 0)
                                visible++;
                        check(visible > width * height / 4, breed + " " + pose + " composes a visible cat");
                        var expected = 4 + (breed == PetBreed.DomesticShorthair ? 0 : 2) +
                            (breed == PetBreed.Calico ? 2 : 0);
                        check(loads.Count == expected, breed + " " + pose + " loads base, markings and collar (" + string.Join(", ", loads) + ")");
                    }
                }
            }

            // Without overlays the composer is exactly the base recolored once and edge-filled.
            var plain = (byte[])composer.Compose(PetBreed.DomesticShorthair, PetCoat.Gray, PetAccessory.None, Outfit.Sage, "YoungAwake",
                source, PixelRowOrder.TopDown, out var w, out var h).Clone();
            var expectedPixels = Png.Read(Path.Combine(CatFolder, "Base", "YoungAwake.bytes"), w, h);
            var baseRegions = Png.Read(Path.Combine(CatFolder, "Base", "YoungAwakeRegions.bytes"), w, h);
            AppearanceRecolor.Recolor(expectedPixels, baseRegions, w * h, layout.Reference,
                PetPalette.Targets(layout, PetBreed.DomesticShorthair, PetCoat.Gray, Outfit.Sage));
            AppearanceRecolor.BleedTransparentEdges(expectedPixels, w, h);
            var same = true;
            for (var i = 0; i < w * h * 4 && same; i++)
                same = plain[i] == expectedPixels[i];
            check(same, "a plain look is the base recolored once");

            composer.Release();
            var again = composer.Compose(PetBreed.Tuxedo, PetCoat.Black, PetAccessory.None, Outfit.Sage, "GrownRest", source,
                PixelRowOrder.BottomUp, out _, out _);
            check(again != null, "the composer works again after releasing its buffers");

            var missing = new PetComposer(layout);
            Throws<InvalidOperationException>(() => missing.Compose(PetBreed.Tabby, PetCoat.Brown, PetAccessory.None, Outfit.Sage,
                "YoungAwake", (path, width, height) => null, PixelRowOrder.TopDown, out _, out _), "missing art is reported", check);
            Throws<InvalidOperationException>(() => missing.Compose(PetBreed.Tabby, PetCoat.Brown, PetAccessory.None, Outfit.Sage,
                "SeniorAwake", source, PixelRowOrder.TopDown, out _, out _), "an unknown pose is reported", check);
        }

        private static void CalicoDarkPatchesKeepTheirColor(PetLayout layout, Action<bool, string> check)
        {
            // A dark overlay pixel ends with the dark target applied once, not twice.
            var composer = new PetComposer(layout);
            PetArtSource source = (path, width, height) => Png.Read(Path.Combine(CatFolder, path + ".bytes"), width, height);
            var tricolor = (byte[])composer.Compose(PetBreed.Calico, PetCoat.Tricolor, PetAccessory.None, Outfit.Sage, "YoungAwake",
                source, PixelRowOrder.TopDown, out var width, out var height).Clone();
            layout.TryGetOverlay(PetLayout.DarkMarkingsPath(PetBreed.Calico, "YoungAwake"), out var overlay);
            var dark = Png.Read(Path.Combine(CatFolder, overlay.Path + ".bytes"), overlay.Width, overlay.Height);
            var darkRegions = Png.Read(Path.Combine(CatFolder, overlay.Path + "Regions.bytes"), overlay.Width, overlay.Height);
            AppearanceRecolor.Recolor(dark, darkRegions, overlay.Width * overlay.Height, layout.Reference,
                PetPalette.DarkTargets(layout, PetBreed.Calico, PetCoat.Tricolor, Outfit.Sage));
            var matched = 0;
            var opaque = 0;
            for (var y = 0; y < overlay.Height; y++)
            {
                for (var x = 0; x < overlay.Width; x++)
                {
                    var source0 = (y * overlay.Width + x) * 4;
                    if (dark[source0 + 3] != 255)
                        continue;
                    opaque++;
                    var target = ((overlay.YFromTop + y) * width + overlay.X + x) * 4;
                    if (tricolor[target] == dark[source0] && tricolor[target + 1] == dark[source0 + 1] && tricolor[target + 2] == dark[source0 + 2])
                        matched++;
                }
            }

            check(opaque > 0 && matched > opaque * 9 / 10, "Calico dark patches keep their own recolor (" + matched + "/" + opaque + ")");
        }

        private static void InvalidLayoutsAreRejected(Action<bool, string> check)
        {
            var reference = new PetReferenceData { coat = new double[] { 1, 2, 3 }, markings = new double[] { 1, 2, 3 },
                eyes = new double[] { 1, 2, 3 }, accent = new double[] { 1, 2, 3 } };
            var poses = new[] { new AppearancePoseData { name = "YoungAwake", width = 2, height = 2 } };
            Throws<FormatException>(() => PetLayout.FromData(null), "an empty pet layout is rejected", check);
            Throws<FormatException>(() => PetLayout.FromData(new PetLayoutData { reference = reference, poses = poses }),
                "a pet layout needs runtime scales", check);
            Throws<FormatException>(() => PetLayout.FromData(new PetLayoutData
            {
                reference = reference, poses = poses, runtimeScale = new PetRuntimeScaleData { young = 0.5, grown = 0.7 },
                overlays = new[] { new PetOverlayData { path = "Markings/Tabby/GrownAwake", pose = "GrownAwake", width = 1, height = 1 } },
            }), "an overlay on an unknown pose is rejected", check);
            Throws<FormatException>(() => PetLayout.FromData(new PetLayoutData
            {
                reference = new PetReferenceData { coat = new double[] { 1, 2 } }, poses = poses,
                runtimeScale = new PetRuntimeScaleData { young = 0.5, grown = 0.7 },
            }), "a malformed reference color is rejected", check);
        }

        private static void Throws<T>(Action action, string label, Action<bool, string> check) where T : Exception
        {
            try
            {
                action();
                check(false, label + " (no exception)");
            }
            catch (T)
            {
                check(true, label);
            }
        }

        // A minimal PNG reader for the shipped art: 8-bit RGBA or 8-bit palette (the drawn art), not interlaced. Returns
        // top-down RGBA rows.
        private static class Png
        {
            // The width and height in a PNG's header.
            public static (int Width, int Height) Size(string path)
            {
                var head = new byte[24];
                using (var stream = File.OpenRead(path))
                    stream.Read(head, 0, head.Length);
                int Int(int at) => (head[at] << 24) | (head[at + 1] << 16) | (head[at + 2] << 8) | head[at + 3];
                return (Int(16), Int(20));
            }

            public static byte[] Read(string path, int width, int height)
            {
                var bytes = File.ReadAllBytes(path);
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

        // The width and height of a drawing's opaque outline.
        private static (int Width, int Height) Outline(byte[] pixels, int w, int h)
        {
            int left = w, right = -1, top = h, bottom = -1;
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                {
                    if (pixels[(y * w + x) * 4 + 3] <= 127) continue;
                    if (x < left) left = x;
                    if (x > right) right = x;
                    if (y < top) top = y;
                    if (y > bottom) bottom = y;
                }
            return right < 0 ? (0, 0) : (right - left + 1, bottom - top + 1);
        }
    }
}
