# Rooms as joined areas

Each connected patch of one Room is drawn as one defined area ([ADR 0007](../../../docs/adr/0007-art-at-twice-the-tile.md) scale: 36 px of art to an 18 px tile). `WarrenView.Rooms.cs` lays them down and `RoomSprites` caches them. Nothing here touches the sim or its RNG: scatter comes from coordinates.

| Room | Ground | Border | Props |
| --- | --- | --- | --- |
| `pile` | Duckboards on trodden earth | Straw rope between timber posts | One crate or goblin sign to an area, gone from a tile that holds stock |
| `grub-pit` | Olive compost, sunken | Fieldstones, with the pit's inner wall showing | Pail, shovel, crossed bones |
| `fungus-farm` | Dark soil in unbroken furrows | Peeled logs with sawn posts at the corners | Watering can, hoe, lantern |
| `brewery` | Red-stained boards | Dark beam strapped with iron | One vat to an area, then barrels, bottle crates, sacks |
| `sleeping-heap` | Straw | A ragged rim of straw | Blankets and pillows |

For each Room:

- `<name>-fill.png`, 144×144: four by four tiles of ground, which wrap.
- `<name>-edge.png`, 144×72: the border in quarter tiles, as the terrain's edge sheets are built. Side edge, top or bottom edge, outer corner and inner corner in a row, in two variants. A quarter takes a piece wherever a neighbour on that corner is not the same Room.
- `<name>-props.png`: a row of 36×36 props.
- `<name>.png`, 36×36: the Tool palette's icon.

The ground is pulled in 4 px (Pile, Brewery) or 6 px (the rest) from a bordered side, so the terrain shows round the border and two Rooms side by side each keep their own.

Props go on tiles whose coordinate hash ranks first among their neighbours in the area, so no two side by side both hold one, every area has at least one, and painting a tile changes only what is next to it. A waiting Brewery tile draws a grey copy of all three sheets.

Grub Pit and Fungus Farm art holds no crop and no Grub: only real units show those. No prop copies a resource sprite.

The Aseprite sources are in [`tools/prototypes/goblin-town/sources/rooms/`](../../../tools/prototypes/goblin-town/sources/rooms/), and `tools/prototypes/goblin-town/generator/rooms.py` drew them. Re-running it overwrites hand edits. It supersedes the Room fixtures in `tools/prototypes/art-36/`.
