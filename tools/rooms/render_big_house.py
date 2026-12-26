#!/usr/bin/env python3
"""Draw the Big House, the one wide room where up to six pets are together.

    pip install pillow numpy
    python3 tools/rooms/render_big_house.py

The room is made of the game's own paintings side by side (the sunny window, the orchard cottage's garden door and the
rainy reading room) with beams between them, one long floor and a round rug. The rest is drawn here: the bed for nap time
and the front of its rim, which lies over whoever sleeps in it, a pet's shadow, the ball and the evening light.

Writes `Resources/BAIby/House/{Room,Card,Bed,BedFront,Shadow,Ball,Night}.bytes` and a .meta for any new file; existing
metas keep their GUIDs. Places are in the units of `HousePlan` (Character/House), which must match what is drawn here.
"""

import math
import re
import uuid
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ART = Path(__file__).resolve().parents[2] / "unity" / "Assets" / "Resources" / "BAIby"
OUT = ART / "House"

# Pixels to a unit of the plan, and the plan: its height, where the floor begins, the beams and the edge of the ceiling.
SCALE = 1.25
HEIGHT = 1720
WALL = 742
BEAM = 40
CEILING = 150
# Which part of each painting is wall: its name, where its floor begins (share of the height) and where to cut its left edge.
WALLS = (("Backdrop", 0.6135, 0.02), ("BackdropOrchardCottage", 0.5735, 0), ("BackdropRainyReadingRoom", 0.612, 0))
# A painting's own pixels to a unit.
WALL_SCALE = 0.6

INK = (74, 47, 34, 255)
LILAC = (168, 146, 216, 255)


def px(units):
    return round(units * SCALE)


def painting(name):
    return Image.open(ART / "Nursery" / f"{name}.bytes").convert("RGB")


def wall(name, line, left):
    """One painting down to its floor line, with its top carried on up to the ceiling."""
    art = painting(name)
    art = art.crop((round(art.width * left), 0, art.width, round(art.height * line)))
    zoom = WALL_SCALE * SCALE
    art = art.resize((round(art.width * zoom), round(art.height * zoom)), Image.LANCZOS)
    out = Image.new("RGB", (art.width, px(WALL)))
    top = px(WALL) - art.height
    if top > 0:
        strip = art.crop((0, 0, art.width, 24)).filter(ImageFilter.GaussianBlur(6))
        out.paste(strip.resize((art.width, top + 4)), (0, 0))
    out.paste(art, (0, top))
    return out


def beam():
    """A round wooden post between two paintings."""
    across = np.linspace(0, 1, 40)[None, :]
    shade = 1 - 0.16 * np.abs(across - 0.38) ** 1.3 * 2
    height = px(WALL) + px(6)
    post = np.clip(np.array([246, 232, 208.0]) * np.repeat(shade, height, 0)[..., None], 0, 255)
    return Image.fromarray(np.uint8(post)).resize((px(BEAM), height))


def lay_floor(room):
    """The nursery's boards, drawn out sideways for a wider room and mirrored again and again so no seam shows."""
    art = painting("Backdrop")
    boards = art.crop((round(art.width * 0.3), round(art.height * 0.6215), art.width, art.height))
    height = room.height - px(WALL)
    boards = boards.resize((round(art.width * height / boards.height), height), Image.LANCZOS)
    x, mirrored = 0, False
    while x < room.width:
        room.paste(boards.transpose(Image.FLIP_LEFT_RIGHT) if mirrored else boards, (x, px(WALL)))
        x, mirrored = x + boards.width, not mirrored


