"""Five Grunts: hunched, long-armed, hook-nosed. Each is one body with its own hide, rags, gear and damage."""
import os, sys
from PIL import Image
from sculpt import *

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "out")
W, H = 40, 48
VIEW = dict(yaw=-34, tilt=24, origin=(1.5, 5), scale=1.0)

HIDE = {
    "moss":   ["#13150f", "#24281b", "#3a3f29", "#545a3b", "#727752", "#989a73"],
    "sallow": ["#17130c", "#2d2717", "#483f25", "#665a36", "#877a4d", "#aa9d70"],
    "ash":    ["#111413", "#212827", "#363f3c", "#4e5954", "#6e7a72", "#96a095"],
    "umber":  ["#15100c", "#2a1f17", "#443225", "#5f4836", "#7f634b", "#a18669"],
    "bog":    ["#101412", "#1e2622", "#303b34", "#475349", "#647061", "#8a947f"],
}
CLOTH = {
    "leather": ["#100c09", "#21180f", "#362617", "#4d3721", "#694d30", "#8a6a48"],
    "sack":    ["#15120d", "#2b251b", "#453c2c", "#62563f", "#817457", "#a39678"],
    "rust":    ["#130b09", "#2a1511", "#44211a", "#5f3024", "#7d4432", "#9c6048"],
    "slate":   ["#0c0e11", "#191d23", "#2a3038", "#3f464f", "#59616a", "#7c8489"],
    "soot":    ["#0a0909", "#151313", "#231f1e", "#34302d", "#4a4540", "#676058"],
}
IRON = ["#0e0f11", "#1f2226", "#373b40", "#585d62", "#868a8c", "#bfc1bd"]
RUSTY = ["#120c0a", "#26170f", "#402618", "#5c3a24", "#7a5436", "#a08a70"]
BONE = ["#1d1912", "#3d3628", "#665c45", "#918566", "#b8ac8a", "#d8cfb2"]
WOOD = ["#0f0b08", "#211810", "#37281a", "#503c27", "#6d5438", "#8d7050"]
HAIR = ["#0d0c0b", "#1c1a18", "#312e2a", "#4b4740", "#6b665c", "#908a7d"]


def head_on(fig, c, nape, ear=(1, 1), jaw=1.0, thick=2.8, z=1.17):
    """The head every goblin shares, thrust forward and low between the shoulders."""
    S = "skin"
    X = lambda a, b, d: (c[0] + a * z, c[1] + b * z, c[2] + d * z)
    E = lambda p, r: ellipsoid(p, tuple(q * z for q in r))
    C = lambda p, q, ra, rb=None: capsule(p, q, ra * z, (ra if rb is None else rb) * z)
    fig.add("skin", capsule(nape, X(0, -1.6, -1.8), thick, thick * 0.9), S, 1.4)
    fig.add("skin", E(X(0, 1.2, -0.6), (4.7, 4.1, 5.0)), S, 1.2)                              # skull
    fig.add("skin", E(X(0, -2.2, 2.4), (3.3 * jaw, 2.3, 3.4)), S, 1.2)                        # jaw
    fig.add("skin", E(X(0, -3.6, 4.6), (1.6 * jaw, 1.3, 1.5)), S, 0.8)                        # chin
    for sx in (-1, 1):
        fig.add("skin", C(X(sx * 3.5, 2.3, 3.4), X(0, 1.5, 5.2), 1.0, 1.1), S, 0.6)           # brow
        fig.add("skin", E(X(sx * 3.1, -1.0, 3.3), (1.4, 1.0, 1.5)), S, 0.8)                   # cheekbone
        fig.cut(E(X(sx * 2.0, 0.35, 5.0), (1.5, 1.0, 1.6)), S, 0.4)                           # socket
    fig.add("skin", C(X(0, 1.0, 4.8), X(0, -0.1, 9.0), 0.95, 1.15), S, 0.6)                   # nose
    fig.add("skin", C(X(0, -0.1, 9.0), X(0, -2.9, 9.4), 1.2, 0.55), S, 0.5)
    fig.cut(C(X(-2.8, -2.6, 5.2), X(2.8, -2.6, 5.2), 0.5), S, 0.2)                            # mouth
    for t in (-1.7, 1.5):
        fig.add("tooth", C(X(t, -2.9, 5.45), X(t * 1.05, -1.4, 6.1), 0.55, 0.25), "tooth", 0.1)
    for sx, k in ((-1, ear[0]), (1, ear[1])):                                                  # ears, out and back
        # a long torn leaf, turned to the front so both read
        tip = X(sx * (4.0 + 9.0 * k), 3.2 + 3.4 * k, -1.4 - 1.2 * k)
        fig.add("skin", blade([X(sx * 3.4, 3.4, 0.2), X(sx * (4.0 + 4.0 * k), 4.0 + 1.5 * k, -0.6), tip,
                               X(sx * (4.0 + 4.6 * k), 0.9, -0.4), X(sx * 3.8, -1.4, 0.6)], 0.5), "ear%d" % sx, 0.3)
        fig.add("fold", capsule(X(sx * 4.6, 1.4, 1.2), X(sx * (4.0 + 5.6 * k), 2.6 + 1.6 * k, 0.1), 0.75, 0.3), "ear%d" % sx, 0.1)
    fig.head = c
    return fig


