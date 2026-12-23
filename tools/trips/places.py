"""The nine places a pet can go, 600 x 420 each: soft flat backgrounds with cocoa-outlined things in front.

Every place is drawn without the things that come and go (a kite, the ducks, a boat). Those are pieces of their own in
`cards.py`, so the same background serves the place's page and all of its postcards.
"""

import math

from draw import *  # noqa: F401,F403
from draw import (BLUE, BLUE_DARK, CREAM, FERN, FERN_DARK, GRAPE, HONEY, HONEY_DARK, INK, ORANGE, OUTLINE, PINK, PINK_LIGHT, RED,  # noqa: F401
                  RED_DARK, SKY, TAN, TEAL_DARK, WOOD, WOOD_DARK)


def tree():
    crown = 'M34 214c-34-6-40-58-6-70-8-40 38-66 66-42 22-34 78-26 84 14 36 0 44 50 12 66 0 34-46 50-68 26-24 24-70 26-88 6Z'
    return (
        shape('M86 330c10-40 8-80 2-120h36c-6 40-6 80 6 120-14 8-30 8-44 0Z', WOOD)
        + line('M104 250c-2 20-1 40 2 56', WOOD_DARK, 4)
        + shape(crown, FERN)
        + clipped(crown, plain('M20 190c40 26 110 30 176-10v60H20Z', FERN_DARK, 0.55))
        + line(crown)
        + circle(80, 150, 9, RED, 3.6)
        + circle(140, 130, 9, RED, 3.6)
        + circle(120, 186, 9, RED, 3.6)
        + line('M52 136c4-12 12-20 22-23', '#FFF', 5, 0.75)
    )


def lily_pad(x, y, scale=1, flower_on=False):
    bloom = shape('M0-4c-12-2-18-10-18-18 6 0 10 2 13 5 0-7 2-12 5-16 3 4 5 9 5 16 3-3 7-5 13-5 0 8-6 16-18 18Z', PINK, 3.6) + circle(0, -9, 3.4, HONEY)
    leaf = shape('M0 0 34-6C30-16 14-20 0-20-20-20-36-11-36 0s16 20 36 20c14 0 30-5 34-14Z', FERN, 4.2)
    return group(leaf + (bloom if flower_on else ''), x, y, scale)


def park():
    s = sky('#A9DBFF', '#EAF8FF') + sun(508, 70, 32) + cloud(120, 70, 0.9) + cloud(330, 48, 0.62, 0.9)
    s += (
        bush(40, 232, 1.5, '#B9E5C2') + bush(170, 236, 1.2, '#A7DCB2') + bush(300, 232, 1.4, '#B9E5C2') + bush(430, 236, 1.25, '#A7DCB2') + bush(560, 232, 1.5, '#B9E5C2')
    )
    s += plain('M0 226c130-26 270-10 380-4s160-8 220-4v202H0Z', '#A5DC92') + plain('M0 300c140-34 330-20 600-52v172H0Z', '#8FD07D')
    s += plain('M360 420c-30-60 40-90 100-112s60-42 14-66l30-4c70 30 60 62-2 92s-70 50-34 90Z', '#FBE5BC') + plain(
        'M360 420c-30-60 40-90 100-112l8 4c-60 24-118 54-88 108Z', '#EFD09A', 0.7
    )
    s += tree()
    # bench
    s += line('M486 318v26M566 318v26', INK, 9) + box(474, 268, 104, 13, 6, TAN, OUTLINE) + box(474, 286, 104, 13, 6, TAN, OUTLINE) + box(466, 308, 120, 14, 7, WOOD, OUTLINE)
    s += (
        ''.join(
            flower(x, y, z, k)
            for x, y, z, k in (
                (30, 372, 6, '#FFF'),
                (196, 344, 5, '#FFF'),
                (232, 392, 6, PINK_LIGHT),
                (560, 384, 6, '#FFF'),
                (330, 284, 4, '#FFF'),
                (20, 300, 4, PINK_LIGHT),
            )
        )
        + tuft(170, 404, FERN_DARK)
        + tuft(540, 410, FERN_DARK, 0.8)
        + tuft(290, 330, FERN_DARK, 0.6)
    )
    return s


