"""python3 sheet.py out.png file1.png file2.png ...  -> each sprite on a floor tile at 2x zoom (36px shown x5) and at 1x (half, shown x5)."""
import sys, os
import numpy as np
from PIL import Image, ImageDraw
from scene import half

D = os.path.dirname(os.path.abspath(__file__))
floor = Image.open(os.path.join(D, "out", "terrain", "dirt-floor.png")).convert("RGBA")
stone = Image.open(os.path.join(D, "out", "terrain", "stone-floor.png")).convert("RGBA")

out, files = sys.argv[1], sys.argv[2:]
S = 5
cell = 48 * S + 16
img = Image.new("RGBA", (len(files) * cell + 16, 48 * S * 2 + 60), (32, 26, 22, 255))
d = ImageDraw.Draw(img)
for i, f in enumerate(files):
    sp = Image.open(f).convert("RGBA")
    w, h = sp.size
    bg = (floor if i % 2 == 0 else stone).crop((0, 0, 48, 48)) if w > 36 else (floor if i % 2 == 0 else stone).crop((36, 36, 72, 72))
    tile = bg.copy()
    tile.alpha_composite(sp, ((bg.width - w) // 2, (bg.height - h) // 2))
    x = 16 + i * cell
    img.alpha_composite(tile.resize((tile.width * S, tile.height * S), Image.NEAREST), (x, 10))
    small = half(tile)
    img.alpha_composite(small.resize((small.width * S * 2 // 2, small.height * S * 2 // 2), Image.NEAREST), (x, 48 * S + 30))
    d.text((x, 48 * S + 16), os.path.basename(f)[:-4], fill=(240, 220, 180, 255))
img.save(out)
