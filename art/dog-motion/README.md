# BAIby · A dog’s day, cartoon edition

[Compare portraits and poses](Comparison.png) · [See all 36 coats](Lineup.png) · [Watch the 16 activities](Preview.mp4)

Version 3 brings the moving dogs closer to their portrait art with chocolate outlines, glossy eyes and simple areas of light and shade. The poses, activity timing, sheet paths and cell dimensions use the original format. Update **Sheets**, **Room**, **catalog.json** and **Review.html** together. The new silhouettes change the positions used for ball pickup and the nap. The [detailed edition](https://github.com/khoryik96-creator/BAIBy/tree/art/dog-motion-detail/art/dog-motion) is still available.

Download this folder and open **Review.html** locally. It works offline with the **Sheets** and **Props** folders beside it. Pick a coat, age, grooming stage and action. Tap the scene to replay or drag the slider to inspect each pose. Use **Face left** to mirror the entire scene.

## What is here

There are 12 breeds, 36 breed and coat combinations, two ages and three coat stages. Each of the 216 transparent sheets has 32 poses. The 6,912 cells include palette variations, puppy proportions and fur adjustments derived from 22 sets of key drawings. Short coats have subtler changes than long coats. The Black Dachshund uses a dark coat with tan markings throughout the motion set. The existing static portrait for that ID looks redder.

| Activities | What to look for |
|---|---|
| Walk & settle, sniff trail, zoomies, bow & jump | Alternating feet, stops to sniff, changes of direction, and transitions to rest |
| Fetch, chase butterfly, chew a bone, belly roll | Ball pickup and return, a tracking jump, two bite poses and a back roll |
| Hello, give paw, sit pretty, little howl | Head tilts, one raised paw, both paws up and a lifted muzzle |
| Ear scratch, lick paw, shake off, nap by baby | Hind paw raised to the ear, front paw wash, ear shake, yawn and nap |

## Seamless room poses

Use **awakeFile** for a front-facing sit and **sleepFile** for a nap. The 432 transparent PNGs in **Room** match frames 20 and 13 pixel for pixel. If the sheet is already resident, use those frames directly to save memory. Keep the same floor pivot and scale when switching from idle to motion. Use the original high-resolution portraits for menus. The comparison sheets enlarge the portrait column for reference.

## Integration notes for Claude

This is an art pack with a reference player. Unity does not load it automatically. Keep the existing portrait and sleep art as fallbacks. The preview uses stepped key poses with timed holds and motion between locations. Some loops, such as the scratch and shake, alternate between two poses. Small markings and ear shapes may vary between drawings. There are no fitted accessory overlays or sound effects in this pack.

1. Match the case-sensitive **id**, **stage** and **fur** in **catalog.json** to the pet. Neat is the base directory in the game. Fluffy and Overgrown are its grooming subdirectories. Keep only the selected sheet resident. A decoded RGBA32 sheet is about 10 MiB before platform compression.
2. Preserve the original 1360 × 1920 PNG size. Use four columns and eight rows of 340 × 240 cells. Frame numbers begin at zero in the top left and advance across. The Unity bottom-left pixel rectangle is `(340 * (frame % 4), 240 * (7 - frame / 4), 340, 240)` with integer division. Set the normalized pivot to (0.5, 0.1125). Disable trimming, mipmaps and non-power-of-two rescaling.
3. **DogMotion.cs** contains an optional stateless sampler. For free roaming, feed cumulative unsigned distance in source pixels to **WalkFrame**. The game owns horizontal position and facing. Use **Sample** for one-shot activities, passing elapsed seconds, the puppy flag and the row’s **sniffEdge** and **sleepEdge**. Offsets are relative to a floor anchor with positive Y up. Apply the same world scale to props and offsets. Apply Height to the sprite vertically, TiltDegrees counterclockwise and Left as a local flip. Mirror the whole group for a left start. Stop when Finished is true. The viewer loops actions for inspection.
4. Prop coordinates use bottom centre. Keep prop aspect ratio. Draw the free ball only while the sampler requests it. Carry poses include their own ball, and chewing poses include the bone. Open and Folded are the two butterfly frames. Use the nursery’s existing bassinet in place of the sample prop if visible.
5. Route fetch and greeting through existing interaction events. Preserve interruption by rest, feeding or direct player interaction. Check the room boundaries and shorten the travel distance to fit. Keep the portrait fallback until the room transition, accessories and sorting have been checked in Unity.

Run `node Check.mjs` to verify coverage and file hashes after copying. The viewer embeds its own copy of the manifest fields and timing curves, so update it as well if the art alignment or helper changes.
