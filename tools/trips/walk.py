"""The walk a cat or a dog goes on with the player (docs/walks.md): the path, as a band that repeats while the pet trots along,
and the bathroom it is washed in when it comes home, with the back and the front of its tub.
"""

from draw import *  # noqa: F401,F403
from draw import (BLUE, FERN, FERN_DARK, HONEY, INK, ORANGE, PINK, RED, WOOD, box, bush, circle, ellipse, flower, group, line,  # noqa: F401
                  plain, shape, sticker, tuft)

# The path's band: what grows behind it, the path itself (from PATH_TOP, PATH_HIGH units high) and the grass in front.
WIDTH, HEIGHT, PATH_TOP, PATH_HIGH = 780, 560, 190, 280
ROOM = (600, 1000)
TUB = (380, 210)


def around(content):
    return content + group(content, -WIDTH, 0) + group(content, WIDTH, 0)


def tree(x, scale, fill, dark, apples=()):
    return group(shape('M-14 0c6-30 6-60 2-92h26c-4 30-4 60 4 92Z', WOOD)
                 + shape('M-52-82c-28-6-32-50-4-58-6-34 32-54 54-34 18-30 66-22 68 12 32 0 38 42 10 56 0 30-40 42-58 22-18 20-58 22-70 2Z', fill)
                 + line('M-20-100c8 8 18 8 26 0M22-128c8 8 18 8 26 0', dark, 4)
                 + ''.join(circle(ax, ay, 7, RED, 3.6) for ax, ay in apples), x, 186, scale)


def behind():
    planks = ''.join(shape(f'M{x} 186v-44l8-9 8 9v44Z', '#FFF6E4', 4) for x in range(214, 380, 40))
    bench = (box(470, 128, 128, 15, 6, WOOD, 4) + box(470, 148, 128, 13, 6, WOOD, 4) + box(462, 166, 144, 12, 5, '#C98A4B', 4)
             + line('M482 178v16M586 178v16', INK, 8))
    lamp = (line('M690 188V66', INK, 9) + line('M690 186V68', '#7FA6B8', 3.4) + shape('M672 66l6-26h24l6 26Z', '#FFF0B8', 4) + box(670, 62, 40, 8, 4, '#7FA6B8', 3.6)
            + shape('M676 40c2-9 26-9 28 0Z', '#7FA6B8', 3.6))
    return (tree(90, .88, FERN, FERN_DARK, ((-30, -128), (10, -98), (44, -118))) + planks + box(200, 152, 196, 10, 4, '#FFF6E4', 4) + box(200, 170, 196, 10, 4, '#FFF6E4', 4)
            + bench + lamp + group(bush(0, 0, .78, '#9ADB8B'), 426, 190) + group(bush(0, 0, .6, '#7CC76C'), 744, 190)
            + flower(180, 180, 6, '#FFF') + flower(408, 184, 6, PINK) + flower(632, 180, 6, '#FFF') + tuft(160, 190, FERN_DARK, .9) + tuft(646, 190, FERN_DARK, .8))


def path():
    low = PATH_TOP + PATH_HIGH
    stones = ''.join(ellipse(x, y, rx, rx * .42, tone) for x, y, rx, tone in (
        (60, 236, 17, '#EBCF9F'), (190, 318, 13, '#EBCF9F'), (286, 246, 10, '#EBCF9F'), (350, 402, 19, '#E6C793'), (470, 300, 15, '#EBCF9F'),
        (560, 420, 12, '#E6C793'), (640, 248, 14, '#EBCF9F'), (720, 356, 18, '#E6C793'), (118, 426, 15, '#E6C793'), (420, 228, 9, '#EBCF9F')))
    marks = ''.join(f'<g opacity=".5">{group(ellipse(0, 0, 9, 6, tone) + "".join(circle(a, b, 3.4, tone) for a, b in ((-9, -9), (-3, -13), (4, -13), (10, -9))), x, y, .8, 78)}</g>'
                    for x, y, tone in ((232, 372, '#DDBB85'), (262, 354, '#DDBB85'), (292, 374, '#DDBB85'), (596, 336, '#DDBB85'), (626, 318, '#DDBB85')))
    return (box(0, PATH_TOP, WIDTH, PATH_HIGH, 0, '#F7E3BC') + box(0, PATH_TOP, WIDTH, 30, 0, '#EFD3A2') + stones + marks
            + line(f'M-10 {PATH_TOP}H790M-10 {low}H790', INK, 4.4))


