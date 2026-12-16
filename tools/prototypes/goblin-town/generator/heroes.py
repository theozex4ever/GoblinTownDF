"""The people who come to clear the hole out: Knight, Rogue, Cleric, three of each. Upright, armoured, tired, and certain they are right."""
import os, sys
from goblins import *

HW, HH = 40, 56
HV = dict(yaw=-30, tilt=22, origin=(1, 6), scale=1.0)

FLESH = {"pale": ["#1c1310", "#3f2b23", "#6b4a3b", "#976c55", "#bd9175", "#d9b79a"], "tan": ["#170f0b", "#33211a", "#573a2b", "#7d573f", "#a17658", "#c09a78"],
         "dark": ["#0f0a08", "#22150f", "#3a251a", "#543828", "#70503b", "#8f6e55"]}
DYE = {"blue": ["#0b0d12", "#161c28", "#243044", "#36465d", "#506277", "#73838f"], "red": ["#140908", "#2c110e", "#4a1c17", "#692b22", "#874236", "#a5685a"],
       "bone": ["#16130e", "#312b20", "#524938", "#786d55", "#9d9276", "#c2b89b"], "ochre": ["#140f08", "#2e2211", "#4d3a1c", "#70562b", "#927442", "#b29663"],
       "green": ["#0b0e0b", "#181f18", "#293329", "#3d4a3b", "#576451", "#7a846d"], "violet": ["#0e0b11", "#1f1825", "#33283c", "#4a3b55", "#655571", "#87788f"],
       "black": ["#09090a", "#131315", "#202124", "#313236", "#474a4e", "#65686b"]}
GILT = ["#1a1208", "#3a2a12", "#62491f", "#8d6c30", "#b59150", "#d8bd84"]


def man(cloth="cloth", sleeve="sleeve", leg="leg", boot="boot", left=(-9.5, 19.5, 6), right=(9.5, 19.0, 3.5), hand="glove", broad=1.0, skirt=None, robe=False):
    f = Figure()
    for sx, kz in ((-1, 2.4), (1, -0.8)):
        f.add(leg, capsule((sx * 2.8, 19, 0), (sx * 3.6, 10.5, kz), 2.7, 2.2), "legs", 0.8).add(leg, capsule((sx * 3.6, 10.5, kz), (sx * 3.7, 3.5, kz - 1.2), 2.1, 1.6), "legs", 0.8)
        f.add(boot, capsule((sx * 3.7, 7.6, kz - 0.8), (sx * 3.7, 2.2, kz - 1.0), 2.35, 1.9), "boots", 0.6).add(boot, capsule((sx * 3.7, 1.5, kz - 1.0), (sx * 4.2, 1.3, kz + 2.6), 1.7, 1.4), "boots", 0.8)
    f.add(cloth, ellipsoid((0, 20.5, 0), (4.9, 4.2, 3.7)), "coat", 2).add(cloth, ellipsoid((0, 28.5, 0.2), (6.2 * broad, 6.6, 4.3)), "coat", 2.4)
    if skirt or robe:
        hem = 3.0 if robe else skirt
        cone = capsule((0, 23, 0), (0, hem - 2, 0.6), 4.2, 8.0 if robe else 6.8)
        f.add(cloth, lambda p: np.maximum(cone(p), hem + 0.9 * np.sin(np.arctan2(p[:, 0], p[:, 2]) * 5) - p[:, 1]), "coat", 1.2)
    for sx, h, ez in ((-1, left, 0.0), (1, right, -1.6)):
        sh = (sx * 6.4 * broad, 32.0, 0)
        el = ((sh[0] + h[0]) / 2 + sx * 1.5, (sh[1] + h[1]) / 2 - 0.6, (sh[2] + h[2]) / 2 - 1.6 + ez)
        f.add(sleeve, ellipsoid(sh, (2.7, 2.7, 2.7)), "arm%d" % sx, 1.0).add(sleeve, capsule(sh, el, 2.2, 1.8), "arm%d" % sx, 0.8).add(sleeve, capsule(el, h, 1.9, 1.5), "arm%d" % sx, 0.6)
        f.add(hand, ellipsoid(h, (1.8, 2.0, 1.8)), "hand%d" % sx, 0.4)
    f.add("flesh", capsule((0, 33, 0.4), (0, 37, 1.2), 1.9), "face", 0.6)
    c = (0, 39.6, 1.6)
    f.add("flesh", ellipsoid(c, (3.7, 4.4, 4.0)), "face", 0.8).add("flesh", ellipsoid((0, 37.2, 2.9), (2.7, 2.2, 2.6)), "face", 0.8)
    f.add("flesh", capsule((0, 40.0, 5.2), (0, 38.4, 6.3), 0.6, 0.85), "face", 0.4).add("flesh", capsule((-2.4, 41.0, 4.6), (2.4, 41.0, 4.6), 0.7), "face", 0.5)
    for sx in (-1, 1):
        f.cut(ellipsoid((sx * 1.6, 40.1, 5.4), (0.95, 0.6, 0.9)), "face", 0.2)
    f.head = c
    return f


