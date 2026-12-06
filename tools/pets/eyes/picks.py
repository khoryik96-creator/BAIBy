import sys, glob, json
import numpy as np
from PIL import Image
from scipy import ndimage as nd
root = sys.argv[1]; S = sys.argv[2]
c1 = json.load(open(S + '/num1.json')); c2 = json.load(open(S + '/num2.json'))
picks = {
 'Dog/Beagle/GrownAwake': (2, 1), 'Dog/Beagle/YoungAwake': (0, 1), 'Dog/BorderCollie/GrownAwake': (1, 0), 'Dog/BorderCollie/YoungAwake': (2, 1),
 'Dog/Corgi/GrownAwake': (1, 2), 'Dog/Corgi/YoungAwake': (0, 1), 'Dog/Dachshund/GrownAwake': (1, 0), 'Dog/Dachshund/YoungAwake': (1, 0),
 'Dog/Dalmatian/GrownAwake': (1, 0), 'Dog/Dalmatian/YoungAwake': (2, 1), 'Dog/Golden/GrownAwake': (2, 1), 'Dog/Golden/YoungAwake': (1, 0),
 'Dog/Husky/GrownAwake': (3, 2), 'Dog/MixedBreed/GrownAwake': (1, 0), 'Dog/MixedBreed/YoungAwake': (1, 0), 'Dog/Samoyed/GrownAwake': (1, 0),
 'Dog/Samoyed/YoungAwake': (0, 1), 'Dog/Shiba/GrownAwake': (8, 6), 'Dog/Shiba/YoungAwake': (2, 3), 'Hamster/Campbells/GrownAwake': (3, 2),
 'Hamster/WinterWhite/GrownAwake': (1, 0)}
def eye(ims, L, inv, cx, cy, R):
    al = ims[0][..., 3] > 200
    m = (((L < 120) | (L > 215)) & inv & al)
    y0, x0 = max(0, int(cy - R)), max(0, int(cx - R))
    sub = nd.binary_closing(m[y0:int(cy + R), x0:int(cx + R)], iterations=2)
    sub = nd.binary_opening(sub, iterations=1)
    lab, _ = nd.label(sub)
    ky, kx = int(cy) - y0, int(cx) - x0
    k = lab[ky, kx]
    if k == 0:
        d = nd.distance_transform_edt(lab == 0, return_indices=True)[1]; k = lab[d[0][ky, kx], d[1][ky, kx]]
    ys, xs = np.nonzero(lab == k)
    return [int(x0 + xs.min()), int(y0 + ys.min()), int(x0 + xs.max()), int(y0 + ys.max())]
out = {}
for k, (i, j) in picks.items():
    c = (c1.get(k) or c2.get(k)); A, B = c[i], c[j]
    if A[0] > B[0]: A, B = B, A
    sp, br, pose = k.split('/')
    fs = sorted(glob.glob(f'{root}/{sp}/{br}/*/{pose}.bytes'))
    ims = [np.asarray(Image.open(f).convert('RGBA')).astype(float) for f in fs]
    Ls = [im[..., :3] @ [0.299, 0.587, 0.114] for im in ims]; L = Ls[0]
    inv = np.ones(L.shape, bool)
    for im in ims[1:]: inv &= np.abs(im[..., :3] - ims[0][..., :3]).sum(-1) < 40
    R = (B[0] - A[0]) * 0.5
    side = (B[0] - A[0]) * 0.66
    def clip(b, h):
        sx0, sy0 = h[0] - side / 2, h[1] + 0.1 * side - side / 2
        return [int(max(b[0], sx0)), int(max(b[1], sy0)), int(min(b[2], sx0 + side)), int(min(b[3], sy0 + side))]
    out[k] = [clip(eye(ims, L, inv, A[0], A[1], R), A), clip(eye(ims, L, inv, B[0], B[1], R), B)]
auto = json.load(open(S + '/eyes_all.json'))
auto.pop('Cat/DomesticShorthair/GrownAwake', None)
auto.update(out)
json.dump(auto, open(S + '/eyes_final.json', 'w'), indent=1, sort_keys=True)
print(len(auto))
