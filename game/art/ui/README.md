# HUD art

The pieces that hang over the map, as in [the approved mock](../../../docs/design/mocks/119-hud-mock.png): the banner's cloth, the timber of the
store tags, the sign, the Inspector's board and the Tool belt, the iron of the time plate and the slots, the parchment note, and the cut-away
shaft. They are drawn at half size and saved doubled, so one art pixel is two screen pixels, as on the map at 4×. The `icon-*` files are saved as drawn,
at most 18 pixels wide, and shown at one or two times that.

`game/scripts/UiTheme.cs` turns the pieces into nine-patch styleboxes and type variations; a new panel takes a variation and needs no art of its
own. The lettering is in `game/art/fonts/`: Jersey 15 and Jersey 20 for words, Jacquard 24 for names, all under the SIL Open Font License, whose
text sits beside them and has to ship with the game.

Regenerate with `python3 tools/prototypes/goblin-town/generator/hud.py`. Editable Aseprite copies are in
`tools/prototypes/goblin-town/sources/ui/`:

```sh
for f in game/art/ui/*.png; do aseprite -b "$f" --save-as "tools/prototypes/goblin-town/sources/ui/$(basename "${f%.png}").aseprite"; done
```
