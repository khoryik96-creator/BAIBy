# BAIby cat motion collection

Graphics and optional playback helpers for integration review. Nothing here is loaded by Unity automatically. The existing game, saves and shop are unchanged.

## Version 9 • Full-colour cat motion

[Watch the animation reel](../cat-full-color/Preview.mp4?raw=true) · [See all 44 designs and the four reactions](../cat-full-color/)

This release adds contour shading and coat-specific colour adjustments. All four everyday atlas types use full RGBA PNG. The seated frame and the alpha channel of every sprite are unchanged. The resting portraits match the relit sleep frames. The Studies folder preserves earlier concept art.

Open **AllCats.html** from the extracted folder. Each selection shows the seated reference beside the moving cat, with an individual button for every frame. The first 64 frames show the walk in playback order. The remaining 37 frames show poses. The numbers in this art viewer are display positions. Use the atlas IDs below for integration. **Review.html** and **Moments.html** show playback with props and timing.

The collection has 44 designs, 200 age and coat sets, 800 transparent atlases and 20,200 frames. [Compare the current portraits, poses and attacks](../cat-full-color/). The playable sheets include both Oyen builds, all three British Shorthair colours, and all eight Neighborhood cats.

Choose **Compare original** for the original neat-coat portrait at the selected age. Frame 34 uses the original seated artwork for the selected age and coat. New pose illustrations guide walking, grooming, resting, scratching, reaching, stretching and rolling. The walk uses animated limbs, head and tail, with shorter strides for stockier cats. The art shares key poses across ages and fur levels. Kittens and longer coats use derived proportions and silhouettes. Individual markings, relative sizes, the face angle and fur detail may shift across poses. Some secondary actions use variations on the same key drawing.

**Replace the four matching atlases and the catalog together.** Use stridePx, pawX, pawY, landingX, cheekX and curlEdge from the same version. Keep the original portrait for the profile screen. To avoid a change of angle or illustration style when the cat stops moving, hold Sheets frame 34 while seated and frame 37 while asleep. Use zero-based atlas indexes. Use the same full-cell scale for the whole animation. Retain the old installed assets until the new set loads. This art branch leaves the live game unchanged.

### Matching room stills

**RoomStill** contains 400 transparent PNGs for rooms that use a separate static image. The catalog gives seatedFile and sleepFile for each design, age and fur state. They are pixel-identical to cells 34 and 37 from that set. Match the 340 × 240 canvas, pivot and facing direction used for animation. The game can hold the cells directly if they are already loaded. The viewer defaults to the same seated frame. Use **Compare original** to see the older front-facing artwork.

Keep the original portraits for collection and naming screens. Use the matching room sprites to hold the seated and sleeping poses. Recheck old accessory overlays for moving poses.

### Smoother playback

All 200 sets have a **stepFile** with **stepSha256**. It adds 32 intermediate drawings between the existing walk poses. Each 2040 × 1440 sheet uses six columns and six rows. Slice 32 cells in row order using the same pivot as Sheets, with 1440 in place of 1920 for the height. Skip the last four cells. The cycle alternates Sheets[0], Steps[0], Sheets[1], Steps[1] through Steps[31], then wraps. The original pose IDs stay valid. Only the walk uses the extra sheet. Scratch adds a small continuous settling movement between paw contacts. Other actions remain timed key poses.

Cache the 32 stepSprites for the active cat when memory permits. They add about 11.2 MiB at RGBA32. Pass null if unloaded. CatMotion.Frame still samples the 32 base frames in that case. The offline routine eases in and out using CatMotion.TravelFraction. If the movement driver already eases speed, keep using the actual signed displacement without applying easing again. Start with a steady 60 Hz update on device and profile frame pacing. An app that still loads the earlier atlas or ignores UseHalfStep will keep the earlier cadence.

## Five new street cats

**Portraits/Street** contains the original YoungAwake, YoungRest, GrownAwake and GrownRest PNGs for Oyen, OyenLean, Biskut, Susu and Bara. Each folder matches the corresponding Street ID in catalog.json. Use these for the original menu portraits and the matching **Sheets/Street**, **Actions/Street** and **Moments/Street** folders for movement and activities. The portraits are separate from the animation frame counts.

## Review the art

Download the complete folder. Start with **Moments.html** for the eight new behaviours. Open **Review.html** for the previous motion and yarn play. The viewer works offline. Switch between light and dark backgrounds to spot alpha edges. Tap the stage to play with the yarn ball. Routine shows a complete day, including a wash, a stretch and a nap. The action buttons repeat each sequence for inspection. Drag the slider or use −1 and +1 to inspect individual frames. The viewer samples the five new actions from CatActivity.cs at 100 Hz and uses a separate timeline for the overall routine. The C# helper uses the game's movement distance.

The [gallery](../cat-full-color/) shows the current seated and walking poses for the 44 adult designs. Each has a kitten as well. The 200 base atlases contain 8,800 frames. The 200 matching action atlases add 1,800 frames. The 200 moment atlases add 3,200 poses. The 6,400 additional walking phases bring the total to 20,200 cells including derived variants.

| Group | Designs | Fur stages | Sets of four sheets |
|---|---:|---|---:|
| Ten furred breeds from the game catalog | 28 | Neat, Fluffy, Overgrown | 168 |
| Sphynx | 3 | Neat | 6 |
| Street | 5 | Neat | 10 |
| Neighborhood | 8 | Neat | 16 |

