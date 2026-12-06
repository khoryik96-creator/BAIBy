# Usage: python3 -I tools/pets/import_groom.py <release folder with Cats/ and Dogs/> <repo> [write]
# Imports the grooming release: {Species}/{Breed}/{Coat}/{Fluffy|Overgrown}/{Pose}.bytes, 256-colour PNG, with the
# same floor shift (and, for the Domestic Shorthair, the same growth about the floor point) the shipped Neat art got.
# The transform is found per breed and pose by matching the release's Neat image to the shipped drawing.
import sys, os, uuid
from PIL import Image, ImageChops, ImageStat
src, repo, write = sys.argv[1], sys.argv[2], len(sys.argv) > 3 and sys.argv[3] == 'write'
art = f'{repo}/unity/Assets/Resources/BAIby/PetArt'
PACKS = {'Cats': 'Cat', 'Dogs': 'Dog'}
def floor_shift(im):
    a = im.getchannel('A').point(lambda v: 255 if v > 40 else 0)
    margin = im.size[1] - a.getbbox()[3]
    return margin - 4 if margin > 8 else 0
def grow(im, factor):
    if factor <= 1.001: return im
    W, H = im.size
    big = im.resize((round(W * factor), round(H * factor)), Image.LANCZOS)
    out = Image.new('RGBA', im.size, (0, 0, 0, 0))
    out.paste(big, (round(W / 2 - W * factor / 2), round((H - 4) - (H - 4) * factor)), big)
    return out
def transform(im, shift, factor):
    if shift:
        moved = Image.new('RGBA', im.size, (0, 0, 0, 0)); moved.paste(im, (0, shift)); im = moved
    return grow(im, factor)
def grow_factor(im, shift):
    im = transform(im, shift, 1.0)
    a = im.getchannel('A').point(lambda v: 255 if v > 40 else 0).getbbox()
    return min(1.35, (im.size[1] - 12) / (a[3] - a[1]), (im.size[0] - 8) / (a[2] - a[0]))
def diff(a, b): return ImageStat.Stat(ImageChops.difference(a.getchannel('A'), b.getchannel('A'))).mean[0]
def meta_bytes(path):
    if os.path.exists(path + '.meta'): return
    with open(path + '.meta', 'w') as f:
        f.write('fileFormatVersion: 2\nguid: %s\nTextScriptImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n' % uuid.uuid4().hex)
def meta_folder(path):
    if not os.path.exists(path + '.meta'):
        with open(path + '.meta', 'w') as f:
            f.write('fileFormatVersion: 2\nguid: %s\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n' % uuid.uuid4().hex)
worst = 0; count = 0; total = 0
for pack, sp in PACKS.items():
    for breed in sorted(os.listdir(f'{src}/{pack}')):
        if breed == 'Previews' or not os.path.isdir(f'{src}/{pack}/{breed}'): continue
        coats = sorted(c for c in os.listdir(f'{src}/{pack}/{breed}'))
        for pose in ('YoungAwake', 'YoungRest', 'GrownAwake', 'GrownRest'):
            neats = {c: Image.open(f'{src}/{pack}/{breed}/{c}/{pose}/Neat.png').convert('RGBA') for c in coats}
            shipped = {c: Image.open(f'{art}/{sp}/{breed}/{c}/{pose}.bytes').convert('RGBA') for c in coats}
            # The shipped transform came from one coat (the breed's first drawing): try each coat's and keep the best.
            best = None
            for c in coats:
                shift = floor_shift(neats[c])
                factor = grow_factor(neats[c], shift) if breed == 'DomesticShorthair' else 1.0
                score = max(diff(transform(neats[k], shift, factor), shipped[k]) for k in coats)
                if best is None or score < best[0]: best = (score, shift, factor)
            score, shift, factor = best
            worst = max(worst, score)
            if score > 2: print('poor match', breed, pose, round(score, 2), shift, round(factor, 3))
            for c in coats:
                for state in ('Fluffy', 'Overgrown'):
                    im = transform(Image.open(f'{src}/{pack}/{breed}/{c}/{pose}/{state}.png').convert('RGBA'), shift, factor)
                    dest = f'{art}/{sp}/{breed}/{c}/{state}/{pose}.bytes'
                    if write:
                        os.makedirs(os.path.dirname(dest), exist_ok=True); meta_folder(os.path.dirname(dest))
                        im.quantize(colors=256, method=Image.Quantize.FASTOCTREE, dither=Image.Dither.NONE).save(dest, format='PNG', optimize=True)
                        meta_bytes(dest); total += os.path.getsize(dest)
                    count += 1
print('images', count, 'worst alpha mismatch', round(worst, 3), 'bytes', total)