def goblin(fig, ear=(1, 1), lean=0, left=(-9.5, 12, 8), right=(9.5, 12.5, 4), gaunt=1.0, head=(0, 0), jaw=1.0):
    """The bare body. left and right are the hands; ear scales each ear."""
    S = "skin"
    hx, hy = head
    # legs, bent
    for sx, kz in ((-1, 5.0), (1, 2.0)):
        hip, knee, ank = (sx * 3.2, 13.5, -1), (sx * 5.4, 8.2, kz), (sx * 4.6, 2.6, kz - 3.5)
        fig.add("skin", capsule(hip, knee, 2.5, 1.7), S, 1.0).add("skin", capsule(knee, ank, 1.7, 1.15), S, 0.8)
        fig.add("skin", capsule(ank, (sx * 5.4, 1.1, kz + 1.8), 1.35, 1.2), S, 0.7)
        for t in (-1, 0.3, 1.5):
            fig.add("claw", capsule((sx * 5.4 + t, 0.9, kz + 2.4), (sx * 5.6 + t * 1.2, 0.7, kz + 3.8), 0.55, 0.3), "claw", 0.1)
    # trunk: pelvis, belly, ribs, the hump
    fig.add("skin", ellipsoid((0, 14.2, -0.5), (4.3, 3.2, 3.4)), S, 2.0)
    fig.add("skin", ellipsoid((0, 18.6, 0.8), (4.4 * gaunt, 4.2, 3.7 * gaunt)), S, 2.0)
    fig.add("skin", ellipsoid((0, 24.0, 0.3 + lean), (6.2, 4.6, 4.5), pitch=25), S, 2.2)
    fig.add("skin", ellipsoid((0, 27.2, -1.6 + lean), (4.6, 3.0, 3.6)), S, 2.4)
    # arms, long and corded
    for sx, hand, ez in ((-1, left, 0.5), (1, right, -2.0)):
        sh = (sx * 6.6, 25.6, 0.4 + lean)
        el = ((sh[0] + hand[0]) / 2 + sx * 2.6, (sh[1] + hand[1]) / 2 - 0.6, (sh[2] + hand[2]) / 2 - 2.2 + ez)
        fig.add("skin", ellipsoid(sh, (2.6, 2.6, 2.6)), S, 1.6)
        fig.add("skin", capsule(sh, el, 1.75, 1.3), S, 0.8).add("skin", capsule(el, hand, 1.6, 1.0), S, 0.7)
        fig.add("skin", ellipsoid(hand, (1.75, 1.9, 1.6)), S, 0.6)
        for t in (-1.0, 0.1, 1.2):
            fig.add("skin", capsule((hand[0] + t, hand[1] - 1.0, hand[2] + 0.6), (hand[0] + t * 1.25, hand[1] - 3.3, hand[2] + 0.9), 0.6, 0.42), S, 0.3)
    return head_on(fig, (hx, 29.6 + hy, 8.0 + lean), (0, 26.8, 1.5 + lean), ear, jaw)


