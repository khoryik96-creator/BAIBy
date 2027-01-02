"""Draws the interface's sticker pictures: the colourful, cocoa-outlined pictures on tiles, cards and buttons.

Each picture is a 64 x 64 viewBox of flat candy shapes with a 3-unit cocoa outline, a lighter glint and a darker shade, so
it looks like the babies and pets. The game never tints them (the line icons, render_icons.py, are the tinted ones).

    pip install -r tools/ui/requirements.txt
    python3 tools/ui/render_stickers.py

Writes unity/Assets/Resources/BAIby/UI/Stickers/<name>.png and a sprite .meta for any new file; existing metas keep their
GUIDs.
"""

import math
import os
import sys
import uuid

import cairosvg

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from render_icons import FOLDER_META, META, ROOT, ensure_meta  # noqa: E402

SIZE = 192
OUT = os.path.join(ROOT, 'unity', 'Assets', 'Resources', 'BAIby', 'UI', 'Stickers')

INK = '#4A2F22'
WHITE, CREAM, TAN, WOOD, WOOD_DARK = '#FFFFFF', '#FFF1DC', '#F0C590', '#D99A5B', '#B8763C'
RED, RED_DARK, PINK, PINK_LIGHT = '#FF7F8E', '#E85C70', '#FFB3C1', '#FFDCE2'
HONEY, HONEY_DARK, BUTTER = '#FFCF4A', '#F2A93B', '#FFE7A8'
FERN, FERN_DARK, MINT = '#8CD17D', '#5FAE55', '#D6F3E2'
BLUE, BLUE_DARK, SKY = '#8CCBFA', '#5AA6E0', '#DAF0FF'
GRAPE, GRAPE_DARK, LILAC = '#C3A9FF', '#9C7FE6', '#EBE2FF'
ORANGE, ORANGE_DARK, PEACH = '#FFA66B', '#EE8145', '#FFE0CC'
GREY, GREY_LIGHT = '#B9C3CE', '#E6ECF1'


class Art:
    """Shapes in drawing order. Flat shades that follow an outlined shape are clipped to it and go under its outline."""

    def __init__(self, items):
        self.items = items

    def __add__(self, other):
        return Art(self.items + other.items)

    def __str__(self):
        out, outline, clip = [], '', ''
        for kind, shape, fill, stroke in self.items:
            if kind == 'solid':
                Art.clips += 1
                clip = f'c{Art.clips}'
                out += [outline, f'<clipPath id="{clip}">{shape}/></clipPath>', f'{shape} {fill}/>']
                outline = f'{shape} fill="none" {stroke}/>'
            elif kind == 'flat' and outline:
                out.append(f'<g clip-path="url(#{clip})">{shape} {fill}{stroke}/></g>')
            else:
                out += [outline, f'{shape} {fill} {stroke}/>' if shape else fill]
                outline = ''
        return ''.join(out) + outline


Art.clips = 0


def shape(geometry, fill, width, stroke=INK, opacity=1.0):
    paint = f'fill="{fill}" fill-opacity="{opacity}"'
    line_style = f'stroke="{stroke}" stroke-width="{width}" stroke-linecap="round" stroke-linejoin="round"'
    if not width:
        return Art([('flat', geometry, paint, '')])
    return Art([('line' if fill == 'none' else 'solid', geometry, paint, line_style)])


def path(d, fill='none', width=3.0, stroke=INK):
    return shape(f'<path d="{d}"', fill, width, stroke)


def line(d, stroke=INK, width=3.0):
    return path(d, 'none', width, stroke)


def flat(d, fill, opacity=1.0):
    return shape(f'<path d="{d}"', fill, 0, opacity=opacity)


def disc(x, y, r, fill, width=3.0, stroke=INK):
    return shape(f'<circle cx="{x}" cy="{y}" r="{r}"', fill, width, stroke)


def oval(x, y, rx, ry, fill, width=3.0, turn=0, opacity=1.0):
    return shape(f'<ellipse cx="{x}" cy="{y}" rx="{rx}" ry="{ry}" transform="rotate({turn} {x} {y})"', fill, width,
                 opacity=opacity)


def box(x, y, w, h, r, fill, width=3.0, turn=0):
    return shape(f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{r}" transform="rotate({turn} {x + w / 2} {y + h / 2})"',
                 fill, width)


def glint(d, width=3.0, opacity=0.75):
    return path(d, 'none', width, '#FFFFFF" stroke-opacity="' + str(opacity))


def group(content, turn=0, x=32, y=32, scale=1.0, dx=0, dy=0):
    return Art([('raw', '', f'<g transform="translate({dx} {dy}) rotate({turn} {x} {y}) translate({x} {y}) scale({scale}) '
                 f'translate({-x} {-y})">{content}</g>', '')])


STAR = 'M32 7.5l7.4 15.3 16.6 2.3-12.1 11.7 3 16.7L32 45.6 17.1 53.5l3-16.7L8 25.1l16.6-2.3Z'
HEART = 'M32 54C17 44 7.5 35 7.5 23.5 7.5 15.500 13.500 10 20.500 10 25.500 10 29.500 12.500 32 17 34.500 12.500 38.500 10 43.500 10 50.500 10 56.500 15.500 56.500 23.500 56.500 35 47 44 32 54Z'


def eyes(x, y, gap, r=2.3):
    return disc(x - gap, y, r, INK, 0) + disc(x + gap, y, r, INK, 0)


def cheeks(x, y, gap, r=3):
    return oval(x - gap, y, r, r * 0.7, RED, 0, 0, 0.55) + oval(x + gap, y, r, r * 0.7, RED, 0, 0, 0.55)


def face(ground, features):
    # The feeling faces: one round little head, so only the expression changes.
    return (disc(32, 33, 24, ground) + flat('M12 41a24 24 0 0 0 40 0 24 24 0 0 1-40 0Z', INK, 0.08)
            + line('M32 9.500c-3-4 2-7.500 5-4.500', INK, 3) + features)


def nest(content):
    # The basket a baby comes in (docs/families.md), in front of what is in it.
    return (content + path('M6 38h52l-5 16.500a4.500 4.500 0 0 1-4.300 3.200H15.300a4.500 4.500 0 0 1-4.300-3.200Z', TAN)
            + line('M18 42l2 14M32 42v14M46 42l-2 14M9 47.500h46', WOOD, 2.6) + box(3, 32.500, 58, 9.500, 4.700, WOOD) + glint('M9 36h9', 2.6))


def bowl(colour, dark, content, mark=Art([])):
    return (content + path('M8 35h48l-6 18.500a3.500 3.500 0 0 1-3.300 2.500H17.300a3.500 3.500 0 0 1-3.300-2.500Z', colour)
            + flat('M13.200 47h37.600l-2.200 6.500a2 2 0 0 1-1.900 1.500H17.300a2 2 0 0 1-1.900-1.500Z', dark, 0.45) + mark)


def paw(x, y, s, fill, width=0):
    return group(oval(32, 41, 13, 10.500, fill, width) + oval(15.500, 30, 5.300, 6.800, fill, width, -20)
                 + oval(26, 19.500, 5.500, 7.300, fill, width, -6) + oval(38, 19.500, 5.500, 7.300, fill, width, 6)
                 + oval(48.500, 30, 5.300, 6.800, fill, width, 20), 0, 32, 32, s, x - 32, y - 32)


def sparkle(x, y, s, fill=HONEY, width=2.2):
    return path(f'M{x} {y - s}q{s * 0.18} {s * 0.82} {s} {s}q{-s * 0.82} {s * 0.18} {-s} {s}q{-s * 0.18} {-s * 0.82} {-s} {-s}'
                f'q{s * 0.82} {-s * 0.18} {s} {-s}Z', fill, width)


def sunrays(x, y, reach, rays, fill):
    # Wedges around a point, every other one left out.
    half = math.pi / (2 * rays)
    turns = [2 * math.pi * i / rays for i in range(rays)]
    corner = lambda turn: f'{x + reach * math.cos(turn):.1f} {y + reach * math.sin(turn):.1f}'  # noqa: E731
    return flat(''.join(f'M{x} {y}L{corner(t - half)}L{corner(t + half)}Z' for t in turns), fill)


def daisy(x, y, s):
    petals = ''.join(f'<circle cx="{x + s * math.cos(t):.1f}" cy="{y + s * math.sin(t):.1f}" r="{s * 0.62:.1f}"/>'
                     for t in (2 * math.pi * i / 6 for i in range(6)))
    return Art([('raw', '', f'<g fill="{WHITE}">{petals}</g><circle cx="{x}" cy="{y}" r="{s * 0.6:.1f}" fill="{HONEY}"/>', '')])


def bloom(x, y, s, fill, middle=HONEY):
    # A little flower with an outline of its own.
    petals = ''.join(f'<circle cx="{x + s * math.sin(t):.1f}" cy="{y - s * math.cos(t):.1f}" r="{s * 0.72:.1f}"/>'
                     for t in (2 * math.pi * i / 5 for i in range(5)))
    return Art([('raw', '', f'<g fill="{INK}" stroke="{INK}" stroke-width="4.800">{petals}</g><g fill="{fill}">{petals}</g>'
                 f'<circle cx="{x}" cy="{y}" r="{s * 0.72:.1f}" fill="{middle}"/>', '')])


def glow(colour='#FFFFFF'):
    # A soft round light, white for the game to tint.
    return Art([('raw', '', f'<defs><radialGradient id="glow"><stop offset="0" stop-color="{colour}" stop-opacity="1"/>'
                 f'<stop offset="0.35" stop-color="{colour}" stop-opacity="0.72"/><stop offset="1" stop-color="{colour}" stop-opacity="0"/>'
                 f'</radialGradient></defs><circle cx="32" cy="32" r="32" fill="url(#glow)"/>', '')])


def pickets(left, right, top, foot, step, fill=WHITE):
    # A picket fence: two rails with pointed boards over them.
    boards = Art([])
    x = left
    while x + 11 <= right + 0.1:
        boards += path(f'M{x} {foot}V{top + 6}l5.500-6 5.500 6V{foot}Z', fill, 2) + flat(f'M{x + 7.5} {foot}V{top + 3}l3.500 3.500V{foot}Z', TAN, 0.45)
        x += step
    return (box(left - 3, top + 14, right - left + 6, 6, 2, fill, 2) + box(left - 3, foot - 15, right - left + 6, 6, 2, fill, 2) + boards)


def flower(x, y, s, colour):
    petals = ''.join(f'<circle cx="{x + s * math.cos(t):.1f}" cy="{y + s * math.sin(t):.1f}" r="{s * 0.66:.1f}"/>'
                     for t in (2 * math.pi * i / 5 for i in range(5)))
    return Art([('raw', '', f'<g fill="{colour}">{petals}</g><circle cx="{x}" cy="{y}" r="{s * 0.6:.1f}" fill="{BUTTER}"/>', '')])


