# BAIby cat motion collection

Graphics and an optional playback helper for integration review. Nothing here is loaded by Unity automatically. The existing game, saves and shop are unchanged.

## Five new street cats

**Portraits/Street** contains the original YoungAwake, YoungRest, GrownAwake and GrownRest PNGs for Oyen, OyenLean, Biskut, Susu and Bara. Each folder matches the corresponding Street ID in catalog.json. Use the portraits for the original static poses and the matching **Sheets/Street** and **Actions/Street** folders for movement and activities. The portraits are separate from the animation frame counts.

## Review the art

Download the complete folder and open **Review.html** in a browser, keeping **Actions**, **Sheets** and **Yarn.png** beside it. The viewer works offline. Switch between light and dark backgrounds to spot alpha edges. Tap the stage to play with the yarn ball. Routine shows a complete day, including a wash, a stretch and a nap. The action buttons repeat each sequence for inspection. Drag the slider or use −1 and +1 to inspect individual frames. The viewer samples the five new actions from CatActivity.cs at 100 Hz and uses a separate timeline for the overall routine. The C# helper uses the game's movement distance.

**Lineup.png** shows the 44 adult designs. Each has a kitten as well. The 200 original atlases contain 8,800 frames. The 200 matching action atlases add 1,800 frames. The 10,600 frames include derived variants and walk-cycle frames.

| Group | Designs | Fur stages | Pairs of sheets |
|---|---:|---|---:|
| Ten furred breeds from the game catalog | 28 | Neat, Fluffy, Overgrown | 168 |
| Sphynx | 3 | Neat | 6 |
| Street | 5 | Neat | 10 |
| Neighborhood | 8 | Neat | 16 |

Street includes Oyen, OyenLean, Biskut, Susu and Bara. Neighborhood includes Bean, Kopi, Marble, Noodle, Pipit, Socks, Soot and Toast. These 13 are extra art IDs that need mapping or registration in the game.

Each sheet is a complete rendered cat. The collection uses 18 sets of illustrated key poses, with related designs sharing some anatomy. The walk uses moving leg, head and tail regions. Coat shades, kitten proportions and coat volume are derived variants. Treat these as side-view interpretations of the portraits. Markings can shift slightly across illustrated poses. Left-facing playback mirrors markings. There is no separate turn animation or set of fitted accessories.

## New actions in version 2

The original atlas and CatMotion.cs still work by themselves. The new frames use a separate 1020 × 720 transparent PNG for each design, age and fur combination. Use actionFile and actionSha256 on the same catalog entry as the base art. Slice three columns by three rows from the top left using the same cell size and pivot. Keep these nine frames separate from the 44 base frames or append them in order.

| Combined frame | Action cell | Drawing |
|---|---|---|
| 44–46 | 0–2 | Lift hind foot and alternate two ear scratches |
| 47–49 | 3–5 | Cock the front paw, reach and bat |
| 50 | 6 | Stretch with rump raised |
| 51 | 7 | Seated yawn |
| 52 | 8 | Rest with paws tucked under the body |

### Playback

Create one CatActivity per visible cat from the active entry. Refresh it when age or fur changes. Choose an action once on arrival. Request Sit from CatMotion and wait for base frame 34. Keep movement paused and hold the base controller in Sit while the activity is active. Preserve its current facing. After the activity ends, resume the next normal goal. Cancel the activity before switching pets or interrupting it to move.

```csharp
var activity = new CatActivity(entry.pawX, entry.pawY, entry.stage == "Young");
// Once when an awake cat has settled and the player offers the toy
activity.Begin(CatActivity.Kind.Play);

// Every update during the action
activity.Tick(Time.unscaledDeltaTime);
int f = activity.Frame;
walkRenderer.sprite = f < 44 ? sprites[f] : actionSprites[f - 44];
walkRenderer.flipX = motion.FlipX;
walkRenderer.transform.localScale = new Vector3(
    baseScale.x, baseScale.y * activity.HeightScale, baseScale.z);
```

An optional PickIdle helper accepts a fresh random value in [0,1), tired and justWoke. Call it once per quiet stop, never every frame. A null result leaves the cat alone. Favor a stretch after waking, a yawn or loaf before sleep, and only an occasional scratch at other times. Reserve Play for an offered toy. These are presentation suggestions. No energy, inventory or rewards are changed.

### Yarn ball

Use Yarn.png in a separate sibling renderer above the cat, with a thin cord behind the ball. Enable both only when ToyVisible is true. The helper measures coordinates in the 340 × 240 cell from its top left. For a floor-centered pivot, convert the ball center to local sprite units as follows. Apply the same calculation to StringX and StringY for the stationary cord anchor. Extend the cord upward out of view or connect it to a wand.