def farm():
    s = sky('#BFE6FF', '#FFF6DE') + sun(90, 76, 30) + cloud(250, 62, 0.8) + cloud(560, 50, 0.6, 0.9)
    s += plain('M0 214c120-40 220-30 320-14s200-10 280-24v244H0Z', '#F8E3A4') + ''.join(
        plain(f'M{x} 420 C{x+40} 330 {x+70} 270 {x2} 208l12 0C{x+110} 280 {x+90} 340 {x+60} 420Z', '#EFCF7C', 0.6)
        for x, x2 in ((-90, 150), (30, 230), (160, 310), (300, 390))
    )
    # windmill
    s += shape('M150 236l10-86h32l10 86Z', CREAM) + shape('M152 152c4-22 44-22 48 0Z', RED) + box(168, 204, 18, 32, 9, WOOD, 3.6)
    s += group(
        ''.join(group(box(4, -7, 54, 14, 3, '#FFFBF3', 3.6) + line('M20-7v14M36-7v14', INK, 2.4), 0, 0, 1, a) for a in (20, 110, 200, 290)) + circle(0, 0, 7, HONEY, 3.6),
        176,
        150,
    )
    # barn
    s += (
        shape('M418 268V160l64-52 64 52v108Z', RED)
        + plain('M420 238h124v28H420Z', RED_DARK, 0.45)
        + shape('M402 170l80-66 80 66-12 14-68-56-68 56Z', WOOD_DARK)
        + circle(482, 166, 14, CREAM, OUTLINE)
        + line('M482 152v28M468 166h28', INK, 3)
    )
    s += box(452, 200, 60, 68, 3, CREAM, OUTLINE) + line('M452 200l60 68M512 200l-60 68', RED_DARK, 6) + box(452, 200, 60, 68, 3, 'none', OUTLINE)
    s += plain('M0 268c200-18 400-14 600-4v156H0Z', '#BCE08C') + plain('M0 330c180-26 420-20 600-6v96H0Z', '#A3D477')
    # fence
    s += (
        ''.join(shape(f'M{x} 316v-52l9-11 9 11v52Z', CREAM, 4) for x in (8, 60, 112, 164, 216, 378, 430, 482, 534, 580))
        + box(-10, 274, 242, 11, 4, CREAM, 4)
        + box(-10, 296, 242, 11, 4, CREAM, 4)
        + box(370, 274, 250, 11, 4, CREAM, 4)
        + box(370, 296, 250, 11, 4, CREAM, 4)
    )
    # hay
    s += (
        shape('M34 388V336a50 18 0 0 1 100 0v52Z', HONEY)
        + ellipse(84, 336, 50, 18, '#FFE08A', OUTLINE)
        + line('M84 336c-8-10-28-4-24 4s34 10 48 2-6-18-24-18', HONEY_DARK, 3.6)
        + line('M46 360l6 14M66 366l4 14M100 366l-2 14M120 358l-4 14', HONEY_DARK, 3.6)
    )
    s += (
        sticker('Chick', 520, 392, 1.0)
        + sticker('Chick', 566, 402, 0.78)
        + sticker('Chick', 480, 404, 0.7, 0, True)
        + tuft(180, 404, '#6FB04E', 0.9)
        + tuft(400, 396, '#6FB04E', 0.8)
        + flower(214, 372, 5)
        + flower(30, 404, 5, PINK_LIGHT)
    )
    return s


