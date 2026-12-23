"""Measures the eyes and mouths of the grown-out coats.

A grown-out coat (Fluffy, Overgrown) is a drawing of its own, so its eyes and mouth sit a little elsewhere than on the
trimmed drawing that Eyes.txt and Mouths.txt list. This looks for each trimmed eye and muzzle on the grown-out drawing of
the same coat and pose, moved and resized, and writes a line for every one that is off by more than a pixel:
Species/Breed/Coat/Fur/Pose, below the marker in both files (what is above it is left as it is).

Run: python3 -I groomed.py <PetArt> [<sheet.png>]
Needs Pillow, NumPy and OpenCV (opencv-python-headless). The sheet shows each grown-out face with its boxes; look it over.
"""
import os
import sys
from concurrent.futures import ProcessPoolExecutor

import cv2
import numpy as np
from PIL import Image, ImageDraw

MARK = '# --- Grown-out coats, measured by tools/pets/eyes/groomed.py: Species/Breed/Coat/Fur/Pose ---'
PAPER = np.array([250, 244, 230], np.float32)
REACH = 46      # how far, in pixels, an eye may have moved
SURE = 0.7      # how alike the two drawings of an eye must be
# How bright a tongue is, and how much redder than green: a plain one, and the duller one of a dark face.
TONGUES = ((150, 40), (130, 28))


def lines(path):
    """The lines above the marker, and the listed keys with their numbers and options."""
    kept, listed = [], {}
    with open(path, encoding='utf-8') as f:
        for raw in f:
            if raw.strip() == MARK:
                break
            kept.append(raw.rstrip('\n'))
            parts = raw.split()
            if parts and parts[0][0] != '#':
                listed[parts[0]] = parts[1:]
    while kept and not kept[-1]:
        kept.pop()
    return kept, listed


def read(path):
    rgba = np.array(Image.open(path).convert('RGBA'), np.float32)
    alpha = rgba[..., 3:] / 255
    return rgba[..., :3] * alpha + PAPER * (1 - alpha)


def find(trimmed, grown, box, pad):
    """Where a box of the trimmed drawing is on the grown-out one: (likeness, scale, dx, dy) of its middle."""
    x0, y0, x1, y1 = box
    px, py = int((x1 - x0) * pad), int((y1 - y0) * pad)
    x0, y0 = max(0, x0 - px), max(0, y0 - py)
    x1, y1 = min(trimmed.shape[1] - 1, x1 + px), min(trimmed.shape[0] - 1, y1 + py)
    part = trimmed[y0:y1 + 1, x0:x1 + 1]
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2

    def at(scale):
        w, h = max(8, round(part.shape[1] * scale)), max(8, round(part.shape[0] * scale))
        left, top = int(max(0, cx - w / 2 - REACH)), int(max(0, cy - h / 2 - REACH))
        area = grown[top:int(cy + h / 2 + REACH), left:int(cx + w / 2 + REACH)]
        if area.shape[0] < h or area.shape[1] < w:
            return 0, scale, 0, 0
        sized = cv2.resize(part, (w, h), interpolation=cv2.INTER_AREA if scale < 1 else cv2.INTER_LINEAR)
        likeness = cv2.matchTemplate(area, sized, cv2.TM_CCOEFF_NORMED)
        _, best, _, (mx, my) = cv2.minMaxLoc(likeness)
        return best, scale, left + mx + (w - 1) / 2 - cx, top + my + (h - 1) / 2 - cy

    rough = max(at(s) for s in np.arange(0.80, 1.261, 0.04))
    return max(at(s) for s in np.arange(rough[1] - 0.03, rough[1] + 0.031, 0.01))


def moved(box, shift):
    _, scale, dx, dy = shift
    cx, cy = (box[0] + box[2]) / 2 + dx, (box[1] + box[3]) / 2 + dy
    rx, ry = (box[2] - box[0]) / 2 * scale, (box[3] - box[1]) / 2 * scale
    return [round(cx - rx), round(cy - ry), round(cx + rx), round(cy + ry)]


def with_tongue(drawing, mouth, tongues):
    """The mouth box, down to the tip of a tongue that hangs out of it: some grown-out pets were drawn smiling wider."""
    x0, y0, x1, y1 = mouth
    r, g, b = (drawing[..., i] for i in range(3))
    tip = y1
    for bright, red in tongues:
        tongue = (r > bright) & (r - g > red) & (abs(g - b) < 34)
        _, areas = cv2.connectedComponents(tongue.astype(np.uint8), connectivity=4)
        for area in set(np.unique(areas[y0:y1 + 3, x0:x1 + 1])) - {0}:
            ys, xs = np.where(areas == area)
            # A blush or pinkish fur reaches past the lips; a tongue stays between them.
            if xs.min() >= x0 and xs.max() <= x1 and y1 < ys.max() <= y1 + 20:
                tip = max(tip, int(ys.max()) + 2)
    return [x0, y0, x1, tip]


