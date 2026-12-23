#!/usr/bin/env python3
"""Shows the packed postcards with any pet, put together the way the game does it.

    python3 tools/trips/preview.py out.png --pet Dog/Corgi/Red --pet Fish/Koi/Red/Young --card Park/First

Without `--card` it draws all thirty-six; a pet is Species/Breed/Coat, grown unless /Young follows, and /Still at the end
uses the portrait where a dog or cat would have a drawing of its own.
"""

import argparse
import io
import json
import math
import os
import sys
from functools import lru_cache

from PIL import Image, ImageDraw

sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import extras  # noqa: E402

ROOT = os.path.abspath(os.path.join(HERE, '..', '..'))
ASSETS = os.path.join(ROOT, 'unity', 'Assets', 'Resources', 'BAIby')
SCALE = 2
INK = (0x4A, 0x2F, 0x22)
# Postcard units to one pixel of a portrait, grown and young.
STILL = {'Cat': (.335, .28), 'Dog': (.335, .28), 'Rabbit': (.34, .27), 'Hamster': (.27, .22)}
# Portraits that look left; the others look at you or to the right.
LEFT = ('Rabbit', 'Hamster', 'Dog')
# Postcard units to one pixel of a 1x motion frame, and the point its feet stand on.
FRAME, FOOT = 1.24, (170, 213)
# Dogs whose own bound has no ball in it carry one instead.
NO_BALL = ('FrenchBulldog', 'Pekingese', 'ShihTzu')
BOUND, CARRY = 17, 16
# How far a pet looks out over what stands in front of it, at least.
PEEK = 62
STREET = {'Ginger': 'Oyen', 'Orange': 'OyenLean', 'White': 'Susu', 'Tricolor': 'Bara', 'Brown': 'Biskut'}


def packed(name):
    return Image.open(os.path.join(ASSETS, 'Trips', name + '.bytes')).convert('RGBA')


@lru_cache(None)
def eyes():
    rows = (row.split() for row in open(os.path.join(ASSETS, 'PetArt', 'Eyes.txt'), encoding='utf-8') if row.strip() and row[0] != '#')
    return {row[0]: [tuple(map(int, row[i:i + 4])) for i in (1, 5)] for row in rows}


@lru_cache(None)
def read():
    things, cards, place = {}, {}, None
    for row in open(os.path.join(ASSETS, 'Trips', 'Cards.txt'), encoding='utf-8'):
        row = row.strip()
        if not row or row[0] == '#':
            continue
        if row[0] == '[':
            place = row[1:-1]
        elif ':' in row:
            head, layers = row.split(':')
            cards[tuple(head.split())] = [layer.split() for layer in layers.split(';') if layer.strip()]
        else:
            name, *box = row.split()
            things[place, name] = tuple(map(int, box))
    return things, cards


@lru_cache(None)
def catalog(kind):
    return json.load(open(os.path.join(ASSETS, kind + 'Motion', 'catalog.json')))['entries']


@lru_cache(64)
def frame(pet, index):
    species, breed, coat, stage = pet
    name = f'{breed}/{coat}' if breed != 'StreetCat' else f'Street/{STREET[coat]}'
    entry = next((e for e in catalog(species) if e['id'] == name and e['stage'] == stage and e['fur'] == 'Neat'), None)
    if entry is None:
        return None
    if species == 'Dog':
        file, columns, cell = entry['file'], 4, index
    elif index < 53:
        file, columns, cell = entry['actionFile'], 3, index - 44
    else:
        file, columns, cell = entry['momentFile'], 4, index - 53
    sheet = Image.open(os.path.join(ROOT, 'art', species.lower() + '-motion', file)).convert('RGBA')
    x, y = cell % columns * 340, cell // columns * 240
    return sheet.crop((x, y, x + 340, y + 240))