STICKERS = {
    'Tick': disc(32, 32, 26, FERN) + line('M20 33l8.500 8.500L45 24.500', INK, 5),
    'Bubble': disc(32, 32, 27, '#BFE3FB', 2.6) + flat('M32 59a27 27 0 0 0 26-20c-6 9-15 14-26 14S12 48 6 39a27 27 0 0 0 26 20Z', '#8CC8F0', 0.55)
        + flat('M13 27c2-8 8-13 15-14 2 0 2.500 3 .5 3.500-6 2-10 6-11.500 12-.5 2-4.500 1-4-1.500Z', '#FFFFFF', 0.95) + flat('M43 45a3 3 0 1 0 .1 0Z', '#FFFFFF', 0.8),
    'BubbleGold': disc(32, 32, 27, '#FFDF7A', 2.6) + flat('M32 59a27 27 0 0 0 26-20c-6 9-15 14-26 14S12 48 6 39a27 27 0 0 0 26 20Z', '#F2B632', 0.5)
        + path('M32 17l4.500 9.300 10.100 1.400-7.400 7.100 1.800 10.200L32 40.100l-9 4.900 1.800-10.200-7.400-7.100 10.100-1.400Z', '#FFF6D8', 2.2)
        + flat('M11 25c2-7 7-11 13-12.500 2-.3 2.500 2.500.5 3-5 1.800-8.500 5.500-10 10.500-.5 2-4 1-3.500-1Z', '#FFFFFF', 0.95),
    'Daisy': daisy(32, 32, 16),
    # ---------------------------------------------------------------- the garden gate
    # What a visitor leaves: a biscuit with a paw on it.
    'Treat': disc(32, 32, 24.500, '#F0B266') + flat('M32 56.500A24.500 24.500 0 0 0 55.500 25c-1 13-11 22-24 22.500-10 .4-18-3-23-9.500a24.500 24.500 0 0 0 23.500 18.500Z', WOOD_DARK, 0.4)
        + paw(32, 34, 0.62, '#8A5430') + glint('M13.500 27a19 19 0 0 1 9-10.500'),
    'Glow': glow(),
    'Twinkle': sparkle(32, 32, 27, '#FFF6D0', 3.4),
    'Gate': pickets(6, 58, 12, 56, 13.500) + path('M32 25.500c-5.800-4-8-6.400-8-9.300 0-4.600 5.800-5.600 8-1.500 2.200-4.100 8-3.100 8 1.500 0 2.900-2.200 5.300-8 9.300Z', RED, 2.4),
    # ---------------------------------------------------------------- marks
    'Star': path(STAR, HONEY) + flat('M32 45.600 17.100 53.500l3-16.700 6 3.200ZM46.900 53.500 32 45.600l5.900-5.600 6-3.200Z', HONEY_DARK, 0.45)
        + glint('M20.500 26.700l6.500-1 2.900-5.900'),
    'StarEmpty': path(STAR, '#F4E2C6', 3, '#C9AD8C'),
    'Heart': path(HEART, RED) + flat('M32 52.300C44.500 43.600 54.800 34.400 55 23.500c.4 13-9 21-23 25.500-6.500-2.200-12-5-16-8.500 4 4.300 9.500 8.200 16 11.800Z', RED_DARK, 0.6)
        + glint('M14 23.500c0-4 2.400-6.800 6-7.200', 3.6),
    'HeartEmpty': path(HEART, '#F4E2C6', 3, '#C9AD8C'),
    'Paw': paw(32, 32, 1.12, ORANGE, 2.7) + glint('M24 38.500c1.500-3.200 4-4.800 7-5'),
    'Clock': line('M17 50l-4 6M47 50l4 6') + disc(32, 33, 22, BLUE) + disc(32, 33, 15.500, WHITE, 2.4)
        + line('M32 24.500V33l6.500 4') + disc(32, 33, 2, INK, 0) + path('M13 17a8.500 8.500 0 0 1 9-7.500M51 17a8.500 8.500 0 0 0-9-7.500', 'none')
        + glint('M14.500 28a19 19 0 0 1 4-8'),
    'Medal': path('M20 6h10l4 16-9 5Z', BLUE) + path('M44 6H34l-4 16 9 5Z', RED) + disc(32, 40, 17, HONEY)
        + disc(32, 40, 11.500, BUTTER, 0) + path('M32 32.500l2.500 5 5.500.8-4 3.900 1 5.500-5-2.700-5 2.700 1-5.500-4-3.900 5.500-.8Z', HONEY_DARK, 2)
        + glint('M20 37a12.500 12.500 0 0 1 6-8.200', 2.6),
    'Trophy': line('M17 16H9c0 9 4 14 10 15M47 16h8c0 9-4 14-10 15') + path('M16 9h32v13c0 11-7 18-16 18S16 33 16 22Z', HONEY)
        + path('M28 39h8v8h-8Z', HONEY_DARK) + path('M20 47h24v8.500H20Z', WOOD) + glint('M22 15v8c0 4 1.500 7.500 4 9.500')
        + path('M32 16l2 4 4.400.6-3.200 3.100.8 4.400-4-2.100-4 2.100.8-4.400-3.200-3.100 4.400-.6Z', WHITE, 1.6),
    'Crown': path('M8 20l11 10L32 12l13 18 11-10-5 31H13Z', HONEY) + flat('M12 44h40l-1 6H13Z', HONEY_DARK, 0.55)
        + disc(8, 19, 3.500, RED, 2.4) + disc(32, 11, 3.500, BLUE, 2.4) + disc(56, 19, 3.500, RED, 2.4)
        + disc(32, 38, 3.500, RED, 2.2) + glint('M17 34l2.500 9'),
    # ---------------------------------------------------------------- hats for pets (docs/hats.md): the top of the head is at (32, 50)
    'HatParty': path('M32 9L48.500 50c-8 5-25 5-33 0Z', PINK) + flat('M27.300 21l9.200-.5 3 7.500-15.300 1ZM21.800 35.500l20.500-1.500 3.200 8-27 1.800Z', GRAPE, 0.95) + disc(32, 9, 5.500, HONEY, 2.6) + line('M15.500 50c8 5 25 5 33 0', INK, 3) + glint('M24 42l3.500-10'),
    'HatTop': path('M17 15c0-3 6.500-5.500 15-5.500S47 12 47 15l-2 30H19Z', '#5B4A7A') + flat('M18.500 36h27l-.6 9H19.100Z', RED) + flat('M17.300 17c4 3 25.500 3 29.500 0l-.2 4c-5 2.500-24 2.500-29 0Z', '#3F3359', 0.5)
        + path('M8 46.500c0-4 10-3 24-3s24-1 24 3c0 5.500-11 7.500-24 7.500S8 52 8 46.500Z', '#5B4A7A') + glint('M23 20l1 12'),
    'HatPropeller': path('M12 49c0-17 8-26.500 20-26.500S52 32 52 49c-10 4.500-30 4.500-40 0Z', RED) + flat('M22.500 51c-1-13 2-22.500 9.500-28.500C39.500 28.500 42.500 38 41.500 51Z', HONEY) + flat('M12.500 51v-6c4-9 8-14 13-19-3 7-4 15-3 25Z', BLUE) + line('M32 22.500c-7.500 6-10.500 15.500-9.500 28M32 22.500c7.500 6 10.500 15.500 9.500 28', INK, 2.2)
        + line('M32 22v-7', INK, 3.4) + path('M32 13c-5-5-15-6-18-2 2 5 13 6 18 2ZM32 13c5-5 15-6 18-2-2 5-13 6-18 2Z', FERN, 2.6) + disc(32, 13, 3, HONEY, 2.4) + glint('M17.500 42c1-4.500 2.500-8 4.500-11'),
    'HatStars': line('M13 51C15 36 22 32 32 32s17 4 19 19', INK, 7) + line('M13 51C15 36 22 32 32 32s17 4 19 19', GRAPE, 2.600) + line('M23 33L18.500 19M41 33L45.500 19', INK, 4)
        + group(path(STAR, HONEY, 6.5), -10, 32, 32, 0.46, -14.5, -19) + group(path(STAR, HONEY, 6.5), 10, 32, 32, 0.46, 14.5, -19),
    'HatFlowers': line('M8 50C16 42 48 42 56 50', INK, 8.5) + line('M8 50C16 42 48 42 56 50', FERN, 4) + bloom(17, 43, 4.6, PINK) + bloom(47, 43, 4.6, GRAPE) + bloom(32, 37.500, 6.200, WHITE),
    'HatStraw': path('M20 42c0-13 4-19.500 12-19.500S44 29 44 42Z', BUTTER) + flat('M19.500 34.500h25V42h-25Z', RED) + path('M4 46c0-5 12-6.500 28-6.500S60 41 60 46c0 6-13 8.500-28 8.500S4 52 4 46Z', BUTTER)
        + flat('M6 47.500c6 3 15 4 26 4s20-1 26-4c-1 4.500-13 6.500-26 6.500S7 52 6 47.500Z', HONEY_DARK, 0.45) + line('M12 45c5-1.700 11-2.300 17-2.400M38 42.700c5 .2 9.500.8 14 2.300', HONEY_DARK, 1.8) + glint('M25 30c.8-2 2-3.300 3.700-4'),
    'HatSunflower': group(Art([('raw', '', ''.join(f'<ellipse cx="32" cy="17" rx="5.400" ry="10" transform="rotate({i * 30} 32 32)" fill="#FFCF4A" stroke="#4A2F22" stroke-width="2.600"/>' for i in range(12)), '')]) + disc(32, 32, 10, WOOD_DARK) + Art([('raw', '', '<g fill="#8A5527"><circle cx="28" cy="29" r="1.500"/><circle cx="33" cy="27" r="1.500"/><circle cx="37" cy="31" r="1.500"/><circle cx="29" cy="35" r="1.500"/><circle cx="35" cy="36" r="1.500"/><circle cx="32" cy="31.500" r="1.500"/></g>', '')]), 0, 32, 32, 0.98, 0, 1),
    'HatStrawberry': path('M10 49C8 30 17 19 32 19s24 11 22 30c-11 5.500-33 5.500-44 0Z', RED) + flat('M10.500 50c-.3-4 0-7.500 1-11 5 7 36 7 41 0 1 3.500 1.300 7 1 11-11 5-32 5-43 0Z', RED_DARK, 0.35)
        + Art([('raw', '', '<g fill="#FFF6E4"><ellipse cx="20" cy="36" rx="1.600" ry="2.300"/><ellipse cx="32" cy="39" rx="1.600" ry="2.300"/><ellipse cx="44" cy="36" rx="1.600" ry="2.300"/><ellipse cx="17" cy="45.500" rx="1.600" ry="2.300"/><ellipse cx="26" cy="47.500" rx="1.600" ry="2.300"/><ellipse cx="38" cy="47.500" rx="1.600" ry="2.300"/><ellipse cx="47" cy="45.500" rx="1.600" ry="2.300"/></g>', '')])
        + path('M32 23c-4 6-10 7-15 4 3-1.500 4.500-3.500 5-6.500-3 .5-6-.5-8-3 6-2.500 11-2 15 1 0-4 1-7 3-9 2 2 3 5 3 9 4-3 9-3.500 15-1-2 2.500-5 3.500-8 3 .5 3 2 5 5 6.500-5 3-11 2-15-4Z', FERN, 2.8) + glint('M15 37c.8-3 2-5.500 4-7.500'),
    'HatBeanie': disc(32, 13, 8, WHITE) + path('M13 45c0-16 7-25 19-25s19 9 19 25Z', BLUE) + flat('M25 21c-2 8-2.500 16-2 25h-9c0-14 4-22 11-25ZM39 21c2 8 2.500 16 2 25h9c0-14-4-22-11-25Z', BLUE_DARK, 0.45) + box(9, 41, 46, 12.500, 6, WHITE) + line('M18 43.500v7.500M25 43.500v7.500M32 43.500v7.500M39 43.500v7.500M46 43.500v7.500', GREY, 2.2) + glint('M19 37c.8-4 2-7 4-9.500'),
    'HatSanta': path('M13 45c1-19 12-30 27-28 9 1 13 8 12.500 17-3-1-5-.5-6.500 1.500C48.500 39 50 42 51 45Z', RED) + flat('M33 45c-1-12 3-20 11-26 6 3 9 8 8.500 15-3-1-5-.5-6.500 1.500C48.500 39 50 42 51 45Z', RED_DARK, 0.4) + disc(52.500, 36.500, 6.200, WHITE) + box(8, 41, 47, 12.500, 6.200, WHITE) + glint('M20 36c1.500-5 4-8.500 7.500-11'),
    'HatAntlers': line('M13 51C15 39 22 36 32 36s17 3 19 15', INK, 7) + line('M13 51C15 39 22 36 32 36s17 3 19 15', RED, 2.6) + line('M23 36C22 25 17 20 11 13M19.500 24l-10 1M21.500 29L13 34.500M17 19l1-8.500M41 36c1-11 6-16 12-23M44.500 24l10 1M42.500 29L51 34.500M47 19l-1-8.500', INK, 7.500)
        + line('M23 36C22 25 17 20 11 13M19.500 24l-10 1M21.500 29L13 34.500M17 19l1-8.500M41 36c1-11 6-16 12-23M44.500 24l10 1M42.500 29L51 34.500M47 19l-1-8.500', WOOD, 3.2),
    'HatBeret': path('M6 41c-2-12 10-20.500 27-20.500S60 30 57 40c-2 6.500-12 9-25 9S7.500 48 6 41Z', GRAPE) + flat('M6 41c1.500 7 13 8 26 8s23-2.500 25-9c.5-1.500.6-3 .3-4.500-4 6-13 8-25.300 8S9 41 6 35.500c-.3 1.800-.3 3.700 0 5.500Z', GRAPE_DARK, 0.5) + line('M32 20.500c0-3 1-5 3-6.500', INK, 4) + box(17, 45, 30, 7, 3.500, GRAPE_DARK) + glint('M14 34c2-4 5.500-6.500 10-8'),
    'HatWizard': path('M33 4c-4 10-9 24-16 39h31C44 31 43 23 46 17c-4-1-9-5-13-13Z', '#5D6FD1') + flat('M33 4c-1 14 3 27 4 39h11C44 31 43 23 46 17c-4-1-9-5-13-13Z', '#3F4FA8', 0.5) + path('M5 47c0-5 12-6 27-6s27 1 27 6c0 5.500-13 7.500-27 7.500S5 52.500 5 47Z', '#5D6FD1')
        + flat('M17.500 37.500c9 3 20 3 29 0l1.200 4.500c-9 2.500-22 2.500-31.500 0Z', HONEY) + sparkle(30, 25, 5.500, HONEY, 1.8) + sparkle(38.500, 33, 3.500, BUTTER, 1.5) + glint('M24 33l3-8'),
    'HatHalo': oval(32, 30, 20, 7.500, 'none', 9.5) + oval(32, 30, 20, 7.500, 'none', 4.6).__class__([('raw', '', '<ellipse cx="32" cy="30" rx="20" ry="7.500" fill="none" stroke="#FFCF4A" stroke-width="4.600"/><path d="M15 28c3-3 9-4.500 15-4.700" fill="none" stroke="#FFF6D8" stroke-width="2" stroke-linecap="round"/>', '')]) + sparkle(54, 17, 5, WHITE, 1.8) + sparkle(11, 16, 3.800, WHITE, 1.6),
    'HatUnicorn': path('M32 4L41 47c-5 3-13 3-18 0Z', WHITE) + flat('M28.500 21l8 3.500-.8 4-9-3.500ZM26.300 32l11.700 5-.6 4L25.200 36Z', PINK, 0.95) + flat('M30 12.500l4.500 2-.5 3.500-5.200-2Z', HONEY, 0.95) + bloom(19, 46, 3.800, GRAPE) + bloom(45, 46, 3.800, BLUE) + bloom(32, 47.500, 4.800, PINK) + sparkle(50, 17, 5, WHITE, 1.8),
    'HatTiara': path('M8 50C12 46 20 44.500 32 44.500S52 46 56 50c-1-8-3-14-5-20l-8.500 8L32 17l-10.500 21L13 30c-2 6-4 12-5 20Z', GREY_LIGHT) + flat('M8 50c4-4 12-5.500 24-5.500S52 46 56 50l-1-5.500c-6-3-14-4-23-4s-17 1-23 4Z', GREY, 0.6) + path('M32 26.500l4.500 6-4.500 6-4.500-6Z', BLUE, 2.2) + disc(13, 29, 3, PINK, 2.2) + disc(51, 29, 3, PINK, 2.2) + disc(32, 16, 3.400, PINK, 2.2) + glint('M17.500 42l1-3.500', 2.2),
    'Arrow': path('M32 6.500 55 30.500H42.500V57H21.500V30.500H9Z', HONEY) + flat('M42.500 30.500V57H34V6.500L55 30.500Z', HONEY_DARK, 0.45) + glint('M20 25.500l9-9.500'),
    'Lock': path('M20 30v-8.500a12 12 0 0 1 24 0V30', 'none', 6.500) + path('M20 30v-8.500a12 12 0 0 1 24 0V30', 'none', 2.4, GREY_LIGHT)
        + box(12, 28, 40, 28, 7, HONEY) + flat('M13.500 46h37v3a5.500 5.500 0 0 1-5.500 5.500H19a5.500 5.500 0 0 1-5.500-5.500Z', HONEY_DARK, 0.5)
        + disc(32, 39, 3.800, INK, 0) + line('M32 40v7.500', INK, 3.6) + glint('M17.500 41v-4.500a3.500 3.500 0 0 1 3.500-3.500'),
    'Calendar': box(9, 13, 46, 43, 6, WHITE) + path('M9 26v-7a6 6 0 0 1 6-6h34a6 6 0 0 1 6 6v7Z', RED) + line('M20 8v10M44 8v10', INK, 4)
        + path('M32 31l2.500 5.200 5.600.8-4 4 1 5.700-5.100-2.700-5.100 2.700 1-5.700-4-4 5.600-.8Z', HONEY, 2.2),
    # ---------------------------------------------------------------- baby care
    'Bottle': group(path('M25 17h14l1 7H24Z', BUTTER) + path('M28.500 17c-1-6 .5-10.500 3.500-10.500s4.500 4.500 3.500 10.500Z', PINK)
        + path('M20 30c0-4 2-6 5-6h14c3 0 5 2 5 6v22a5.500 5.500 0 0 1-5.500 5.500h-13A5.500 5.500 0 0 1 20 52Z', SKY)
        + flat('M21.500 37c3.500-2.500 7 1.500 10.500 0s7-2 10.500 0v15a4 4 0 0 1-4 4h-13a4 4 0 0 1-4-4Z', WHITE)
        + line('M37 33.500h5M37 40.500h5M37 47.500h5', BLUE_DARK, 2.4) + glint('M25.500 31v8', 3, 0.95), 14),
    'Pacifier': disc(32, 41.500, 13.500, 'none') + line('M32 28a13.500 13.500 0 0 1 0 27 13.500 13.500 0 0 1 0-27', INK, 8.500)
        + line('M32 28a13.500 13.500 0 0 1 0 27 13.500 13.500 0 0 1 0-27', HONEY, 3.4)
        + path('M26 21c-2.500-9 1-14.500 6-14.500S40.500 12 38 21Z', PEACH)
        + path('M9 26c0-6 6-8 11-7 4 .8 8 2.500 12 2.500s8-1.700 12-2.500c5-1 11 1 11 7s-6 9.500-11 8.500c-4-.8-8-2-12-2s-8 1.200-12 2c-5 1-11-2.500-11-8.500Z', RED)
        + glint('M14 25.500c.8-2 2.500-2.800 5-2.500') + disc(32, 27, 4, PINK_LIGHT, 2.4),
    'Moon': path('M39 8C27 9 18 19.500 18 32s9 23 21 24c3 .2 6-.3 8.500-1.200C38 52 31.500 43 31.500 32S38 12 47.500 9.200C45 8.300 42 7.800 39 8Z', HONEY)
        + flat('M39 54.500c-9-1.500-16.500-8-18.500-17 3.500 7 10 12 18 14l5 3Z', HONEY_DARK, 0.5) + sparkle(48, 25, 7, BUTTER, 2.2)
        + sparkle(54, 41, 4.500, BUTTER, 2) + glint('M23 27c1-5 4-9.500 8-12'),
    'Tub': disc(20, 22, 6, SKY, 2.6) + disc(31, 16, 8, WHITE, 2.6) + disc(42.500, 22.500, 6.500, SKY, 2.6) + disc(25, 26, 4, WHITE, 0)
        + path('M6 30h52c0 0 0 5-1.500 9-2.500 7.500-8 13-16 13h-17c-8 0-13.500-5.500-16-13C6 35 6 30 6 30Z', BLUE)
        + flat('M9 40h46c-2.500 6-7.500 10.500-14.500 10.500h-17C16.500 50.500 11.500 46 9 40Z', BLUE_DARK, 0.45)
        + line('M18 52l-3 5M46 52l3 5', INK, 4) + line('M6 30h52', INK, 4.500) + glint('M12.500 35c.8 2.800 2 5 3.500 6.800'),
    'Rattle': group(line('M32 34v24', INK, 9) + line('M32 34v23.500', WOOD, 4) + disc(32, 22, 16, RED)
        + path('M16.500 18.500h31M16.500 26.500h31', 'none', 2.6) + flat('M17 19.800h30.300a16 16 0 0 1 0 5.400H17a16 16 0 0 1 0-5.400Z', WHITE)
        + disc(32, 22.500, 3.200, HONEY, 2.2) + glint('M22.500 13.500a12 12 0 0 1 5-3') + disc(32, 57, 4.500, HONEY, 2.6), 38),
    'Teddy': disc(16, 16, 8.500, WOOD) + disc(16, 16, 3.600, PEACH, 0) + disc(48, 16, 8.500, WOOD) + disc(48, 16, 3.600, PEACH, 0)
        + path('M32 11c14 0 23.500 9.500 23.500 22S46 56 32 56 8.500 45.500 8.500 33 18 11 32 11Z', WOOD)
        + oval(32, 41, 11.500, 9, CREAM, 0) + path('M28 36.500h8c0 3-2 4.500-4 4.500s-4-1.500-4-4.500Z', INK, 1.5) + line('M32 41v3M27.500 46c2.500 2 6.500 2 9 0', INK, 2.6)
        + eyes(32, 30, 10, 2.700) + cheeks(32, 38, 17, 3.200) + glint('M17.500 24c1.800-3.500 5-6 9-7'),
    'Onesie': path('M20 10l-14 9 6.500 12 5.500-3v16c0 2 1 3 3 3h3.500c1 5 3.500 7.500 7.500 7.500s6.500-2.500 7.500-7.500H43c2 0 3-1 3-3V28l5.500 3L58 19l-14-9c-2 5-6.500 7.500-12 7.500S22 15 20 10Z', FERN)
        + flat('M18 38h28v6c0 1-.7 1.700-1.700 1.700H19.700c-1 0-1.700-.7-1.700-1.700Z', FERN_DARK, 0.45) + disc(28, 50, 1.500, WHITE, 0) + disc(36, 50, 1.500, WHITE, 0)
        + path('M32 34.500c-4-2.700-5.500-4.500-5.500-6.700 0-3.500 4-4 5.500-1 1.500-3 5.500-2.500 5.500 1 0 2.200-1.500 4-5.500 6.700Z', WHITE, 2) + glint('M12 21l5-3.500'),
    # White clothes the game tints: an outfit's main colour on the body and its trim on top, and a pet's collar.
    'OnesieBody': path('M20 10l-14 9 6.500 12 5.500-3v16c0 2 1 3 3 3h3.500c1 5 3.500 7.500 7.500 7.500s6.500-2.500 7.500-7.500H43c2 0 3-1 3-3V28l5.500 3L58 19l-14-9c-2 5-6.500 7.500-12 7.500S22 15 20 10Z', WHITE)
        + flat('M18 38h28v6c0 1-.7 1.700-1.700 1.700H19.700c-1 0-1.700-.7-1.700-1.700Z', INK, 0.12),
    'OnesieTrim': flat('M20 10c2 5 6.500 7.500 12 7.500S42 15 44 10l4 2.500c-2.500 6.500-8.500 10-16 10s-13.500-3.500-16-10Z', WHITE) + flat('M7.500 21.500l5 8.200 3.800-2-5.200-8.600ZM56.500 21.500l-5 8.200-3.800-2 5.200-8.600Z', WHITE)
        + flat('M27 41.500c0-2.800 3.500-3.200 5-.8 1.500-2.400 5-2 5 .8 0 1.900-1.600 3.300-5 5.500-3.400-2.200-5-3.600-5-5.500Z', WHITE),
    'CollarBand': line('M8 25a24 13.500 0 1 0 48 0a24 13.500 0 1 0-48 0Z', INK, 13) + line('M8 25a24 13.500 0 1 0 48 0a24 13.500 0 1 0-48 0Z', WHITE, 7),
    'CollarTag': disc(32, 39, 3, GREY_LIGHT, 2.4) + disc(32, 50, 10, HONEY) + paw(32, 50.500, 0.26, INK) + glint('M25.500 48a7 7 0 0 1 3-4', 2.2),
    # A pet's clothes: its collar, with a paw on the tag.
    'Collar': line('M8 25a24 13.500 0 1 0 48 0a24 13.500 0 1 0-48 0Z', INK, 13) + line('M8 25a24 13.500 0 1 0 48 0a24 13.500 0 1 0-48 0Z', RED, 7)
        + line('M13 32c5 4 12 6 19 6s14-2 19-6', RED_DARK, 2.6) + glint('M11 20c2-2.500 5-4.500 9-5.700', 2.4)
        + disc(32, 39, 3, GREY_LIGHT, 2.4) + disc(32, 50, 10, HONEY) + paw(32, 50.500, 0.26, INK) + glint('M25.500 48a7 7 0 0 1 3-4', 2.2),
    'Diaper': path('M8 17h48v9c0 5-3 6.500-7 8-5 2-7.500 6-8.500 14.500h-17C22.500 40 20 36 15 34c-4-1.500-7-3-7-8Z', WHITE)
        + flat('M23.500 48.500h17c.8-5.500 2.200-9.200 4.500-11.700-4 6-22 6-26 0 2.300 2.500 3.700 6.200 4.500 11.700Z', SKY)
        + path('M8 17h13v8H8Z', BLUE, 2.6) + path('M43 17h13v8H43Z', BLUE, 2.6) + disc(32, 30, 3, HONEY, 2) + line('M27 22h10', '#C9AD8C', 2.4),
    'Milk': group(path('M22 6h20v8H22Z', RED) + path('M22 14h20l5 10v30a4 4 0 0 1-4 4H21a4 4 0 0 1-4-4V24Z', WHITE) + flat('M18.500 34h27v12h-27Z', BLUE)
        + line('M17 34h30M17 46h30', INK, 2.4) + oval(32, 40, 4, 3, WHITE, 0) + glint('M22.500 24v6', 3), 0, 32, 32, 0.95),
    'Banana': path('M17 9l6-2 2.500 5c2 11 9 20 21 23.500 5 1.500 8 1 10 3.500 1 1.500 0 4-2 5.500-9 6.500-24 5-32.500-4.500C14 31.500 13.500 22 18.500 13Z', HONEY)
        + flat('M21.500 18c-1.500 7 1 14.500 7 20.500 7 7 18.500 9 27 5-9 7-24 5.500-32.500-4C16 31.500 15 23 18.800 15Z', HONEY_DARK, 0.35) + path('M17 9l6-2 2.500 5-7 1Z', WOOD_DARK, 2.6)
        + glint('M27 23c3 6 8 10.500 14 13'),
    'Porridge': line('M22 12c-3 3 3 5 0 8.500M32 9c-3 3.500 3 6 0 10M42 12c-3 3 3 5 0 8.500', '#C9AD8C', 3)
        + bowl(ORANGE, ORANGE_DARK, oval(32, 35, 24, 8.500, CREAM) + disc(24, 34, 2.600, RED, 1.8) + disc(33, 32, 2.600, BLUE_DARK, 1.8) + disc(41, 35, 2.600, RED, 1.8)),
    'Blocks': box(6, 32, 25, 25, 4, BLUE) + box(33, 32, 25, 25, 4, FERN) + box(19.500, 7, 25, 25, 4, HONEY)
        + path('M32 13l2 4.200 4.600.6-3.300 3.200.8 4.600L32 23.400l-4.100 2.200.8-4.600-3.300-3.200 4.600-.6Z', WHITE, 1.8)
        + disc(18.500, 44.500, 5.500, WHITE, 2) + path('M45.500 50c-4.500-3-6-5-6-7.200 0-3.600 4.500-4.200 6-1.200 1.500-3 6-2.400 6 1.200 0 2.200-1.500 4.200-6 7.200Z', WHITE, 2),
    'Book': path('M32 16C26 10.500 17 9.500 7 11v38c10-1.500 19-.5 25 5 6-5.500 15-6.500 25-5V11c-10-1.500-19-.5-25 5Z', WHITE)
        + path('M32 16v38', 'none') + path('M7 11C5 11.500 4 13 4 15v36c0 2 1.500 3 3.500 2.700C17 52.500 27 53 32 57c5-4 15-4.500 24.500-3.300 2 .3 3.500-.7 3.500-2.700V15c0-2-1-3.500-3-4v38c-10-1.500-19-.5-25 5-6-5.500-15-6.500-25-5Z', RED, 2.6)
        + line('M14 20c4 0 8 .8 11 2.500M14 28c4 0 8 .8 11 2.500', '#C9AD8C', 2.6) + path('M45 36.500c-5-3.400-7-5.600-7-8.200 0-4.200 5.200-5 7-1.400 1.800-3.600 7-2.800 7 1.400 0 2.600-2 4.800-7 8.200Z', PINK, 2.2),
    'Clipboard': box(11, 11, 42, 47, 6, WOOD) + box(16.500, 17, 31, 36, 2.500, WHITE, 2.4) + path('M23 8h18v9H23Z', GREY, 2.8)
        + line('M22 28.500l2.500 2.500 4-4.500M22 38l2.500 2.500 4-4.500', FERN_DARK, 3) + line('M33.500 29.500h9M33.500 39h9', '#C9AD8C', 3) + line('M23 47h18', '#EBD5B8', 3),
    'Journal': box(11, 7, 42, 50, 6, GRAPE) + path('M11 13a6 6 0 0 1 6-6h3v50h-3a6 6 0 0 1-6-6Z', GRAPE_DARK) + box(26, 15, 21, 22, 2.500, WHITE, 2.4)
        + flat('M27.500 35.500l6.500-8 4 4.500 3-3 4.500 6.500Z', FERN) + disc(40.500, 22, 2.800, HONEY, 0) + line('M28 45h16', WHITE, 3) + line('M8 18h7M8 32h7M8 46h7', INK, 3),
    'Sprout': path('M14 38h36l-4 17a3 3 0 0 1-3 2.300H21A3 3 0 0 1 18 55Z', ORANGE) + path('M11 33h42v7.500H11Z', ORANGE_DARK)
        + line('M32 33V20', INK, 6.500) + line('M32 33V20', FERN_DARK, 2.4) + path('M32 22c-1-9-8-13-19-12 .5 9 7.500 14.500 19 12Z', FERN)
        + path('M32 19c.500-8.500 7-13 18.500-13-.2 9-7 14.500-18.500 13Z', FERN) + glint('M19 14.500c3 .3 5.500 1.500 7.500 3.300', 2.4) + glint('M38.500 14c1.800-2 4-3.200 6.500-3.800', 2.4),
    'SkillSit': disc(32, 17, 11, PEACH) + line('M32 6c-2-3 1.500-5 3.500-3') + eyes(32, 17, 4.500, 1.800) + line('M29.500 21c1.500 1.200 3.500 1.200 5 0', INK, 2.2)
        + path('M20 47c-1-11 4-18 12-18s13 7 12 18c5-1 11 0 11 5s-6 5.500-12 5.500H21C15 57.500 9 57 9 52s6-6 11-5Z', FERN) + line('M20 47c2 1.500 4 3 5 5M44 47c-2 1.500-4 3-5 5', INK, 2.600),
    'SkillCrawl': path('M22 32c8-6 22-6 29 3 4 5 4 11 3 16.500-1 3.500-6.500 3.500-7 0l-1-5.500H29l-1 5.500c-.5 3.500-7 3.500-7 0L20 40Z', BLUE)
        + disc(17, 27, 12, PEACH) + line('M15 15.500c-2-3 1.500-5 3.500-3') + eyes(15, 27, 4.500, 1.800) + line('M12.500 31.500c1.500 1.200 3.500 1.200 5 0', INK, 2.2),
    'SkillWalk': disc(32, 16, 10.500, PEACH) + line('M32 5.500c-2-3 1.500-5 3.500-3') + eyes(32, 16, 4.200, 1.800) + line('M29.500 20c1.500 1.200 3.500 1.200 5 0', INK, 2.2)
        + line('M24 34l-9-3M40 34l10-5', INK, 8.500) + line('M24 34l-9-3M40 34l10-5', PEACH, 3.4)
        + path('M23 30c2-2.500 5.500-3.500 9-3.500s7 1 9 3.500l3 17-7 11.500a4 4 0 0 1-7-3l1.500-6-6 8.500c-2.500 3-8 0-6-4L22 46Z', ORANGE),
    # ---------------------------------------------------------------- things to do
    'Camera': path('M20 17l4-7h16l4 7Z', GREY) + box(6, 16, 52, 38, 8, BLUE) + flat('M7.500 41h49v5a6.500 6.500 0 0 1-6.500 6.500H14A6.500 6.500 0 0 1 7.500 46Z', BLUE_DARK, 0.45)
        + disc(32, 35, 13.500, WHITE) + disc(32, 35, 8, INK, 0) + disc(29, 32, 2.600, WHITE, 0) + disc(49, 24, 2.800, RED, 2) + glint('M12 27v-1.500a4 4 0 0 1 4-4h2'),
    'Arcade': path('M18 20h28c9 0 13 11 13 21 0 9-9 11-13.500 4L43 41H21l-2.500 4C14 52 5 50 5 41c0-10 4-21 13-21Z', GRAPE)
        + flat('M6.500 40c.5 3.500 2 5.500 4.500 5.500 5 0 5-9 12-9h18c7 0 7 9 12 9 2.500 0 4-2 4.500-5.500 0 8-8 9.500-12 3.500L43 39H21l-2.500 4.500C14.500 49.500 6.500 48 6.500 40Z', GRAPE_DARK, 0.6)
        + line('M18.500 26.500v9M14 31h9', INK, 4) + disc(43, 28.500, 3, HONEY, 2.2) + disc(49, 33.500, 3, RED, 2.2) + line('M32 20c0-5 4-4 4-9', INK, 3) + glint('M12 29c1-3.500 3-5.500 5.500-6', 2.6),
    'Hammer': group(line('M32 26v32', INK, 11) + line('M32 27v30.500', WOOD, 5.500) + path('M14 11h29c5 0 8 3.500 8 9l-8 3v5H14a3 3 0 0 1-3-3V14a3 3 0 0 1 3-3Z', GREY)
        + flat('M12.500 20H43v6.500H14a1.500 1.500 0 0 1-1.500-1.500Z', INK, 0.16) + glint('M17 16h12'), 32),
    'Sunrise': line('M32 7v6M12 15l4 4.500M52 15l-4 4.500M4 33h6M54 33h6', HONEY_DARK, 4) + path('M14 43a18 18 0 0 1 36 0Z', HONEY)
        + path('M5 43h54v7a6 6 0 0 1-6 6H11a6 6 0 0 1-6-6Z', BLUE) + line('M13 50h10M31 50h14', WHITE, 3) + glint('M20 37a12.500 12.500 0 0 1 8-7'),
    'Roller': box(8, 9, 40, 17, 6, RED) + flat('M9.500 19h37v2a4.500 4.500 0 0 1-4.500 4.500H14A4.500 4.500 0 0 1 9.500 21Z', RED_DARK, 0.6) + line('M48 17h7v14H33v8', INK, 4)
        + path('M28.500 38h9l1.500 18a3 3 0 0 1-3 3h-6a3 3 0 0 1-3-3Z', HONEY) + glint('M14 15h13'),
    'Bag': path('M12 21h40l4 32a4.500 4.500 0 0 1-4.500 5h-39A4.500 4.500 0 0 1 8 53Z', RED) + flat('M9.700 47h44.600l.7 5.800a3 3 0 0 1-3 3.500H12a3 3 0 0 1-3-3.500Z', RED_DARK, 0.6)
        + line('M22 28v-9a10 10 0 0 1 20 0v9', INK, 3.500) + path('M32 48.500c-6.500-4.500-9-7.300-9-10.700 0-5.500 6.700-6.500 9-1.800 2.300-4.700 9-3.700 9 1.800 0 3.400-2.500 6.200-9 10.700Z', WHITE, 2.4) + glint('M15.500 26.500l-1.500 12'),
    'WishCapsule': path('M10 34h44a22 22 0 0 1-44 0Z', RED) + flat('M12.500 41h39A22 22 0 0 1 32 54.500 22 22 0 0 1 12.500 41Z', RED_DARK, 0.55)
        + path('M10 34a22 22 0 0 1 44 0Z', '#FFF7E6') + path('M32 16.500l3 6.200 6.800.9-5 4.800 1.200 6.700-6-3.300-6 3.300 1.200-6.700-5-4.800 6.800-.9Z', HONEY, 2.4)
        + line('M10 34h44', INK, 4) + box(26.500, 30.500, 11, 7.500, 2.500, WHITE, 2.4) + sparkle(54, 13, 6.500, HONEY, 2) + sparkle(9, 15, 5, HONEY, 2) + glint('M15 30a17.500 17.500 0 0 1 5.500-9'),
    'Map': path('M6 14l17-6 18 6 17-6v42l-17 6-18-6-17 6Z', MINT) + path('M23 8v42M41 14v42', 'none', 2.4) + line('M12 43c5-4 6-11 12-11s6 6 12 4 6-9 13-12', ORANGE_DARK, 3.4)
        + path('M49 27c-5-5.500-7-8.500-7-11.500a7 7 0 0 1 14 0c0 3-2 6-7 11.500Z', RED, 2.6) + disc(49, 15.500, 2.300, WHITE, 0),
    'Album': box(8, 8, 46, 48, 6, FERN) + path('M8 14a6 6 0 0 1 6-6h4v48h-4a6 6 0 0 1-6-6Z', FERN_DARK) + path('M36 16.500l4.400 9 9.900 1.300-7.200 6.900 1.800 9.800L36 38.800l-8.900 4.700 1.800-9.800-7.200-6.900 9.900-1.300Z', HONEY, 2.6)
        + line('M26 50h20', WHITE, 3),
    'Gear': path('M27.500 6h9l1.500 6.500 5 2 5.700-3.500 6.300 6.300-3.500 5.700 2 5 6.500 1.500v9L53.500 40l-2 5 3.500 5.700-6.300 6.300-5.700-3.500-5 2L36.500 62h-9L26 55.500l-5-2-5.700 3.500L9 50.700l3.500-5.700-2-5L4 38.500v-9L10.500 28l2-5L9 17.300 15.300 11l5.700 3.500 5-2Z', GREY)
        + disc(32, 34, 9, WHITE) + glint('M17.500 24a18 18 0 0 1 6-5.500'),
    'Speaker': path('M8 24h11l15-13v42L19 40H8Z', BLUE) + flat('M9.500 33h10l13 10.500v6L19.800 38.500H9.500Z', BLUE_DARK, 0.5) + line('M42 24c4 5 4 11 0 16M49 17c8 9.500 8 20.500 0 30', INK, 3.500) + glint('M13 28.500h6l6-5'),
    'Music': line('M24 46V14l28-6v32', INK, 4) + path('M24 14l28-6v9l-28 6Z', GRAPE) + oval(17.500, 47, 8.500, 7, GRAPE, 3, -15) + oval(45.500, 41, 8.500, 7, GRAPE, 3, -15) + glint('M13 45c1-1.500 2.500-2.500 4.500-2.700', 2.4),
    'Bell': path('M32 9c10 0 16 7 16 17v10c0 4 3 6 6 9.500v3H10v-3c3-3.500 6-5.500 6-9.500V26C16 16 22 9 32 9Z', HONEY)
        + flat('M11.500 42h41l2 5H9.700Z', HONEY_DARK, 0.5) + path('M25.500 48.500h13a6.500 6.500 0 0 1-13 0Z', WOOD) + line('M32 9V5', INK, 4.500) + glint('M22 30v-4c0-5 2-8.500 5.500-10'),
    'Present': box(9, 27, 46, 30, 4, RED) + flat('M10.500 46h43v7a2.500 2.500 0 0 1-2.500 2.500H13a2.500 2.500 0 0 1-2.500-2.500Z', RED_DARK, 0.6) + box(5, 19, 54, 12, 4, PINK) + path('M27 19h10v38H27Z', HONEY, 2.6)
        + path('M32 19c-7 0-15-1.500-15-8 0-6 9-5.500 15 8 6-13.500 15-14 15-8 0 6.500-8 8-15 8Z', HONEY) + glint('M10 25h10'),
    'Wand': group(line('M32 26v33', INK, 7.500) + line('M32 27v31.500', WOOD, 3) + path('M32 28C22 24 17 16 20 6c6 0 9 3 12 7 3-4 6-7 12-7 3 10-2 18-12 22Z', BLUE)
        + path('M32 28c-3-7-3-13 0-22 3 9 3 15 0 22Z', RED, 2.6) + disc(32, 28.500, 4, HONEY, 2.4), 35),
    'Scissors': disc(17, 48, 8, 'none') + disc(47, 48, 8, 'none') + line('M17 40a8 8 0 1 0 .1 0M47 40a8 8 0 1 0 .1 0', INK, 7.500) + line('M17 40a8 8 0 1 0 .1 0M47 40a8 8 0 1 0 .1 0', RED, 3)
        + path('M20 42 41 6c4 3 4.500 7 2.500 11L26 44.500Z', GREY_LIGHT) + path('M44 42 23 6c-4 3-4.500 7-2.500 11L38 44.500Z', GREY) + disc(32, 28, 2.500, INK, 0),
    'Robot': line('M32 14V7', INK, 3.500) + disc(32, 6.500, 3.500, RED, 2.4) + box(11, 14, 42, 31, 10, SKY) + box(17.500, 21, 29, 15, 7, INK, 0) + disc(26, 28.500, 3, FERN, 0) + disc(38, 28.500, 3, FERN, 0)
        + path('M18 45h28v7a5 5 0 0 1-5 5H23a5 5 0 0 1-5-5Z', BLUE) + line('M7 27v8M57 27v8', INK, 4.500) + line('M27 40h10', INK, 2.6) + glint('M17 19.500h6'),
    'Talk': path('M14 9h36a8 8 0 0 1 8 8v19a8 8 0 0 1-8 8H31L18 56V44h-4a8 8 0 0 1-8-8V17a8 8 0 0 1 8-8Z', WHITE)
        + path('M32 37c-7.500-5-10.500-8.300-10.500-12.200 0-6.300 7.800-7.500 10.500-2 2.700-5.500 10.500-4.300 10.500 2C42.500 28.700 39.500 32 32 37Z', RED, 2.6) + glint('M25.500 24c.2-1.800 1.200-2.800 2.800-2.800', 2.2),
    'House': path('M11 28v26a3 3 0 0 0 3 3h36a3 3 0 0 0 3-3V28L32 11Z', CREAM) + path('M6 32 32 8l26 24', 'none', 9.500) + path('M6 32 32 8l26 24', 'none', 4, RED)
        + path('M26 57V43a6 6 0 0 1 12 0v14Z', WOOD) + disc(35, 49, 1.300, INK, 0) + path('M32 34.500c-3.300-2.300-4.700-3.700-4.700-5.500 0-2.800 3.500-3.300 4.700-.9 1.200-2.400 4.700-1.900 4.700.9 0 1.800-1.400 3.200-4.700 5.500Z', RED, 1.8),
    # The four things upgrades improve.
    'Basket': path('M32 23c-6 0-12-1-12-6.500 0-5 7-4.500 12 6.500 5-11 12-11.500 12-6.500 0 5.500-6 6.500-12 6.500Z', HONEY) + box(15, 22, 34, 18, 3, RED) + path('M28.500 22h7v18h-7Z', HONEY, 2.4)
        + path('M7 33h50l-5 20a5 5 0 0 1-5 4H17a5 5 0 0 1-5-4Z', WOOD) + line('M20 35l3 20M32 35v20M44 35l-3 20M10 44h44', WOOD_DARK, 2.4) + path('M7 33h50l-5 20a5 5 0 0 1-5 4H17a5 5 0 0 1-5-4Z', 'none') + glint('M13.500 38l1 4'),
    'ToyBox': disc(23, 18, 10, RED) + path('M23 8c3 6 3 14 0 20', 'none', 2.2) + path('M44 8l3 6.200 6.800.9-5 4.800 1.200 6.700-6-3.300-6 3.300 1.200-6.700-5-4.800 6.800-.9Z', HONEY, 2.6) + box(7, 26, 50, 31, 5, BLUE)
        + flat('M8.500 45h47v7a3.500 3.500 0 0 1-3.500 3.500H12A3.500 3.500 0 0 1 8.500 52Z', BLUE_DARK, 0.5) + path('M32 51c-6-4-8.300-6.700-8.300-9.700 0-5 6.200-6 8.300-1.700 2.100-4.300 8.300-3.300 8.300 1.700 0 3-2.300 5.700-8.300 9.700Z', WHITE, 2.2) + glint('M13 33h9'),
    'StarJar': path('M17 17h30v5c5 3 7 7 7 13v15a7 7 0 0 1-7 7H17a7 7 0 0 1-7-7V35c0-6 2-10 7-13Z', SKY) + box(15, 7, 34, 11, 4, GRAPE) + path('M24 34l2.600 5.300 5.800.8-4.200 4.100 1 5.800-5.200-2.700-5.200 2.700 1-5.800-4.200-4.100 5.800-.8Z', HONEY, 2.4)
        + path('M41 26l2.400 4.900 5.400.8-3.900 3.800.9 5.300-4.800-2.500-4.800 2.500.9-5.300-3.900-3.800 5.400-.8Z', HONEY, 2.4) + path('M42 43l1.800 3.600 4 .6-2.900 2.800.7 4-3.600-1.900-3.600 1.900.7-4-2.900-2.800 4-.6Z', WHITE, 2) + glint('M15 34c.5-3 2-5 4-6'),
    'HeartJar': path('M17 17h30v5c5 3 7 7 7 13v15a7 7 0 0 1-7 7H17a7 7 0 0 1-7-7V35c0-6 2-10 7-13Z', SKY) + box(15, 7, 34, 11, 4, HONEY)
        + path('M23 39.58c-4.96 -3.41 -6.82 -5.58 -6.82 -8.06 0 -4.03 4.96 -4.96 6.82 -1.36 1.86 -3.6 6.82 -2.67 6.82 1.36 0 2.48 -1.86 4.65 -6.82 8.06Z', PINK, 2.2) + path('M41.5 40.58c-4.96 -3.41 -6.82 -5.58 -6.82 -8.06 0 -4.03 4.96 -4.96 6.82 -1.36 1.86 -3.6 6.82 -2.67 6.82 1.36 0 2.48 -1.86 4.65 -6.82 8.06Z', PINK, 2.2)
        + path('M32 53.2c-6.4 -4.4 -8.8 -7.2 -8.8 -10.4 0 -5.2 6.4 -6.4 8.8 -1.76 2.4 -4.64 8.8 -3.44 8.8 1.76 0 3.2 -2.4 6 -8.8 10.4Z', RED, 2.6) + glint('M15 34c.5-3 2-5 4-6'),
    'Cushion': path('M10 14c7 3 37 3 44 0 3-1 5 1 4 4-3 9-3 19 0 28 1 3-1 5-4 4-7-3-37-3-44 0-3 1-5-1-4-4 3-9 3-19 0-28-1-3 1-5 4-4Z', PINK) + path('M32 44c-8-5.500-11-9-11-13 0-6.500 8-8 11-2.200 3-5.800 11-4.300 11 2.200 0 4-3 7.500-11 13Z', RED, 2.8)
        + glint('M14 20c-.3 3-.3 5 0 8'),
    'Suitcase': line('M23 18v-6a4 4 0 0 1 4-4h10a4 4 0 0 1 4 4v6', INK, 4) + box(7, 18, 50, 38, 7, ORANGE) + flat('M8.500 43h47v6a5.500 5.500 0 0 1-5.500 5.500H14A5.500 5.500 0 0 1 8.500 49Z', ORANGE_DARK, 0.55)
        + path('M17 18h6v38h-6ZM41 18h6v38h-6Z', WOOD, 2.4) + path('M32 42.500c-4.500-3-6-5-6-7.200 0-3.700 4.500-4.300 6-1.200 1.500-3.100 6-2.500 6 1.200 0 2.200-1.500 4.200-6 7.200Z', WHITE, 2),
    # ---------------------------------------------------------------- health
    'DoctorKit': line('M24 18v-5a4 4 0 0 1 4-4h8a4 4 0 0 1 4 4v5', INK, 4) + box(6, 18, 52, 38, 8, WHITE) + flat('M7.500 44h49v4a6.500 6.500 0 0 1-6.500 6.500H14A6.500 6.500 0 0 1 7.500 48Z', SKY)
        + line('M6 27h52', INK, 2.4) + path('M32 50c-9-6-12.500-10-12.500-14.500 0-7.500 9.300-9 12.500-2.400 3.200-6.600 12.500-5.100 12.500 2.400C44.500 40 41 44 32 50Z', RED, 2.6) + glint('M24.500 35.500c.2-2.200 1.400-3.400 3.400-3.400', 2.4),
    'Medicine': path('M22 17h20v7l4 5v24a5 5 0 0 1-5 5H23a5 5 0 0 1-5-5V29l4-5Z', GRAPE) + box(19.500, 7, 25, 10.500, 3.500, WHITE) + path('M18 34h28v14H18Z', WHITE, 2.4)
        + path('M32 45.500c-4-2.700-5.500-4.500-5.500-6.400 0-3.300 4-3.800 5.500-1 1.500-2.800 5.500-2.300 5.500 1 0 1.900-1.500 3.700-5.500 6.400Z', RED, 1.8) + glint('M23 31l2-2.500', 2.6),
    'Thermometer': group(path('M25.500 13a6.500 6.500 0 0 1 13 0v24a12 12 0 1 1-13 0Z', WHITE) + line('M32 22v24', RED, 5) + disc(32, 47, 7, RED, 0) + line('M38.500 17h-4M38.500 24h-4M38.500 31h-4', INK, 2.2) + glint('M28.500 46a4 4 0 0 1 1.500-3', 2), 28),
    # ---------------------------------------------------------------- pet care
    'KibbleBowl': bowl(RED, RED_DARK, path('M11 35c1-8 8-14 21-14s20 6 21 14Z', WOOD) + disc(23, 29, 3, WOOD_DARK, 0) + disc(32, 26, 3, WOOD_DARK, 0) + disc(41, 29.500, 3, WOOD_DARK, 0) + disc(28, 33, 2.400, WOOD_DARK, 0) + disc(37, 33, 2.400, WOOD_DARK, 0),
        paw(32, 45.500, 0.29, WHITE)),
    # The better bowls for cats and dogs (docs/crowns.md): fish and greens in a blue bowl, a heaped feast in a gold one.
    'SpecialBowl': bowl(BLUE, BLUE_DARK, path('M10 35c1-9 8-15 22-15s21 6 22 15Z', ORANGE) + path('M23 27.500c2.500-4.200 9-4.200 12 0l4-3v7l-4-3c-3 4.200-9.500 4.200-12-1Z', WHITE, 2.2) + disc(26.500, 27.300, 1.200, INK, 0)
        + disc(17.500, 31, 2.600, FERN, 0) + disc(45.500, 31, 2.600, FERN, 0) + disc(44, 25.500, 2.200, ORANGE_DARK, 0) + disc(20, 25.500, 2.200, ORANGE_DARK, 0), paw(32, 45.500, 0.29, WHITE)),
    'RoyalBowl': path('M9.500 28c0-9 9-15.500 22.500-15.500S54.500 19 54.500 28Z', '#7E5FD0') + path('M20.5 16.5l1.80 3.96 4.32 0.60-3.18 3.00 0.78 4.32-3.72-2.04-3.72 2.04 0.78-4.32-3.18-3.00 4.32-0.60Z', HONEY, 1.8) + path('M43.5 16.5l1.80 3.96 4.32 0.60-3.18 3.00 0.78 4.32-3.72-2.04-3.72 2.04 0.78-4.32-3.18-3.00 4.32-0.60Z', HONEY, 1.8) + path('M32 13.3l2.16 4.75 5.18 0.72-3.82 3.60 0.94 5.18-4.46-2.45-4.46 2.45 0.94-5.18-3.82-3.60 5.18-0.72Z', BUTTER, 1.8)
        + path('M26.500 43h11l2.500 9.500h-16Z', HONEY) + oval(32, 55, 14.500, 4.600, HONEY) + path('M7 27.500h50c.3 12-9.500 18.500-25 18.500S6.700 39.500 7 27.500Z', HONEY) + flat('M10.500 36h43c-3.500 6-11 8.500-21.500 8.500S14 42 10.500 36Z', HONEY_DARK, 0.5)
        + path('M32 30.500l6 5.500-6 7-6-7Z', GRAPE, 2.4) + disc(18, 34, 2.200, RED, 1.8) + disc(46, 34, 2.200, RED, 1.8) + glint('M12 31.500c.3 1.800 1 3.300 2 4.600', 2.2)
        + path('M24.500 11.500L22.500 3l5.500 3.800L32 1.500l4 5.300L41.500 3l-2 8.500Z', HONEY, 2.2) + sparkle(56, 11, 5.500, WHITE, 2) + sparkle(7.500, 15, 4.200, WHITE, 1.8),
    # Thirty of them, from the grown-ups' shop.
    'RoyalBag': path('M18 27.500c-3.500-5-7-8.500-6.500-17 4.500 2.800 7-.8 10.500 1.300C25 7.500 29 8 32 11c3-3 7-3.500 10 .8 3.500-2.100 6 1.500 10.500-1.300.5 8.500-3 12-6.500 17Z', '#7E5FD0') + flat('M22 27l-4-12 6 9.500 2-12 4 12 2-11 2 11 4-12 2 12 6-9.500-4 12Z', '#5E429F', 0.55)
        + path('M17.500 28.500C7 36 4.500 58.500 16.500 60h31c12-1.500 9.500-24-1-31.500Z', '#7E5FD0') + flat('M8.500 49c-.3 6 1.700 9.500 8.300 9.500h30.400c6.600 0 8.600-3.500 8.300-9.500-7 4-15 5.500-23.500 5.500S15.500 53 8.500 49Z', '#5E429F', 0.6)
        + path('M15 25.500h34a2.700 2.700 0 0 1 0 5.400H15a2.700 2.700 0 0 1 0-5.400Z', HONEY, 2.6) + path('M21.500 51L19 38l7 5.200L32 35l6 8.200 7-5.200-2.500 13Z', HONEY, 2.4) + disc(32, 46.800, 1.900, RED, 1.6) + glint('M13.500 38c-1.500 3-2.300 6-2.500 9.500') + sparkle(57, 20, 5.500, WHITE, 2) + sparkle(7, 24, 4, WHITE, 1.8),
    'SpecialBag': path('M18 27.500c-3.500-5-7-8.500-6.500-17 4.500 2.800 7-.8 10.500 1.300C25 7.500 29 8 32 11c3-3 7-3.500 10 .8 3.500-2.100 6 1.500 10.500-1.300.5 8.500-3 12-6.500 17Z', BLUE) + flat('M22 27l-4-12 6 9.500 2-12 4 12 2-11 2 11 4-12 2 12 6-9.500-4 12Z', BLUE_DARK, 0.55)
        + path('M17.500 28.500C7 36 4.500 58.500 16.500 60h31c12-1.500 9.500-24-1-31.500Z', BLUE) + flat('M8.500 49c-.3 6 1.700 9.500 8.300 9.500h30.400c6.600 0 8.600-3.500 8.300-9.500-7 4-15 5.500-23.500 5.500S15.500 53 8.500 49Z', BLUE_DARK, 0.6)
        + path('M15 25.500h34a2.700 2.700 0 0 1 0 5.400H15a2.700 2.700 0 0 1 0-5.400Z', WHITE, 2.6) + path('M17.500 44.500c4-7 14-7.500 20-1l8-5.500v13l-8-5.500c-6 6.500-16 6-20-1Z', ORANGE, 2.6) + disc(24, 43.300, 1.700, INK, 0) + line('M29.500 40.500c1.500 2.500 1.500 5.500 0 8', INK, 1.8) + glint('M13.500 36c-1.500 3-2.300 6-2.500 9.500'),
    # What a crowned pet gives every three days: a round of gold with its crown on it.
    'CrownCoin': disc(32, 32, 25, HONEY) + disc(32, 32, 19, BUTTER, 2.2, HONEY_DARK) + path('M19.500 25.500l6.300 5.500L32 21l6.200 10 6.300-5.500-2.700 16.500H22.200Z', GRAPE, 2.4)
        + flat('M22 38h20l-.5 4H22.500Z', GRAPE_DARK, 0.6) + glint('M13.500 28a19.500 19.500 0 0 1 8-12', 2.8),
    # The nest two pets make, and with somebody under the blanket.
    'Nest': nest(oval(32, 33, 25, 9.500, PINK) + flat('M9 34c4-6 13-8.500 23-8.500S51 28 55 34c-6-4-14-5.500-23-5.500S15 30 9 34Z', RED, 0.35))
        + path('M32 21.500c-7-4.800-9.700-7.800-9.700-11.500 0-5.700 7.300-6.800 9.700-1.800 2.400-5 9.700-3.900 9.700 1.800 0 3.700-2.700 6.700-9.700 11.500Z', RED, 2.8) + glint('M26 9.500c.2-1.700 1.200-2.700 2.800-2.700', 2.2),
    'NestFull': nest(path('M7 37c0-9 4.500-15.500 10-18.500L17.500 7.500c3.500.6 7.500 3 9.500 6.200 3.200-.8 6.800-.8 10 0 2-3.200 6-5.600 9.500-6.200L47 18.500C52.500 21.500 57 28 57 37Z', PINK)
        + flat('M7 38c0-3 .5-6 1.500-8.500 8 4.500 39 4.500 47 0 1 2.500 1.500 5.500 1.500 8.500Z', RED, 0.3) + disc(20, 25, 2.300, WHITE, 0) + disc(32, 20, 2.300, WHITE, 0) + disc(44, 25, 2.300, WHITE, 0) + disc(26, 30, 2.300, WHITE, 0) + disc(38, 30, 2.300, WHITE, 0)
        + glint('M20.500 12c1.500.6 2.600 1.500 3.400 2.600', 2.2)),
    # (a puppy's ears hang down)
    'NestPup': nest(path('M8 37c0-15 9.500-25 24-25s24 10 24 25Z', PINK)
        + flat('M8 38c0-3 .4-6 1.300-8.500 8 4.500 37.400 4.500 45.400 0 .9 2.500 1.300 5.500 1.300 8.500Z', RED, 0.3) + disc(32, 21.500, 2.300, WHITE, 0) + disc(26, 28, 2.300, WHITE, 0) + disc(38, 28, 2.300, WHITE, 0)
        + path('M21 12.500C12 8.500 3.500 14 3 23.500c-.3 5.500 2 8.500 5.300 8.500 6.200 0 5.200-12.500 12.700-19.500Z', PINK) + disc(10, 21, 2.300, WHITE, 0) + path('M43 12.500C52 8.500 60.500 14 61 23.500c.3 5.500-2 8.500-5.300 8.500-6.200 0-5.200-12.500-12.700-19.500Z', PINK)
        + disc(54, 21, 2.300, WHITE, 0) + glint('M28 15.500c2.500-.7 5-.8 7.500-.3', 2.2)),
    'WaterBowl': bowl(BLUE, BLUE_DARK, path('M41 9c5 6 7 9 7 12.500a7 7 0 0 1-14 0C34 18 36 15 41 9Z', SKY, 2.8) + oval(32, 35, 24, 7, SKY) + line('M22 35h8', WHITE, 3), paw(32, 46.500, 0.29, WHITE)),
    'SeedBowl': bowl(FERN, FERN_DARK, path('M11 35c1-7 8-13 21-13s20 6 21 13Z', HONEY) + path('M22 30c0-3 1.500-5 3-6 1.500 1 3 3 3 6ZM35 31c0-3 1.500-5 3-6 1.500 1 3 3 3 6ZM29 26c0-3 1.500-5 3-6 1.500 1 3 3 3 6Z', INK, 1.2),
        path('M27.500 45.500c0-3.500 2-5.500 4.500-6.500 2.500 1 4.500 3 4.500 6.500s-2 5-4.500 5-4.500-1.500-4.500-5Z', WHITE, 0)),
    'Flakes': group(path('M18 20h28l3 34a4 4 0 0 1-4 4H19a4 4 0 0 1-4-4Z', ORANGE) + box(15, 10, 34, 11, 4, HONEY) + path('M21 40c5-7 13-7 18 0l5-4v8l-5-4c-5 7-13 7-18 0Z', WHITE, 2.4) + disc(26, 39.500, 1.300, INK, 0) + glint('M20 25l-1 8'), 0),
    'Hay': line('M20 21l-5-10M29 20l-1-13M39 20l3-12M48 21l7-9M8 34l-5-4M56 36l5-5', HONEY_DARK, 4) + box(6, 19, 52, 36, 8, HONEY) + flat('M6 47h52v9H6Z', HONEY_DARK, 0.5)
        + line('M12 28h9M27 26h12M46 29h7M11 37h13M30 35h9M44 38h10M13 46h8M28 45h13M46 47h7', HONEY_DARK, 2.8) + path('M18 17.500h6v39h-6ZM40 17.500h6v39h-6Z', RED, 2.6),
    'Greens': group(path('M27 26h10l-2.500 30a2.700 2.700 0 0 1-5 0Z', ORANGE, 3) + path('M24.500 27c-1-5 3-7 7.500-7s8.500 2 7.500 7c-1.500 14-4 24-7.500 31-3.500-7-6-17-7.500-31Z', ORANGE) + line('M27 33h5M33 40h4M29 46h4', ORANGE_DARK, 2.6)
        + path('M32 21C24 20 19 14 20 6c5 1 8 4 10 7 0-4 .5-7 2-10 1.500 3 2 6 2 10 2-3 5-6 10-7 1 8-4 14-12 15Z', FERN), 28),
    'PettingHand': path('M4 45c8-11 16-14 24-14h22c4 0 6 2.500 6 5.500S53.500 42 50 42H37c3.500 0 5 1.500 5 4s-2 4-5 4h-9c-4 0-7 1.500-9.500 4L4 58Z', PEACH)
        + path('M46 26c-6.500-4.400-9-7.200-9-10.600 0-5.400 6.700-6.400 9-1.700 2.300-4.700 9-3.700 9 1.700 0 3.400-2.500 6.200-9 10.600Z', RED, 2.6) + path('M22 24c-4-2.700-5.500-4.400-5.500-6.500 0-3.300 4-3.900 5.500-1 1.500-2.900 5.500-2.300 5.500 1 0 2.100-1.500 3.800-5.500 6.500Z', PINK, 2.2) + glint('M14 41c5-4 9.500-5.500 14-5.500', 2.4),
    'Hands': path('M4 38c5-2 10-1 15 3 4 3 8 5 13 5s9-2 13-5c5-4 10-5 15-3-1 11-12 19-28 19S5 49 4 38Z', PEACH) + path('M14 37c3-3 7-2 9 1l3 5M50 37c-3-3-7-2-9 1l-3 5', 'none', 2.6)
        + path('M32 35c-8-5.500-11.500-9-11.500-13.300 0-7 8.700-8.200 11.500-2.200 2.800-6 11.500-4.800 11.500 2.200C43.500 26 40 29.500 32 35Z', RED) + glint('M25 21.500c.2-2.200 1.500-3.300 3.500-3.300', 2.4),
    'Finger': path('M24 8c3 0 5 2 5 5v15l13 2.500c6 1.200 9.500 4.500 9 10.500l-1 9c-.7 5-4 8-9 8H29c-4 0-6.500-1.500-9-5L10 40c-2-3-1-6 1.500-7.300 2.300-1.200 5-.4 7 1.800l.5.5V13c0-3 2-5 5-5Z', PEACH)
        + line('M29 28v7M36.500 30v6M44 32v5', INK, 2.6) + glint('M23 14v10', 2.6),
    'Brush': group(path('M27 38h10l1.500 17.500a5 5 0 0 1-5 5.500h-3a5 5 0 0 1-5-5.500Z', WOOD) + path('M32 4c10 0 15.500 7.500 15.500 18S42 41 32 41 16.500 32.500 16.500 22 22 4 32 4Z', FERN)
        + oval(32, 22, 9.500, 12.500, CREAM, 2.4) + line('M28.500 16h.1M35.500 16h.1M28 23h.1M36 23h.1M32 19.500h.1M32 26.500h.1M29 29.500h.1M35 29.500h.1', INK, 3), 38) + sparkle(12, 14, 7, HONEY, 2.2) + sparkle(24, 6.500, 4, HONEY, 1.800),
    'PetBed': path('M8 34c0-9 10-15 24-15s24 6 24 15v8H8Z', BLUE_DARK) + oval(32, 36, 17.500, 9.500, CREAM) + path('M5 38c0-4 5-6 8.500-4 4 6 11 8.500 18.500 8.500S46.500 40 50.500 34c3.500-2 8.500 0 8.500 4v7c0 7-10 11-27 11S5 52 5 45Z', BLUE)
        + paw(32, 49.500, 0.27, WHITE) + glint('M10 40c1 2 2.500 3.500 4.500 4.500', 2.6),
    'Bedding': path('M6 46c-2-8 4-12 9-11 1-9 9-13 16-10 4-7 15-6 17 3 7-1 12 5 10 12 2 6-2 11-8 11H14c-5 0-8-2-8-5Z', CREAM) + line('M17 41c3-4 8-4 10 0M33 35c3-4 8-4 10 0M38 45c2-3 7-3 9 0M23 47c2-2.500 5-2.500 7 0', '#D9B98F', 3)
        + sparkle(12, 18, 6, HONEY, 2) + sparkle(54, 13, 5, HONEY, 2),
    'Ball': disc(32, 33, 23, RED) + path('M13 20c8 3 13 9 14 17s-1 13-4.500 17', WHITE, 0) + flat('M11.500 23.500C19 26 24 31 25 38s-1 11-3.500 15.500C13.500 49 10 42 10 33.500c0-3.500.5-7 1.500-10Z', HONEY)
        + flat('M52.500 23.500C45 26 40 31 39 38s1 11 3.500 15.500C50.500 49 54 42 54 33.500c0-3.500-.5-7-1.500-10Z', BLUE) + line('M11.500 23.500C19 26 24 31 25 38s-1 11-3.500 15.500M52.500 23.500C45 26 40 31 39 38s1 11 3.500 15.500', INK, 2.6)
        + disc(32, 33, 23, 'none') + glint('M23 17a18 18 0 0 1 8-3'),
    'Leash': line('M13 13c0 22 5 34 19 34s16-14 8-17-15 9-3 18 19 5 19 5', INK, 8.500) + line('M13 13c0 22 5 34 19 34s16-14 8-17-15 9-3 18 19 5 19 5', RED, 3.4) + path('M6 11a7.500 7.500 0 0 1 15 0v6a7.500 7.500 0 0 1-15 0Z', RED) + disc(13.500, 14, 2.600, WHITE, 0)
        + disc(55, 53, 4.500, HONEY, 2.6),
    'Wheel': line('M20 45 12 59M44 45l8 14', INK, 5) + line('M8 59h48', INK, 5) + disc(32, 28, 22, FERN) + disc(32, 28, 15.500, WHITE, 2.4) + line('M32 12.500v31M16.500 28h31M21 17l22 22M43 17 21 39', '#D9B98F', 2.6) + disc(32, 28, 4.500, HONEY, 2.6) + glint('M14.500 23a18.500 18.500 0 0 1 4-7.500'),
    'Bucket': line('M12 24a20 17 0 0 1 40 0', INK, 3.500) + path('M10 24h44l-5 30a4 4 0 0 1-4 3.500H19a4 4 0 0 1-4-3.500Z', BLUE) + oval(32, 24, 22, 6.500, SKY) + flat('M13.500 43h37l-2 10a3 3 0 0 1-3 2.700h-27a3 3 0 0 1-3-2.700Z', BLUE_DARK, 0.45) + line('M24 24h8', WHITE, 3) + glint('M16.500 33l1 7'),
    # On a walk (docs/walks.md): what lies on the path, and what washes the mud off.
    'Bone': group(path('M17 25.500h30c0-3-1-6 2-8.500 5-4.500 11.500-1 11.500 4.500 0 2-.5 3.500-1.500 5 4 3 4 9-.5 11.500-4.500 2.500-10 .5-11.500-4.500H17c-1.500 5-7 7-11.500 4.500-4.500-2.500-4.500-8.500-.5-11.500-1-1.500-1.500-3-1.500-5 0-5.500 6.500-9 11.500-4.500 3 2.500 2 5.500 2 8.500Z', CREAM, 3.2)
        + flat('M6 35c3 1.500 7 .5 9-3h34c2 3.500 6 4.500 9 3-3 4.500-8.500 3-10.500-2h-31C14.500 38 9 39.500 6 35Z', TAN, 0.8) + glint('M19 28.300h16', 2.600), -32, 32, 32, 1, 0, 3),
    'FishBiscuit': path('M43 32c5-9 9-11 15-12-2 5-2 19 0 24-6-1-10-3-15-12Z', HONEY_DARK) + path('M5 32c5-11 14-16 23-16s16 6 19 16c-3 10-10 16-19 16S10 43 5 32Z', HONEY)
        + flat('M9 38c5 7 11 9.500 19 9.500 9 0 15-5 18.500-15-5 8-14 10-22 9.500-6-.3-11-1.500-15.500-4Z', HONEY_DARK, 0.5) + disc(17, 29, 2.600, INK, 0) + line('M28 25c3 4 3 10 0 14M36 26.500c2 3.500 2 7.500 0 11', HONEY_DARK, 2.600),
    'Puddle': path('M5 35c-3-7 6-12 14-10 4-6 16-8 23-4 10-3 20 3 17 10 4 7-6 12-14 10-5 6-17 6-22 2-8 3-17-1-18-8Z', '#9A6B43') + flat('M12 32c2-5 9-6 14-4 5-5 14-5 18-1 5-1 9 1 9 4-6-3-10-1-14 0-6-3-12-2-16 1-5-1-8-2-11 0Z', '#B98A5E', 0.9)
        + glint('M22 30c3-2 7-3 10-2M42 36c3 0 5-.5 7-2', 2.400, 0.8),
    'Mud': flat('M32 9c8-3 11 5 17 7 8 2 9 9 6 14 4 6 1 13-6 14-2 8-10 11-16 7-7 5-15 2-16-5-8-1-11-9-7-15-4-7 1-14 8-14 2-6 8-10 14-8Z', '#6E4526') + flat('M22 22c5-5 12-4 15 0 6-1 9 4 7 8-6-3-10-2-13 0-5-2-9-1-11 2-3-3-2-8 2-10Z', '#8E6240', 0.9) + disc(10, 14, 3.400, '#6E4526', 0)
        + disc(55, 51, 3.200, '#6E4526', 0) + disc(12, 54, 2.600, '#6E4526', 0),
    'Rock': path('M6 50c-2-10 4-16 10-18 2-11 14-17 23-12 9-1 15 6 15 14 6 4 6 12 3 16Z', GREY) + flat('M9 50c0-5 3-8 8-9 8 4 24 5 37-2 3 4 3 8 2 11Z', '#8E9BA8', 0.55) + glint('M22 30c2-4 6-6 10-6', 3) + line('M40 30c3 2 4 5 3 8', '#8E9BA8', 2.600),
    'Shower': line('M44 58V31c0-9-5-14-13-14', INK, 9) + line('M44 58V31c0-9-5-14-13-14', GREY_LIGHT, 3.800) + path('M10 27c0-9 8-15 16-15s14 6 14 13Z', BLUE) + path('M7 27h35a3 3 0 0 1 0 6H7a3 3 0 0 1 0-6Z', SKY, 2.800)
        + line('M12 40l-3 7M21 40l-2 9M30 40l0 9', BLUE_DARK, 3.200),
    'Foam': disc(22, 36, 13, WHITE, 2.400, '#BFD9E6') + disc(42, 38, 12, WHITE, 2.400, '#BFD9E6') + disc(32, 25, 13, WHITE, 2.400, '#BFD9E6') + disc(32, 38, 11, WHITE, 0) + disc(27, 21, 3, SKY, 0) + disc(45, 35, 2.600, SKY, 0) + disc(18, 33, 2.600, SKY, 0),
    'Sponge': path('M9 27c0-5 3-8 8-8h33c5 0 8 3 8 8v17c0 5-3 8-8 8H17c-5 0-8-3-8-8Z', HONEY) + flat('M10.500 39h46v5c0 4-2.500 6.500-6.500 6.500H17c-4 0-6.500-2.500-6.500-6.500Z', HONEY_DARK, 0.5) + oval(20, 29, 3.500, 2.700, HONEY_DARK, 0) + oval(34, 33, 4, 3, HONEY_DARK, 0) + oval(48, 28, 3, 2.400, HONEY_DARK, 0) + oval(26, 43, 2.600, 2, HONEY_DARK, 0) + oval(45, 43, 3, 2.300, HONEY_DARK, 0)
        + disc(17, 14, 5.500, SKY, 2.4) + disc(28, 9.500, 4, WHITE, 2.4) + disc(50, 14, 4.500, SKY, 2.4),
    'LitterTray': path('M10 32c8-6 14-4 22-4s14-2 22 4l-2 8H12Z', TAN) + line('M22 33h.1M31 32h.1M40 34h.1M27 36h.1M36 36h.1', WOOD_DARK, 3.500) + path('M5 37h54l-4 15a4.500 4.500 0 0 1-4.400 3.500H13.400A4.500 4.500 0 0 1 9 52Z', GRAPE)
        + flat('M8 46h48l-2 6a3 3 0 0 1-3 2.200H13A3 3 0 0 1 10 52Z', GRAPE_DARK, 0.5) + group(line('M46 6v14', INK, 6.500) + line('M46 7v13', HONEY, 2.4) + path('M40 19h12v8a6 6 0 0 1-12 0Z', HONEY, 2.8), 24, 46, 20),
    'Rug': line('M7 50v7M15.500 50v7M24 50v7M32 50v7M40 50v7M48.500 50v7M57 50v7', INK, 2.8) + path('M14 19h36l10 31H4Z', RED) + flat('M9.500 32.500h45l3 9.500h-51Z', BUTTER) + flat('M12 24.500h40l1 3H11Z', PINK_LIGHT)
        + path('M32 32.500l5.500 4.700-5.500 4.700-5.500-4.700Z', BLUE, 2) + sparkle(32, 8.500, 6, HONEY, 2) + sparkle(50, 11, 4, HONEY, 1.800),
    'Hoop': line('M32 54v6M22 60h20', INK, 5) + disc(32, 30, 20, 'none', 9.500) + disc(32, 30, 20, 'none', 4, HONEY)
        + Art([('raw', '', f'<circle cx="32" cy="30" r="20" fill="none" stroke="{RED}" stroke-width="4" stroke-dasharray="10.470 10.470"/>', '')])
        + path('M32 20l3 6.200 6.800.9-5 4.800 1.200 6.700-6-3.300-6 3.300 1.200-6.700-5-4.800 6.800-.9Z', HONEY, 2.4),
    # ---------------------------------------------------------------- feelings
    'FeelingHappy': face(HONEY, eyes(32, 29, 8.500, 2.800) + path('M22 36h20c0 7-4.500 11-10 11s-10-4-10-11Z', '#7A3B33', 2.6) + flat('M26 44c3.500-2.500 8.500-2.500 12 0-3.500 3-8.500 3-12 0Z', RED) + cheeks(32, 36, 17, 3.500)),
    'FeelingSad': face(BLUE, eyes(32, 31, 8.500, 2.800) + line('M25 45c3.500-4.500 10.500-4.500 14 0M19 24l6-2.500M45 24l-6-2.500', INK, 2.8) + path('M19 35c3 4 4 5.500 4 7.500a4 4 0 0 1-8 0c0-2 1-3.500 4-7.500Z', SKY, 2)),
    'FeelingWorried': face(GRAPE, disc(23.500, 30, 5, WHITE, 2.4) + disc(40.500, 30, 5, WHITE, 2.4) + disc(24.500, 31, 1.900, INK, 0) + disc(39.500, 31, 1.900, INK, 0) + line('M24 44c2.500-2.500 5 2 8 0s5.500 2 8 0', INK, 2.8) + line('M17 23l8-3M47 23l-8-3', INK, 2.6)),
    'FeelingAngry': face(RED, eyes(32, 32, 8.500, 2.800) + line('M18 23l9 5M46 23l-9 5', INK, 3.4) + line('M25 45c3.500-4 10.500-4 14 0', INK, 2.800)),
    'FeelingTired': face('#BFD0E8', line('M19 31c2 2.500 7 2.500 9 0M36 31c2 2.500 7 2.500 9 0', INK, 2.8) + oval(32, 43, 4, 5, '#7A3B33', 2.4)) + line('M49 6h8l-8 9h8', INK, 3),
    'FeelingProud': face(FERN, line('M19 31c2-4 7-4 9 0M36 31c2-4 7-4 9 0M23 39c5 6 13 6 18 0', INK, 2.8) + cheeks(32, 38, 17, 3.500)) + sparkle(54, 13, 7.500, HONEY, 2.2),
    'FeelingLonely': face('#A9C7E8', eyes(28, 34, 8, 2.600) + line('M23 44c2.500-2 7.500-2 10 0M14 27l5-2.500M41 27l-5-2.500', INK, 2.600)),
    'FeelingExcited': face(ORANGE, path('M23.500 23l1.700 3.600 3.900.5-2.800 2.700.7 3.900-3.500-1.900-3.500 1.900.7-3.900-2.800-2.700 3.900-.5ZM40.500 23l1.700 3.600 3.900.5-2.800 2.700.7 3.900-3.500-1.900-3.500 1.900.7-3.900-2.800-2.700 3.900-.5Z', WHITE, 1.8) + path('M21 38h22c0 7-5 11-11 11s-11-4-11-11Z', '#7A3B33', 2.6) + flat('M26 46c3.500-2.500 8.500-2.500 12 0-3.500 2.600-8.500 2.600-12 0Z', RED)),
    # ---------------------------------------------------------------- family heads
    'Baby': line('M32 10c-4-4 1-8.500 5-6', INK, 3) + disc(9.500, 35, 5.500, PEACH, 2.8) + disc(54.500, 35, 5.500, PEACH, 2.8) + path('M32 9.500c14 0 23 9.500 23 23.500S46 56.500 32 56.500 9 47 9 33 18 9.500 32 9.500Z', PEACH)
        + eyes(32, 34, 9.500, 2.900) + line('M27.500 42c2.500 2.500 6.500 2.500 9 0', INK, 2.8) + cheeks(32, 41, 16, 3.800) + glint('M17 25c1.800-3.500 4.500-6 8-7.500'),
    'Cat': path('M10 33 9 10c0-3 3-4 5-2l10 8h16l10-8c2-2 5-1 5 2l-1 23c0 14-9 23-22 23S10 47 10 33Z', ORANGE) + flat('M13.500 13.500l7 5.500-6 5ZM50.500 13.500l-7 5.500 6 5Z', PINK_LIGHT) + line('M27 17v5M32 16v7M37 17v5', ORANGE_DARK, 3)
        + eyes(32, 35, 9.500, 2.900) + path('M29.500 41h5l-2.500 2.700Z', RED_DARK, 1.6) + line('M32 43.500c-1 2.500-4 3-5.500 1.500M32 43.500c1 2.500 4 3 5.500 1.500', INK, 2.4) + line('M4 38l9 1.500M5 47l8-2.500M60 38l-9 1.500M59 47l-8-2.500', INK, 2.2),
    'Dog': path('M32 11c13 0 21 8 21 21 0 15-8 24.500-21 24.500S11 47 11 32c0-13 8-21 21-21Z', TAN) + oval(32, 43, 10.500, 8.500, WHITE, 0) + oval(32, 38, 4, 3, INK, 0)
        + eyes(32, 30, 9, 2.900) + line('M32 41v3.500c-1.500 2.500-5 2.500-6.500.5M32 44.500c1.500 2.500 5 2.500 6.500.5', INK, 2.4)
        + path('M15 13C7 13 3.500 21 5 31c1 7 4 10.500 7 10.500 4 0 5-9 6-15 .8-5 1.500-13.500-3-13.500ZM49 13c8 0 11.500 8 10 18-1 7-4 10.500-7 10.500-4 0-5-9-6-15-.8-5-1.500-13.500 3-13.500Z', WOOD_DARK),
    'Hamster': disc(16, 17, 7.500, TAN) + disc(16, 17, 3.200, PINK_LIGHT, 0) + disc(48, 17, 7.500, TAN) + disc(48, 17, 3.200, PINK_LIGHT, 0) + path('M32 13c14 0 25 9 25 23S46 57 32 57 7 50 7 36s11-23 25-23Z', TAN)
        + path('M32 27c6 0 9 6 14 9 5 3 8 3 9.500 3C54.500 50 45 55.500 32 55.500S9.500 50 8.500 39c1.500 0 4.500 0 9.500-3 5-3 8-9 14-9Z', WHITE, 0) + eyes(32, 33, 10.500, 2.900) + path('M29.500 38.500h5L32 41Z', RED_DARK, 1.6) + line('M32 41c-1 2.500-4 3-5.500 1.500M32 41c1 2.500 4 3 5.500 1.500', INK, 2.4) + cheeks(32, 42, 18, 4),
    'Fish': path('M44 33c5-8 9-10 15-11-2 5-2 17 0 22-6-1-10-3-15-11Z', ORANGE_DARK) + path('M26 17c2-6 9-8 15-7-2 3-3 7-2 11Z', ORANGE_DARK) + path('M5 34c4-11 14-17 24-17 11 0 18 8 20 16-2 8-9 17-20 17C19 50 9 45 5 34Z', ORANGE)
        + path('M27 18.500c4 4 5.500 9.500 5.500 15.500S31 45 27 49.500l6-.5c4-4 6-9 6-15s-2-10.500-5.500-15Z', WHITE, 2.4) + disc(16.500, 30.500, 3.400, WHITE, 2) + disc(16, 30.500, 1.500, INK, 0) + line('M9 39c2 .8 4 .8 6 0', INK, 2.4),
    'Rabbit': path('M20 27C14 15 14 4 19.500 3.500S28 14 28.500 25ZM44 27c6-12 6-23 .5-23.500S36 14 35.500 25Z', '#F5E8DA') + flat('M20.500 20c-2.300-6-2.500-11.500-.7-12 2-.4 4 6 4.800 12ZM43.500 20c2.300-6 2.500-11.500.7-12-2-.4-4 6-4.800 12Z', PINK)
        + path('M32 22c13 0 21 7.500 21 18S45 58 32 58s-21-7.500-21-18 8-18 21-18Z', '#F5E8DA') + eyes(32, 38, 9.500, 2.900) + path('M29.500 43.500h5L32 46Z', RED_DARK, 1.6) + line('M32 46c-1 2.500-4 3-5.500 1.500M32 46c1 2.500 4 3 5.500 1.500', INK, 2.4) + cheeks(32, 46, 15, 3.500),
}