def measure(job):
    trimmed, grown = read(job['trimmed']), read(job['grown'])
    eyes = job['eyes']
    pair = [[int(v) for v in eyes[:4]], [int(v) for v in eyes[4:8]]]
    found = [find(trimmed, grown, box, 0.18) for box in pair]
    out = {'key': job['key'], 'grown': job['grown'], 'like': min(f[0] for f in found)}
    out['eyes'] = [moved(box, f) for box, f in zip(pair, found)]
    out['eyes_off'] = max(abs(a - b) for box, new in zip(pair, out['eyes']) for a, b in zip(box, new))
    options = []
    for option in eyes[8:]:
        if option.startswith('brow='):
            # The drawing's own brows move with their eyes.
            spots = [int(v) for v in option[5:].split(',')]
            for i, (box, f) in enumerate(zip(pair, found)):
                middle = ((box[0] + box[2]) / 2, (box[1] + box[3]) / 2)
                for axis in (0, 1):
                    spots[i * 2 + axis] = round(middle[axis] + f[2 + axis] + (spots[i * 2 + axis] - middle[axis]) * f[1])
            option = 'brow=' + ','.join(str(v) for v in spots)
        options.append(option)
    out['options'] = options
    if job['mouth']:
        mouth, nose = [int(v) for v in job['mouth'][:4]], [int(v) for v in job['mouth'][4][5:].split(',')]
        whole = [min(mouth[0], nose[0]), min(mouth[1], nose[1]), max(mouth[2], nose[2]), max(mouth[3], nose[3])]
        f = find(trimmed, grown, whole, 0.1)
        middle = ((whole[0] + whole[2]) / 2, (whole[1] + whole[3]) / 2)

        # A line that names a brown muzzle's fur (fur=): that fur is as red as a dull tongue.
        tongues = TONGUES[:1] if any(o.startswith('fur=') for o in job['mouth'][5:]) else TONGUES

        def carried(box):
            return [round(middle[i % 2] + f[2 + i % 2] + (v - middle[i % 2]) * f[1]) for i, v in enumerate(box)]

        out['mouth'], out['nose'], out['mouth_like'] = with_tongue(grown, carried(mouth), tongues), carried(nose), f[0]
        out['mouth_off'] = max(abs(a - b) for a, b in zip(mouth + nose, out['mouth'] + out['nose']))
        options = []
        for option in job['mouth'][5:]:
            if option.startswith('fur='):
                option = 'fur=' + ','.join(str(v) for v in carried([int(v) for v in option[4:].split(',')]))
            options.append(option)
        out['mouth_options'] = options
    return out


def write(path, kept, new):
    with open(path, 'w', encoding='utf-8', newline='\n') as f:
        f.write('\n'.join(kept + [MARK] + new) + '\n')


def main():
    root = sys.argv[1]
    eye_file, mouth_file = os.path.join(root, 'Eyes.txt'), os.path.join(root, 'Mouths.txt')
    (eyes_kept, eyes), (mouths_kept, mouths) = lines(eye_file), lines(mouth_file)
    jobs = []
    for key, numbers in eyes.items():
        species, breed, *coat, pose = key.split('/')
        folder = os.path.join(root, species, breed)
        for each in coat or sorted(os.listdir(folder)):
            for fur in ('Fluffy', 'Overgrown'):
                grown = os.path.join(folder, each, fur, pose + '.bytes')
                if os.path.exists(grown):
                    jobs.append({'key': '/'.join((species, breed, each, fur, pose)), 'eyes': numbers, 'mouth': mouths.get(key),
                                 'trimmed': os.path.join(folder, each, pose + '.bytes'), 'grown': grown})
    cv2.setNumThreads(1)
    with ProcessPoolExecutor() as pool:
        found = list(pool.map(measure, jobs, chunksize=4))

    unsure = [f['key'] for f in found if f['like'] < SURE or f.get('mouth_like', 1) < SURE]
    if unsure:
        print('look closely at', *unsure, sep='\n  ')
    new_eyes = [' '.join([f['key']] + [str(v) for box in f['eyes'] for v in box] + f['options']) for f in found if f['eyes_off'] > 1]
    new_mouths = [' '.join([f['key']] + [str(v) for v in f['mouth']] + ['nose=' + ','.join(str(v) for v in f['nose'])] +
                           f['mouth_options']) for f in found if 'mouth' in f and f['mouth_off'] > 1]
    write(eye_file, eyes_kept, new_eyes)
    write(mouth_file, mouths_kept, new_mouths)
    print(len(found), 'grown-out poses:', len(new_eyes), 'eye lines and', len(new_mouths), 'mouth lines')

    if len(sys.argv) > 2:
        size, across = 170, 18
        sheet = Image.new('RGB', (size * across, size * ((len(found) + across - 1) // across)), 'white')
        for i, f in enumerate(found):
            face = Image.fromarray(read(f['grown']).astype(np.uint8))
            draw = ImageDraw.Draw(face)
            for box in f['eyes']:
                draw.rectangle(box, outline=(0, 200, 0), width=2)
            if 'mouth' in f:
                draw.rectangle(f['mouth'], outline=(220, 0, 0), width=2)
                draw.rectangle(f['nose'], outline=(0, 0, 220), width=2)
            boxes = f['eyes'] + ([f['mouth']] if 'mouth' in f else [])
            middle = (min(b[0] for b in boxes) + max(b[2] for b in boxes)) / 2, (min(b[1] for b in boxes) + max(b[3] for b in boxes)) / 2
            half = max(max(b[2] for b in boxes) - min(b[0] for b in boxes), max(b[3] for b in boxes) - min(b[1] for b in boxes)) * 0.62
            face = face.crop([int(middle[0] - half), int(middle[1] - half), int(middle[0] + half), int(middle[1] + half)])
            sheet.paste(face.resize((size - 4, size - 4), Image.LANCZOS), (size * (i % across), size * (i // across)))
        sheet.save(sys.argv[2])


if __name__ == '__main__':
    main()
