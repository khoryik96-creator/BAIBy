"""The postcards: for every place its four pictures, as layers behind and in front of the pet that sent them.

A postcard shows the household's own pet, whichever it is, so a picture is a place (`places.py`), named things standing in
it, and a spot for the pet. Dogs and cats use a side-view drawing of their own (`poses.py`); every other pet, and any dog or
cat without those drawings, uses its portrait, and a fish travels in its bowl. `build.py` packs the things and writes the
layers down for the game; `preview.py` shows them with any pet.

The fifth postcard of a place, best friends, is the friend's picture in a gold frame.
"""

import lucky
from draw import *  # noqa: F401,F403
from draw import (BLUE, FERN, FERN_DARK, GREY, HONEY, HONEY_DARK, INK, ORANGE, OUTLINE, PINK, RED, RED_DARK, WOOD, WOOD_DARK)  # noqa: F401
from places import lily_pad, tree
from poses import CAT, DOG

PLACES = ('Park', 'Farm', 'Mountain', 'Pond', 'Seaside', 'Island', 'Wood', 'Castle', 'Cave')
KINDS = ('First', 'Second', 'Friend', 'Lucky')


# ---------------------------------------------------------------- layers
class Thing:
    """A piece of the picture, drawn where it stands. `cut` is an SVG whose shape is cut out of it (something nearer)."""

    def __init__(self, name, content, cut=None):
        self.name, self.content, self.cut = name, content, cut


class Shade:
    """The soft shadow on the ground under a pet."""

    def __init__(self, x, y, width, strength=.16):
        self.values = (x, y, width, strength)


class Glow:
    def __init__(self, x, y, radius, color):
        self.values = (x, y, radius, color)


class Spot:
    """Where the pet stands: its feet at x, y, turned clockwise about them. `size` 1 is a pet's usual size on a postcard. `rim` is
    the edge of what stands in front of it: a pet too small to look over it is lifted until it does."""

    def __init__(self, x, y, size=1.0, turn=0, flip=False, rim=0):
        self.values = (x, y, size, turn, flip)
        self.rim = rim


def dog(pose, x, y, size=1.0, turn=0, flip=False, rim=0):
    spot = Spot(x, y, size, turn, flip, rim)
    spot.pose = DOG[pose]
    return spot


def cat(pose, x, y, size=1.0, turn=0, flip=False, rim=0):
    if pose == 'Sit':
        return still(x, y, size, turn, flip, rim)
    spot = Spot(x, y, size, turn, flip, rim)
    spot.pose = CAT[pose]
    return spot


def still(x, y, size=1.0, turn=0, flip=False, rim=0, asleep=False, crown=False):
    """The pet's portrait. It faces right as written; `flip` turns it round."""
    spot = Spot(x, y, size, turn, flip, rim)
    spot.asleep, spot.crown = asleep, crown
    return spot


class Only:
    """A thing that is there for some pets only: `who` names them, 'dog', 'cat' or 'still'."""

    def __init__(self, who, thing):
        self.who, self.thing = who.split(), thing


class Card:
    def __init__(self, dog, cat, still, behind=(), front=(), scene=None):
        self.pets = {'dog': dog, 'cat': cat, 'still': still}
        self.behind, self.front, self.scene = behind, front, scene

    def layers(self, who):
        """The picture from back to front, for one way of showing the pet."""
        for value in (*self.behind, self.pets[who], *self.front):
            if not isinstance(value, Only):
                yield value
            elif who in value.who:
                yield value.thing


class Friend:
    """The place's friend, already standing in the picture (friends/<name>.png): feet at x, y, `height` units tall, turned
    clockwise."""

    def __init__(self, name, x, y, height, flip=False, turn=0):
        self.name, self.values = name, (x, y, height, flip, turn)


def hearts(*spots):
    return Thing('Hearts', ''.join(heart(*spot) for spot in spots))


def sparkles(name, *spots):
    return Thing(name, ''.join(spark(*spot) for spot in spots))


