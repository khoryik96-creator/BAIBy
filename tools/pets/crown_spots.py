#!/usr/bin/env python3
"""Where the crown sits in every side-view drawing of a cat or dog (docs/crowns.md).

    python3 tools/pets/crown_spots.py            writes Resources/BAIby/CatMotion/CrownSpots.bytes
    python3 tools/pets/crown_spots.py --check    fails when a look in the catalogs has no line, or the wrong number of frames

Run it again after new motion art arrives. The file: for each look, its key "cat|Breed/Coat|Stage|Fur" (one length byte, then
ASCII), a frame count byte, then two bytes a frame: x / 2 and y in cell pixels from the top left, the head between the ears.
0 0 is a pose with no clear top of the head (on its back, a shake, curled up): no crown is drawn.
"""
import json
import sys
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'unity/Assets/Resources/BAIby/CatMotion/CrownSpots.bytes'
CELL, TALL = 340, 240
# Each sheet's columns and frames, in the order the game numbers them (CatWalk).
SHEETS = {'cat': (('file', 6, 44), ('actionFile', 3, 9), ('momentFile', 4, 16)), 'dog': (('file', 4, 32),)}
# Rolled over, or curled up; a dog on its back, asleep, or shaking its head.
BARE = {'cat': {61, 62, 68}, 'dog': {13, 14, 30, 31}}
# How far back from the nose the head reaches, and how far below its highest point still counts as its top (both ears).
HEAD, TOP = 72, 26
# Half the width the crown sits on. One big ear in profile is no seat: it goes down to where the head is BROAD (a little
# above, RISE), at most DEEP below the ear tips.
SEAT, BROAD, RISE, DEEP = 7, 58, 10, 46


def run(row, x):
    """How wide the drawing is at x, without a gap."""
    if not row[x]:
        return 0
    gaps = np.where(~row)[0]
    before, after = gaps[gaps < x], gaps[gaps > x]
    return (after[0] if len(after) else len(row)) - (before[-1] if len(before) else -1) - 1


def spot(cell):
    solid = np.asarray(cell)[:, :, 3] > 120
    columns = np.where(solid.sum(0) > 3)[0]
    if len(columns) == 0:
        return 0, 0
    right = columns.max()
    left = max(columns.min(), right - HEAD)
    tops = np.array([np.argmax(solid[:, x]) if solid[:, x].any() else TALL for x in range(left, right + 1)])
    ears = np.where(tops <= tops.min() + TOP)[0]
    middle = (ears.min() + ears.max()) // 2
    # It sits on the head between the ears, not on their tips.
    y = int(np.median(tops[max(0, middle - SEAT):middle + SEAT + 1]))
    x, lowest = middle + left, int(tops.min()) + DEEP
    broad = next((row for row in range(y, min(TALL, lowest + RISE)) if run(solid[row], x) >= BROAD), lowest + RISE)
    return x // 2, min(max(y, broad - RISE), lowest)


def look(job):
    kind, entry = job
    spots = []
    for field, columns, count in SHEETS[kind]:
        sheet = Image.open(ROOT / f'art/{kind}-motion' / entry[field]).convert('RGBA')
        for i in range(count):
            x, y = i % columns * CELL, i // columns * TALL
            spots.append(spot(sheet.crop((x, y, x + CELL, y + TALL))))
    return [(0, 0) if i in BARE[kind] else at for i, at in enumerate(spots)]


def jobs():
    return [(kind, entry) for kind in SHEETS
            for entry in json.loads((ROOT / f'art/{kind}-motion/catalog.json').read_text())['entries']]


def key(kind, entry):
    return '|'.join((kind, entry['id'], entry['stage'], entry['fur']))


def read(data):
    looks, at = {}, 0
    while at < len(data):
        end = at + 1 + data[at]
        count = data[end]
        looks[data[at + 1:end].decode('ascii')] = data[end + 1:end + 1 + count * 2]
        at = end + 1 + count * 2
    return looks


def main():
    todo = jobs()
    if '--check' in sys.argv:
        looks = read(OUT.read_bytes())
        frames = {kind: sum(count for _, _, count in sheets) for kind, sheets in SHEETS.items()}
        wrong = [key(*job) for job in todo if len(looks.get(key(*job), b'')) != frames[job[0]] * 2]
        if wrong:
            sys.exit(f'{len(wrong)} looks have no crown spots, such as {wrong[0]}: run tools/pets/crown_spots.py')
        print(f'crown spots for {len(todo)} looks')
        return
    out = bytearray()
    with ProcessPoolExecutor(6) as pool:
        for job, spots in zip(todo, pool.map(look, todo, chunksize=4)):
            name = key(*job).encode('ascii')
            out += bytes([len(name)]) + name + bytes([len(spots)])
            for x, y in spots:
                out += bytes([x, y])
    OUT.write_bytes(out)
    print(f'{len(todo)} looks, {len(out)} bytes')


if __name__ == '__main__':
    main()
