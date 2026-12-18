# BAIby · Cat reactions

Four full-body reactions for all 44 cat designs, including Oyen and Oyen Lean. The 200 combinations follow the age and fur options in the RoomStill collection at [f1fe051](https://github.com/khoryik96-creator/BAIBy/tree/f1fe051ae724e1eb1a5e625d31da7d92b029f312/art/cat-motion/RoomStill). There are 800 transparent PNG sheets with 66,000 frame cells.

[Watch all 44 grown designs](All-Cats.mp4?raw=true) · [Watch four examples](Cat-Reactions.mp4?raw=true) · [Compare against portraits](Review/) · [Download the 60 fps exporter](Cat-Reactions-Source.zip?raw=true)

## Choose a pack

Download and extract a pack, then open **Review.html** in a browser. Switch between coats, ages and fur, play at normal or reduced speed, or step through individual frames. The left panel shows the room portrait. The right panel shows the angry reaction.

| Pack | Coats or designs | Age and fur sets |
|---|---|---:|
| [Bengal](Packs/Bengal.zip?raw=true) | Brown, Golden, Silver | 18 |
| [British Shorthair](Packs/BritishShorthair.zip?raw=true) | Blue, Cream, Silver | 18 |
| [Calico](Packs/Calico.zip?raw=true) | Cream, Tricolor | 12 |
| [Domestic Shorthair](Packs/DomesticShorthair.zip?raw=true) | Black, Cream, Ginger, Gray, White | 30 |
| [Maine Coon](Packs/MaineCoon.zip?raw=true) | Brown, Red, Silver | 18 |
| [Neighborhood](Packs/Neighborhood.zip?raw=true) | Bean, Kopi, Marble, Noodle, Pipit, Socks, Soot, Toast | 16 |
| [Ragdoll](Packs/Ragdoll.zip?raw=true) | Blue, Lilac, Seal | 18 |
| [Russian Blue](Packs/RussianBlue.zip?raw=true) | Blue | 6 |
| [Siamese](Packs/Siamese.zip?raw=true) | Blue, Lilac, Seal | 18 |
| [Sphynx](Packs/Sphynx.zip?raw=true) | Black, Cream, Gray | 6 |
| [Street](Packs/Street.zip?raw=true) | Bara, Biskut, Oyen, Oyen Lean, Susu | 10 |
| [Tabby](Packs/Tabby.zip?raw=true) | Brown, Ginger, Silver | 18 |
| [Tuxedo](Packs/Tuxedo.zip?raw=true) | Black, Gray | 12 |

## Animation timing

| Move | Seconds | Frames at 30 fps | Columns × rows |
|---|---:|---:|---:|
| Seated triple | 2.2 | 66 | 11 × 6 |
| Six standing swats | 4.0 | 120 | 12 × 10 |
| High pounce | 2.4 | 72 | 9 × 8 |
| Wiggle and dash | 2.4 | 72 | 9 × 8 |

## Integration notes

Each pack contains a manifest, usage notes, reference portraits and the game sheets. Keep packs separate for review. For game integration combine their Sheets folders and use the root [catalog](catalog.json) for all paths and checksums. The [archive checksums](SHA256SUMS) cover the 13 ZIPs under Packs. The optional source ZIP includes portrait inputs, the renderer and the 60 fps exporter. It is independent of the pre-rendered sheets.

Use 176 × 176 pixel cells read across from the top left. Set a single normalized pivot of (0.48125, 0.1475) from the lower left. A maximum texture size of 4096 preserves every grid. Play each reaction once, holding the transform fixed. The character already moves across the canvas. Suspend the existing tap bounce, paw overlay, face decals and wearables during playback. Facial expression, swipes, reach, takeoff and recovery are drawn into each sheet.

The four timing tracks come from Oyen. The other cats use a common articulated rig with portrait-based faces, different proportions, coat patterns, paws, tails and fur silhouettes. Fine markings and long fur are simplified for small screens. These are art assets. No Unity controller, save data, shop or live build changes are included.