# ---------------------------------------------------------------- things that come and go in a place
def _kite():
    sail = 'M0-46 32 0 0 52-32 0Z'
    bows = ((450, 182, FERN, 20), (449, 214, HONEY, -14), (446, 244, BLUE, 10))
    return (line('M446 156c-14 24 18 30 2 56s8 30-4 46', INK, 3)
            + group(shape(sail, PINK) + clipped(sail, plain('M0-46v98l-40-52Z', HONEY) + plain('M0 0 40 0 0 60Z', BLUE)) + line('M0-46V52M-32 0H32M0-46 32 0 0 52-32 0Z'), 438, 104, 1, 14)
            + ''.join(group(shape('M0 0-11-7v14ZM0 0 11-7v14Z', color, 3.2), x, y, .9, turn) for x, y, color, turn in bows))


def _jetty():
    return (line('M196 372v38M414 372v38', INK, 14) + shape('M172 384 214 334h192l42 50v16H172Z', WOOD) + plain('M174 386h272v12H174Z', WOOD_DARK, .6)
            + line('M248 334l-16 50M292 334l-6 50M334 334l6 50M372 334l18 50', WOOD_DARK, 3.4) + line('M172 384h276'))


def _ducks():
    return (sticker('Duck', 408, 254, 1.05) + sticker('Duck', 338, 244, .72) + sticker('Duck', 292, 240, .62)
            + ''.join(line(f'M{x - 18} {y}c12 5 24 5 36 0', '#FFF', 3.6, .85) for x, y in ((408, 258), (338, 247))))


def _boat():
    return group(shape('M196 172h84l-14 26h-56Z', RED) + line('M236 172V88', INK, 5) + shape('M242 92c30 16 40 44 38 72h-38Z', '#FFF9EC')
                 + shape('M230 104c-18 14-26 36-26 60h26Z', HONEY), 70, 6)


KITE = Thing('Kite', _kite())
SNOWMAN = Thing('Snowman', sticker('Snowman', 500, 392, 1.75))
JETTY = Thing('Jetty', _jetty())
DUCKS = Thing('Ducks', _ducks())
LILIES = Thing('Lilies', lily_pad(480, 270, .8, True) + lily_pad(420, 316, .72))
BOAT = Thing('Boat', _boat())
BUCKET = Thing('Bucket', sticker('Bucket', 404, 362, .92, -4))
COCONUT = Thing('Coconut', sticker('Coconut', 470, 398, 1.05))
CART = Thing('Cart', sticker('MineCart', 182, 410, 1.1) + line('M70 412h230', INK, 5))

# How each place looks on its own page and behind the halfway question.
USUAL = {'Park': (KITE,), 'Mountain': (SNOWMAN,), 'Pond': (JETTY, DUCKS, LILIES), 'Seaside': (BOAT, BUCKET), 'Island': (COCONUT,), 'Cave': (CART,)}


# ---------------------------------------------------------------- the bigger things
def _hay():
    pile = 'M150 408c-6-58 58-100 150-98 96-4 160 40 156 98 0 10-306 10-306 0Z'
    straws = ('M190 390l-14-30M236 380l-6-34M300 392l2-34M352 384l12-34M408 392l20-28M264 398l-18-20M330 402l22-20M214 352l-16-12M390 350l14-14')
    return shape(pile, HONEY) + clipped(pile, plain('M140 380c80 24 240 26 330-4v40H140Z', HONEY_DARK, .45) + line(straws, HONEY_DARK, 4)) + line(pile)


def _sledge():
    runners = 'M-120-8c-24-22-2-46 20-30M-96 24H112c28 0 32-26 14-34'
    return group(line(runners, INK, 8) + line('M-64 0v24M66 0v24', INK, 8) + box(-112, -22, 226, 24, 8, RED, 5) + box(-104, -6, 210, 7, 3, RED_DARK), 318, 372, 1, 7)


def _whale():
    fountain = 'M-20-62c0-16-10-24-22-24M-20-62c0-16 10-24 22-24M-20-60v-34'
    whale = (shape('M-104 6c-4-40 34-66 84-64 44 2 66 26 82 26 14 0 20-14 14-32 12 2 20 10 22 20 8-8 20-10 30-6-2 22-14 34-30 40-10 40-44 62-98 62-62 0-100-16-104-46Z', BLUE, 5)
             + plain('M-100 14c36 22 112 26 172 0-14 26-44 38-84 38-52 0-84-12-88-38Z', '#EAF6FF') + line('M-86 28c30 12 80 16 120 8M-70 40c26 8 60 10 88 6', '#A9CFEE', 3.4)
             + circle(-62, -6, 6, INK) + circle(-64, -8, 2, '#FFF') + line('M-86 10c6 6 14 8 24 6', INK, 4) + circle(-44, 6, 7, '#FF9AAE', 0, .7)
             + line(fountain, INK, 11) + line(fountain, '#CFEFFF', 5))
    return (group(whale, 372, 176, 1.02) + plain('M250 206c40-10 70 8 120 2s80-10 130 0v24H250Z', '#8AD2F4')
            + line('M252 208c40-12 70 6 118 0s80-10 128 0', '#FFF', 5, .95))


