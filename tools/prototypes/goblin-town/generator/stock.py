"""Weathers the materials and the Spike pit: the art-36 drawings with their candy colours drained, each hue pulled to what the thing really is.

Run: python3 stock.py. It reads the art-36 sources through Aseprite and writes game/art/materials and game/art/traps.
"""
import os
import subprocess
import tempfile

import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
OLD = os.path.join(HERE, "..", "..", "art-36", "sources")
ART = os.path.join(HERE, "..", "..", "..", "..", "game", "art")
ASEPRITE = os.environ.get("ASEPRITE", "aseprite")

# name: (folder, how much of its own hue is kept, how bright, the tint it is pulled to)
STOCK = {
    "dirt": ("materials", 0.45, 0.82, (1.04, 0.99, 0.92)),
    "fungus": ("materials", 0.42, 0.95, (1.02, 0.97, 1.00)),
    "grog": ("materials", 0.50, 0.85, (1.03, 0.98, 0.92)),
    "grub": ("materials", 0.46, 0.92, (1.06, 1.00, 0.84)),
    "stone": ("materials", 0.35, 0.85, (1.00, 1.00, 0.97)),
    "spike-armed": ("traps", 0.45, 0.80, (1.00, 0.99, 0.96)),
    "spike-spent": ("traps", 0.60, 0.78, (1.00, 0.98, 0.95)),
}

with tempfile.TemporaryDirectory() as tmp:
    for name, (folder, keep, bright, tint) in STOCK.items():
        png = os.path.join(tmp, name + ".png")
        subprocess.run([ASEPRITE, "-b", os.path.join(OLD, folder, name + ".aseprite"), "--save-as", png], check=True, stdout=subprocess.DEVNULL)
        a = np.array(Image.open(png).convert("RGBA")).astype(float)
        grey = (a[..., :3] @ [0.30, 0.59, 0.11])[..., None]
        rgb = (grey + (a[..., :3] - grey) * keep) * bright * np.array(tint)
        a[..., :3] = np.clip(rgb, 0, 255)
        Image.fromarray(a.round().astype(np.uint8), "RGBA").save(os.path.join(ART, folder, name + ".png"))
