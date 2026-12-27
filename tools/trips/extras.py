"""What pet trips need besides postcards: the bowl a fish travels in, the backpack, the big bag to pack, and the empty bed."""

from draw import *  # noqa: F401,F403
from draw import BLUE, BLUE_DARK, FERN, FERN_DARK, GREY, HONEY, INK, OUTLINE, PINK, RED, RED_DARK, WOOD, WOOD_DARK, paw  # noqa: F401

# ---------------------------------------------------------------- the travel bowl, 176 x 176, its wheels on the ground at 84, 170
BOWL = (176, 176)
# The fish's box inside it: middle and greatest size.
BOWL_ROOM = (84, 82, 112, 88)
_GLASS = 'M46 22C6 44 2 112 42 138H126C166 112 162 44 122 22Z'


def bowl_back():
    water = clipped(_GLASS, plain('M0 46c40-8 60 8 90 2s50-8 90 0v100H0Z', '#A6DDFB') + plain('M0 46c40-8 60 8 90 2s50-8 90 0v8c-40-8-60 6-90 0s-50-6-90 2Z', '#D8F1FF')
                    + ''.join(circle(x, 134, r, color) for x, r, color in ((56, 9, '#FFD9A0'), (72, 7, '#FFB3C1'), (88, 9, '#C9B2FF'), (105, 8, '#FFE58A'), (119, 7, '#A5DC92')))
                    + line('M124 130c-8-14 6-22-2-36M132 130c4-12-4-18 2-28', FERN_DARK, 5))
    return plain(_GLASS, '#EAF7FF', .85) + water + ellipse(84, 22, 40, 8, '#D8F1FF', OUTLINE)


def bowl_front():
    return (plain(_GLASS, '#CFEFFF', .16) + shape(_GLASS, 'none') + line('M44 22c0 11 80 11 80 0', '#FFF', 9)
            + line('M44 22a40 8 0 0 0 80 0', INK, OUTLINE) + line('M26 66c-4 16-2 32 6 46', '#FFF', 7, .9) + line('M36 48c2-4 5-7 9-10', '#FFF', 7, .9)
            + line('M146 142c14-2 18-12 20-26', INK, 5) + circle(167, 112, 6.5, HONEY, 4)
            + box(18, 134, 132, 20, 8, RED, OUTLINE) + plain('M22 146h124v2a6 6 0 0 1-6 6H28a6 6 0 0 1-6-6Z', RED_DARK, .5) + box(18, 134, 132, 20, 8, 'none', OUTLINE)
            + ''.join(circle(x, 158, 12, GREY, OUTLINE) + circle(x, 158, 3.6, INK) for x in (46, 122)))


# ---------------------------------------------------------------- the backpack on a pet's back (PetPack.cs), seen from the side
def pack():
    """Lies on the back at 0, 0."""
    return group(shape('M-40 30c-8-34 2-62 30-66 34-5 52 14 50 44-1 20-8 28-24 28h-34c-12 0-19 0-22-6Z', RED, 5.4)
                 + plain('M-38 12c22 8 52 10 78 2 0 14-8 21-24 21h-34c-12 0-20-5-20-23Z', RED_DARK, .55)
                 + shape('M-36-6c0-22 14-32 30-32 28-3 44 10 46 32-18 12-56 14-76 0Z', '#FF97A3', 5) + shape('M-7-2h15v16H-7Z', HONEY, 4)
                 + line('M-14-37c-2-14 20-16 20-2', INK, 6) + line('M-26-14c3-9 9-14 17-15', '#FFF', 5, .8), -2, -14, .98)


def strap():
    """Goes round the tummy, from 0, 0 on the back; what lies outside the pet is left out."""
    path = 'M0-8C-7 34-4 76 10 116C16 134 24 150 34 164'
    return line(path, INK, 17) + line(path, HONEY, 8)


PIECES = {'Pack': pack, 'Strap': strap}


# ---------------------------------------------------------------- the big open bag, 140 x 150: what is in it goes between both
def bag_back():
    return (shape('M14 70c0-30 22-46 56-46s56 16 56 46v34H14Z', RED_DARK, 4.2) + plain('M20 72c0-26 18-40 50-40s50 14 50 40v18H20Z', '#8E3142')
            + line('M50 26V18a20 14 0 0 1 40 0v8', INK, 6.4))


def bag_front():
    side = 'M10 74c20 12 100 12 120 0l4 52a18 18 0 0 1-18 18H24a18 18 0 0 1-18-18Z'
    return (shape(side, RED, 4.2) + clipped(side, plain('M0 120h140v30H0Z', RED_DARK, .55)) + line(side, INK, 4.2) + box(38, 96, 64, 34, 9, '#FF97A3', 3.6)
            + group(str(paw(32, 32, .36, '#FFF')), 38, 80) + line('M18 88c1 10 1 16 2 24', '#FFF', 4, .7) + box(60, 72, 20, 17, 5, HONEY, 3.4))


# ---------------------------------------------------------------- the empty bed, 260 x 140, and its sign, 160 x 130
def bed():
    return (ellipse(130, 118, 126, 18, INK, 0, .14) + shape('M18 66c0-40 46-58 112-58s112 18 112 58v28H18Z', BLUE_DARK, 4.4) + ellipse(130, 72, 86, 34, '#FFF6E4', 4.4)
            + ellipse(130, 78, 70, 23, '#F3DDB8', 0, .8)
            + shape('M8 70c0-12 14-18 26-12 18 22 56 32 96 32s78-10 96-32c12-6 26 0 26 12v22c0 24-50 34-122 34S8 116 8 92Z', BLUE, 4.4)
            + plain('M12 96c14 16 58 24 118 24s104-8 118-24c-2 18-50 27-118 27S14 114 12 96Z', BLUE_DARK, .55) + line('M18 72c2 8 6 12 12 15', '#FFF', 4.6, .8)
            + group(str(paw(32, 32, .42, '#FFF')), 98, 75))


def sign():
    return (line('M80 60v66', INK, 13) + line('M80 62v62', WOOD, 6) + box(6, 8, 148, 66, 12, '#FFF6E4', 4) + circle(18, 20, 2.6, WOOD_DARK)
            + circle(142, 20, 2.6, WOOD_DARK))


# name -> (drawing, width, height, how many pixels a unit takes)
PICTURES = {'BagBack': (bag_back, 140, 150, 3), 'BagFront': (bag_front, 140, 150, 3), 'Bed': (bed, 260, 140, 2.5), 'Sign': (sign, 160, 130, 2.5)}
