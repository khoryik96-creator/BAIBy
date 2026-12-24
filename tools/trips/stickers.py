"""The stickers of pet trips: what goes into the bag, what comes out of it, and what there is to do on the way.

Drawn with the interface's own sticker code (`tools/ui/render_stickers.py`), on the same 64 x 64 sheet. `build.py` packs
them; a gift, a snack and a toy are named as in the game (`PetGift`, `TripSnack`, `TripToy`).
"""

import io
import math
import os
import sys

import cairosvg
from PIL import Image

sys.dont_write_bytecode = True
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'ui'))
from render_stickers import (Art, BLUE, BLUE_DARK, FERN, FERN_DARK, GRAPE, GRAPE_DARK, GREY, HONEY, HONEY_DARK, INK, LILAC,  # noqa: E402
                             ORANGE, ORANGE_DARK, PINK, RED, RED_DARK, SKY, TAN, WHITE, WOOD, WOOD_DARK, box, cheeks, disc,
                             flat, glint, group, line, oval, path, paw, sparkle)

LIME = '#D7EC5E'
TEAL = '#7FD6C6'
TEAL_DARK = '#4FB3A2'


def raw(s):
    return Art([('raw', '', s, '')])


def clip(shape_d, content, id_):  # content cut to a shape
    return raw(f'<clipPath id="{id_}"><path d="{shape_d}"/></clipPath><g clip-path="url(#{id_})">{content}</g>')


def petals(x, y, r, n, w, h, fill, width=2.4, turn=0):
    a = Art([])
    for i in range(n):
        t = 360 * i / n + turn
        c = math.radians(t)
        a += oval(x + r * math.cos(c), y + r * math.sin(c), h, w, fill, width, t)
    return a


