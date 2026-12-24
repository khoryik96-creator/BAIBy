"""The nine presents a pet brings home from its friends, as loose pieces: the game strings them along the line of any pet's neck
(`PetPresents.cs`, `PetArt/Necks.txt`) or lays them over its eyes. Bands and cords are drawn by the game itself.

Every piece hangs from 0, 0: that point goes on the neck's line (for sunglasses, between the eyes).
"""

import math

from PIL import Image

from draw import *  # noqa: F401,F403
from draw import BLUE, FERN, FERN_DARK, GRAPE, HONEY, INK, ORANGE, PINK, RED, RED_DARK, TAN, WOOD, WOOD_DARK  # noqa: F401

CREAM_STRIPE = '#FFF6E4'


def _medal():
    return (circle(0, 14, 25, HONEY, 4.8) + circle(0, 14, 17, '#FFE08A')
            + plain('M0 0l4.3 8.9 9.8 1.3-7.1 6.8 1.8 9.7-8.8-4.7-8.8 4.7 1.8-9.7-7.1-6.8 9.8-1.3Z', ORANGE))


def _bell():
    return group(shape('M0-24c13 0 20 9 20 21v10c0 4 3 6 6 9v4h-52v-4c3-3 6-5 6-9V-3c0-12 7-21 20-21Z', HONEY, 4.4)
                 + shape('M-8 20h16a8 8 0 0 1-16 0Z', WOOD, 4) + line('M-10 2v-6c0-5 2-8 5-10', '#FFF', 3.6, .8), 0, 16, .92)


def _scarf_end():
    tail = 'M-17 0h34l7 66h-44Z'
    fringe = ''.join(line(f'M{x} 66v{length}', INK, 7) for x, length in ((-20, 11), (-9, 12), (2, 12), (13, 12), (23, 11)))
    fringe += ''.join(line(f'M{x} 66v{length}', RED, 2.8) for x, length in ((-20, 10), (-9, 11), (2, 11), (13, 11), (23, 10)))
    return group(shape(tail, RED, 4.6) + plain('M-19.5 30h40l1.3 11h-42Z', CREAM_STRIPE) + plain('M-21 50h43.5l1 9h-45Z', CREAM_STRIPE) + fringe
                 + line(tail, INK, 4.6) + shape('M-22-14c0-8 44-8 44 0v16c0 8-44 8-44 0Z', RED, 4.6), 0, 4, 1, -9)


def _lily():
    return group(shape('M-34 16c0-12 68-12 68 0 0 14-68 14-68 0Z', FERN_DARK, 4)
                 + shape('M0 18C-20 16-34 2-33-12c9 0 16 3 21 8 0-13 5-22 12-28 7 6 12 15 12 28 5-5 12-8 21-8C34 2 20 16 0 18Z', PINK, 4.4)
                 + line('M0 18c-9-8-13-15-12-22M0 18c9-8 13-15 12-22', INK, 3.4) + circle(0, 6, 5, HONEY, 3), 0, 6, .95)


def _bow():
    left, right = 'M0 0C-16-24-44-30-58-20c6 8 2 14 6 20-6 8 0 16-2 24C-36 30-12 18 0 0Z', 'M0 0C16-24 44-30 58-20c-6 8-2 14-6 20 6 8 0 16 2 24C36 30 12 18 0 0Z'
    return group(shape(left, ORANGE, 4.4) + shape(right, ORANGE, 4.4)
                 + line('M-8-1c-14-3-28-4-40-3M8-1c14-3 28-4 40-3M-24-3l-8-10M24-3l8-10M-26-2l-8 12M26-2l8 12', '#8A3F16', 3)
                 + shape('M-10-2h20c1 12-4 18-10 22-6-4-11-10-10-22Z', TAN, 4) + shape('M-13-4c0-8 26-8 26 0 0 5-26 5-26 0Z', WOOD_DARK, 4), 0, 3, .95)