# The Ribbon Show's ribbons: a rosette with two tails and what it is for in its middle.
def rosette(petals, dark, middle, mark):
    tails = path('M22 36 14 57l8-2 5 6 7-20Z', dark) + path('M42 36l8 21-8-2-5 6-7-20Z', dark)
    frill = ''.join(f'{32 + r * math.cos(math.pi * i / 12):.1f} {25 + r * math.sin(math.pi * i / 12):.1f}L' for i in range(24) for r in [21 if i % 2 else 17.5])
    return tails + path('M' + frill[:-1] + 'Z', petals) + disc(32, 25, 12.5, middle, 2.4) + mark + glint('M17.500 20a16 16 0 0 1 6-8', 2.4)


def place(number):
    # Drawn, not typed: the renderer has no font of ours.
    return line({1: 'M28.500 21.500 32.500 18.500V31.500M28.500 31.500h8', 2: 'M28 21.500c.5-4.500 8-4 8 .3 0 3.500-5 5.500-8 9.700h8.500',
                 3: 'M28 19.500c3-2.500 8-.8 7.500 2.300-.3 2-2.200 2.700-4 2.700 2.500 0 4.800 1 4.600 3.600-.3 3.600-5.600 4.200-8.600 1.700'}[number], INK, 3)


STICKERS.update({
    'RibbonGold': rosette(HONEY, HONEY_DARK, WHITE, place(1)),
    'RibbonSilver': rosette('#D5DDE6', GREY, WHITE, place(2)),
    'RibbonBronze': rosette('#EBA873', '#C97F48', WHITE, place(3)),
    'RibbonGreen': rosette(FERN, FERN_DARK, WHITE, paw(32, 25.5, 0.3, FERN_DARK)),
    # The home's fame: a little house under a star.
    'Fame': path('M12 34 32 18l20 16v22a3 3 0 0 1-3 3H15a3 3 0 0 1-3-3Z', CREAM) + path('M6 37 32 15l26 22-4 5-22-18.500L10 42Z', RED)
        + path('M26 59V46a6 6 0 0 1 12 0v13Z', WOOD, 2.6) + path('M32 3l3.600 7.300 8 1.200-5.800 5.600 1.400 8L32 21.300l-7.200 3.800 1.400-8-5.800-5.600 8-1.200Z', HONEY, 2.6),
})