def ceiling(room):
    """The long beam along the top: two boards, their grain and a rounded lower edge."""
    draw = ImageDraw.Draw(room, "RGBA")
    width, edge = room.width, px(CEILING)
    draw.rectangle((0, 0, width, edge), fill=(222, 170, 112))
    random = np.random.default_rng(3)
    for top, bottom, tint in ((0, px(66), 0), (px(66), px(128), -9)):
        draw.rectangle((0, top, width, bottom), fill=(222 + tint, 170 + tint, 112 + tint))
        for _ in range(16):
            y = random.integers(top + 4, bottom - 4)
            swing, start = random.uniform(1, 3), random.uniform(0, 6)
            grain = [(int(x), float(y + swing * math.sin(x / 170 + start))) for x in np.arange(0, width + 40, 40)]
            draw.line(grain, fill=(150, 96, 48, 34), width=2)
        draw.line((0, bottom, width, bottom), fill=(150, 96, 48, 150), width=3)
    draw.rectangle((0, px(128), width, edge), fill=(196, 140, 86))
    draw.line((0, px(131), width, px(131)), fill=(240, 196, 140, 160), width=3)
    fade(draw, edge, 30, (90, 50, 20), 64, width)


def fade(draw, top, depth, colour, strength, width):
    """A shadow under an edge that grows fainter downwards."""
    for i in range(px(depth)):
        draw.line((0, top + i, width, top + i), fill=(*colour, int(strength * (1 - i / px(depth)))))


def rug(room):
    shadow = Image.new("L", room.size, 0)
    ImageDraw.Draw(shadow).ellipse((px(544), px(968), px(1256), px(1220)), fill=70)
    room.paste(Image.new("RGB", room.size, (110, 60, 25)), (0, 0), shadow.filter(ImageFilter.GaussianBlur(px(7))))
    big = Image.new("RGBA", (room.width * 2, room.height * 2))
    draw = ImageDraw.Draw(big)
    for width, height, colour in ((700, 250, (238, 128, 108)), (662, 224, (255, 236, 210)), (600, 190, (250, 214, 178)),
                                  (584, 182, (255, 241, 222)), (300, 92, (250, 214, 178)), (286, 85, (255, 236, 210))):
        box = (900 - width / 2, 1080 - height / 2, 900 + width / 2, 1080 + height / 2)
        draw.ellipse([side * SCALE * 2 for side in box], fill=(*colour, 255))
    big = big.resize(room.size, Image.LANCZOS)
    room.paste(big, (0, 0), big)


def big_room():
    walls = [wall(*one) for one in WALLS]
    room = Image.new("RGB", (sum(one.width for one in walls) + px(BEAM) * 2, px(HEIGHT)))
    lay_floor(room)
    x = 0
    for one in walls:
        room.paste(one, (x, 0))
        x += one.width
        if one is not walls[-1]:
            room.paste(beam(), (x, 0))
            x += px(BEAM)
    fade(ImageDraw.Draw(room, "RGBA"), px(WALL), 26, (120, 70, 30), 46, room.width)
    ceiling(room)
    rug(room)
    return room


def bed(front):
    """The big round bed seen from above, or only the front of its rim."""
    width, height, fine = 600, 360, 4
    big = Image.new("RGBA", (width * fine, height * fine))
    draw = ImageDraw.Draw(big)

    def oval(x0, y0, x1, y1, on=draw, **colours):
        on.ellipse((x0 * fine, y0 * fine, x1 * fine, y1 * fine), **colours)

    oval(14, 10, 586, 342, fill=LILAC, outline=INK, width=7 * fine)
    oval(14, 10, 586, 314, fill=(203, 187, 238, 255), outline=INK, width=7 * fine)
    oval(34, 22, 566, 290, fill=(216, 202, 244, 255))
    oval(72, 42, 528, 266, fill=(255, 243, 228, 255), outline=INK, width=6 * fine)
    oval(92, 54, 508, 246, fill=(255, 249, 238, 255))
    for degrees in range(15, 375, 30):
        cos, sin = math.cos(math.radians(degrees)), math.sin(math.radians(degrees))
        stitch = (300 + 240 * cos, 156 + 122 * sin, 300 + 272 * cos, 160 + 140 * sin)
        draw.line([end * fine for end in stitch], fill=LILAC, width=5 * fine)
    if front:
        rim = Image.new("L", big.size, 0)
        cut = ImageDraw.Draw(rim)
        cut.rectangle((0, 178 * fine, width * fine, height * fine), fill=255)
        oval(78, 48, 522, 260, on=cut, fill=0)
        # It comes in softly at the sides, so nobody who leans on the rim is cut off in a straight line.
        soft = np.clip((np.arange(height * fine)[:, None] / fine - 186) / 34, 0, 1)
        alpha = np.minimum(np.asarray(rim).astype(float) * soft, np.asarray(big.split()[3]))
        big.putalpha(Image.fromarray(np.uint8(alpha)))
    return big.resize((width, height), Image.LANCZOS)


