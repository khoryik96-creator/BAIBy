# BAIBy · Showtime pilot · revision 3

[Watch the side-by-side clip](Pilot.mp4) · [View the catalog](catalog.json)

![Oyen and Red Corgi performing six tricks each](Pilot.jpg)

## Review

Open `Review.html` in a browser with the Cat and Dog folders beside it. No network or package installation is needed. Select a trick to loop it, or choose Play all to cycle through the six pairs. Pause and step through the drawings using the arrows. Select one pet on narrow screens for a larger view. The dark stage helps check edges.

To download just this folder from an existing checkout, run these commands from the repo root and extract the ZIP.

```sh
git fetch origin art/tricks-hd
git archive --format=zip -o BAIBy-tricks.zip FETCH_HEAD art/tricks-hd
```

## Contents

Each grown, neat pet has 43 unique full poses, including its original sitting drawing. Frame 0 is the seat at both ends of every track. Oyen uses frame 34 of the cat pack at 79817f69a63648bd8ceea8251e724d76df78019f. Red Corgi uses front frame 20 of the dog pack at d43f8e164424aa77f9aa96defc8f7cf43cb882b0.

| Action | Additional frames | Unique poses including sit | Duration |
| --- | --- | ---: | ---: |
| Play dead | 1–9 | 10 | 3.84 s |
| Spin | 10–18 | 10 | 2.01 s |
| High five | 19–24 | 7 | 2.05 s |
| Wave | 19–22 and 25–27 | 8 | 2.30 s |
| Oyen sits pretty | 34–42 | 10 | 2.38 s |
| Corgi dances | 34–42 | 10 | 2.88 s |
| Peekaboo | 28–33 | 7 | 2.83 s |

The new poses were illustrated with image generation using each pet's HD art as reference. Each cel is a complete drawing. The high five and wave share their paw lift and return. Holds, repeated gestures, and returns reuse cels. Precise playback order is in the catalog, including three waves and two reveals. The video rounds exposure boundaries to 60 fps and holds the last seated pose briefly between pairs.

## Playback

Load only the requested set. Read `entries[].tricks[name]` as ordered pairs of frame index and seconds. Page paths are relative to this folder. For each exposure, clear a 680 × 480 transparent cell and copy the map's Tricks rectangle at (x, y, w, h) to (offsetX, offsetY) at its original pixel size. Coordinates start at top left. Pivot (340, 426) is 54 pixels above the bottom. Each frame has one part. Keep the drawing fixed for the duration, with no tween or transform.

The two pages per set have two transparent pixels of padding on each side. The offline viewer embeds timing and crop records to avoid JSON fetches on local files. If installed, Node.js and sharp can run `node verify.cjs` here to validate the hashes, placements, transparent gutters, reference sits, frame uniqueness and playback tracks.

This is an art review branch. The game and existing art packs are unchanged.

## Catalog expansion in review

The two painted sets above are the pilot. Additional entries marked `vector-draft` are a separate work in progress. Each was rendered from original vector poses with breed and coat settings. They have simpler shading, shape and markings than the painted sets. Their sitting frames match the HD catalogs exactly. Inspect the transitions and silhouettes before enabling these in the game. Review.html currently focuses on the pilot. No everyday trick assets have been replaced.