# Pictures that are not square: width, height, drawing. The dream home's roof sits on a wall as wide as itself.
WIDE = {
    # The sky behind a round of Bubble pop.
    'BubbleSky': (214, 192, flat('M0 0h214v192H0Z', '#CDE9FF') + flat('M0 118h214v74H0Z', '#DDF1FF')
        + flat('M18 46c0-8 7-13 14-12 3-9 16-11 21-3 8-2 14 4 13 11 6 0 10 4 10 9H16c-6 0-6-5 2-5Z', '#FFFFFF', 0.85)
        + flat('M140 26c0-6 5-10 11-9 2-7 12-9 16-3 6-1 11 3 10 9 5 0 8 3 8 7h-46c-5 0-5-4 1-4Z', '#FFFFFF', 0.8)
        + flat('M150 96c0-6 5-10 11-9 3-8 14-9 18-3 7-1 12 4 11 10 5 0 8 3 8 7h-49c-5 0-5-5 1-5Z', '#FFFFFF', 0.7)
        + flat('M0 170c30-26 62-26 96-8 36-20 80-22 118 6v24H0Z', '#BFEACB') + flat('M0 182c44-18 92-16 128 0 30-12 58-12 86-2v12H0Z', '#A5DFB6')),
    # The floor of a dream home room, white so the room can tint it; the wall above is left clear.
    'RoomFloor': (160, 112, flat('M0 74h160v38H0Z', '#FFFFFF') + flat('M0 74h160v3.200H0Z', '#4A2F22', 0.28) + flat('M0 88h160v1.200H0ZM0 100h160v1.200H0ZM40 77h1.200v11H40ZM118 77h1.200v11H118ZM78 89h1.200v11H78ZM22 101h1.200v11H22ZM134 101h1.200v11H134Z', '#4A2F22', 0.16)),
    # Pet Wish: the sunshine and the meadow the wished-for pets stand in, and the capsule that shakes before a pet comes out.
    'Sunshine': (330, 237, flat('M0 0h330v237H0Z', BUTTER) + sunrays(165, 146, 330, 16, '#FFF3CF')
        + flat('M0 172c46-20 104-22 160-10 62-14 122-10 170 8v67H0Z', '#BFEACB') + flat('M0 199c60-16 120-14 176-4 56-10 110-8 154 4v38H0Z', '#A5DFB6')
        + daisy(14, 186, 4.500) + daisy(318, 188, 4.500) + daisy(165, 180, 4) + daisy(84, 226, 4) + daisy(248, 227, 4)),
    # The dream home's road: clouds over its hills and daisies on them, flat like every other backdrop.
    'Cloud': (128, 76, flat('M24 70C10 70 3 62 3 52s7-17 18-16c2-15 15-23 28-20C57 4 78 2 87 15c14-3 25 6 24 18 9 1 14 8 14 17s-7 20-19 20Z', WHITE)
        + flat('M24 70C10 70 3 62 3 52c4 8 12 10 22 9 10 5 22 5 32 0 10 5 24 5 34 0 13 3 27-1 33-11 1 10-7 20-18 20Z', '#DCEEFB')),
    # The garden gate on Home: a picket fence with its gate open, and the path the visitors come by.
    'GardenGate': (330, 140, flat('M0 0h330v140H0Z', '#CDE9FF') + flat('M0 40h330v60H0Z', '#DDF1FF')
        + flat('M28 30c0-6 5-10 11-9 2-7 12-9 16-3 6-1 11 3 10 9 5 0 8 3 8 7H27c-5 0-5-4 1-4Z', WHITE, 0.9)
        + flat('M232 24c0-5 4-8 9-7 2-6 10-7 13-2 5-1 9 2 8 7 4 0 6 3 6 6h-37c-4 0-4-4 1-4Z', WHITE, 0.85)
        + flat('M0 66c40-22 86-22 128-6 44-22 100-24 202 2v78H0Z', '#BFEACB')
        + disc(24, 56, 17, FERN_DARK, 0) + disc(44, 62, 14, '#79C26C', 0) + disc(6, 62, 15, '#79C26C', 0)
        + disc(304, 56, 18, FERN_DARK, 0) + disc(284, 63, 14, '#79C26C', 0) + disc(325, 62, 15, '#79C26C', 0)
        + flat('M0 82c60-10 120-10 165-6 60-6 110-4 165 5v59H0Z', '#A5DFB6')
        + flat('M150 74h30c4 20 26 42 62 66H88c36-24 58-46 62-66Z', '#F7DFB5') + flat('M150 74h9c-2 24-22 44-52 66H88c36-24 58-46 62-66Z', '#EBC993', 0.6)
        + pickets(5, 122, 46, 92, 15) + pickets(208, 325, 46, 92, 15)
        # the two posts, and the gate swung open against the fence
        + box(125, 38, 13, 58, 3, WHITE, 2.4) + path('M122.500 40 131.500 30l9 10Z', RED, 2.4) + box(192, 38, 13, 58, 3, WHITE, 2.4) + path('M189.500 40 198.500 30l9 10Z', RED, 2.4)
        + path('M192 50 178 56v44l14-8Z', CREAM, 2.4) + line('M192 63l-14 6M192 78l-14 8', INK, 2)
        + flower(16, 104, 3.600, PINK) + flower(30, 110, 3.200, WHITE) + flower(302, 105, 3.600, GRAPE) + flower(316, 111, 3.200, PINK) + flower(288, 112, 3, WHITE)
        + daisy(60, 100, 3) + daisy(262, 101, 3) + flat('M0 126c50-7 80-6 112-2-10 8-18 12-24 16H0ZM330 126c-50-7-80-6-112-2 10 8 18 12 24 16h88Z', '#8FD3A3', 0.8)),
    # The Ribbon Show's stage: curtains drawn aside, two spotlights and the boards the pet stands on.
    'ShowStage': (330, 200, flat('M0 0h330v200H0Z', '#8E7CD8') + flat('M0 0h330v200H0Z', '#7A66C9', 0.35)
        + flat(''.join(f'M{x} {y}l1.600 4.400 4.400 1.600-4.400 1.600-1.600 4.400-1.600-4.400-4.400-1.600 4.400-1.600Z'
                       for x, y in [(96, 40), (128, 72), (206, 60), (236, 36), (166, 34), (108, 104), (226, 100)]), '#FFFFFF', 0.55)
        + flat('M88 0h20L226 172H122Z', '#FFF3CF', 0.3) + flat('M242 0h-20L104 172h104Z', '#FFF3CF', 0.3)
        + flat('M0 152h330v48H0Z', '#D99A5B') + flat('M0 152h330v5H0Z', '#4A2F22', 0.35) + flat('M0 168h330v1.600H0ZM0 184h330v1.600H0ZM70 157h1.600v11H70ZM190 157h1.600v11h-1.600ZM128 169h1.600v15H128ZM262 169h1.600v15h-1.600ZM40 185h1.600v15H40ZM206 185h1.600v15h-1.600Z', '#4A2F22', 0.22)
        + flat('M165 160c46 0 78 6 78 14s-32 14-78 14-78-6-78-14 32-14 78-14Z', '#FFF3CF', 0.45)
        + path('M-4 -4h88c2 34-14 62-40 82 16 26 14 62 6 92H-4Z', RED, 2.6) + flat('M10 0h12c0 60 0 120-4 170H4C10 110 12 60 10 0ZM42 0h12c-2 30-10 54-24 76 10 30 10 62 4 94H22c6-34 4-66-6-94C32 54 42 30 42 0Z', RED_DARK, 0.55)
        + path('M334 -4h-88c-2 34 14 62 40 82-16 26-14 62-6 92h54Z', RED, 2.6) + flat('M320 0h-12c0 60 0 120 4 170h14C320 110 318 60 320 0ZM288 0h-12c2 30 10 54 24 76-10 30-10 62-4 94h12c-6-34-4-66 6-94C298 54 288 30 288 0Z', RED_DARK, 0.55)
        + path('M20 82c10 6 20 5 28-5l-4-8c-8 8-14 9-22 5Z', HONEY, 2.4) + path('M310 82c-10 6-20 5-28-5l4-8c8 8 14 9 22 5Z', HONEY, 2.4)
        + path('M-4 -4h338v18c-14 14-34 14-47 0-14 14-34 14-47 0-14 14-34 14-47 0-14 14-34 14-47 0-14 14-34 14-47 0-14 14-34 14-47 0-14 14-34 14-47 0-3 4-6 6-9 8Z', RED, 2.6)
        + flat('M0 4h330v3H0Z', HONEY, 0.9)),
    'WishCapsuleBig': (192, 192, path('M26 102h140a70 70 0 0 1-140 0Z', RED, 5.2)
        + flat('M31 126h130A70 70 0 0 1 96 172 70 70 0 0 1 31 126Z', RED_DARK, 0.5) + paw(96, 137, 0.62, PINK_LIGHT)
        + path('M26 102a70 70 0 0 1 140 0Z', '#FFF7E6', 5.2) + flat('M150 102a54 60 0 0 0-22-52 70 70 0 0 1 38 52Z', TAN, 0.4)
        + path('M96 38l7.200 14.600 16.100 2.300-11.700 11.300 2.800 16.100L96 74.700 81.600 82.300l2.800-16.100-11.700-11.300 16.100-2.300Z', HONEY, 4.2)
        + glint('M42 88a56 56 0 0 1 20-31', 7) + box(18, 94, 156, 17, 8.500, WHITE, 5.2) + box(80, 88, 32, 29, 9, HONEY, 5.2) + disc(96, 102.500, 4.500, INK, 0)
        + sparkle(168, 32, 17, HONEY, 4.2) + sparkle(24, 40, 12, HONEY, 3.8) + sparkle(178, 150, 10, HONEY, 3.6)),
    'Roof': (300, 96, path('M206 16h30v52h-30Z', RED_DARK) + box(200, 8, 42, 14, 4, TAN) + path('M150 7 288 80c7 4 5 13-3 13H15c-8 0-10-9-3-13Z', RED)
        + flat('M12 82h276v11H12Z', RED_DARK, 0.45) + line('M112 40c6 6 13 6 19 0 6 6 13 6 19 0 6 6 13 6 19 0 6 6 13 6 19 0M74 61c6 6 13 6 19 0 6 6 13 6 19 0 6 6 13 6 19 0M169 61c6 6 13 6 19 0 6 6 13 6 19 0 6 6 13 6 19 0', RED_DARK, 2.6)
        + disc(150, 62, 17, CREAM) + path('M150 73c-6.500-4.400-9-7.200-9-10.400 0-5.200 6.500-6.300 9-1.700 2.500-4.600 9-3.500 9 1.700 0 3.200-2.500 6-9 10.400Z', RED, 2.2) + path('M150 7 288 80c7 4 5 13-3 13H15c-8 0-10-9-3-13Z', 'none') + glint('M88 52l30-16.500', 3.4)),
}


def render(name):
    width, height, drawing = WIDE.get(name) or (64, 64, STICKERS[name])
    svg = f'<svg xmlns="http://www.w3.org/2000/svg" width="{width}" height="{height}" viewBox="0 0 {width} {height}">{drawing}</svg>'
    return cairosvg.svg2png(bytestring=svg.encode(), output_width=width * SIZE // 64, output_height=height * SIZE // 64)


def main():
    os.makedirs(OUT, exist_ok=True)
    ensure_meta(OUT, FOLDER_META)
    names = sorted([*STICKERS, *WIDE])
    for name in names:
        target = os.path.join(OUT, name + '.png')
        with open(target, 'wb') as handle:
            handle.write(render(name))
        ensure_meta(target, META.replace('maxTextureSize: 128', f'maxTextureSize: {1024 if name in WIDE else 256}'), sprite_id=uuid.uuid4().hex[:16] + '0800000000000000')
    stale = sorted(f for f in os.listdir(OUT) if f.endswith('.png') and f[:-4] not in names)
    if stale:
        print('Not generated by this script:', ', '.join(stale), file=sys.stderr)
    print(f'{len(names)} stickers in {os.path.relpath(OUT, ROOT)}')


if __name__ == '__main__':
    main()
