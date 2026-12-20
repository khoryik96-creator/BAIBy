# Usage: python3 -I tools/pets/import_wish.py <expanded art/pet-wish packs> <repo> [write]
# Imports the Pet Wish breeds' room art (art/pet-wish-five: the Persian, Norwegian Forest Cat, French Bulldog, Shih Tzu
# and Pekingese): PetArt/{Species}/{Breed}/{Coat}[/{Fluffy|Overgrown}]/{Pose}.png and
# PetArt/{Species}/{Breed}/Wear/{Accessory}/{Pose}.png become .bytes files under Resources/BAIby/PetArt as 256-colour PNGs,
# and the pack's Eyes.add.txt and Mouths.add.txt rows are appended to Eyes.txt and Mouths.txt (once). A pose that floats
# more than 8 pixels above the bottom is lowered to the 4-pixel margin, the same shift for every coat, grown-out state
# and wear layer of that breed and pose, so the wear keeps its place.
import sys, os, uuid
from PIL import Image
src, repo, write = sys.argv[1], sys.argv[2], len(sys.argv) > 3 and sys.argv[3] == 'write'
art = f'{repo}/unity/Assets/Resources/BAIby/PetArt'
POSES = ('YoungAwake', 'YoungRest', 'GrownAwake', 'GrownRest')

def floor_margin(im):
    a = im.getchannel('A').point(lambda v: 255 if v > 40 else 0)
    return im.size[1] - a.getbbox()[3]

def meta_bytes(path):
    if os.path.exists(path + '.meta'): return
    with open(path + '.meta', 'w') as f:
        f.write('fileFormatVersion: 2\nguid: %s\nTextScriptImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n' % uuid.uuid4().hex)

def meta_folder(path):
    if not os.path.exists(path + '.meta'):
        with open(path + '.meta', 'w') as f:
            f.write('fileFormatVersion: 2\nguid: %s\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n' % uuid.uuid4().hex)

def folders(dest):
    parts = os.path.relpath(os.path.dirname(dest), art).split(os.sep)
    for i in range(1, len(parts) + 1):
        path = os.path.join(art, *parts[:i])
        os.makedirs(path, exist_ok=True); meta_folder(path)

count = total = 0
for sp in ('Cat', 'Dog'):
    root = f'{src}/PetArt/{sp}'
    if not os.path.isdir(root): continue
    for breed in sorted(os.listdir(root)):
        coats = sorted(c for c in os.listdir(f'{root}/{breed}') if c != 'Wear')
        for pose in POSES:
            # Every coat shares the drawing, so the first coat's neat pose sets the shift for the breed and pose.
            margin = floor_margin(Image.open(f'{root}/{breed}/{coats[0]}/{pose}.png').convert('RGBA'))
            shift = margin - 4 if margin > 8 else 0
            jobs = [(f'{root}/{breed}/{c}/{pose}.png', f'{art}/{sp}/{breed}/{c}/{pose}.bytes') for c in coats]
            jobs += [(f'{root}/{breed}/{c}/{state}/{pose}.png', f'{art}/{sp}/{breed}/{c}/{state}/{pose}.bytes')
                     for c in coats for state in ('Fluffy', 'Overgrown')]
            wear = f'{root}/{breed}/Wear'
            if os.path.isdir(wear):
                jobs += [(f'{wear}/{w}/{pose}.png', f'{art}/{sp}/{breed}/Wear/{w}/{pose}.bytes') for w in sorted(os.listdir(wear))]
            for source, dest in jobs:
                if not os.path.exists(source): continue
                im = Image.open(source).convert('RGBA')
                if shift:
                    moved = Image.new('RGBA', im.size, (0, 0, 0, 0)); moved.paste(im, (0, shift)); im = moved
                if write:
                    folders(dest)
                    im.quantize(colors=256, method=Image.Quantize.FASTOCTREE, dither=Image.Dither.NONE).save(dest, format='PNG', optimize=True)
                    meta_bytes(dest); total += os.path.getsize(dest)
                count += 1
            if shift: print('lowered', sp, breed, pose, shift)

# The eye and mouth rows (top-left pixels of the awake poses), shifted down with their pose.
for name in ('Eyes', 'Mouths'):
    add = f'{src}/PetArt/{name}.add.txt'
    if not os.path.exists(add): continue
    table = f'{art}/{name}.txt'
    have = open(table).read()
    rows = [r for r in open(add).read().splitlines() if r.strip() and not r.startswith('#') and r.split()[0] + ' ' not in have]
    if write and rows:
        with open(table, 'a') as f:
            f.write(('' if have.endswith('\n') else '\n') + '# The Pet Wish breeds (art/pet-wish-five, tools/pets/import_wish.py).\n' + '\n'.join(rows) + '\n')
    print(name, 'rows added', len(rows))
print('images', count, 'bytes', total)
