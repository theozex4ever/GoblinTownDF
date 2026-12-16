"""Composes dug warrens from the shipped PNGs exactly as WarrenView.DrawTerrain does, at 1× (bilinear half) and 4× (nearest).

Usage: python3 gt_preview.py <output folder>
"""
import os
import sys
import numpy as np
from PIL import Image
from gt_common import TERRAIN, ROOT, T, TILES

Q = T // 2


def load(name, folder=TERRAIN):
    return Image.open(os.path.join(folder, name + ".png")).convert("RGBA")


def atlas_region(img, x, y, z):
    n = img.width // T
    ax, ay = (x + z) % n * T, (y + 2 * z) % n * T
    return img.crop((ax, ay, ax + T, ay + T))


def scatter(x, y, z):
    v = (x * 73856093) ^ (y * 19349663) ^ (z * 83492791)
    # C# multiplies in 32-bit ints.
    def i32(a):
        a &= 0xFFFFFFFF
        return a - 0x100000000 if a >= 0x80000000 else a
    v = i32(x * 73856093) ^ i32(y * 19349663) ^ i32(z * 83492791)
    return v & 0x7FFFFFFF


def quarter_variant(x, y, z, qx, qy):
    h = scatter(2 * x + qx, 2 * y + qy, z)
    h ^= h >> 13
    h = (h * 0x5BD1E995) & 0x7FFFFFFF
    h ^= h >> 15
    return 1 if h % 8 < (2 if qx == 0 and qy == 1 else 4) else 0


def edge_piece(across, along, diagonal):
    if across and along:
        return -1 if diagonal else 3
    if not across and along:
        return 0
    return 1 if across else 2


def compose(rows, z, stone, goblins=()):
    """rows: '#' Solid, '.' Floor, '>' Stairs."""
    h, w = len(rows), len(rows[0])
    mat = "stone" if stone else "dirt"
    solid_tex = load(f"{mat}-solid")
    floor_tex = load("stone-floor" if stone else "surface" if z == 0 else "dirt-floor")
    edges = load(f"{mat}-solid-edges")
    shadows = load("solid-shadows")
    stairs = load("stairs")
    out = Image.new("RGBA", (w * T, h * T), (18, 15, 14, 255))

    def solid(x, y):
        return x < 0 or y < 0 or x >= w or y >= h or rows[y][x] == "#"

    for y in range(h):
        for x in range(w):
            pos = (x * T, y * T)
            is_solid = rows[y][x] == "#"
            out.alpha_composite(atlas_region(solid_tex if is_solid else floor_tex, x, y, z), pos)
            if is_solid:
                for qy in range(2):
                    for qx in range(2):
                        dx, dy = (-1 if qx == 0 else 1), (-1 if qy == 0 else 1)
                        piece = edge_piece(solid(x + dx, y), solid(x, y + dy), solid(x + dx, y + dy))
                        if piece < 0:
                            continue
                        sx, sy = piece * T + qx * Q, quarter_variant(x, y, z, qx, qy) * T + qy * Q
                        out.alpha_composite(edges.crop((sx, sy, sx + Q, sy + Q)), (pos[0] + qx * Q, pos[1] + qy * Q))
            else:
                north, west = y > 0 and solid(x, y - 1), x > 0 and solid(x - 1, y)
                if north:
                    out.alpha_composite(shadows.crop((0, 0, T, T)), pos)
                if west:
                    out.alpha_composite(shadows.crop((T, 0, 2 * T, T)), pos)
                if not north and not west and x > 0 and y > 0 and solid(x - 1, y - 1):
                    out.alpha_composite(shadows.crop((2 * T, 0, 3 * T, T)), pos)
            if rows[y][x] == ">":
                out.alpha_composite(stairs, pos)
    folder = os.path.join(ROOT, "game", "art", "goblins")
    for name, x, y in goblins:
        g = load(name, folder)
        out.alpha_composite(g, (x * T + (T - g.width) // 2, y * T + T - g.height))
    return out


def half(img):
    return img.resize((img.width // 2, img.height // 2), Image.BOX)


def double(img):
    return img.resize((img.width * 2, img.height * 2), Image.NEAREST)


WARREN = [
    "################################",
    "################################",
    "###.......####..................",
    "###.......####.################.",
    "###...#...####.####...........#.",
    "###.......#####.###...........#.",
    "###.......######.##..#..#..#..#.",
    "###..>...........##...........#.",
    "#######.##########...........##.",
    "#######.##########..##..##...##.",
    "####....##########..##..##..###.",
    "####.#..............#...........",
    "####.#..###.####.###############",
    "##.....####.###.#.####...####...",
    "##.....####..##.##.##.>...##....",
    "##..#..####....####....#......#.",
    "##.....#####..#####..............",
    "################.###############",
]
WARREN = [r[:32] for r in WARREN]
GOBLINS = [("grunt-1", 4, 3), ("grunt-3", 7, 7), ("grunt-5", 12, 11), ("grunt-2", 21, 5), ("brute-1", 26, 7),
           ("grunt-7", 8, 11), ("grunt-4", 3, 14), ("grunt-6", 22, 16)]
SURFACE_GOBLINS = [("grunt-1", 14, 14), ("grunt-3", 16, 15), ("brute-2", 17, 13), ("grunt-6", 13, 17), ("grunt-8", 6, 7)]


def main(folder):
    os.makedirs(folder, exist_ok=True)
    for name, stone, z in (("dirt", False, 1), ("stone", True, 2)):
        img = compose(WARREN, z, stone, GOBLINS)
        half(img).save(os.path.join(folder, f"warren-{name}-1x.png"))
        img.save(os.path.join(folder, f"warren-{name}-2x.png"))
        double(img.crop((0, T, 16 * T, 13 * T))).save(os.path.join(folder, f"warren-{name}-4x.png"))
    surface = ["." * 32 for _ in range(32)]
    surface[8] = surface[8][:8] + ">" + surface[8][9:]
    img = compose(surface, 0, False, SURFACE_GOBLINS)
    half(img).save(os.path.join(folder, "surface-32-1x.png"))
    img.save(os.path.join(folder, "surface-32-2x.png"))
    double(img.crop((4 * T, 4 * T, 20 * T, 18 * T))).save(os.path.join(folder, "surface-4x.png"))
    print("previews in", folder)


if __name__ == "__main__":
    main(sys.argv[1])
