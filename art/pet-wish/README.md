# BAIby · Pet Wish illustrations

![Five new pets in their starter coats](Preview/Lineup.jpg)

[Room and motion comparison](Preview/Motion.jpg) · [All 17 coats](Preview/Coats.jpg) · [Neck wear](Preview/Wear.jpg) · [Art packs](Packs)

This branch supplies graphics for the five breeds proposed in [Pet Wish](../../docs/gacha.md). It leaves the game, player data, purchase logic and breed registration untouched. The IDs below are proposals from the design branch. Check availability against the target build.

| Pet | Proposed ID | Coats in order |
| --- | --- | --- |
| Persian | 112 | White, Cream, Blue, Black |
| NorwegianForestCat | 113 | Brown (tabby), Silver, Red |
| FrenchBulldog | 212 | Fawn, Cream, Brindle, Blue |
| ShihTzu | 213 | GoldAndWhite, BlackAndWhite, LiverAndWhite |
| Pekingese | 214 | Red, Cream, Black |

## Handoff

Download the shared ZIP and any coat ZIPs from **Packs**. Extract them into the same empty directory. Each coat includes its own catalog additions. For a complete import from an existing checkout, use the following commands from its root. The only files extracted are under a new temporary directory.

```bash
git fetch origin art/pet-wish-five
work=$(mktemp -d)
git archive FETCH_HEAD art/pet-wish | tar -xf - -C "$work"
cd "$work/art/pet-wish"
sha256sum -c SHA256SUMS
mkdir "$work/expanded"
for pack in Packs/*.zip; do unzip -q "$pack" -d "$work/expanded"; done
echo "$work/expanded"
```

- **PetArt** contains transparent PNGs at the existing species dimensions with four clear rows below the paws. Preserve the species, breed, coat and pose paths. The neat coat sits at the coat root. Fluffy and Overgrown sit underneath. Use the current PNG import process for Unity's .bytes resources. Keep the Wear directory at breed level. The flat alpha layers are for the four room poses. The Shih Tzu's coral topknot belongs to its drawing and stays when neck wear is removed.
- **Shared-Wear-and-Faces** supplies 60 neck layers and the Eyes.add.txt and Mouths.add.txt rows. Merge the rows by species, breed and pose into the existing tables. They describe the awake images in top-left pixels. Check eye closure, mouth replacement and neck placement in the target build before release.
- **cat-motion** and **dog-motion** each use the existing 340 × 240 cells with floor pivot (170, 213). Add the entries from the appropriate Index file to the existing catalog by id, stage and fur. If installing selected coats, use their individual catalog files instead. Keep existing pets. Paths are relative to the corresponding motion folder. Merge once.
- **Cats** use the v9 layout. Sheets has 6 × 8 cells, Steps 6 × 6, Actions 3 × 3, Moments 4 × 4. Use 44, 32, 9 and 16 cells in row order. Hold Sheets 34 and 37 for idle and rest. RoomStill contains pixel-matched copies.
- **Dogs** use the v3 layout of four columns and eight rows. The catalog includes the 32 frame names. Hold 7 and 13 for idle and rest. Room has the matching copies. The turquoise ball and chew bone are illustrated into their action frames.
- **cat-reactions** contains a manifest and offline HTML viewer per coat. Open the viewer in place after extraction. Use the manifest paths relative to cat-reactions. Each of the 42 variants has four single-play sheets at 30 fps with 176 × 176 cells. Use normalized pivot (0.48125, 0.1475) from bottom left. Suspend tap bounce, directional travel and overlays for the clip. The first and last frame share the same annoyed pose.

## Art and checks

Each breed has its own four room illustrations and two sets of 16 everyday key poses. Each cat also has 16 reaction keys. Alternate coats use palette variations. Grooming adds silhouette changes, subtle on the short-haired Frenchie. Active poses share an age-scaled drawing, while young and grown idle and sleep have separate illustrations.

The timings reuse key poses with holds. In particular the 64 cat walking samples use four drawn contacts with small shifts over each step. This is a limited animation pass. Small differences in fur markings, head turns and paw placement remain. Check stride, prop contact, grooming, swat timing and transition scale in Unity. The files have been checked offline only.

[Coverage](Index/coverage.json) records 204 room images, 60 wear layers, 228 everyday atlases, 204 matched stills and 168 reaction sheets. Checks cover PNG size, transparency, room floor margin, nonempty frames, reaction margins, checksums, equality of decoded idle and sleep pixels and ZIP integrity. No illustrations from the earlier simplified draft are included.
