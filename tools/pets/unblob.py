"""Takes the grey blobs out of the Domestic shorthair drawings.

ChatGPT's coats of this breed came with soft grey patches on a cheek and around one eye: the fur mixed with one grey
(G below). Each pixel on the line between the fur and that grey is unmixed back to the fur (with its small residual,
so texture survives), the blob's faint rim and rounding become the fur, and line art and the iris, which are not on
that line, are left alone. White fur is nearly that grey itself, so a white drawing takes the blob pixels and each
one's share of grey from the same drawing in Cream. Gray needs nothing (its blobs are its own colour). Results are
saved back as palette PNGs like the rest of the art.

Usage: python3 -I tools/pets/unblob.py unity/Assets/Resources/BAIby/PetArt/Cat/DomesticShorthair
"""
import sys, io
import numpy as np
from PIL import Image
from scipy import ndimage
G = np.array([112., 107., 108.])

def sat(c):
    return (c.max(-1) - c.min(-1)) / np.maximum(c.max(-1), 1)

def rim(rgb, op, zone, done, F, wide):
    """The blob's faint rim: near-fur pixels around it that are neither line art nor iris; a little further out,
    only the ones greyer than the fur."""
    dist = np.linalg.norm(rgb - F, axis=-1)
    luma = rgb @ np.array([.299, .587, .114])
    iris = (rgb[..., 1] > rgb[..., 0] + 12) & (rgb[..., 1] > rgb[..., 2] + 25)
    near = zone | (wide & ((sat(rgb) < sat(F) - 0.04) | (dist < 20)))
    return near & op & ~done & (dist < 70) & (luma > 0.72 * (F @ np.array([.299, .587, .114]))) & ~iris

def fix(path, write=False):
    img = Image.open(path).convert('RGBA')
    im = np.array(img).astype(float)
    rgb, op = im[..., :3], im[..., 3] > 200
    # fur: the most common opaque colour
    cols, cnt = np.unique(rgb[op].astype(int), axis=0, return_counts=True)
    F = cols[np.argmax(cnt)].astype(float)
    d = F - G
    if np.dot(d, d) < 400:
        return img, 0
    a_proj = ((rgb - G) @ d) / np.dot(d, d)          # 1 at the fur, 0 at the grey
    a = 1 - a_proj                                     # share of grey
    resid = np.linalg.norm(rgb - (G + a_proj[..., None] * d), axis=-1)
    core = op & (a > 0.45) & (resid < 10)
    lab, n = ndimage.label(core)
    if n == 0:
        return img, 0
    sizes = ndimage.sum(core, lab, range(1, n + 1))
    keep = np.isin(lab, 1 + np.nonzero(sizes >= 25)[0])
    zone = ndimage.binary_dilation(keep, iterations=7)
    fixme = zone & op & (a > 0.04) & (a < 1.15) & (resid < 18)
    out = rgb.copy()
    out[fixme] = (F + (rgb - (G + a_proj[..., None] * d)))[fixme]
    wide = ndimage.binary_dilation(keep, iterations=12)
    edge = rim(rgb, op, zone, fixme, F, wide)
    out[edge] = F
    fixme = fixme | edge
    # What is left a few levels off the fur around the blob is the unmix's rounding: it becomes the fur.
    snap = wide & op & (np.linalg.norm(out - F, axis=-1) < 14)
    out[snap] = F
    fixme = fixme | snap
    im[..., :3] = np.clip(out, 0, 255)
    res = Image.fromarray(im.round().astype(np.uint8), 'RGBA')
    if write:
        buf = io.BytesIO(); res.save(buf, 'PNG', optimize=True)
        open(path, 'wb').write(buf.getvalue())
    return res, int(fixme.sum())

def stencil(path):
    """The blob pixels of a drawing and each one's share of grey (from a coat whose fur stands apart from the grey)."""
    im = np.array(Image.open(path).convert('RGBA')).astype(float)
    rgb, op = im[..., :3], im[..., 3] > 200
    cols, cnt = np.unique(rgb[op].astype(int), axis=0, return_counts=True)
    F = cols[np.argmax(cnt)].astype(float)
    d = F - G
    a_proj = ((rgb - G) @ d) / np.dot(d, d)
    resid = np.linalg.norm(rgb - (G + a_proj[..., None] * d), axis=-1)
    core = op & (1 - a_proj > 0.45) & (resid < 10)
    lab, n = ndimage.label(core)
    sizes = ndimage.sum(core, lab, range(1, n + 1)) if n else []
    keep = np.isin(lab, 1 + np.nonzero(np.asarray(sizes) >= 25)[0]) if n else core
    zone = ndimage.binary_dilation(keep, iterations=7)
    mask = zone & op & (1 - a_proj > 0.04) & (1 - a_proj < 1.15) & (resid < 18)
    return mask, np.clip(1 - a_proj, 0, 1), rim(rgb, op, zone, mask, F, ndimage.binary_dilation(keep, iterations=12))

def fix_like(path, template, write=False):
    """A coat whose fur is near the grey (white): takes the blobs from the same drawing in another coat."""
    mask, share, edge = stencil(template)
    img = Image.open(path).convert('RGBA')
    im = np.array(img).astype(float)
    rgb, op = im[..., :3], im[..., 3] > 200
    cols, cnt = np.unique(rgb[op].astype(int), axis=0, return_counts=True)
    F = cols[np.argmax(cnt)].astype(float)
    m = mask & op
    rgb[m] = np.clip(rgb[m] + share[m][:, None] * (F - G), 0, 255)
    e = edge & op & ~m & (np.linalg.norm(rgb - F, axis=-1) < 70)
    rgb[e] = F
    m = m | e
    snap = ndimage.binary_dilation(mask, iterations=5) & op & (np.linalg.norm(rgb - F, axis=-1) < 14)
    rgb[snap] = F
    m = m | snap
    im[..., :3] = rgb
    res = Image.fromarray(im.round().astype(np.uint8), 'RGBA')
    if write:
        buf = io.BytesIO(); res.save(buf, 'PNG', optimize=True)
        open(path, 'wb').write(buf.getvalue())
    return res, int(m.sum())


def save_palette(path):
    img = Image.open(path).convert('RGBA')
    q = img.quantize(colors=256, method=Image.Quantize.FASTOCTREE, dither=Image.Dither.NONE)
    buf = io.BytesIO(); q.save(buf, 'PNG', optimize=True)
    open(path, 'wb').write(buf.getvalue())


if __name__ == '__main__':
    root = sys.argv[1].rstrip('/') + '/'
    poses = ['YoungAwake', 'GrownAwake', 'YoungRest', 'GrownRest']
    for variant in ['', 'Fluffy/', 'Overgrown/']:
        for pose in poses:
            # White first: its stencil comes from Cream before Cream is changed.
            target, template = root + f'White/{variant}{pose}.bytes', root + f'Cream/{variant}{pose}.bytes'
            if fix_like(target, template)[1]:
                fix_like(target, template, write=True)
                save_palette(target)
                print('fixed', target)
            for coat in ['Black', 'Cream', 'Ginger']:
                path = root + f'{coat}/{variant}{pose}.bytes'
                if fix(path)[1]:
                    fix(path, write=True)
                    save_palette(path)
                    print('fixed', path)
