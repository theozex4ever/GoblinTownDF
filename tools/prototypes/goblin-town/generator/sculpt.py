"""Figures sculpted from distance fields, lit, then resolved to pixels.

A figure is a list of parts (capsules, ellipsoids, boxes) with a material each. Rays march onto it from a raised camera; a key light from the top
left, a cold rim from behind and contact shadow give a lightness, and every final pixel takes ONE step of ONE material's ramp, so the result is
clean pixel art with real weight rather than a shrunken render.
"""
import numpy as np
from PIL import Image

INK = (13, 11, 10, 255)


def hexrgb(h):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


def v(*a):
    return np.array(a, dtype=np.float32)


def hash3(p, s):
    q = np.floor(p / s).astype(np.int64)
    n = (q[:, 0] * 73856093) ^ (q[:, 1] * 19349663) ^ (q[:, 2] * 83492791)
    return ((n * 1103515245 + 12345) & 0x7FFFFFFF) / 0x7FFFFFFF


def capsule(a, b, ra, rb=None):
    a, b = v(*a), v(*b)
    rb = ra if rb is None else rb
    ab = b - a
    l2 = float(ab @ ab) + 1e-6

    def f(p):
        t = np.clip(((p - a) @ ab) / l2, 0, 1)
        d = np.linalg.norm(p - a - t[:, None] * ab, axis=1)
        return d - (ra + (rb - ra) * t)
    return f


def ellipsoid(c, r, yaw=0, pitch=0, roll=0):
    c, r = v(*c), v(*r)
    R = rot(yaw, pitch, roll)

    def f(p):
        q = (p - c) @ R
        k0 = np.linalg.norm(q / r, axis=1)
        k1 = np.linalg.norm(q / (r * r), axis=1) + 1e-6
        return k0 * (k0 - 1.0) / k1
    return f


def box(c, h, rad=0.3, yaw=0, pitch=0, roll=0):
    c, h = v(*c), v(*h)
    R = rot(yaw, pitch, roll)

    def f(p):
        q = np.abs((p - c) @ R) - h + rad
        return np.linalg.norm(np.maximum(q, 0), axis=1) + np.minimum(q.max(axis=1), 0) - rad
    return f


def blade(points, thick, normal=(0, 0, 1)):
    """A flat convex polygon in a plane, for ears, blades and rags: points are 3D, convex, in order."""
    P = np.array(points, dtype=np.float32)
    c = P.mean(axis=0)
    n = np.linalg.svd(P - c)[2][2].astype(np.float32)          # best-fit plane: the points need not be exactly flat
    edges = []
    for i in range(len(P)):
        a, b = P[i], P[(i + 1) % len(P)]
        e = np.cross(b - a, n); e /= np.linalg.norm(e) + 1e-6
        if (c - a) @ e > 0:
            e = -e
        edges.append((a, e))

    def f(p):
        d = np.abs((p - c) @ n) - thick
        for a, e in edges:
            d = np.maximum(d, (p - a) @ e)
        return d
    return f


def rot(yaw, pitch=0, roll=0):
    y, x, z = np.radians([yaw, pitch, roll])
    Ry = np.array([[np.cos(y), 0, np.sin(y)], [0, 1, 0], [-np.sin(y), 0, np.cos(y)]])
    Rx = np.array([[1, 0, 0], [0, np.cos(x), -np.sin(x)], [0, np.sin(x), np.cos(x)]])
    Rz = np.array([[np.cos(z), -np.sin(z), 0], [np.sin(z), np.cos(z), 0], [0, 0, 1]])
    return (Ry @ Rx @ Rz).astype(np.float32)


def smin(a, b, k):
    h = np.clip(0.5 + 0.5 * (b - a) / k, 0, 1)
    return b + (a - b) * h - k * h * (1 - h)


class Figure:
    """Parts sharing a group blend into one another; groups meet hard. Cuts carve the group they name."""

    def __init__(self):
        self.parts = []
        self.cuts = []

    def add(self, mat, f, group="skin", k=1.2):
        self.parts.append((mat, f, group, k))
        return self

    def cut(self, f, group, k=0.5):
        self.cuts.append((f, group, k))
        return self

    def field(self, p, want_mat=False):
        groups, best, mats = {}, {}, {}
        for i, (mat, f, g, k) in enumerate(self.parts):
            d = f(p)
            if g not in groups:
                groups[g] = d
                best[g], mats[g] = d.copy(), np.full(len(p), i)
            else:
                m = d < best[g]
                mats[g] = np.where(m, i, mats[g]); best[g] = np.minimum(best[g], d)
                groups[g] = smin(groups[g], d, k)
        for f, g, k in self.cuts:
            if g in groups:
                groups[g] = -smin(-groups[g], f(p), k)
        D = np.stack(list(groups.values()))
        d = D.min(axis=0)
        if not want_mat:
            return d
        M = np.stack(list(mats.values()))
        return d, M[D.argmin(axis=0), np.arange(len(p))]