_CLOTH = 'M150 252c20 60 90 78 156 78s138-18 156-76c8 78-62 122-156 122S140 330 150 252Z'


def _hammock():
    stripes = ''.join(f'<path d="M{x} 250C{x + d} 300 {x + d} 340 {x + d * 2} 380" stroke="#FFE7A8" stroke-width="16" fill="none"/>'
                      for x, d in ((192, 12), (248, 6), (306, 0), (364, -6), (420, -12)))
    return shape(_CLOTH, ORANGE) + clipped(_CLOTH, stripes) + line(_CLOTH)


def _sleepy():
    return ''.join(group(line('M-7-8H7L-7 8H7', '#FFF', 5.5), x, y, k, -8) for x, y, k in ((396, 250, .9), (420, 222, 1.15), (452, 190, 1.45)))


def _pins():
    return ''.join(shape(f'M{x - 9} 392c-4-20 2-26 2-38-4-10 18-10 14 0 0 12 6 18 2 38Z', '#FFF9EC', 4) + line(f'M{x - 4} 360h8', RED, 4) for x in (462, 488, 514))


def _carpet():
    return plain('M262 262h76l52 158H210Z', '#FF7F8E') + plain('M270 262h8l-46 158h-12ZM322 262h8l50 158h-12Z', HONEY)


def _cart(front):
    tub = 'M196 300h244l-26 76H222Z'
    crystal = 'M0-26 15-8 9 18H-9L-15-8Z'
    if not front:
        return line('M60 402h480', INK, 6) + line('M60 402h480', '#8C7CC0', 2) + whoosh('M96 330h62M80 352h70')
    return (shape(tub, '#A8754A', 5.4) + line('M202 324h230M262 300l8 76M374 300l-8 76', WOOD_DARK, 4.4) + line(tub)
            + ''.join(circle(x, 386, 20, GREY, 5) + circle(x, 386, 5, INK) for x in (252, 384))
            + group(shape(crystal, '#FF9FC4', 4.4), 226, 286, .9, -14) + group(shape(crystal, '#8FE0F5', 4.4), 412, 284, .95, 12))


def _paw_prints():
    return ''.join(f'<g transform="translate({x} {y}) rotate({turn}) scale(1 .62)">{paw(0, 0, .44 * size, "#A5D79A", 0)}</g>'
                   for x, y, size, turn in ((398, 386, 1, 70), (430, 366, .95, 64), (372, 404, 1.05, 76), (330, 300, .6, 20)))


def _echo():
    return ''.join(line(d, '#CFF7FF', 7, opacity) for d, opacity in (('M356 168c14 12 18 30 10 46', .95), ('M382 146c26 22 32 58 18 88', .8), ('M410 124c38 34 46 86 26 130', .6)))


WAVE = 'M0 300c90-22 170 14 270-4s200-20 330 0'
FOAM = 'M166 420c-8-40 20-62 52-54 10-30 56-34 74-8 26-20 66-8 70 18 34-6 58 14 52 44Z'