def mountain():
    s = sky('#93CBFA', '#E6F4FF') + cloud(96, 84, 0.75, 0.9) + cloud(520, 130, 0.6, 0.85)
    s += plain('M330 300 470 96l150 204Z', '#A9C9EE') + plain('M470 96l42 57-20 10-20-12-22 14-14-12Z', '#FFF')
    s += (
        plain('M20 310 236 40l226 270Z', '#86AFE2')
        + plain('M236 40l226 270H300C330 210 290 120 236 40Z', '#6E9AD3', 0.8)
        + plain('M236 40l62 74-20 22-28-20-26 28-26-24-22 14-10-14Z', '#FFF')
        + plain('M236 40l62 74-20 22-14-10c2-30-10-62-28-86Z', '#D9E8F9')
    )
    # cable car
    s += (
        line('M600 70 330 150', INK, 3)
        + line('M486 104v20', INK, 4)
        + box(456, 124, 62, 44, 12, RED, OUTLINE)
        + box(464, 132, 20, 16, 4, SKY, 3.4)
        + box(490, 132, 20, 16, 4, SKY, 3.4)
    )

    def pine(x, y, k):
        t = shape('M-7 0h14v-20H-7Z', WOOD) + ''.join(
            shape(f'M0 {-a-58} {b} {-a}H{-b}Z', '#4FA58C') + plain(f'M0 {-a-52}l{b*.45} 26c-6 4-10-2-14 2s-10-2-14 0Z', '#FFF') for a, b in ((16, 46), (48, 38), (78, 29))
        )
        return group(t, x, y, k)

    s += pine(48, 318, 1.05) + pine(122, 304, 0.82) + pine(566, 310, 1.05) + pine(500, 298, 0.74)
    s += (
        plain('M0 296c120-24 240 12 340 2s180-30 260-10v132H0Z', '#F6FAFF')
        + plain('M0 340c160-26 260 18 380 2s160-16 220-8v86H0Z', '#E2EEFB')
        + plain('M0 386c200-20 380 10 600-10v44H0Z', '#D3E4F7')
    )
    s += ''.join(
        circle(x, y, z, '#FFF', 0, 0.95)
        for x, y, z in (
            (60, 30, 4),
            (150, 120, 3.4),
            (330, 40, 4),
            (420, 60, 3),
            (560, 30, 4),
            (30, 190, 3.4),
            (190, 210, 3),
            (400, 210, 3.6),
            (330, 240, 3),
            (560, 220, 3),
            (110, 250, 3),
            (450, 30, 3),
        )
    )
    return s


def pond():
    s = sky('#BDE8FF', '#F1FBEE') + sun(300, 62, 26) + cloud(120, 66, 0.7) + cloud(500, 72, 0.82)
    s += (
        bush(60, 186, 1.6, '#BFE8C6')
        + bush(210, 184, 1.3, '#AEDFB8')
        + bush(390, 184, 1.5, '#BFE8C6')
        + bush(560, 186, 1.5, '#AEDFB8')
        + plain('M0 176c200-14 400-14 600 0v244H0Z', '#A8DC95')
    )
    s += (
        ellipse(320, 276, 292, 92, '#7FD08C')
        + ellipse(320, 272, 282, 84, '#8CD0F7')
        + ellipse(320, 264, 262, 70, '#A6DDFB')
        + ''.join(line(d, '#FFF', 4, 0.8) for d in ('M130 262c16-6 32-6 48 0', 'M430 236c14-5 28-5 42 0', 'M250 226c12-4 24-4 36 0', 'M470 296c14-5 28-5 42 0'))
    )

    s += lily_pad(150, 300, 0.95, True) + lily_pad(222, 326, 0.7)

    def reed(x, y, h_, t):
        return group(line(f'M0 0V{-h_}', INK, 9) + line(f'M0 0V{-h_}', FERN_DARK, 3.6) + shape(f'M-7 {-h_+2}c0-10 14-10 14 0v26c0 10-14 10-14 0Z', WOOD), x, y, 1, t)

    s += (
        reed(28, 392, 150, -6)
        + reed(58, 398, 184, 2)
        + reed(88, 396, 128, 9)
        + shape('M70 398c-6-50 0-84 26-110 6 40 0 80-14 112Z', FERN)
        + shape('M20 400c-14-36-14-64-4-92 14 28 18 58 14 92Z', FERN)
        + reed(566, 390, 142, 6)
        + reed(540, 396, 108, -6)
        + shape('M580 398c4-40 0-66-16-90-8 34-6 62 4 90Z', FERN)
    )
    return s


