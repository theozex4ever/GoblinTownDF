# Terrain

Map terrain at twice the 18-pixel tile ([ADR 0007](../../../docs/adr/0007-art-at-twice-the-tile.md)). The look is for adults: muted, damp, overcast and trampled. Floors stay calm so goblins read on them, undug ground recedes to near black, and a cliff is a thin cold rim over a heavily shadowed face.

Each Floor and Solid texture is an atlas of 16×16 tiles, 36 px each (576×576), that wraps. A cell shows the atlas tile at its coordinates, offset per level, so neighbouring cells show neighbouring atlas tiles and no seam shows.

| File | Use |
| --- | --- |
| `surface.png` | Dirt Floor on z0: thin olive-grey and khaki turf over mud, dead tufts, wet hollows, twigs and grit. |
| `dirt-floor.png` | Dirt Floor below z0: cold grey-brown packed mud, scuffed, cracked in places and faintly wet. |
| `stone-floor.png` | Stone Floor at any level: grimy, chipped dark grey slabs. |
| `dirt-solid.png` | Unexcavated Solid dirt: near-black earth, quiet clods with the odd root and buried stone. |
| `stone-solid.png` | Unexcavated Solid stone: near-black angular slabs. |
| `dirt-solid-edges.png`, `stone-solid-edges.png` | Edge sheets: four pieces of 36 px (side lip, top lip and south face, outer corner, inner corner), each holding all four 18 px quarters, in two variants stacked. |
| `solid-shadows.png` | The shadow a Solid casts on a Floor below it, east of it, or only diagonally. |
| `stairs.png` | A shaft lined with weathered timber with treads going down, drawn over the Floor texture on every level the stairs link. |

Each quarter of a Solid tile takes its edge piece from its two side neighbours and the diagonal between them (`WarrenView.EdgePiece`). Past the map's edge counts as Solid. Each quarter picks its own variant, so every rim and face is built from whole stones inside one quarter and any variant joins any other. The variant, the atlas tile and every other choice come from coordinates, never the sim's RNG. Open air stays dark and is never drawn as Floor. Grass, grit, roots and glints are visual only.

Drawn by the generators in [`tools/prototypes/goblin-town/generator/`](../../../tools/prototypes/goblin-town/generator/) (`gt_ground.py`, `gt_cliffs.py`; `gt_preview.py` composes warrens as `WarrenView` does). The `.aseprite` sources are in [`tools/prototypes/goblin-town/sources/terrain/`](../../../tools/prototypes/goblin-town/sources/terrain/).
