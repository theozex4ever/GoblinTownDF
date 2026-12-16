# Rooms as joined areas

Each connected patch of one Room is drawn as one defined area. `WarrenView.Rooms.cs` lays them down and `RoomSprites` caches the art. Nothing here touches the sim or its RNG: scatter comes from coordinates.

**The art here is a placeholder.** It was drawn for a brighter, cosier look that has since been rejected, and is to be redrawn or regraded. New PNGs with the same names and layout drop in with no code change.

Art is at twice the map ([ADR 0007](../../../docs/adr/0007-art-at-twice-the-tile.md)): a tile is 36×36 art pixels, drawn in 18×18. `<name>` is `pile`, `grub-pit`, `fungus-farm`, `brewery` or `sleeping-heap`.

| File | Size | Layout |
| --- | --- | --- |
| `<name>-fill.png` | 144×144 | Ground atlas, 4×4 tiles. It wraps on all four sides and is opaque everywhere. |
| `<name>-edge.png` | 144×72 | Border pieces: 4 columns × 2 rows of 36×36, described below. |
| `<name>-props.png` | 36n×36 | n props in a row, each 36×36 with a clear background. n is read from the width. |
| `<name>.png` | 36×36 | Tool palette icon, with pixel (0, 0) clear. |

## Edge sheet

Columns, left to right. A tile is drawn as four 18×18 quarters, and each quarter is cut from **the same quarter** of its piece, so every column holds all four of its quarters.

| Column (x) | Piece | Top-left quarter | Top-right | Bottom-left | Bottom-right |
| --- | --- | --- | --- | --- | --- |
| 0 (0–35) | Side edge | West edge | East edge | West edge | East edge |
| 1 (36–71) | Top or bottom edge | North edge | North edge | South edge | South edge |
| 2 (72–107) | Outer corner | North-west | North-east | South-west | South-east |
| 3 (108–143) | Inner corner | North-west | North-east | South-west | South-east |

The two rows (y 0–35 and 36–71) are two variants of the same pieces; a tile picks one by its coordinates. Any variant sits beside any other, so both must match at tile ends. A quarter with no piece (all its neighbours on that corner are the same Room) shows ground only.

## Where the ground stops

On a bordered side the ground is pulled in from the tile's edge: **4 px** for `pile` and `brewery`, **6 px** for the others (`WarrenView.RoomInset`). The border must be opaque from wherever it starts to at least that depth, or the terrain shows through a gap. Outside the border the piece is clear and the terrain shows, so two Rooms side by side each keep their own. At an outer corner the ground is a square pulled in on both sides; at an inner corner it has a square notch of that size.

## Props

| Room | Frames now |
| --- | --- |
| `pile` | 0 crate |
| `grub-pit` | 0 pail, 1 shovel, 2 crossed bones |
| `fungus-farm` | 0 watering can, 1 hoe, 2 lantern |
| `brewery` | **0 vat** (one to an area, so keep it first), 1 barrel, 2 bottle crate, 3 sack |
| `sleeping-heap` | 0 blanket, 1 rumpled blanket, 2 blanket, 3 pillow, 4 rumpled blanket, 5 two pillows |

A Pile gets one prop to an area, hidden on a tile that holds stock. Other Rooms put a prop on each tile whose coordinate hash ranks first among its neighbours in the area, so no two side by side both hold one, every area has at least one, and painting a tile changes only what is next to it. A Brewery needs at least two frames; every other Room at least one.

A waiting Brewery tile draws a greyed copy of all three sheets, made at runtime.

Grub Pit and Fungus Farm art holds no crop and no Grub: only real units show those. No prop copies a resource sprite.

## Sources

The Aseprite sources are in [`tools/prototypes/goblin-town/sources/rooms/`](../../../tools/prototypes/goblin-town/sources/rooms/), and `tools/prototypes/goblin-town/generator/rooms.py` drew them. Re-running it overwrites hand edits. It supersedes the Room fixtures in `tools/prototypes/art-36/`.
