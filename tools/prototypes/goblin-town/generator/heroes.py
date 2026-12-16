"""The snobs: Knight, Rogue and Cleric, three looks each, on the Grunts' proportions with upright human faces and small ears."""
import os
from PIL import Image
from stamp import Canvas
from goblins import FACE, TORSO, layer, detail, mirror, ARMS

OUTDIR = os.path.join(os.path.dirname(os.path.abspath(__file__)), "out", "heroes")

SKIN = {
    "pale": {"1": "#8d5a44", "2": "#c08062", "3": "#e6ac86", "4": "#f7cfae", "5": "#ffe9d2", "b": "#dd8068"},
    "tan":  {"1": "#6b3f28", "2": "#97603c", "3": "#c08755", "4": "#dba877", "5": "#f0c99b", "b": "#c06a48"},
    "dark": {"1": "#3a2219", "2": "#5c3624", "3": "#7f4f34", "4": "#a06b49", "5": "#c08a64", "b": "#a0503c"},
}
STEEL = {"a": "#eef2f4", "b": "#bcc6cf", "c": "#8a95a3", "d": "#59626f", "e": "#363c47", "k": "#14161b"}
BOOTS = """
.DDD....DDE.
.DDD....DDE.
DDDD....DDEE
DDDDD..DDDEE
"""
HEAD = """
......44444433......
....445555444333....
...44555554443333...
..4455555444433332..
..4555554444433332..
..4555544444433332..
..4444444444433332..
..4444444444333322..
..3444444444333322..
..3344444443333222..
...33444443333222...
....333333332222....
"""
EYE = "we\nee\nee"


def hero(cloth, trim, boots, skin, sleeve=None, robe=False):
    s = SKIN[skin]
    c = Canvas()
    pal = {**s, "A": cloth[2], "B": cloth[1], "C": cloth[0], "r": trim[0], "q": trim[1], "D": boots[1], "E": boots[0]}
    arm = {**pal, **({"A": sleeve[2], "B": sleeve[1], "C": sleeve[0]} if sleeve else {})}
    return c, s, pal, arm


def limbs(c, pal, arm, torso=TORSO, pose=("down", "down")):
    layer(c, 7, 22, ARMS[pose[0]], arm)
    layer(c, 24, 22, mirror(ARMS[pose[1]], arm), arm)
    layer(c, 12, 30, BOOTS, pal)
    layer(c, 12, 22, torso, pal)


def head(s, y=9):
    h = Canvas()
    h.stamp(8, y, HEAD, s)
    return h


def merge(c, h):
    h.outline()
    c.px.update(h.px)
    return c


# ---------------------------------------------------------------- Knight
def knight(cloth, charge, plume, skin, face):
    c, s, pal, arm = hero(cloth, ("#4c2b1c", "#eec578"), ("#59626f", "#8a95a3"), skin, sleeve=("#59626f", "#8a95a3", "#bcc6cf"))
    pal.update(STEEL); 
    # sword behind the hand on the left
    layer(c, 4, 9, ".ab.\n.ab.\n.ab.\n.ab.\n.ab.\n.ab.\n.ab.\n.ab.\n.ab.\n.ab.\n.ab.\n.ab.\n.ab.\n.ab.\n.ab.\n.ab.\ngggh\n.mm.\n.mm.\n.gg.",
          {"a": "#eef2f4", "b": "#a9b4bf", "g": "#eec578", "h": "#a87a2e", "m": "#4c2b1c"})
    g = {**pal, "4": "#bcc6cf", "3": "#8a95a3", "2": "#59626f"}
    limbs(c, pal, {**g, "A": "#bcc6cf", "B": "#8a95a3", "C": "#59626f"}, pose=("out", "down"))
    detail(c, 15, 23, charge, y="#f8e0a0", z="#d19d5d")
    # kite shield on the right
    layer(c, 23, 20, """
yyyyyyyyyyy
yBBBBwBBBCy
yBBBBwBBBCy
yBBBBwBBCCy
ywwwwwwwwwy
yBBBBwBBCCy
yABBBwBCCCy
.yABBwBCCy.
.yABBwBCCy.
..yABwBCy..
...yywyy...
.....y.....
""", {"y": "#d9b45c", "w": "#f3ead0", "A": cloth[2], "B": cloth[1], "C": cloth[0]})
    h = head(s)
    if face == "visor":
        h.stamp(8, 5, """
......aaabbbcc......
....aaaabbbbbccc....
...aaabbbbbbbcccc...
..aaabbbbbbbbbcccd..
..aabbbbbbbbbbbccd..
..aabbbbbbbbbbbccd..
..abbbbbbbbbbbbccd..
..dddddddddddddddd..
..akkkkkkabkkkkkkd..
..akwkkkkabwkkkkkd..
..dddddddabddddddd..
..aabbbbbabbbbbccd..
..abbkbkbabkbkbccd..
...bbbbbbabbbbccd...
...bbkbkbabkbkccd...
....ccccccccccdd....
""", {**STEEL, "w": "#f3ead0"})
    else:
        h.stamp(12, 14, EYE, FACE).stamp(21, 14, EYE, FACE)
        h.stamp(17, 16, "54\n33", s)
        if face == "moustache":
            h.stamp(13, 18, ".aaabbbb.\naa..b..bb", {"a": "#c9762e", "b": "#8a4a1c"})
        else:
            h.stamp(15, 19, "mmmmm", FACE)
        h.stamp(8, 5, """
......aaabbbcc......
....aaaabbbbbccc....
...aaabbbbbbbcccc...
..aaabbbbbbbbbcccd..
..aabbbbbbbbbbbccd..
..abbbbbbbbbbbbccd..
..dddddddbcddddddd..
..ab.....bc....ccd..
..ab.....bc....ccd..
..ab...........ccd..
..bb...........ccd..
..bbb.........cccd..
...bbb.......cccd...
....bbb.....ccc.....
""", STEEL)
    h.stamp(13, 1, """
....xyyy...
..xxyyyyyz.
.xxyyyyyyyz
.xyy...yyzz
""", {"x": plume[2], "y": plume[1], "z": plume[0]})
    return merge(c, h)