def cloak(f, mat, hem=6.0, wide=8.0, top=33.6):
    g = capsule((0, top - 2, -1.6), (0, hem - 1, -3.0), 6.6, wide)
    inner = capsule((0, top, 2.6), (0, hem - 4, 3.4), 7.4, wide + 1.4)
    f.add(mat, lambda p: np.maximum.reduce([g(p), -inner(p), hem + 1.4 * np.sin(np.arctan2(p[:, 0], p[:, 2]) * 6) - p[:, 1]]), "cloak", 0.2)
    return f


def sword(f, hand, tip, mat="iron", guard="gilt", wide=0.95):
    h, t = v(*hand), v(*tip)
    d = (t - h) / np.linalg.norm(t - h)
    side = np.cross(d, v(0.2, 0, 1)); side /= np.linalg.norm(side)
    a = h + d * 2.4
    f.add(mat, blade([a - side * wide, a + side * wide, t - d * 2.5 + side * wide * 0.8, t, t - d * 2.5 - side * wide * 0.8], 0.45), "sword", 0.1)
    f.add(guard, capsule(a - side * 3.0, a + side * 3.0, 0.65), "guard", 0.1).add("strap", capsule(h - d * 2.6, a, 0.6), "grip", 0.1).add(guard, ellipsoid(h - d * 3.0, (0.95, 0.95, 0.95)), "guard", 0.1)
    return f


def shield(f, c, mat, boss="iron", cross=None, yaw=-24):
    """A battered kite."""
    R = rot(yaw)
    c = v(*c)

    def shape(p):
        q = (p - c) @ R
        w = np.where(q[:, 1] > 1.5, 5.4, 5.4 - 0.055 * np.clip(1.5 - q[:, 1], 0, 20) ** 1.75)
        curve = q[:, 2] + 0.055 * q[:, 0] ** 2
        return q, np.maximum.reduce([(np.abs(q[:, 0]) - w) * 0.8, q[:, 1] - 6.2, -q[:, 1] - 10.4, np.abs(curve) - 0.6]), w, curve
    f.add(boss, lambda p: shape(p)[1], "shield", 0.1)

    def field(p):
        q, d, w, curve = shape(p)
        return np.maximum.reduce([d - 0.12, (np.abs(q[:, 0]) - w + 1.0) * 0.8, q[:, 1] - 5.2, -q[:, 1] - 9.0])
    f.add(mat, field, "shield2", 0.1)
    if cross:
        def mark(p):
            q, d, w, curve = shape(p)
            bars = np.minimum(np.maximum(np.abs(q[:, 0]) - 0.95, 0), np.maximum(np.abs(q[:, 1] - 1.2) - 0.95, 0))
            return np.maximum.reduce([field(p) - 0.12, bars * 1.0 + np.where(bars > 0, 0.02, -1)])
        f.add(cross, mark, "mark", 0.1)
    return f


