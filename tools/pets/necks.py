#!/usr/bin/env python3
"""Finds the line round every drawn pet's neck, for the presents of pet trips (`PetPresents.cs`).

    python3 tools/pets/necks.py

Writes unity/Assets/Resources/BAIby/PetArt/Necks.txt: one line for each breed and pose. Cats, dogs and rabbits have a drawn
collar for every pose (`Wear/Collar`), and the line follows the middle of it. Street cats, hamsters and fish have none; their
lines are set by hand below, read off the drawings.
"""

import os

import numpy as np
from PIL import Image

ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'unity', 'Assets', 'Resources', 'BAIby', 'PetArt'))
POSES = ('GrownAwake', 'GrownRest', 'YoungAwake', 'YoungRest')

# Points of the line from its left end to its right (a fish's from its back to its belly), in image pixels from the top left.
BY_HAND = {
    'Cat/StreetCat/Brown/GrownAwake': ((88, 312), (138, 334), (195, 342), (255, 334), (312, 310)),
    'Cat/StreetCat/Ginger/GrownAwake': ((105, 338), (155, 358), (215, 364), (275, 358), (325, 336)),
    'Cat/StreetCat/Orange/GrownAwake': ((85, 305), (135, 326), (195, 334), (252, 326), (305, 303)),
    'Cat/StreetCat/Tricolor/GrownAwake': ((100, 342), (155, 362), (222, 368), (290, 362), (340, 342)),
    'Cat/StreetCat/White/GrownAwake': ((172, 250), (200, 262), (235, 266), (270, 262), (300, 250)),
    'Cat/StreetCat/Brown/YoungAwake': ((140, 352), (172, 366), (212, 371), (252, 366), (290, 350)),
    'Cat/StreetCat/Ginger/YoungAwake': ((115, 385), (155, 402), (205, 408), (255, 402), (305, 385)),
    'Cat/StreetCat/Orange/YoungAwake': ((140, 322), (170, 336), (208, 341), (246, 336), (280, 322)),
    'Cat/StreetCat/Tricolor/YoungAwake': ((105, 360), (150, 378), (200, 384), (250, 378), (290, 360)),
    'Cat/StreetCat/White/YoungAwake': ((165, 362), (200, 376), (240, 381), (280, 376), (315, 362)),
    'Cat/StreetCat/Brown/GrownRest': ((205, 345), (222, 328), (232, 308), (234, 284)),
    'Cat/StreetCat/Ginger/GrownRest': ((228, 345), (246, 328), (256, 308), (258, 284)),
    'Cat/StreetCat/Orange/GrownRest': ((200, 345), (217, 328), (227, 308), (229, 284)),
    'Cat/StreetCat/Tricolor/GrownRest': ((232, 345), (252, 328), (264, 308), (266, 284)),
    'Cat/StreetCat/White/GrownRest': ((205, 345), (228, 330), (242, 310), (246, 284)),
    'Cat/StreetCat/Brown/YoungRest': ((255, 330), (285, 315), (305, 292), (314, 264)),
    'Cat/StreetCat/Ginger/YoungRest': ((255, 325), (285, 310), (305, 287), (314, 259)),
    'Cat/StreetCat/Orange/YoungRest': ((255, 320), (285, 305), (303, 282), (312, 254)),
    'Cat/StreetCat/Tricolor/YoungRest': ((250, 322), (278, 307), (297, 284), (305, 256)),
    'Cat/StreetCat/White/YoungRest': ((250, 322), (278, 307), (298, 284), (307, 256)),
}
# A fish by its eye: x, y and width. A band goes round it behind the cheek, from its back to its belly; where a fin grows there,
# `top` or `bottom` says where the back or the belly is.
FISH = {
    'Angelfish/GrownAwake': (398, 189, 55, {'top': 122}), 'Angelfish/YoungAwake': (334, 182, 77, {'top': 88}),
    'Angelfish/GrownRest': (408, 190, 55, {'top': 122}), 'Angelfish/YoungRest': (352, 312, 70, {}),
    'Betta/GrownAwake': (478, 191, 72, {}), 'Betta/YoungAwake': (364, 244, 77, {}),
    'Betta/GrownRest': (482, 265, 72, {}), 'Betta/YoungRest': (374, 312, 72, {}),
    'Clownfish/GrownAwake': (473, 247, 72, {}), 'Clownfish/YoungAwake': (352, 272, 77, {}),
    'Clownfish/GrownRest': (470, 304, 72, {}), 'Clownfish/YoungRest': (362, 328, 72, {}),
    'Discus/GrownAwake': (449, 207, 80, {}), 'Discus/YoungAwake': (351, 227, 80, {}),
    'Discus/GrownRest': (446, 232, 80, {}), 'Discus/YoungRest': (350, 270, 80, {}),
    'Goldfish/GrownAwake': (477, 244, 72, {}), 'Goldfish/YoungAwake': (353, 259, 77, {}),
    'Goldfish/GrownRest': (470, 298, 72, {}), 'Goldfish/YoungRest': (358, 304, 72, {}),
    'Guppy/GrownAwake': (478, 258, 60, {}), 'Guppy/YoungAwake': (354, 272, 72, {}),
    'Guppy/GrownRest': (482, 268, 60, {}), 'Guppy/YoungRest': (366, 304, 66, {}),
    'Koi/GrownAwake': (468, 251, 72, {}), 'Koi/YoungAwake': (350, 271, 75, {}),
    'Koi/GrownRest': (464, 306, 72, {}), 'Koi/YoungRest': (352, 326, 72, {}),
    'NeonTetraSchool/GrownAwake': (493, 175, 48, {}), 'NeonTetraSchool/YoungAwake': (447, 167, 48, {}),
    'NeonTetraSchool/GrownRest': (488, 170, 48, {}), 'NeonTetraSchool/YoungRest': (436, 162, 48, {}),
}
# A hamster by the middle of its drawn bow: it has no neck to speak of, so the line follows the lower edge of its cheeks.
HAMSTER = {'Awake': ((-102, -30), (-55, -6), (0, 0), (62, -6), (118, -30)), 'Rest': ((5, 4), (42, -6), (75, -28), (92, -60), (92, -92))}