# ---------------------------------------------------------------- Rogue
def rogue(cloth, skin, extra):
    c, s, pal, arm = hero(cloth, ("#231b19", "#b4b0a4"), ("#231b19", "#4c2b1c"), skin)
    # the sack, for your lunch
    layer(c, 23, 15, """
...dd....
..cabd...
.caabbd..
caaabbbd.
caaabbbbd
caabbbbbd
caabbbbdd
.cabbbdd.
..bbbdd..
""", {"a": "#d8be88", "b": "#a98c5c", "c": "#eedcae", "d": "#6d5636"})
    layer(c, 4, 19, "..a\n..a\n.ab\n.ab\n.ab\n.ab\nggg\n.m.", {"a": "#eef2f4", "b": "#8a95a3", "g": "#d19d5d", "m": "#4c2b1c"})
    limbs(c, pal, arm, pose=("out", "down"))
    detail(c, 13, 23, "l........l\n.l......l.\n..l....l..\n...llll...", l="#231b19")
    h = head(s)
    h.stamp(12, 14, EYE, FACE).stamp(21, 14, EYE, FACE)
    if extra == "mask":
        h.stamp(11, 17, "aaaaabbbbbbbbb\naaaaabbbbbbbbb\n.aaabbbbbbbbb.\n..abbbbbbbbb..", {"a": "#b8432e", "b": "#7a2a20"})
    elif extra == "beard":
        h.stamp(11, 17, "..a........b..\naa.aabbbbb.bbb\n.aaammmmmbbbb.\n..aaabbbbbbb..", {"a": "#4c2b1c", "b": "#2f1c14", "m": "#8a4a3a"})
    else:
        h.stamp(17, 16, "54\n33", s).stamp(16, 19, "..mm\nmmm.", FACE)
        h.stamp(9, 14, "r\nr\nr", {"r": "#b8432e"})
    h.stamp(8, 4, """
........aab.........
.....aaaabbbb.......
....aaabbbbbbcc.....
...aaabbbbbbbbccc...
..aaabbbbbbbbbcccc..
.aaabbbbbbbbbbbccc..
.aabbbbccccccbbbcccd
.aabbcdddddddcbbcccd
.aabcd.......ddbcccd
.aabd..........dbccd
.aabd...........bccd
.aabd...........bccd
.aabb...........bccd
..abb..........bbccd
..abbb........bbbcd.
...abbb......bbbccd.
....bbbb...bbbcccd..
""", {"a": cloth[2], "b": cloth[1], "c": cloth[0], "d": "#171014"})
    return merge(c, h)


# ---------------------------------------------------------------- Cleric
ROBE = """
..AABBBBBB..
.AAABBBBBBC.
AAABBBBBBBCC
AAABBBBBBBCC
AABBBBBBBCCC
rrrrrqqrrrrr
AABBBBBBBCCC
AABBBBBBBCCC
AABBBBBBBCCC
AAABBBBBBCCCC
"""