def front():
    top = PATH_TOP + PATH_HIGH
    tufts = ''.join(tuft(x, top + 6, FERN_DARK, size) for x, size in ((40, 1), (210, .8), (330, 1.1), (520, .9), (690, 1)))
    return (plain(f'M0 {top}H{WIDTH}V{HEIGHT}H0Z', '#8FD07D') + plain(f'M0 {top + 46}c130-16 260 12 390 0s260-12 390 0V{HEIGHT}H0Z', '#7CC46B')
            + around(tufts) + flower(120, top + 34, 9, '#FFF') + flower(270, top + 60, 8, PINK) + flower(440, top + 30, 8, '#FFF')
            + flower(610, top + 56, 9, '#FFE58A') + flower(740, top + 32, 7, PINK))


def walk_path():
    return plain('M0 168c130-10 260 8 390 0s260-8 390 0v40H0Z', '#A5DC92') + around(behind()) + path() + front()


# ---------------------------------------------------------------- the bath
def wash_room():
    wide, high = ROOM
    floor = 690
    tiles = ''.join(line(f'M{x} 0V{floor}', '#C7E8F3', 3) for x in range(0, wide + 1, 75)) + ''.join(line(f'M0 {y}H{wide}', '#C7E8F3', 3) for y in range(40, floor, 75))
    band = box(0, 320, wide, 34, 0, '#BFE4F2') + ''.join(group(shape('M0 12C-9 4-14-1-14-7c0-8 9-10 14-3 5-7 14-5 14 3 0 6-5 11-14 19Z', '#FFF', 0), x, 336, .8) for x in range(38, wide, 75))
    shelf = (box(372, 196, 190, 14, 5, WOOD, 4.4) + box(392, 132, 34, 62, 9, PINK, 4) + box(400, 118, 18, 16, 4, '#FFF6E4', 4) + box(442, 146, 40, 48, 9, '#A6DDFB', 4)
             + box(453, 134, 18, 14, 4, '#FFF6E4', 4) + shape('M502 194v-38c0-9 40-9 40 0v38Z', '#FFF6E4', 4) + line('M510 168h24M510 180h24', '#9CCBE0', 4))
    duck = group(shape('M-28 16c-8-22 8-30 20-24-2-22 30-24 28 0 4 2 14 2 18-4 6 24-12 34-32 34-16 0-30 0-34-6Z', '#FFD95A') + circle(6, -12, 3.2, INK) + shape('M18-12l14 2-12 7Z', ORANGE, 3.4), 92, 182, 1)
    shelf2 = box(40, 196, 110, 14, 5, WOOD, 4.4)
    towel = (line('M196 150h130', INK, 9) + line('M196 150h130', '#FFF6E4', 3.6) + shape('M214 152h92v84h-92Z', '#FFB3C1', 4.4) + line('M214 216h92', '#FFF', 6))
    mat = ellipse(300, 905, 230, 52, '#FFF1DC', 4.4) + ellipse(300, 903, 196, 39, '#FFD9E0')
    return (box(0, 0, wide, floor, 0, '#E3F5FC') + tiles + band + group(shelf2 + duck + towel + shelf, 0, 56) + box(0, floor, wide, high - floor, 0, '#CBE9F0')
            + ''.join(line(f'M{x} {floor}l{(x - 300) * .5:.0f} {high - floor}', '#B3DCE7', 3) for x in range(0, wide + 1, 75))
            + ''.join(line(f'M0 {y}H{wide}', '#B3DCE7', 3) for y in (742, 812, 904)) + line(f'M0 {floor}H{wide}', INK, 4) + mat)


def tub_back():
    return (shape('M14 62c0-26 352-26 352 0 0 30-352 30-352 0Z', '#CBE6F2', 5) + plain('M30 64c20-20 300-20 320 0-20 20-300 20-320 0Z', '#A9DCF3')
            + line('M70 62c16-6 32-6 48 0M210 58c16-6 32-6 48 0', '#FFF', 4, .9))


def tub_front():
    feet = shape('M70 176l-16 26h32l10-20Z', HONEY, 4.4) + shape('M310 176l16 26h-32l-10-20Z', HONEY, 4.4)
    return (feet + shape('M14 62c10 20 90 26 176 26s166-6 176-26c2 52-20 124-66 124H80C34 186 12 114 14 62Z', '#FFFDF8', 5)
            + plain('M28 116c10 40 26 60 54 60h216c28 0 44-20 54-60-60 22-264 22-324 0Z', '#E4EEF3') + line('M14 62c10 20 90 26 176 26s166-6 176-26', INK, 5)
            + group(shape('M0 15C-11 5-17-1-17-9c0-10 11-12 17-4 6-8 17-6 17 4 0 8-6 14-17 24Z', '#FFB3C1', 3.6), 190, 130, 1.1))


PICTURES = {
    'WalkPath': (walk_path, WIDTH, HEIGHT, 2, True),
    'WashRoom': (wash_room, *ROOM, 2, False),
    'WashTubBack': (tub_back, *TUB, 2, True), 'WashTubFront': (tub_front, *TUB, 2, True),
}