def jerkin(fig, mat, hem=10.5, ragged=1.6, flare=1.0, lean=0):
    """A ragged tunic: the trunk grown a little, cut at a torn hem and at the armholes."""
    trunk = [ellipsoid((0, 14.0, -0.2), (5.4 * flare, 5.4, 4.6 * flare)), ellipsoid((0, 18.6, 0.8), (5.2, 4.8, 4.5)),
             ellipsoid((0, 23.6, 0.3 + lean), (6.7, 4.7, 5.1), pitch=25)]

    def f(p):
        d = trunk[0](p)
        for g in trunk[1:]:
            d = smin(d, g(p), 1.8)
        ang = np.arctan2(p[:, 0], p[:, 2])
        tear = hem + ragged * (np.abs(((ang * 3.1 + 0.4) % 1.0) - 0.5) * 2 - 0.5) + ragged * 0.6 * np.sin(ang * 7.0)
        return np.maximum(d, tear - p[:, 1])
    return fig.add(mat, f, "cloth", 0.5)


def belt(fig, mat="belt", y=15.6):
    def f(p):
        q = np.stack([p[:, 0] / 5.9, (p[:, 2] - 0.2) / 5.0], axis=1)
        r = (np.linalg.norm(q, axis=1) - 1) * 5.2
        return np.maximum(np.abs(r) - 0.45, np.abs(p[:, 1] - y - 0.05 * p[:, 0]) - 0.95)
    fig.add(mat, f, "belt", 0.1)
    return fig


def hood(fig, mat, deep=0.0, lean=0):
    c = fig.head
    shell = ellipsoid((c[0], c[1] + 1.7, c[2] - 1.2), (6.2, 5.9, 6.4))
    cape = ellipsoid((0, 24.6, -0.2 + lean), (8.2, 4.4, 6.4))
    face = ellipsoid((c[0], c[1] - 0.6 - deep * 0.5, c[2] + 6.4 + deep), (4.5 - deep * 0.3, 4.9, 6.2))
    peak = capsule((c[0], c[1] + 5.2, c[2] - 3), (c[0], c[1] + 5.0, c[2] - 8), 2.6, 0.6)

    def f(p):
        d = smin(smin(shell(p), cape(p), 2.2), peak(p), 1.8)
        d = np.maximum(d, -face(p))
        ang = np.arctan2(p[:, 0], p[:, 2])
        return np.maximum(d, 21.6 + 1.1 * np.sin(ang * 6) - p[:, 1])
    return fig.add(mat, f, "hood", 0.6)


def dot(im, fig, p, colour, **kw):
    x, y = project(p, W, H, **VIEW)
    x, y = int(x) + kw.get("dx", 0), int(y) + kw.get("dy", 0)
    if 0 <= x < W and 0 <= y < H:
        im.putpixel((x, y), (*hexrgb(colour), 255))


# The face is finished by hand, over the sculpt: digits are steps of the hide's ramp, k ink, t tooth, y the far eye, Y the near one.
TOP = """
..34454433..
.2344554432.
.1234544332.
.0112451000.
.ky1355kYk1.
.1223552112.
..1245521343
.12455431232
.23554321121
"""
MOUTH = {
    # shut, a thin line pulled down at the corner
    "grim":  ".24430000001\n.0321223210.\n..0.1233321.\n.....12221..",
    # a row of uneven teeth
    "snarl": ".2443000000.\n.032tktktt0.\n..0.kttkt01.\n.....12321..",
    # an underbite, one long tusk up past the lip
    "tusk":  ".2443001t00.\n.0321kktkk1.\n..0.2233t21.\n.....12332..",
    # slack, few teeth left
    "slack": ".24430000000\n.032kkkktk1.\n..0.1kkkk11.\n.....12221..",
}


def face(im, fig, hide, eye="#d9a032", far=None, skip=0, dx=0, dy=0, mouth="grim", extra=None, size=(W, H), view=VIEW):
    """Two sunken glints, a brow, a hooked nose catching the light, bad teeth."""
    x, y = project((fig.head[0], fig.head[1] + 0.2, fig.head[2] + 5.0), *size, **view)
    x, y = round(x) - 5 + dx, round(y) - 5 + dy
    pal = {str(i): c for i, c in enumerate(HIDE[hide])}
    pal.update(k="#0b0a09", t="#c9bd98", y=far or eye, Y=eye, **(extra or {}))
    for b, row in enumerate((TOP.strip("\n") + "\n" + MOUTH[mouth]).split("\n")):
        for a, ch in enumerate(row):
            if ch != "." and b >= skip and 0 <= x + a < size[0] and 0 <= y + b < size[1]:
                im.putpixel((x + a, y + b), (*hexrgb(pal[ch]), 255))
    return im