def cleric(stole, skin, hair):
    cloth = ("#a08a6c", "#dccaa4", "#fbf1d8")
    c, s, pal, arm = hero(cloth, (stole[0], "#f8e0a0"), ("#4c2b1c", "#7a4a2a"), skin)
    layer(c, 2, 6, """
..y.y..
.yyyyy.
yyzwzyy
.ywwwy.
yyzwzyy
.yyyyy.
..ymy..
...m...
...m...
...m...
...m...
...m...
...m...
...m...
...m...
...m...
...m...
...m...
...m...
...m...
...m...
...m...
...m...
...m...
...m...
""", {"y": "#eeb93c", "z": "#fbe588", "w": "#fffbe6", "m": "#814c2d"})
    limbs(c, pal, arm, torso=ROBE, pose=("out", "down"))
    detail(c, 14, 22, "xy....xy\nxy....xy\nxy....xy\nxy....xy\nxy....xy\n........\nxy....xy\nxy....xy\nzz....zz", x=stole[2], y=stole[1], z="#f8e0a0")
    h = head(s)
    h.stamp(12, 14, EYE, FACE).stamp(21, 14, EYE, FACE)
    h.stamp(17, 16, "54\n33", s)
    h.stamp(10, 17, "bb", s).stamp(24, 17, "bb", s)
    if hair == "tonsure":
        h.stamp(8, 8, """
.....444444443......
...a4455554443b.....
..aa4555544443bbb...
.aaa.........bbbbc..
.aa.............bc..
.aa.............bc..
.aa.............cc..
..a.............c...
""", {**s, "a": "#a8672e", "b": "#7d471d", "c": "#553013"})
        h.stamp(16, 19, "m..m\n.mm.", FACE)
    elif hair == "veil":
        h.stamp(7, 6, """
......aaaaabbbb.......
....aaaaaaabbbbbb.....
...aaaaaaaabbbbbbc....
..aaayyyyyyyyyybbbc...
..aayy.......yyybbc...
..aay..........ybbc...
..aa............bbc...
..aa............bbc...
..aa............bbc...
..aa............bbc...
..aaa..........bbbc...
..aaaa........bbbcc...
.aaaaaa......bbbbccc..
.aaaaaa.......bbbbcc..
""", {"a": "#fbf1d8", "b": "#dccaa4", "c": "#a08a6c", "y": stole[1]})
        h.stamp(16, 19, "mmmm", FACE)
    else:
        h.stamp(12, 18, ".aaaaabbbbb.\naaammmmmbbbb\naaaaabbbbbbb\n.aaaabbbbbb.\n..aaabbbbb..\n...aabbbb...", {"a": "#f6f1e6", "b": "#c9c0ae", "m": "#8a4a3a"})
        h.stamp(12, 12, "aaa\n", {"a": "#f6f1e6"}).stamp(21, 12, "bbb", {"b": "#c9c0ae"})
        h.stamp(11, 2, """
......xy......
.....xxyy.....
....xxxyyy....
...xxggyyyy...
..xxxggyyyyz..
..xggggggyyz..
.xxxxggyyyyzz.
.xxxxggyyyyzz.
.gggggggggggg.
""", {"x": stole[2], "y": stole[1], "z": stole[0], "g": "#f8e0a0"})
    return merge(c, h)


CROSS = "..yz..\n..yz..\nyyyyzz\n..yz..\n..yz.."
CHEVRON = "..yz..\n.yyzz.\nyy..zz\ny....z"
STAR = "..yy..\nyyyyzz\n.yyzz.\n.y..z."
BLUE = ("#1d3550", "#2f5f9a", "#5f94cf")
RED = ("#6d211d", "#b03a2e", "#dc6a4c")
VIOLET = ("#382350", "#5d3d82", "#8a66b0")
ALL = {
    "knight-1": lambda: knight(BLUE, CROSS, ("#7a2a20", "#c8452f", "#ee7a52"), "pale", "visor"),
    "knight-2": lambda: knight(RED, CHEVRON, ("#8a6f4c", "#eec578", "#fbf1d8"), "tan", "moustache"),
    "knight-3": lambda: knight(VIOLET, STAR, ("#1d3550", "#4a7fbe", "#8cc0ea"), "dark", "open"),
    "rogue-1": lambda: rogue(("#20312a", "#365244", "#527563"), "tan", "mask"),
    "rogue-2": lambda: rogue(("#2a2338", "#453b5c", "#655a82"), "pale", "beard"),
    "rogue-3": lambda: rogue(("#3a2a22", "#5f4636", "#84654e"), "dark", "plain"),
    "cleric-1": lambda: cleric(("#8a5a1c", "#d19d2e", "#f0c84a"), "pale", "tonsure"),
    "cleric-2": lambda: cleric(("#6d211d", "#b03a2e", "#dc6a4c"), "dark", "veil"),
    "cleric-3": lambda: cleric(("#1d3550", "#2f5f9a", "#5f94cf"), "tan", "mitre"),
}
SHADOW = (33, [(8, 28), (8, 28), (10, 26)])

if __name__ == "__main__":
    os.makedirs(OUTDIR, exist_ok=True)
    bg = (112, 132, 56, 255)
    sheet = Image.new("RGBA", (9 * 222, 216 + 70), bg)
    for i, (name, f) in enumerate(ALL.items()):
        im = f().image(SHADOW)
        im.save(os.path.join(OUTDIR, name + ".png"))
        t = Image.new("RGBA", (36, 36), bg); t.alpha_composite(im)
        sheet.paste(t.resize((216, 216), Image.NEAREST), (i * 222, 0))
        half = t.resize((18, 18), Image.BOX)
        sheet.paste(half.resize((54, 54), Image.NEAREST), (i * 222, 222))
        sheet.paste(t, (i * 222 + 70, 230)); sheet.paste(half, (i * 222 + 120, 238))
    sheet.save(os.path.join(OUTDIR, "..", "heroes-sheet.png"))
