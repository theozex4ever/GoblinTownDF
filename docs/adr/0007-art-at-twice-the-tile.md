# ADR 0007: Art is drawn at twice the map tile

**Status:** Accepted · 2026-12-14 · Supersedes the GDD's "32×32-pixel tiles and goblin frames" sprite decision. The sim is untouched.

## Amendment · 2026-12-15

The third visual pass keeps the scale, zoom and filtering but not every size below. Figures are now taller than a tile and stand on it: Grunts 40×48, Brutes 56×60, Heroes 40×56 (`WarrenView.BodyRect`, `HeroSpriteRect`). Event icons keep off a goblin's footprint (`FootprintRect`), not its whole sprite, and bodies are drawn back row first. Terrain atlases are 16×16 tiles. Rooms are drawn as joined areas with quarter-tile borders, as Solid terrain is.

## Context

The map tile is 18 logical pixels and the first art pass was 32×32. Every sprite and texture was squeezed by 0.56 with nearest-neighbour filtering, which drops close to half the art's pixels unevenly. Then the 1280×720 window was stretched by a fraction on larger screens. Detail turned to mush at overview zoom, and wall edges could not line up. Theo asked for art that reads clearly, connects, and looks finished.

## Decision

- **Art scale 2.** Map art is drawn at twice the tile: 36×36 tiles, props and figures, a 48×48 Brute (its sprite spills 3 px past its tile), and 18×18 materials. `WarrenView.ArtScale` names it.
- **Zoom doubles and halves:** 1×, 2× and 4×. At 2× the art is pixel for pixel; at 4× each art pixel is a clean 2×2. At 1× the view filters bilinearly. At exactly half size that is a 2×2 average, so the overview is a clean miniature, not a decimation. From 2× up it filters nearest-neighbour (`WarrenView.FilterFor`).
- **The window scales by whole numbers** (`window/stretch/scale_mode="integer"`), so screen pixels stay square.
- **Terrain is atlases, not single tiles.** Each Floor and Solid texture is an 8×8-tile atlas that wraps. A cell shows the atlas tile at its coordinates, offset per level, so neighbouring cells always show neighbouring atlas tiles, and every seam matches.
- **Solid tiles join by quarter-tile edges.** Each quarter looks at its two side neighbours and the diagonal between them, and takes one of four pieces: a side lip, a top lip or wall face, an outer corner, or an inner corner. Open ground to the north, west or east gives a lit lip; open ground to the south gives a wall face. A Floor below or east of a Solid gets a soft cast shadow. Past the map's edge counts as Solid.
- **Looks come from the index.** A goblin or Hero picks its look from its index. Every cosmetic choice (look, atlas tile, edge variant) comes from coordinates or indices and never from the sim's RNG.

## Considered options

- **Make the tile 32 px** and show the art at 1:1 at normal zoom, with a 0.5× overview. This gives the most detail at default zoom, but about 120 places use `CellSize`, the HUD layout checks depend on it, and the overview would still need a reduction.
- **Draw art at 18×18,** pixel-perfect at every zoom with no code change. It was rejected for having too little room to tell classes and looks apart.
- **Keep 32×32 art.** This is the status quo that prompted the change.

## Consequences

- Pixel checks compare renders against the art as the renderer filters it (`game/tests/ArtSampling.cs`), not a copy of nearest-neighbour sampling.
- New map art must be 2× its drawn size. HUD icons show the art at map size (18 px) with linear filtering.
- The 3× zoom step is gone.
