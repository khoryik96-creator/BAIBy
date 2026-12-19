# BAIby · Full-colour cat reactions

[All cat animations](../cat-full-color/) · [Watch the reel](../cat-full-color/Preview.mp4?raw=true) · [Face comparison](faces.jpg) · [Body comparison](coats.png) · [Source](Cat-Reactions-Source.zip?raw=true)

Extract a pack and open Review.html locally. The ZIP includes a manifest and in-room reference portraits. The 17 packs cover all 200 combinations. Domestic Shorthair is split by colour. The cat artwork uses RGBA PNG with consistent pivots. The previously approved grown Oyen retains its original performance.

| Pack | Coats or names | Sets |
|---|---|---:|
| [Bengal](Packs/Bengal.zip?raw=true) | Brown, Golden, Silver | 18 |
| [BritishShorthair](Packs/BritishShorthair.zip?raw=true) | Blue, Cream, Silver | 18 |
| [Calico](Packs/Calico.zip?raw=true) | Cream, Tricolor | 12 |
| [DomesticShorthair-Black](Packs/DomesticShorthair-Black.zip?raw=true) | Black | 6 |
| [DomesticShorthair-Cream](Packs/DomesticShorthair-Cream.zip?raw=true) | Cream | 6 |
| [DomesticShorthair-Ginger](Packs/DomesticShorthair-Ginger.zip?raw=true) | Ginger | 6 |
| [DomesticShorthair-Gray](Packs/DomesticShorthair-Gray.zip?raw=true) | Gray | 6 |
| [DomesticShorthair-White](Packs/DomesticShorthair-White.zip?raw=true) | White | 6 |
| [MaineCoon](Packs/MaineCoon.zip?raw=true) | Brown, Red, Silver | 18 |
| [Neighborhood](Packs/Neighborhood.zip?raw=true) | Bean, Kopi, Marble, Noodle, Pipit, Socks, Soot, Toast | 16 |
| [Ragdoll](Packs/Ragdoll.zip?raw=true) | Blue, Lilac, Seal | 18 |
| [RussianBlue](Packs/RussianBlue.zip?raw=true) | Blue | 6 |
| [Siamese](Packs/Siamese.zip?raw=true) | Blue, Lilac, Seal | 18 |
| [Sphynx](Packs/Sphynx.zip?raw=true) | Black, Cream, Gray | 6 |
| [Street](Packs/Street.zip?raw=true) | Bara, Biskut, Oyen, OyenLean, Susu | 10 |
| [Tabby](Packs/Tabby.zip?raw=true) | Brown, Ginger, Silver | 18 |
| [Tuxedo](Packs/Tuxedo.zip?raw=true) | Black, Gray | 12 |

[Catalog](catalog.json) · [Archive checksums](SHA256SUMS)

## Unity import

Use the PNGs under Sheets. Each manifest key follows the RoomStill naming order of breed or collection, coat or name, fur, then age. Each entry has four PNGs and their grid dimensions, durations and SHA-256 checksums.

- Import as Sprite (2D and UI), Multiple, Full Rect. Use a maximum texture size of 4096, alpha transparency, bilinear filtering, Clamp and no mipmaps. Check the result uncompressed first.
- Slice 176 × 176 cells from the upper left, left to right then down, with no padding. Set a custom normalized pivot of (0.48125, 0.1475) from the bottom left on every frame. Keep the same canvas size for all frames. Young cats already render smaller.
- Play once at 30 fps. The seated triple has 66 frames (2.2 seconds), standing six has 120 (4 seconds), high pounce has 72 (2.4 seconds) and wiggle and dash has 72 (2.4 seconds).
- The full cat, expression and travel are included. Suspend normal movement, overlay paws, accessories, face decals and tap bounce while the reaction is active. Restore the previous state at the end. Keep input cooldown separate from the old paw graphic timer.
- Load only the selected sheet as needed. These files are graphics for review. They do not install or change the Unity game.

The reactions use common Oyen timing, portrait-based faces and a stylized body rig. Attachment tracking for hats and collars is outside this pack.