def ramps(skin, **more):
    r = base_ramps("moss", flesh=FLESH[skin], gilt=GILT, **more)
    r["lift"] = {**r["lift"], "coat": 1.0, "sleeve": 1.0, "leg": 1.1, "boot": 1.05, "cloak": 1.0, "field": 1.0, "plate": 0.95, "mail": 1.1, "hood": 0.98, "glove": 1.1, "mark": 0.9, "mantle": 0.98, "stole": 1.0, "sack": 0.9, "flesh": 1.05, "bone": 0.9, "gilt": 0.95, "iron": 1.15, "strap": 1.1}
    # war-worn: everything but the skin a tenth duller than it was dyed
    r["lift"] = {m: v if m == "flesh" else v * 0.88 for m, v in r["lift"].items()}
    return r


MAIL = ["#0c0d0e", "#1c1e20", "#34373a", "#4d5154", "#707477", "#9a9d9c"]


def shoot(f, r, skin, eyes_at=True, eye="#1a1210", dots=()):
    im = render(f, r, HW, HH, grit=0.13, **HV)
    pts = [((1.7, 40.0, 5.2), eye), ((-1.7, 40.0, 5.2), eye)] if eyes_at else []
    for p, c in [*pts, *dots]:
        x, y = project(p, HW, HH, **HV)
        im.putpixel((int(x), int(y)), (*hexrgb(c), 255))
    return im


# ------------------------------------------------------------------ Knight
def knight(dye, device, skin, helm):
    f = man("coat", "plate", "mail", "plate", left=(-9.0, 22.0, 7.0), right=(9.0, 22.5, 5.0), hand="plate", broad=1.1, skirt=11.0)
    for sx in (-1, 1):
        f.add("plate", ellipsoid((sx * 7.4, 33.2, 0), (3.7, 2.9, 3.7), roll=-sx * 18), "pauld", 0.2)
        f.add("plate", ellipsoid((sx * 3.6, 10.8, 2.6 if sx < 0 else -0.4), (2.5, 2.3, 2.6)), "knee", 0.2)
    girdle_y = 21.5
    f.add("strap", lambda p: np.maximum(np.abs((np.linalg.norm(np.stack([p[:, 0] / 5.4, p[:, 2] / 4.5], 1), axis=1) - 1) * 4.9) - 0.5, np.abs(p[:, 1] - girdle_y) - 0.9), "belt", 0.1)
    sword(f, (-9.2, 22.0, 8.0), (-14.5, 47.0, 10.0))
    shield(f, (9.6, 20.5, 8.6), "field", cross=device)
    c = f.head
    dots = []
    if helm == "great":
        barrel = lambda p: np.maximum(np.linalg.norm(np.stack([p[:, 0], (p[:, 2] - 1.8) * 0.92], 1), axis=1) - 5.0 + 0.05 * (p[:, 1] - 40), np.maximum(p[:, 1] - 45.4, 34.6 - p[:, 1]))
        f.add("plate", barrel, "helm", 0.1)
        f.add("plate", ellipsoid((0, 45.0, 1.8), (4.6, 1.5, 4.9)), "helm", 0.6)
        f.add("slit", box((0, 41.4, 6.2), (4.2, 0.62, 1.6), 0.1), "slit", 0.1)
        f.add("gilt", box((0, 40.0, 7.2), (0.5, 4.6, 0.5), 0.1), "ridge", 0.1).add("gilt", box((0, 42.6, 6.4), (4.2, 0.35, 1.0), 0.1), "ridge", 0.1)
    elif helm == "bascinet":
        f.add("mail", ellipsoid((0, 36.0, 0.8), (5.4, 4.2, 4.9)), "aven", 0.6)
        f.add("plate", ellipsoid((0, 41.4, 1.0), (4.7, 5.6, 5.0)), "helm", 0.6)
        f.cut(ellipsoid((0, 39.0, 6.6), (2.9, 3.7, 3.6)), "helm", 0.3).cut(ellipsoid((0, 38.6, 6.8), (2.7, 3.2, 3.8)), "aven", 0.3)
    else:
        f.add("mail", ellipsoid((0, 36.2, 0.6), (5.2, 4.2, 4.7)), "aven", 0.6)
        f.cut(ellipsoid((0, 39.0, 6.6), (2.9, 3.6, 3.8)), "aven", 0.3)
        f.add("plate", lambda p, e=ellipsoid((0, 42.2, 1.2), (4.7, 4.6, 5.0)): np.maximum(e(p), 41.8 - p[:, 1]), "helm", 0.2)
        f.add("plate", ellipsoid((0, 42.0, 1.2), (7.0, 0.8, 7.3)), "helm", 0.4)
    r = ramps(skin, coat=DYE[dye], field=DYE[dye], bone=BONE, plate=IRON, mail=MAIL, strap=CLOTH["leather"], slit=["#060505"])
    return shoot(f, r, skin, eyes_at=helm != "great")


