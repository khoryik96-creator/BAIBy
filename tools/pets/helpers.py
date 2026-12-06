"""The helper machines that stand in a pet's room while its helpers are on (docs/care-and-growth.md, Helpers).

Drawn at 4x and box-downsampled, in the pets' style (soft pastel plastic, flat shading, the baby's #4D2917
outline). Every image stands on its bottom edge (the floor line).
- ``FeederBody``: a mint hopper with a coral lid, a window onto its pale inside, a heart screen, and a bowl with a few
  kibbles at its foot. ``FeederKibble`` is the food in the hopper, the size of the window (the game shows its lower
  part, as high as the feeder is stocked); ``FeederGlass`` the window's faint glass and shine, over the food.
- ``Launcher``: a ball launcher (play), a round yellow dome with a ball in its mouth.
- ``Bed``: a cosy round bed with a moon night light (rest).
- ``TidyBot``: a little round cleaning robot with a smile and brush whiskers (tidy); it trundles about the floor.

Run: python3 -I tools/pets/helpers.py unity/Assets/Resources/BAIby/Pets/Helpers
Writes the PNGs as .bytes and prints the feeder's window rectangle (FeederWindow in PetVisuals).
"""

import random
import sys

from PIL import Image, ImageDraw

S = 4
W, H = 300, 420
OUTLINE = (77, 41, 23, 255)
MINT, MINT_SHADE, MINT_LIGHT = (164, 222, 204, 255), (136, 198, 180, 255), (196, 238, 224, 255)
CORAL, CORAL_SHADE = (244, 150, 128, 255), (222, 122, 104, 255)
PEACH, PEACH_SHADE = (252, 206, 170, 255), (232, 178, 140, 255)
KIBBLE = [(176, 106, 58), (196, 128, 72), (150, 86, 44), (210, 150, 90)]
# The window in image pixels (left, top, right, bottom).
WINDOW = (78, 92, 222, 236)
LINE = 8


def s(v):
    return [int(round(x * S)) for x in v]


def rounded(draw, box, radius, fill, line=LINE):
    if fill is None:  # the outline alone, over shading drawn inside it
        draw.rounded_rectangle(s(box), radius=radius * S, outline=OUTLINE, width=int(line * S))
        return
    draw.rounded_rectangle(s(box), radius=radius * S, fill=OUTLINE)
    inner = (box[0] + line / 2, box[1] + line / 2, box[2] - line / 2, box[3] - line / 2)
    draw.rounded_rectangle(s(inner), radius=max(1, radius - line / 2) * S, fill=fill)


