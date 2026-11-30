# Art brief: growing up (toddler to grown up) and senior pets

**For:** an illustrator, to match BAIby's existing baby art.

**Why:** the game now follows a child from newborn to 18 and a pet into its golden years. Every age past "early walker" still uses the walker illustration, and senior pets use their grown art.

## Match the existing style

Use the eight shipped baby poses as the style reference. They are in `unity/Assets/Resources/BAIby/Baby/`: Newborn, Sitter, Crawler and Walker, each awake and resting.

- **Look:** a soft, rounded chibi style with big glossy eyes, rosy cheeks and a warm palette.
- **Outline:** dark brown (#4D2917), about 8 px at full size, closed around every shape.
- **Colour:** flat colour with gentle shading. No texture and no hard black.
- **Framing:** full body, three-quarter view, standing on an invisible floor line at the bottom of the image.
- **Background:** transparent, with nothing else in the frame.
- **Size:** about 470 × 540 to 600 × 700 px at full size (the walker is 507 × 531). The game scales them.

## Must work with the recolouring system

Players choose the skin tone, hair colour, hair style, outfit and hat. The tools in `tools/appearance` split each pose into layers and paint region maps, so the art must make that possible:

- **Base skin colour:** the same warm reference as the current art. The tools measure it from `layout.json`.
- **Hair:** one hair colour (the current chestnut), drawn as a separate mass sitting on the head, not tucked behind ears. Please also deliver a **hair-free version** of each pose with the full head drawn: skull and forehead finished, as if the hair were shaved. That saves the most work.
- **Outfit:** a main colour (the current sage) and an accent colour (trim, buttons) only, as flat areas, so outfits can be recoloured.
- **No pure white or pure black** in skin, hair or outfit areas. Eye whites and highlights are fine.

## Poses to draw

| Age | Stage label in game | Awake pose | Resting pose |
| --- | --- | --- | --- |
| 1 to 3 | Toddler | Standing with arms out, slightly wobbly, big grin | Curled on a cushion with a plush |
| 4 to 6 | Little kid | Standing, waving, little backpack optional (separate layer) | Napping on a beanbag |
| 7 to 11 | School kid | Standing, hands on hips or holding a book | Reading in bed, eyes closed |
| 12 to 17 | Teen | Relaxed stance, hands in hoodie pocket | Lying with headphones, eyes closed |
| 18 | Grown up | Confident stance, small bag or graduation cap (separate layer) | Sitting on a sofa, dozing |

- **Proportions:** the head stays large (chibi), but the body grows a little at each age and gets less round.
- **Expressions:** keep them warm and gentle at every age.
- **Clothing:** keep it age-appropriate and simple, a top and trousers or a dress in the outfit's two colours.

## Senior pets (golden years)

The pets are procedural, drawn by `tools/pets/*.py`. Senior looks can be done in code, but a reference sheet would help. Show each species grown up and **senior**:

- a greying muzzle
- slightly softer, rounder eyes
- a relaxed posture

The species are cat, dog (including the short-legged Corgi), rabbit, hamster and fish.

## Deliverables

1. Each pose as a layered file (PSD or Procreate), with separate layers for:
   - line art
   - skin
   - hair
   - outfit main
   - outfit accent
   - eyes and mouth
   - extras (backpack, cap, headphones)
2. Flattened PNGs at full size with transparent backgrounds.
3. A hair-free variant of each pose.
4. Optional: the senior pet reference sheet.

## After delivery

To bring the new poses in:

- **Pipeline:** `tools/appearance/build.py` takes new poses after adding them to its pose list and skull geometry (`heads.py`).
- **Game:** each pose gets a new stage in the baby layout so the game shows it at its age.
- **Effort:** roughly a day of integration and checks per pose pair.
