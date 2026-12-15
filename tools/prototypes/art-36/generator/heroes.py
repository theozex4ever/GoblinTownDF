"""The hero party: Knight, Rogue and Cleric, each with variants of skin, hair and colours."""
import os
from figure import Fig
from goblins import spans, STEEL, WOOD, PUPIL, CLOTH
from px import hexc, ramp, to_img

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "out", "heroes")
os.makedirs(OUT, exist_ok=True)

SKIN = {
    "pale":  ramp("#a8745a", "#d49a78", "#eab88e", "#f8d8b8"),
    "tan":   ramp("#7a4a2c", "#a86e44", "#c98a56", "#e2aa74"),
    "brown": ramp("#4e2e18", "#704428", "#8e5a34", "#b07a4c"),
    "dark":  ramp("#2e1a0e", "#432818", "#5c3a22", "#7a5232"),
}
HAIR = {
    "black": ramp("#120c08", "#22180f", "#3a2a1c"),
    "brown": ramp("#2e1a0c", "#4e2e16", "#704422"),
    "red":   ramp("#4a1608", "#7a2810", "#a84a1e"),
    "blond": ramp("#8a6420", "#c09434", "#e4c060"),
    "grey":  ramp("#5a5650", "#8a8680", "#bcb8b0"),
}
GOLD = ramp("#6e4c0e", "#a07418", "#d8a830", "#f8dc6a")
TABARD = ramp("#182650", "#24407e", "#3460aa", "#4f7ccc")
FIELD = {
    "red":   ramp("#4a1010", "#7a1c18", "#a82a20", "#cc4a34"),
    "green": ramp("#123a1e", "#1e5a2c", "#2e7a3c", "#4a9a50"),
    "white": ramp("#8a8a92", "#b4b4bc", "#dcdce2", "#f4f4f8"),
    "black": ramp("#101014", "#1e1e26", "#2e2e3a", "#44444e"),
}
HOOD = {
    "violet": ramp("#16121e", "#241d32", "#352b4a", "#4a3e66"),
    "forest": ramp("#0e1a12", "#172a1c", "#223c28", "#30523a"),
    "wine":   ramp("#1e0c12", "#30141e", "#47202c", "#622e3e"),
}
ROBE = ramp("#7f6f50", "#b4a47e", "#dcd0ae", "#f6eed8")
LEATHER = ramp("#2e1a0e", "#4a2c18", "#6e4426", "#8e5c36")


def knight(skin, plume, field):
    f = Fig()
    # Sword, held upright in the left hand.
    f.rect(5, 2, 6, 16, "J")
    f.put(5, 1, "J")
    f.rect(2, 17, 9, 17, "g")
    f.rect(5, 18, 6, 20, "W")
    f.put(5, 21, "g"); f.put(6, 21, "g")
    # Plume streaming back from the helm's crest.
    f.grid(16, 0, ["..PPP", ".PPPPPP", "PPPPPPPPP", "PPPP..PPP", "........P"])
    # Great helm.
    spans(f, 3, [4, 5, 6, 6, 6, 6, 6, 6, 6, 5], "I")
    f.rect(13, 7, 22, 8, "x")
    f.rect(17, 9, 18, 11, "x")
    f.rect(17, 3, 18, 6, "V")
    # Pauldrons, arms and gauntlets.
    f.rect(8, 15, 10, 20, "M")
    f.ellipse(10.5, 14.5, 3.5, 2.6, "m")
    f.ellipse(25.5, 14.5, 3.5, 2.6, "m")
    f.grid(4, 18, ["KKKK", "KKKK", ".KKK"])
    # Tabard over mail.
    spans(f, 13, [5, 6, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7], "B")
    f.rect(17, 15, 18, 22, "y")
    f.rect(14, 17, 21, 18, "y")
    f.rect(11, 22, 24, 22, "b")
    f.put(17, 22, "Y"); f.put(18, 22, "Y")
    f.grid(11, 23, ["BBBBBB..BBBBBB", "BBBBB....BBBBB", "BBBB......BBBB"])
    # Steel legs and dark boots.
    f.rect(13, 26, 16, 30, "L")
    f.rect(19, 26, 22, 30, "l")
    f.grid(12, 31, ["DDDDD....DDDDD", "DDDDD....DDDDD"])
    # Kite shield on the right arm.
    f.poly([(23, 14), (34, 14), (34, 23), (28.5, 32), (23, 23)], "R")
    rim = [(x, y) for y in range(14, 33) for x in range(23, 35) if f.k[y, x] == "R"
           and any(f.k[y + dy, x + dx] != "R" for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))]
    for x, y in rim:
        f.put(x, y, "z")
    f.rect(27, 17, 30, 17, "Y")
    f.rect(28, 16, 29, 25, "Y")
    parts = {"I": STEEL, "M": STEEL, "m": STEEL, "L": STEEL, "l": STEEL, "K": STEEL, "J": STEEL[1:],
             "B": TABARD, "R": FIELD[field], "P": plume, "D": LEATHER, "W": WOOD}
    details = {"x": hexc("#141218"), "v": STEEL[0], "V": STEEL[4], "g": GOLD[2], "y": GOLD[2], "Y": GOLD[3], "b": LEATHER[1],
               "z": GOLD[1]}
    return f.render(parts, details)