def seaside():
    s = sky('#A7DCFF', '#FFF3DA') + sun(470, 72, 32) + cloud(110, 62, 0.8) + cloud(330, 86, 0.55, 0.9)
    s += (
        box(0, 150, 600, 120, 0, '#6FC4EE')
        + plain('M0 186c100-10 200 8 300 0s200-8 300 2v70H0Z', '#8AD2F4')
        + ''.join(
            line(d, '#FFF', 4, 0.8)
            for d in ('M50 174c14-6 28-6 42 0', 'M330 168c12-5 24-5 36 0', 'M500 178c14-6 28-6 42 0', 'M400 206c14-6 28-6 42 0', 'M220 204c14-6 28-6 42 0')
        )
    )
    s += (
        plain('M0 246c80-16 150 8 240-2s170-20 360-4v180H0Z', '#FFFDF4')
        + plain('M0 256c80-14 150 8 240-2s170-18 360-2v168H0Z', '#FBE0A8')
        + plain('M0 336c160-20 380-18 600-4v88H0Z', '#F6D08B')
    )
    # umbrella
    s += line('M112 372 84 176', INK, 10) + line('M112 370 85 180', CREAM, 4)
    dome = 'M-8 232C0 160 48 122 92 124s88 40 96 100c-14-12-30-12-42 0-10-12-28-14-42-2-10-12-30-10-42 4-16-10-40-8-70 6Z'
    s += group(
        shape(dome, '#FFF9EC')
        + clipped(dome, plain('M88 120C50 140 30 180 30 232l34 0c0-40 8-80 24-112ZM96 120c22 30 36 70 40 110l54 4c-8-60-46-110-94-114Z', RED))
        + line(dome)
        + circle(86, 120, 6, HONEY, 3.6),
        0,
        0,
        1,
        -4,
    )
    # sandcastle
    s += (
        shape('M438 384v-66h16v-12h14v12h18v-12h14v12h18v-12h14v12h16v66Z', '#F2C67C')
        + plain('M440 362h106v20H440Z', '#DDA85A', 0.6)
        + shape('M470 306v-42h12v-9h11v9h12v42Z', '#F2C67C')
        + shape('M478 384v-20c0-18 28-18 28 0v20Z', WOOD_DARK)
        + line('M488 254v-32', INK, 4)
        + shape('M489 222l26 9-26 10Z', RED, 3.8)
    )
    s += (
        group(shape('M0-20 6-7 20-5 9 5 13 19 0 12-13 19-9 5-20-5-6-7Z', ORANGE, 3.8), 236, 392, 0.9, 12)
        + sticker('Shell', 330, 410, 0.62, -14)
    )
    s += (
        ''.join(circle(x, y, 2.6, '#E0B265') for x, y in ((60, 392), (150, 404), (300, 404), (340, 372), (190, 352), (420, 398)))
        + line('M400 60c8-8 16-8 20 0 4-8 12-8 20 0', INK, 3.4)
        + line('M204 60c6-6 12-6 15 0 3-6 9-6 15 0', INK, 3)
    )
    return s


def island():
    s = (
        sky('#FFB98F', '#FFF0CC', '#FFD9A0')
        + circle(300, 196, 120, '#FFE9A8', 0, 0.6)
        + circle(300, 196, 86, '#FFF3C4', 0, 0.8)
        + circle(300, 196, 56, '#FFD257')
        + cloud(110, 80, 0.8, 0.75)
        + cloud(500, 64, 0.7, 0.75)
    )
    s += (
        box(0, 196, 600, 120, 0, '#57C4C4')
        + plain('M0 226c100-10 200 8 300 0s200-8 300 2v80H0Z', '#76D6D0')
        + ''.join(plain(f'M{300-w} {y}h{2*w}c4 0 4 7 0 7h{-2*w}c-4 0-4-7 0-7Z', '#FFE9A8', 0.9) for w, y in ((52, 206), (38, 222), (24, 238)))
        + ''.join(line(d, '#FFF', 4, 0.7) for d in ('M60 232c14-6 28-6 42 0', 'M470 222c14-6 28-6 42 0', 'M150 262c14-6 28-6 42 0'))
    )
    s += (
        plain('M-20 420c10-90 140-132 320-132s310 42 320 132Z', '#FFFDF2')
        + plain('M-20 420c14-84 146-122 320-122s306 38 320 122Z', '#FBE0A8')
        + plain('M0 420c60-50 180-66 300-66s240 16 300 66Z', '#F6D08B')
    )

    def frond(a, l, k=1):
        return group(
            shape(
                f'M0 0C{l*.3} {-l*.34} {l*.8} {-l*.3} {l} {l*.12}c{-l*.14} {-l*.06} {-l*.24} {-l*.06} {-l*.3} 0-{l*.06} {-l*.08} {-l*.18} {-l*.08} {-l*.24} 0C{l*.36} {l*.0} {l*.16} {l*.02} 0 0Z',
                FERN if k else FERN_DARK,
            ),
            0,
            0,
            1,
            a,
        )

    def palm(x, y, k, bend):
        tr = f'M-14 0C{-14+bend*.2} -80 {bend*.5-10} -150 {bend-9} -206l18 4C{bend*.6+12} -140 {bend*.3+14} -70 16 0Z'
        t = shape(tr, WOOD) + clipped(tr, ''.join(line(f'M{-40+bend*q} {-206*q}q30 14 70 0', WOOD_DARK, 4) for q in (0.12, 0.26, 0.4, 0.54, 0.68, 0.82))) + line(tr)
        t += group(
            frond(196, 100, 0)
            + frond(-14, 100, 0)
            + frond(150, 92)
            + frond(30, 92)
            + frond(-58, 86)
            + frond(238, 86)
            + circle(-9, 8, 9, '#A5673A', 3.8)
            + circle(10, 9, 9, '#A5673A', 3.8),
            bend,
            -208,
            1,
        )
        return group(t, x, y, k)

    s += palm(74, 372, 1.12, 46) + palm(546, 366, 0.95, -40)
    s += (
        group(shape('M0-20 6-7 20-5 9 5 13 19 0 12-13 19-9 5-20-5-6-7Z', RED, 3.8), 150, 396, 0.8, -10)
        + flower(214, 388, 6, PINK)
        + flower(404, 372, 5, PINK)
        + ''.join(circle(x, y, 2.6, '#E0B265') for x, y in ((120, 404), (260, 404), (360, 398), (320, 372), (430, 406)))
    )
    return s