def render(fig, ramps, w, h, yaw=-34, tilt=27, ss=6, key=(-0.42, 0.66, 0.74), origin=(0, 0), scale=1.0, grit=0.055, gain=1.0, ink=True):
    """origin: where the figure's ground point lands, in final pixels from the bottom centre. Returns an RGBA image."""
    W, H = w * ss, h * ss
    xs = ((np.arange(W) + 0.5) / ss - w / 2 - origin[0]) / scale
    ys = ((h - (np.arange(H) + 0.5) / ss) - origin[1]) / scale
    X, Y = np.meshgrid(xs, ys)
    view = rot(0, -tilt)                     # the camera looks down by `tilt`
    right, up, back = view @ v(1, 0, 0), view @ v(0, 1, 0), view @ v(0, 0, 1)
    body = rot(yaw)
    O = X.reshape(-1, 1) * right + Y.reshape(-1, 1) * up + 70 * back
    D = -back
    Ob, Db = O @ body, D @ body
    n = len(Ob)
    t = np.zeros(n, np.float32)
    alive = np.ones(n, bool); hit = np.zeros(n, bool)
    for _ in range(110):
        idx = np.nonzero(alive)[0]
        if not len(idx):
            break
        d = fig.field(Ob[idx] + t[idx, None] * Db)
        done = d < 0.03
        hit[idx[done]] = True
        t[idx] += np.maximum(d, 0.02) * 0.8
        alive[idx[done]] = False
        alive[idx[t[idx] > 150]] = False
    idx = np.nonzero(hit)[0]
    P = Ob[idx] + t[idx, None] * Db
    _, mat = fig.field(P, want_mat=True)
    e = 0.12
    N = np.stack([fig.field(P + v(*a) * e) - fig.field(P - v(*a) * e) for a in ((1, 0, 0), (0, 1, 0), (0, 0, 1))], axis=1)
    N /= np.linalg.norm(N, axis=1, keepdims=True) + 1e-6
    K = v(*key); K = (K / np.linalg.norm(K)) @ body
    R = v(0.75, 0.35, -0.75); R = (R / np.linalg.norm(R)) @ body
    E = back @ body
    # contact shadow along the key light, and occlusion along the normal
    sh = np.ones(len(P)); s = np.full(len(P), 0.8)
    for _ in range(26):
        d = fig.field(P + N * 0.25 + s[:, None] * K)
        sh = np.minimum(sh, np.clip(5.0 * d / s, 0, 1)); s += np.clip(d, 0.25, 2.5)
    ao = np.zeros(len(P))
    for j, r in enumerate((0.7, 1.6, 3.2)):
        ao += (r - np.clip(fig.field(P + N * r), 0, r)) / r * (0.5, 0.32, 0.22)[j]
    ao = np.clip(1 - ao, 0.12, 1)
    lam = np.clip(N @ K, 0, 1) * (0.25 + 0.75 * sh)
    sky = 0.5 + 0.5 * (N @ (v(0, 1, 0) @ body))
    rim = np.clip(N @ R, 0, 1) * np.clip(1 - np.abs(N @ E), 0, 1) ** 1.5
    L = (0.74 * lam + 0.26 * sky * ao) * (0.45 + 0.55 * ao) * gain
    L += grit * ((hash3(P, 1.15) - 0.5) + 0.7 * (hash3(P + 31.7, 2.3) - 0.5))
    names = [m for m, *_ in fig.parts]
    uniq = sorted(set(names)); part2u = np.array([uniq.index(m) for m in names])
    um = part2u[mat]
    # resolve: one material, one ramp step per final pixel
    fx, fy = (idx % W) // ss, (idx // W) // ss
    cell = fy * w + fx
    cover = np.bincount(cell, minlength=w * h) / ss ** 2
    votes = np.stack([np.bincount(cell, weights=(um == u), minlength=w * h) for u in range(len(uniq))])
    win = votes.argmax(axis=0)
    same = um == win[cell]
    cnt = np.bincount(cell, weights=same, minlength=w * h) + 1e-6
    lum = np.bincount(cell, weights=L * same, minlength=w * h) / cnt
    rm = np.bincount(cell, weights=rim * same, minlength=w * h) / cnt
    dep = np.bincount(cell, weights=t[idx], minlength=w * h) / (np.bincount(cell, minlength=w * h) + 1e-6)
    solid = (cover >= 0.5).reshape(h, w)
    dep = np.where(solid, dep.reshape(h, w), 1e3)
    out = np.zeros((h, w, 4), np.uint8)
    lum, rm, win = lum.reshape(h, w), rm.reshape(h, w), win.reshape(h, w)
    for y in range(h):
        for x in range(w):
            if not solid[y, x]:
                continue
            ramp = ramps[uniq[win[y, x]]]
            q = lum[y, x]
            # a form in front of another throws a dark seam on the one behind, so limbs separate
            for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
                a, b = y + dy, x + dx
                if 0 <= a < h and 0 <= b < w and solid[a, b] and dep[y, x] - dep[a, b] > 2.6 / scale:
                    q *= 0.42
                    break
            lift = ramps.get('lift', {}).get(uniq[win[y, x]], 1.0)
            i = int(np.clip(q * lift * len(ramp) * 1.2, 0, len(ramp) - 1))
            c = hexrgb(ramp[i])
            if rm[y, x] > 0.34 and "rim" in ramps:
                c = tuple(int(a * 0.45 + b * 0.55) for a, b in zip(c, hexrgb(ramps["rim"])))
            out[y, x] = (*c, 255)
    if ink:
        for y in range(h):
            for x in range(w):
                if not solid[y, x] and any(0 <= y + b < h and 0 <= x + a < w and solid[y + b, x + a] for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                    out[y, x] = INK
    return Image.fromarray(out)


def project(p, w, h, yaw=-34, tilt=27, origin=(0, 0), scale=1.0):
    """Where a point of the figure lands, in final pixels."""
    q = rot(yaw) @ v(*p)
    view = rot(0, -tilt)
    return (float(q @ (view @ v(1, 0, 0))) * scale + w / 2 + origin[0], h - (float(q @ (view @ v(0, 1, 0))) * scale + origin[1]))
