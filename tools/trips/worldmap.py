"""The map of Pet trips: three roads, one for each toy, by three distances, one for each snack; and how a place looks on it, as
a round picture, or in the mist while nobody has been there.
"""

from PIL import Image, ImageFilter

from draw import *  # noqa: F401,F403
from draw import (FERN, HONEY, INK, PINK_LIGHT, circle, cloud, flower, group, line, plain, raster, shape, sky)  # noqa: F401

WIDTH, HEIGHT = 390, 690
# Where the places are: across by road, down by distance (the furthest first), and home.
ACROSS, DOWN, HOME = (104, 211, 318), (150, 306, 462), (211, 634)


def fir(x, y, scale=1, fill='#2F7F5E', snowy=False):
    return group(line('M0 8v10', INK, 5) + shape('M0-34 13-12H-13ZM0-20 17 8H-17Z', fill, 3.2)
                 + (plain('M0-32 7-20c-4 3-10 3-14 0Z', '#FFF') if snowy else ''), x, y, scale)


def _road(d):
    return line(d, INK, 24) + line(d, '#FBE5BC', 17.5) + f'<path d="{d}" fill="none" stroke="#E9C080" stroke-width="3.2" stroke-dasharray="9 9" stroke-linecap="round"/>'


def _water():
    deep = ('M-72 92c40-12 104-12 144 0 12 40-10 78-4 114 8 42 14 66 4 106s-10 72 0 114 6 92-22 122H-48c-28-30-34-72-22-122s8-76 0-114-10-74-2-110-16-72-2-110Z')
    light = ('M-56 104c36-10 78-10 112 0 8 36-10 70-4 104s14 68 4 104-10 74 0 114 2 78-22 106H-34c-22-28-28-68-18-108s8-76 0-114-10-70-2-104-14-68 0-102Z')
    waves = ((168, 216), (238, 232), (166, 250), (236, 372), (166, 392), (240, 404), (170, 516))
    return group(plain(deep, '#7CCBF2') + plain(light, '#A4DCFA'), ACROSS[1]) + ''.join(line(f'M{x} {y}c6-3 12-3 18 0', '#FFF', 3, .9) for x, y in waves)


def ground():
    left, middle, right = ACROSS
    x, y = HOME
    land = (  # snow, the cave's hills; wheat, the castle's green; meadow, wood
        ('M0 74C30 40 66 38 96 60s52 6 76 30v150H0Z', '#F6FBFF'), ('M0 134c40-16 100-16 180 6v110H0Z', '#E1EEF9'),
        ('M250 100c20-34 56-46 84-28s40-6 56 4v174H250Z', '#9C8BDB'), ('M250 142c40-20 94-22 140-8v116H250Z', '#8776CC'),
        ('M0 238c56-26 124-22 190-4v190H0Z', '#F9E3A6'), ('M0 296c56-16 124-12 190 2v130H0Z', '#F3D68D'),
        ('M240 238c50-26 104-28 150-8v200H240Z', '#D9C7F5'), ('M240 294c50-14 104-14 150-2v140H240Z', '#C9B4F0'),
        ('M0 412c56-24 124-20 190-2v190H0Z', '#B4E2A2'), ('M0 470c56-14 124-12 190 0v130H0Z', '#A5DC92'),
        ('M240 412c50-26 104-22 150-4v200H240Z', '#6DB98A'), ('M240 472c50-14 104-12 150 0v130H240Z', '#5BA878'))
    jetty = line(f'M{middle} 566V120', INK, 24) + line(f'M{middle} 566V120', '#DDA05F', 17.5) + ''.join(line(f'M{middle - 8} {at}h16', '#B0733B', 2.6) for at in range(128, 566, 11))
    flowers = ((22, 560, '#FFF'), (40, 590, PINK_LIGHT), (150, 662, PINK_LIGHT), (20, 520, '#FFF'), (366, 596, '#FFF'), (290, 662, '#FFF'), (352, 664, PINK_LIGHT),
               (44, 664, '#FFF'), (146, 592, '#FFF'), (276, 592, PINK_LIGHT))
    wheat = ''.join(line(f'M{at} {up}v-12M{at - 5} {up - 7}l5 4 5-4M{at - 5} {up - 12}l5 4 5-4', '#C79433', 2.6) for at, up in ((18, 386), (32, 392)))
    crystals = group(shape('M0-14 7-2 4 12H-5L-8-2Z', '#FF9FC4', 2.6), 374, 222, .9, 10) + group(shape('M0-14 7-2 4 12H-5L-8-2Z', '#8FE0F5', 2.6), 362, 228, .66, -14)
    return (sky('#AEDCFF', '#E4F5FF', None, WIDTH, HEIGHT) + cloud(40, 30, .44) + cloud(224, 24, .4) + cloud(356, 38, .42) + ''.join(plain(d, fill) for d, fill in land)
            + _water() + plain('M0 566c60-26 130-20 196-20s136-8 194 6v140H0Z', '#98D68A') + plain('M0 640c90-20 280-20 390 0v50H0Z', '#84CB76')
            + _road(f'M{x} {y}C{x - 44} {y - 6} {left} {y - 14} {left} {y - 78}V120') + _road(f'M{x} {y}C{x + 44} {y - 6} {right} {y - 14} {right} {y - 78}V120')
            + jetty + _road(f'M{middle} {y}V562') + ''.join(flower(at, up, 4, color) for at, up, color in flowers)
            + fir(374, 566, .84) + fir(356, 572, .6) + fir(378, 396, .5) + fir(18, 226, .5, '#4FA58C', True) + wheat + crystals)


# ---------------------------------------------------------------- a place on the map
# The square of its picture that tells most about it (from the left, from the top, how big), in postcard units.
VIEW = {'Park': (0, 60, 232), 'Farm': (392, 86, 190), 'Mountain': (110, 18, 236), 'Pond': (372, 178, 160), 'Seaside': (0, 96, 224), 'Island': (10, 32, 246),
        'Wood': (16, 150, 214), 'Castle': (138, 16, 320), 'Cave': (404, 174, 192)}
MIST = {'Park': (214, 240, 206), 'Farm': (255, 240, 200), 'Mountain': (226, 240, 255), 'Pond': (210, 240, 250), 'Seaside': (214, 238, 255), 'Island': (255, 226, 204),
        'Wood': (196, 226, 204), 'Castle': (232, 220, 255), 'Cave': (214, 200, 250)}


def spot(place, picture, size=240):
    left, top, wide = (value * picture.width / 600 for value in VIEW[place])
    return picture.convert('RGB').crop((round(left), round(top), round(left + wide), round(top + wide))).resize((size, size), Image.Resampling.LANCZOS)


def mist(place, picture, size=(120, 84)):
    """Its colours, not its secrets: so soft that a few pixels are enough."""
    soft = picture.convert('RGB').resize((600, 420), Image.Resampling.LANCZOS).filter(ImageFilter.GaussianBlur(23))
    return Image.blend(soft, Image.new('RGB', soft.size, MIST[place]), .42).resize(size, Image.Resampling.LANCZOS)


def clouds():
    """What lies over the mist, 600 x 420."""
    return ''.join(cloud(x, y, scale) for x, y, scale in ((60, 70, 1.5), (540, 84, 1.35), (20, 330, 1.9), (584, 318, 1.8), (170, 404, 1.6), (430, 410, 1.7), (300, 424, 1.3)))