def fit(path, points=5):
    """The middle line of a drawn collar, from its left end to its right."""
    cover = np.asarray(Image.open(path).convert('RGBA'))[..., 3] / 255.0
    ys, xs = np.nonzero(cover > .35)
    weight = cover[ys, xs]
    middle = np.array([np.average(xs, weights=weight), np.average(ys, weights=weight)])
    offset = np.stack([xs, ys], 1) - middle
    along = np.linalg.eigh((offset * weight[:, None]).T @ offset)[1][:, 1]
    along = -along if along[0] < 0 else along
    across = np.array([-along[1], along[0]])
    s, t = offset @ along, offset @ across
    first, last = np.percentile(s, .6), np.percentile(s, 99.4)
    edges = np.linspace(first, last, 41)
    line = []
    for a, b in zip(edges, edges[1:]):
        here = (s >= a) & (s < b)
        if here.sum() > 1:
            line.append(((a + b) / 2, np.average(t[here], weights=weight[here])))
    line = np.array(line)
    curve = np.polyfit(line[:, 0], line[:, 1], 3)
    spots = np.linspace(first, last, points)
    return middle + np.outer(spots, along) + np.outer(np.polyval(curve, spots), across)


def of_fish(breed, pose, x, y, width, ends):
    """The line round a fish's neck: from its back to its belly at the edge of its cheek, a little towards the tail in the middle."""
    folder = os.path.join(ROOT, 'Fish', breed)
    coat = sorted(name for name in os.listdir(folder) if os.path.exists(os.path.join(folder, name, pose + '.bytes')))[0]
    solid = np.asarray(Image.open(os.path.join(folder, coat, pose + '.bytes')).convert('RGBA'))[..., 3] > 127

    def edge(column, step):
        row_at = y
        while 0 < row_at < solid.shape[0] - 1 and solid[row_at + step, column]:
            row_at += step
        return row_at
    back, belly = round(x - .62 * width), round(x - .72 * width)
    top, bottom = ends.get('top', edge(back, -1)), ends.get('bottom', edge(belly, 1))
    middle = x - 1.02 * width
    return ((back, top), (middle + .1 * width, top + .24 * (bottom - top)), (middle, (top + bottom) / 2), (middle + .06 * width, top + .76 * (bottom - top)), (belly, bottom))


