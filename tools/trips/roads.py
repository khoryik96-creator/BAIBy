"""The three roads a pet can take, one for each toy, as two bands that repeat side by side while it walks: what is far away
with the sky above it, and the road itself with what stands beside it. The nearer band passes faster (RoadScene in the game).
"""

from draw import *  # noqa: F401,F403
from draw import (BLUE, FERN, FERN_DARK, HONEY, INK, ORANGE, PINK, RED, WOOD, _ids, box, bush, circle, clipped, cloud, flower, glow, group,  # noqa: F401
                  line, new_id, plain, shape, sticker, tuft)

# Both bands begin again after this many units. The far one starts 40 units above the hills, so there is sky enough.
WIDTH, FAR, NEAR = 780, 340, 400
# By the toy that leads there: over the meadow, along the water, through the deep wood.
SKIES = {'Ball': ('#A9DCFF', '#E0F4FF'), 'Bucket': ('#A9DCFF', '#E0F4FF'), 'Lantern': ('#2F6E63', '#499880')}
LEAVES = '#245A54'


def around(content):
    """What hangs over one edge comes back on the other."""
    return content + group(content, -WIDTH, 0) + group(content, WIDTH, 0)


# ---------------------------------------------------------------- far away
def far(toy):
    top, bottom = SKIES[toy]
    name = new_id('g')
    behind = (f'<defs><linearGradient id="{name}" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{top}"/>'
              f'<stop offset="1" stop-color="{bottom}"/></linearGradient></defs><rect width="{WIDTH}" height="{FAR}" fill="url(#{name})"/>')
    return behind + group(FAR_AWAY[toy](), 0, 40)


def hills():
    return (around(cloud(130, 40, .8) + cloud(420, 66, .62) + cloud(640, 30, .9) + bush(90, 170, 1.5, '#C3E9CB') + bush(300, 176, 1.2, '#B3E1BD')
                   + bush(520, 170, 1.6, '#C3E9CB') + bush(700, 176, 1.25, '#B3E1BD'))
            + plain('M0 200C130 120 250 120 390 176S650 236 780 200V300H0Z', '#B9E5C2') + plain('M0 224C160 260 260 176 420 190S640 260 780 224V300H0Z', '#A7DCB2'))


def sea():
    waves = ''.join(line(f'M{x} {y}c14-6 28-6 42 0', '#FFF', 4, .85) for x, y in ((60, 180), (230, 216), (400, 176), (560, 222), (690, 186)))
    boat = (shape('M196 172h84l-14 26h-56Z', RED) + line('M236 172V88', INK, 5) + shape('M242 92c30 16 40 44 38 72h-38Z', '#FFF9EC')
            + shape('M230 104c-18 14-26 36-26 60h26Z', HONEY))
    return (around(cloud(110, 46, .84) + cloud(420, 30, .66) + cloud(620, 72, .8)) + plain('M0 150H780V300H0Z', '#8AD2F4')
            + plain('M0 196c98-14 196 10 390 0s292-10 390 0v104H0Z', '#A6DDFB') + waves + group(boat, 270, -22, .94)
            + plain('M0 246c98-14 196 8 390 0s292-10 390 0v54H0Z', '#FFFDF4') + plain('M0 254c98-14 196 8 390 0s292-10 390 0v46H0Z', '#FBE0A8'))


def deep_wood():
    trunks = ''.join(plain(f'M{x} 0h{wide}l{wide * .25} 300h{-wide * 1.5}Z', '#3B7F72', .8)
                     for x, wide in ((40, 30), (150, 20), (260, 28), (380, 20), (500, 30), (610, 22), (710, 26)))
    return (trunks + plain('M0-40h780v110c-30 26-60 4-80 14-30 24-70 8-90-4-30 30-80 18-100 0-30 24-80 20-104 0-26 24-70 18-90 2-40 26-100 20-136 0-40 24-100 20-180-12Z', LEAVES)
            + plain('M0 232c130-22 260 14 390 0s260-20 390 0v68H0Z', '#4E9A6A'))


FAR_AWAY = {'Ball': hills, 'Bucket': sea, 'Lantern': deep_wood}


# ---------------------------------------------------------------- beside the road
def near(toy):
    beside, ground, edge = BESIDE[toy]
    return (plain('M0 232c130-10 260 8 390 0s260-8 390 0v170H0Z', ground) + around(beside()) + box(0, 262, WIDTH, 86, 0, '#FBE5BC')
            + line('M-10 262H790M-10 348H790', INK, 4) + ''.join(box(x, 302, 42, 7, 3.5, '#EFC98A') for x in range(18, WIDTH, 78))
            + plain(f'M0 350h{WIDTH}v52H0Z', edge))


