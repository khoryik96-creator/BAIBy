"""What makes a lucky postcard lucky: one rare sight for each place (the seaside's is a whale)."""

import base64
import io
import math

import numpy as np
from PIL import Image

import places
from draw import *  # noqa: F401,F403
from draw import (BLUE, FERN, FERN_DARK, GRAPE, GRAPE_DARK, HEIGHT, HONEY, INK, ORANGE, OUTLINE, PINK, RED, WIDTH)  # noqa: F401


def note(x, y, scale=1, turn=0, color='#FFF', pair=False):
    """A note of music, white with a cocoa edge so it reads on any sky."""
    stem = 'M-9 12V-16L15-22V6' if pair else 'M-4 12V-20c6 4 14 6 14 16'
    heads = ellipse(-15, 13, 7, 5.4, color, 3.4, 1, -18) + (ellipse(9, 7, 7, 5.4, color, 3.4, 1, -18) if pair else '')
    if not pair:
        heads = ellipse(-10, 13, 7, 5.4, color, 3.4, 1, -18)
    return group(line(stem, INK, 9) + line(stem, color, 3.6) + heads, x, y, scale, turn)


def sleepy(x, y, scale=1):
    return ''.join(group(line('M-7-8H7L-7 8H7', '#FFF', 5.5), x + dx, y + dy, size * scale, -8) for dx, dy, size in ((0, 0, .8), (22, -26, 1.05), (50, -56, 1.35)))


# ---------------------------------------------------------------- the park: a rainbow that ends where the pet sits
def rainbow():
    cx, cy, across, up, band = 166, 396, 266, 322, 13.5
    arcs = ''
    for i, color in enumerate((RED, ORANGE, HONEY, FERN, BLUE, GRAPE)):
        rx, ry = across - band * (i + .5), up - band * (i + .5)
        arcs += f'<path d="M{cx - rx} {cy}A{rx} {ry} 0 0 1 {cx + rx} {cy}" fill="none" stroke="{color}" stroke-width="{band + .6}"/>'
    return f'<g opacity=".9">{arcs}</g>'


# ---------------------------------------------------------------- the farm: a foal on its feet for the first time
def foal():
    """Stands at 0, 0 and looks left."""
    coat, shade, dark = '#E9B47C', '#CF9458', '#8A5A33'

    def leg(d, hoof, far=False):
        return line(d, INK, 21) + line(d, shade if far else coat, 12) + line(hoof, INK, 21) + line(hoof, dark, 12)

    legs = (
        leg('M-20-62-12-8', 'M-12-9-12-7', True)
        + leg('M44-60 34-8', 'M34-9 34-7', True)
        + leg('M-34-62C-40-40-42-30-50-8', 'M-50-9-51-7')
        + leg('M56-66C70-44 60-30 70-8', 'M70-9 71-7')
    )
    tail = shape('M66-98c26-6 40 14 30 44-4 12-16 10-14-2 0-14-6-18-20-20Z', dark)
    body = 'M-44-104c18-14 84-18 108 2 16 14 12 44-6 50-28 8-76 8-94-2-16-10-18-40-8-50Z'
    neck = 'M-46-66c-8-20-14-44-12-72l46-8c0 20 10 32 22 42Z'
    head = 'M-98-158c-2-26 20-46 46-44 24 2 36 22 32 44-4 22-18 30-34 30-14 8-40 4-44-30Z'
    muzzle = 'M-112-150c0-14 16-22 30-14 12 8 12 28-2 34-14 4-28-4-28-20Z'
    ears = shape('M-44-198c-2-16 4-26 12-30 8 10 8 24 2 34Z', coat) + shape('M-68-198c-8-12-8-24-2-32 12 4 18 16 18 28Z', coat) + plain('M-66-204c-4-8-3-15 0-20 6 4 9 11 9 18Z', PINK)
    mane = shape('M-40-206c14-6 24 4 24 16 12 4 14 18 8 26 10 6 10 20 2 28 8 8 6 20-2 26-14-8-22-26-20-44-10-14-16-32-12-52Z', dark)
    face = (
        circle(-62, -160, 8, INK)
        + circle(-65, -163.5, 2.8, '#FFF')
        + circle(-103, -146, 2.6, INK)
        + line('M-104-136c6 5 12 5 18 1', INK, 3.4)
        + circle(-52, -142, 7, '#FF9AAE', 0, .75)
        + plain('M-82-196c10-4 18-4 24-2-4 12-14 22-24 26-4-8-4-16 0-24Z', '#FFF6E4', .95)
    )
    spots = ''.join(circle(x, y, r, '#FFF6E4', 0, .9) for x, y, r in ((26, -100, 4.5), (42, -92, 3.6), (30, -86, 3), (52, -104, 3)))
    whole = shape(body, coat) + shape(neck, coat) + plain(body, coat) + clipped(body, plain('M-60-62c40 14 90 12 136-6v30H-60Z', shade, .7) + spots)
    return (
        tail + legs + whole + plain('M-41-72c-6-18-11-38-11-56l38-6c2 18 10 28 18 36l-6 34Z', coat) + mane + ears + shape(head, coat)
        + shape(muzzle, '#FFE3C2') + face
    )