def wood():
    s = sky('#2E6E66', '#6DB08C') + glow(320, 210, 210, '#C9F0B0')
    s += ''.join(plain(f'M{x} 0h{w_}l{w_*.25} 330h{-w_*1.5}Z', '#3B7F72', 0.75) for x, w_ in ((20, 26), (150, 20), (236, 16), (400, 18), (470, 24), (572, 24)))
    s += plain('M0 0h600v64c-30 26-60 4-80 14-30 24-70 8-90-4-30 30-80 18-100 0-30 24-80 20-104 0-26 24-70 18-90 2-40 26-100 20-136 0Z', '#245A54')
    s += (
        plain('M0 292c150-26 420-22 600-2v130H0Z', '#4E9A6A')
        + plain('M0 348c170-24 420-20 600-4v76H0Z', '#3E8759')
        + plain('M236 420c10-50 40-80 74-118h26c-20 44-10 80 34 118Z', '#D9C48E', 0.85)
    )
    # home tree
    tr = 'M20 366c26-30 30-60 28-116C46 180 40 100 30 0h134c-10 90-12 170-8 244 2 50 10 90 36 122-40 16-132 16-172 0Z'
    s += (
        shape(tr, '#A5744A')
        + clipped(tr, plain('M130 0h50v380h-20c-30-90-36-240-30-380Z', '#7C5233', 0.6) + line('M64 40c4 50 8 90 6 130M112 20c0 50-4 80-2 120', '#7C5233', 5, 0.8))
        + line(tr)
    )
    s += (
        shape('M72 356v-64c0-40 56-40 56 0v64Z', RED)
        + circle(100, 300, 9, SKY, 3.8)
        + circle(118, 330, 4, HONEY, 2.6)
        + circle(102, 196, 22, '#FFE58A', OUTLINE)
        + line('M102 174v44M80 196h44', INK, 3.6)
        + shape('M62 254c10-16 68-16 80 0Z', FERN, OUTLINE)
    )
    # right tree with a lantern
    tr2 = 'M470 364c18-60 20-200 8-364h84c-10 140 0 290 26 364-34 14-90 14-118 0Z'
    s += (
        shape(tr2, '#94663F')
        + clipped(tr2, plain('M536 0h50v380h-20c-24-110-36-240-30-380Z', '#6E4729', 0.6))
        + line(tr2)
        + line('M480 120c-30-8-60-8-86 6', INK, 17)
        + line('M482 120c-32-8-62-8-88 6', '#94663F', 8.4)
        + line('M400 126v18', INK, 4)
        + glow(400, 176, 70, '#FFE58A')
    )
    s += (
        shape('M384 150c3-10 29-10 32 0Z', TEAL_DARK, 4)
        + box(382, 150, 36, 38, 6, '#FFF3B8', 4)
        + plain('M400 182c-12 0-12-14 0-24 12 10 12 24 0 24Z', ORANGE)
        + box(378, 186, 44, 10, 4, TEAL_DARK, 4)
    )

    def mush(x, y, k, cap=RED):
        d = 'M-34-26c0-26 20-38 34-38s34 12 34 38c0 6-68 6-68 0Z'
        return group(
            shape('M-13-26c2 12 0 18-5 26 10 6 26 6 36 0-5-8-7-14-5-26Z', CREAM)
            + shape(d, cap)
            + clipped(d, circle(-14, -42, 8, CREAM) + circle(12, -48, 6, CREAM) + circle(24, -30, 7, CREAM))
            + line(d),
            x,
            y,
            k,
        )

    s += mush(214, 356, 0.72) + mush(246, 370, 0.46, ORANGE) + mush(446, 398, 0.95) + mush(494, 404, 0.6, '#FFB3C1')
    s += (
        ''.join(glow(x, y, 22, '#FFF3A0') + circle(x, y, 4, '#FFF7C4') for x, y in ((226, 130), (300, 96), (352, 170), (262, 214), (440, 232), (206, 270), (336, 252)))
        + tuft(24, 404, '#2C6B45')
        + tuft(560, 406, '#2C6B45')
        + tuft(330, 408, '#2C6B45', 0.7)
    )
    return s


