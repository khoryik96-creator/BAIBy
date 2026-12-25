# Art brief: tricks for cats and dogs (and clothes for the street cats)

**For:** the artist who made the moving cats and dogs (`art/cat-motion-hd`, `art/dog-motion-hd`).
**Why:** a pet can learn 15 or 16 tricks. All 31 were played in the game on a phone-sized screen. Twelve of them have no
animation of their own: the pet does a different trick instead. Seven more have one drawing, or one drawing that the
game rocks from side to side, which makes the pet look like a paper cut-out.

**Start with a pilot:** all six new cat tricks for grown Oyen (`Street/Oyen`, Grown, Neat) and all six new dog tricks for
the grown red Corgi (`Corgi/Red`, Grown, Neat). Everything else waits until the pilot is approved.

## 1. Twelve tricks with no animation (make these first)

Each one starts and ends in the pet's own sitting drawing (cat frame 34; dog frame 7 from the side, or 20 facing you), so it
joins on without a jump. They belong to the Showtime tricks, which players pay for, so they matter most.

### Cats

| Trick | What plays today | What to draw |
| --- | --- | --- |
| Play dead | Roll over | Freezes with wide eyes, wobbles, flops on its side with legs out and tongue showing. Lies still. One eye opens to peek, then it sits up again. |
| Spin | Tail chase | Turns once all the way round on the spot, on its feet, seen from the side, the back, the other side and the front. Tail up, proud face at the end. |
| High five | Reaching for a butterfly | Sits, lifts one front paw high with the pads facing you, holds it there for a clap, puts it down. |
| Wave | Reaching for a butterfly | Sits, lifts one front paw beside its face and waves it left and right three times, smiling. |
| Sit pretty | Washing | Rises on its back legs with both front paws tucked at its chest, balances a moment, comes down softly. |
| Peekaboo | Washing | Covers both eyes with its front paws, waits, then opens them with a happy surprised face. Twice. |

### Dogs

| Trick | What plays today | What to draw |
| --- | --- | --- |
| Play dead | Roll over | Freezes, sways, flops on its side with legs out and tongue showing. Lies still, the tail tip gives one small wag, one eye peeks, up again. |
| Spin | Play bow | Turns once all the way round on the spot, on its feet, seen from the side, the back, the other side and the front. Ears and tail follow. |
| High five | Paw | Sits, lifts one front paw high with the pads facing you, holds it there for a clap, puts it down. Clearly higher than Paw. |
| Wave | Paw | Sits, lifts one front paw beside its face and waves it left and right three times, mouth open and happy. |
| Dance | Beg | Up on its back legs, steps from foot to foot with its front paws bouncing, turns a little each way, comes down. |
| Peekaboo | Licking its paw | Covers both eyes with its front paws, waits, then opens them with a happy surprised face. Twice. |

## 2. Seven tricks that hardly move (next)

These have the right pose, but only one or two drawings of it. Draw the way in, the move itself and the way out.

| Trick | Drawings today | What is missing |
| --- | --- | --- |
| Cat: Stretch | 1 (frame 50) | Front paws slide forward, back dips, toes spread, one back leg stretches out, up again. |
| Cat: Loaf | 1 (frame 52) | Paws tuck in one after the other, the body settles, a slow blink. |
| Cat: Big yawn | 1 (frame 51) | Mouth opens wide, tongue curls, eyes squeeze shut, mouth closes, a lick of the lips. |
| Cat: Roll over | 2 (frames 61 and 62), rocked by the game | A full roll: down on one side, onto the back with paws in the air, over to the other side, up. |
| Dog: Paw | 1 (frame 11) | Paw lifts, reaches out, rests as if in your hand, goes down. |
| Dog: Beg | 1 (frame 23) | Rises on its haunches, paws up, a small balancing wobble, comes down. |
| Dog: Roll over | 1 (frame 14), rocked by the game | A full roll: down, onto the back with legs in the air, over to the other side, up. |

