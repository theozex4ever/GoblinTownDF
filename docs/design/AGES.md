# The Ages — from burrow to Goblin Town

**Status:** the direction is Theo's, set on 2026-12-15 and extended on 2026-12-27 with real machines, armour and goblins whose looks grow with the Ages. The details below are a first proposal to argue with, not decisions. Nothing here is built.

## What Theo asked for

- The [control-room reference](../../tools/prototypes/sprites/reference-study/control-room-reference.png) is the long-term target: **the game should become that picture.**
- Goblins start as now, digging burrows and warrens. Eventually they find **a crystal**, or something like it, and are blessed with unspeakable knowledge. From then on they can progress to actual technology.
- The change is felt as **Ages**. Goblins go from eating Grub to making food. They learn to research, then make new items and buildings, harvest **wood**, and, much later, build **boats** to cross water.
- The later Ages have **real machines**: actual technology, not goblin imitations of it. Its colours are blues and blue-greys. (2026-12-27)
- Some goblins wear **armour**. (2026-12-27)
- **The goblins themselves change.** In the first Age they look like monsters, and that is wanted. As the Ages pass, their sprites become better-looking: smarter, more intelligent, less animal and less monstrous. (2026-12-27)

Everything from here down is proposed.

## The crystal

**The Reckon-Prism** (working name) is a faceted blue-violet pillar of quartz in the Stone band. The Stone beside it glints once a goblin digs near. Uncovering it makes it a landmark that cannot be moved, only lived around.

Struck with a pick, it rings like an anvil and throws a perfect grid of light across the cave wall. No goblin has ever seen a straight line before. The finder stops for a moment, then *has opinions*.

To a goblin, unspeakable knowledge is soup, square corners and keeping a list of who owes whom a Grog. Treating everyday sense as cosmic revelation is the joke. The danger is real but small: a goblin who knows better is harder to please.

It is a lens and a tuning fork, not a spell. There is no mana, no casting and no enchantment, so magic systems stay out of scope.

Two other ideas, if the prism does not land: the **Know-Salt**, a teal seam that goblins learn from by licking, and the **Amber-Bough**, old resin whose smoke gives people ideas.

## Five Ages