@lru_cache(64)
def portrait(pet, asleep):
    """The pet's portrait cut to its drawing, looking right, in postcard pixels, and where a crown goes on it: the middle of its
    lower edge, its width and its lean. A fish sits in its travel bowl."""
    species, breed, coat, stage = pet
    art = Image.open(os.path.join(ASSETS, 'PetArt', species, breed, coat, stage + ('Rest' if asleep else 'Awake') + '.bytes')).convert('RGBA')
    whole = art
    box = art.getchannel('A').point(lambda a: 255 if a > 40 else 0).getbbox()
    art = art.crop(box)
    if species == 'Fish':
        x, y, width, height = extras.BOWL_ROOM
        fit = min(width / art.width, height / art.height) * (1 if stage == 'Grown' else .78)
        bowl = packed('BowlBack')
        art = resized(art, fit * SCALE)
        bowl.alpha_composite(art, (round(x * SCALE - art.width / 2), round(y * SCALE - art.height / 2)))
        bowl.alpha_composite(packed('BowlFront'))
        return bowl, (x * SCALE, 20 * SCALE, 62 * SCALE, 0)
    scale, crown = STILL[species][stage == 'Young'] * SCALE, None
    pose = stage + ('Rest' if asleep else 'Awake')
    seen = eyes().get(f'{species}/{breed}/{coat}/{pose}') or eyes().get(f'{species}/{breed}/{pose}')
    if seen:
        (ax, ay), (bx, by) = (((left + right) / 2, (top + bottom) / 2) for left, top, right, bottom in seen)
        middle = round((ax + bx) / 2)
        top = next(y for y in range(whole.height) if max(whole.getpixel((x, y))[3] for x in range(middle - 4, middle + 5)) > 127)
        crown = ((middle - box[0]) * scale, (top - box[1]) * scale, 1.15 * (bx - ax) * scale, math.degrees(math.atan2(by - ay, bx - ax)))
    art = resized(art, scale)
    if species in LEFT:
        art = art.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
        crown = crown and (art.width - crown[0], crown[1], crown[2], -crown[3])
    return art, crown


def resized(picture, scale):
    return picture.convert('RGBa').resize((max(1, round(picture.width * scale)), max(1, round(picture.height * scale))), Image.Resampling.LANCZOS).convert('RGBA')


def stand(card, art, foot, x, y, size, turn, flip):
    """Puts a picture on the card with its foot at x, y, turned about that foot."""
    if flip:
        art, foot = art.transpose(Image.Transpose.FLIP_LEFT_RIGHT), (art.width - foot[0], foot[1])
    if size != 1:
        art, foot = resized(art, size), (foot[0] * size, foot[1] * size)
    reach = 2 * max(art.width, art.height)
    room = Image.new('RGBA', (2 * reach, 2 * reach), (0, 0, 0, 0))
    room.paste(art, (round(reach - foot[0]), round(reach - foot[1])))
    if turn:
        room = room.rotate(-turn, Image.Resampling.BICUBIC, center=(reach, reach))
    over = Image.new('RGBA', card.size, (0, 0, 0, 0))
    over.paste(room, (round(x * SCALE - reach), round(y * SCALE - reach)))
    card.alpha_composite(over)


def soft(card, x, y, rx, ry, color, alpha):
    """An ellipse: flat with a hard edge for a shade, fading out for a glow (alpha is a function of the distance)."""
    x, y, rx, ry = (v * SCALE for v in (x, y, rx, ry))
    left, top, right, bottom = max(0, int(x - rx)), max(0, int(y - ry)), min(card.width, int(x + rx) + 2), min(card.height, int(y + ry) + 2)
    mask = Image.new('L', (right - left, bottom - top))
    mask.putdata([round(255 * alpha((((left + i + .5 - x) / rx) ** 2 + ((top + j + .5 - y) / ry) ** 2) ** .5)) for j in range(bottom - top) for i in range(right - left)])
    layer = Image.new('RGBA', card.size, (*color, 0))
    layer.paste(Image.new('RGBA', mask.size, (*color, 255)), (left, top))
    full = Image.new('L', card.size, 0)
    full.paste(mask, (left, top))
    layer.putalpha(full)
    card.alpha_composite(layer)


def fade(distance):
    return 0 if distance >= 1 else .95 - .5 * distance / .45 if distance < .45 else .45 * (1 - distance) / .55