def castle():
    s = (
        sky('#B49AF2', '#FFDDE6', '#E3C6F5')
        + circle(500, 74, 34, '#FFF6D6')
        + cloud(110, 96, 0.8, 0.7)
        + cloud(470, 150, 0.62, 0.7)
        + ''.join(spark(x, y, z, '#FFF6D6') for x, y, z in ((60, 40, 7), (200, 36, 6), (330, 28, 5), (420, 50, 6), (560, 110, 5), (150, 130, 5)))
    )
    s += plain('M0 250c120-40 220-20 300-24s200-20 300 10v184H0Z', '#A9D9A0')

    def tower(x, top, w_, roof, flag):
        return (
            shape(f'M{x} 262V{top}h{w_}v{262-top}Z', '#EDE7FA')
            + plain(f'M{x+w_*.62} 260V{top+3}h{w_*.36}v{257-top}Z', '#C9BDEB', 0.8)
            + shape(f'M{x-9} {top+2} {x+w_/2} {top-62} {x+w_+9} {top+2}Z', roof)
            + box(x + w_ / 2 - 7, top + 22, 14, 24, 7, '#FFE58A', 3.6)
            + line(f'M{x+w_/2} {top-62}v-24', INK, 4)
            + shape(f'M{x+w_/2+1} {top-86}l22 8-22 9Z', flag, 3.6)
        )

    s += tower(272, 120, 54, RED, HONEY)
    s += shape('M190 262V170h20v14h22v-14h24v14h22v-14h42v14h22v-14h24v14h22v-14h22v92Z', '#F6F1FF') + plain('M192 236h214v24H192Z', '#C9BDEB', 0.6)
    s += tower(158, 158, 46, GRAPE, RED) + tower(396, 158, 46, GRAPE, RED)
    s += (
        shape('M270 262v-30c0-34 58-34 58 0v30Z', WOOD_DARK)
        + line('M285 260v-46M299 260v-54M313 260v-46', INK, 3.4)
        + line('M206 206h26M364 206h26M220 222h20M350 222h24', '#C9BDEB', 5)
    )
    s += plain('M0 268c140-22 420-24 600-2v154H0Z', '#98D08C') + plain('M258 262h82l70 158H190Z', '#FBE5BC') + plain('M258 262h20l-52 158h-36Z', '#EFD09A', 0.7)
    s += plain('M0 340c70-14 140-16 206-14l-34 94H0ZM600 336c-70-12-130-12-196-10l24 94h172Z', '#84C278')

    def hedge(x, y, k):
        return group(
            shape('M-24 0v-18c-26-6-24-46 4-46 4-24 38-24 42 0 26 2 28 40 2 46V0Z', FERN)
            + plain('M-24-20c18 8 34 6 50 0v18h-50Z', FERN_DARK, 0.55)
            + line('M-24 0v-18c-26-6-24-46 4-46 4-24 38-24 42 0 26 2 28 40 2 46V0Z')
            + flower(-8, -42, 4, PINK_LIGHT)
            + flower(12, -28, 4, '#FFF'),
            x,
            y,
            k,
        )

    s += (
        hedge(72, 366, 1.15)
        + hedge(140, 338, 0.8)
        + hedge(528, 366, 1.15)
        + hedge(462, 338, 0.8)
        + flower(30, 396, 5)
        + flower(566, 398, 5, PINK_LIGHT)
        + tuft(120, 404, FERN_DARK, 0.8)
        + tuft(486, 406, FERN_DARK, 0.8)
    )
    return s