```csharp
float sign = motion.FlipX ? -1f : 1f;
float x = sign * (activity.ToyX - 170f) / pixelsPerUnit;
float y = (213f - activity.ToyY) / pixelsPerUnit;
```

Set the displayed diameter to ToyDiameter divided by pixelsPerUnit and rotate by sign times ToyAngleRadians in Unity radians. Use the cat's unmodified parent scale for the toy. The toy travels beyond the cell. Allow at least 120 extra source pixels on the facing side, or turn the cat toward the center first. The three contacts have different intervals and swing strengths. HitCount can trigger a soft tap sound once per new hit. It is a visual cue only.

The 200 action PNGs were checked for dimensions, bounds, frame uniqueness within each sheet and SHA-256 integrity. The five actions were tested in C# for all 200 entries, including three contacts per play and cancellation. The extra poses are handoff art with stepped transitions. The stretch, yawn and loaf each have one key drawing with subtle scale animation. Test the transitions in Unity before release.

## Unity handoff

1. Select the entry in **catalog.json** by exact id, stage and fur. Its file is relative to this folder. Each entry includes a SHA-256 checksum and stridePx. Load only the active sheet. One RGBA32 sheet is about 15 MiB decoded before any retained CPU copy. Avoid putting the whole collection into Resources. For mobile, test on-demand delivery and unloading with Addressables or your existing content loader.
2. For Unity imports use max size 2048 or higher, NPOT scaling None, alpha transparency, bilinear filtering, Clamp, no mipmaps, consistent pixels per unit, and full rectangles. Use a transparent shader. A base sheet is 2040 × 1920. The six columns and eight rows start at top left. Each cell is 340 × 240 with a floor 27 pixels above the bottom. Ignore the final four empty cells.
3. Copy **CatMotion.cs** into a runtime assembly and create one instance per cat with its selected stridePx. Rebuild when switching age or design. Cache the 44 sprites after loading, reusing them between ticks.

```csharp
var sprites = new Sprite[44];
for (int i = 0; i < sprites.Length; i++)
{
    var rect = new Rect((i % 6) * 340, 1920 - (i / 6 + 1) * 240, 340, 240);
    sprites[i] = Sprite.Create(texture, rect, new Vector2(.5f, 27f / 240f),
        pixelsPerUnit, 0, SpriteMeshType.FullRect);
}
var motion = new CatMotion(entry.stridePx);
```

4. In unity/Assets/BAIby/Character/PetVisuals.cs request Walk before advancing roamX. Pause travel and its timer until ReadyToWalk is true, continuing to tick at zero displacement. Use actual signed horizontal distance this tick and the positive full projected **cell** width in the same units. The distance already accounts for speed. Avoid adding a second speed multiplier or another kitten scale.

```csharp
motion.Tick(goal, Time.unscaledDeltaTime, signedDeltaPixels, cellWidthPixels);
walkRenderer.sprite = sprites[motion.Frame];
walkRenderer.flipX = motion.FlipX;
walkRenderer.transform.localScale = new Vector3(
    baseScale.x, baseScale.y * motion.HeightScale, baseScale.z);
```

5. Use a floor-anchored renderer. Disable the old seated layers, stepHop, stepLean, headTurn, simulated feet and idle bounce while this renderer is visible. Keep original art for unhandled combinations, including accessories. Release the old sprites and texture when switching collections. Preserve deliberate jumps and gameplay logic.

## Poses and tests

| Frames | Action |
|---|---|
| 0–31 | Right-facing walk cycle, driven by distance |
| 32–34 | Stand, lower hips, sit |
| 35–37 | Crouch, settle, sleep with light breathing |
| 38–43 | Raise paw, touch, lick and cheek wipe |

Choose Stand or Sit for a short break. Groom runs one wash and stays seated until a new goal. Wait for GroomComplete when chaining into Sleep. Calling the cat out of a wash lowers its paw first. Sleep is visual only. The helper does not write game state.

The helper was exercised outside Unity. In the game, check motion on slopes and at room edges, stops mid-stride, left and right travel, rapid wake or wash interruptions, pet switching, sprite scale and floor alignment. Confirm that no old animation layers remain visible and profile target phones before shipping.

## Review scope

The original motion export check covered every base sheet and frame. It verified the catalog hashes, sheet dimensions, 44 distinct populated frames per sheet, four empty cells and no visible contact with the canvas edges. The last visible pixel row was between 210 and 214 across the set. The walking sequence was checked for detached areas, jumps in visible area and paw contact. Visual review sampled each sheet and compared key actions across all 44 designs. It did not include a manual inspection of every frame at full resolution or device testing.
