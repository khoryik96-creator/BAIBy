"""Cuts the small room pictures for the room sheet's cards out of the nursery backdrops.

Each card shows the room's window corner, with round corners and a cocoa edge drawn in, so the game needs no mask.

    pip install -r tools/ui/requirements.txt
    python3 tools/ui/render_room_cards.py

Writes unity/Assets/Resources/BAIby/UI/Rooms/<theme>.png and a sprite .meta for any new file; existing metas keep their GUIDs.
"""

import os
import sys
import uuid

from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from render_icons import FOLDER_META, META, ROOT, ensure_meta  # noqa: E402

NURSERY = os.path.join(ROOT, 'unity', 'Assets', 'Resources', 'BAIby', 'Nursery')
OUT = os.path.join(ROOT, 'unity', 'Assets', 'Resources', 'BAIby', 'UI', 'Rooms')
SIZE = (320, 236)
RADIUS = 34
EDGE = 7
INK = (0x4A, 0x2F, 0x22, 255)

# The part of each backdrop to show, as shares of its width and height: left, top, right (the height follows the shape).
ROOMS = {
    'Sage': ('Backdrop.png', 0.20, 0.10, 1.0),
    'Peach': ('BackdropPeach.png', 0.0, 0.17, 0.74),
    'CloudNursery': ('BackdropCloud.jpg', 0.20, 0.10, 1.0),
    'Starlight': ('BackdropStarlight.jpg', 0.20, 0.10, 1.0),
    'GoldenHour': ('BackdropGoldenHour.jpg', 0.20, 0.10, 1.0),
    'TidepoolStudio': ('BackdropTidepoolStudio.jpg', 0.20, 0.10, 1.0),
    'OrchardCottage': ('BackdropOrchardCottage.jpg', 0.20, 0.10, 1.0),
    'RainyReadingRoom': ('BackdropRainyReadingRoom.jpg', 0.20, 0.10, 1.0),
}


def card(name, left, top, right):
    room = Image.open(os.path.join(NURSERY, name)).convert('RGB')
    x, y, width = left * room.width, top * room.height, (right - left) * room.width
    view = room.crop((int(x), int(y), int(x + width), int(y + width * SIZE[1] / SIZE[0])))
    scale = 4
    big = (SIZE[0] * scale, SIZE[1] * scale)
    mask = Image.new('L', big, 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, big[0] - 1, big[1] - 1), RADIUS * scale, fill=255)
    edge = Image.new('RGBA', big, (0, 0, 0, 0))
    ImageDraw.Draw(edge).rounded_rectangle((0, 0, big[0] - 1, big[1] - 1), RADIUS * scale, outline=INK, width=EDGE * scale)
    picture = view.resize(SIZE, Image.LANCZOS).convert('RGBA')
    picture.alpha_composite(edge.resize(SIZE, Image.LANCZOS))
    picture.putalpha(mask.resize(SIZE, Image.LANCZOS))
    return picture


def main():
    os.makedirs(OUT, exist_ok=True)
    ensure_meta(OUT, FOLDER_META)
    for theme, (name, left, top, right) in ROOMS.items():
        target = os.path.join(OUT, theme + '.png')
        card(name, left, top, right).save(target, optimize=True)
        ensure_meta(target, META.replace('maxTextureSize: 128', 'maxTextureSize: 512'),
                    sprite_id=uuid.uuid4().hex[:16] + '0800000000000000')
    print(f'{len(ROOMS)} room pictures in {os.path.relpath(OUT, ROOT)}')


if __name__ == '__main__':
    main()
