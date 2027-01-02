#!/usr/bin/env python3
"""Draws everything pet trips show and packs it for the game.

    pip install -r tools/trips/requirements.txt
    python3 tools/trips/build.py

Writes unity/Assets/Resources/BAIby/Trips/ (packed files, so there is no texture import; the game decodes them when a trip
first needs them):

- `{Place}.bytes`: the place as a JPEG, twice the postcard's 600 x 420 units, with `MountainNight` for the northern lights.
- `{Place}Things.bytes`: a PNG sheet of everything that stands in the place's postcards.
- `Cards.txt`: where each thing is on its sheet, and every postcard's layers (see `layer`).
- `BowlBack.bytes` and `BowlFront.bytes`: the bowl a fish travels in, behind it and in front of it.
- `Presents.bytes` and `Pieces.txt`: the loose pieces of the presents that friends give and of the backpack, and where each is on that sheet.
- `Far{Toy}.bytes` and `Near{Toy}.bytes`: the two bands that pass by while a pet walks the road its toy leads it.
- `Map.bytes`, `Spot{Place}.bytes` and `Mist{Place}.bytes`: the map, a place's round picture on it, and what can be seen of a place
  nobody has been to, with `Clouds.bytes` to lay over that where it is shown big.
- `WalkPath.bytes`, `WashRoom.bytes`, `WashTubBack.bytes` and `WashTubFront.bytes`: the walk with a cat or a dog, and its bath afterwards (walk.py).
- `BagBack.bytes`, `BagFront.bytes`, `Bed.bytes` and `Sign.bytes`: the bag to pack, and the empty bed of a pet that is out.

and unity/Assets/Resources/BAIby/UI/Stickers/Trips/: the trips' stickers, the passport's stamps and a picture of each present, as
sprites like the interface's own.
"""

import io
import os
import sys
import uuid
from concurrent.futures import ProcessPoolExecutor
from functools import partial

from PIL import Image, ImageChops

sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import cards  # noqa: E402
import draw  # noqa: E402
import extras  # noqa: E402
import lucky  # noqa: E402
import places  # noqa: E402
import presents  # noqa: E402
import roads  # noqa: E402
import stamps  # noqa: E402
import stickers  # noqa: E402
import walk  # noqa: E402
import worldmap  # noqa: E402
from render_icons import FOLDER_META, META, ROOT, ensure_meta  # noqa: E402

SCALE = 2
OUT = os.path.join(ROOT, 'unity', 'Assets', 'Resources', 'BAIby', 'Trips')
STICKERS = os.path.join(ROOT, 'unity', 'Assets', 'Resources', 'BAIby', 'UI', 'Stickers', 'Trips')
STICKER_SIZE, STAMP_SIZE = 192, 256
PACKED_META = 'fileFormatVersion: 2\nguid: {guid}\nTextScriptImporter:\n  externalObjects: {{}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n'
SHEET_WIDTH = 1600


# ---------------------------------------------------------------- pieces
def drawn(thing):
    """A thing or a friend as a picture of the whole postcard, and its box."""
    if isinstance(thing, cards.Friend):
        x, y, height, flip, turn = thing.values
        art = Image.open(os.path.join(HERE, 'friends', thing.name + '.png')).convert('RGBA')
        art = art.transpose(Image.Transpose.FLIP_LEFT_RIGHT) if flip else art
        size = (round(art.width * height * SCALE / art.height), round(height * SCALE))
        art = art.convert('RGBa').resize(size, Image.Resampling.LANCZOS)
        if turn:
            art = art.rotate(-turn, Image.Resampling.BICUBIC, expand=True)
        picture = Image.new('RGBA', (draw.WIDTH * SCALE, draw.HEIGHT * SCALE), (0, 0, 0, 0))
        picture.paste(art.convert('RGBA'), (round(x * SCALE - art.width / 2), round(y * SCALE - art.height / 2 - size[1] / 2)))
    else:
        picture = draw.raster(thing.content, scale=SCALE)
        if thing.cut:
            nearer = draw.raster(thing.cut, scale=SCALE).getchannel('A')
            picture.putalpha(ImageChops.multiply(picture.getchannel('A'), ImageChops.invert(nearer)))
    box = picture.getchannel('A').point(lambda a: 255 if a > 2 else 0).getbbox()
    return picture.crop(box), box[:2]


