# Showtime tricks: animation brief

The Showtime packs (`tricks.dog.showtime`, `tricks.cat.showtime`, $1.99 each) add six tricks for every dog or every
cat. The shop, the Tricks sheet and the training are built; until these drawings arrive each trick uses the nearest
move the motion art already draws. This brief is for the new drawings, so they drop straight in.

## The tricks, in sheet order

| Row | Dogs | Cats |
| --- | --- | --- |
| 1 | Play dead (flops over onto its back, paws up, then back up) | Play dead (a dramatic flop onto its side, paws up, then back up) |
| 2 | Spin (one full turn on the spot) | Spin (one full turn on the spot) |
| 3 | High five (one front paw raised high) | High five (one front paw raised high) |
| 4 | Wave (one front paw waving side to side) | Wave (one front paw waving side to side) |
| 5 | Dance (up on its hind legs, a little hop) | Sit pretty (sits up on its haunches, front paws tucked) |
| 6 | Peekaboo (paws over its eyes, then peeks out) | Peekaboo (paws over its eyes, then peeks out) |

## Format (match the existing motion sheets exactly)

- The same characters, style, line weight and colours as each breed's and coat's existing sheets.
- Side view, facing **right**.
- One PNG per breed, coat and stage, transparent background, cells of **340 x 240 px**.
- **6 columns**, one row per trick, 6 frames per row, in the order above (2040 x 1440 px).
- The feet rest on a floor line **27 px above the bottom of each cell** in every frame; a lying pose lies on it.
- Frames 1 and 6 of each row are the normal standing pose, so a trick starts and ends cleanly.
- Keep the full outline all the way round, including the belly and the far legs. Do **not** cut away the space between
  the legs: the current walk sheets lost their belly and far legs that way (the game repairs them at load, but new art
  should be clean).

## Files

```
art/cat-motion/Tricks/<Breed>/<Coat>/Neat/Grown.png
art/dog-motion/Tricks/<Breed>/<Coat>/Neat/Grown.png
```

Grown pets first; kittens and puppies (`Young.png`) can follow. Push them to a new branch (for example
`art/premium-tricks`), like the earlier motion packs.
