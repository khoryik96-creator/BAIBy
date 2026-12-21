# Art brief: sharper moving cats and dogs (motion sheets at 2×)

**For:** the artist who made the cat motion collection (version 9, full colour) and the dog cartoon edition
(version 3).
**Why:** on a phone the moving pets look blurry next to the still portraits. The game now draws at the screen's own
pixel density (up to 3×). A walking cat fills about 570 device pixels across, but in the motion sheets the cat is only
about 160 pixels wide, so it is stretched about 3.6 times. The sitting and sleeping portraits (476 × 610) are stretched
less than 1.5 times and stay crisp. The moving pets need roughly twice the pixels.

## What to make

The same animation at **twice the resolution**: every pose, frame order, timing, pivot and facing exactly as today,
with every pixel measurement doubled. Nothing about the motion changes. Only the drawings get sharper.

- **Redraw or re-render at 2×.** Don't enlarge the existing 340 × 240 frames. A plain resize keeps the blur. An
  upscaler is acceptable only if the outlines come out as clean as the portraits' (see "How we'll check").
- **Outlines scale too:** the chocolate outline should be twice as many pixels wide, so it looks the same at the larger
  size, with a clean anti-aliased edge (no halo, no stair steps, no grey fringe on dark or light backgrounds).
- **Same look:** colours, contour shading, glossy eyes and coat markings as in cat version 9 and dog version 3.

### Cats (from `art/cat-motion`, version 9)

| Atlas | Today | At 2× |
| --- | --- | --- |
| Sheets (44 frames, 6 columns × 8 rows) | 2040 × 1920, cells 340 × 240 | cells 680 × 480 |
| Actions (9 frames) | 1020 × 720 | cells 680 × 480 |
| Moments (16 frames) | 1360 × 960 | cells 680 × 480 |
| Steps (32 in-between walk frames) | 2040 × 1440 | cells 680 × 480 |
| RoomStill (seated and sleep stills) | 340 × 240 | 680 × 480 |

The floor line is 54 px from the bottom of a cell (27 today). The pivot stays the same fraction of the cell. Frames 34
(seated) and 37 (asleep) still match the room stills pixel for pixel.

### Dogs (from `art/dog-motion`, version 3)

| Atlas | Today | At 2× |
| --- | --- | --- |
| Sheets (32 poses, 4 columns × 8 rows) | 1360 × 1920, cells 340 × 240 | cells 680 × 480 |
| Room (awake and sleep stills, frames 20 and 13) | 340 × 240 | 680 × 480 |

The pivot stays (0.5, 0.1125). Props (ball, bone, butterfly) at 2× as well.

## Keep memory in check: trim and pack the frames

At 2× a full-cell sheet takes four times the memory (a cat's four atlases would be about 140 MiB decoded, too much for
a phone browser). Most of each cell is empty space around the pet, so **trim each frame to its visible pixels and pack
the frames tightly** into atlas pages:

- Each page is a transparent RGBA PNG of at most **2048 × 2048** (4096 × 4096 only if a set can't fit otherwise).
  A set may use several pages.
- Beside each page, a JSON file lists every frame with:
  - its zero-based **frame** number (the same numbering as today);
  - its rectangle in the page (**x, y, w, h**, top-left origin);
  - where that rectangle sits inside the full 680 × 480 cell (**offsetX, offsetY**, top-left origin), so the game can
    put it back exactly where it was.
- Leave 2 px of transparent padding around each packed frame, and don't rotate frames.
- **Budget:** all atlases for one cat (one breed, coat, age and fur stage) together at most **48 MiB** decoded as RGBA32
  (width × height × 4 for every page). For one dog, at most **16 MiB**.

## The catalog

Keep `catalog.json` in the same shape, with the same ids, stages, fur stages and file fields, plus:

- `"scale": 2` at the top level;
- `frameWidth` 680, `frameHeight` 480 (and `floorFromBottom` 54 for cats);
- for each atlas, its page files, the frame JSON files and SHA-256 hashes;
- **every measurement the game uses stays in today's 1× units** (cats: `stridePx`, `pawX`, `pawY`, `landingX`,
  `cheekX`, `curlEdge`; dogs: `sniffEdge`, `sleepEdge`, prop positions), so the game only divides by `scale` once.