# ---------------------------------------------------------------- the mountain: northern lights over a night of its own
NIGHT = {
    '#93CBFA': '#1B2456', '#E6F4FF': '#4A62A8', '#A9C9EE': '#3B4F92', '#86AFE2': '#34488A', '#6E9AD3': '#293B78', '#D9E8F9': '#A9BCE8',
    '#4FA58C': '#2C5F78', '#F6FAFF': '#D5E2FA', '#E2EEFB': '#BCCDF1', '#D3E4F7': '#A3B8E6',
}


def mountain_night():
    day = places.mountain()
    for old, new in NIGHT.items():
        day = day.replace(old, new)
    # Clouds would hide the lights; the stars come out instead.
    skies, rest = day.split('</linearGradient></defs>', 1)
    ground = rest.index('<path d="M330 300 470 96')
    front = rest[ground:]
    back = rest[: rest.index('/>') + 2]
    stars = ''.join(spark(x, y, s, '#FFF6D6') for x, y, s in ((40, 44, 7), (118, 96, 5), (180, 26, 6), (322, 66, 5), (372, 24, 7), (560, 62, 6), (584, 150, 5), (20, 150, 5), (424, 88, 4), (70, 214, 4), (300, 120, 4)))
    return skies + '</linearGradient></defs>' + back + stars + aurora() + front


def aurora():
    """Three curtains of light. Each column is bright at its lower edge and fades upwards, which a flat shape cannot do."""
    light = np.zeros((HEIGHT, WIDTH, 4))
    rows = np.arange(HEIGHT)[:, None]
    for d, color, reach, strength in (
        ('M-20 128C60 70 150 156 250 102S430 46 620 110', (143, 240, 196), 88, .92),
        ('M-20 84C90 36 170 104 290 60S470 14 620 66', (201, 166, 255), 66, .8),
        ('M-20 190C120 150 210 196 330 150S500 104 620 158', (143, 224, 245), 58, .62),
    ):
        points = np.array(_along(d, 200))
        edge = np.interp(np.arange(WIDTH), points[:, 0], points[:, 1])
        folds = 1 + .16 * np.sin(np.arange(WIDTH) * .11) + .1 * np.sin(np.arange(WIDTH) * .31 + 1)
        above = edge - rows
        curtain = np.where(above >= 0, np.exp(-above / (reach * folds * .5)), np.exp(above / 3.2)) * strength
        kept = light[..., 3] * (1 - curtain)
        alpha = curtain + kept
        for k in range(3):
            light[..., k] = np.where(alpha > 0, (color[k] * curtain + light[..., k] * kept) / np.maximum(alpha, 1e-6), 0)
        light[..., 3] = alpha
    light[..., 3] *= 255
    data = io.BytesIO()
    Image.fromarray(np.clip(light + .5, 0, 255).astype(np.uint8), 'RGBA').save(data, 'PNG')
    return (f'<image x="0" y="0" width="{WIDTH}" height="{HEIGHT}" preserveAspectRatio="none" '
            f'href="data:image/png;base64,{base64.b64encode(data.getvalue()).decode()}"/>')


def _along(d, count):
    """Points along a curve written as M x y C … S …."""
    numbers = [float(n) for n in d.replace('M', ' ').replace('C', ' ').replace('S', ' ').replace('-', ' -').split()]
    start, c1, c2, end = numbers[:2], numbers[2:4], numbers[4:6], numbers[6:8]
    curves = [(start, c1, c2, end)]
    for i in range(8, len(numbers), 4):
        mirrored = [2 * end[0] - c2[0], 2 * end[1] - c2[1]]
        c2, last, end = numbers[i:i + 2], end, numbers[i + 2:i + 4]
        curves.append((last, mirrored, c2, end))
    out = []
    for i in range(count + 1):
        at = min(len(curves) - 1e-6, i / count * len(curves))
        a, b, c, e = curves[int(at)]
        t = at - int(at)
        out.append(tuple((1 - t) ** 3 * a[k] + 3 * (1 - t) ** 2 * t * b[k] + 3 * (1 - t) * t * t * c[k] + t ** 3 * e[k] for k in (0, 1)))
    return out


