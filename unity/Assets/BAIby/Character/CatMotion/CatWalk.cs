using System;
using System.Collections;
using System.Collections.Generic;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.Networking;

namespace BAIby.Character
{
    // Side-view motion for a drawn cat (the cat motion collection, art/cat-motion): the shown cat's walk sheet (a walk
    // cycle, stand, sit, lie down, sleep and a wash), its action sheet (an ear scratch, batting a toy, a stretch, a yawn
    // and a loaf) and its moments sheet (a pounce, a belly roll, kneading, chasing its tail, zoomies, watching a
    // butterfly), sliced into sprites at the pose art's 100 pixels per unit, on the cell's floor line. Also the small
    // props the moments use (a toy mouse, a quilt, a butterfly) and the yarn ball, shipped in Resources.
    //
    // The sheets are large (two of them are about 19 MB decoded), so only the shown cat's are loaded, on demand, and a
    // new look frees the old. They are not in the build: the Editor reads them from the repository's art folder, and a
    // build fetches them from the public repository (RemoteBase). Until they arrive, Ready stays false and the pet keeps its
    // front-facing drawing. A palette coat has the sheets of the coat its dye goes over, dyed as they are loaded (SideDye).
    internal sealed class CatWalk
    {
        // Pinned to the commit that added the full-colour cats and the Pet Wish breeds, so a build never meets sheets that
        // changed under its catalog.
        public const string RemoteBase =
            "https://raw.githubusercontent.com/khoryik96-creator/BAIBy/99bc352eabd7166195d8640cc0edca9c725c4223/art/cat-motion/";
        // The dog motion pack (art/dog-motion): one sheet of 32 poses per dog, four across, pinned the same way.
        public const string DogRemoteBase =
            "https://raw.githubusercontent.com/khoryik96-creator/BAIBy/99bc352eabd7166195d8640cc0edca9c725c4223/art/dog-motion/";
        // The 2x motion art (PackedFrames) for every cat and dog look, pinned to the commits that delivered the full sets
        // (art/cat-motion-hd, art/dog-motion-hd). A look missing from its catalog, a device without texture copies, or
        // any load where it fails keeps the 1x sheets above.
        public const string CatHdBase =
            "https://raw.githubusercontent.com/khoryik96-creator/BAIBy/79817f69a63648bd8ceea8251e724d76df78019f/art/cat-motion-hd/";
        public const string DogHdBase =
            "https://raw.githubusercontent.com/khoryik96-creator/BAIBy/d43f8e164424aa77f9aa96defc8f7cf43cb882b0/art/dog-motion-hd/";
        public const int DogFrames = 32;
        public const int DogColumns = 4;
        public const int Cell = 340;
        public const int CellHeight = 240;
        // Where the floor is in a cell, from its bottom.
        public const int FloorLine = 27;
        private const int Floor = FloorLine;
        public const int BaseFrames = 44;
        public const int ActionFrames = 9;
        public const int MomentFrames = 16;
        public const int FirstMoment = BaseFrames + ActionFrames;
        // The in-between walk drawings (Steps): StepFrames more, one between each pair of walk frames.
        private const int StepFrames = 32;
        // The standing pose on the base sheet; the walk frames come before it.
        public const int StandFrame = 32;
        private const int FirstStep = FirstMoment + MomentFrames;
        public const float PixelsPerUnit = 100;

        private static Dictionary<string, Entry> catalog;
        private static Dictionary<string, Entry> dogCatalog;
        private static Dictionary<string, PackedFrames.PackedEntry> hdCatalog;
        private static Dictionary<string, PackedFrames.PackedEntry> dogHdCatalog;

        private readonly MonoBehaviour host;
        private readonly Sprite[] frames = new Sprite[BaseFrames + ActionFrames + MomentFrames + StepFrames];
        private readonly List<UnityEngine.Object> assets = new List<UnityEngine.Object>();
        private static readonly Dictionary<string, Sprite> props = new Dictionary<string, Sprite>();
        // The look whose sheets are loaded, or on their way.
        private Entry asked;
        private Coroutine loading;
        // The look's sheets could not be had; it is tried again when the pet is next shown.
        private bool gaveUp;
        // The loaded look's 2x frames, when it has them (then `frames` stays empty).
        private PackedFrames packed;