## Start with a pilot

Before the full collection, send a pilot for review:

- **Cat:** British Shorthair, Cream, Kitten and Grown, Neat and Overgrown, all four atlases and both room stills.
- **Dog:** Corgi, its first coat, Puppy and Grown, Neat.

After the pilot is approved, do the rest: all 200 cat sets (including Street, Neighborhood and the five new breeds:
Persian, Norwegian Forest Cat, French Bulldog, Shih Tzu, Pekingese) and all dog sets.

## How we'll check

- Side by side at 3× zoom (a phone's pixel density), the moving pet's outline is as sharp as its portrait's.
- Laid over the 1× frames scaled up 2×, every frame lines up: same pose, same place, same floor line.
- No halos on light or dark backgrounds. The alpha keeps soft fur edges.
- Every frame number from today is present in the frame JSON. Every hash matches. Each set is within the memory budget.
- `Review.html` and `Moments.html` (and the dog `Review.html`) play the new sheets correctly.

## Delivery

On new branches with the same folder layout as today: `art/cat-motion-hd` (folder `art/cat-motion-hd`) and
`art/dog-motion-hd` (folder `art/dog-motion-hd`), each with an updated README and check script. Keep the 1× sets
unchanged: the game keeps them as a fallback until the 2× sets are loaded.

## Status: pilot delivered and in the game

The pilot arrived on `art/cat-motion-hd` (commit `be4bd140`: cream British Shorthair, kitten and grown, neat and
overgrown) and `art/dog-motion-hd` (commit `1208dc65`: red Corgi, puppy and grown). Both are copied into this branch
under `art/` and checked by `tests/motion-hd.test.mjs`. What we checked:

- Every page and map matches its hash; pages are at most 2048 px; the sets take 38–47 MiB (cat) and 9–14 MiB (dog).
- Every frame of every atlas is present. Put back together and halved, each frame overlays its 1× frame (alpha overlap
  at least 0.996 for the cats, 0.9997 for the Corgi; colour within 6 levels on average). Stride, paw and edge
  measurements are unchanged.
- The outlines are clean at 2× (see `art/cat-motion-hd/Comparison.png`).

The frames are made with super-resolution from the 1× drawings, so the belly keeps the arch the 1× cut-out left, but
with a clean outline along it, so the game leaves it as drawn. (Filling it in, as the game first did, made the belly
change shape from frame to frame.) The 1× sheets now get a lighter touch: their jagged arch is smoothed and outlined,
not filled.

The game loads these sets through `PackedFrames`: on load every frame is put back together in memory, cropped
to the drawing and kept as its own texture, and the pages are let go. Assembling frames on the graphics card instead
would need texture copies, which WebGL and many Android phones can't do. Cropped frames take up to about 59 MiB for a
grown cat and 11 MiB for a Corgi (a 1× cat takes about 34 MiB); while a set loads, its pages take their 38–47 MiB on
top for a moment. Every other look, and any page that fails its hash, keeps the 1× sheets. The moment props (mouse, quilt, butterfly, yarn,
ball) now ship at 2×.

## Status: every set delivered and in the game

The rest, briefed in [art-brief-motion-hd-all.md](art-brief-motion-hd-all.md), arrived on the same branches: all 242
cat sets (`art/cat-motion-hd` at `79817f69`) and all 276 dog sets (`art/dog-motion-hd` at `d43f8e16`), the pilot sets
redone among them. Every page and map (2,002 files) matches its catalog hash, every page fits 2048 px, and every set
is within budget (cats up to 48 MiB, dogs up to 16 MiB). The artist's checks put each frame within 0.03 px of its 1×
frame with an alpha overlap of at least 0.99.

The art is 2.4 GiB, so it stays on the art branches: the game fetches the pages from those commits (`CatWalk`), and
`art/cat-motion-hd` and `art/dog-motion-hd` here keep only the catalogs (shipped unchanged as `hd.json`) and the
artist's `Checks.json`. `tests/motion-hd.test.mjs` checks that every 1× look has 2× art and checks a sample of
pages against the pinned commits when the clone has them. A neighbourhood cat visiting loads its own 2× set as well.
