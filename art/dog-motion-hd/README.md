# BAIBy · Red Corgi · 2× motion pilot

[Full-size comparison](Comparison.png) · [Catalog](catalog.json) · [Verification](Checks.json)

![Walk comparison on light and dark backgrounds](Comparison.png)

Open **Review.html** from an extracted copy of this directory. Keep Packed.js, Sheets and Props alongside it. The offline viewers use the existing timing tracks and a 3× canvas. Test both directions and backgrounds. The comparison uses the same walking pose at equal display size. The portrait on the right is a separate reference drawing.

This is a review branch. The Unity loader, live game and 1× graphics are unchanged. The pilot only covers the sets below. Keep 1× active for all other choices and until HD loading completes.

| Set | Pages | RGBA32 MiB | Most pieces in a frame |
| --- | ---: | ---: | ---: |
| Corgi/Red/Grown/Neat | 1 | 13.70 | 1 |
| Corgi/Red/Young/Neat | 1 | 9.25 | 1 |

Page memory is the sum of width × height × 4, once per page of one active set. The limit is 16 MiB. Standalone stills, shared props, staging, browser copies and mipmaps are outside that page metric. Disable mipmaps and power-of-two expansion. A reusable 680 × 480 RGBA buffer costs another 1.25 MiB. Release old sets and CPU copies promptly.

## Packed loader

1. Choose the exact id, stage and fur from catalog.json. Stage Young means puppy. Source revision [1× dog v3](https://github.com/khoryik96-creator/BAIBy/tree/b50c4561dc74eea1eba12b1c1cb8828cb6e646ba/art/dog-motion).
2. Require scale 2 and format trimmed-parts-v1. Load each entry in pages once. Each gives file, sha256, map, mapSha256, width and height. atlasPages lists zero-based page indices by logical atlas. Legacy file fields point to the first contributing PNG for each atlas. Multiple atlases can share one PNG. Use pages and the maps to locate frames. The source field records the old sheet paths and hashes.
3. Each adjacent JSON contains frames. Group records from every contributing page by (atlas, frame). Both page and cell coordinates start at top left. Copy x, y, w, h to offsetX, offsetY on a cleared 680 × 480 cell. Use integer copies without filtering or rotation. Each rectangle has a separate two-pixel transparent gutter outside the reported bounds.
4. Each dog frame has one rectangle. The part field is zero. The viewer applies direction and transforms to the reconstructed sprite.
5. The pivot in cell pixels is (340, 426) from top left or (0.5, 0.1125) normalized from bottom left. The floor is 54 pixels from bottom. Draw at 340 × 240 logical units after dividing pixel dimensions by scale once. Preserve sniffEdge, sleepEdge and the prop coordinates in their original 1× units. Do not divide them again.
6. Validate all hashes before switching sets. A missing page or map should leave the fallback active. Packed.js includes the same maps in the offline viewer to avoid a local JSON fetch. Game code can use the adjacent JSON directly.

## Frame numbering

Sheets 0–31 follow the frames array. Room images are exact decoded copies of pose 20 (awake) and 13 (sleep). Ball, Open, Folded and Bassinet are supplied at 2×. The chew poses include the bone. The carry poses include their ball. No additional bone sprite is needed.

## Verification and provenance

Run `node Check.cjs ../dog-motion` from here with Node 22+ and sharp 0.35 available. Without the sibling source, `node Check.cjs` still checks page and map hashes, props, bounds, transparent gutters, budget, frame completeness, pixel reconstruction and still equality. frameRgbaSha256 covers unpremultiplied row-major RGBA bytes for the entire cell before packing. The source check also compares alpha coverage and centroids against each original frame, plus contact measurements. See Checks.json for observed results.

The HD export uses [Real-ESRGAN animevideov3](https://github.com/xinntao/Real-ESRGAN/releases/tag/v0.2.5.0) super-resolution, integrating its 4× residuals at 2×. Edge colour is extended before inference. Alpha is reconstructed separately with subpixel coverage. Fine lines and highlights are inferred from the 1× source and can vary slightly. Inspect motion at target size on a phone before wider production. No runtime model is needed.
