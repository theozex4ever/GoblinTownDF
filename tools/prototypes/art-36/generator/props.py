"""Spikes, materials, Room fixtures and stairs."""
import os
import numpy as np
from figure import Fig
from goblins import STEEL, WOOD, CLOTH
from px import hexc, ramp, to_img

D = os.path.dirname(os.path.abspath(__file__))
for sub in ("traps", "materials", "rooms", "terrain"):
    os.makedirs(os.path.join(D, "out", sub), exist_ok=True)

ROCK = ramp("#2a2832", "#46434f", "#6a6676", "#9a96a6", "#cac6d4")
PIT = ramp("#0e0907", "#1e130d", "#2e1e14", "#3e2a1c")
CLAY = ramp("#5a3420", "#7e4c2c", "#a06438", "#c0804c")
BLOOD = ramp("#4a0e0a", "#7a1810", "#a8281c")
STRAW = ramp("#6e5418", "#9c7a26", "#c4a03a", "#e4c66a")
SOIL = ramp("#1e120a", "#2c1b10", "#3c2616", "#4e331e")
LOG = ramp("#3a2212", "#5a3a1e", "#7c5430", "#9c7044")
GROG = ramp("#0e3a3a", "#1a5c58", "#2a8a80", "#5cc0b0")
IRON = ramp("#1e1e24", "#34343e", "#505060", "#76768a")


def spike(spent=False):
    f = Fig()
    # A shallow pit with an earth rim.
    f.ellipse(17.5, 23, 15.5, 9.5, "r")
    f.ellipse(17.5, 23.5, 13.2, 7.6, "P")
    if not spent:
        # Back row, then the front row over it: sharpened stone stakes.
        for x, top, base in ((11, 6, 24), (24, 6, 24), (17.5, 3, 22)):
            f.poly([(x - 2.6, base), (x, top), (x + 2.6, base)], "S")
        for x, top, base in ((7, 13, 29), (17.5, 12, 30), (28, 13, 29)):
            f.poly([(x - 3, base), (x, top), (x + 3, base)], "s")
        for x, top in ((11, 6), (24, 6), (17, 3), (7, 13), (17, 12), (28, 13)):
            f.put(int(x), top, "w")
    else:
        # Snapped stubs, the points lying in the pit, and blood.
        for x, top, base in ((11, 18, 24), (24, 19, 24), (17.5, 17, 22)):
            f.poly([(x - 2.6, base), (x - 1.5, top), (x + 1.8, top + 1), (x + 2.6, base)], "S")
        for x, top, base in ((7, 23, 29), (17.5, 22, 30), (28, 24, 29)):
            f.poly([(x - 3, base), (x - 2, top), (x + 2, top + 1), (x + 3, base)], "s")
        f.grid(3, 31, ["..ww", "wwww..."])
        f.line(22, 30, 27, 27, "W")
        f.grid(6, 16, ["..B", ".BBB", "BBbB", ".BB"])
        f.grid(14, 19, ["BB.", "BbB", ".B."])
        f.grid(22, 18, [".BB", "BBB", "bB"])
        f.grid(10, 27, ["b.B", ".BBb", "..B"])
        f.grid(25, 24, ["Bb", "BB"])
    parts = {"r": CLAY, "P": PIT, "S": ROCK, "s": ROCK}
    details = {"w": ROCK[4], "W": ROCK[3], "B": BLOOD[2], "b": BLOOD[1]}
    return f.render(parts, details, shadow=False)


def material(kind):
    f = Fig(18, 18)
    if kind == "dirt":
        f.ellipse(6.5, 11, 4.6, 3.8, "a")
        f.ellipse(12, 12, 4.2, 3.6, "b")
        f.ellipse(9, 7, 3.8, 3.2, "c")
        f.grid(5, 9, ["w..", "..w"])
        f.grid(11, 12, ["w"])
        parts = {"a": CLAY, "b": CLAY, "c": CLAY}
        details = {"w": ramp("#6a6676")[0]}
    elif kind == "stone":
        f.poly([(2, 12), (6, 5), (12, 4), (16, 9), (14, 15), (5, 15)], "a")
        f.poly([(8, 9), (12, 7), (14, 10), (11, 13)], "b")
        parts = {"a": ROCK, "b": ROCK}
        details = {}
    elif kind == "grub":
        # A fat pink larva curled on itself.
        f.ellipse(9, 10, 6.6, 4.8, "a")
        f.ellipse(4.5, 8, 2.8, 2.6, "h")
        for x in (7, 10, 13):
            f.line(x, 6, x, 14, "s")
        f.put(4, 7, "e")
        parts = {"a": ramp("#7a3048", "#b4546e", "#e080a0", "#f8b4c8"), "h": ramp("#6a2a3a", "#a04860", "#d07088", "#f0a0b8")}
        details = {"s": hexc("#a04860"), "e": hexc("#1b100a")}
    elif kind == "fungus":
        # A purple cap with pale spots over a thick stem.
        f.rect(7, 9, 11, 15, "s")
        f.ellipse(9, 7.5, 7.4, 4.6, "c")
        f.grid(5, 5, ["w...w", "..w..", "....."])
        f.put(12, 7, "w")
        parts = {"s": ramp("#8a8070", "#b8ac94", "#dcd2b8", "#f0eadc"), "c": ramp("#3a1a4a", "#5e2c74", "#8a44a4", "#b070cc")}
        details = {"w": hexc("#f0e0f4")}
    elif kind == "grog":
        # A clay jug with a cork and a teal slosh.
        f.ellipse(9, 11, 6, 5.6, "j")
        f.rect(7, 2, 10, 6, "n")
        f.rect(7, 1, 10, 2, "k")
        f.grid(12, 6, ["hh", "..h", "..h", ".hh"])
        f.rect(5, 9, 13, 10, "g")
        parts = {"j": CLAY, "n": CLAY, "k": LOG, "h": CLAY}
        details = {"g": GROG[2]}
    return f.render(parts, details, shadow=False)