def lifted(y, height, rim):
    """The pet's feet, higher when it would not look over what stands in front of it."""
    return min(y, rim - PEEK + height) if rim else y


def postcard(place, kind, pet, still=False):
    things, cards = read()
    who = 'still' if still or pet[0] not in ('Dog', 'Cat') else pet[0].lower()
    layers = cards[place, kind, who]
    if any(layer[0] == 'pose' and frame(pet, int(layer[7])) is None for layer in layers):
        layers = cards[place, kind, 'still']
    scene = next((layer[1] for layer in layers if layer[0] == 'scene'), place)
    card, sheet = packed(scene), packed(place + 'Things')

    def cut(name):
        left, top, width, height = things[place, name]
        return sheet.crop((left, top, left + width, top + height))
    for name, *values in layers:
        if name == 'scene':
            continue
        if name == 'shade':
            x, y, width, strength = map(float, values)
            soft(card, x, y, width, width * .13, INK, lambda d, s=strength: s if d < 1 else 0)
        elif name == 'glow':
            x, y, radius = map(float, values[:3])
            soft(card, x, y, radius, radius, tuple(bytes.fromhex(values[3])), fade)
        elif name in ('pose', 'still'):
            x, y, size, turn = map(float, values[:4])
            flip, rim, crown = values[4] == '1', float(values[5]), None
            if name == 'pose':
                index = int(values[6])
                art = frame(pet, CARRY if index == BOUND and pet[1] in NO_BALL else index)
                foot, size = FOOT, size * FRAME * SCALE
                height = foot[1] - art.getchannel('A').point(lambda a: 255 if a > 40 else 0).getbbox()[1]
            else:
                art, crown = portrait(pet, values[6] == '1')
                foot, height = (art.width / 2, art.height), art.height
            y = lifted(y, height * size / SCALE, rim)
            stand(card, art, foot, x, y, size, turn, flip)
            if name == 'still' and values[7] == '1' and crown:
                picture = cut('Crown')
                scale = crown[2] * size / picture.width
                stand(card, picture, (picture.width / 2, picture.height * .84), x + (crown[0] - foot[0]) * size / SCALE, y + (crown[1] - foot[1]) * size / SCALE,
                      scale, crown[3], False)
        else:
            card.alpha_composite(cut(name), tuple(map(int, values)))
    return card.convert('RGB')


def main():
    options = argparse.ArgumentParser()
    options.add_argument('out')
    options.add_argument('--pet', action='append')
    options.add_argument('--card', action='append')
    options.add_argument('--width', type=int, default=300)
    options.add_argument('--columns', type=int)
    options = options.parse_args()
    pets = []
    for text in options.pet or ['Dog/Corgi/Red']:
        parts = text.split('/')
        still = parts[-1] == 'Still'
        parts = parts[:-1] if still else parts
        pets.append(((*parts[:3], parts[3] if len(parts) > 3 else 'Grown'), still))
    names = [tuple(name.split('/')) for name in options.card or []] or [key[:2] for key in read()[1] if key[2] == 'dog']
    shown = [(name, pet, still) for name in names for pet, still in pets]
    columns = options.columns or (len(pets) if len(pets) > 1 else 6)
    width, height = options.width, options.width * 7 // 10
    out = Image.new('RGB', (columns * (width + 6) + 6, -(-len(shown) // columns) * (height + 6) + 6), INK)
    from concurrent.futures import ProcessPoolExecutor
    with ProcessPoolExecutor() as pool:
        for i, picture in enumerate(pool.map(_small, [(name, pet, still, width) for name, pet, still in shown], chunksize=4)):
            out.paste(Image.open(io.BytesIO(picture)), (6 + i % columns * (width + 6), 6 + i // columns * (height + 6)))
    out.save(options.out)


def _small(job):
    (place, kind), pet, still, width = job
    data = io.BytesIO()
    postcard(place, kind, pet, still).resize((width, width * 7 // 10), Image.Resampling.LANCZOS).save(data, 'PNG')
    return data.getvalue()


if __name__ == '__main__':
    main()
