# Oyen · Four reactions

[Download the complete package](./BAIBy-Oyen-Four-Moves.zip?raw=true) · [Watch the four moves together](./Oyen-All-Four.mp4?raw=true)

![Oyen reaction poses](./Oyen-Poses.jpg)

For BAIBy's orange tabby. This is a graphics handoff. It does not change the game's input handling or animation controller.

| Clip | Action | Seconds | PNG sheet grid | Frames at 30 fps | Export at 60 fps |
|---|---|---:|---:|---:|---:|
| Seated-Triple | Three quick strikes from a seated pose | 2.2 | 11 × 6 | 66 | 132 |
| Standing-Six | Two volleys with a pause and a head tilt | 4.0 | 12 × 10 | 120 | 240 |
| High-Pounce | Rise, push off, reach and land | 2.4 | 9 × 8 | 72 | 144 |
| Wiggle-Dash | Crouch, shift the hips and spring sideways | 2.4 | 9 × 8 | 72 | 144 |

## Use in Unity

Unpack the archive. The four MP4 files under `Previews/` show the timing at 60 fps. For gameplay, import the transparent PNGs under `Sheets/` as Sprite (2D and UI), Multiple, Full Rect. Allow a maximum texture size of 4096 so the widest sheet retains its original resolution. Disable mipmaps, use bilinear filtering and set wrap mode to Clamp. Keep the textures uncompressed for the initial review.

Slice each sheet into 176 × 176 pixel cells with zero offset and spacing. Read from the upper left, moving right across each row and then down. Apply the same custom normalized pivot to every cell, x = 0.48125 and y = 0.1475 measured from the lower left. See `manifest.json` for the grid and timing.

Play once at 30 fps. Hold the last sprite for one frame. Every clip returns to the seated start pose. Keep the transform anchored and disable the tap bounce for the duration. The pounce and lateral dash are already drawn into the frames. To dash the opposite way, flip the whole sprite around the pivot. The shadow and backdrop are part of the video preview only.

## Optional full-resolution frame export

With Node.js 22 or 24, open a terminal in this folder and run

```sh
npm install
npm run export
```

The exporter creates 660 transparent 640 × 640 PNGs under `frames/`, grouped by clip. Play these at 60 fps. Keep the same normalized pivot and on-screen size as the sheet version. For a second export, specify a new directory with `node export.cjs frames-v2`. The exporter checks for clipping, empty frames and mismatched rest poses. Keep `ang.png` alongside `oyen.cjs` when moving the source.