def of_hamster(breed, pose):
    picture = Image.open(os.path.join(ROOT, 'Hamster', breed, 'Wear', 'Bow', pose + '.bytes')).convert('RGBA')
    left, top, right, _ = picture.getchannel('A').point(lambda a: 255 if a > 80 else 0).getbbox()
    return tuple(((left + right) / 2 + x, top + 8 + y) for x, y in HAMSTER['Awake' if pose.endswith('Awake') else 'Rest'])


def length(line):
    return sum(((a - c) ** 2 + (b - d) ** 2) ** .5 for (a, b), (c, d) in zip(line, line[1:]))


def drawn(species, breed, pose, coat=None):
    """The box of a pose's drawing (every coat of a breed shares it)."""
    folder = os.path.join(ROOT, species, breed)
    for name in [coat] if coat else sorted(os.listdir(folder)):
        path = os.path.join(folder, name, pose + '.bytes')
        if name != 'Wear' and os.path.exists(path):
            return Image.open(path).convert('RGBA').getchannel('A').point(lambda a: 255 if a > 40 else 0).getbbox()


def size_of(line, tall):
    """Pixels to a unit of the presents: a bigger pet wears a bigger bell, but never one wider than its neck."""
    return min(1.45 * (tall / 600) ** .5, length(line) / 74)


def asleep(box):
    return .00155 * (box[2] - box[0])


def row(key, line, size, hang):
    return f'{key} ' + ' '.join(f'{x:.0f} {y:.0f}' for x, y in line) + f' | {size:.2f} {hang:g}'


def main():
    rows = ['# The line round each drawn pet\'s neck, for the presents of pet trips (PetPresents): Species/Breed/Pose, the points of the',
            '# line from its left end to its right in image pixels from the top left, then a bar, how many pixels a unit of the presents',
            '# takes, and how far along the line a pendant hangs. Every coat of a breed shares its drawing, but street cats have one',
            '# each, so their coat goes before the pose. Made by tools/pets/necks.py.']
    for species in ('Cat', 'Dog', 'Rabbit'):
        for breed in sorted(os.listdir(os.path.join(ROOT, species))):
            if not os.path.isdir(os.path.join(ROOT, species, breed, 'Wear', 'Collar')):
                continue
            fits = {pose: fit(os.path.join(ROOT, species, breed, 'Wear', 'Collar', pose + '.bytes')) for pose in POSES}
            for pose in POSES:
                box = drawn(species, breed, pose)
                size = size_of(fits[pose], box[3] - box[1]) if pose.endswith('Awake') else asleep(box)
                rows.append(row(f'{species}/{breed}/{pose}', fits[pose], size, .5 if pose.endswith('Awake') else .22))
    for key, line in BY_HAND.items():
        species, breed, coat, pose = key.split('/')
        box = drawn(species, breed, pose, coat)
        size = size_of(line, box[3] - box[1]) if key.endswith('Awake') else asleep(box)
        rows.append(row(key, line, size, .5 if key.endswith('Awake') else .22))
    for breed in sorted(os.listdir(os.path.join(ROOT, 'Hamster'))):
        if os.path.isdir(os.path.join(ROOT, 'Hamster', breed)):
            for pose in POSES:
                line = of_hamster(breed, pose)
                rows.append(row(f'Hamster/{breed}/{pose}', line, 1.2 if pose.endswith('Awake') else .95, .5 if pose.endswith('Awake') else .12))
    for key, (x, y, width, ends) in FISH.items():
        line = of_fish(*key.split('/'), x, y, width, ends)
        rows.append(row('Fish/' + key, line, min(1.05, length(line) / 120), .93))
    path = os.path.join(ROOT, 'Necks.txt')
    with open(path, 'w', encoding='utf-8') as handle:
        handle.write('\n'.join(rows) + '\n')
    print(f'{len(rows) - 4} necks')


if __name__ == '__main__':
    main()