class Sheet:
    """Pictures side by side in rows, tallest first."""

    def __init__(self):
        self.pieces = []

    def add(self, name, picture):
        for piece in self.pieces:
            if piece[1].size == picture.size and piece[1].tobytes() == picture.tobytes():
                return piece[0]
        names = [piece[0] for piece in self.pieces]
        number = 2
        unique = name
        while unique in names:
            unique, number = f'{name}{number}', number + 1
        self.pieces.append((unique, picture))
        return unique

    def pack(self, width=SHEET_WIDTH, gap=2):
        width = max([width] + [picture.width for _, picture in self.pieces])
        rows, spots = [], {}
        for name, picture in sorted(self.pieces, key=lambda piece: (-piece[1].height, piece[0])):
            row = next((row for row in rows if row[1] + picture.width <= width and picture.height <= row[2]), None)
            if row is None:
                row = [rows[-1][0] + rows[-1][2] + gap if rows else 0, 0, picture.height]
                rows.append(row)
            spots[name] = (row[1], row[0])
            row[1] += picture.width + gap
        used = max(x + picture.width for name, picture in self.pieces for x in (spots[name][0],))
        sheet = Image.new('RGBA', (used, rows[-1][0] + rows[-1][2]), (0, 0, 0, 0))
        for name, picture in self.pieces:
            sheet.paste(picture, spots[name])
        return sheet, {name: (*spots[name], picture.width, picture.height) for name, picture in self.pieces}


# ---------------------------------------------------------------- files
def packed_png(picture):
    data = io.BytesIO()
    picture.save(data, 'PNG', optimize=True)
    data = data.getvalue()
    try:
        import oxipng
    except ImportError:
        return data
    return oxipng.optimize_from_memory(data, level=4)


def spread(picture):
    """The picture with the colour of its edges carried over into the see-through pixels next to them. Where the game draws a
    picture itself, colours are smoothed apart from alpha: black in those pixels would show as a thin dark line."""
    alpha = picture.getchannel('A')
    under = Image.new('RGBA', picture.size, (0, 0, 0, 0))
    # What hardly shows has no true colour left, so what shows well goes over it.
    for least in (0, 24):
        solid = picture.copy()
        solid.putalpha(alpha.point([255 if a > least else 0 for a in range(256)]))
        for step in ((-1, -1), (1, -1), (-1, 1), (1, 1), (0, -1), (0, 1), (-1, 0), (1, 0), (0, 0)):
            moved = Image.new('RGBA', picture.size, (0, 0, 0, 0))
            moved.paste(solid, step)
            under.alpha_composite(moved)
    under.putalpha(alpha)
    return under


def packed_jpeg(picture):
    data = io.BytesIO()
    picture.convert('RGB').save(data, 'JPEG', quality=90, subsampling=0, optimize=True)
    return data.getvalue()


def write(name, data):
    path = os.path.join(OUT, name)
    save(path, data.encode() if isinstance(data, str) else data)
    ensure_meta(path, PACKED_META)
    return len(data)


def save(path, data):
    if os.path.exists(path):
        with open(path, 'rb') as handle:
            if handle.read() == data:
                return
    with open(path, 'wb') as handle:
        handle.write(data)


def number(value):
    return f'{round(value, 3):g}'


def layer(value, place, sheet, corners):
    """One layer as text. Lengths are in postcard units; a thing's corner is in the scene's pixels."""
    if isinstance(value, cards.Shade):
        return 'shade ' + ' '.join(map(number, value.values))
    if isinstance(value, cards.Glow):
        x, y, radius, color = value.values
        return f'glow {number(x)} {number(y)} {number(radius)} {color.lstrip("#")}'
    if isinstance(value, cards.Spot):
        x, y, size, turn, flip = value.values
        spot = f'{number(x)} {number(y)} {number(size)} {number(turn)} {int(flip)} {number(value.rim)}'
        if hasattr(value, 'pose'):
            return f'pose {spot} {value.pose}'
        return f'still {spot} {int(value.asleep)} {int(value.crown)}'
    if id(value) not in corners:
        draw.restart(1000)
        picture, corner = drawn(value)
        corners[id(value)] = (sheet.add(value.name, picture), corner)
    name, corner = corners[id(value)]
    return f'{name} {corner[0]} {corner[1]}'


def build_place(place):
    """A place's sheet of things, and its lines of Cards.txt."""
    sheet, corners, rows = Sheet(), {}, []
    usual = [layer(value, place, sheet, corners) for value in cards.USUAL.get(place, ())]
    rows.append(f'{place} Usual any: ' + '; '.join(usual))
    for kind in cards.KINDS:
        card = cards.CARDS[place, kind]
        for who in card.pets:
            layers = [layer(value, place, sheet, corners) for value in card.layers(who)]
            rows.append(f'{place} {kind} {who}: ' + '; '.join(layers) + (f'; scene {card.scene}' if card.scene else ''))
    if any(getattr(spot, 'crown', False) for kind in cards.KINDS for spot in cards.CARDS[place, kind].pets.values()):
        # The game puts it on the pet's head, wherever that is.
        crown = draw.raster(draw.centred('Crown', 32, 32, 1), 64, 64, 2 * SCALE)
        sheet.add('Crown', crown.crop(crown.getchannel('A').point(lambda a: 255 if a > 2 else 0).getbbox()))
    picture, spots = sheet.pack()
    print(f'{place}: {len(spots)} things on {picture.width} x {picture.height}')
    return packed_png(picture), [f'[{place}]', *(f'{name} {" ".join(map(str, spot))}' for name, spot in spots.items()), *(row.rstrip() for row in rows)]


