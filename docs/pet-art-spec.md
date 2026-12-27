# Pet art spec: four poses per breed (Pebble as the worked example)

**For:** whoever draws the remaining pets, by hand or with an image tool, so each breed's design from the art library
(`Premium/Designs/*.png`) can replace its composed art in the game.

**Why:** a pet in its room needs four drawings. The design sheets give one awake portrait per breed, so the game shows
those designs on Home's cards and in the breed picker. Pebble (the gray Domestic Shorthair, `Everyday/Pebble`) is the
only animal drawn in all four poses so far, and is the model for everything below.

## What to draw for each breed

The same animal, in the coat it was designed in, in four poses:

| File | Pose |
| --- | --- |
| `YoungAwake.png` | Young, sitting up, looking at the viewer (the design portrait, slightly smaller and rounder) |
| `YoungRest.png` | Young, curled up asleep, eyes closed in the same place as when open |
| `GrownAwake.png` | Grown, sitting up, a little bigger and longer than young, same face and markings |
| `GrownRest.png` | Grown, lying stretched along the floor, asleep |

Match the design sheets' style:
- warm cocoa outline;
- glossy eyes with two highlights;
- soft blush;
- light from the upper left;
- two-tone shading.

Keep the side of any one-sided marking (a Corgi blaze, a Harlequin's half face) when the head turns. At phone size,
ears, body outline and big markings matter more than fur detail.

## Canvas sizes (pixels, transparent PNG)

Every pose is a **transparent RGBA PNG on exactly this canvas**:
- the animal touches the bottom edge, leaving a 4-pixel floor margin;
- it is centred left to right;
- nothing else is in the frame (no background, label or shadow).

| Species | YoungAwake | YoungRest | GrownAwake | GrownRest |
| --- | --- | --- | --- | --- |
| Cat | 454 × 540 | 529 × 387 | 476 × 610 | 579 × 391 |
| Dog | 495 × 595 | 642 × 412 | 478 × 611 | 665 × 383 |
| Corgi | 451 × 555 | 623 × 445 | 476 × 554 | 645 × 407 |
| Rabbit | 417 × 665 | 610 × 396 | 413 × 723 | 641 × 389 |
| Flemish giant | 461 × 764 | 693 × 419 | 508 × 839 | 735 × 412 |
| Hamster | 462 × 426 | 556 × 286 | 452 × 438 | 581 × 286 |
| Fish | 431 × 423 | 438 × 409 | 555 × 469 | 560 × 447 |
| Neon tetra school | 569 × 335 | 552 × 293 | 595 × 349 | 578 × 306 |

Pebble's four PNGs in `Everyday/Pebble` are on these cat canvases. Open one beside a new drawing to check the
scale and the floor line.

## Accessories: simple and removable

Draw the animal **bare**. Wear comes as separate layers, so the player can take it off. Cats and dogs get:
- a plain collar band;
- a small flat bow under the chin;
- a small bandana.

Hamsters get the bow only. Fish and rabbits get no neck wear.

For each piece and each pose, deliver a transparent PNG **on the same canvas as the pose**, holding only the
accessory where it sits on that pose. Name them `Collar/YoungAwake.png`, `Bow/GrownRest.png` and so on.

- **One flat colour** per piece (the game recolours it to the player's choice). No pattern, print or text.
- Keep the nose, mouth and bib visible. The bow stays under the chin when the animal lies down.
- No hats or body outfits yet: they need a torso layer the game does not have.

## Hand-off

Zip one folder per breed, named after its stable breed name, for example:

    BritishShorthair/YoungAwake.png
    BritishShorthair/YoungRest.png
    BritishShorthair/GrownAwake.png
    BritishShorthair/GrownRest.png
    BritishShorthair/Collar/YoungAwake.png …

Upload the zip to a release in this repository (Releases → Draft a new release → attach), as with the art library.
Stable breed names:
- **Cat:** Ragdoll, MaineCoon, Bengal, BritishShorthair, RussianBlue, Sphynx, Persian, NorwegianForestCat.
- **Dog:** Corgi, Poodle, Dachshund, Husky, Samoyed, Pomeranian, Dalmatian, BorderCollie, FrenchBulldog, ShihTzu, Pekingese.
- **Fish:** NeonTetraSchool, Angelfish, Koi, Clownfish, Discus.
- **Rabbit:** Lionhead, Angora, Rex, FlemishGiant, Harlequin.
- **Hamster:** TeddyBear, Panda, Sapphire, Campbells.

## How it is wired in (built)

The drawn art lives in `Resources/BAIby/PetArt/{Species}/{Breed}/{Coat}/{Pose}.bytes`, and each breed's wear in `.../{Breed}/Wear/{Accessory}/{Pose}.bytes`. Each image is a 256-colour PNG, about a sixth of the original size. `PetVisuals` uses a coat's drawings whenever they exist; every catalog coat has drawings now, so the build workflows leave the composed layers (`Pets/{Species}/Base`, `Markings` and `Accessories`) out of the app (`tools/build/leave_out_composed_pets.py`). Wear is laid on in the player's colour (`DrawnPetArt.Wear`). Poses that floated above the floor were lowered to the 4-pixel margin on import. `PetArtChecks.DrawnArt` checks every coat, pose and accessory. A fish's tank castle has no drawn version yet, so drawn fish show without it.

The Pet Wish breeds (`art/pet-wish-five`) arrived drawn from the start: the Persian (White, Cream, Blue, Black), Norwegian Forest Cat (Brown, Silver, Red), French Bulldog (Fawn, Cream, Brindle, Blue), Shih Tzu (Gold and white, Black and white, Liver and white) and Pekingese (Red, Cream, Black), each coat with its four poses, Fluffy and Overgrown states and the breed's collar, bandana and bow, plus their eye and mouth lines. `tools/pets/import_wish.py` imports the expanded packs (256-colour PNGs, the same floor margin rule) and appends the eye and mouth rows. Their side-view motion sheets are in `art/cat-motion` and `art/dog-motion` with the other breeds'.

Palette coats (`Drops.PaletteCoats`, won from rare golden presents) need no art of their own: `PaletteDye` dyes one of the breed's drawings, its palest coat (`PaletteDye.Over`; another where that one's fur is as pink as its nose). The fur takes the palette's colour with its shading, markings and pale patches; the outline, the eyes and whatever is pink (inner ears, nose, blush, tongue) keep theirs. The feelings' faces are painted first and dyed with the drawing, and a grown-out coat is dyed the same way. `PetArtChecks.PaletteCoats` dyes every breed in every palette and checks the fur, the lines, the eyes and the pink. A cat's or dog's side-view drawings are dyed the same way as they are loaded (`SideDye`): nobody marked the eyes on those, so strong colours stay as drawn, except on the five dogs whose palest coat is a strong colour itself. `SideDyeChecks` checks every cat and dog in every palette.

Cats and dogs that need trims also have their grown-out coat drawn: `.../{Breed}/{Coat}/{Fluffy|Overgrown}/{Pose}.bytes`, a full pose on the same canvas (the wear goes on top as usual). These drawings replace the procedural fringe (`CoatFringe`), which is drawn for a coat without them. The shipped set is the breed redraw release (`art/grooming-all-coats-v1` at 1627b3e): Overgrown reads as shaggy, wispy and unkempt in each breed's own way, while Fluffy is only a little fuller than Neat. Two coats keep the previous release's drawings: MixedBreed Tan's Fluffy (the redraw drew the puppy smaller) and the Black and Chocolate Dachshunds' Fluffy and Overgrown (the redraw coloured them correctly, but their Neat drawings are still the red coat, so the dog would change colour as it grows out; replace these once Neat is redrawn). Earlier releases were held back (v1 grew too little to see; the next had clipped paws, smeared chins and torn ears). `tools/pets/import_groom.py` imports a release: it matches each release's Neat drawing to the shipped one to apply the same floor shift (and the Domestic Shorthair's growth), then writes 256-colour PNGs. `PetArtChecks.DrawnArt` checks that all 648 grown-out poses ship or none do, and that the outline never gets narrower or shorter (within 4%) from one state to the next; area is not compared, since wispy fur covers less of it.