# ---------------------------------------------------------------- the pond: frogs that sing
def frog(x, y, scale=1, skin=FERN, dark=FERN_DARK, wide=1):
    """Sits on its own leaf, mouth open."""
    body = 'M-34 0c-8-20 2-44 34-44S42-20 34 0c-8 8-60 8-68 0Z'
    return group(
        ellipse(0, 4, 52, 11, FERN_DARK, 4.4) + ellipse(0, 1, 46, 7, '#A5DC92')
        + shape('M-30 2c-18 2-22-12-12-20 8 0 14 8 16 18ZM30 2c18 2 22-12 12-20-8 0-14 8-16 18Z', skin)
        + shape(body, skin) + clipped(body, plain('M-24 4c0-22 12-30 24-30s24 8 24 30Z', '#EAF7C8'))
        + line(body)
        + circle(-17, -44, 11, skin, OUTLINE) + circle(17, -44, 11, skin, OUTLINE) + plain('M-25-38c4-6 14-8 25-8s21 2 25 8c-6 6-44 6-50 0Z', skin)
        + circle(-17, -45, 5.4, INK) + circle(17, -45, 5.4, INK) + circle(-19, -47, 1.9, '#FFF') + circle(15, -47, 1.9, '#FFF')
        + shape(f'M{-12 * wide} -30c4-3 {24 * wide - 8}-3 {24 * wide} 0 1 14-6 20-{12 * wide} 20s-{12 * wide + 1}-6-{12 * wide}-20Z', '#7A2E3C', 3.6)
        + plain(f'M{-6 * wide} -14c3-5 {12 * wide - 6}-5 {12 * wide} 0-3 4-{12 * wide - 3} 4-{12 * wide} 0Z', RED)
        + circle(-28, -28, 4.6, '#FF9AAE', 0, .7) + circle(28, -28, 4.6, '#FF9AAE', 0, .7),
        x, y, scale)


# ---------------------------------------------------------------- the island: baby turtles on their way to the sea
def turtle(x, y, scale=1, turn=0, flip=False):
    """Crawls right."""
    shell = 'M-34 2c0-26 16-40 34-40s34 14 34 40c-8 8-60 8-68 0Z'
    skin, dark = '#A9DE8B', '#5FAE55'
    content = (
        shape('M22 6c10 2 20 8 22 16-10 4-22 0-28-10Z', skin, 4) + shape('M-24 6c-12 2-20 8-22 14 10 6 22 2 28-8Z', skin, 4) + shape('M-36 0c-8-2-12 0-16 5 6 4 12 4 18 0Z', skin, 3.6)
        + shape('M30-8c2-16 14-24 26-20 12 4 16 18 8 28-8 8-22 8-32 2Z', skin)
        + circle(54, -14, 4.4, INK) + circle(52.6, -15.8, 1.5, '#FFF') + line('M56-3c4 1 7 0 9-3', INK, 3) + circle(47, -5, 3.8, '#FF9AAE', 0, .75)
        + shape(shell, '#5DBB8A') + clipped(shell, plain('M-40-6c26 10 56 10 80 0v20h-80Z', '#3E9A6C', .6) + line('M0-40v34M-19-32l8 22M19-32l-8 22M-32-8c20 6 44 6 64 0', '#3E8E66', 3.4))
        + line(shell) + line('M-22-20c3-6 7-10 12-12', '#FFF', 4, .7)
    )
    return f'<g transform="translate({x} {y}) scale({-scale if flip else scale} {scale}) rotate({turn})">{content}</g>'


# ---------------------------------------------------------------- the wood: fireflies that fell for the lantern
def fireflies(cx=288, cy=112, scale=5.4, count=24):
    """A swarm in the shape of a heart, evenly spread along its edge and a little untidy."""
    heart_line = [(16 * math.sin(t) ** 3, -(13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t))) for t in (2 * math.pi * i / 720 for i in range(721))]
    walked = [0]
    for a, b in zip(heart_line, heart_line[1:]):
        walked.append(walked[-1] + math.dist(a, b))
    out = ''
    for i in range(count):
        x, y = (float(np.interp((i + .5) / count * walked[-1], walked, [p[k] for p in heart_line])) for k in (0, 1))
        x, y = round(cx + x * scale + 1.8 * math.sin(i * 2.7), 1), round(cy + y * scale + 1.8 * math.cos(i * 1.9), 1)
        size = 1 + .22 * math.sin(i * 1.3)
        out += glow(x, y, round(15 * size, 1), '#FFF08A') + circle(x, y, round(4.6 * size, 1), '#FFFDE8')
    strays = ((196, 236, .8), (384, 238, .9), (222, 288, .7), (352, 292, .75))
    return out + ''.join(glow(x, y, 15 * k, '#FFF08A') + circle(x, y, 4.4 * k, '#FFFDE8') for x, y, k in strays)


