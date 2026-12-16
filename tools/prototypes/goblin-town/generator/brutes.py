"""Three Brutes: the Grunts' mean little heads on slabs of meat."""
import os, sys
from goblins import *

BW, BH = 56, 60
BV = dict(yaw=-34, tilt=24, origin=(1.5, 6), scale=1.0)


def brute(ear=(0.8, 0.8), left=(-15.5, 13.5, 8), right=(15.0, 13.0, 4), jaw=1.25, lean=1.0):
    f, S = Figure(), "skin"
    for sx, kz in ((-1, 5.0), (1, 1.5)):
        hip, knee, ank = (sx * 4.8, 16, -1), (sx * 7.4, 9.4, kz), (sx * 6.8, 3.0, kz - 3.0)
        f.add("skin", capsule(hip, knee, 4.3, 3.0), S, 1.4).add("skin", capsule(knee, ank, 3.0, 2.1), S, 1.0)
        f.add("skin", capsule(ank, (sx * 7.6, 1.6, kz + 2.2), 2.1, 1.9), S, 1.0)
        for t in (-1.6, 0.2, 2.0):
            f.add("claw", capsule((sx * 7.6 + t, 1.2, kz + 3.2), (sx * 7.9 + t * 1.2, 0.9, kz + 5.0), 0.8, 0.4), "claw", 0.1)
    f.add("skin", ellipsoid((0, 17.0, -0.5), (7.4, 5.0, 5.6)), S, 2.5)
    f.add("skin", ellipsoid((0, 22.5, 1.6), (8.2, 6.2, 6.8)), S, 3.0)                       # gut
    f.add("skin", ellipsoid((0, 30.5, -0.4 + lean), (11.0, 6.8, 7.2), pitch=22), S, 3.0)    # chest
    f.add("skin", ellipsoid((0, 35.4, -3.0 + lean), (8.4, 4.4, 5.6)), S, 3.0)               # hump
    for sx in (-1, 1):
        f.add("skin", ellipsoid((sx * 4.4, 31.0, 5.0 + lean), (4.4, 3.0, 2.4)), S, 1.2)     # slab of chest
    for sx, hand, ez in ((-1, left, 0.5), (1, right, -2.0)):
        sh = (sx * 11.2, 33.0, -0.5 + lean)
        el = ((sh[0] + hand[0]) / 2 + sx * 2.8, (sh[1] + hand[1]) / 2, (sh[2] + hand[2]) / 2 - 2.5 + ez)
        f.add("skin", ellipsoid(sh, (5.2, 5.0, 5.0)), S, 2.2)
        f.add("skin", capsule(sh, el, 3.9, 2.9), S, 1.4).add("skin", capsule(el, hand, 3.7, 2.2), S, 1.2)
        f.add("skin", ellipsoid(hand, (3.2, 3.3, 3.0)), S, 0.8)
        for t in (-2.0, -0.1, 1.8):
            f.add("skin", capsule((hand[0] + t, hand[1] - 1.6, hand[2] + 1.0), (hand[0] + t * 1.15, hand[1] - 4.6, hand[2] + 1.4), 1.15, 0.8), S, 0.4)
    return head_on(f, (0, 35.6, 9.4 + lean), (0, 33.5, 1.0 + lean), ear, jaw, thick=4.4, z=1.25)


def wrap(f, mat, hem=10.5, top=20.0, ragged=2.2, grow=1.0, group="cloth"):
    """A hide or cloth round the hips, torn at the hem."""
    g1, g2 = ellipsoid((0, 16.0, -0.2), (9.6 * grow, 8.0, 7.8 * grow)), ellipsoid((0, 21.5, 1.4), (9.0 * grow, 6.4, 7.7 * grow))

    def fn(p):
        ang = np.arctan2(p[:, 0], p[:, 2])
        tear = hem + ragged * (np.abs(((ang * 2.6 + 0.2) % 1.0) - 0.5) * 2 - 0.5) + ragged * 0.5 * np.sin(ang * 7)
        return np.maximum(np.maximum(smin(g1(p), g2(p), 2.0), tear - p[:, 1]), p[:, 1] - top)
    return f.add(mat, fn, group, 0.4)


def girdle(f, mat="belt", y=19.6, w=1.5):
    def fn(p):
        r = (np.linalg.norm(np.stack([p[:, 0] / 9.4, (p[:, 2] - 1.0) / 8.0], 1), axis=1) - 1) * 8.6
        return np.maximum(np.abs(r) - 0.7, np.abs(p[:, 1] - y) - w)
    return f.add(mat, fn, "belt", 0.1)


def strap(f, mat, pts, r=1.1):
    return rope(f, mat, pts, r, "strap")


def finish(f, r, hide, **kw):
    im = render(f, r, BW, BH, grit=0.09, **BV)
    return face(im, f, hide, size=(BW, BH), view=BV, **kw)