def base_ramps(hide, **more):
    return {"skin": HIDE[hide], "fold": HIDE[hide][:3], "claw": BONE[:5], "tooth": BONE[1:], "rim": "#8d9a9c", "belt": CLOTH["soot"], "iron": IRON, "rusty": RUSTY,
            "bone": BONE, "wood": WOOD, "hair": HAIR,
            "lift": {"cloth": 1.55, "cowl": 1.15, "belt": 0.95, "mail": 1.5, "iron": 1.35, "rusty": 1.0, "strap": 1.5, "hair": 1.5, "wood": 1.25, "wrap": 1.1}, **more}


def pick(fig, a, b, head_at=1.0):
    """A pick from a (butt) to b (head)."""
    a, b = v(*a), v(*b)
    fig.add("wood", capsule(a, b, 0.7), "tool", 0.1)
    d = (b - a) / np.linalg.norm(b - a)
    side = np.cross(d, v(0, 0, 1)); side /= np.linalg.norm(side)
    c = a + (b - a) * head_at
    fig.add("iron", capsule(c, c + side * 6.5 - d * 1.8, 1.15, 0.35), "head", 0.2).add("iron", capsule(c, c - side * 5.0 - d * 1.2, 1.15, 0.5), "head", 0.2)
    return fig


def rope(fig, mat, pts, r=0.5, g="rope"):
    for a, b in zip(pts, pts[1:]):
        fig.add(mat, capsule(a, b, r), g, 0.1)
    return fig


def scar(im, fig, pts, colour):
    for p in pts:
        c = fig.head
        dot(im, fig, (c[0] + p[0], c[1] + p[1], c[2] + p[2]), colour)
    return im


def digger():
    """Cowled, pick across the body: the one who goes down first."""
    f = goblin(Figure(), left=(-9.4, 15.0, 8.5), right=(8.4, 17.5, 6.0))
    jerkin(f, "cloth"); belt(f)
    hood(f, "cowl")
    pick(f, (-13.0, 11.0, 10.5), (13.0, 30.0, 1.5))
    r = base_ramps("moss", cloth=CLOTH["leather"], cowl=CLOTH["slate"])
    return face(render(f, r, W, H, **VIEW), f, "moss", skip=2, mouth="grim")


def cutter():
    """Bare hide, one ear torn off short, a milky eye, a rusted cleaver and somebody's finger bones on a string."""
    f = goblin(Figure(), ear=(1.05, 0.42), left=(-11.0, 13.0, 8.0), right=(9.5, 11.5, 3.0))
    jerkin(f, "cloth", hem=8.6, ragged=2.4, flare=1.04)
    f.parts = [(m, (lambda g: (lambda p: np.maximum(g(p), p[:, 1] - 15.0)))(fn) if grp == "cloth" else fn, grp, k) for m, fn, grp, k in f.parts]
    belt(f, y=14.8)
    rope(f, "bone", [(-5.8, 25.0, 4.2), (-3.0, 22.4, 5.9), (0.3, 21.4, 6.4), (3.4, 22.6, 5.8), (6.0, 25.2, 4.0)], 0.62)
    f.add("rusty", blade([(-11.6, 13.8, 9.6), (-10.4, 13.8, 9.2), (-9.6, 23.5, 12.0), (-14.6, 22.6, 12.4), (-14.2, 16.4, 10.6)], 0.5), "tool", 0.1)
    f.add("iron", blade([(-14.4, 16.2, 10.9), (-13.2, 16.2, 10.5), (-13.6, 22.8, 12.4), (-15.2, 22.5, 12.8)], 0.6), "tool", 0.1)
    f.add("wood", capsule((-11.0, 10.2, 8.2), (-11.0, 14.2, 9.4), 0.8), "tool", 0.1)
    r = base_ramps("sallow", cloth=CLOTH["rust"])
    im = render(f, r, W, H, **VIEW)
    face(im, f, "sallow", far="#9a9d94", mouth="snarl")
    return scar(im, f, [(-2.2, 3.4, 5.0), (-3.0, -0.8, 5.0)], "#6a3c2c")


