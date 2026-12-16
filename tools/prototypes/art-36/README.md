# Second visual pass: art at twice the tile

Every map asset in `game/art/` was redrawn here at twice the 18-pixel tile ([ADR 0007](../../../docs/adr/0007-art-at-twice-the-tile.md)), for readability and polish. The [third pass](../goblin-town/README.md) has since replaced all of it except the drawings behind the materials and the Spike.

- `sources/<folder>/<name>.aseprite` is the editable master of each runtime PNG, in matching folders. To change a sprite, open its source in Aseprite, edit it, and export the PNG over `game/art/<folder>/<name>.png`. Copies live in the shared Aseprite workspace under `goblintowndf/art-36/`.
- `generator/` holds the Python (numpy and Pillow) that drew the first version of the pass. Re-running it overwrites hand edits, so use it only to start a new family of assets.
  - `px.py` and `figure.py`: noise, palettes, part regions, cel shading lit from the top left, and outlines.
  - `goblins.py`, `heroes.py`: Grunt and Brute looks; Knight, Rogue and Cleric looks.
  - `props.py`: Spikes, materials, Room fixtures, stairs.
  - `terrain.py`, `walls.py`: seamless atlases, Solid edge sheets, wall shadows.
  - `scene.py`, `full.py`, `sheet.py`: previews that compose the map as `WarrenView` does.

Run any script from `generator/`; output goes to `generator/out/` (not tracked). The generator calls Solid terrain "wall": `dirt-wall.png`, `dirt-wall-edges.png` and `wall-shadows.png` ship as `dirt-solid.png`, `dirt-solid-edges.png` and `solid-shadows.png`.

## Style

- Chunky shapes with one dark outline round each figure.
- Flat colour areas with a shadow band on the right and bottom and a lit rim on the top and left. The light comes from the top left.
- Every part a body is read by (ears, helm, hood, staff, stakes) is at least two art pixels wide, so it survives the half-size overview.
- Each class or kind has one colour that marks it out:
  - Grunts: yellow-green skin and rags.
  - Brutes: bulk, a steel pauldron and a weapon.
  - Knight: blue tabard and steel.
  - Rogue: a dark hood, a sack and a dagger.
  - Cleric: a cream robe, a gold stole and a sun staff.
- `previews/`: before-and-after captures from the game, and sheets of every look.
