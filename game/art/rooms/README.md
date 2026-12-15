# Starting Room fixtures

Five static, transparent 36×36 PNGs, redrawn in the second visual pass ([ADR 0007](../../../docs/adr/0007-art-at-twice-the-tile.md)). Early society uses rough timber, iron nails, clay, soil and straw, seen from above. Each leaves a margin so the Room's tint shows round it. Open fixtures leave goblins visible and suit dug rooms as well as the Surface.

| File | Room | Fixture |
| --- | --- | --- |
| `pile.png` | Pile | Four planks nailed across two runners |
| `grub-pit.png` | Grub Pit | Empty clay-rimmed compost bed |
| `fungus-farm.png` | Fungus Farm | Empty furrowed soil bed framed in logs |
| `brewery.png` | Brewery | Iron-hooped vat of teal grog with a tap |
| `sleeping-heap.png` | Sleeping Heap | Straw heap under a ragged red blanket |

`RoomSprites` caches the shared textures and a grey waiting Brewery variant. `WarrenView` draws one fixture per painted tile over the Room tint, below goblins, loose resources and storage counts. The Room palette uses matching icons. The map draws them in the 18-pixel tile at half size, and zoom enlarges them. Fixtures are cosmetic: walking, production, construction requirements and Room painting remain unchanged. Grub Pit and Fungus Farm fixtures contain no crops. Only actual spawned Grub or Fungus resources appear on the growing beds; hauling or consumption removes those yield sprites.

The Aseprite sources and the generator are in [`tools/prototypes/art-36/`](../../../tools/prototypes/art-36/README.md). The first pass's PixelLab manifest, rejected and superseded designs stay in `tools/prototypes/rooms/`.