def _pearl(fill, light, shadow, radius):
    k = radius / 10.5
    return (circle(0, 0, radius, fill, 4) + circle(-3 * k, -3.5 * k, 3 * k, light)
            + plain(f'M{-7 * k:.1f} {4 * k:.1f}a{8.5 * k:.1f} {8.5 * k:.1f} 0 0 0 {14 * k:.1f} 0c{-3 * k:.1f} {3 * k:.1f} {-11 * k:.1f} {3 * k:.1f} {-14 * k:.1f} 0Z', shadow))


def _crystal():
    gem = (shape('M-17-20 0-36 17-20 13 22 0 36-13 22Z', '#8FE0F5', 4.6) + plain('M0-34 15-20 11 21 0 33Z', '#4DB4DA', .7)
           + line('M0-34V34M-16-20H16', INK, 2.6, .45) + line('M-8-12v22', '#FFF', 4, .85) + shape('M-9-37h18v8H-9Z', HONEY, 3.8))
    return glow(0, 32, 50, '#BFF3FF') + group(gem, 0, 34, .95) + spark(-34, 18, 8, '#FFF') + spark(37, 50, 7, '#FFF')


def _flower(fill):
    points = [(math.cos(math.radians(72 * i - 90)), math.sin(math.radians(72 * i - 90))) for i in range(5)]
    return (''.join(circle(round(11.7 * x, 1), round(11.7 * y, 1), 9.3, fill, 3.4) for x, y in points)
            + ''.join(circle(round(10.5 * x, 1), round(10.5 * y, 1), 7.8, fill) for x, y in points) + circle(0, 0, 6.3, HONEY, 2.8))


def _glasses():
    return group(line('M296 214l-22-8M420 208l20-10', INK, 9) + line('M352 220c6-6 10-6 16-1', INK, 10)
                 + shape('M296 206c18-7 40-7 58 0 4 28-6 46-28 46-23 0-33-20-30-46Z', '#4A3B6B', 7) + shape('M364 203c18-7 38-8 55-2 4 27-5 46-26 47-22 0-32-18-29-45Z', '#4A3B6B', 7)
                 + line('M296 206c18-7 40-7 58 0M364 203c18-7 38-8 55-2', HONEY, 7) + line('M292 208c20-9 44-9 64-1M362 205c18-9 42-9 60-3', INK, 2.6)
                 + plain('M310 216l12-3-13 24-6-8Z', '#FFF', .75) + plain('M378 212l12-3-13 24-6-8Z', '#FFF', .75), -358.5, -226, 1, 0)


def _glasses_side():
    """For a fish, seen from the side: one lens, and an arm going back over its cheek."""
    return (line('M-24-14L-84-24', INK, 10) + line('M22-12c7-5 12-4 16 2', INK, 9)
            + shape('M-30-22c20-8 44-8 64 0 4 30-7 50-31 50-25 0-36-22-33-50Z', '#4A3B6B', 7) + line('M-30-22c20-8 44-8 64 0', HONEY, 7)
            + line('M-34-20c22-10 48-10 70-1', INK, 2.6) + plain('M-15-11l13-3-14 26-7-9Z', '#FFF', .75))


PIECES = {
    'Medal': _medal, 'Bell': _bell, 'ScarfEnd': _scarf_end, 'Lily': _lily, 'Bow': _bow, 'Crystal': _crystal,
    'Pearl': lambda: _pearl('#FFF9F2', '#FFF', '#E9D8EE', 10.5), 'PinkPearl': lambda: _pearl(PINK, '#FFF', '#E57C93', 15),
    'FlowerPink': lambda: _flower(PINK), 'FlowerWhite': lambda: _flower('#FFF'), 'FlowerRed': lambda: _flower(RED), 'FlowerOrange': lambda: _flower(ORANGE),
    'Glasses': _glasses, 'GlassesSide': _glasses_side,
}