def build_presents():
    """The loose pieces of the presents on one sheet, each with the point it is held by, and their lines for Pieces.txt."""
    sheet, holds, reach = Sheet(), {}, 100
    for name, content in {**presents.PIECES, **extras.PIECES}.items():
        draw.restart()
        picture = draw.raster(draw.group(content(), reach, reach), 2 * reach, 2 * reach, SCALE)
        left, top, right, bottom = picture.getchannel('A').point(lambda a: 255 if a > 2 else 0).getbbox()
        holds[name] = (reach * SCALE - left, reach * SCALE - top)
        sheet.add(name, picture.crop((left, top, right, bottom)))
    picture, spots = sheet.pack(600)
    text = ['# Where each piece of the presents is on Presents.bytes (name x y width height, from the top left), and the point of it that',
            '# goes on the line of the pet\'s neck or between its eyes. Made by tools/trips/build.py.']
    text += [f'{name} {" ".join(map(str, spot))} {" ".join(map(str, holds[name]))}' for name, spot in spots.items()]
    return packed_png(picture), '\n'.join(text) + '\n'


def build_sticker(name):
    if name.startswith('Stamp'):
        return packed_png(draw.raster(stamps.stamp(name[len('Stamp'):]), 100, 100, STAMP_SIZE / 100))
    return packed_png(presents.button(name, STICKER_SIZE) if name in presents.BUTTONS else stickers.picture(name, STICKER_SIZE))


SCENES = {**{place: getattr(places, place.lower()) for place in cards.PLACES}, 'MountainNight': lucky.mountain_night}


def build_scene(name):
    """The scene, and what the map shows of the place."""
    draw.restart()
    picture = draw.raster(SCENES[name](), scale=SCALE)
    files = {name: packed_jpeg(picture)}
    if name in cards.PLACES:
        for thing in cards.USUAL.get(name, ()):
            draw.restart(1000)
            picture.alpha_composite(*drawn(thing))
        files['Spot' + name] = packed_jpeg(worldmap.spot(name, picture))
        files['Mist' + name] = packed_jpeg(worldmap.mist(name, picture))
    return files


# name -> (what draws it, its size in units, how many pixels a unit takes, whether something shows through it)
OTHERS = {
    'BowlBack': (extras.bowl_back, *extras.BOWL, SCALE, True), 'BowlFront': (extras.bowl_front, *extras.BOWL, SCALE, True),
    'Map': (worldmap.ground, worldmap.WIDTH, worldmap.HEIGHT, SCALE, False), 'Clouds': (worldmap.clouds, draw.WIDTH, draw.HEIGHT, 1.2, True),
    **{name: (*picture, True) for name, picture in extras.PICTURES.items()},
    **{'Far' + toy: (partial(roads.far, toy), roads.WIDTH, roads.FAR, SCALE, False) for toy in roads.TOYS},
    **{'Near' + toy: (partial(roads.near, toy), roads.WIDTH, roads.NEAR, SCALE, True) for toy in roads.TOYS},
    **walk.PICTURES,
}


def build_other(name):
    content, width, height, scale, clear = OTHERS[name]
    draw.restart()
    picture = draw.raster(content(), width, height, scale)
    return packed_png(spread(picture)) if clear else packed_jpeg(picture)


def main():
    for folder in (OUT, STICKERS):
        os.makedirs(folder, exist_ok=True)
        ensure_meta(folder, FOLDER_META)
    text = ["# Where each thing is on its place's sheet (name x y width height, from the top left), and every postcard's layers from",
            '# back to front, once for a dog, once for a cat and once for a still picture. Made by tools/trips/build.py.']
    with ProcessPoolExecutor() as pool:
        scenes, sheets, others = pool.map(build_scene, SCENES), pool.map(build_place, cards.PLACES), pool.map(build_other, OTHERS)
        names = [*stickers.TRIP_STICKERS, *presents.BUTTONS, *('Stamp' + place for place in cards.PLACES)]
        pictures = pool.map(build_sticker, names)
        total = sum(write(name + '.bytes', data) for files in scenes for name, data in files.items())
        print(f'{len(SCENES)} places, {total // 1024} KB')
        total = 0
        for place, (data, lines) in zip(cards.PLACES, sheets):
            total += write(place + 'Things.bytes', data)
            text += lines
        print(f'their things, {total // 1024} KB')
        for name, data in zip(names, pictures):
            target = os.path.join(STICKERS, name + '.png')
            save(target, data)
            ensure_meta(target, META.replace('maxTextureSize: 128', 'maxTextureSize: 256'), sprite_id=uuid.uuid4().hex[:16] + '0800000000000000')
        print(f'{len(names)} stickers')
        sizes = {name: write(name + '.bytes', data) for name, data in zip(OTHERS, others)}
        print('; '.join(f'{name} {size // 1024} KB' for name, size in sizes.items()))
    write('Cards.txt', '\n'.join(text) + '\n')
    data, text = build_presents()
    print(f'the presents, {(write("Presents.bytes", data) + write("Pieces.txt", text)) // 1024} KB')


if __name__ == '__main__':
    main()