Drawn pets blink. `Resources/BAIby/PetArt/Eyes.txt` lists both eye boxes for each breed and awake pose (every coat of a breed shares its drawing, so one line covers all its coats; a grown-out coat is a drawing of its own, with its eyes as much as 36 pixels away, so it has a line of its own, `Species/Breed/Coat/Fur/Pose`, wherever they are more than a pixel off). When `PetVisuals` builds the room's awake pose it also builds an eyes-closed copy (`PetEyes.Close`: a lid in the fur colour sampled around the eye, and a soft downward curve where the lashes meet, painted before the wear goes on) and swaps it in for about a tenth of a second every 2 to 6 seconds, sometimes twice in a row. A stroked cat gives a slow blink back. The eye is found along rays out from its box: it ends where the fur begins for good, past its outline (a black pupil on a black cat, or an iris close to the fur's colour, is not taken for fur), and a coloured ring or pale rim round it is covered too. The lid is the fur from the rim around it, each covered pixel starting from the nearest rim fur (so a dark patch over the brow carries across as dark, a white blaze as white) and then softened, with fur pixels far from the general run (the outline, a stripe) left out. The same eyes make five more faces, all worked out at once from one measurement (`PetEyes.PaintFaces`): a content squint ("^ ^", the lid with an upward curve) while the pet is stroked, booped or purring; wide eyes with a big sparkle while it plays, welcomes you or hops for joy; a frown (lids slanting down to the nose, brows drawn down) while it is fussy; heavy sleepy lids (lowered just past halfway) when its energy is under 45; and drooping lids with brows lifted in the middle when it is sad (its mood well below neutral). The strongest feeling shows: a blink, then joy, then the frown, tiredness and sadness. A box marks the drawn eye's dark outer outline for dogs, hamsters, rabbits and the Maine Coon, Calico, Tabby (grown) and Tuxedo cats, and the iris for the other cats, whose rays grow out over the coloured ring. Each was checked against the drawing on an overlay: an outline box must take in the lower iris too, which is lighter and easily mistaken for fur. After the eight numbers an eye line may give, each at most once: `most=R` to keep the eye within R box radii (outline boxes use about 1.15, a panda hamster's eyes in a dark patch 1.05); `lid=X,Y` (or `lid=X,Y,X,Y`, a second spot for the right eye) to take the closed lid's colour from that spot of fur, in box radii from the eye's centre with X out toward its outer corner and Y down, where the usual pick goes wrong (a beagle's ear, a husky's mask, a shiba's tan marks and the pale glow drawn round its eyes); `split` for eyes on the edge between two patches (a mixed breed's blaze, a calico's patches, a holland lop's pale cheeks), so the lid carries the patch edge across as a clean line in both colours instead of covering the pale side in the dark one; `under` where a fully closed eye's lower half should turn to the fur below it rather than the lid's colour (beagle, Bengal, mixed breed, grown shiba, Campbell's and Syrian hamsters: a muzzle or cheek of another colour right under the eye), off by default because on a dark patch it pulls the pale fur in (panda hamster, harlequin); and `brow=x0,y0,x1,y1`, where the drawing has brows of its own (beagle, dalmatian, domestic shorthair, mixed breed): a face with brows erases the drawn mark and draws its brow there, about as long, so there are never two. Without `lid=`, the lid colour is the commonest colour of the darker of the two colours ringing the eye if it takes a quarter of the ring or more, else of the lighter; the lid keeps the fur's fine grain, and on fur too close to the outline's colour for it to show, its lash line is a darker shade of the fur where the fur is mid-tone or brown (a Seal point, a panda hamster's patch) and a lighter one on grey and black fur (both eyes of a pair keep the same lash colour unless one sits on truly dark fur). Brows sit a little above where the eye's outline was found, never further than the face's reach. Where a coat's pose has a drawing of itself with its eyes closed (`{Pose}Closed.bytes` beside it: the Corgi, Ragdoll, Siamese, Tuxedo, black Shiba and Panda hamster, whose eyes sit on a colour border, a mask or dark fur that painted lids could not follow), the lids come from it instead (`PetEyes.PaintFaces`' closed drawing; never for a grown-out coat, drawn apart): a blink shows the drawing as it is, and the other faces lay their lines and brows over its lid with its lash line rubbed out (what stands out from the lid round it, within 1.35 eye radii, filled across from the drawn lid on both sides); on dark fur their lash lines take the drawing's own lash colour when it sits on the same side of the fur (darker or lighter) as the painted one. The Seal Ragdoll, Seal Siamese and panda hamster drawings had pale lash lines, recoloured dark. The drawings were made from the poses (only the eyes changed, everything else pixel for pixel the same), cleaned of a grey smudge by the Corgi's blaze, faded back into the pose at the edge of what a face may change, and left transparent away from the eyes; A coat's pose may also have its eyes drawn for a feeling (`{Pose}{Face}.bytes`, e.g. `YoungAwakeAngry`, made the same way, clear away from the eyes): that face is laid on as drawn instead of painted, and the feeling's mouth still goes on after. The Corgi needs these, as the one breed drawn turned three-quarters: painted lids and brows sit level and the same on both eyes, so they never follow its tilted face or its narrower far eye. `PetArtChecks.Eyes` checks each drawing belongs to a pose with eyes, is its size, changes only round the eyes, and that every face painted from it does too. Fish have no eyelids and never blink; a breed and pose without a line simply doesn't. The Domestic Shorthair's eyes were measured by hand (its drawings had grey smudges and only one clear catchlight, which threw the finder off). The boxes were found by `tools/pets/eyes`: `invariant.py` finds the dark, coat-independent shapes of the eyes in each breed's coats and pairs them, and for 21 dog and hamster poses where it picked a nose or ear, `number.py` numbers the catchlights and `picks.py` holds the chosen pair and measures the eyes from them. The lines of the grown-out coats, in `Eyes.txt` and `Mouths.txt`, are written by `groomed.py`, which looks for each trimmed eye and muzzle on the grown-out drawing (moved and resized) and takes in a tongue hanging lower; run it again after changing a breed's own line or its grown-out drawings. `PetArtChecks.GrownOutFaces` checks that the eyes and mouth of every grown-out drawing are where its line says. `PetArtChecks.Eyes` checks that every line is a drawn awake pose with a left and right eye on the canvas, and that each of the six faces changes only the pixels around the eyes (within `PetEyes.Reach` box radii, which takes in the brows).