CLOTH = 'M9 30h46l-4 11-7.500-4.500L36 43l-7.500-6L21 43l-7-5Z'
TRIP_STICKERS = {
    # ------------------------------------------------ the bag, and how far
    'Backpack': line('M24 16v-3a8 8 0 0 1 16 0v3', INK, 4)
    + path('M14 33c0-12 7-19 18-19s18 7 18 19v17a7 7 0 0 1-7 7H21a7 7 0 0 1-7-7Z', RED)
    + flat('M14 47h36v4a6 6 0 0 1-6 6H20a6 6 0 0 1-6-6Z', RED_DARK, 0.55)
    + path('M9 36c0-3 2-5 5-5v17c-3 0-5-2-5-5ZM55 36c0-3-2-5-5-5v17c3 0 5-2 5-5Z', RED_DARK, 2.6)
    + path('M17.500 24.500c1-5.500 6-10.500 14.500-10.500s13.500 5 14.500 10.500c0 6.500-29 6.500-29 0Z', '#FF97A3')
    + box(28.500, 25, 7, 9, 2.500, HONEY, 2.4)
    + box(20, 38, 24, 14, 4, '#FF97A3', 2.6)
    + paw(32, 45.500, 0.2, WHITE)
    + glint('M21 20.500c1.500-1.800 3.500-3 6-3.500', 2.6),
    'Apple': path(
        'M32 20.500c-4-4.500-12.500-5.500-17.500 0C8 27.500 10 41 16 49c4.500 6 10 7.500 16 4.500 6 3 11.500 1.500 16-4.500 6-8 8-21.500 1.500-28.500-5-5.500-13.500-4.500-17.500 0Z', RED
    )
    + flat('M52 30c1 13-7.500 21.500-20 21.500-8 0-14-3-18-8 3.500 9 10 14.500 18 10.500 6 3 11.500 1 16-5 4.500-6 6-13 4-19Z', RED_DARK, 0.55)
    + line('M32 21c-.5-5 .5-8.500 3-12', INK, 3.6)
    + path('M36 14.500c2-6 8-8 14-6.500-1.500 6-7.500 9-14 6.500Z', FERN, 2.6)
    + glint('M16.500 32c-.8-4 0-7 2.500-9', 3.4),
    'LunchBox': path('M10 33 24 12a3 3 0 0 1 5 0l9 21Z', '#FFF7E6')
    + line('M15 28.500l19 0', FERN, 4.5)
    + line('M17.500 24.800l14.500 0', RED, 3.2)
    + path('M10 33 24 12a3 3 0 0 1 5 0l9 21Z', 'none')
    + path('M41 33l2-16a4 4 0 0 1 8 0l1 16Z', ORANGE)
    + line('M44.500 13.500c-1-3-.5-5 .5-6.500M48 13c.5-3 2-4.500 4-5.500', FERN_DARK, 3)
    + box(6, 31, 52, 26, 7, BLUE)
    + flat('M7.500 46h49v4a5.500 5.500 0 0 1-5.500 5.500H13A5.500 5.500 0 0 1 7.500 50Z', BLUE_DARK, 0.5)
    + path('M32 51.500c-5.500-3.700-7.500-6-7.500-8.700 0-4.500 5.500-5.300 7.500-1.500 2-3.800 7.500-3 7.500 1.500 0 2.700-2 5-7.500 8.700Z', WHITE, 2.2)
    + glint('M12 41v-1.500a3 3 0 0 1 3-3h2', 2.8),
    'Picnic': line('M15 31C13 5 51 5 49 31', INK, 8)
    + line('M15 32C13 6 51 6 49 32', WOOD, 3)
    + disc(24, 28, 6.500, RED, 2.6)
    + path('M31 31l9-14c1.500-2.300 6.500 0 5.500 3l-3.500 11Z', TAN, 2.6)
    + line('M39.500 21.500l3 1.500M37 25.500l3 1.500', WOOD_DARK, 2)
    + path('M7 30h50l-4 23a5 5 0 0 1-5 4H16a5 5 0 0 1-5-4Z', WOOD)
    + line('M9.500 47.500h45M20 41v15M32 43v13M44 41v15', WOOD_DARK, 2.3)
    + path('M7 30h50l-4 23a5 5 0 0 1-5 4H16a5 5 0 0 1-5-4Z', 'none')
    + path(CLOTH, WHITE)
    + clip(CLOTH, f'<path d="M15 26v24M23.500 26v24M32 26v24M40.500 26v24M49 26v24M8 35h48" stroke="{RED}" stroke-width="3.6" opacity=".75"/>', 'pc')
    + path(CLOTH, 'none'),
    # ------------------------------------------------ which road
    'Bucket': group(line('M46 9v24', INK, 7) + line('M46 10v22', HONEY, 2.6) + path('M39 7.500a3 3 0 0 1 3-3h8a3 3 0 0 1 0 6h-8a3 3 0 0 1-3-3Z', HONEY, 2.6), 16, 46, 30)
    + line('M12 27c1-15 33-19 39-3', INK, 3.4)
    + path('M9 27h42l-5 27a4 4 0 0 1-4 3.500H18a4 4 0 0 1-4-3.500Z', ORANGE)
    + flat('M12.500 45h36l-1.600 9a3 3 0 0 1-3 2.500H17a3 3 0 0 1-3-2.500Z', ORANGE_DARK, 0.5)
    + path('M7 27a4 4 0 0 1 4-4h38a4 4 0 0 1 0 8H11a4 4 0 0 1-4-4Z', '#FFC08F', 2.8)
    + path('M30 34.500l2.300 4.700 5.200.7-3.800 3.600.9 5.200-4.600-2.500-4.600 2.500.9-5.200-3.800-3.600 5.200-.7Z', HONEY, 2.2),
    'Lantern': disc(32, 33, 27, '#FFE58A', 0)
    + line('M25 13a7 7 0 0 1 14 0', INK, 3.6)
    + path('M20 21c2-6 6-8 12-8s10 2 12 8Z', TEAL_DARK)
    + box(18, 20.500, 28, 27, 5, '#FFF3B8')
    + path('M32 41.500c-5.500 0-7.500-3.500-6.500-7 .8-3 4-4 5-9 4.500 2.500 8.500 6.500 8 10.500-.4 3.500-3 5.500-6.500 5.500Z', ORANGE, 2.4)
    + path('M32 41c-2.500 0-3.500-1.700-3-3.500.4-1.600 1.800-2.200 2.300-4.300 2.400 1.500 4 3.400 3.800 5.200-.2 1.700-1.500 2.600-3.100 2.600Z', HONEY, 0)
    + path('M15 47.500h34a3 3 0 0 1 3 3V53a4 4 0 0 1-4 4H16a4 4 0 0 1-4-4v-2.500a3 3 0 0 1 3-3Z', TEAL_DARK)
    + glint('M22.500 39V27.500', 2.8),
    # ------------------------------------------------ little gifts
    'Feather': path('M13 54c-1-19 9-40 38-46 2 22-12 41-32 42Z', BLUE)
    + flat('M51 9c1 21-12 40-32 40.500 9-8 22-20 32-40.500Z', BLUE_DARK, 0.45)
    + line('M11 57C20 40 31 27 45 15', INK, 2.8)
    + line('M20 25l7 6M42 40l-9-3', '#FFF', 2.6),
    'Ribbon': path('M29 33 17 56l1.500-9L10 45l15-17ZM35 33l12 23-1.500-9 8.500-2-15-17Z', PINK)
    + path('M32 27C26 13 11 9 8 15s-1 16 5 18c6 1.500 14-1 19-6ZM32 27c6-14 21-18 24-12s1 16-5 18c-6 1.500-14-1-19-6Z', RED)
    + flat('M11 24c4 4 12 5 21 3-5 5-13 7.500-19 6-3-1-4.500-5-2-9ZM53 24c-4 4-12 5-21 3 5 5 13 7.500 19 6 3-1 4.500-5 2-9Z', RED_DARK, 0.5)
    + oval(32, 28, 6, 7, PINK, 2.8)
    + glint('M13 17c2-1.500 5-1 8 .5', 2.6),
    'Leaf': path(
        'M31 53C15 53 7 41 11 30c-2-3-1.500-6 0-8 2 .5 4 1.500 5 3 2-6 7-11 13-14 5-2.500 13-4.500 20-4 .5 7-1.500 15-4 20-1 2-2 4-3.500 5.500 2 .5 4 2 5 3.500-1.500 2-4 3-7.500 2.500C37 46 36 51 31 53Z',
        ORANGE,
    )
    + flat('M48.500 8c0 7-1.500 14-4 19.500-1 2-2 4-3.500 5.500 2 .5 4 2 5 3.500-1.500 2-4 3-7.500 2.500C37 45 36 51 31 53c-5 0-9-1-12-3C31 41 40 27 48.500 8Z', ORANGE_DARK, 0.5)
    + line('M9 58C22 47 33 31 44 13M19 47l-5-9M28 37l-3-14M37 26l-1-9M25 41l12 2M33 31l10-1', '#8A3F16', 2.4),
    'Stick': line('M10 54 54 12M30 35l-3-15M40 25l13 3', INK, 10)
    + line('M10 54 54 12M30 35l-3-15M40 25l13 3', WOOD, 4.6)
    + line('M14 51.500l9-8.500M36 30.500l7-6.500', WOOD_DARK, 2)
    + path('M27 20c-7-1-10-6-9-11 6 0 10 4 9 11Z', FERN, 2.6),
    'TennisBall': disc(32, 32, 23, LIME)
    + flat('M55 32a23 23 0 0 1-45 7c9 7 29 9 45-7Z', '#A9C93B', 0.6)
    + line('M14 18c9 5 13 18 6 33M50 46c-9-5-13-18-6-33', WHITE, 3.6)
    + disc(32, 32, 23, 'none')
    + glint('M25 14.500a19 19 0 0 1 8-1.500'),
    'Pebble': path('M8 40c0-13 11-22 25-22s23 9 23 20-9 17-24 17S8 50 8 40Z', '#A9BCD6')
    + flat('M56 38c0 11-9 17-24 17S9 50 8 41c5 5 13 7 24 7 11 0 20-3 24-10Z', '#7E95B8', 0.55)
    + glint('M16 35c1.500-5.500 6-9 12-10', 4)
    + sparkle(49, 13, 7, HONEY, 2.2)
    + sparkle(13, 14, 5, HONEY, 2),
    'Dandelion': line('M32 34c0 9-2 16-5 25', INK, 6)
    + line('M32 34c0 9-2 16-5 24', FERN_DARK, 2)
    + path('M29 52c-7 1-13-2-16-8 7-2 13 1 16 8Z', FERN, 2.6)
    + disc(32, 23, 17, '#F4F8FF')
    + raw(
        ''.join(
            f'<path d="M32 23L{32+14*math.cos(math.radians(a)):.1f} {23+14*math.sin(math.radians(a)):.1f}" stroke="#B9C9DE" stroke-width="2" stroke-linecap="round"/><circle cx="{32+13*math.cos(math.radians(a)):.1f}" cy="{23+13*math.sin(math.radians(a)):.1f}" r="2.4" fill="#FFF" stroke="#B9C9DE" stroke-width="1.2"/>'
            for a in range(0, 360, 40)
        )
    )
    + disc(32, 23, 4, TAN, 2)
    + line('M54 40v5M54 40l-3-3M54 40l3-3M54 40v-4', '#B9C9DE', 2),
    'SunflowerSeed': group(
        path('M32 6c10 11 15 21 15 31 0 12-7 20-15 20s-15-8-15-20C17 27 22 17 32 6Z', '#5B4A44')
        + line('M32 15v37M24.500 26c-2 8-1.500 17 1 24M39.500 26c2 8 1.500 17-1 24', '#F6EBDD', 3)
        + path('M32 6c10 11 15 21 15 31 0 12-7 20-15 20s-15-8-15-20C17 27 22 17 32 6Z', 'none'),
        24,
    ),
    'Acorn': path('M14 28h36c1 14-7 25-18 30-11-5-19-16-18-30Z', TAN)
    + flat('M50 28c1 14-7 25-18 30-4-2-7-4-10-7 11 0 20-9 21-23Z', WOOD, 0.7)
    + line('M32 15c-.5-4 1-7 4-9', INK, 5)
    + path('M10 27c0-9 9-14 22-14s22 5 22 14c0 3-2 4-4 4H14c-2 0-4-1-4-4Z', WOOD_DARK)
    + line('M19 21l5 6M29 17l6 10M41 18l5 8M24 18l-4 9M36 16l-6 11M46 21l-5 6', '#8A5A33', 2)
    + path('M10 27c0-9 9-14 22-14s22 5 22 14c0 3-2 4-4 4H14c-2 0-4-1-4-4Z', 'none')
    + glint('M20 38c.5 4 2 7.500 4.500 10.500', 3),
    'Shell': path('M32 10c14 0 25 11 25 23 0 5-5 9-10 11l-7 4 2 8H22l2-8-7-4C12 42 7 38 7 33c0-12 11-23 25-23Z', PINK)
    + flat('M57 33c0 5-5 9-10 11l-7 4 2 8H32V46c13 0 22-5 25-13Z', RED, 0.45)
    + line('M32 12v34M22 14.500l6 32M42 14.500l-6 32M13 22l11.500 25M51 22L39.500 47', INK, 2.3)
    + glint('M12.500 31c1-3 2.500-5.500 4.500-8', 2.8),
    'Button': disc(32, 32, 24, GRAPE)
    + flat('M56 32a24 24 0 0 1-47 7c8 8 30 10 47-7Z', GRAPE_DARK, 0.55)
    + disc(32, 32, 16, '#D7C6FF', 2.4)
    + disc(26.500, 26.500, 3, INK, 0)
    + disc(37.500, 26.500, 3, INK, 0)
    + disc(26.500, 37.500, 3, INK, 0)
    + disc(37.500, 37.500, 3, INK, 0)
    + line('M26.500 26.500l11 11M37.500 26.500l-11 11', RED, 2.6)
    + glint('M13 27a20 20 0 0 1 6-9.500', 3),
    'Daisy': line('M34 36c0 9-2 15-6 23', INK, 6)
    + line('M34 36c0 9-2 15-6 22', FERN_DARK, 2)
    + path('M31 51c6-4 12-3 16 1-5 4-11 4-16-1Z', FERN, 2.6)
    + petals(33, 25, 11.500, 8, 5.600, 7.600, WHITE, 2.4)
    + disc(33, 25, 7.500, HONEY, 2.6)
    + glint('M29.500 23c.8-1.400 2-2 3.300-2.200', 1.8),
    'Sock': path('M21 7h20v24c0 3 1 5 4 7l7 5c5 4 4 13-4 14-10 1-22-6-26-14-2-4-1-8-1-12Z', WHITE)
    + clip(
        'M21 7h20v24c0 3 1 5 4 7l7 5c5 4 4 13-4 14-10 1-22-6-26-14-2-4-1-8-1-12Z',
        f'<path d="M18 18.500h26M18 28h26" stroke="{BLUE}" stroke-width="5"/><path d="M40 58c-2-9 4-16 14-14v16ZM18 44c5-4 10-4 14 0 1 6-2 11-8 12Z" fill="{RED}"/>',
        'sk',
    )
    + path('M21 7h20v24c0 3 1 5 4 7l7 5c5 4 4 13-4 14-10 1-22-6-26-14-2-4-1-8-1-12Z', 'none')
    + line('M21 14h20', INK, 2.4),
    'CloverLeaf': line('M32 34c1 9 3 15 8 22', INK, 6.500)
    + line('M32 34c1 9 3 15 8 21.500', FERN_DARK, 2.4)
    + sum((group(path('M32 30C22 24 17 18 20 11.500c2.500-5 9-4.500 12 .5 3-5 9.500-5.500 12-.5C47 18 42 24 32 30Z', FERN, 2.800), t, 32, 31) for t in (0, 90, 180, 270)), Art([]))
    + line('M32 26v-7M27 31h-7M37 31h7M32 36v6', FERN_DARK, 2.4)
    + glint('M24 12c1-1 2.500-1.300 4-.6', 2.4),
    # ------------------------------------------------ things to do
    'Spade': group(
        line('M32 8v28', INK, 8)
        + line('M32 9v26', WOOD, 3)
        + path('M23 8a4 4 0 0 1 4-4h10a4 4 0 0 1 0 8H27a4 4 0 0 1-4-4Z', RED)
        + path('M21 32h22v14c0 7-5 12-11 14-6-2-11-7-11-14Z', RED)
        + flat('M43 34v12c0 7-5 12-11 14-3-1-5-2.500-7-4.500 8-3 11-10 11-21.500Z', RED_DARK, 0.55)
        + glint('M26 38v8c0 2 .5 3.500 1.500 5'),
        38,
    ),
    'Wave': path('M5 46C7 24 20 10 37 11c11 .5 18 8 17 16-.7 6-6 9-10.500 7.500C47 32 46 25 40 25c-9 0-13 10-6 17 5 5 15 6 25 3v8a5 5 0 0 1-5 5H10a5 5 0 0 1-5-5Z', BLUE)
    + flat('M5 50c12-6 30 2 54-2v5a5 5 0 0 1-5 5H10a5 5 0 0 1-5-5Z', BLUE_DARK, 0.55)
    + line('M13 40c2-10 9-19 19-21', WHITE, 3.6)
    + disc(51, 9, 3.500, SKY, 2.2)
    + disc(58, 18, 2.500, SKY, 2),
    'Butterfly': path('M31 30C27 14 13 9 9 15s0 17 8 19c-6 2-7 11-2 15s13-1 16-14ZM33 30c4-16 18-21 22-15s0 17-8 19c6 2 7 11 2 15s-13-1-16-14Z', ORANGE)
    + disc(17, 22, 4, HONEY, 2.2)
    + disc(47, 22, 4, HONEY, 2.2)
    + disc(19.500, 43, 2.800, HONEY, 2)
    + disc(44.500, 43, 2.800, HONEY, 2)
    + line('M32 24v22', INK, 6)
    + line('M32 24c-1-5-3-8-6-10M32 24c1-5 3-8 6-10', INK, 2.6),
    'Chick': disc(32, 37, 20, HONEY)
    + flat('M52 37a20 20 0 0 1-39 6c9 6 27 7 39-6Z', HONEY_DARK, 0.5)
    + line('M32 17c-3-3-1-7 2-7M32 17c2-3 5-3 7-1', INK, 3)
    + disc(25, 33, 2.500, INK, 0)
    + disc(39, 33, 2.500, INK, 0)
    + path('M28 38h8l-4 5.500Z', ORANGE, 2.4)
    + path('M13 38c-5 0-8 3-8 7 4 2 8 1 11-1ZM51 38c5 0 8 3 8 7-4 2-8 1-11-1Z', HONEY, 2.6)
    + line('M26 57v4M38 57v4', ORANGE_DARK, 3.600),
    'Sledge': line('M8 24c-5-9 5-15 10-8l4 7M10 52h42c7 0 8-7 4-10', INK, 4)
    + line('M18 38v13M44 38v13', INK, 4)
    + box(9, 25, 46, 12, 4, RED)
    + flat('M10.500 31h43v2a3 3 0 0 1-3 2.500H13a3 3 0 0 1-2.500-2.500Z', RED_DARK, 0.5)
    + glint('M15 29.500h11', 2.4)
    + disc(14, 8, 2, SKY, 1.8)
    + disc(48, 12, 2.500, SKY, 1.8)
    + disc(34, 8, 2, SKY, 1.8),
    'Snowman': disc(32, 45, 16, WHITE)
    + disc(32, 22, 12.500, WHITE)
    + flat('M48 45a16 16 0 0 1-31 5c8 5 23 5 31-5Z', '#C9DDF2', 0.8)
    + path('M21 30c7 4 15 4 22 0l2 5c-8 5-18 5-26 0Z', RED, 2.6)
    + path('M38 34l7 1 1 12-6-1Z', RED, 2.6)
    + disc(27.500, 20, 2, INK, 0)
    + disc(36.500, 20, 2, INK, 0)
    + path('M31 23l10 2.500-10 2Z', ORANGE, 2)
    + path('M23 10h18v-1c0-4-3-6-9-6s-9 2-9 6Z', INK, 2)
    + line('M19 11h26', INK, 4),
    'Duck': path('M14 34c-5-2-6-8-3-11 3 3 8 4 14 4 0-3-2-5-2-9 0-7 5-11 11-11s11 5 11 11c0 4-2 7-2 9 8 3 13 8 13 15 0 9-9 14-21 14S12 51 14 34Z', HONEY)
    + flat('M56 42c0 9-9 14-21 14S13 51 13.500 40c6 8 32 14 42.500 2Z', HONEY_DARK, 0.5)
    + disc(36, 16, 2.500, INK, 0)
    + path('M44 17c6-1 10 0 13 2-2 4-7 5-13 4Z', ORANGE, 2.6)
    + path('M22 38c6-4 15-3 19 1-3 6-13 8-19-1Z', '#FFDE7D', 2.6),
    'Lily': oval(32, 45, 27, 12, FERN)
    + flat('M59 45c0 7-12 12-27 12S5 52 5 45c8 6 40 8 54 0Z', FERN_DARK, 0.55)
    + path('M32 44C22 42 14 34 14 25c5 0 9 2 12 5 0-7 2-13 6-17 4 4 6 10 6 17 3-3 7-5 12-5 0 9-8 17-18 19Z', PINK)
    + path('M32 44c-6-4-8-10-6-14M32 44c6-4 8-10 6-14', 'none', 2.4)
    + disc(32, 38, 3.500, HONEY, 2),
    'Hammock': line('M9 58V10M55 58V10', INK, 8)
    + line('M9 57V11M55 57V11', WOOD, 3)
    + path('M9 22c8 22 38 22 46 0 1 26-9 32-23 32S8 48 9 22Z', ORANGE)
    + clip('M9 22c8 22 38 22 46 0 1 26-9 32-23 32S8 48 9 22Z', '<path d="M20 20v40M32 20v40M44 20v40" stroke="#FFE7A8" stroke-width="5"/>', 'hm')
    + path('M9 22c8 22 38 22 46 0 1 26-9 32-23 32S8 48 9 22Z', 'none'),
    'Coconut': disc(30, 38, 20, '#A5673A')
    + flat('M50 38a20 20 0 0 1-39 6c9 6 27 7 39-6Z', '#7A4825', 0.6)
    + oval(30, 25, 15, 7, WHITE, 2.6)
    + oval(30, 25, 10, 4, SKY, 0)
    + line('M36 25 47 7l8 2', RED, 4.500)
    + path('M12 23c-6-2-8-7-6-11 5 0 9 4 9 9Z', PINK, 2.4)
    + glint('M15 40c1 4 3 7 6 9', 2.8),
    'Tracks': paw(20, 42, 0.62, WOOD, 2.4) + paw(45, 21, 0.62, WOOD, 2.4),
    'Ghost': path('M12 56V30C12 17 20 8 32 8s20 9 20 22v26l-6.700-5-6.600 5-6.700-5-6.700 5-6.600-5Z', WHITE)
    + flat('M52 30v26l-6.700-5-6.600 5-6.700-5c6-4 11-12 13-28 3 2 7 4 7 7Z', LILAC, 0.9)
    + disc(25, 28, 3, INK, 0)
    + disc(39, 28, 3, INK, 0)
    + oval(32, 37, 4, 5, INK, 0)
    + cheeks(32, 34, 13, 3)
    + glint('M18 27c1-5 4-9 8-11', 3),
    'Echo': line('M39 24c4 5 4 11 0 16M46 17c8 9.500 8 20.500 0 30M53 10c11 14 11 30 0 44', BLUE_DARK, 4)
    + disc(20, 32, 15, ORANGE)
    + disc(15, 28, 2.300, INK, 0)
    + disc(25, 28, 2.300, INK, 0)
    + oval(21, 37, 4.500, 5.500, INK, 0)
    + oval(21, 39.500, 3, 2.500, RED, 0),
    'MineCart': path('M20 26l-5-10 8-7 8 6 6-7 9 6-2 12Z', GRAPE)
    + path('M23 9l3 9-6 8M37 8l0 11 7 7', 'none', 2.2)
    + path('M6 25h52l-6 23H12Z', '#A8754A')
    + line('M9 34h46M20 26l2 21M44 26l-2 21', WOOD_DARK, 2.600)
    + path('M6 25h52l-6 23H12Z', 'none')
    + disc(20, 52, 6.500, GREY)
    + disc(44, 52, 6.500, GREY)
    + disc(20, 52, 1.800, INK, 0)
    + disc(44, 52, 1.800, INK, 0),
    # ------------------------------------------------ to keep
    'Postcard': group(
        box(5, 13, 54, 39, 4, '#FFFDF7')
        + path('M10 18h25v29H10Z', SKY, 2.2)
        + flat('M10 38c8-7 14 2 25-4v13H10Z', FERN)
        + disc(18, 25, 3.500, HONEY, 0)
        + path('M43 18h11v12H43Z', RED, 2.2)
        + paw(48.500, 24, 0.13, WHITE)
        + line('M42 37h12M42 43h8', '#C9AD8C', 2.6),
        -7,
    ),
    'Passport': box(12, 6, 40, 52, 6, BLUE)
    + flat('M12 6h7v52h-1a6 6 0 0 1-6-6Z', BLUE_DARK, 0.6)
    + box(12, 6, 40, 52, 6, 'none')
    + disc(34, 27, 11.500, HONEY, 2.600)
    + paw(34, 27.500, 0.29, INK)
    + line('M26 47h16', HONEY, 3.6),
    'QuestionSpot': path('M22 22c0-7 5-11 11-11s11 4 11 10c0 8-10 8-10 16', 'none', 7) + disc(34, 49, 4.500, INK, 0),
}


