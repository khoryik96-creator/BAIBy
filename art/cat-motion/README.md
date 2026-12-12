# BAIby cat motion collection

Graphics and an optional playback helper for integration review. Nothing here is loaded by Unity automatically. The existing game, saves and shop are unchanged.

## Review the art

Download the complete folder and open **Review.html** in a browser, keeping **Sheets** beside it. The viewer works offline. Switch between light and dark backgrounds to spot alpha edges. Use Routine to see a walk, wash, nap, wake and return, or choose a specific action. Drag the slider or use −1 and +1 to inspect individual frames. The viewer illustrates the sequence with its own timing. The C# helper uses the game's movement distance.

**Lineup.png** shows the 44 adult designs. Each has a kitten as well. The 200 transparent PNG atlases contain 8,800 frames in total.

| Group | Designs | Fur stages | Sheets |
|---|---:|---|---:|
| Ten furred breeds from the game catalog | 28 | Neat, Fluffy, Overgrown | 168 |
| Sphynx | 3 | Neat | 6 |
| Street | 5 | Neat | 10 |
| Neighborhood | 8 | Neat | 16 |

Street includes Oyen, OyenLean, Biskut, Susu and Bara. Neighborhood includes Bean, Kopi, Marble, Noodle, Pipit, Socks, Soot and Toast. These 13 are extra art IDs that need mapping or registration in the game.

Each sheet is a complete rendered cat. The collection uses 18 sets of illustrated key poses, with related designs sharing some anatomy. The walk uses moving leg, head and tail regions. Coat shades, kitten proportions and coat volume are derived variants. Treat these as side-view interpretations of the portraits. Markings can shift slightly across illustrated poses. Left-facing playback mirrors markings. There is no separate turn animation or set of fitted accessories.

## Unity handoff

1. Select the entry in **catalog.json** by exact id, stage and fur. Its file is relative to this folder. Each entry includes a SHA-256 checksum and stridePx. Load only the active sheet. One RGBA32 sheet is about 15 MiB decoded before any retained CPU copy. Avoid putting the whole collection into Resources. For mobile, test on-demand delivery and unloading with Addressables or your existing content loader.
2. For Unity imports use max size 2048 or higher, NPOT scaling None, alpha transparency, bilinear filtering, Clamp, no mipmaps, consistent pixels per unit, and full rectangles. Use a transparent shader. A sheet is 2040 × 1920. The six columns and eight rows start at top left. Each cell is 340 × 240 with a floor 27 pixels above the bottom. Ignore the final four empty cells.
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

The export check covered every sheet and frame. It verified the catalog hashes, sheet dimensions, 44 distinct populated frames per sheet, four empty cells and no visible contact with the canvas edges. The last visible pixel row was between 210 and 214 across the set. The walking sequence was checked for detached areas, jumps in visible area and paw contact. Visual review sampled each sheet and compared key actions across all 44 designs. It did not include a manual inspection of every frame at full resolution or device testing.