# ---------------------------------------------------------------- the pictures on the buttons
_CORD = 'M8 20C16 46 48 46 56 20'


def _along(count, first=.04, last=.96):
    a, b, c, d = (8, 20), (16, 46), (48, 46), (56, 20)
    for i in range(count):
        t = first + (last - first) * i / (count - 1)
        yield tuple(round((1 - t) ** 3 * a[k] + 3 * (1 - t) ** 2 * t * b[k] + 3 * (1 - t) * t * t * c[k] + t ** 3 * d[k], 1) for k in (0, 1))


def _cord(color, width):
    return line(_CORD, INK, width + 4.8) + line(_CORD, color, width)


def _button(name):
    def hung(piece, y, scale):
        return group(PIECES[piece](), 32, y, scale)
    if name == 'Medal':
        half = 'M8 20C12 33 22 39.500 32 39.500'
        return _cord(RED, 6) + line(half, INK, 10.8) + line(half, BLUE, 6) + hung('Medal', 39, .56)
    if name == 'BellCollar':
        return _cord(BLUE, 6) + hung('Bell', 39, .62)
    if name == 'Scarf':
        # Wound into a ring, so that it does not look like two arms.
        ring = 'M7 21C7 8 57 8 57 21C57 37 7 37 7 21Z'
        stripes = ''.join(line(f'M{x - 1.4:.1f} {y - 7}L{x + 1.4:.1f} {y + 7}', CREAM_STRIPE, 3.4) for x, y in ((15, 30.5), (28, 33), (54, 26)))
        inside = ''.join(line(f'M{x} 6v10', CREAM_STRIPE, 3.4) for x in (20, 33, 46))
        return (line(ring, INK, 18.6) + line(ring, RED_DARK, 14) + inside + plain('M9 19C14 12 50 12 55 19C50 27 14 27 9 19Z', '#B94455', .55)
                + line('M7 21C7 37 57 37 57 21', INK, 18.6) + line('M7 21C7 37 57 37 57 21', RED, 14) + stripes
                + group(PIECES['ScarfEnd'](), 42, 34, .5))
    if name == 'WaterLily':
        return _cord(FERN, 4.6) + hung('Lily', 38, .6)
    if name == 'Sunglasses':
        return group(PIECES['Glasses'](), 32, 33, .35)
    if name == 'Garland':
        colors = ('FlowerPink', 'FlowerWhite', 'FlowerOrange', 'FlowerRed', 'FlowerWhite', 'FlowerPink')
        return _cord(FERN_DARK, 1.6) + ''.join(group(PIECES[color](), x, y, .44) for (x, y), color in zip(_along(6), colors))
    if name == 'LeafBow':
        return _cord('#C98A4B', 4) + hung('Bow', 38, .5)
    if name == 'Pearls':
        return line(_CORD, INK, 2.6) + ''.join(group(PIECES['Pearl'](), x, y, .4) for x, y in _along(9)) + hung('PinkPearl', 43, .48)
    return _cord(GRAPE, 2) + hung('Crystal', 36, .62)


BUTTONS = ('Medal', 'BellCollar', 'Scarf', 'WaterLily', 'Sunglasses', 'Garland', 'LeafBow', 'Pearls', 'Crystal')


def button(name, size=192, margin=7):
    """A present's picture for its button, as big as it goes. The crystal's light may run over the edge."""
    scale = 8
    picture = raster(group(_button(name), 32, 32), 128, 128, scale)
    left, top, right, bottom = picture.getchannel('A').point(lambda a: 255 if a > 245 else 0).getbbox()
    side = max(right - left, bottom - top) * size / (size - 2 * margin)
    x, y = (left + right - side) / 2, (top + bottom - side) / 2
    return picture.convert('RGBa').transform((size * 3, size * 3), Image.Transform.EXTENT, (x, y, x + side, y + side), Image.Resampling.BICUBIC).resize(
        (size, size), Image.Resampling.LANCZOS).convert('RGBA')
