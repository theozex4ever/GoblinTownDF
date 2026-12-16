# Scenery art

An old, dark, hostile wood under an overcast sky: muted and low in saturation, lit weakly from the top left, outlined in near-black, each with a ground shadow in two flat rings. Drawn at twice the map tile ([ADR 0007](../../../docs/adr/0007-art-at-twice-the-tile.md)).

The generator is [`tools/prototypes/goblin-town/generator/scenery.py`](../../../tools/prototypes/goblin-town/generator/scenery.py): pines are placed branch by branch, dead trees limb by limb, rocks face by face, and small things are character maps. Editable Aseprite sources are in `tools/prototypes/goblin-town/sources/scenery/`.

| Art | Stands |
| --- | --- |
| `pine-a` to `-e`, `pine-rust` | round the map; `pine-e` is all but dead |
| `dead-a`, `-b`, `-c`, `snag` | round the map |
| `bramble-a`, `-b`, `boulder-a`, `-b`, `-c`, `stump`, `log` | round the map |
| `fog-a`, `-b` | over the wood |
| `buried-a`, `-b` | in the earth round the map, underground |
| `deadgrass-a`, `-b`, `weeds-a`, `-b`, `twigs`, `stones-a`, `-b`, `toadstools`, `bones-a`, `-b` | on bare Surface tiles, some mirrored; most also round the map |

The plants are one 36×36 tile each and cover little of it, without the near-black edge of objects, so they read as ground and not as something to pick up. The toadstools are small and drab so as not to pass for Fungus, and the stones small so as not to pass for Stone.

After changing a PNG, import it (`godot-mono --headless --path game --editor --import --quit`) and run `game/tests/SceneryChecks.tscn`.