The other twelve are fine for now: the cats' Ear scratch, Pounce, Make biscuits, Tail chase, Catch and Zoomies, and the
dogs' Sit, Shake it off, Sing, Play bow, Fetch and Zoomies.

## 3. How they should move

- **Everything that moves is drawn.** 6 to 10 different drawings for each trick, more for Spin and Dance. The game will
  not tilt, stretch, slide or bounce a drawing to fake a move.
- **Paws on the floor stay where they are** from one drawing to the next, unless the pet lifts them.
- **The same pet as in its other animations:** same size, coat, markings, face, chocolate outline and shading as its set in
  the 2x packs. Clean outlines, no halo, no jagged belly.
- Two to four seconds for each trick. Hold the best pose long enough to enjoy it.
- No text, hands, hearts, sparkles or props in the drawings: the game adds those.
- No clothes on the pet.

## 4. Files

A new branch `art/tricks-hd` with a folder `art/tricks-hd`. Leave the existing packs as they are.

- Cells of 680 × 480, floor line 54 px from the bottom, the pet's middle at the middle of the cell: the same cell, scale
  and place as in `art/cat-motion-hd` and `art/dog-motion-hd`.
- Packed the same way (`format: "trimmed-parts-v1"`, `scale: 2`, 2 px padding, no rotation): RGBA PNG pages of at most
  2048 × 2048, at most two for each set, each with its JSON frame map. The atlas is called `Tricks` and its frames count
  from 0. The game fetches a set only when a trick is asked for.
- `Cat/{id}/{fur}/{stage}.p0.png` and `Dog/{id}/{stage}_{fur}.p0.png`, with the ids, stages and fur names of the two
  existing catalogs.
- One `catalog.json` with an entry for each set (`species`, `id`, `stage`, `fur`, `pages` with SHA-256 for every page and
  map) and, in each entry, `tricks`: for each trick, the list of drawings and how many seconds each one shows. The names:
  `CatPlayDead`, `CatSpin`, `CatHighFive`, `CatWave`, `CatSitPretty`, `CatPeekaboo`, `DogPlayDead`, `DogSpin`,
  `DogHighFive`, `DogWave`, `DogDance`, `DogPeekaboo`; from part 2, `CatStretch`, `CatLoaf`, `CatYawn`, `CatRoll`, `DogPaw`,
  `DogBeg`, `DogRoll`.

  ```json
  "tricks": { "CatWave": [[0, 0.12], [1, 0.12], [2, 0.2], [3, 0.16], [2, 0.16], [3, 0.16], [1, 0.12], [0, 0.12]] }
  ```

- A `Review.html` that plays every trick offline, and one picture or short clip of the pilot to look at.

**After the pilot is approved:** every cat and dog in the two catalogs, young and grown, in every fur length. Free pets
first (Domestic Shorthair, the street cats, Mixed Breed), then the earned breeds, then the premium ones.

## 5. Clothes for the street cats

Every other cat and dog has a collar, a bandana and a bow. The five street cats have none, so there is nothing for them to
wear: **Oyen (`Ginger`), Oyen Lean (`Orange`), Biskut (`Brown`), Susu (`White`), Bara (`Tricolor`)**.

- For each cat, three pieces (`Collar`, `Bandana`, `Bow`) for four poses (`YoungAwake`, `YoungRest`, `GrownAwake`,
  `GrownRest`): 12 layers for each cat, **60 in all**.
- Each is a transparent PNG on the same canvas as the cat's drawing in
  `unity/Assets/Resources/BAIby/PetArt/Cat/StreetCat/{coat}/{pose}.bytes` (these are PNG files), with only the piece on it,
  exactly where it sits on that pose. One flat colour with soft edges: the player picks the colour.
- The wear of another breed shows the style (`PetArt/Cat/Tabby/Wear`). `docs/pet-art-spec.md` has the rules.
- Branch `art/street-cat-wear`, folder `art/street-cat-wear/{coat}/{Collar|Bandana|Bow}/{pose}.png`.
