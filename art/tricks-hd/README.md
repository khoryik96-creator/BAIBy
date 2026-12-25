# BAIBy · Showtime

[Watch the painted pilot](Pilot.mp4) · [Open the timing data](catalog.json) · [Check coverage](Coverage.csv) · [View a draft comparison](Drafts.jpg) · [Watch draft examples](Drafts.mp4)

![Oyen and the red Corgi](Pilot.jpg)

## Review the artwork

There are 242 cat sets and 276 dog sets across both HD catalogs, including young and grown variants in their available fur lengths. With six Showtime tracks per set, this covers 3,108 tracks. The 516 vector drafts are for review before integration.

Open Review.html locally beside the extracted Cat and Dog folders. The menus select the breed, coat, age and fur length. The viewer decodes only the active pair. Choose a trick to loop it. Use Original on left to compare against the HD seated drawing, dark stage to inspect transparent edges and the arrows to step through the timeline.

The default pair uses the two painted pilot sets. The revised Play dead lasts 3.84 seconds, with a longer hold on the back and a one-eye peek. Spin uses eight new directional views and a starting crouch. Timings are stored in seconds.

The additional sets are **vector drafts for art review**. Their seated drawings are the exact HD originals. In motion their shading is simpler, individual features and markings are approximate, and moving from the seat to the first pose may visibly change the silhouette. Long coats and the side-facing portraits especially need visual review. Keep automatic rollout disabled while these are under review. The catalog records either `pilot` or `vector-draft` in each entry's `reviewStatus`.

## Get just the art

In an existing checkout, run these commands and extract the ZIP.

```sh
git fetch origin art/tricks-hd
git archive --format=zip -o BAIBy-tricks.zip FETCH_HEAD art/tricks-hd
```

## Data contract

Cells are 680 × 480 RGBA. Read the named track in `entries[].tricks` as ordered pairs of drawing index and duration in seconds. Load only the selected set. All page paths are relative to this folder. Restore each page rectangle at its original pixel dimensions at offsetX, offsetY on the cleared cell. Coordinates start at the top left. The floor pivot is (340, 426). Use point-in-time exposure changes without interpolating position, scale or rotation. Each frame has one part. The maps exclude the two pixels of transparent padding around each drawing.

| Trick | Frame numbers after the original sit | Time in seconds |
| --- | --- | ---: |
| Play dead | 1–9 | 3.84 |
| Spin | 10–18 | 2.01 |
| High five | 19–24 | 2.05 |
| Wave | 19–22, 25–27 | 2.30 |
| Sit pretty, cats | 34–42 | 2.38 |
| Dance, dogs | 34–42 | 2.88 |
| Peekaboo | 28–33 | 2.83 |

Both endpoints use frame 0, the pose from frame 34 in art/cat-motion-hd or frame 20 in art/dog-motion-hd. Each set has 43 separate drawings including the seat. The paw lift is shared between wave and high five within a set. The catalog includes return paths, pauses and repeated gestures. With Node and sharp available, run `node verify.cjs` in this folder to check the pages and frame data.

## Scope

This branch contains graphics and an offline review tool. No game code or other art pack has changed. All six Showtime actions per species are included. In PetProfile.cs, the other 19 tricks are everyday actions and use separate art.

- Cat actions include stretch, loaf, big yawn, ear scratch, roll over, pounce, make biscuits, tail chase, catch and zoomies.
- Dog actions include sit, paw, shake it off, beg, roll over, sing, play bow, fetch and zoomies.

Tail chase is CatChase, number 107. It currently alternates poses 59 and 60 with movement around a circle in CatMoment.cs. Keep it separate from CatSpin, number 121.