CARDS = {
    # ------------------------------------------------ the park
    ('Park', 'First'): Card(
        dog('Bound', 312, 352), cat('Bat', 296, 384), still(280, 386, .95),
        behind=(KITE, Shade(306, 386, 86), Only('dog', Thing('Whoosh', whoosh('M120 300h70M96 326h84M130 350h54')))),
        front=(Only('cat still', Thing('Ball', centred('TennisBall', 428, 330, .72) + line('M462 344c6-4 10-9 12-15M456 304c6 2 10 5 14 10', '#FFF', 4.5, .85))),)),
    ('Park', 'Second'): Card(
        dog('Leap', 262, 352, .97), cat('Bat', 270, 384, 1.02), still(264, 386, 1),
        behind=(Shade(262, 388, 66),), front=(Thing('Butterflies', centred('Butterfly', 396, 176, 1.1, 16) + centred('Butterfly', 330, 112, .72, -18)),)),
    ('Park', 'Friend'): Card(
        dog('Bow', 206, 388, .92), cat('Loaf', 200, 390, .95), still(200, 390, .9),
        behind=(KITE, Shade(206, 390, 74), Shade(420, 392, 84), Friend('Sunny', 418, 394, 188, flip=True)), front=(hearts((306, 214, .62, -8), (342, 186, .42, 10)),)),
    ('Park', 'Lucky'): Card(
        dog('TiltRight', 372, 398, 1), cat('Sit', 372, 398), still(372, 398),
        behind=(Thing('Rainbow', lucky.rainbow(), cut=tree()), Shade(372, 398, 62)),
        front=(sparkles('Sparkles', (300, 318, 13), (452, 250, 14), (286, 372, 8), (470, 330, 9), (318, 236, 8)),)),
    # ------------------------------------------------ the farm
    ('Farm', 'First'): Card(
        dog('Roll', 306, 340), cat('BellyUp', 306, 344), still(304, 372, .95, 0),
        behind=(Shade(304, 406, 160, .14), Thing('Hay', _hay())),
        front=(Thing('Straws', line('M176 300l-16-18M164 330l-22-6M440 298l18-20M452 328l22-8M210 262l-8-20M404 258l10-22', HONEY, 6)),
               Thing('HayFront', plain('M152 398c20-30 44-14 60-26 24-20 50 0 78-8 30-10 56 10 84 0 26-8 62-2 80 34-2 14-300 14-302 0Z', HONEY)
                     + line('M152 398c20-30 44-14 60-26 24-20 50 0 78-8 30-10 56 10 84 0 26-8 62-2 80 34')
                     + line('M190 398l-10-16M236 392l-4-20M300 398l4-22M350 392l8-20M408 396l12-16', HONEY_DARK, 4)))),
    ('Farm', 'Second'): Card(
        dog('Run', 340, 384, .94), cat('Sprint', 340, 388, .96), still(336, 390, .95),
        behind=(Shade(332, 390, 84),),
        front=(Thing('Chicks', whoosh('M150 330h48M138 352h60') + sticker('Chick', 196, 398, .86) + sticker('Chick', 138, 404, .72) + sticker('Chick', 88, 408, .62)),)),
    ('Farm', 'Friend'): Card(
        dog('TiltRight', 226, 394, .94), cat('Sit', 226, 394), still(224, 394, .95),
        behind=(Shade(226, 394, 62), Shade(390, 394, 54), Friend('Poppy', 388, 397, 110)), front=(hearts((308, 226, .6, -6), (342, 198, .4, 12)),)),
    ('Farm', 'Lucky'): Card(
        dog('Paw', 190, 394, .94), cat('Sit', 186, 394), still(186, 394, .95),
        behind=(Shade(190, 394, 60), Shade(392, 394, 78), Thing('Foal', group(lucky.foal(), 392, 396, .98))), front=(hearts((268, 206, .55, -8), (294, 170, .4, 10)),)),
    # ------------------------------------------------ the snowy mountain
    ('Mountain', 'First'): Card(
        dog('Lie', 312, 352, 1, 7), cat('Loaf', 312, 354, 1.02, 7), still(306, 354, .92, 7),
        behind=(SNOWMAN, Thing('Slope', plain('M0 420V322c160 10 380 34 600 86v12Z', '#FFF') + plain('M0 420v-60c170 6 390 26 600 56v4Z', '#DCEBFA') + whoosh('M60 270h70M40 298h84M76 326h50')), Thing('Sledge', _sledge())),
        front=(Thing('Powder', ''.join(circle(x, y, z, '#FFF') for x, y, z in ((150, 372, 12), (130, 356, 8), (168, 392, 9), (110, 380, 6), (186, 404, 7)))),)),
    ('Mountain', 'Second'): Card(
        dog('Paw', 236, 394, .97), cat('Reach', 240, 394, .98), still(228, 394, .95),
        behind=(SNOWMAN, Shade(236, 394, 64)),
        front=(Thing('Snowball', circle(350, 374, 28, '#FFF', OUTLINE) + plain('M376 382a28 28 0 0 1-52 2c13 8 34 8 52-2Z', '#C9DDF2')),)),
    ('Mountain', 'Friend'): Card(
        dog('Howl', 220, 390, .92), cat('Sit', 214, 392), still(214, 392, .95),
        behind=(Shade(216, 392, 64), Shade(396, 394, 74), Friend('Yuki', 392, 396, 222, flip=True)), front=(hearts((300, 176, .5, -8),),)),
    ('Mountain', 'Lucky'): Card(
        dog('Beg', 300, 396, 1.05), cat('Reach', 300, 396, 1.05), still(300, 396, 1.02, 8),
        behind=(Shade(300, 398, 64, .22),),
        front=(Thing('Dance', lucky.note(196, 270, 1, -10, '#FFE7A8', True) + lucky.note(420, 256, 1.05, 10) + lucky.note(446, 330, .8, 14, '#FFDCE2') + lucky.note(160, 344, .8, -14, '#CFEFFF')),)
        , scene='MountainNight'),
    # ------------------------------------------------ the duck pond
    ('Pond', 'First'): Card(
        dog('Paw', 284, 378, .94), cat('Reach', 288, 378, .95), still(284, 380, .92),
        behind=(JETTY, DUCKS, LILIES, Shade(286, 378, 58))),
    ('Pond', 'Second'): Card(
        dog('TiltLeft', 306, 316, .92), cat('Sit', 306, 318, .92), still(306, 318, .9),
        behind=(Thing('Pad', group(shape('M-120 0c0-26 240-26 240 0 0 34-240 34-240 0Z', FERN_DARK, 5) + ellipse(0, -4, 108, 17, FERN) + line('M0-4l84-10', FERN_DARK, 4), 306, 312, 1)),),
        front=(Thing('Ripples', drops(((160, 280, .9, -34), (454, 280, .9, 34), (140, 316, .7, -54), (476, 318, .7, 54))) + line('M176 344c80 22 180 22 262 0', '#FFF', 5, .85)),)),
    ('Pond', 'Friend'): Card(
        dog('Paw', 266, 378, .92), cat('Reach', 266, 378, .93), still(260, 380, .9),
        behind=(JETTY, Thing('Splash', group(ellipse(0, 0, 92, 24, '#CFEFFF') + line('M-70 2c40 16 100 16 140 0', '#FFF', 5), 440, 312, 1)), Friend('Kiki', 440, 316, 76, turn=-14),
                Thing('SplashDrops', drops(((364, 246, .8, -30), (516, 242, .8, 30), (386, 208, .6, -20)))), Shade(268, 378, 58)),
        front=(hearts((342, 176, .6, -6), (374, 148, .4, 12)),)),
    ('Pond', 'Lucky'): Card(
        dog('Howl', 250, 380, .92), cat('Yawn', 252, 380, .95), still(246, 380, .88),
        behind=(JETTY, Shade(252, 380, 58),
                Thing('Frogs', lucky.frog(330, 246, .74, '#7FD6A8', '#4FB396', .7) + lucky.frog(424, 264, 1.0) + lucky.frog(508, 306, 1.1, '#B7DE6B', '#7FA83E', .8)
                      + lucky.note(366, 168, .95, -10, '#FFE7A8', True) + lucky.note(466, 180, 1.0, 8) + lucky.note(552, 222, .85, 12, '#FFDCE2')))),
    # ------------------------------------------------ the seaside
    ('Seaside', 'First'): Card(
        dog('Sniff', 288, 392, .97), cat('Bat', 268, 392, .97), still(262, 394, .92),
        behind=(BOAT, Thing('Hole', ellipse(384, 388, 64, 16, '#C99A55', OUTLINE)), Shade(270, 392, 80)),
        front=(Thing('Sand', shape('M330 396c4-26 26-34 44-26 14-14 40-8 46 8 14 0 18 18 8 20H338c-6 0-8 0-8-2Z', '#F2C67C')
                     + ''.join(circle(x, y, z, '#F2C67C', 2.8) for x, y, z in ((198, 296, 6), (174, 324, 5), (216, 272, 5), (152, 296, 4), (190, 258, 4), (166, 348, 5)))
                     + centred('Spade', 160, 262, 1.0, -52)),)),
    ('Seaside', 'Second'): Card(
        dog('Leap', 296, 352, 1.03), cat('Bat', 300, 366, 1), still(300, 366, .95, 8),
        behind=(BOAT, BUCKET, Thing('Wave', plain(WAVE + 'v124H0Z', '#8AD2F4') + line(WAVE, '#FFF', 10))),
        front=(Thing('Foam', shape(FOAM, '#A6DDFB') + plain('M190 420c0-22 20-32 40-28 14-20 46-20 60-2 22-12 46-6 52 12 20-2 36 4 38 18Z', '#DDF4FF')
                     + drops(((168, 312, 1.1, -30), (196, 268, .8, -20), (420, 330, 1, 34), (446, 296, .8, 30), (150, 350, .8, -46), (452, 366, .8, 50)))),)),
    ('Seaside', 'Friend'): Card(
        dog('TiltRight', 232, 392, .92), cat('Sit', 226, 392), still(226, 392, .95),
        behind=(BUCKET, Shade(230, 392, 58), Shade(376, 394, 58), Friend('CaptainFinn', 382, 396, 220)), front=(hearts((276, 206, .6, -8), (306, 172, .42, 12)),)),
    ('Seaside', 'Lucky'): Card(
        dog('TiltLeft', 232, 394, .94), cat('Sit', 232, 394, .95), still(232, 394, .9),
        behind=(BUCKET, Thing('Whale', _whale()), Shade(232, 394, 58)), front=(sparkles('Sparkles', (148, 250, 12), (500, 130, 13), (530, 166, 8)),)),
    # ------------------------------------------------ palm island
    ('Island', 'First'): Card(
        dog('Sleep', 306, 350, rim=330), cat('CurlUp', 306, 352, 1.02, rim=330), still(306, 350, .92, rim=330, asleep=True),
        behind=(COCONUT, Thing('Ropes', line('M112 214C130 250 150 262 176 270M524 224C500 256 470 266 440 272', INK, 6) + shape('M150 252c60 34 250 34 312 2 10 70-60 118-154 118S142 322 150 252Z', '#E88A4C'))),
        front=(Thing('Hammock', _hammock()), Thing('Sleepy', _sleepy()))),
    ('Island', 'Second'): Card(
        dog('Bow', 214, 392, .94), cat('Bat', 214, 392, .97), still(206, 392, .93),
        behind=(Shade(212, 392, 78),),
        front=(Thing('Bowling', centred('Coconut', 392, 372, 1.0) + _pins() + whoosh('M332 370h22M324 386h28')),)),
    ('Island', 'Friend'): Card(
        dog('TiltRight', 226, 394, .94), cat('Sit', 220, 394), still(222, 394, .95),
        behind=(COCONUT, Shade(228, 394, 60), Shade(376, 394, 54), Friend('Coco', 384, 396, 176)), front=(hearts((300, 210, .6, -6), (332, 182, .4, 12)),)),
    ('Island', 'Lucky'): Card(
        dog('Paw', 206, 394, .94), cat('Reach', 206, 394, .96), still(196, 394, .92),
        behind=(Shade(204, 394, 60),
                Thing('Turtles', ''.join(lucky.turtle(x, y, s, t, True) for x, y, s, t in ((516, 388, .95, 8), (446, 360, .8, 10), (390, 338, .68, 10), (344, 320, .58, 12)))),
                Thing('Swimmer', lucky.turtle(298, 268, .5, 4, True) + plain('M262 268c12-5 24 3 38 1s24-5 36 0v18h-74Z', '#76D6D0') + line('M262 269c12-5 24 3 38 1s24-5 36 0', '#FFF', 4, .9)))),
    # ------------------------------------------------ the whispering wood
    ('Wood', 'First'): Card(
        dog('Sniff', 274, 392, 1), cat('Stalk', 274, 392, 1), still(262, 394, .93),
        behind=(Thing('PawPrints', _paw_prints()), Shade(266, 392, 80, .24))),
    ('Wood', 'Second'): Card(
        dog('TiltLeft', 292, 392, .97), cat('Sit', 292, 392), still(292, 392, .95),
        behind=(Shade(290, 392, 60, .24), Glow(196, 340, 90, '#FFE58A')),
        front=(Thing('Lantern', centred('Lantern', 176, 346, 1.02)), Glow(300, 150, 26, '#FFF3A0'), Thing('Firefly', circle(300, 150, 5, '#FFF7C4')))),
    ('Wood', 'Friend'): Card(
        dog('TiltRight', 232, 394, .94), cat('Sit', 226, 394), still(224, 394, .95),
        behind=(Shade(236, 394, 60, .24), Shade(386, 396, 54, .24), Friend('Hazel', 386, 398, 92)), front=(hearts((312, 226, .6, -6), (342, 198, .4, 12)),)),
    ('Wood', 'Lucky'): Card(
        dog('TiltLeft', 296, 396, .92), cat('Sit', 296, 396, .82), still(296, 396, .8),
        behind=(Shade(296, 396, 58, .24), Glow(396, 352, 80, '#FFE58A'), Glow(288, 118, 150, '#FFE9A0')),
        front=(Thing('Lantern', centred('Lantern', 396, 362, .94)), Thing('Fireflies', lucky.fireflies(288, 108, 5.2)))),
    # ------------------------------------------------ the old castle
    ('Castle', 'First'): Card(
        still(298, 400, 1.02, crown=True), still(298, 400, 1.02, crown=True), still(298, 400, 1.05, crown=True),
        behind=(Thing('Carpet', _carpet()), Shade(300, 400, 62, .22)), front=(sparkles('Sparkles', (200, 206, 12), (420, 220, 10), (222, 160, 7), (394, 164, 8)),)),
    ('Castle', 'Second'): Card(
        dog('Lift', 232, 396, .97), cat('Reach', 230, 396, 1), still(220, 396, .95),
        behind=(Shade(228, 396, 66, .22), Thing('Ghost', f'<g opacity=".96">{centred("Ghost", 420, 244, 1.5, 8)}</g>')),
        front=(sparkles('Sparkles', (346, 176, 9), (498, 214, 9), (362, 320, 7)),)),
    ('Castle', 'Friend'): Card(
        dog('TiltRight', 212, 398, .94), cat('Sit', 212, 398), still(210, 398, .95),
        behind=(Thing('Carpet', _carpet()), Shade(214, 398, 60, .22), Shade(388, 398, 72, .22), Friend('LadyPearl', 390, 402, 214)), front=(hearts((296, 214, .6, -6), (328, 186, .4, 12)),)),
    ('Castle', 'Lucky'): Card(
        dog('TiltRight', 170, 396, .94), cat('Sit', 166, 396, .95), still(166, 396, .9),
        behind=(Shade(170, 396, 60, .22), Shade(424, 396, 66, .22), Glow(300, 362, 74, '#FFE58A'), Thing('Lantern', centred('Lantern', 300, 372, .98)),
                Thing('Dragon', group(lucky.dragon(), 426, 398, 1.02) + lucky.flame(357, 321, .95, -36)))),
    # ------------------------------------------------ the crystal cave
    ('Cave', 'First'): Card(
        dog('Howl', 264, 390, 1.03), cat('Yawn', 268, 390, 1.02), still(252, 392, .95),
        behind=(Glow(276, 320, 150, '#FFE9F5'), Shade(266, 390, 58, .3)), front=(Thing('Echo', _echo()),)),
    ('Cave', 'Second'): Card(
        dog('Sit', 318, 338, .84, rim=300), cat('Sit', 318, 344, .82, rim=300), still(318, 340, .82, rim=300),
        behind=(Thing('Rails', _cart(False)),), front=(Thing('RideCart', _cart(True)),)),
    ('Cave', 'Friend'): Card(
        dog('TiltRight', 222, 394, .94), cat('Sit', 216, 394), still(218, 394, .95),
        behind=(Glow(310, 320, 170, '#FFE9F5'), Shade(224, 394, 60, .3), Shade(392, 394, 54, .3), Friend('Digby', 392, 396, 160)), front=(hearts((302, 210, .6, -6), (334, 182, .4, 12)),)),
    ('Cave', 'Lucky'): Card(
        dog('Lie', 200, 392, .94), cat('Loaf', 200, 392, .97), still(186, 392, .92),
        behind=(Shade(200, 392, 80, .3), Glow(396, 318, 160, '#FFF0A8'), Thing('Star', group(lucky.sleeping_star(), 396, 384, 1.04))), front=(Thing('Sleepy', lucky.sleepy(452, 246)),)),
}