def maul():
    """Iron collar, hides, a tree with nails in it."""
    f = brute(left=(-16.5, 17.0, 9.0), jaw=1.3)
    wrap(f, "cloth"); girdle(f)
    strap(f, "strap", [(-9.5, 35.0, 5.5), (-2.0, 28.5, 8.6), (7.0, 20.5, 8.4)])
    def collar(p):
        q = p - v(0, 32.6, 4.6)
        a = np.linalg.norm(np.stack([q[:, 0], q[:, 2] * 0.9 + q[:, 1] * 0.5], 1), axis=1) - 5.6
        return np.linalg.norm(np.stack([a, q[:, 1] * 0.9 - q[:, 2] * 0.4], 1), axis=1) - 0.9
    f.add("rusty", collar, "collar", 0.1)
    f.add("wood", capsule((-16.0, 11.0, 8.0), (-19.5, 40.0, 12.5), 1.2, 3.4), "club", 0.4)
    for a, (x, y, z) in enumerate([(-21.5, 36, 14.5), (-17.0, 38.5, 15.2), (-20.0, 31.0, 14.2), (-22.4, 40.0, 13.0), (-16.6, 33.0, 13.0)]):
        f.add("iron", capsule((x * 0.96, y, z - 1.6), (x * 1.04 - (1.0 if x < -19 else -1.6), y + 0.4, z + 1.2), 0.65, 0.2), "nail", 0.1)
    r = base_ramps("moss", cloth=CLOTH["leather"], strap=CLOTH["soot"])
    return finish(f, r, "moss", mouth="tusk")


def butcher():
    """A stained apron and a meat hook on a chain. Nobody asks whose."""
    f = brute(ear=(0.45, 0.85), left=(-16.0, 14.0, 9.0), right=(14.5, 17.0, 7.0), jaw=1.2)
    bib1, bib2 = ellipsoid((0, 27.5, 2.2), (9.6, 10.5, 8.6)), ellipsoid((0, 17.0, 0.6), (9.6, 9.0, 8.8))
    f.add("apron", lambda p: np.maximum.reduce([smin(bib1(p), bib2(p), 2.0), 8.6 + 0.9 * np.sin(p[:, 0] * 1.4) - p[:, 1], p[:, 1] - 32.5, np.abs(p[:, 0]) - 7.6 + 0.12 * (p[:, 1] - 18).clip(0), 2.0 - p[:, 2]]), "cloth", 0.2)
    f.add("stain", lambda p: np.maximum.reduce([smin(bib1(p), bib2(p), 2.0) - 0.06, np.linalg.norm((p - v(-1.5, 19.5, 9.0)) * v(1, 0.8, 0.4), axis=1) - 4.3 - 0.8 * np.sin(p[:, 1] * 2.2), 2.0 - p[:, 2]]), "stain", 0.1)
    girdle(f, "strap", y=20.6, w=0.9)
    rope(f, "iron", [(-15.8, 12.0, 10.4), (-16.6, 8.2, 11.4), (-16.2, 5.4, 12.2)], 0.75, "chain")
    rope(f, "iron", [(-16.2, 5.4, 12.2), (-18.6, 3.4, 12.8), (-17.6, 0.9, 13.2), (-14.6, 1.6, 13.2), (-14.2, 4.0, 13.0)], 0.75, "hook")
    r = base_ramps("sallow", apron=CLOTH["sack"], stain=["#120807", "#250e0b", "#3a1510", "#521f17", "#6b3023", "#7d4233"], strap=CLOTH["leather"])
    return finish(f, r, "sallow", mouth="snarl", far="#9a9d94")


def gate():
    """Carries a door off its hinges for a shield, and a spear made from the bar that held it shut."""
    f = brute(left=(-15.0, 18.5, 10.0), right=(15.5, 14.0, 4.0), jaw=1.15)
    wrap(f, "cloth", hem=9.2); girdle(f)
    f.add("rusty", ellipsoid((12.0, 36.0, 0.6), (6.4, 4.4, 6.2), roll=-22), "plate", 0.1)
    f.add("rusty", ellipsoid((13.8, 32.6, 0.8), (5.4, 2.6, 5.6), roll=-26), "plate", 0.1)
    yaw = -14
    f.add("wood", box((-13.4, 16.4, 13.4), (6.6, 12.6, 0.9), 0.3, yaw=yaw), "door", 0.1)
    for x in (-3.4, 0.2, 3.6):
        o = rot(yaw) @ v(x, 0, 0.95)
        f.add("gap", box((-13.4 + o[0], 16.4, 13.4 + o[2]), (0.32, 12.4, 0.25), 0.1, yaw=yaw), "gap", 0.1)
    for y in (8.2, 24.6):
        o = rot(yaw) @ v(0, 0, 1.0)
        f.add("iron", box((-13.4 + o[0], y, 13.4 + o[2]), (6.8, 1.0, 0.4), 0.2, yaw=yaw), "band", 0.1)
    f.add("wood", capsule((16.5, 4.5, 5.0), (14.0, 44.0, 2.0), 0.95), "tool", 0.1)
    f.add("iron", blade([(12.4, 43.0, 2.4), (15.6, 43.0, 2.2), (13.7, 52.0, 1.0)], 0.6), "tip", 0.1)
    r = base_ramps("bog", cloth=CLOTH["rust"], gap=["#0b0908", "#14100c"])
    return finish(f, r, "bog", mouth="grim")


BRUTES = [maul, butcher, gate]
if __name__ == "__main__":
    from multiprocessing import Pool
    os.makedirs(os.path.join(OUT, "goblins"), exist_ok=True)
    with Pool(3) as p:
        ims = [stand(r.get(), 20) for r in [p.apply_async(f) for f in BRUTES]]
    for i, im in enumerate(ims):
        im.save(os.path.join(OUT, "goblins", f"brute-{i + 1}.png"))
    sheet(ims, os.path.join(OUT, "brutes-sheet.png"), k=8)
