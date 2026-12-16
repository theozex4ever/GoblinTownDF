"""Whole-warren preview: terrain, rooms, items, goblins, heroes and spikes as the game will layer them."""
import os
from PIL import Image
from scene import compose, half, T

D = os.path.dirname(os.path.abspath(__file__))
O = os.path.join(D, "out")
MAP = [
    "%%%%%%%%%%##########",
    "%%,,,,,%%#.....#####",
    "%,,,,,,,%#.......###",
    "%,,%%,,,,.........##",
    "%,,%%,,,,.....##...#",
    "%%,,,,,%#.....##...#",
    "%%%,,,%%##.........#",
    "%%%,,%%####...>....#",
    "%%,,,,,%%##........#",
    "%%%%%%%%%##########%",
]
im = compose(MAP)
def put(path, x, y, big=False):
    sp = Image.open(os.path.join(O, path)).convert("RGBA")
    off = (T - sp.width) // 2
    im.alpha_composite(sp, (x * T + off, y * T + off))
# Rooms
for x in range(11, 14):
    put("rooms/fungus-farm.png", x, 1)
put("rooms/grub-pit.png", 11, 2); put("rooms/grub-pit.png", 12, 2)
put("rooms/brewery.png", 17, 4); put("rooms/brewery.png", 18, 4)
for x in (16, 17, 18):
    put("rooms/sleeping-heap.png", x, 6)
for x in (2, 3):
    for y in (1, 2):
        put("rooms/pile.png", x, y)
put("materials/stone.png", 2, 1); put("materials/dirt.png", 3, 1); put("materials/grub.png", 2, 2); put("materials/grog.png", 3, 2)
im.alpha_composite(Image.open(os.path.join(O, "terrain/stairs.png")), (14 * T, 7 * T))
put("traps/spike-armed.png", 9, 3); put("traps/spike-armed.png", 9, 4); put("traps/spike-spent.png", 8, 4)
put("goblins/grunt-1.png", 11, 3); put("goblins/grunt-2.png", 12, 4); put("goblins/grunt-3.png", 10, 5)
put("goblins/grunt-4.png", 17, 7); put("goblins/grunt-5.png", 13, 6); put("goblins/grunt-6.png", 16, 3)
put("goblins/grunt-7.png", 12, 1); put("goblins/grunt-8.png", 18, 5)
put("goblins/brute-1.png", 11, 7); put("goblins/brute-2.png", 6, 4)
put("heroes/knight-1.png", 5, 3); put("heroes/rogue-1.png", 3, 5); put("heroes/cleric-1.png", 4, 6)
put("materials/fungus.png", 13, 1)
im.save(os.path.join(O, "full-2x.png"))
h = half(im)
h.resize((h.width * 2, h.height * 2), Image.NEAREST).save(os.path.join(O, "full-1x-shown2x.png"))
print("ok")