def shadow():
    spot = Image.new("L", (192, 96), 0)
    ImageDraw.Draw(spot).ellipse((28, 20, 164, 76), fill=255)
    out = Image.new("RGBA", spot.size, (90, 50, 20, 0))
    out.putalpha(spot.filter(ImageFilter.GaussianBlur(11)))
    return out


def ball():
    """The red ball the dogs carry in their own drawings."""
    out = Image.new("RGBA", (256, 256))
    draw = ImageDraw.Draw(out)
    draw.ellipse((8, 8, 248, 248), fill=(74, 30, 26, 255))
    draw.ellipse((24, 24, 232, 232), fill=(226, 48, 44, 255))
    shade = Image.new("L", out.size, 0)
    ImageDraw.Draw(shade).ellipse((24, 24, 232, 232), fill=255)
    ImageDraw.Draw(shade).ellipse((4, 0, 206, 196), fill=0)
    out.paste(Image.new("RGBA", out.size, (168, 26, 34, 255)), (0, 0), shade)
    ImageDraw.Draw(out).ellipse((66, 52, 128, 104), fill=(255, 176, 164, 255))
    return out.resize((64, 64), Image.LANCZOS)


def night():
    """Evening blue over everything but the lamplight round the bed; drawn over twice the room's width, the bed in the middle."""
    width, height = 352, 176
    ys, xs = np.mgrid[0:height, 0:width]
    x = (xs + 0.5) / width * 3526 - 1763
    y = (ys + 0.5) / height * 1760 - 20
    glow = np.exp(-((x / 520) ** 2 + ((y - 1110) / 330) ** 2))
    out = np.zeros((height, width, 4), np.uint8)
    out[..., :3] = (40, 36, 92)
    out[..., 3] = np.clip(255 * (0.60 * (1 - glow) + 0.06), 0, 255)
    return Image.fromarray(out)


def ensure_meta(path, like):
    meta = path.with_name(path.name + ".meta")
    if not meta.exists():
        meta.write_text(re.sub(r"guid: \w+", "guid: " + uuid.uuid4().hex, like.read_text()))


def main():
    OUT.mkdir(exist_ok=True)
    ensure_meta(OUT, ART / "Nursery.meta")
    room = big_room()
    room.save(OUT / "Room.bytes", "JPEG", quality=86, optimize=True, progressive=False)
    card = room.crop((0, px(120), room.width, px(850)))
    card = card.resize((900, round(card.height * 900 / card.width)), Image.LANCZOS)
    card.save(OUT / "Card.bytes", "JPEG", quality=86, optimize=True)
    drawn = {"Bed": bed(False), "BedFront": bed(True), "Shadow": shadow(), "Ball": ball(), "Night": night()}
    for name, picture in drawn.items():
        picture.save(OUT / f"{name}.bytes", "PNG", optimize=True)
    for path in sorted(OUT.glob("*.bytes")):
        ensure_meta(path, ART / "Nursery" / "Backdrop.bytes.meta")
        print(f"{path.name}: {path.stat().st_size // 1024} KB")


if __name__ == "__main__":
    main()
