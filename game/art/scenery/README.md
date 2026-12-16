# Scenery art

Drawn at twice the map tile ([ADR 0007](../../../docs/adr/0007-art-at-twice-the-tile.md)), lit from the top left, outlined in a warm near-black, each with a soft ground shadow in two flat rings.

The generator is [`tools/prototypes/goblin-town/generator/scenery.py`](../../../tools/prototypes/goblin-town/generator/scenery.py): trees are composed from hand-drawn leaf clumps and needle bunches, rocks face by face, plants from character maps. Editable Aseprite sources are in `tools/prototypes/goblin-town/sources/scenery/`. The style target is the reference picture in `tools/prototypes/sprites/reference-study/`; nothing is pasted from it.

| Art | Stands |
| --- | --- |
| `conifer-a`, `-b`, `-c` (64×84, 56×76, 40×50) | round the map |
| `leafy-a`, `-b`, `autumn` | round the map |
| `bush-a`, `-b`, `boulder-a`, `-b`, `-c`, `stump`, `log` | round the map |
| `buried-a`, `-b` | in the earth round the map, underground |
| `fern-a`, `-b`, `grass-a`, `-b`, `clover`, `mushrooms`, `pebbles-a`, `-b`, `flowers-red`, `-white`, `-gold` | on bare Surface tiles, and round the map |

The plants are one 36×36 tile each and cover little of it. Their edge is deep green, not the near-black of objects, so they read as ground and not as something to pick up. The mushrooms are small and tan so as not to pass for Fungus, and the pebbles small so as not to pass for Stone.

After changing a PNG, import it (`godot-mono --headless --path game --editor --import --quit`) and run `game/tests/SceneryChecks.tscn`.
