# BAIby pet motion

Use this folder as the handoff for both species. Each pack is self-contained. The game does not load the sheets until the Unity integration is added.

| Pack | Coverage | Start here after downloading |
| --- | --- | --- |
| [Dogs](dog-motion/) | 12 breeds, 36 coats, 216 combinations and 16 activities | Open dog-motion/Review.html |
| [Cats](cat-motion/) | 44 looks, 200 combinations including the five street cats | Open cat-motion/Review.html and cat-motion/Moments.html |
| [Painted swats](cat-swats/) | The four moves of a cat that was tapped too often, for the Persian and the Norwegian Forest Cat | cat-swats/README.md (the game reads these files) |

[Watch the dog preview](dog-motion/Preview.mp4) · [Dog lineup](dog-motion/Lineup.png) · [Cat lineup](cat-motion/Lineup.png)

To get just the art from an existing checkout, run these commands from the repository root. They export a ZIP without switching branches.

```sh
git fetch origin refs/heads/art/cat-motion-collection
git archive --format=zip -0 --output=BAIby-Pet-Motion.zip FETCH_HEAD:art
```

Extract the ZIP before opening the viewers. Keep the two folders separate since their frame maps and playback helpers differ.