def wrapped():
    """Head bound in stained cloth, a satchel of other people's things, a hooked knife."""
    f = goblin(Figure(), ear=(0.95, 1.0), left=(-9.6, 13.0, 7.5), right=(8.8, 14.0, 5.5), gaunt=0.92)
    jerkin(f, "cloth", hem=9.0, ragged=2.0)
    belt(f, y=16.0)
    c = f.head
    wrap = ellipsoid((c[0], c[1] + 1.9, c[2] - 0.9), (6.0, 4.9, 6.4))
    f.add("wrap", lambda p: np.maximum(wrap(p), (c[1] + 1.5 - 0.10 * (p[:, 2] - c[2])) - p[:, 1]) , "wrap", 0.2)
    low = ellipsoid((c[0], c[1] - 3.0, c[2] + 2.0), (4.9, 3.4, 5.2))
    f.add("wrap", lambda p: np.maximum(low(p), p[:, 1] - (c[1] - 2.2)), "wrap2", 0.2)
    rope(f, "strap", [(-5.2, 27.6, 4.2), (0.2, 21.6, 6.2), (5.6, 15.6, 4.6)], 0.75)
    f.add("strap", box((7.4, 12.6, 1.4), (2.6, 3.0, 2.0), 0.8, yaw=25), "bag", 0.1)
    f.add("iron", capsule((-9.8, 11.5, 8.6), (-11.8, 5.6, 11.0), 0.75, 0.5), "tool", 0.2).add("iron", capsule((-11.8, 5.6, 11.0), (-9.6, 3.4, 12.2), 0.55, 0.2), "tool", 0.2)
    r = base_ramps("ash", cloth=CLOTH["soot"], wrap=CLOTH["sack"], strap=CLOTH["leather"])
    r["lift"] = {**r["lift"], "wrap": 0.85}
    return face(render(f, r, W, H, **VIEW), f, "ash", eye="#d5cfae", skip=2, mouth="snarl")


def kettle():
    """The old one: a black iron kettle helm, a hanging beard, leaning on a stick that has been used for other things."""
    f = goblin(Figure(), ear=(1.1, 1.1), left=(-10.8, 17.0, 8.0), right=(8.4, 12.0, 5.0), gaunt=0.88, head=(0, -1.0), jaw=0.9)
    jerkin(f, "cloth", hem=7.0, ragged=1.8, flare=1.12)
    belt(f, "rope", y=15.4)
    c = f.head
    bowl = ellipsoid((c[0], c[1] + 2.6, c[2] - 0.6), (6.0, 5.2, 6.3))
    f.add("rusty", lambda p: np.maximum(bowl(p), c[1] + 3.0 - p[:, 1]), "helm", 0.2)
    f.add("rusty", ellipsoid((c[0], c[1] + 3.1, c[2] - 0.5), (8.2, 0.85, 8.4)), "helm", 0.4)
    for x, l in ((-2.2, 5.5), (-0.8, 8.0), (0.8, 8.8), (2.2, 6.0)):
        f.add("hair", capsule((c[0] + x, c[1] - 3.6, c[2] + 5.0), (c[0] + x * 0.8, c[1] - 3.6 - l, c[2] + 4.2), 1.15, 0.3), "beard", 0.7)
    f.add("wood", capsule((-11.4, 0.4, 9.5), (-10.4, 31.0, 7.2), 0.75, 0.95), "tool", 0.1)
    f.add("bone", ellipsoid((-10.3, 32.0, 7.2), (1.9, 2.0, 2.2)), "tool2", 0.1)
    r = base_ramps("umber", cloth=CLOTH["sack"], rope=CLOTH["leather"], rusty=IRON)
    r["lift"] = {**r["lift"], "rusty": 0.8}
    return face(render(f, r, W, H, **VIEW), f, "umber", skip=3, mouth="slack")