# A round bale, for the farm.
_BALE = 'M12 24c0-6 9-10 20-10s20 4 20 10v18c0 6-9 10-20 10s-20-4-20-10Z'
TRIP_STICKERS['HayBale'] = (
    path(_BALE, HONEY)
    + flat('M12 38v4c0 6 9 10 20 10s20-4 20-10v-4c-3 5-11 8-20 8s-17-3-20-8Z', '#E9A93A', 0.6)
    + path('M12 24c0-6 9-10 20-10s20 4 20 10-9 10-20 10-20-4-20-10Z', '#FFE08A')
    + line('M24 24c0-3 4-4.500 8-4.500s8 1.500 8 4.500-3.500 4.500-7 4.500-4-1-4-2.500', '#E09A2B', 2.6)
    + line('M18 39v6M27 42v6M37 42v6M46 39v6', '#E09A2B', 2.6)
)


def recoloured(art, colors):
    text = str(art)
    for old, new in colors.items():
        text = text.replace(old, new)
    return raw(text)


# What a full passport earns.
TRIP_STICKERS['BackpackGold'] = recoloured(TRIP_STICKERS['Backpack'], {RED: '#FFCF4A', RED_DARK: '#E9A93A', '#FF97A3': '#FFE59A'})


def picture(name, size=192):
    svg = f'<svg xmlns="http://www.w3.org/2000/svg" width="64" height="64" viewBox="0 0 64 64">{TRIP_STICKERS[name]}</svg>'
    return Image.open(io.BytesIO(cairosvg.svg2png(bytestring=svg.encode(), output_width=size, output_height=size))).convert('RGBA')
