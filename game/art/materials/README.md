# Resource sprites

Transparent 18×18 PNGs, redrawn in the second visual pass ([ADR 0007](../../../docs/adr/0007-art-at-twice-the-tile.md)): twice the 9-pixel size they are drawn at on the map and the size they appear in the HUD.

| File | Material | Shape |
| --- | --- | --- |
| `dirt.png` | Dirt | Three clay clods with embedded grit |
| `stone.png` | Stone | Angular grey rock with a facet |
| `grub.png` | Grub | Fat pink larva with segment lines |
| `fungus.png` | Fungus | Purple mushroom with a cream stem |
| `grog.png` | Grog | Clay jug, cork and handle, a teal slosh band |

`MaterialSprites` shares these textures between map items and HUD stock rows, and caches grey variants for waiting loose items. Tiny crowded carried slots retain flat material colours. Pile icons accompany the existing two best counts.

The Aseprite sources and the generator are in [`tools/prototypes/art-36/`](../../../tools/prototypes/art-36/README.md). The first pass's PixelLab manifest stays in [`tools/prototypes/materials/`](../../../tools/prototypes/materials/pixellab-manifest.json).