def mailed():
    """Wears half of a dead man's mail and his pauldron, and carries his sword by the wrong end of its life."""
    f = goblin(Figure(), ear=(1.0, 0.95), left=(-10.6, 12.0, 8.0), right=(9.8, 12.5, 4.0), jaw=1.12)
    jerkin(f, "cloth", hem=8.4, ragged=2.0)
    mail = ellipsoid((0, 23.0, 0.5), (7.3, 6.2, 5.7), pitch=20)
    f.add("mail", lambda p: np.maximum(mail(p), 17.6 + 0.45 * p[:, 0] - p[:, 1]), "mail", 0.2)
    belt(f, y=15.4)
    f.add("rusty", ellipsoid((7.6, 27.4, 0.2), (4.0, 2.9, 4.2), roll=-25), "plate", 0.1)
    f.add("rusty", ellipsoid((8.8, 25.0, 0.3), (3.5, 1.7, 3.8), roll=-30), "plate", 0.1)
    f.add("iron", blade([(-11.6, 11.8, 9.4), (-10.0, 11.8, 9.0), (-9.4, 25.0, 12.6), (-10.6, 26.8, 13.2), (-12.2, 24.6, 13.0)], 0.45), "tool", 0.1)
    f.add("rusty", capsule((-13.4, 12.0, 9.8), (-8.2, 12.0, 8.4), 0.65), "guard", 0.1)
    c = f.head
    for i in range(5):
        f.add("hair", capsule((c[0], c[1] + 5.2 - i * 0.3, c[2] + 3.0 - i * 1.9), (c[0], c[1] + 8.6 - i * 0.7, c[2] + 1.6 - i * 2.3), 0.95, 0.3), "hair", 0.5)
    r = base_ramps("bog", cloth=CLOTH["rust"], mail=["#0c0d0e", "#1a1c1e", "#303336", "#43474a", "#64686a", "#8c8f8e"])
    return face(render(f, r, W, H, **VIEW), f, "bog", mouth="tusk")


ALL = [digger, cutter, wrapped, kettle, mailed]


def ground(w, h):
    import random
    rnd = random.Random(4)
    im = Image.new("RGBA", (w, h), (62, 60, 45, 255))
    for _ in range(w * h // 18):
        x, y = rnd.randrange(w), rnd.randrange(h); c = rnd.choice([(54, 53, 39), (70, 67, 50), (58, 52, 40)])
        for dx in range(rnd.randrange(1, 4)):
            im.putpixel(((x + dx) % w, y), (*c, 255))
    return im


def stand(im, reach=14):
    """The figure with its weight on the ground: a hard-edged shadow under the feet, falling away from the light."""
    feet = im.getchannel("A").getbbox()[3] - 1
    sh = Image.new("RGBA", im.size)
    for y in range(im.height):
        for x in range(im.width):
            d = ((x - im.width / 2 - 1.5) / reach) ** 2 + ((y - (feet - 1.6)) / (reach * 0.25)) ** 2
            if d < 1:
                sh.putpixel((x, y), (8, 7, 6, 130 if d < 0.5 else 80))
    sh.alpha_composite(im)
    return sh


def sheet(ims, path, k=7):
    n, w, h = len(ims), ims[0].width + 2, ims[0].height
    g = ground(n * w, h)
    for i, im in enumerate(ims):
        g.alpha_composite(im, (i * w, 0))
    big = g.resize((g.width * k, g.height * k), 0)
    half = g.resize((g.width // 2, g.height // 2), Image.BOX)
    out = Image.new("RGBA", (big.width, big.height + h * 2 + 12), (24, 22, 20, 255))
    out.paste(big, (0, 0)); out.paste(g.resize((g.width * 2, g.height * 2), 0), (0, big.height + 6)); out.paste(half.resize((half.width * 2, half.height * 2), 0), (g.width * 2 + 20, big.height + 30)); out.paste(half, (g.width * 3 + 40, big.height + 40))
    out.save(path)


if __name__ == "__main__":
    from multiprocessing import Pool
    os.makedirs(os.path.join(OUT, "goblins"), exist_ok=True)
    pickd = [ALL[int(a)] for a in sys.argv[1:]] or ALL
    with Pool(6) as p:
        ims = [stand(r.get()) for r in [p.apply_async(f) for f in pickd]]
    for f, im in zip(pickd, ims):
        im.save(os.path.join(OUT, "goblins", f"grunt-{ALL.index(f) + 1}.png"))
    sheet(ims, os.path.join(OUT, "grunts-sheet.png"))