Each Age obeys [success makes trouble](GDD.md#pitch-and-pillars): it answers one problem and brings a new one.

| Age | Begins when | Food and drink | Builds | Looks like | New trouble | In the picture |
| --- | --- | --- | --- | --- | --- | --- |
| **The Burrow** | The run starts | Raw Grub, Grog | Tunnels, Piles, Pits, Heaps. Dirt and Stone | Rags, rope belts, bare feet, straw | Full larders breed Litters | What lies under the cliffs |
| **The Simmer** | The prism is found and the first Notions land | **Cooked food**: hot Grub-pot, warm Grog | The Think-Bench and the Cook-Hearth. Stone and clay | Aprons, pot lids, soot, lantern light | Raw Grub is now an insult; smoke gives the warren away | The kitchens and workshops |
| **The Timber** | Goblins reckon with a branch | Root-loaf, skewers, cask ale | **Wood** is felled on the Surface. Huts, fences, forges, garden beds | Vests, goggles, caps, thatch and plank roofs | Felled trees mean less cover; workshops catch fire | The western town and the proving yards in the east |
| **The Keep** | The Boss wants walls, and shards come up from the Ore | Feasts | Cut-stone walls, gates, a castle, laboratories, **the first real machines**: generators, screens, server racks, a network tower | Blue-grey steel, armour, uniforms, screens and lamps, blue and violet glass | Rich towns draw sieges; districts hold Grudges against districts | The castle, the walled towns |
| **The Crossing** | Pitch, planks and glass come together | Hardtack, salted Grub | **Boats**, piers, bridges, powered cranes, engines. **Water** appears on the map | Waxed coats, sails, crates on quays | Heroes can land too, past every trap | The port |

## How the goblins change

Decided: they begin as monsters and end as clever, good-looking people, and the player sees it in the sprites. Proposed: how it goes, Age by Age.

| Age | Body and face | Wears | Colours |
| --- | --- | --- | --- |
| **The Burrow** | Today's sprites: hunched, long-armed, small sunken eyes, bared teeth | Rags, rope belts | Mud, moss, bone |
| **The Simmer** | Still hunched, but the head is up and the hands are busy | Aprons, pot lids, sleeves | The same, warmed by firelight |
| **The Timber** | Half straightened. The eyes are open and look at the work | Vests, goggles, caps, tool belts | Leather, plank brown, the first iron grey |
| **The Keep** | Upright, with a lean, sharp face. Scars, but groomed | Uniforms and laboratory coats; **plate armour** on the Brutes and guards | Slate and steel, blue-grey, lit by blue screens |
| **The Crossing** | At ease, sure of itself, each one a person you could pick out of a crowd | Tailored waxed coats, fitted armour, instruments | Deep blue, blue-grey, brass |

Rules for whoever draws them:

- **Better-looking never means cute.** No big heads, shiny eyes or bright fills in any Age. The change is posture, face, grooming and clothes. The grit moves from the goblin to its work.
- **Always a goblin.** The long ears, green skin and outline stay, so a goblin of the Crossing is recognised at 1× as the same creature.
- **One step per Age,** clear enough to see at a glance when an Age turns. The Role stays readable too: a Brute is always the big one.
- **The player's eye follows the colour.** Browns early, blue-greys late, so a screenshot says which Age it is.
- **Smart is not sensible.** They look intelligent, and they still file a grudge in triplicate. The comedy needs both.

The Look is presentation only: it is picked from the Age and the goblin's index, and the sim never reads it. Whether armour also protects is a rule, and is still open (see the questions below).

## How goblins learn

A tech tree is on the [Rejected](GDD.md#rejected) list because it is a second control panel beside the warren. Learning should therefore happen *in* the warren, where it can be watched and can go wrong.

1. **One Room: the Think-Bench.** Painted on Floor like a Brewery, one goblin per tile.
2. **One Job: Reckon.** When a material nobody understands yet lies on a Pile in reach of a free Think-Bench, a goblin may carry one unit over and think at it.
3. **Needs and Chaos decide how it goes.** A Craving interrupts it, as it does a Brew. A goblin high in Chaos botches it: the unit is ruined, Chaos rises, and one of its Quirks may do the rest.
4. **A Notion is the result.** Enough Notions about the same material teach the warren one thing to make. The few Notions that matter most turn the Age.

So the player steers learning by **what they dig, fell or steal**, and by keeping goblins fed enough to think. There is no graph to click.

## The smallest slice worth playing

One prism, one Age change, one new food, on the prototype map.

- A Reckon-Prism waits in the Stone on z2. Finding it opens the Think-Bench.
- Two Notions, made from Grub and Fungus, turn the Burrow into the Simmer. The goblins' clothes change, and the Cook-Hearth opens.
- A Cook-Hearth turns one Grub and one Fungus into one hot Grub-pot: worth more than raw Grub, and it calms Chaos. From now on, eating raw Grub raises Chaos a little.

**Its fun question:** did finding the crystal and moving from raw Grub to hot stew change how the warren felt, and make me want to dig for the next thing?

**Suggested place:** straight after P6 and the go/no-go. P6 gives the discovery a Legend to be written in, and the order of A1–A5 can then be shaped around the Ages. Numbers are left to shaping.

## What this changes in the GDD

| The GDD said | Now |
| --- | --- |
| Six resources, no chain longer than two steps | Holds for the Burrow. Later Ages add a few: cooked food, Wood, prism shards. Two steps stays the limit until a fun check says otherwise |
| Steal, don't produce | Holds early. The share that is made grows with each Age |
| Wood is not a separate resource | It becomes one in the Timber. Until then trees are Scenery |
| No water tiles | Still water tiles arrive with the Crossing. Fluid simulation stays rejected |
| The warren is the dungeon | It stays the root of the town. Later Ages also build upwards, on the Surface |
| Tech trees rejected | Still rejected as a screen or a second control system. Learning is a Job |

Two lines are **not** changed. "There is no unlock tree" is about carrying unlocks from one run to the next, and still holds. Magic systems, quality tiers, nobles' mandates and trade caravans stay out of scope.

## Tone

Lines to aim at, in the goblin voice:

- Snaggle Wartnose struck a humming blue crystal. Now he insists the ceiling is crooked. He dug it.
- The warren enters the Simmer. Pog boiled three grubs and wept openly. Cold worms are beneath him.
- Brenda felled an oak and built six porches. Nobody has a house.
- Nubbin boiled fungus in a wooden bucket. The soup went down the stairs. So did the bucket.
- Kevin nailed twelve planks into a boat. It floated until he got in.

> **The Culinary Awakening.** In Year 1 the scholar Pog unlocked the mysteries of the Prism and ended the savagery of the raw worm.¹
>
> ¹ He dropped a grub in hot Grog by mistake and lied about it.

## Open questions for Theo

1. ~~**How modern does it get?**~~ **Real machines** (2026-12-27): the screens, server racks and network tower in the picture are what they look like, in blues and blue-greys. Goblins still run them the goblin way.
2. **Up or down?** Do later Ages build outward on the Surface, as in the picture, or also in great lit caverns?
3. **How much making?** A few new materials per Age, or real chains of planks, crops and smithing?
4. **Choice or drift?** Is steering by materials enough, or do you want to pick between two Notions now and then? Theo spoke of an "ages tree or research tree" on 2026-12-27. A tree to click is on the [Rejected](GDD.md#rejected) list, so it stays out until he says he wants the screen itself.
5. **Where does it end?** Is the port the last thing before the Deep Thing, or its own way to win?
6. **When?** After P6, as suggested, or sooner?
7. **Does armour protect?** Is it only how later Brutes and guards look, or does it take the edge off a Hit?
8. **Does everyone change at once?** When an Age turns, does the whole warren change its look, or do the newly born lead and the old monsters stay as they were?

*First draft of the proposal by Gemini 4 Hydrogen, edited against the GDD.*
