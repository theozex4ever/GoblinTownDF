"""Shared helpers for the Goblin Town terrain generators: wrapping stamps, even scatter and ragged tone fields."""
import os
import sys
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", "..", ".."))
sys.path.insert(0, os.path.join(ROOT, "tools", "prototypes", "art-36", "generator"))
from px import Rng, hexc, ramp, to_img, value_noise  # noqa: E402

TERRAIN = os.path.join(ROOT, "game", "art", "terrain")
T = 36          # art tile
TILES = 16      # an atlas is this many tiles square
A = T * TILES   # atlas size in art pixels


def stamp(canvas, x, y, rows, legend):
    """Draw a character map at (x, y), wrapping round the canvas. '.' and unknown-to-legend None are left clear."""
    h, w = canvas.shape[:2]
    for j, r in enumerate(rows):
        for i, ch in enumerate(r):
            if ch == ".":
                continue
            canvas[(y + j) % h, (x + i) % w] = legend[ch]


def scatter(rng, size, spacing, skip=0.0):
    """Points about `spacing` apart on a wrapping square: one per jittered grid cell, so none crowd and none leave a bald patch."""
    n = max(1, int(round(size / spacing)))
    cell = size / n
    pts = []
    for j in range(n):
        for i in range(n):
            if rng.f() < skip:
                continue
            pts.append((int((i + rng.f(0.05, 0.95)) * cell) % size, int((j + rng.f(0.05, 0.95)) * cell) % size))
    return pts


def field(seed, size=A, broad=96, fine=12, ragged=0.16):
    """A wrapping noise field in about [0,1] whose level lines are ragged at pixel-cluster scale, never smooth blobs."""
    n = value_noise(size, size, broad, seed, 2)
    n = (n - n.min()) / (n.max() - n.min())
    r = value_noise(size, size, fine, seed + 101, 2)
    return n + (r - 0.5) * ragged * 2


def despeckle(index, passes=2):
    """Lone pixels and one-pixel spurs take their neighbours' tone, so patches read as clusters."""
    for _ in range(passes):
        nb = [np.roll(index, 1, 0), np.roll(index, -1, 0), np.roll(index, 1, 1), np.roll(index, -1, 1)]
        same = sum((n == index).astype(int) for n in nb)
        lone = same <= 1
        # take the commonest neighbour
        counts = [sum((m == n).astype(int) for m in nb) for n in nb]
        best = nb[0].copy()
        top = counts[0].copy()
        for n, c in zip(nb[1:], counts[1:]):
            better = c > top
            best = np.where(better, n, best)
            top = np.where(better, c, top)
        index = np.where(lone, best, index)
    return index


def save(name, arr):
    os.makedirs(TERRAIN, exist_ok=True)
    to_img(arr).save(os.path.join(TERRAIN, name + ".png"))
    print("wrote", name)