        public CatWalk(MonoBehaviour host, Transform parent, int order)
        {
            this.host = host;
            Renderer = new GameObject("Cat walk artwork").AddComponent<SpriteRenderer>();
            Renderer.transform.SetParent(parent, false);
            Renderer.sortingOrder = order;
            Renderer.enabled = false;
            Prop = Sibling("Cat moment prop", parent, order - 1);
            Cord = Sibling("Yarn cord", parent, order + 1);
            Stick = Sibling("Yarn wand cord", parent, order + 1);
            Toy = Sibling("Yarn ball", parent, order + 2);
        }

        public SpriteRenderer Renderer { get; }

        // A moment's prop (behind the cat), and the yarn ball on its cord (in front).
        public SpriteRenderer Prop { get; }
        public SpriteRenderer Toy { get; }
        public SpriteRenderer Cord { get; }
        public SpriteRenderer Stick { get; }

        // The moments sheet arrived too (a cat without one keeps to the walk and the actions).
        public bool HasMoments { get; private set; }

        // The in-between walk drawings arrived too (smoother walking; without them the walk keeps its 32 frames).
        public bool HasSteps { get; private set; }

        private static SpriteRenderer Sibling(string name, Transform parent, int order)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(parent, false);
            renderer.sortingOrder = order;
            renderer.enabled = false;
            return renderer;
        }

        // A prop drawing (Mouse, Quilt, Open, Folded or Yarn) at 100 pixels per unit, pivoted at its bottom centre (the
        // yarn ball at its centre); null when it is missing. Loaded once and kept: they are small.
        public static Sprite PropSprite(string name)
        {
            if (props.TryGetValue(name, out var known))
                return known;
            Sprite sprite = null;
            var asset = Resources.Load<TextAsset>("BAIby/CatMotion/Props/" + name);
            if (asset != null)
            {
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = "Cat prop " + name };
                if (texture.LoadImage(asset.bytes, true))
                {
                    texture.wrapMode = TextureWrapMode.Clamp;
                    texture.filterMode = FilterMode.Bilinear;
                    sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                        name == "Yarn" ? new Vector2(.5f, .5f) : new Vector2(.5f, 0), PixelsPerUnit, 0, SpriteMeshType.FullRect);
                    sprite.name = "Cat prop " + name;
                }
                else
                {
                    UnityEngine.Object.Destroy(texture);
                }

