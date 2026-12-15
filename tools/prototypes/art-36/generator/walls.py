"""Wall edge sheets for quarter-tile autotiling, and the floor shadow sheet.

Edge sheet: 4 pieces in a row, 36 px each, each piece holding all four 18 px quarters of its kind:
  0 side      (the quarter's horizontal neighbour is open, its vertical one solid)
  1 end       (vertical neighbour open, horizontal solid): the top lip in the upper quarters, the wall face in the lower
  2 outer     (both open)
  3 inner     (both solid, the diagonal open)
A quarter with all three solid draws nothing. Two variants of the sheet are stacked (rows 0 and 1) to break up the face.

Shadow sheet: 3 pieces: north wall, west wall, north-west corner only. Drawn over a Floor.
"""
import os
import numpy as np
from px import *

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "out", "terrain")
H = 18
FACE = 12          # wall face height, at the bottom of a tile whose south is open
FT = T - FACE      # first face row (24)

STYLES = {
    "dirt": dict(
        outline=hexc("#120a05"),
        lip=ramp("#8e6040", "#6e4a30"),          # lit lip, its inner step
        dark_lip=ramp("#2a180e", "#3a2414"),     # shaded east lip
        face=ramp("#26160d", "#341f13", "#432a1a", "#523522", "#613f28"),
        rim=hexc("#a6764e"),
        accent=ramp("#9a7450", "#7a8088"),       # roots, pebbles
    ),
    "stone": dict(
        outline=hexc("#0c0b10"),
        lip=ramp("#8a8696", "#6a6676"),
        dark_lip=ramp("#1a1820", "#24222c"),
        face=ramp("#1c1a22", "#26242e", "#312e3a", "#3c3946", "#484452"),
        rim=hexc("#a29eae"),
        accent=ramp("#a8dce4", "#56525f"),
    ),
}


def face_texture(st, seed):
    """A 36 x FACE wall face that tiles horizontally with every other variant: strata at fixed rows, features kept off the edges."""
    rng = Rng(seed)
    f = st["face"]
    img = np.zeros((FACE, T, 4), np.uint8)
    n = value_noise(T, FACE if FACE % 6 == 0 else 12, 6, seed, 2)[:FACE]
    for y in range(FACE):
        # Lit at the top of the face, darkening toward the floor.
        base = 4 if y < 2 else 3 if y < 5 else 2 if y < 9 else 1
        for x in range(T):
            t = base + (1 if n[y, x] > 0.68 else 0) - (1 if n[y, x] < 0.3 else 0)
            img[y, x] = f[max(0, min(4, t))]
    # Strata: two horizontal seams at fixed rows, so variants line up.
    for y in (4, 8):
        for x in range(T):
            if (x * 7 + y * 3 + seed) % 11 != 0:
                img[y, x] = f[0]
    img[0, :] = st["rim"]
    img[FACE - 1, :] = st["outline"]
    # Features, clear of the tile's left and right three pixels.
    for _ in range(rng.i(2, 3)):
        x = rng.i(4, T - 6)
        if st is STYLES["dirt"]:
            # A hanging root.
            for y in range(1, rng.i(4, 8)):
                img[y, x] = st["accent"][0]
                x += rng.pick([0, 0, 1, -1])
        else:
            # A vertical crack with a lit edge.
            y0 = rng.i(1, 4)
            for y in range(y0, min(FACE - 1, y0 + rng.i(4, 7))):
                img[y, x] = f[0]
                img[y, x - 1] = f[4]
                x += rng.pick([0, 0, 1])
    for _ in range(3):
        x, y = rng.i(4, T - 6), rng.i(2, FACE - 3)
        img[y, x] = st["accent"][1]
    return img


def side(piece, st, quarter_x, y0, y1):
    """Lip down the west or east edge, rows y0..y1."""
    if quarter_x == 0:
        piece[y0:y1, 0] = st["outline"]
        piece[y0:y1, 1] = st["lip"][0]
        piece[y0:y1, 2] = st["lip"][1]
    else:
        piece[y0:y1, T - 1] = st["outline"]
        piece[y0:y1, T - 2] = st["dark_lip"][0]
        piece[y0:y1, T - 3] = st["dark_lip"][1]


