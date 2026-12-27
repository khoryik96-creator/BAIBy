"""The brushes the trip pictures are drawn with: flat shapes with the game's cocoa outline, as SVG text.

A postcard is 600 x 420 units. Everything here returns a piece of SVG; `raster` turns one into a picture.
"""

import io
import math
import os
import sys

import cairosvg
from PIL import Image

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'ui'))
from render_stickers import (BLUE, BLUE_DARK, FERN, FERN_DARK, GRAPE, GRAPE_DARK, GREY, HONEY, HONEY_DARK, INK, ORANGE,  # noqa: E402,F401
                             ORANGE_DARK, PINK, PINK_LIGHT, RED, RED_DARK, SKY, TAN, WOOD, WOOD_DARK, STICKERS, paw)
from stickers import TRIP_STICKERS  # noqa: E402

WIDTH, HEIGHT = 600, 420
OUTLINE = 4.6
STRAW, SNOW, CREAM = '#F6D58A', '#FFFFFF', '#FFF6E4'
TEAL, TEAL_DARK = '#7FD6C6', '#4FB3A2'

_ids = [0]


def restart(number=0):
    """Ids count up from here, so the same picture is always the same text."""
    _ids[0] = number


def new_id(prefix):
    _ids[0] += 1
    return f'{prefix}{_ids[0]}'


# ---------------------------------------------------------------- shapes
def plain(d, fill, opacity=1):
    return f'<path d="{d}" fill="{fill}"{_opacity(opacity)}/>'


def shape(d, fill, width=OUTLINE):
    return f'<path d="{d}" fill="{fill}" stroke="{INK}" stroke-width="{width}" stroke-linejoin="round" stroke-linecap="round"/>'


def line(d, color=INK, width=OUTLINE, opacity=1):
    return (f'<path d="{d}" fill="none" stroke="{color}" stroke-width="{width}" stroke-linejoin="round" '
            f'stroke-linecap="round"{_opacity(opacity)}/>')


def circle(x, y, radius, fill, width=0, opacity=1):
    return f'<circle cx="{x}" cy="{y}" r="{radius}" fill="{fill}"{_edge(width)}{_opacity(opacity)}/>'


def ellipse(x, y, rx, ry, fill, width=0, opacity=1, turn=0):
    return (f'<ellipse cx="{x}" cy="{y}" rx="{rx}" ry="{ry}" fill="{fill}"{_edge(width)}{_opacity(opacity)}'
            + (f' transform="rotate({turn} {x} {y})"' if turn else '') + '/>')


def box(x, y, width, height, radius, fill, edge=0, turn=0):
    return (f'<rect x="{x}" y="{y}" width="{width}" height="{height}" rx="{radius}" fill="{fill}"{_edge(edge)}'
            + (f' transform="rotate({turn} {x + width / 2} {y + height / 2})"' if turn else '') + '/>')


def group(content, x=0, y=0, scale=1, turn=0, opacity=1):
    return f'<g transform="translate({x} {y}) scale({scale}) rotate({turn})"{_opacity(opacity)}>{content}</g>'


def clipped(d, content):
    name = new_id('k')
    return f'<clipPath id="{name}"><path d="{d}"/></clipPath><g clip-path="url(#{name})">{content}</g>'


def _edge(width):
    return f' stroke="{INK}" stroke-width="{width}"' if width else ''


def _opacity(opacity):
    return f' opacity="{opacity}"' if opacity != 1 else ''


# ---------------------------------------------------------------- skies and light
def sky(top, bottom, middle=None, width=WIDTH, height=HEIGHT):
    name = new_id('g')
    stop = f'<stop offset=".55" stop-color="{middle}"/>' if middle else ''
    return (f'<defs><linearGradient id="{name}" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{top}"/>{stop}'
            f'<stop offset="1" stop-color="{bottom}"/></linearGradient></defs><rect width="{width}" height="{height}" fill="url(#{name})"/>')


def glow(x, y, radius, color):
    name = new_id('r')
    return (f'<defs><radialGradient id="{name}"><stop offset="0" stop-color="{color}" stop-opacity=".95"/>'
            f'<stop offset=".45" stop-color="{color}" stop-opacity=".45"/><stop offset="1" stop-color="{color}" stop-opacity="0"/>'
            f'</radialGradient></defs><circle cx="{x}" cy="{y}" r="{radius}" fill="url(#{name})"/>')


