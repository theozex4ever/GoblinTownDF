# HUD art

Nine-patch frames and icons for the HUD, drawn at one art pixel per screen pixel. `game/scripts/UiTheme.cs` turns the frames into
styleboxes and type variations; a new panel takes a variation and needs no art of its own.

Regenerate with `python3 tools/prototypes/goblin-town/generator/hud.py`. Editable Aseprite copies are in
`tools/prototypes/goblin-town/sources/ui/`:

```sh
for f in game/art/ui/*.png; do aseprite -b "$f" --save-as "tools/prototypes/goblin-town/sources/ui/$(basename "${f%.png}").aseprite"; done
```