def top(piece, st, x0, x1):
    piece[0, x0:x1] = st["outline"]
    piece[1, x0:x1] = st["lip"][0]
    piece[2, x0:x1] = st["lip"][1]


def sheet(name, variants=2):
    st = STYLES[name]
    out = np.zeros((T * variants, T * 4, 4), np.uint8)
    for v in range(variants):
        face = face_texture(st, 100 + v * 17 + (0 if name == "dirt" else 50))
        oy = v * T

        # 0 side: west lip in the left quarters, east lip in the right; full height.
        p = np.zeros((T, T, 4), np.uint8)
        side(p, st, 0, 0, T)
        side(p, st, 1, 0, T)
        out[oy:oy + T, 0:T] = p

        # 1 end: top lip across the upper quarters, the face across the lower.
        p = np.zeros((T, T, 4), np.uint8)
        top(p, st, 0, T)
        p[FT:T] = face
        out[oy:oy + T, T:2 * T] = p

        # 2 outer: both. Upper: lips meet in a corner. Lower: the face, ended by a lip on its side.
        p = np.zeros((T, T, 4), np.uint8)
        top(p, st, 0, T)
        side(p, st, 0, 1, FT)
        side(p, st, 1, 1, FT)
        p[0, 0] = p[0, T - 1] = (0, 0, 0, 0)
        p[FT:T] = face
        # The face's own ends: a dark edge on the east, a lit one on the west.
        p[FT:T, 0] = st["outline"]
        p[FT + 1:T - 1, 1] = st["face"][4]
        p[FT:T, T - 1] = st["outline"]
        p[FT + 1:T - 1, T - 2] = st["face"][0]
        p[T - 1, 0] = p[T - 1, T - 1] = (0, 0, 0, 0)
        out[oy:oy + T, 2 * T:3 * T] = p

        # 3 inner: the diagonal is open. Upper corners: a lip notch. Lower corners: the edge where this wall's top meets
        # the neighbour's face.
        p = np.zeros((T, T, 4), np.uint8)
        for x0, sx in ((0, 1), (T - 1, -1)):
            p[0, x0] = st["outline"]
            p[0, x0 + sx] = st["lip"][0]
            p[1, x0] = st["lip"][0]
            p[1, x0 + sx] = st["lip"][1]
        p[FT:T, 0] = st["outline"]
        p[FT:T, 1] = st["dark_lip"][1]
        p[FT:T, T - 1] = st["outline"]
        p[FT:T, T - 2] = st["lip"][1]
        p[FT, 0] = st["rim"]
        p[FT, T - 1] = st["rim"]
        out[oy:oy + T, 3 * T:4 * T] = p
    return out


def shadow_sheet():
    """Soft contact shadows cast by a wall onto the Floor below it and to its east."""
    out = np.zeros((T, T * 3, 4), np.uint8)
    north = [150, 110, 80, 55, 35, 18]
    west = [110, 70, 40, 18]
    for y, a in enumerate(north):
        out[y, 0:T] = (10, 6, 4, a)
    for x, a in enumerate(west):
        out[:, T + x] = (10, 6, 4, a)
    for y in range(T):
        for x in range(T):
            # Corner: the wall touches only diagonally.
            d = max(x, y)
            a = 0
            if x < len(west) and y < len(north):
                a = min(north[y], west[x])
            if d < 4:
                a = max(a, [100, 60, 30, 12][d])
            out[y, 2 * T + x] = (10, 6, 4, a)
    return out


if __name__ == "__main__":
    for name in STYLES:
        to_img(sheet(name)).save(os.path.join(OUT, f"{name}-wall-edges.png"))
    to_img(shadow_sheet()).save(os.path.join(OUT, "wall-shadows.png"))
    print("ok")