Feelings come and go on top of that (`PetFeelings`, `PetVisuals.Feel`). Four more painted faces (`PetEyes`): shy (lids lowered, looking down), hurt (squeezed shut, ">  <"), angry (lids slanting hard to the nose under steep brows) and scared (its own eyes kept wide open under brows raised in worry). With them come drawn stickers from `art/emotion-stickers`, imported at 256 × 256 to `Resources/BAIby/Pets/Stickers`, placed from the middle between the eyes in eye spans (for fish, which have no eye line, from a face spot measured for the stickers alone, `PetVisuals.StickerFaces`: its one eye; and it skips the stickers that belong on a face seen from the front: blush, tears, steam, the plaster, gloom and shiver lines) on the pet's rig, so they move, flip and scale with it; a drawing of a pair (the blush cheeks, the steam puffs, the shiver lines) is split and each half goes out to its own side, so the cheeks sit under the eyes and the steam and shivers beside the head and body on every breed; symbols that read one way round are turned back when the pet faces left. Shy: blush and little hearts. Hurt: a sore bump, pain stars and a falling tear. Sore (a sick pet winces every 9 to 16 seconds): a plaster and a tear stream. Angry: an anger mark beside the head, steam puffing out at both sides of the head, then a storm cloud. Scared: a surprise burst and "!", then gloom lines, a big sweat drop and shiver lines. Unsure: a question mark. While they last: "Z"s asleep, sparkles when excited, a music note while purring. Each feeling has its body language too: tucked in and turned away, a flinch and trembling, puffing up with two stomps, a jump then a crouch and shiver, or a head tilt (a cat or dog keeps still: it only shrinks back, puffs up or trembles). Every drawn pose smiles, which suits a happy, excited or closed-eyed face but not the others, so sad, grumpy, angry, scared, hurt, shy and sleepy faces get a mouth of their own (`PetMouths`). `Resources/BAIby/PetArt/Mouths.txt` gives each breed's awake pose its drawn mouth box (tongue, lip corners and the line from the nose) and its nose box, measured by hand. The mouth is covered with the muzzle fur round it, filled across smoothly from the fur at its edges (so a mouth between a white muzzle and a tan cheek gets both), with the drawing's grain; the nose and the eyes are never covered. A mouth on a dark muzzle, with pale cheeks at the corners of its box (the French bulldog), names a spot of that muzzle, `fur=x,y`: the cover is then that fur, and the cheeks stay. Then the feeling's drawn mouth (`Resources/BAIby/PetArt/MouthArt/{Species}_{Face}.bytes`, one per species and feeling, 256 × 256 with the top of the mouth at 128, 48) hangs from the middle of the nose's lower edge in the drawing's own outline colour, sized so the sad mouth is 0.72 of the drawn smile's width and the other feelings keep their size against it. `PetArtChecks.Mouths` checks every line has a drawing and eyes, a mouth under the eyes, a drawn mouth for each feeling, and that painting one changes only the muzzle and never the nose. What brings them on: a new pet is shy when greeted or stroked; at the rescue, the right hello makes it shy and pleased and the wrong one unsure (startled, for a shy pet); six quick taps make it cross; a tap wakes it with a start; a sick pet winces at a poke.

