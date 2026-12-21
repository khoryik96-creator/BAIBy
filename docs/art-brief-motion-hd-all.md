# Art brief: every cat and dog at 2× (after the pilot)

> **Delivered:** all 242 cat sets (`art/cat-motion-hd` at `79817f69`) and all 276 dog sets (`art/dog-motion-hd` at
> `d43f8e16`) are in the game. See the status in [the pilot brief](art-brief-motion-hd.md).

**For:** the artist who made the 2× pilot (`art/cat-motion-hd` at `be4bd140`, `art/dog-motion-hd` at `1208dc65`).
**Why:** the pilot is in the game and the moving cream kitten is now as crisp as its portrait. Every other pet
still walks on the 1× sheets. On a phone those sheets are stretched about 3.6 times, so their outlines look jagged and
soft. This brief asks for the same 2× treatment for every other set, plus one change for the cats: **draw the belly
properly.**

Everything in [the pilot brief](art-brief-motion-hd.md) still applies: same frames, order, timing, pivots, facing and
measurements, outlines twice as wide with clean anti-aliased edges, and the same packed format, catalog and budget.
This page lists only what is new.

## 1. Draw the belly, don't keep the cut-out

The 1× cat walk and stand frames had the background cut away between the legs with a rough scoop, so the underside of
the body is a jagged notch. The cat pilot was made from those frames, so it kept the same arch (cleanly outlined, but
still a scoop rather than a belly). In this round:

- **The underside is drawn as a belly:** a soft, natural curve from the front legs to the back legs, with the same
  outline as the rest of the body. No notch, no bite, no stair steps, no gap of background showing through the body.
- **The shape holds still.** From frame to frame the belly moves only with the body: a slight bob with the stride and
  the breath. It must not grow, shrink or change shape between neighbouring walk frames. (When the game patched this
  itself, the shape changed every frame and players saw a "distorted" belly.)
- **The far legs** are drawn behind the body and joined to it, not clipped off where the old cut-out was.
- **Fur stages:** a Fluffy or Overgrown belly hangs a little lower with soft fur tufts along the outline, but follows
  the same rules.
- Kittens matter most: their round bodies make the old scoop most obvious.

This applies to the cats' walk, step and stand frames (Sheets and Steps). Sitting, lying, sleeping and moment frames
already have a drawn underside, and so do all the dog frames: keep those as they are, just sharper.

## 2. Redraw at 2×, or upscale and then fix the belly

Super-resolution from the 1× frames gave the pilot clean outlines, so it is fine for everything except the belly. If
you upscale, repaint the belly afterwards as described above. A plain resize is still not acceptable.

## 3. Keep each frame tight

The game cuts each frame out to its visible pixels when it loads, so a stray faint pixel far from the pet (a speck of
shadow, a fur wisp left in a corner) makes that frame's texture much bigger. Keep the area around each frame fully
transparent (alpha 0) apart from the pet itself and its soft fur edge.

## What to make

Every set in today's 1× catalogs (`art/cat-motion` version 9 and `art/dog-motion` version 3) that is not already in
the pilot, with the same ids, stages and fur stages:

