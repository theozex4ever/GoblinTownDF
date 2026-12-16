# Runtime art

The first visual pass uses chunky pixel art, a square overhead map and front-facing Grunts with visible faces. Starting society is rough: ragged clothes, bare feet, timber, rope, clay and straw. The supplied control-room reference depicts the later, more developed society; knowledge blessings remain visual direction rather than a gameplay system.

All map art is drawn at **twice the 18-pixel tile** ([ADR 0007](../../docs/adr/0007-art-at-twice-the-tile.md)): 2× zoom shows it pixel for pixel, 4× doubles it, and the 1× overview is a clean half-size. The third visual pass redrew it after the control-room reference; sources and generators are in [`tools/prototypes/goblin-town/`](../../tools/prototypes/goblin-town/README.md). What that pass left alone (materials, traps) comes from [`tools/prototypes/art-36/`](../../tools/prototypes/art-36/README.md).

| Folder | Source size | Runtime use |
| --- | --- | --- |
| `goblins/` | 36×36 Grunts (5 looks), 48×48 Brutes (3 looks) | One static frame per goblin, its look picked by its index; starvation tint and status overlays on top |
| `heroes/` | 36×36, 3 looks per class | Knight, Rogue and Cleric; a Downed Hero's sprite lies on its side, greyed |
| `traps/` | 36×36 | Armed and spent Spike; the designated and waiting ghosts are made from the armed art at runtime |
| [terrain/](terrain/README.md) | 288×288 atlases, edge and shadow sheets, 36×36 stairs | Seamless Floor and Solid textures, joined Solid edges, wall shadows, stairs |
| [materials/](materials/README.md) | 18×18 | Loose and carried resources, Pile rows, Warren summary and Inspector |
| [rooms/](rooms/README.md) | 36×36 | One fixture per painted Room tile, and the matching Tool icon |

## Display and cues

The logical tile is 18 pixels. The map filters bilinearly at 1×, which halves the art cleanly, and nearest-neighbour at 2× and 4×. The window scales by whole numbers. Whole-map overview, pointer-anchored zoom, bounded middle-drag pan, and Home/Overview reset change only presentation; the HUD and simulation remain separate.

`WarrenView` draws terrain (atlas, Solid edges, wall shadows, stairs), Room tints and fixtures, Spikes, resource items or Pile counts, then goblins and their carried resources/status marks, then Heroes. Designation, hover and Event icon overlays retain their existing purposes. Piles retain full-first ordering, two counts and capacity highlights, with dark count backing over the rack artwork.

Grub Pit and Fungus Farm fixtures are empty growing beds. Only real spawned Grub or Fungus appears as yield; hauling and consumption remove those resource sprites. There is no decorative crop or fake progress indicator. Waiting loose items keep their shape but turn grey. A waiting Brewery greys its vat as well as its tint. Extremely crowded one- and two-pixel carried slots use material colours, because a sprite cannot be read at that size.

## Assets and validation

Runtime needs only these local PNGs. New art is authored in Aseprite; keep the `.aseprite` source in `tools/prototypes/goblin-town/sources/`, and export the PNG here. Earlier passes' sources, prompts and rejected trials stay under `tools/prototypes/`, outside the simulation.

After changing PNGs, import them in the Godot .NET editor, or run:

```bash
godot-mono --headless --path game --editor --import --quit
```

Run `bash tools/check.sh` from the repository root. With a display, `CarryDrawChecks` verifies sprite pixels, transparency, terrain/material selection, Room removal, resource/goblin layering, waiting cues and count ordering. Its 22 pixel scenarios are explicitly skipped under `--headless`; geometry alone does not verify appearance. `SelectionInputChecks` covers camera/input routing and `InspectorLayoutChecks` covers both supported test viewport layouts. Set `GOBLINTOWN_CAPTURE_DIR` to retain rendered captures. See [visual evidence](../../docs/evidence/pixel-art-pass/README.md).

Known follow-ups: animation frames, and later-society buildings. These fixtures add no construction costs, blocking tiles, required furniture or production rules.