A cat that was tapped too often answers with its whole body (`CatReactions`): it swats three times sitting down, stands up and swats six times, pounces, or wiggles and dashes at you. The moves are those of the art pack's drawing program (`art/cat-reactions` on the branch `art/cat-motion-full-color`), translated to C# in `Character/CatMotion`: `CatReactionRig` draws the body, legs and tail with the shapes and colours of the cat's design (`CatReactionLook`), and `CatReactionFace` cuts the head out of the cat's own portrait, with its coat, fur length and wear, and gives it angry eyes and an angry mouth. `PaintCanvas` paints each picture as it is shown, so the moves add nothing to the download, are as sharp as the screen is large, and suit every cat in the pack. Two kinds of cat are drawn otherwise. Grown Oyen, the cat the pack was approved with, has a drawing of its own there (`CatReactionOyen`), with his own angry head (`Resources/BAIby/CatMotion/Oyen.bytes`). The Persian and the Norwegian Forest Cat, which the pack leaves out, play the pictures that came with their breeds, sharpened to four times their size (`art/cat-swats`): `CatReactionPictures` fetches the ones of the cat in the room, under 1 MB, and `CatReactionPack` reads them. `CatReactionShow` gets a move ready from the third quick tap on, a step a frame, and paints smaller pictures on a slow device. `PetVisuals` fades from the sitting drawing into the move and back; every move starts and ends in the same sitting pose, so another one can follow on without the drawing in between. A palette coat is dyed as it is painted; what the cat wears keeps its colours and folds at the floor (it stays off in the painted pictures).