def body():
    img = Image.new('RGBA', (W * S, H * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    # Base plate.
    rounded(d, (40, 330, 260, 392), 22, MINT_SHADE)
    # Hopper.
    rounded(d, (52, 62, 248, 356), 40, MINT)
    # Cel shade on the right side, under the outline.
    d.rounded_rectangle(s((200, 70, 244, 352)), radius=34 * S, fill=MINT_SHADE)
    d.rectangle(s((200, 70, 222, 352)), fill=MINT_SHADE)
    rounded(d, (52, 62, 248, 356), 40, None)  # re-draw outline over the shade
    # Light streak on the left.
    d.rounded_rectangle(s((64, 110, 74, 300)), radius=5 * S, fill=MINT_LIGHT)
    # Lid.
    rounded(d, (40, 30, 260, 86), 26, CORAL)
    d.rounded_rectangle(s((60, 40, 200, 52)), radius=6 * S, fill=(252, 186, 168, 255))
    rounded(d, (128, 12, 172, 40), 14, CORAL_SHADE)
    # Window: an outline frame round the hopper's pale inside (the food is drawn over it, the glass over that).
    x0, y0, x1, y1 = WINDOW
    rounded(d, (x0 - LINE, y0 - LINE, x1 + LINE, y1 + LINE), 30, (238, 248, 244, 255))
    d.rounded_rectangle(s((x0, y1 - 26, x1, y1)), radius=22 * S, fill=(222, 238, 232, 255))
    # Heart screen.
    rounded(d, (118, 258, 182, 304), 12, (250, 246, 236, 255), line=6)
    hx, hy = 150, 284
    d.ellipse(s((hx - 13, hy - 12, hx + 1, hy + 2)), fill=CORAL)
    d.ellipse(s((hx - 1, hy - 12, hx + 13, hy + 2)), fill=CORAL)
    d.polygon(s((hx - 13, hy - 4, hx + 13, hy - 4, hx, hy + 11)), fill=CORAL)
    # Chute and bowl.
    rounded(d, (128, 330, 172, 362), 10, MINT_SHADE, line=6)
    rounded(d, (70, 352, 230, 412), 30, PEACH)
    d.rounded_rectangle(s((176, 360, 222, 404)), radius=20 * S, fill=PEACH_SHADE)
    rounded(d, (70, 352, 230, 412), 30, None)
    rnd = random.Random(7)
    for _ in range(9):
        kx, ky = rnd.uniform(96, 204), rnd.uniform(350, 364)
        d.ellipse(s((kx - 9, ky - 7, kx + 9, ky + 7)), fill=OUTLINE)
        d.ellipse(s((kx - 6, ky - 4.5, kx + 6, ky + 4.5)), fill=KIBBLE[rnd.randrange(4)] + (255,))
    return img.resize((W, H), Image.LANCZOS)


def glass():
    x0, y0, x1, y1 = WINDOW
    img = Image.new('RGBA', (W * S, H * S), (0, 0, 0, 0))
    g = ImageDraw.Draw(img)
    g.rounded_rectangle(s((x0, y0, x1, y1)), radius=24 * S, fill=(230, 248, 255, 40))
    g.polygon(s((x0 + 18, y0 + 8, x0 + 46, y0 + 8, x0 + 16, y1 - 30, x0 + 8, y1 - 40, x0 + 8, y0 + 24)), fill=(255, 255, 255, 120))
    return img.resize((W, H), Image.LANCZOS)


def kibble():
    x0, y0, x1, y1 = WINDOW
    w, h = x1 - x0, y1 - y0
    img = Image.new('RGBA', (w * S, h * S), (120, 70, 36, 255))
    d = ImageDraw.Draw(img)
    rnd = random.Random(3)
    for _ in range(170):
        kx, ky = rnd.uniform(-6, w + 6), rnd.uniform(-6, h + 6)
        r = rnd.uniform(7, 10)
        d.ellipse(s((kx - r, ky - r * .78, kx + r, ky + r * .78)), fill=(96, 54, 26, 255))
        d.ellipse(s((kx - r + 2.5, ky - r * .78 + 2, kx + r - 2.5, ky + r * .78 - 2)), fill=KIBBLE[rnd.randrange(4)] + (255,))
        d.ellipse(s((kx - r * .45, ky - r * .5, kx - r * .05, ky - r * .2)), fill=(236, 190, 140, 255))
    img = img.resize((w, h), Image.LANCZOS)
    # Rounded like the window, so its corners never show past the frame.
    mask = Image.new('L', (w * S, h * S), 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, w * S - 1, h * S - 1), radius=24 * S, fill=255)
    img.putalpha(mask.resize((w, h), Image.LANCZOS))
    return img


def canvas(w, h):
    img = Image.new('RGBA', (w * S, h * S), (0, 0, 0, 0))
    return img, ImageDraw.Draw(img)


def ellipse(d, box, fill, line=LINE):
    d.ellipse(s(box), fill=OUTLINE)
    d.ellipse(s((box[0] + line, box[1] + line, box[2] - line, box[3] - line)), fill=fill)


def launcher():
    w, h = 260, 250
    img, d = canvas(w, h)
    yellow, yellow_shade = (252, 214, 110, 255), (236, 186, 80, 255)
    rounded(d, (16, 204, 244, 248), 20, MINT_SHADE)              # base
    rounded(d, (30, 140, 230, 216), 18, yellow)                  # body
    d.rounded_rectangle(s((186, 146, 224, 210)), radius=12 * S, fill=yellow_shade)
    d.rounded_rectangle(s((30, 140, 230, 216)), radius=18 * S, outline=OUTLINE, width=LINE * S)
    d.pieslice(s((30, 40, 230, 240)), 180, 360, fill=OUTLINE)    # dome
    d.pieslice(s((38, 48, 222, 232)), 180, 360, fill=yellow)
    d.rounded_rectangle(s((62, 84, 76, 128)), radius=7 * S, fill=(255, 236, 176, 255))  # shine
    ellipse(d, (90, 70, 170, 150), (120, 70, 50, 255))           # mouth
    ellipse(d, (102, 58, 158, 114), (122, 196, 240, 255), line=6)  # ball
    d.arc(s((110, 66, 150, 106)), 200, 320, fill=(250, 250, 250, 255), width=5 * S)
    for x in (76, 184):                                          # two little lights
        ellipse(d, (x - 12, 166, x + 12, 190), CORAL, line=5)
    return img.resize((w, h), Image.LANCZOS)


def bed():
    w, h = 360, 250
    img, d = canvas(w, h)
    lilac, lilac_shade, cushion = (200, 186, 232, 255), (176, 160, 214, 255), (252, 236, 222, 255)
    # A moon night light on a stalk, behind the bed.
    rounded(d, (276, 70, 292, 190), 8, (240, 232, 220, 255), line=6)
    ellipse(d, (240, 8, 328, 96), (255, 240, 176, 255))
    d.ellipse(s((262, 4, 336, 78)), fill=(0, 0, 0, 0))           # bite out of the moon
    d.arc(s((262, 4, 336, 78)), 95, 215, fill=OUTLINE, width=LINE * S)
    # The bed: a round rim with a soft cushion.
    ellipse(d, (14, 110, 306, 246), lilac)
    d.chord(s((22, 118, 298, 238)), 300, 60, fill=lilac_shade)
    d.ellipse(s((14, 110, 306, 246)), outline=OUTLINE, width=LINE * S)
    ellipse(d, (56, 126, 264, 206), cushion, line=6)
    d.ellipse(s((84, 138, 160, 164)), fill=(255, 250, 244, 255))
    cx, cy = 60, 214                                             # a tiny star on the rim
    d.polygon(s((cx, cy - 12, cx + 4, cy - 4, cx + 12, cy - 3, cx + 6, cy + 3, cx + 8, cy + 12, cx, cy + 7, cx - 8, cy + 12,
                 cx - 6, cy + 3, cx - 12, cy - 3, cx - 4, cy - 4)), fill=(255, 226, 120, 255))
    return img.resize((w, h), Image.LANCZOS)


def tidybot():
    w, h = 200, 140
    img, d = canvas(w, h)
    ellipse(d, (10, 40, 190, 136), (150, 182, 222, 255))         # side
    ellipse(d, (10, 24, 190, 112), (186, 214, 246, 255))         # top
    d.ellipse(s((40, 36, 100, 54)), fill=(226, 240, 255, 255))   # shine
    for x in (74, 126):                                          # eyes
        d.ellipse(s((x - 8, 58, x + 8, 76)), fill=OUTLINE)
        d.ellipse(s((x - 3, 61, x + 2, 66)), fill=(255, 255, 255, 255))
    d.arc(s((86, 64, 114, 90)), 20, 160, fill=OUTLINE, width=5 * S)  # smile
    for x in (56, 144):                                          # cheeks
        d.ellipse(s((x - 9, 78, x + 9, 88)), fill=(250, 170, 160, 255))
    for k, x in enumerate((24, 34, 166, 176)):                   # brush whiskers at the front
        d.line(s((x, 120, x + (-10 if k < 2 else 10), 136)), fill=OUTLINE, width=4 * S)
    return img.resize((w, h), Image.LANCZOS)


def main(out):
    for name, image in (('FeederBody', body()), ('FeederKibble', kibble()), ('FeederGlass', glass()),
                        ('Launcher', launcher()), ('Bed', bed()), ('TidyBot', tidybot())):
        image.save(f'{out}/{name}.bytes', format='PNG', optimize=True)
    print('canvas', W, H, 'window', *WINDOW)


if __name__ == '__main__':
    main(sys.argv[1])