# ---------------------------------------------------------------- the castle: a dragon no bigger than a cushion
def dragon():
    """Sits at 0, 0 and looks left, in the middle of a sneeze."""
    skin, dark, belly = '#8FDCC0', '#4FB396', '#FFF3C8'
    body = 'M-30 0c-16-34-6-66 20-74 34-6 56 22 50 74-14 8-56 8-70 0Z'
    head = 'M-78-104c-4-26 18-50 46-50 30 0 48 24 46 50-2 24-22 38-46 38-18 0-24-4-34-10-10 0-12-18-12-28Z'
    wing = 'M20-56c10-34 36-46 62-40-10 8-10 14-8 22-12-2-18 4-18 14-10-4-20-2-26 10Z'
    return (
        shape('M34-6c30 6 52-8 48-34-1-8 10-8 12 2 6 34-24 56-62 44Z', skin) + shape('M80-40l6-18 14 10-4 12Z', HONEY, 4)
        + shape(wing, '#FF9AAE') + line('M24-50c14-16 30-28 50-38', INK, 3.4, .7)
        + shape(body, skin) + clipped(body, ellipse(-8, -18, 22, 36, belly) + line('M-34-32h50M-34-18h50M-34-4h50', '#EBD08C', 3)) + line(body)
        + ellipse(-22, 0, 16, 9, skin, OUTLINE) + ellipse(22, 0, 16, 9, skin, OUTLINE)
        + shape('M-60-140l-2-34 28 22ZM-18-148l12-32 16 34Z', HONEY, 4)
        + shape('M-4-138l32-14-6 22 24 0-12 20 18 6-24 16-30-10Z', dark, 4)
        + shape(head, skin) + plain('M-70-88c10 12 34 18 56 12 14-4 24-14 26-26 4 26-20 40-44 40-20 0-32-6-38-26Z', dark, .35)
        + line('M-52-112l14 7-14 7', INK, 5) + line('M4-114l-14 7 13 8', INK, 5)
        + circle(-70, -96, 2.8, INK) + circle(-58, -96, 2.8, INK) + shape('M-76-82c6-6 20-6 26 0 0 12-8 16-14 14-8 0-12-6-12-14Z', '#7A2E3C', 3.6)
        + circle(-36, -88, 7, '#FF9AAE', 0, .75) + circle(8, -90, 6, '#FF9AAE', 0, .75)
        + line('M-6-60c-8 4-16 4-24 0', INK, 3.6)
    )


def flame(x, y, scale=1, turn=0):
    return group(shape('M0 0C-14-16-34-20-62-14c12-8 10-14 2-22 16 2 22-2 26-12 8 10 18 12 28 22 8 8 10 18 6 26Z', ORANGE, 4.2) + plain('M-4-4c-10-10-24-14-40-13 8-6 8-10 4-15 10 2 14-1 17-6 6 8 12 9 17 16 5 6 5 12 2 18Z', HONEY), x, y, scale, turn)


# ---------------------------------------------------------------- the cave: a star, asleep
def sleeping_star():
    """Tucked in on a crystal cushion; stands at 0, 0."""
    blanket = 'M-66-6c4-30 26-44 60-44s60 14 66 44c-10 14-116 14-126 0Z'
    return (
        ellipse(0, 0, 84, 17, GRAPE_DARK, OUTLINE) + ellipse(0, -6, 76, 13, GRAPE)
        + group(star(0, 0, 58, HONEY, OUTLINE, 0, .66), 0, -62, 1, -10)
        + line('M-24-70c4 5 11 5 15 0M7-74c4 5 11 5 15 0', INK, 4.4) + line('M-4-60c2 3 6 3 8-1', INK, 3.6) + circle(-24, -57, 6, '#FF9AAE', 0, .8) + circle(22, -62, 6, '#FF9AAE', 0, .8)
        + shape(blanket, BLUE) + clipped(blanket, plain('M-70-14c40 14 100 14 140 0v24H-70Z', '#5AA6E0', .55) + ''.join(spark(x, y, s, '#FFF') for x, y, s in ((-36, -22, 9), (0, -30, 8), (36, -20, 9), (-14, -8, 6), (18, -6, 6)))) + line(blanket)
        + line('M-60-20c8-21 30-28 56-28s48 7 60 28', INK, 14) + line('M-60-20c8-21 30-28 56-28s48 7 60 28', '#FFF', 6.4)
        + group(shape('M-26 10C-20-14 0-30 26-26c-2 6-8 8-14 8 0 12-2 20-2 28Z', '#8F7BE8', 4.4) + box(-30, 6, 46, 12, 6, '#CDBFFF', 4) + circle(28, -26, 8, HONEY, 4), -16, -114, .92, -12)
    )