# ------------------------------------------------------------------ Rogue
def rogue(dye, skin, kit):
    f = man("coat", "sleeve", "leg", "boot", left=(-9.5, 22.5, 7.5), right=(9.8, 27.0, 5.0), hand="glove", broad=0.92, skirt=13.0)
    f.add("strap", lambda p: np.maximum(np.abs((np.linalg.norm(np.stack([p[:, 0] / 5.0, p[:, 2] / 4.1], 1), axis=1) - 1) * 4.5) - 0.5, np.abs(p[:, 1] - 20.8) - 0.8), "belt", 0.1)
    rope(f, "strap", [(-5.6, 33.6, 3.0), (0, 27.5, 5.0), (4.8, 21.5, 3.6)], 0.7, "bandolier")
    cloak(f, "hood", hem=12.0, wide=7.0)
    # the sack over the shoulder: the whole point of the trip
    f.add("sack", ellipsoid((9.6, 27.0, -6.5), (5.4, 6.4, 5.0)), "bag", 0.8).add("sack", capsule((9.0, 33.0, -4.0), (9.2, 28.0, 4.6), 1.4, 0.9), "bag", 1.0)
    sword(f, (-9.6, 22.4, 8.6), (-15.0, 13.6, 14.5), guard="strap", wide=0.8)
    c = f.head
    shell, cape = ellipsoid((0, 40.6, 0.2), (5.3, 6.2, 5.6)), ellipsoid((0, 33.6, 0), (7.6, 3.8, 5.6))
    cutf = ellipsoid((0, 39.2, 6.4), (3.4, 4.5, 4.4))
    f.add("hood", lambda p: np.maximum.reduce([smin(shell(p), cape(p), 2.2), -cutf(p), 30.2 + np.sin(np.arctan2(p[:, 0], p[:, 2]) * 5) - p[:, 1]]), "hood", 0.4)
    dots = []
    if kit == "mask":
        low = ellipsoid((0, 37.6, 2.6), (3.6, 3.2, 4.2))
        f.add("mask", lambda p: np.maximum(low(p), p[:, 1] - 39.4), "mask", 0.1)
    elif kit == "beard":
        f.add("hair", ellipsoid((0, 36.2, 4.0), (2.9, 2.6, 2.6)), "beard", 0.4)
    r = ramps(skin, coat=CLOTH["leather"], sleeve=DYE[dye], leg=CLOTH["soot"], boot=CLOTH["leather"], hood=DYE[dye], glove=CLOTH["soot"], strap=CLOTH["soot"], sack=CLOTH["sack"], mask=DYE["red"])
    return shoot(f, r, skin, eye="#0c0908")