`Resources/BAIby/CatMotion/ReactionFaces.txt` says where each cat's face lies in its portrait (the top of the file says what the numbers are). **After adding a cat's drawing, give it a line there and a look in `CatReactionLook`, or painted pictures.** `CatReactionChecks` names each one that is missing; until then that cat only looks cross. Every coat of a breed that shares its drawing takes the same line. For a new drawing, measure in the pack's measure: scale the portrait so that the cat is 178.6 high (a grown one) or 136 (a kitten), with its feet at 196.5 and its middle at 90; the eyes and the nose come from `Eyes.txt` and `Mouths.txt` in the same measure.

The pet is drawn on a soft 8 × 12 grid (`PetBody`) rather than a flat card, so parts of it move on their own: the head turns about the neck (a head tilt, leaning into a stroking hand, munching nods while eating, a dozing nod when drowsy) while the paws stay planted; on a walk the feet swing out on each step under a steadier head and the body leans forward; the chest widens with each breath, and lying down the belly rises; a stroke squishes it a little; a fish's body ripples as it swims.

That is for rabbits, hamsters and fish. **Cats and dogs sit still in their front drawing** (`PetVisuals.SitsStill`): it breathes, blinks and gives a little under a finger or a mouthful, and is never tilted, hopped or slid along the floor, which makes one drawing look like a paper cut-out. Everything they do on the move is drawn (the side view, `CatWalk`), including a welcome home (a dog's hello, a cat rolling over) and a dog's walk. Until those drawings have come, the pet waits where it sits. `CatWalk` fetches the files of a look at the same time, tries each of them again after 1 and 3 seconds, then falls back to the 1x sheets, and after that keeps trying (5, 15, 30, then every 60 seconds). The play mode test `CatSitsStillUnlessItIsDrawnMoving` guards this.

A cat or dog is drawn at its `runtimeScale` (`Pets/{Species}/layout.json`), about 0.57 grown and 0.47 young, so that a grown one takes up no more than about two fifths of a phone's width. In a pet's room the camera stands further back than in the baby's, and on a phone the room's picture covers only what the sheet leaves open (`NurseryVisuals.FrameWholeRoom`), so it is seen from wall to wall.

The presents a friend gives on a pet trip (`docs/pet-trips.md`) are not drawn on each pet: the same loose pieces (`Trips/Presents`, `Trips/Pieces`) are laid on every pet by `PetPresents`. Each drawing has the line round its neck in `PetArt/Necks.txt`, with how big a present is on it and where a pendant hangs. `tools/pets/necks.py` writes that file from the drawn collars, and from lines set by hand for street cats, hamsters and fish. **After adding a breed or changing a drawing, run it again.** On a grown-out coat the line moves with the eyes. `TripArtChecks` checks that every drawing has its line and that all nine presents stay on the picture and do not hide the pet.

## What happened next (engineering)

For each breed that arrives:

1. **Stage the poses.** `Tools/prepare_look.py` stages the four poses against the species layout. It checks canvas
   size, transparency and region weights.
2. **Add the accessories.** Each accessory is cropped to a pose-relative overlay, as in the Pebble patch.
3. **Give the look its own ID.** The look gets a stable look ID and a saved selection. This replaces the preview's
   "gray Domestic Shorthair" match, so older saves keep their current art.
4. **Check it.** Appearance checks compose every pose with and without each accessory. The breed is then
   play-tested in a room at phone width: awake, napping, young and grown, with each accessory on and off.

Other coats of the same breed keep today's composed art until they get drawings or region maps (see
`Premium/Cosmetics/COSMETICS.md`).

**Sphynx and Dachshund** have no composed art today, so they stay "arriving soon" until their four poses come in.
