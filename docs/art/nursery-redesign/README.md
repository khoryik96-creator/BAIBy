# Nursery rooms and presents

[Full-resolution Orchard Cottage mockup](orchard-at-game-resolution.png) · [Eight room designs](rooms.jpg) · [Everyday and rare presents](presents.jpg) · [Illustrated character-scale mockup](character-scale.jpg)

The eight portrait backgrounds use the game's existing 941 × 1672 canvases, resource filenames and importer metadata. Sage and Peach are everyday rooms. Cloud Nursery and Starlight belong to their individual packs, Golden Hour to Founder, and the reading room, cottage and tidepool to Storybook Rooms. The artwork replaces the shared nursery and pet-room backdrops on this branch.

## Presents

The two transparent 256 × 256 icons are in Resources/BAIby/UI/Icons. In NurseryPreview.Drops.cs, keep the existing present button, hit area, click handler and bob motion. Use PresentEveryday or PresentRare on a white, aspect-preserving image when the rare flag changes. Remove the old drawn ribbon and heart children and box tint when displaying that image. The rare sprite represents the rare gameplay drop. The reward logic continues to choose stars or a palette.

The mockup uses existing character sprites and approximate room placement. Verify the actual camera crop, UI contrast, gift tap area and the theme transition in the Unity preview.