# ------------------------------------------------------------------ Cleric
def cleric(dye, skin, kit):
    f = man("coat", "coat", "leg", "boot", left=(-10.0, 24.0, 7.0), right=(9.0, 20.5, 5.0), hand="flesh", broad=1.02, robe=True)
    mantle = ellipsoid((0, 33.0, 0), (8.0, 3.9, 5.7))
    f.add("mantle", lambda p: np.maximum(mantle(p), 30.6 - p[:, 1]), "mantle", 0.4)
    stole = capsule((0, 23, 0), (0, 1, 0.6), 4.5, 8.3)
    chest = ellipsoid((0, 28.5, 0.2), (6.7, 7.0, 4.8))
    f.add("stole", lambda p: np.maximum.reduce([np.minimum(stole(p), chest(p)), np.abs(np.abs(p[:, 0]) - 2.5) - 1.05, 7.0 - p[:, 1], p[:, 1] - 32.0, 1.0 - p[:, 2]]), "stole", 0.1)
    rope(f, "strap", [(-5.6, 22.2, 2.0), (0, 21.4, 5.6), (5.6, 22.2, 2.0)], 0.6, "cord")
    # a staff with an iron sun
    f.add("wood", capsule((-10.4, 1.0, 8.5), (-10.4, 43.0, 7.4), 0.8), "staff", 0.1)
    ring = lambda p: np.linalg.norm(np.stack([np.linalg.norm((p - v(-10.4, 47.0, 7.4))[:, :2], axis=1) - 3.1, p[:, 2] - 7.4], 1), axis=1) - 0.75
    f.add("gilt", ring, "sun", 0.1).add("gilt", ellipsoid((-10.4, 47.0, 7.4), (1.3, 1.3, 1.0)), "sun", 0.1)
    for k in range(6):
        a = k * np.pi / 3 + np.pi / 6
        f.add("gilt", capsule((-10.4 + 3.2 * np.cos(a), 47.0 + 3.2 * np.sin(a), 7.4), (-10.4 + 5.2 * np.cos(a), 47.0 + 5.2 * np.sin(a), 7.4), 0.6, 0.25), "sun", 0.1)
    c = f.head
    if kit == "tonsure":
        ring2 = ellipsoid((0, 40.4, 0.6), (4.3, 3.4, 4.6))
        f.add("hair", lambda p: np.maximum.reduce([ring2(p), p[:, 2] - 2.6, p[:, 1] - 42.6]), "hair", 0.3)
    elif kit == "cowl":
        shell = ellipsoid((0, 40.4, 0.2), (5.2, 6.2, 5.4)); cutf = ellipsoid((0, 39.4, 6.2), (3.5, 4.5, 4.4))
        f.add("mantle", lambda p: np.maximum(shell(p), -cutf(p)), "cowl", 0.4)
    else:
        f.add("bone", ellipsoid((0, 35.2, 4.4), (3.0, 3.8, 2.6)), "beard", 0.6).add("bone", capsule((0, 33.6, 5.2), (0, 28.5, 5.8), 1.9, 0.6), "beard", 1.0)
        cap = ellipsoid((0, 42.0, 1.2), (4.5, 4.0, 4.8))
        f.add("mantle", lambda p: np.maximum(cap(p), 41.8 - p[:, 1]), "cap", 0.2)
    r = ramps(skin, coat=DYE["bone"], leg=CLOTH["soot"], boot=CLOTH["leather"], mantle=DYE[dye], stole=DYE[dye], strap=CLOTH["leather"], bone=BONE)
    return shoot(f, r, skin)


JOBS = [("knight-1", knight, "blue", "bone", "pale", "great"), ("knight-2", knight, "red", "bone", "tan", "bascinet"), ("knight-3", knight, "black", "gilt", "dark", "kettle"),
        ("rogue-1", rogue, "green", "tan", "mask"), ("rogue-2", rogue, "violet", "pale", "beard"), ("rogue-3", rogue, "black", "dark", "plain"),
        ("cleric-1", cleric, "ochre", "pale", "tonsure"), ("cleric-2", cleric, "red", "dark", "cowl"), ("cleric-3", cleric, "blue", "tan", "beard")]
if __name__ == "__main__":
    from multiprocessing import Pool
    os.makedirs(os.path.join(OUT, "heroes"), exist_ok=True)
    with Pool(9) as p:
        ims = [stand(r.get(), 12) for r in [p.apply_async(f, a) for _, f, *a in JOBS]]
    for (n, *_), im in zip(JOBS, ims):
        im.save(os.path.join(OUT, "heroes", n + ".png"))
    sheet(ims, os.path.join(OUT, "heroes-sheet.png"), k=5)
