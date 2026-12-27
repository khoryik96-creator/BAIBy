#!/usr/bin/env python3
"""Pack the rooms' paintings for the game.

    python3 tools/rooms/build.py

Writes `Resources/BAIby/Nursery/{Name}.bytes` for every painting in `tools/rooms/source`: a JPEG (quality 90, no chroma
subsampling) the size of the original, about 0.2 to 0.4 MB. The game decodes a room when it is first shown
(`PackedPictures`); as an imported texture each took about 6 MB in the app.

The other rooms were delivered as JPEGs of this kind (`BackdropCloud`, `BackdropStarlight`, `BackdropGoldenHour`,
`BackdropTidepoolStudio`, `BackdropOrchardCottage`, `BackdropRainyReadingRoom`) and ship as they came. For a new painting,
put its PNG in `source` under the name `NurseryVisuals.RoomArtName` gives, run this, then `tools/ui/render_room_cards.py`
for its small card.
"""

import io
import uuid
from pathlib import Path

from PIL import Image

REPO = Path(__file__).resolve().parents[2]
NURSERY = REPO / "unity" / "Assets" / "Resources" / "BAIby" / "Nursery"
SOURCE = Path(__file__).resolve().parent / "source"


def packed(painting):
    data = io.BytesIO()
    Image.open(painting).convert("RGB").save(data, format="JPEG", quality=90, subsampling=0, optimize=True)
    return data.getvalue()


def ensure_meta(path):
    """The settings of a packed file (plain data, no texture import). An existing one keeps its GUID."""
    meta = path.with_name(path.name + ".meta")
    if not meta.exists():
        meta.write_text(f"fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\nTextScriptImporter:\n  externalObjects: {{}}\n"
                        "  userData:\n  assetBundleName:\n  assetBundleVariant:\n", encoding="utf-8")


def main():
    for painting in sorted(SOURCE.glob("*.png")):
        path, data = NURSERY / (painting.stem + ".bytes"), packed(painting)
        if not path.exists() or path.read_bytes() != data:
            path.write_bytes(data)
        ensure_meta(path)
        print(f"{path.relative_to(REPO)} {len(data)} bytes")


if __name__ == "__main__":
    main()
