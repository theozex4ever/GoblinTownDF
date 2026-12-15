"""Preview: composes the map the way WarrenView will, at art scale (2x zoom), and box-halves it for 1x."""
import os, sys
import numpy as np
from PIL import Image

D = os.path.dirname(os.path.abspath(__file__))
TER = os.path.join(D, "out", "terrain")
T, Q = 36, 18

# '#' dirt wall, '%' stone wall, '.' dirt floor, ',' stone floor, '"' surface, '>' stairs (on dirt floor), ' ' open air
MAP = [
    "##########%%%%%%%%",
    "##.....###%%%,,,%%",
    "#.......##%%,,,,,%",
    "#..##....#.,,,%,,%",
    "#..##.........,,,%",
    "#.......#..%%%,,%%",
    "###...###..%%%%,%%",
    "##.....>#....,,,,%",
    "##......##..,,%%%%",
    "####..####%%%%%%%%",
]


def hsh(x, y, z=0):
    return ((x * 73856093) ^ (y * 19349663) ^ (z * 83492791)) & 0x7FFFFFFF


def load(n):
    return Image.open(os.path.join(TER, n + ".png")).convert("RGBA")


def compose(grid, extras=None):
    h, w = len(grid), len(grid[0])
    at = {k: load(k) for k in ("surface", "dirt-floor", "stone-floor", "dirt-wall", "stone-wall")}
    edges = {k: load(f"{k}-wall-edges") for k in ("dirt", "stone")}
    shadows = load("wall-shadows")
    im = Image.new("RGBA", (w * T, h * T), (18, 15, 14, 255))

    def solid(x, y):
        if x < 0 or y < 0 or x >= w or y >= h:
            return True
        return grid[y][x] in "#%"

    for y in range(h):
        for x in range(w):
            c = grid[y][x]
            if c == " ":
                continue
            src = {"#": "dirt-wall", "%": "stone-wall", ".": "dirt-floor", ">": "dirt-floor", ",": "stone-floor", '"': "surface"}[c]
            region = ((x % 8) * T, (y % 8) * T, (x % 8 + 1) * T, (y % 8 + 1) * T)
            im.alpha_composite(at[src].crop(region), (x * T, y * T))
            if solid(x, y):
                sheet = edges["dirt" if c == "#" else "stone"]
                v = hsh(x, y) % 2
                for qy in (0, 1):
                    for qx in (0, 1):
                        dx, dy = (-1 if qx == 0 else 1), (-1 if qy == 0 else 1)
                        hs, vs, ds = solid(x + dx, y), solid(x, y + dy), solid(x + dx, y + dy)
                        if hs and vs and ds:
                            continue
                        kind = 3 if hs and vs else 0 if not hs and vs else 1 if hs and not vs else 2
                        box = (kind * T + qx * Q, v * T + qy * Q, kind * T + qx * Q + Q, v * T + qy * Q + Q)
                        im.alpha_composite(sheet.crop(box), (x * T + qx * Q, y * T + qy * Q))
            else:
                n, wv, nw = solid(x, y - 1), solid(x - 1, y), solid(x - 1, y - 1)
                if n:
                    im.alpha_composite(shadows.crop((0, 0, T, T)), (x * T, y * T))
                if wv:
                    im.alpha_composite(shadows.crop((T, 0, 2 * T, T)), (x * T, y * T))
                if nw and not n and not wv:
                    im.alpha_composite(shadows.crop((2 * T, 0, 3 * T, T)), (x * T, y * T))
    return im


def half(im):
    a = np.asarray(im).astype(float)
    b = (a[0::2, 0::2] + a[1::2, 0::2] + a[0::2, 1::2] + a[1::2, 1::2]) / 4
    return Image.fromarray(b.astype(np.uint8), "RGBA")


if __name__ == "__main__":
    im = compose(MAP)
    im.save(os.path.join(D, "out", "map-2x.png"))
    one = half(im)
    one.resize((one.width * 2, one.height * 2), Image.NEAREST).save(os.path.join(D, "out", "map-1x-shown2x.png"))
    print("ok")
