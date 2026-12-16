# Third visual pass: Goblin Town

The art that follows the [control-room reference](../sprites/reference-study/control-room-reference.png), which is where the game is heading ([The Ages](../../../docs/design/AGES.md)). Scale and tile are those of [ADR 0007](../../../docs/adr/0007-art-at-twice-the-tile.md).

- `sources/<folder>/<name>.aseprite` is the editable master of each runtime PNG. To change a sprite, edit its source in Aseprite and export the PNG over `game/art/<folder>/<name>.png`.
- `generator/` holds the Python that drew the first version. Running it again overwrites hand edits. Output goes to `generator/out/`, which is not tracked.

## Characters

`stamp.py` stamps hand-placed character maps on a canvas and puts one warm outline round each layer. `goblins.py`, `brutes.py` and `heroes.py` hold the maps. All share one build:

- The head is half the height and wider than the body. Ears go out sideways on goblins; Heroes have none.
- Eyes are three pixels by four, dark, set wide, with one glint at the top left. They are what makes a goblin likeable, so leave them alone.
- The mouth, the teeth and the brows carry the character. Never frown with the eyes.
- A hat says who it is at 18 pixels. Give every new look its own hat shape and skin ramp.

| Look | Who |
| --- | --- |
| `grunt-1` | The digger: leather cap, candle stub, one-toothed grin |
| `grunt-2` | The cheeky one: red headscarf, raised brow, smirk |
| `grunt-3` | The shy one: wears a whole mushroom, freckles |
| `grunt-4` | The curious one: scavenged goggles, blue scarf |
| `grunt-5` | The old-timer: cooking pot, bushy brows, underbite |
| `brute-1` | Horned helm, bone necklace, club |
| `brute-2` | Red tuft, patched apron, frying pan |
| `brute-3` | Straw hat, neckerchief, and the door he was told to mind |

## Palette

Sampled from the reference, dark to light. Outlines are `#1a110e`, never pure black.

- Grass `#1f3819 #31441f #3f5a23 #4d7228 #5f7f2c #7c9638 #9db04a`
- Path `#56351f #7a4a2a #93683c #b6844e #c99159 #dca161 #ebb878`
- Rock `#141318 #26242a #37343a #4e474b #6a656e #897f7d #aea59d`
- Cut stone `#1d1d18 #36342a #4c473d #5f5854 #786e6f #97857e #b8aea4`
- Timber `#231b19 #4c2b1c #673b24 #814c2d #975e33 #ae6f3b #cd8d51 #dea367`
- Conifer `#0b1810 #103320 #1a4d35 #256546 #3f794e #6a9a5a`
- Autumn `#2f292e #553320 #874d24 #ab682e #c67f39 #e2a24e`
- Lantern `#7a4019 #cd6a1b #ee8b1c #fbc22e #fdfacf`
- HUD navy `#0c141f #101822 #1d3046 #242d3a #3a4657 #4f7fb0`