def rogue(skin, hood, scarf):
    f = Fig()
    # Loot sack over the right shoulder, behind the cloak.
    f.ellipse(29, 15, 5.2, 5.6, "S")
    f.grid(25, 8, ["..ss", ".ss.", "ss.."])
    f.grid(28, 18, ["$", ".", "..$"])
    # Cloak flaring to the ankles.
    spans(f, 12, [6, 7, 8, 8, 8, 9, 9, 9, 9, 10, 10, 10, 10, 10, 10, 10, 10, 10, 10, 9], "c")
    # Pointed hood.
    f.grid(16, 1, ["..hh", ".hhhh"])
    spans(f, 3, [3, 4, 5, 6, 6, 7, 7, 7, 7, 7, 6, 6], "h")
    # Face in shadow, eyes catching the light, a scarf over the mouth.
    spans(f, 7, [4, 4, 4, 4], "d")
    f.grid(14, 8, ["ww..ww"])
    f.grid(15, 9, ["E..E"])
    spans(f, 11, [5, 5], "K")
    f.grid(21, 12, ["KK", "KKK", ".KK"])
    # Leather jerkin down the front, belt with pouches.
    spans(f, 14, [3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3], "T")
    f.rect(14, 21, 21, 21, "b")
    f.put(17, 21, "Y")
    f.grid(13, 22, ["PP", "PP"])
    # Arm across the body, a dagger out.
    f.rect(9, 16, 11, 22, "A")
    f.grid(8, 22, ["HHHH", "HHHH"])
    f.line(6, 25, 3, 30, "J")
    f.line(7, 25, 4, 30, "j")
    f.rect(6, 24, 9, 24, "g")
    # Soft boots.
    f.grid(12, 32, ["DDDDD....DDDDD", ".DDDD....DDDD."])
    parts = {"h": HOOD[hood], "c": HOOD[hood], "A": HOOD[hood], "T": LEATHER, "S": CLOTH["hide"], "D": LEATHER,
             "K": scarf, "H": SKIN[skin]}
    details = {"d": hexc("#0c0a10"), "w": hexc("#f4f0c8"), "E": hexc("#0c0a10"), "b": LEATHER[0], "Y": GOLD[2],
               "P": LEATHER[2], "J": STEEL[3], "j": STEEL[2], "g": GOLD[1], "s": hexc("#8e6c3a"), "$": GOLD[3]}
    return f.render(parts, details)


def cleric(skin, hair, sash, beard=False, bald=False):
    f = Fig()
    # Sun staff on the left: a gold disc with rays, taller than the head.
    f.rect(5, 6, 6, 33, "W")
    f.ellipse(5.5, 4, 3.3, 3.3, "O")
    f.grid(0, 0, ["....u.....", ".u.....u..", "..........", "u.........u", "..........", ".u.....u..", "....u....."])
    # Robe falling to the floor in a wide bell.
    spans(f, 13, [5, 6, 7, 7, 7, 8, 8, 8, 8, 9, 9, 9, 10, 10, 10, 11, 11, 11, 11, 11], "R")
    # Head, hair, face.
    spans(f, 3, [3, 4, 5, 5, 5, 5, 5, 5, 4, 3], "H")
    if not bald:
        f.grid(13, 2, [".ZZZZZZZZ.", "ZZZZZZZZZZ", "ZZ......ZZ", "Z........Z", "Z........Z"])
    else:
        f.grid(15, 3, ["qq"])
    f.grid(15, 7, ["p..p"])
    f.grid(16, 10, ["mm"])
    if beard:
        f.grid(13, 9, ["Z........Z", "ZZ..mm..ZZ", ".ZZZZZZZZ.", "..ZZZZZZ..", "...ZZZZ..."])
    # Gold stole down the front, rope belt, wide sleeves meeting at the staff.
    f.rect(14, 14, 15, 31, "y")
    f.rect(20, 14, 21, 31, "y")
    f.rect(11, 21, 24, 21, "b")
    f.grid(16, 21, ["bb", ".b", "b."])
    f.poly([(7, 14), (12, 13), (13, 22), (7, 21)], "s")
    f.poly([(23, 13), (28, 14), (28, 21), (22, 22)], "s")
    f.grid(5, 17, ["HHH", "HHH"])
    f.grid(28, 19, ["HH", "HH"])
    f.grid(17, 15, ["X", "X", "X"])
    f.grid(16, 16, ["X.X"])
    parts = {"R": ROBE, "s": ROBE, "H": SKIN[skin], "Z": HAIR[hair], "W": WOOD, "O": GOLD}
    details = {"p": hexc("#1b100a"), "m": SKIN[skin][0], "y": sash, "b": hexc("#8e6c3a"), "u": GOLD[3],
               "X": GOLD[3], "q": SKIN[skin][3]}
    return f.render(parts, details)


HEROES = {
    "knight-1": lambda: knight("pale", FIELD["red"], "red"),
    "knight-2": lambda: knight("brown", FIELD["white"], "green"),
    "knight-3": lambda: knight("tan", ramp("#6e4c0e", "#a07418", "#d8a830", "#f8dc6a"), "black"),
    "rogue-1": lambda: rogue("pale", "violet", FIELD["red"]),
    "rogue-2": lambda: rogue("dark", "forest", ramp("#6e4c0e", "#a07418", "#d8a830", "#f8dc6a")),
    "rogue-3": lambda: rogue("tan", "wine", ramp("#1a2e4a", "#284a70", "#3a6a96", "#5a8cb8")),
    "cleric-1": lambda: cleric("pale", "brown", GOLD[2]),
    "cleric-2": lambda: cleric("dark", "black", hexc("#4a7ac0"), beard=True),
    "cleric-3": lambda: cleric("tan", "grey", hexc("#c0402a"), beard=True, bald=True),
}

if __name__ == "__main__":
    for name, fn in HEROES.items():
        to_img(fn()).save(os.path.join(OUT, name + ".png"))
    print("ok")