def room(kind):
    f = Fig()
    parts, details = {}, {}
    if kind == "pile":
        # A low rack: planks on two runners, a coil of rope.
        f.rect(4, 9, 31, 12, "a")
        f.rect(4, 15, 31, 18, "b")
        f.rect(4, 21, 31, 24, "c")
        f.rect(4, 27, 31, 30, "d")
        f.rect(7, 7, 9, 32, "R")
        f.rect(26, 7, 28, 32, "r")
        for y in (10, 16, 22, 28):
            f.put(8, y, "n"); f.put(27, y, "n")
        parts = {k: LOG for k in "abcdRr"}
        details = {"n": IRON[3]}
    elif kind == "grub-pit":
        f.ellipse(17.5, 18, 16, 14, "c")
        f.ellipse(17.5, 18.5, 12.5, 10.5, "s")
        f.grid(10, 14, ["w....w", "...w..", "w.....w"])
        f.grid(19, 22, [".w..w", "w....", "...w."])
        parts = {"c": CLAY, "s": SOIL}
        details = {"w": SOIL[3]}
    elif kind == "fungus-farm":
        # A soil bed in a frame of logs, with a clear margin so the Room's tint shows round it.
        f.rect(7, 8, 28, 28, "s")
        for y in (12, 17, 22):
            f.rect(9, y, 26, y, "f")
        f.rect(4, 5, 31, 7, "a")
        f.rect(4, 29, 31, 31, "b")
        f.rect(4, 8, 6, 28, "c")
        f.rect(29, 8, 31, 28, "d")
        for x, y in ((4, 5), (31, 5), (4, 31), (31, 31)):
            f.put(x, y, ".")
        parts = {"s": SOIL, "a": LOG, "b": LOG, "c": LOG, "d": LOG}
        details = {"f": SOIL[0]}
    elif kind == "brewery":
        # A wooden vat with iron hoops, grog on top, a tap.
        f.ellipse(17.5, 21, 13, 11, "v")
        f.rect(5, 12, 30, 21, "v")
        f.ellipse(17.5, 11, 12.5, 6, "V")
        f.ellipse(17.5, 11, 10, 4.2, "g")
        f.grid(13, 10, ["ww...", "..w..w"])
        for y in (17, 25):
            f.rect(5, y, 30, y, "h")
        f.rect(6, 28, 29, 28, "h")
        f.rect(16, 23, 19, 24, "t")
        f.put(18, 25, "G")
        for x in range(8, 30, 5):
            f.rect(x, 18, x, 24, "e")
        parts = {"v": LOG, "V": LOG, "g": GROG}
        details = {"h": IRON[2], "t": IRON[1], "G": GROG[3], "w": GROG[3], "e": LOG[1]}
    elif kind == "sleeping-heap":
        # A heap of straw with a ragged blanket thrown over it.
        f.ellipse(17.5, 19, 16, 12, "s")
        f.poly([(10, 12), (28, 10), (31, 24), (12, 29), (7, 22)], "b")
        f.grid(4, 9, ["y...y....y..y", "", ".y........y"])
        for x, y in ((5, 20), (8, 27), (29, 27), (32, 18), (15, 30), (24, 30)):
            f.put(x, y, "y")
        f.line(12, 15, 27, 13, "p")
        f.line(13, 22, 28, 19, "p")
        parts = {"s": STRAW, "b": CLOTH["rust"]}
        details = {"y": STRAW[3], "p": CLOTH["rust"][0]}
    return f.render(parts, details, shadow=False)


def stairs():
    """Steps cut down into the floor, each darker as it descends, with a wooden rail."""
    f = Fig()
    f.rect(5, 3, 30, 33, "r")
    for i, y in enumerate(range(6, 31, 5)):
        f.rect(8, y, 27, y + 3, "abcde"[i])
        f.rect(8, y + 4, 27, y + 4, "x")
    f.rect(5, 3, 6, 33, "L")
    f.rect(29, 3, 30, 33, "l")
    steps = ramp("#6a6676", "#55515f", "#433f4c", "#33303b", "#25222b", "#191720")
    parts = {"r": PIT, "L": LOG, "l": LOG}
    for i, k in enumerate("abcde"):
        parts[k] = [steps[min(5, i + j)] for j in (2, 1, 0, 0)][::-1]
    details = {"x": hexc("#0c0a0e")}
    return f.render(parts, details, shadow=False)


if __name__ == "__main__":
    to_img(spike()).save(os.path.join(D, "out", "traps", "spike-armed.png"))
    to_img(spike(True)).save(os.path.join(D, "out", "traps", "spike-spent.png"))
    for m in ("dirt", "stone", "grub", "fungus", "grog"):
        to_img(material(m)).save(os.path.join(D, "out", "materials", m + ".png"))
    for r in ("pile", "grub-pit", "fungus-farm", "brewery", "sleeping-heap"):
        to_img(room(r)).save(os.path.join(D, "out", "rooms", r + ".png"))
    to_img(stairs()).save(os.path.join(D, "out", "terrain", "stairs.png"))
    print("ok")
