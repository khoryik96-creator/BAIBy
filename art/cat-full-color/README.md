# BAIBy · Full-colour cat animations

[Watch the 27-second preview](Preview.mp4?raw=true) · [Everyday motion](../cat-motion/) · [Swat packs](../cat-reactions/) · [All 200 sets](index.json) · [One pose per set](All-200.jpg)

This branch contains the artwork and offline previews. It leaves the Unity project, game saves, shop, and live build alone. The active game still needs to import the assets.

| Coverage | Details |
|---|---|
| Cast | 31 game coats across 11 breeds, plus 5 Street and 8 Neighborhood designs |
| Age and fur combinations | 200, including young and grown Oyen and Oyen Lean |
| Everyday motion | 800 full-colour PNG sheets, 20,200 occupied cells |
| Reactions | 800 full-colour PNG sheets, 66,000 occupied cells |
| Total | 1,600 sheets, 86,200 occupied cells |

The everyday sprites keep their original poses, outlines and action-specific expressions. A new lighting pass follows the changing contours, adjusts each coat's tones, and protects eyes, blush and paw pads. Playful reaches and watching the butterfly get a subtle lift around the face. All seated portraits stay identical. The resting still comes from the shaded sleep frame. Previously indexed illustrations remain the source for everyday movements. The lighting adds gradients but cannot recover detail already lost in the earlier export.

The four reactions use the revised facial animation and body renderer. Grown Oyen retains the original approved drawing and motion. The other 199 sets use the updated rig, which shares timing across designs. Fur, markings and poses remain stylised. Use the galleries to check the differences between the everyday and reaction drawings before integration.

## See every design

Each row shows the grown cat in its neat coat. The young and longer fur variants are in the downloads. The toy is a separate prop, so only the reaching paw appears in the gallery.

[1 · Bengal to ginger shorthair](Gallery-1.png) · [2 · Grey shorthair to Socks](Gallery-2.png) · [3 · Soot to cream Sphynx](Gallery-3.png) · [4 · Grey Sphynx to Tuxedo](Gallery-4.png)

![Cat motion comparison group one](Gallery-1.png)
![Cat motion comparison group two](Gallery-2.png)
![Cat motion comparison group three](Gallery-3.png)
![Cat motion comparison group four](Gallery-4.png)

## Hand-off for integration

Use this folder's [index.json](index.json) to match an everyday entry with its reaction archive. Paths in the two catalogs are relative to their respective art folders. The shared key is breed or collection, coat or name, fur, and age. Street and Neighborhood are extra art IDs and may require registration in the game.

- **Everyday** • [catalog](../cat-motion/catalog.json) and [playback notes](../cat-motion/README.md). Use the four grid types together. The steps interleave with the base walk to give 64 phases. Walk left by mirroring. The standard cell is 340 × 240 with the floor 27 pixels above the bottom. Preserve each entry's stride and prop anchors. Open AllCats.html, Review.html or Moments.html locally for the frame viewer, activities and extra behaviours.
- **Reactions** • [catalog](../cat-reactions/catalog.json) and [packs](../cat-reactions/Packs/). Extract the relevant ZIP. Open its Review.html locally. The PNG cells are 176 × 176 at 30 fps with a lower-left pivot of (0.48125, 0.1475). Sort rows from the upper left. Hold the transform fixed while playing and disable the old tap bounce and face overlays. Match the visible character height at the switch since the reaction grid includes room to jump. Keep the two Sheets folders separate.
- **Mobile** • Full-colour RGBA costs more storage. Load the active cat and the current clip on demand. Test uncompressed sRGB sprites first. Compare actual Android and iOS compression settings against these originals on target screens before release. No device test is included here.

For a local copy with Git, use the following from a new directory. The collection is large. The sparse checkout skips unrelated assets and historical revisions.

```sh
git clone --branch art/cat-motion-full-color --single-branch --depth 1 --filter=blob:none --sparse https://github.com/khoryik96-creator/BAIBy.git BAIby-cat-art
cd BAIby-cat-art
git sparse-checkout set art/cat-full-color art/cat-motion art/cat-reactions
```

[Validation report](validation.json) · [Daily lighting source](Source/) · [Reaction renderer with portrait inputs](../cat-reactions/Cat-Reactions-Source.zip?raw=true)