**Cats: 238 sets** (242 in the catalog, minus the pilot's four). Every design as Young and Grown, in Neat, Fluffy and
Overgrown, except Sphynx, Street and Neighborhood, which are Neat only:

| Breed | Coats |
| --- | --- |
| Bengal | Brown, Golden, Silver |
| British Shorthair | Blue, Cream (Fluffy only; Neat and Overgrown are in the pilot), Silver |
| Calico | Cream, Tricolor |
| Domestic Shorthair | Black, Cream, Ginger, Gray, White |
| Maine Coon | Brown, Red, Silver |
| Norwegian Forest Cat | Brown, Red, Silver |
| Persian | Black, Blue, Cream, White |
| Ragdoll | Blue, Lilac, Seal |
| Russian Blue | Blue |
| Siamese | Blue, Lilac, Seal |
| Sphynx | Black, Cream, Gray |
| Tabby | Brown, Ginger, Silver |
| Tuxedo | Black, Gray |
| Street | Bara, Biskut, Oyen, OyenLean, Susu |
| Neighborhood | Bean, Kopi, Marble, Noodle, Pipit, Socks, Soot, Toast |

**Dogs: 274 sets** (46 designs × Young and Grown × Neat, Fluffy and Overgrown, minus the pilot's two):

| Breed | Coats |
| --- | --- |
| Beagle | Tan, Tricolor |
| Border Collie | Black, Blue, Red |
| Corgi | Red (Fluffy and Overgrown; Neat is in the pilot), Sable, Tricolor |
| Dachshund | Black, Chocolate, Red |
| Dalmatian | White |
| French Bulldog | Blue, Brindle, Cream, Fawn |
| Golden | Cream, Golden, Red |
| Husky | Black, Gray, Red |
| Mixed Breed | Black, Brown, Cream, Tan, White |
| Pekingese | Black, Cream, Red |
| Pomeranian | Black, Cream, Orange |
| Poodle | Black, Chocolate, Cream, White |
| Samoyed | Cream, White |
| Shiba | Black, Cream, Red, Sable |
| Shih Tzu | BlackAndWhite, GoldAndWhite, LiverAndWhite |

**Redo the four cat pilot sets as well**, with the belly drawn (British Shorthair Cream kitten and grown, Neat and
Overgrown). Only their walk, step and stand frames change. The Corgi pilot sets are fine as they are.

Room stills (cat seated and asleep, dog awake and asleep) at 2× for every design, as in the pilot.

## Format (unchanged from the pilot)

- `format: "trimmed-parts-v1"`, `scale: 2`, cells 680 × 480, floor 54 px from the bottom, 2 px padding, no rotation.
- Pages are RGBA PNGs of at most 2048 × 2048, each with its frame map JSON (frame, part, x, y, w, h, offsetX,
  offsetY, top-left origin), and SHA-256 hashes for every page and map in the catalog.
- **Budget per set:** a cat at most 48 MiB decoded (the pilot took 38–47), a dog at most 16 MiB (the pilot took
  9–14).
- One `catalog.json` per species, in the pilot's shape. Each delivery adds its entries to it and keeps every earlier
  entry. Every measurement stays in 1× units (`stridePx`, `pawX`, `pawY`, `landingX`, `cheekX`, `curlEdge`,
  `sniffEdge`, `sleepEdge`, prop positions).

## Deliver in batches

There are a lot of sets, so send them in batches on the same branches (`art/cat-motion-hd`, `art/dog-motion-hd`), each
batch a commit that passes `Check.cjs`. Each batch is brought into the game once it lands, so it doesn't have to wait
for the rest. Suggested order, most
seen first:

1. **Free pets and the pilot:** Domestic Shorthair, the Street cats and Mixed Breed (every new player starts with one
   of these), then the four redone cat pilot sets.
2. **Earned breeds:** Tabby, Tuxedo, Siamese, Calico; Golden, Beagle, Shiba. Then the Neighborhood visitors.
3. **Premium breeds:** Ragdoll, Maine Coon, Bengal, the rest of British Shorthair, Russian Blue, Sphynx, Persian,
   Norwegian Forest Cat; the rest of Corgi, Poodle, Dachshund, Husky, Samoyed, Pomeranian, Dalmatian, Border Collie,
   French Bulldog, Shih Tzu, Pekingese.

Within a batch, Neat sets first: every pet starts Neat.

## How we'll check

As for the pilot, with the belly exception:

- Every hash matches, every frame number is present, pages are at most 2048 px and each set is within budget.
- Put back together and halved, each frame overlays its 1× frame: same pose, place and floor line, alpha overlap at
  least 0.99 and colour within 6 levels on average. **On the cats' walk, step and stand frames the region between
  the legs under the body is left out of the overlap**, since the belly there is now drawn where the 1× frame had a cut-out.
- Played as a walk cycle at 3× zoom, the belly keeps one smooth shape from frame to frame, with no notch or flicker.
- Outlines are as clean as the portraits', with no halo on light or dark backgrounds.
- `Review.html` and `Moments.html` (cats) and `Review.html` (dogs) play every new set.

Keep the 1× sets unchanged: the game falls back to them for any set that isn't delivered yet or fails its hash.
