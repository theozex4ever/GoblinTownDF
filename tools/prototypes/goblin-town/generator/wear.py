"""Wear: the pass that takes new, bright Room art and makes it old, filthy and cold.

Each sheet's light and dark is read off and repainted with one short muted ramp per Room, keeping a little of the
drawing's own hue. Ground also takes standing stains and scuffs, in hard-edged steps so that it stays pixel art.
"""
import numpy as np

from px import hexc, value_noise

RAMPS = {
    # bare timber, left out in the wet
    "pile": "#0d0b09 #1d1814 #2f2820 #42382d #574b3d #6f6251 #8d7f6b",
    # muck
    "grub-pit": "#0b0b08 #16160f #24231a #343224 #474330 #5f5a41 #807959",
    # black loam, always damp
    "fungus-farm": "#0a080a #151114 #221b20 #31272d #44383e #5b4e53 #7a6c6f",
    # boards that have soaked up every spilled barrel
    "brewery": "#0c0807 #1a100d #2a1a15 #3c261f #52362c #6c4c3f #8f6c5b",
    # straw that should have been changed last winter
    "sleeping-heap": "#0d0b07 #1d1910 #2f291a #443b26 #5c5135 #776b48 #988b64",
    # cut and field stone
    "stone": "#0d0e0e #1b1c1c #2c2d2c #3f403e #555551 #6f6e68 #908e85",
}
EDGE = {"grub-pit": "stone", "fungus-farm": "pile"}


def light(a):
    return (a[..., 0] * 0.30 + a[..., 1] * 0.59 + a[..., 2] * 0.11) / 255


def repaint(a, ramp, level, keep, gain, steps=13):
    """a in the colours of ramp, where level (0 to 1) says how light each pixel is, with keep of a's own colour left in."""
    stops = np.array([hexc(c)[:3] for c in RAMPS[ramp].split()], float)
    q = np.round(np.clip(level * gain, 0, 1) * (steps - 1)) / (steps - 1) * (len(stops) - 1)
    i = np.minimum(q.astype(int), len(stops) - 2)
    base = stops[i] + (stops[i + 1] - stops[i]) * (q - i)[..., None]
    own = a[..., :3].astype(float)
    grey = light(a)[..., None] * 255
    tinted = base + (own - grey) * keep
    out = a.copy()
    out[..., :3] = np.clip(tinted, 0, 255).round().astype(np.uint8)
    return out


def level(a, lo, hi):
    """The light of a, stretched so that its own darkest tenth is lo and its lightest is hi."""
    L = light(a)
    seen = L[a[..., 3] > 200]
    p, q = np.percentile(seen, 8), np.percentile(seen, 97)
    return lo + (L - p) / max(q - p, 0.02) * (hi - lo)


def ground(a, name, seed, lo=0.14, hi=0.60):
    h, w = a.shape[:2]
    L = level(a, lo, hi)
    damp = value_noise(w, h, 36, seed, 3)
    L = L - np.where(damp > 0.60, 0.055, 0) - np.where(damp > 0.70, 0.055, 0)
    worn = value_noise(w, h, 24, seed + 7, 3)
    L = L + np.where(worn > 0.66, 0.045, 0)
    grit = np.random.default_rng(seed + 3).random((h, w))
    L = L - np.where(grit > 0.982, 0.09, 0) + np.where(grit < 0.010, 0.07, 0)
    return repaint(a, name, L, keep=0.10, gain=1.0)


def border(a, name):
    h, w = a.shape[:2]
    out = repaint(a, EDGE.get(name, name), level(a, 0.10, 0.82), keep=0.12, gain=1.0)
    return out


def thing(a):
    """A prop keeps more of its own colour than the ground does, so it can still be told from it."""
    out = a.astype(float)
    grey = light(a)[..., None] * 255
    rgb = grey + (out[..., :3] - grey) * 0.48
    rgb = rgb * 0.80 * np.array([1.0, 0.985, 0.95])
    out[..., :3] = np.clip(np.where(rgb > 150, 150 + (rgb - 150) * 0.45, rgb), 0, 255)
    return out.round().astype(np.uint8)
