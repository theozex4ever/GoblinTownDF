# Terrain

Map terrain at twice the 18-pixel tile ([ADR 0007](../../../docs/adr/0007-art-at-twice-the-tile.md)). Each Floor and Solid texture is an atlas of 8×8 tiles, 36 px each, that wraps. A cell shows the atlas tile at its coordinates, offset per level, so neighbouring cells show neighbouring atlas tiles and no seam shows.

| File | Use |
| --- | --- |
| `surface.png` | Dirt Floor on z0: grass over earth, tufts, flowers and pebbles. |
| `dirt-floor.png` | Dirt Floor below z0: packed earth, grit, pebbles and cracks. |
| `stone-floor.png` | Stone Floor at any level: worn, low-contrast slabs with chisel marks. |
| `dirt-solid.png` | Unexcavated Solid dirt: dark clumped earth with roots and stones. |
| `stone-solid.png` | Unexcavated Solid stone: dark boulders lit from the top left, hairline cracks, rare crystal glints. |
| `dirt-solid-edges.png`, `stone-solid-edges.png` | Edge sheets: four pieces of 36 px (side lip, top lip and wall face, outer corner, inner corner), each holding all four 18 px quarters, in two variants stacked. |
| `solid-shadows.png` | The shadow a Solid casts on a Floor below it, east of it, or only diagonally. |
| `stairs.png` | Steps cut down into the floor, drawn over the Floor texture on every level the stairs link. |

Each quarter of a Solid tile takes its edge piece from its two side neighbours and the diagonal between them (`WarrenView.EdgePiece`). Past the map's edge counts as Solid. The variant, the atlas tile and every other choice come from coordinates, never the sim's RNG. Open air stays dark and is never drawn as Floor. Grass, grit, roots and glints are visual only.

Drawn by the generator in [`tools/prototypes/art-36/`](../../../tools/prototypes/art-36/README.md); the `.aseprite` sources are there too.
