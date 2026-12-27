# Third visual pass: Goblin Town

Gritty, muted, grown-up art. The [control-room reference](../sprites/reference-study/control-room-reference.png) sets the subject and where the game is heading ([The Ages](../../../docs/design/AGES.md)), not the mood. A cute first attempt was rejected: no round heads, big eyes, flowers or bright fills. Scale and tile are those of [ADR 0007](../../../docs/adr/0007-art-at-twice-the-tile.md).

- `sources/<folder>/<name>.aseprite` is the editable master of each runtime PNG. To change a sprite, edit its source in Aseprite and export the PNG over `game/art/<folder>/<name>.png`.
- `previews/` shows the result in the game.
- `generator/` holds the Python that drew the first version. Running it again overwrites hand edits. Figures go to `generator/out/`, which is not tracked; copy them over `game/art/`.

## Figures

`sculpt.py` builds a body from rounded solids, views it from a raised three-quarter camera, lights it from the top left with a cold rim, and gives every pixel one step of one material's six-step ramp. Limbs get seams and the figure an ink outline. `goblins.py`, `brutes.py` and `heroes.py` hold the bodies; a goblin's face is then placed by hand from a pixel map, because a face that small cannot be left to a renderer. Set `OMP_NUM_THREADS=1`; a full run takes a few minutes.

- Hunched, head thrust forward, long arms, big bare feet. One ear up, one ear back.
- Eyes are one lit pixel each, deep under the brow. The nose and the teeth carry the face.
- Give every new look its own hide, its own thing on its head and its own tool, so that it differs at 18 pixels.
- A hard-edged shadow under the feet holds it to the ground.

| Look | Who |
| --- | --- |
| `grunt-1` | The digger: slate cowl, pick over the shoulder |
| `grunt-2` | Torn ear, milky eye, cleaver, a string of bones |
| `grunt-3` | Head bound in cloth, a satchel of other people's things, a hooked knife |
| `grunt-4` | The old one: iron kettle helm, beard, staff |
| `grunt-5` | Half a stolen mail shirt, one pauldron, a short sword |
| `brute-1` | Iron collar, nailed club |
| `brute-2` | Stained apron, hook |
| `brute-3` | Somebody's door for a shield, a spear, one pauldron |

Heroes come in three of each class: Knights by tabard and helm, Rogues by hood and pack, Clerics by stole and staff.

## Ground and things

- `gt_ground.py`, `gt_cliffs.py`: terrain atlases and walls.
- `rooms.py` draws the Rooms, and `wear.py` ages them: one muted ramp per Room, stains, grit.
- `stock.py` weathers the materials and the Spike.
- `scenery.py`: the dark wood, the fog, and what lies on the ground.
- `hud.py`: the HUD's pieces and icons: cloth, timber, iron, chain, parchment and the level shaft.

Ground stays darker and lower in contrast than the bodies that walk on it.