Street includes Oyen, OyenLean, Biskut, Susu and Bara. Neighborhood includes Bean, Kopi, Marble, Noodle, Pipit, Socks, Soot and Toast. These 13 are extra art IDs that need mapping or registration in the game.

Each sheet contains complete rendered cats. Left-facing playback mirrors the coat markings. This set does not include separate turn frames or motion-specific accessory layers.

## Eight more behaviours in version 3

Open **Moments.html** to try these actions. Choose a cat, age and fur stage, then tap the stage to replay. Use the link at the top of the page to switch to **Review.html** for the earlier actions. Both viewers run from the extracted folder. Each viewer needs its sibling files.

| Behaviour | When to offer it | New poses |
|---|---|---|
| Stalk and pounce | The player puts down a toy mouse | 53–56 |
| Belly roll | Relaxed and comfortable | 61–62 |
| Knead the quilt | Winding down on a blanket | 63–64 |
| Chase tail | A playful pause, including a bobtail check for Susu | 59–60 |
| Cheek rub | Beside a suitable piece of furniture | 65 |
| Zoomies | High energy with a clear path | 57–58 |
| Watch butterfly | A butterfly visits the room | 66–67 |
| Nap by baby | Baby is resting and there is space beside the bassinet | 68 |

**Moments** holds a matching transparent 1360 × 960 PNG for each of the 200 entries. Read momentFile, momentSha256, landingX, cheekX and curlEdge from the current catalog entry. Slice four columns by four rows from top left at 340 × 240 with the floor pivot below. Combined pose numbers 53–68 index this sheet after subtracting 53. Other poses come from the existing Sheets atlas. The separate Actions atlas is only needed for the earlier activities.

### Playing a moment

**CatMoment.cs** is a standalone C# sampler. It takes elapsed seconds since one action began. Use one timer per cat, reset when you start a new behaviour, and stop when Finished becomes true. The preview loops to make review easier. For gameplay, choose occasionally on arrival, allow quiet pauses and avoid repeating the same activity back to back. These suggestions leave scheduling, energy levels and saved state to the game.

```csharp
var pose = CatMoment.Sample(kind, elapsedSeconds, entry.stage == "Young",
    entry.landingX, entry.cheekX, entry.curlEdge);
catRenderer.sprite = pose.Frame >= 53 ? momentSprites[pose.Frame - 53] : sprites[pose.Frame];
catRenderer.flipX = facingLeft ^ pose.Left;
float sign = facingLeft ? -1f : 1f;
catRenderer.transform.localPosition = origin +
    new Vector3(sign * pose.X, pose.Y, 0f) / pixelsPerUnit;
catRenderer.transform.localRotation = Quaternion.Euler(0, 0, sign * pose.TiltDegrees);
catRenderer.transform.localScale = new Vector3(1f, pose.Height, 1f);
```

Put the positive display scale on a shared parent. Cat and prop offsets are absolute source pixels relative to a fixed scene origin on the floor. Up is positive. Avoid accumulating offsets each update. Parent scale and pixels per unit must be identical for the pet and its props. The kitten scale is already baked in.

Use matching PNGs from **Props** with a bottom-centre pivot and the supplied PropWidth, preserving aspect ratio. Hide the prop for Item.None. Place it behind the cat at (sign × PropX, PropY) in source pixels and mirror it when facing left. Open and Folded are the two butterfly wing phases. The stool, blanket and bassinet are preview stand-ins. Use matching room anchors and the existing baby when present. Never spawn a second baby.

In PetVisuals.cs, pause the roaming timer, following and simulated steps while the sampler owns movement. Use the room floor at runtime. The demo uses 660 × 344 units with the origin at (330, 289) from the upper left. To avoid a visible jump, approach the starting mark first. For a fixed target set the origin from its anchor and the initial prop offset. On exit, transfer the cat's final horizontal position to roamX using visibleWidth before handing back to the normal renderer. Cancel on a new player command. Keep the curled pose while resting or transition into sleep. Skip a behaviour when space is blocked. The demo has no knowledge of live room collisions or furniture dimensions.

### Checks and limits

See [ArtChecks.json](ArtChecks.json) for the export checks. The C# action samples cover all 1,600 combinations of the eight new behaviours and 200 entries. The browser preview uses the same samples at 60 Hz. The poses are discrete illustrations with timed movement, including mirrored turns. Some markings and proportions vary between drawings. No game scenes, saves or shop registrations are changed. Verify screen edges, tap interruption, target alignment and memory on device after integration.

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
walkRenderer.sprite = motion.UseHalfStep && stepSprites != null
    ? stepSprites[motion.Frame] : sprites[motion.Frame];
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

This art delivery has not been tested inside Unity. In the game, check motion on slopes and at room edges, stops mid-stride, left and right travel, rapid wake or wash interruptions, pet switching, sprite scale and floor alignment. Confirm that no old animation layers remain visible and profile target phones before shipping.

## Review scope

The export check covers PNG integrity, transparency, image dimensions, empty padding cells, nonempty frames, visible contact with the frame edges, within-set duplicates and the walking floor line. Visual review samples representative poses. Automated frame checks cover every set. These checks do not replace testing on device. Review any accessory overlays, changes between seated and moving poses, the toy contacts, and memory use on the target phones.