def tree_and_fence():
    planks = ''.join(shape(f'M{x} 240v-46l8-10 8 10v46Z', '#FFF6E4', 4) for x in (430, 474, 518, 562))
    return (shape('M118 236c6-30 6-56 2-84h28c-4 28-4 54 4 84Z', WOOD)
            + shape('M76 160c-26-6-30-46-4-54-6-32 30-52 52-32 18-28 64-20 66 12 30 0 36 40 10 54 0 28-38 40-56 20-18 20-56 20-68 0Z', FERN)
            + planks + box(416, 202, 176, 10, 4, '#FFF6E4', 4) + box(416, 220, 176, 10, 4, '#FFF6E4', 4) + tuft(330, 240, FERN_DARK, .9)
            + flower(270, 226, 6, '#FFF') + flower(380, 232, 5, PINK) + flower(640, 230, 6, '#FFF') + tuft(700, 240, FERN_DARK, .8))


def beach():
    castle = (shape('M438 240v-34h9v-7h8v7h10v-7h8v7h10v-7h8v7h9v34Z', '#F2C67C') + line('M469 199v-22', INK, 3.6) + shape('M470 178l17 6-17 7Z', RED, 3.2))
    parasol = (line('M160 240 146 122', INK, 9) + line('M160 238 147 126', '#FFF6E4', 3.6)
               + shape('M84 158c4-40 30-62 58-60s54 24 58 58c-8-8-18-8-26 0-6-8-18-8-26-1-6-8-18-6-26 2-10-6-24-5-38 1Z', RED))
    starfish = shape('M0-20 6-7 20-5 9 5 13 19 0 12-13 19-9 5-20-5-6-7Z', ORANGE, 3.8)
    return castle + parasol + sticker('Shell', 300, 236, .62, -10) + group(starfish, 610, 224, .8, 14) + sticker('Bucket', 352, 240, .8) + sticker('Shell', 716, 238, .5, 14)


def mushroom(x, y, scale, cap=RED):
    d = 'M-34-26c0-26 20-38 34-38s34 12 34 38c0 6-68 6-68 0Z'
    spots = circle(-14, -42, 8, '#FFF6E4') + circle(12, -48, 6, '#FFF6E4') + circle(24, -30, 7, '#FFF6E4')
    return group(shape('M-13-26c2 12 0 18-5 26 10 6 26 6 36 0-5-8-7-14-5-26Z', '#FFF6E4') + shape(d, cap) + clipped(d, spots) + line(d), x, y, scale)


def lantern_path():
    house = (shape('M92 240c14-50 12-150 4-240h62c-6 90-6 190 14 240-24 10-60 10-80 0Z', '#A5744A') + shape('M112 236v-34c0-22 30-22 30 0v34Z', RED, 4)
             + circle(136, 222, 2.6, HONEY, 2) + circle(126, 160, 12, '#FFE58A', 4)
             + plain('M40-4h172v44c-16 22-38 14-48 2-10 26-44 26-58 4-14 18-46 14-50-10-10 0-16-6-16-14Z', LEAVES))
    fireflies = ''.join(glow(x, y, 20, '#FFF3A0') + circle(x, y, 4, '#FFF7C4') for x, y in ((230, 90), (380, 130), (470, 60), (560, 120), (690, 80)))
    lamp = (line('M520 240V120M520 124h36', INK, 8) + line('M520 238V122M521 124h34', WOOD, 3) + line('M552 128v10', INK, 3) + glow(552, 160, 40, '#FFE58A')
            + box(540, 142, 24, 28, 5, '#FFF3B8', 3.6) + plain('M552 166c-8 0-8-9 0-16 8 7 8 16 0 16Z', ORANGE))
    return (house + mushroom(300, 240, .9) + mushroom(340, 242, .58, ORANGE) + mushroom(640, 240, .8, '#FFB3C1') + tuft(420, 240, '#2C6B45')
            + tuft(720, 240, '#2C6B45', .8) + fireflies + lamp)


BESIDE = {'Ball': (tree_and_fence, '#A5DC92', '#8FD07D'), 'Bucket': (beach, '#FBE0A8', '#F6D08B'), 'Lantern': (lantern_path, '#4E9A6A', '#3E8759')}
TOYS = tuple(BESIDE)