def cave():
    s = sky('#4A3A86', '#7B5BB8') + glow(310, 190, 230, '#D9A9FF')
    s += plain('M0 0h600v420h-56c20-60 16-110-10-150 26-60-20-126-74-146-60-34-230-40-300-4-60 26-98 90-72 150-30 40-30 90-8 150H0Z', '#2F2459') + plain(
        'M0 0h600v90c-30 10-34-20-50-22-14 40-30 46-40 0-20-4-26 26-36 26s-14-34-30-36c-14 0-14 52-30 52s-16-52-34-54-16 26-30 26-10-28-34-30-18 66-34 66-14-62-34-64-18 34-32 34-14-30-30-28-14 46-28 46-14-36-34-34S40 120 0 110Z',
        '#3B2D6C',
    )
    s += (
        plain('M0 330c160-26 430-24 600-2v92H0Z', '#5B489C')
        + plain('M0 366c160-22 430-20 600-2v56H0Z', '#4C3B87')
        + ellipse(318, 352, 150, 18, '#8FE3F2', 0, 0.55)
        + ellipse(318, 350, 110, 11, '#CFF7FF', 0, 0.55)
    )

    def cry(x, y, k, cols, t=0):
        def one(dx, h_, w_, tt, f, sh):
            d = f'M{-w_} 0 {-w_} {-h_*.72} 0 {-h_} {w_} {-h_*.72} {w_} 0Z'
            return group(
                shape(d, f)
                + plain(f'M2-{h_-6} {w_-2} {-h_*.71} {w_-2}-2 2-2Z', sh, 0.6)
                + line(f'M0 {-h_}V0', INK, 2.6, 0.45)
                + line(f'M{-w_*.45} {-h_*.68}V{-h_*.3}', '#FFF', 4.4, 0.8)
                + line(d),
                dx,
                0,
                1,
                tt,
            )

        a, b, c_ = cols
        return group(
            one(-34, 78, 13, -20, a[0], a[1])
            + one(36, 70, 13, 20, c_[0], c_[1])
            + one(0, 122, 18, 0, b[0], b[1])
            + one(-18, 54, 11, -9, c_[0], c_[1])
            + one(20, 48, 11, 10, a[0], a[1]),
            x,
            y,
            k,
            t,
        )

    A = ('#FF9FC4', '#E3609A')
    B = ('#8FE0F5', '#4DB4DA')
    C = ('#C9A6FF', '#9A72E8')
    D = ('#9DEBC8', '#55BF95')
    s += cry(96, 352, 1.16, (A, B, C), -3) + cry(516, 350, 1.22, (B, C, D), 3) + cry(398, 318, 0.52, (D, A, B)) + cry(214, 316, 0.5, (C, D, A))
    s += group(cry(0, 0, 0.6, (B, A, C)), 470, 60, 1, 176) + group(cry(0, 0, 0.5, (A, C, B)), 150, 54, 1, 184)
    s += ''.join(
        spark(x, y, z, k)
        for x, y, z, k in (
            (180, 150, 11, '#FFF'),
            (420, 170, 9, '#FFE9F5'),
            (300, 92, 8, '#FFF'),
            (246, 236, 7, '#D7FBFF'),
            (372, 240, 8, '#FFF'),
            (560, 190, 8, '#FFF'),
            (44, 190, 8, '#FFF'),
        )
    )
    s += ''.join(
        circle(x, y, z, k, 0) for x, y, z, k in ((330, 400, 5, '#6E59B4'), (420, 404, 7, '#6E59B4'), (560, 400, 6, '#6E59B4'))
    )
    return s