def spark(x, y, size, color='#FFF'):
    s = size
    return plain(f'M{x} {y - s}q{s * .18} {s * .82} {s} {s}q{-s * .82} {s * .18} {-s} {s}q{-s * .18} {-s * .82} {-s} {-s}'
                 f'q{s * .82} {-s * .18} {s} {-s}Z', color)


def sun(x, y, radius=34, fill='#FFE07A', halo='#FFF3C9'):
    return circle(x, y, radius * 1.75, halo, 0, .55) + circle(x, y, radius * 1.35, halo, 0, .7) + circle(x, y, radius, fill)


def cloud(x, y, scale=1, opacity=.95, fill='#FFF'):
    return group(f'<path d="M-52 18c-16 0-20-22-3-26 0-18 24-24 33-10 10-18 42-12 41 8 20-4 26 28 4 28Z" fill="{fill}"/>', x, y, scale, 0, opacity)


# ---------------------------------------------------------------- small things
def flower(x, y, size=5, color='#FFF'):
    petals = (math.pi * 2 * i / 5 for i in range(5))
    return (''.join(circle(round(x + size * math.cos(a), 1), round(y + size * math.sin(a), 1), size * .66, color) for a in petals)
            + circle(x, y, size * .6, HONEY))


def tuft(x, y, color, scale=1):
    return group(line('M-9 0c1-7-1-11-5-15M0 0V-20M9 0c-1-7 1-11 5-15', color, 4.4), x, y, scale)


def bush(x, y, scale, fill):
    return group(f'<path d="M-60 0c-14-22 4-44 24-38 6-24 44-28 54-4 22-10 46 14 34 42Z" fill="{fill}"/>', x, y, scale)


def picture(name):
    """A sticker's drawing: a trip's own, or one the interface has already."""
    return TRIP_STICKERS[name] if name in TRIP_STICKERS else STICKERS[name]


def sticker(name, x, y, scale=1.6, turn=0, flip=False):
    """One of the interface's stickers standing in the picture: x, y is the middle of its foot."""
    across = -scale if flip else scale
    return f'<g transform="translate({x} {y}) scale({across} {scale}) rotate({turn}) translate(-32 -58)">{picture(name)}</g>'


def centred(name, x, y, scale, turn=0):
    return f'<g transform="translate({x} {y}) rotate({turn}) scale({scale}) translate(-32 -32)">{picture(name)}</g>'


def heart(x, y, scale, turn=0):
    return group(str(STICKERS['Heart']).replace('stroke-width="3.6"', 'stroke-width="4"'), x - 32 * scale, y - 32 * scale, scale, turn)


def drops(points, color='#CFEFFF', scale=1):
    return ''.join(group(shape('M0-9c5 6 7 9 7 13a7 7 0 0 1-14 0c0-4 2-7 7-13Z', color, 3.4), x, y, size * scale, turn) for x, y, size, turn in points)


def whoosh(*strokes):
    return ''.join(line(d, '#FFF', 6, .85) for d in strokes)


def star(x, y, radius, fill, width=3.8, turn=0, soft=.62):
    """A plump five-pointed star; `soft` is how deep its corners go."""
    points = []
    for i in range(10):
        reach, angle = radius if i % 2 == 0 else radius * soft, math.radians(36 * i - 90 + turn)
        points.append(f'{x + reach * math.cos(angle):.1f} {y + reach * math.sin(angle):.1f}')
    return shape('M' + 'L'.join(points) + 'Z', fill, width)


# ---------------------------------------------------------------- pictures
def document(content, width=WIDTH, height=HEIGHT):
    return f'<svg xmlns="http://www.w3.org/2000/svg" width="{width}" height="{height}" viewBox="0 0 {width} {height}">{content}</svg>'


def raster(content, width=WIDTH, height=HEIGHT, scale=1.0):
    data = cairosvg.svg2png(bytestring=document(content, width, height).encode(), output_width=round(width * scale), output_height=round(height * scale))
    return Image.open(io.BytesIO(data)).convert('RGBA')