                Resources.UnloadAsset(asset);
            }

            props[name] = sprite;
            return sprite;
        }

        // One white texel, one unit across, pivoted at its bottom centre: a line stretched along its local up.
        public static Sprite Line
        {
            get
            {
                if (props.TryGetValue("", out var known) && known != null)
                    return known;
                var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false) { name = "Cat line" };
                texture.SetPixel(0, 0, Color.white);
                texture.Apply(false, true);
                var sprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(.5f, 0), 1);
                props[""] = sprite;
                return sprite;
            }
        }

        // Both sheets are sliced and ready to show.
        public bool Ready { get; private set; }

        // The catalog entry of the loaded sheets (paw contact and stride).
        public Entry Shown { get; private set; }

        // The standing cat's height and length in pixels (frame 32's drawn bounds), for sizing it against the portrait.
        public float StandHeight { get; private set; }
        public float StandLength { get; private set; }

        // The seated pose's height in pixels (frame 34, drawn from the front portrait), for matching the portrait's size.
        public float SeatHeight { get; private set; }

        public Sprite Frame(int index) => Ready && index >= 0 && index < (Shown != null && Shown.dog ? DogFrames : FirstStep) ? At(index) : null;

        // The loaded look is drawn at 2x (PackedFrames).
        public bool IsHd => Ready && packed != null;

        private Sprite At(int index) => packed != null ? packed.Get(index) : frames[index];

        // Where the shown frame's whole 340 by 240 cell is in the world. A 2x frame is cropped to its drawing, so its
        // renderer's own bounds are smaller than a 1x frame's; this keeps what is placed against the pet (the thought
        // bubble, hints) where it is for every look.
        public Bounds CellBounds()
        {
            var t = Renderer.transform;
            float left = -Cell / 2f / PixelsPerUnit, right = Cell / 2f / PixelsPerUnit;
            float bottom = -Floor / PixelsPerUnit, top = (CellHeight - Floor) / PixelsPerUnit;
            var bounds = new Bounds(t.TransformPoint(new Vector3(left, bottom, 0)), Vector3.zero);
            bounds.Encapsulate(t.TransformPoint(new Vector3(right, bottom, 0)));
            bounds.Encapsulate(t.TransformPoint(new Vector3(left, top, 0)));
            bounds.Encapsulate(t.TransformPoint(new Vector3(right, top, 0)));
            return bounds;
        }

        // The loaded sheet is a dog's (DogMotion's 32 poses), not a cat's.
        public bool IsDog => Ready && Shown != null && Shown.dog;

        // A frame from CatMotion: a walk frame's in-between drawing when it asks for the half step and it is loaded.
        public Sprite Frame(int index, bool halfStep) =>
            halfStep && HasSteps && index >= 0 && index < StepFrames ? At(FirstStep + index) : Frame(index);

        // A look's entry in its catalog, or null when there are no drawings of it (a palette coat: Entry.Dyed).
        public static Entry EntryOf(Species species, PetBreed breed, PetCoat coat, PetStage stage, CoatState fur)
        {
            // Each street cat is its own design (Street/Oyen and so on); other breeds are listed as Breed/Coat.
            var id = breed == PetBreed.StreetCat ? StreetCats.MotionId(coat) : breed + "/" + coat;
            return species == Species.Cat ? Lookup(id, stage, fur)
                : species == Species.Dog ? LookupIn(DogCatalog(), breed + "/" + coat, stage, fur) : null;
        }

        // This look's sheets are on their way.
        public bool IsLoading(Entry entry) => entry != null && asked == entry && !Ready && loading != null && !gaveUp;

        // Asks for a grown cat's neat sheets by its design id (a neighbourhood cat: Neighborhood/Bean and so on).
        public void WantDesign(string id) => Want(Lookup(id, PetStage.Grown, CoatState.Neat));

        // Asks for the sheets of a look (EntryOf, and Entry.Dyed for a palette coat); null clears them.
        public void Want(Entry next)
        {
            if (next == asked)
                return;
            Clear();
            asked = next;
            gaveUp = false;
            if (next != null && host != null && host.isActiveAndEnabled)
                loading = host.StartCoroutine(Begin(next));
        }

        // The 2x frames when the look has them, else (or when they fail) the 1x. When neither came through, it tries again after
        // a while, for as long as the pet is there: without them it can only sit.
        private IEnumerator Begin(Entry entry)
        {
            for (var round = 0; ; round++)
            {
                unreached = false;
                var hd = FindHd(entry);
                if (hd != null)
                    yield return LoadPacked(entry, hd);
                if (asked == entry && !Ready)
                    yield return entry.dog ? LoadDog(entry) : Load(entry);
                if (asked != entry)
                    yield break;
                gaveUp = !Ready;
                if (Ready || !unreached)
                    break;
                yield return new WaitForSecondsRealtime(RoundWaits[Math.Min(round, RoundWaits.Length - 1)]);
                if (asked != entry)
                    yield break;
            }

            loading = null;
        }

        // The seconds between two tries of a file, and between two rounds of tries.
        private static readonly float[] Waits = { 1, 3 };
        private static readonly float[] RoundWaits = { 5, 15, 30, 60 };
        // A file was not reached (offline, or the host was too busy): it may be another time.
        private bool unreached;
        private readonly List<UnityWebRequest> requests = new List<UnityWebRequest>();
        // The 2x frames being put together.
        private PackedFrames unpacking;

        // Several files at once, and once more those that did not come through; leaves null for one that can't be had.
        private IEnumerator FetchAll(string[] files, byte[][] got, bool dog, bool hd)
        {
            for (var round = 0; round <= Waits.Length; round++)
            {
                if (round > 0)
                    yield return new WaitForSecondsRealtime(Waits[round - 1]);
                var asked = new UnityWebRequest[files.Length];
                for (var i = 0; i < files.Length; i++)
                {
                    if (string.IsNullOrEmpty(files[i]) || got[i] != null || (got[i] = Local(files[i], dog, hd)) != null)
                        continue;
                    asked[i] = UnityWebRequest.Get(Address(files[i], dog, hd));
                    requests.Add(asked[i]);
                    asked[i].SendWebRequest();
                }

                var again = false;
                for (var i = 0; i < files.Length; i++)
                {
                    if (asked[i] == null)
                        continue;
                    while (requests.Contains(asked[i]) && !asked[i].isDone)
                        yield return null;
                    // (dropped meanwhile, and disposed of: StopLoading)
                    if (!requests.Contains(asked[i]))
                        yield break;
                    if (asked[i].result == UnityWebRequest.Result.Success)
                    {
                        got[i] = asked[i].downloadHandler.data;
                    }
                    else
                    {
                        Debug.LogWarning("Motion art " + files[i] + " could not be fetched: " + asked[i].error);
                        // (a file that is not there will not be there in a moment either)
                        again |= asked[i].responseCode != 404;
                    }

                    requests.Remove(asked[i]);
                    asked[i].Dispose();
                }

                if (!again)
                    yield break;
            }

            unreached = true;
        }

        // Stops the load in progress, and what it is fetching.
        private void StopLoading()
        {
            if (loading != null && host != null)
                host.StopCoroutine(loading);
            loading = null;
            foreach (var request in requests)
                request.Dispose();
            requests.Clear();
            // A set half put together is tens of megabytes that nothing else would free.
            unpacking?.Dispose();
            unpacking = null;
        }

        // Frees the sheets and the renderers too (a visitor that has gone).
        public void Dispose()
        {
            Clear();
            foreach (var renderer in new[] { Renderer, Prop, Toy, Cord, Stick })
                if (renderer != null)
                    UnityEngine.Object.Destroy(renderer.gameObject);
        }

        // The host is going inactive, which stops its coroutines: forget the load in progress, so Resume starts it again.
        public void Pause()
        {
            StopLoading();
        }

        // A look that was asked for while the pet was hidden starts loading when it shows.
        public void Resume()
        {
            if (asked == null || Ready || loading != null || host == null || !host.isActiveAndEnabled)
                return;
            gaveUp = false;
            loading = host.StartCoroutine(Begin(asked));
        }

        public void Clear()
        {
            StopLoading();
            asked = null;
            Ready = false;
            Shown = null;
            Renderer.sprite = null;
            Renderer.enabled = false;
            Prop.enabled = Toy.enabled = Cord.enabled = Stick.enabled = false;
            HasMoments = false;
            HasSteps = false;
            Array.Clear(frames, 0, frames.Length);
            packed?.Dispose();
            packed = null;
            foreach (var asset in assets)
                UnityEngine.Object.Destroy(asset);
            assets.Clear();
        }

        // The 2x pages and maps of a look, put together by PackedFrames. Leaves Ready false when anything is missing or
        // wrong, so Begin falls back to the 1x sheets.
        private IEnumerator LoadPacked(Entry entry, PackedFrames.PackedEntry hd)
        {
            var count = hd.pages.Length;
            var files = new string[count * 2];
            for (var p = 0; p < count; p++)
            {
                files[p] = hd.pages[p].file;
                files[count + p] = hd.pages[p].map;
            }

            var got = new byte[files.Length][];
            yield return FetchAll(files, got, entry.dog, true);
            if (asked != entry || Array.IndexOf(got, null) >= 0)
                yield break;
            var pages = new byte[count][];
            var maps = new byte[count][];
            Array.Copy(got, 0, pages, 0, count);
            Array.Copy(got, count, maps, 0, count);
            PackedFrames built = null, mine = null;
            if (entry.dog)
                yield return PackedFrames.Build(hd, pages, maps, DogFrames, DogAtlases, 4, 20, entry.Dye, begun => unpacking = mine = begun,
                    made => built = made);
            else
                yield return PackedFrames.Build(hd, pages, maps, FirstStep + StepFrames, CatAtlases, StandFrame, 34, entry.Dye,
                    begun => unpacking = mine = begun, made => built = made);
            // (not another look's, asked for meanwhile)
            if (unpacking == mine)
                unpacking = null;
            if (asked != entry || built == null || !built.HasAll(0, entry.dog ? DogFrames : FirstMoment))
            {
                built?.Dispose();
                yield break;
            }

            packed = built;
            StandHeight = built.StandHeight;
            StandLength = built.StandLength;
            SeatHeight = built.SeatHeight;
            HasMoments = !entry.dog && built.HasAll(FirstMoment, MomentFrames);
            HasSteps = !entry.dog && built.HasAll(FirstStep, StepFrames);
            Shown = entry;
            Ready = true;
            Debug.Log("HD motion art in use for " + entry.id + " (" + entry.stage + ", " + entry.fur + (entry.Dye == null ? "" : ", in " + entry.Dye.Palette) + ").");
        }

        // Where each of the 2x maps' atlases sits among the frames (the same numbering as the 1x sheets).
        private static readonly Dictionary<string, (int first, int count)> CatAtlases = new Dictionary<string, (int, int)>
        {
            { "Sheets", (0, BaseFrames) },
            { "Actions", (BaseFrames, ActionFrames) },
            { "Moments", (FirstMoment, MomentFrames) },
            { "Steps", (FirstStep, StepFrames) },
        };

        private static readonly Dictionary<string, (int first, int count)> DogAtlases = new Dictionary<string, (int, int)>
        {
            { "Sheets", (0, DogFrames) },
        };

        // A dog's single sheet: 32 poses, four across, on the same 340 by 240 cells and floor line as the cats'.
        private IEnumerator LoadDog(Entry entry)
        {
            var got = new byte[1][];
            yield return FetchAll(new[] { entry.file }, got, true, false);
            var sheet = got[0];
            if (asked != entry || sheet == null)
                yield break;
            try
            {
                var texture = Decode(sheet, entry.file);
                var stand = Bounds(texture, 4, DogColumns);
                StandHeight = stand.height;
                StandLength = stand.width;
                SeatHeight = Bounds(texture, 20, DogColumns).height;
                Slice(texture, DogColumns, DogFrames, 0);
                Finish(texture, entry);
                HasMoments = HasSteps = false;
                Shown = entry;
                Ready = true;
            }
            catch (Exception error)
            {
                Debug.LogWarning("The dog motion sheet for " + entry.id + " could not be used: " + error.Message);
                foreach (var asset in assets)
                    UnityEngine.Object.Destroy(asset);
                assets.Clear();
                Array.Clear(frames, 0, frames.Length);
            }
        }

        private IEnumerator Load(Entry entry)
        {
            var got = new byte[4][];
            yield return FetchAll(new[] { entry.file, entry.actionFile, entry.momentFile, entry.stepFile }, got, false, false);
            byte[] sheet = got[0], actions = got[1], moments = got[2], steps = got[3];
            if (asked != entry || sheet == null || actions == null)
                yield break;
            try
            {
                var baseTexture = Decode(sheet, entry.file);
                var actionTexture = Decode(actions, entry.actionFile);
                // The background cut-out left the edge under each walk and stand drawing's belly jagged: tidy it (SheetRepair).
                SheetRepair.Mend(baseTexture, 6, Cell, CellHeight, StandFrame + 1);
                Measure(baseTexture);
                SeatHeight = Bounds(baseTexture, 34, 6).height;
                Slice(baseTexture, 6, BaseFrames, 0);
                Slice(actionTexture, 3, ActionFrames, BaseFrames);
                Finish(baseTexture, entry);
                Finish(actionTexture, entry);
                HasMoments = false;
                if (moments != null)
                {
                    var momentTexture = Decode(moments, entry.momentFile);
                    Slice(momentTexture, 4, MomentFrames, FirstMoment);
                    Finish(momentTexture, entry);
                    HasMoments = true;
                }

                HasSteps = false;
                if (steps != null)
                {
                    var stepTexture = Decode(steps, entry.stepFile);
                    SheetRepair.Mend(stepTexture, 6, Cell, CellHeight, StepFrames);
                    Slice(stepTexture, 6, StepFrames, FirstStep);
                    Finish(stepTexture, entry);
                    HasSteps = true;
                }

                Shown = entry;
                Ready = true;
            }
            catch (Exception error)
            {
                Debug.LogWarning("The cat motion sheets for " + entry.id + " could not be used: " + error.Message);
                foreach (var asset in assets)
                    UnityEngine.Object.Destroy(asset);
                assets.Clear();
                Array.Clear(frames, 0, frames.Length);
            }
        }

        // The sheet as it is shown: in its palette's colour if the look has one, and only on the graphics card.
        private static void Finish(Texture2D texture, Entry entry)
        {
            if (entry.Dye != null)
            {
                var pixels = texture.GetPixels32();
                Colour(pixels, entry.Dye);
                texture.SetPixels32(pixels);
            }

            texture.Apply(false, true);
        }

        // Puts pixels in a palette's colour (null for none).
        internal static void Colour(Color32[] pixels, SideDye dye)
        {
            if (dye == null)
                return;
            for (var i = 0; i < pixels.Length; i++)
            {
                var pixel = pixels[i];
                if (pixel.a == 0)
                    continue;
                var (r, g, b) = dye.Of(pixel.r, pixel.g, pixel.b);
                pixels[i] = new Color32(r, g, b, pixel.a);
            }
        }

        private static string Address(string file, bool dog, bool hd) =>
            (hd ? dog ? DogHdBase : CatHdBase : dog ? DogRemoteBase : RemoteBase) + file;

        // The Editor has the files in the repository's art folder.
        private static byte[] Local(string file, bool dog, bool hd)
        {
#if UNITY_EDITOR
            var local = System.IO.Path.GetFullPath(System.IO.Path.Combine(UnityEngine.Application.dataPath,
                "../../art/" + (dog ? "dog-motion" : "cat-motion") + (hd ? "-hd" : ""), file));
            if (System.IO.File.Exists(local))
                return System.IO.File.ReadAllBytes(local);
#endif
            return null;
        }

        // A sheet's bytes; `done` is not called when it can't be had.
        public static IEnumerator Fetch(string file, Action<byte[]> done, bool dog = false, bool hd = false)
        {
            var local = Local(file, dog, hd);
            if (local != null)
            {
                done(local);
                yield break;
            }

            using (var request = UnityWebRequest.Get(Address(file, dog, hd)))
            {
                yield return request.SendWebRequest();
                if (request.result == UnityWebRequest.Result.Success)
                    done(request.downloadHandler.data);
                else
                    Debug.LogWarning("Cat motion art " + file + " could not be fetched: " + request.error);
            }
        }

        private Texture2D Decode(byte[] bytes, string name)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            assets.Add(texture);
            texture.name = "Cat motion " + name;
            if (!texture.LoadImage(bytes, false))
                throw new InvalidOperationException(name + " is not a readable PNG.");
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            return texture;
        }

        // Slices a sheet's cells from its top left, each pivoted on the floor line.
        private void Slice(Texture2D texture, int columns, int count, int first)
        {
            int rows = (count + columns - 1) / columns;
            if (texture.width < columns * Cell || texture.height < rows * CellHeight)
                throw new InvalidOperationException("a sheet is smaller than its " + columns + " columns and " + rows + " rows.");
            for (int i = 0; i < count; i++)
            {
                var rect = new Rect(i % columns * Cell, texture.height - (i / columns + 1) * CellHeight, Cell, CellHeight);
                var sprite = Sprite.Create(texture, rect, new Vector2(.5f, Floor / (float)CellHeight), PixelsPerUnit, 0,
                    SpriteMeshType.FullRect);
                sprite.name = "Cat motion " + (first + i);
                assets.Add(sprite);
                frames[first + i] = sprite;
            }
        }

        // The drawn bounds of the standing pose (frame 32: column 2, row 5).
        private void Measure(Texture2D texture)
        {
            var stand = Bounds(texture, 32, 6);
            StandHeight = stand.height;
            StandLength = stand.width;
        }

        // A base frame's drawn width and height above the floor line, in pixels.
        private static (int width, int height) Bounds(Texture2D texture, int frame, int columns)
        {
            int x0 = frame % columns * Cell, y0 = texture.height - (frame / columns + 1) * CellHeight;
            var pixels = texture.GetPixels(x0, y0, Cell, CellHeight);
            int top = -1, left = Cell, right = -1, bottom = CellHeight;
            for (int y = 0; y < CellHeight; y++)
            {
                for (int x = 0; x < Cell; x++)
                {
                    if (pixels[y * Cell + x].a < .4f)
                        continue;
                    top = Mathf.Max(top, y);
                    bottom = Mathf.Min(bottom, y);
                    left = Mathf.Min(left, x);
                    right = Mathf.Max(right, x);
                }
            }

            return (right < 0 ? 220 : right - left, top < 0 ? 150 : top - Mathf.Max(bottom, Floor - 4));
        }

        private static Entry Lookup(string id, PetStage stage, CoatState fur) => LookupIn(Catalog(), id, stage, fur);

        private static Entry LookupIn(Dictionary<string, Entry> all, string id, PetStage stage, CoatState fur)
        {
            // A hairless cat (Sphynx) and the street cats have only a neat coat.
            if (all.TryGetValue(Key(id, stage, fur), out var entry) || all.TryGetValue(Key(id, stage, CoatState.Neat), out entry))
                return entry;
            return null;
        }

        private static string Key(string id, PetStage stage, CoatState fur) => id + "|" + stage + "|" + fur;

        private static PackedFrames.PackedEntry FindHd(Entry entry)
        {
            var all = entry.dog ? dogHdCatalog ?? (dogHdCatalog = ReadHdCatalog("BAIby/DogMotion/hd"))
                : hdCatalog ?? (hdCatalog = ReadHdCatalog("BAIby/CatMotion/hd"));
            return all.TryGetValue(entry.id + "|" + entry.stage + "|" + entry.fur, out var hd) ? hd : null;
        }

        // The 2x catalog: only a scale-2 trimmed-parts-v1 catalog is understood; anything else is left out.
        private static Dictionary<string, PackedFrames.PackedEntry> ReadHdCatalog(string path)
        {
            var catalog = new Dictionary<string, PackedFrames.PackedEntry>();
            var asset = Resources.Load<TextAsset>(path);
            if (asset == null)
                return catalog;
            try
            {
                var file = JsonUtility.FromJson<PackedFrames.PackedCatalog>(asset.text);
                if (file != null && file.scale == PackedFrames.Scale && file.format == PackedFrames.Format)
                    foreach (var entry in file.entries ?? Array.Empty<PackedFrames.PackedEntry>())
                        if (entry?.pages != null && entry.pages.Length > 0)
                            catalog[entry.id + "|" + entry.stage + "|" + entry.fur] = entry;
            }
            catch (Exception error)
            {
                Debug.LogWarning("The HD motion catalog " + path + " could not be read: " + error.Message);
            }

            Resources.UnloadAsset(asset);
            return catalog;
        }

        private static Dictionary<string, Entry> Catalog() => catalog ?? (catalog = ReadCatalog("BAIby/CatMotion/catalog", false));

        private static Dictionary<string, Entry> DogCatalog() => dogCatalog ?? (dogCatalog = ReadCatalog("BAIby/DogMotion/catalog", true));

        private static Dictionary<string, Entry> ReadCatalog(string path, bool dog)
        {
            var catalog = new Dictionary<string, Entry>();
            var asset = Resources.Load<TextAsset>(path);
            if (asset == null)
            {
                Debug.LogWarning("The " + (dog ? "dog" : "cat") + " motion catalog is missing, so they keep their front-facing drawings.");
                return catalog;
            }

            try
            {
                var file = JsonUtility.FromJson<CatalogFile>(asset.text);
                foreach (var entry in file.entries ?? Array.Empty<Entry>())
                    if (Enum.TryParse<PetStage>(entry.stage, out var stage) && Enum.TryParse<CoatState>(entry.fur, out var fur))
                    {
                        entry.dog = dog;
                        catalog[Key(entry.id, stage, fur)] = entry;
                    }
            }
            catch (Exception error)
            {
                Debug.LogWarning("The " + (dog ? "dog" : "cat") + " motion catalog could not be read: " + error.Message);
            }

            Resources.UnloadAsset(asset);
            return catalog;
        }

        [Serializable]
        private sealed class CatalogFile
        {
            public Entry[] entries;
        }

        [Serializable]
        public sealed class Entry
        {
            public string id;
            public string stage;
            public string fur;
            public string file;
            public int stridePx;
            public string actionFile;
            public int pawX;
            public int pawY;
            public string momentFile;
            public int landingX;
            public int cheekX;
            public int curlEdge;
            public string stepFile;
            // A dog's (DogMotion): where its nose and its sleeping back end, in cell pixels.
            public int sniffEdge;
            public int sleepEdge;
            [NonSerialized] public bool dog;
            [NonSerialized] private Dictionary<PetCoat, Entry> dyed;

            // The palette its drawings are dyed in; null for a coat they are drawn in.
            public SideDye Dye { get; private set; }

            // The same drawings in a palette's colour: always the same entry for a palette, so entries can be compared.
            public Entry Dyed(SideDye dye)
            {
                dyed ??= new Dictionary<PetCoat, Entry>();
                if (dyed.TryGetValue(dye.Palette, out var known))
                    return known;
                known = (Entry)MemberwiseClone();
                known.dyed = null;
                known.Dye = dye;
                return dyed[dye.Palette] = known;
            }
        }
    }
}
