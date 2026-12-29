# A Thousand Goblins Deep — Game Design Doc

Oct 19, 2026 · @Theo

## Pitch and pillars

A top-down, z-level colony sim where you run a goblin warren: dig down, steal what you need, and survive the heroes who come to clean you out. It keeps Dwarf Fortress's emergent stories but cuts the economy to six resources.

**Working title:** A Thousand Goblins Deep.

**Core loop:** dig → haul loot to piles → feed and grog the goblins → defend against invaders → the game writes down what happened → dig deeper.

**Pillars**

1. **Simple economy, deep goblins.** Cut resource depth, keep simulation depth on personalities, grudges, and injuries. Stories come from goblins, not supply chains.
2. **Horde, not heroes.** Goblins breed fast and die often. Standouts emerge from what they survive, not from the player picking favourites.
3. **Steal, don't produce.** Raiding and scavenging are the main inputs. Crafting is never more than two steps.
4. **Chaos is the stress system.** Bored, hungry goblins cause trouble. The Boss keeps order through fear, food, and loot splits.
5. **Losing is funny.** Failure is entertaining and has real consequences, and it always ends up in the legends.

**Not in scope:** item quality tiers, detailed body-part combat, nobles and mandates, world-gen history, trade caravans, magic systems. The list stays closed through 1.0, not only until P6 passes.

**Where it is going: [the Ages](AGES.md).** Theo set the long-term direction on 2026-12-15: the warren grows into the town in the control-room reference. Goblins dig until they find a crystal that gives them unspeakable knowledge; from then on they learn, Age by Age, to cook, to fell wood, to build above ground and, much later, to cross water by boat. The later Ages run on real machines, in blues and blue-greys, and the goblins change with them: monsters in the Burrow, then Age by Age more upright, smarter-looking and better-looking, some of them in armour (Theo, 2026-12-27). This document describes the first Age, the Burrow, and its lines on resources, wood, water and technology hold for that Age. The proposal is in [AGES.md](AGES.md) and the decision in [ADR 0008](../adr/0008-the-warren-grows-into-a-town.md). Nothing of it is built or ticketed yet.

**Design rule: success makes trouble.** Every fix the player makes sets up the next problem. A full larder breeds Litters, a growing warren drains the Boss's Authority, refilling it takes Shinies from Raids, and Raids raise Anger, which brings heroes. No pressure in the game can be solved for good. This rule answers the P4 playtest, where a provisioned warren went quiet (see [The road to 1.0](#the-road-to-10)).

**A run** is one warren, from embark to its end. It is endless, with two ways to end:

- **The Fall.** Fewer than three goblins remain. The Chronicle is printed as a lament.
- **The Deep.** The warren digs into the Deep and survives the Deep Thing. The Chronicle is printed as a triumph, footnoted with every foolish death on the way.

Either ending leaves a Chronicle, and past Chronicles are listed in a hall of former warrens. There is no unlock tree.

## Tone: Pratchett comedy

Goblins are earnest, not stupid, and they look it more with every [Age](AGES.md#how-the-goblins-change). The comedy comes from them taking absurd things very seriously, the way Discworld treats its characters with affection.

- **Tradition for everything.** A nine-step ritual to bless a cooking pot. A formal process for filing a grudge, with a grudge-keeper who takes it seriously.
- **Names do work.** Snaggle Wartnose, Third-Best Ugg, Mother Grubb, Kevin.
- **Deadpan event text.** "Nubbin has invented the wheel. It is square. Nubbin is very proud."
- **History with footnotes.** Legends read like a pompous historian wrote them, with asides that undercut the claims.
- **Never mean-spirited.** Goblins are the underdogs. Humans, elves, and dwarves are the snobs, and the joke is usually on them.

Tone rule of thumb: every failure should produce a line of text you would want to screenshot.

## World and z-levels

One generated embark map, 64×64 tiles and 10 z-levels, viewed top-down one layer at a time. The level below shows faded through open floor, so depth stays readable. The map was cut from 96×96×16 so goblins stay close enough to run into each other, which is where stories come from, and so breadth-first paths stay cheap.

| Band | Levels | Main materials | Hazard (one per Band) | Role in play |
| --- | --- | --- | --- | --- |
| Surface | 0 | Scrap, raid targets | Heroes | Where enemies arrive and loot comes from |
| Dirt | 1–2 | Dirt, roots, worms | Cave-ins | Fast, cheap first tunnels |
| Stone | 3–5 | Stone, fungus caverns | Flooding from aquifers | The main warren |
| Ore | 6–7 | Scrap ore, Shinies | Gas pockets | Rich but risky expansion |
| The Deep | 8–9 | The best Shinies | The Deep Thing | The finale |

**Depth is the risk dial.** The best Shinies lie deeper, behind each Band's hazard, so the player chooses when to take more risk. A flood fills tiles until they drain; it is a tile state, not a fluid simulation.

**Key tiles:** solid (undug, made of a material), floor, open air, stairs, door, trap. There are no ramps or water tiles (still water comes with [a later Age](AGES.md)). "Wall" means only a wall goblins build.

**Digging** is the main verb. The player designates an area and Grunts dig it out tile by tile. Every dug tile drops its material as a hauling job.

**Rooms** are zones painted on dug floor: Sleeping Heap, Grub Pit, Fungus Farm, Brewery, Pile, Workbench, Boss Throne. A room works once it has its one required item, a rule waived until crafting and building exist. Trophies on display do the job a Shrine would have done, so there is no Shrine.

## Economy: six resources

Six resources, no quality tiers, and no chain longer than two steps. Items are counted per pile, not tracked one by one.

| Resource | Where it comes from | What it's for | If you run out |
| --- | --- | --- | --- |
| Grub | Grub Pits, rat traps, raids | Food | Hunger, then fights over scraps |
| Grog | Brewed from Fungus Farm fungus (1 step) | Morale | Goblins get bored and cause chaos |
| Scrap | Ore, raids, dead heroes | Weapons, tools, traps (1 step) | Unarmed brutes, no new traps |
| Stone | Digging | Building furniture, walls and doors | Can't build |
| Shinies | Ore band, raids | Refilling the Boss's Authority, bribes | Authority keeps draining |
| Trophies | Downed heroes, hauled to a Pile | Calm nearby Chaos, prop up Authority, bragging | Fewer morale boosts |

Wood is not a separate resource in the Burrow: building needs one material, and Stone is it. It becomes one in [a later Age](AGES.md). Holding Shinies raises Anger, so hoarding them is neither safe nor pointless: they are bait for heroes and the only steady way to keep the Boss in charge.

**Piles, not stockpiles.** Goblins dump things on the nearest pile. Tidiness is not a sorting minigame. Rats and disease from messy piles are on [the shelf](#the-shelf): Litters already supply the pressure they were meant to add.

**Crafting** happens at one Workbench: Scrap goes in, a weapon, tool, or trap comes out. The Brewery turns Fungus into Grog. That is the whole production system.

## Goblins: roles and chaos

A warren starts with 7 goblins and grows to roughly 30–80. Each goblin has a role, three needs, two quirks, and a grudge list. The full decision-making brain gets its own design pass later.

| Role | Does | Comedy hook |
| --- | --- | --- |
| Grunt | Digs and hauls | Takes enormous pride in a perfectly square hole |
| Brute | Fights, guards | Solves every problem by hitting it |
| Sneak | Scouts, steals, raids | Steals from the warren when bored |
| Tinkerer | Crafts weapons and traps | Traps occasionally catch their maker |
| Boss | Gives orders, holds the warren together | Has a throne and a lot of opinions |

The Shaman is on [the shelf](#the-shelf): rituals drift toward magic, which is out of scope, and healing is not needed while wounds are traits.

**Needs:** Grub, Grog, Sleep. Each is a 0–100 meter that drains over time. There is no fourth Need: Authority decay does the job a "Loot-lust" Need would have done.

**Chaos meter.** Unmet needs and grudges raise a goblin's chaos. At high chaos they act out: shirk work, pick fights, steal, or set something on fire.

- **A Quirk picks the act.** One of a goblin's two Quirks sets how it acts out: a Sulker shirks, a Brawler fights, Sticky-fingers steals, a Firebug sets fires. You can tell who is about to snap from across the map, and acting out drains the Chaos. A fire burns what is on one tile; it does not spread.
- **Chaos is catching.** A goblin that sees a fight, a theft or a death gains Chaos, and more if the culprit is on its grudge list. One bad day can cascade.
- **Grudges have names.** A goblin keeps one to three Grudges, earned by being hit, being robbed or having a Haul eaten. A Grudge picks who it fights or robs.

**The Boss.** Authority drains all the time, about 1 point per 300 ticks. Shiny hand-outs, feasts and won fights refill it; it falls faster with hunger and lost raids. Below 40, every goblin's Chaos rises 1.5× as fast. Below 20, the strongest Brute challenges the Boss, and the winner takes over with their own quirks. A dead Boss is succeeded the same way: losing a Boss is a story, not the end of the run.

**Litters and death.** When stored Grub is at least 1.5× the population, a Litter of 2–3 goblins is born every 2,000 ticks, up to a soft cap. More goblins than Sleeping Heap tiles slows Sleep. Solving food creates the next shortage by itself. Deaths are common and every one gets a line in the legends.

**Wounds and titles.** A goblin that survives something bad can keep a Wound, such as One-Eyed or Dented, which changes one number and gives a nickname. Wounds are traits, not body-part combat. A goblin's first Legend gives it a Title, such as "Ugg the Stairholder", shown in hover.

**Identity.** A goblin's index is its identity for the whole run and is never reused; the dead keep their index ([ADR 0005](../adr/0005-goblin-indices-are-never-reused.md)).

The numbers in this section are starting guesses for playtests to tune.

## Threats and invasions

The warren is the dungeon. Hero parties come down from the surface to clear you out, so your tunnel layout and traps are the defence game.

| Threat | Arrives | Behaviour | Counter |
| --- | --- | --- | --- |
| Hero party (3–5) | Surface entrance, as Anger rises | Each hero goes for one thing (below) | Traps, chokepoints, Brutes |
| Angry villagers | After a raid | Large, weak mob | Doors, numbers |
| The Deep Thing | When you dig into the Deep | One huge monster; surviving it ends the run in triumph | Seal it off, or feed it |
| Internal chaos | Any time | Fights, fires, thefts | Grub, grog, a strong Boss |

The dwarf expedition is on [the shelf](#the-shelf): an enemy that digs is the most expensive AI in the design, and heroes, villagers and the Deep Thing already cover the threat curve.

**Heroes.** Each class wants one thing, so the player can read what a hero is after and bait it.

| Hero | Goes for | Teaches |
| --- | --- | --- |
| Knight | The Boss, ignoring loot | Protect the Boss |
| Rogue | The richest Pile, then the exit with the loot | Piles are bait you place on purpose |
| Cleric | Heals allies and props up their Nerve | Kill the healer first |
| Bard | Flees home once it has seen the Boss or a Trophy; escaping raises Anger sharply | Hunt the witness |

Heroes have a name and a pompous epithet ("Sir Aldous the Mostly Brave"), written with `goblin-voice`. Classes have no gear or stat tiers: a class is its one behaviour.

**Nerve.** Every hero has Nerve as well as health. Being outnumbered, traps going off and fallen allies drain it. A hero whose Nerve breaks flees, and Anger rises. A horde can win without killing anyone. A hero who is downed but not killed can be hauled to a Pile, where it becomes a Trophy. Heroes are never converted.

**Traps.** There are four, and none of them takes sides: goblins set them off too. A Tinkerer makes them at the Workbench from Scrap, and re-arming one is an ordinary Job.

| Trap | Does |
| --- | --- |
| Spike | Hurts whatever steps on its tile |
| Trapdoor | Drops whoever stands on it one z-level, into a dug pit |
| Rockfall | Collapses a marked tunnel tile, blocking the path |
| Grog Bomb | A barrel of your own Grog that bursts into fire |

**Raids (abstracted).** The player sends a raid party of Sneaks off-map to a target. After a timer, the survivors return with loot (Shinies, Scrap, Grub) and a short story. Raids are not played as maps.

**Anger.** Anger comes from raids sent and from Shinies held in the warren, and it decides how big the next invasion is. Each threshold is announced before the threat arrives ("A bard in Lower Muckby is composing an unflattering ballad."), so the player can trace every threat back to something they did. That is the core tension: you need loot, and loot brings heroes. There are no fixed-clock waves.

**The Director.** One set of pacing rules decides when an invasion the Anger has earned actually arrives: a grace period at the start of a run, a minimum rest after every fight, and no big threat while the warren's mean Chaos is already high. There is one Director, not a menu of storytellers.

## Legends

The game keeps a running chronicle of notable events, written in a pompous historian's voice with footnotes. It is the main payoff for playing.

**What gets recorded:** deaths, Boss changes, invasions survived or lost, raids, first discoveries (a new band, the Deep), and big chaos events like fires.

**How it's built:** each event fills a text template with names, places, and a cause. Two to four template variants per event type keep it from repeating too quickly, and the same variant never comes up twice in a row.

- **Sifting.** The sim records notable events as plain data. A salience score picks the few worth a Legend: a Boss change or an invasion counts for more than a theft. An event scores higher when it involves a goblin with a Title, when it is the first of its kind, or when it is ironic, such as a Firebug dying in a fire. It scores lower when the same type has already been written up that day. Events below the bar stay in the plain event log.
- **Footnotes carry the facts.** A template's main line is the historian's grand claim; its footnote, drawn from a small pool, gives what the sim actually recorded.
- **Repeats become the joke.** When the same event keeps happening, the entries collapse into one counted line: "Seven goblins died of thirst this season. The historian has stopped writing them down individually."
- **The Chronicle.** When a run ends, the Legends are written out as one Chronicle, with a short opening from the historian, the run's best entries in order, and an obituary list with titles.
- **In the world, icons; in hover, text.** Goblins show incidents as icons over their heads, and the words live in the hover summary, the Legends panel and the Chronicle. A newly earned Legend gets its own brief icon so the eye finds the story.

**Example entry:**

> **The Siege of the Grub Pit.** In the autumn of Year 2, four heroes of Lesser Pumpton came for the shinies. Third-Best Ugg held the stairs alone.¹ The heroes were eventually defeated by a trap Nubbin had forgotten about.
>
> ¹ Ugg was asleep on the stairs. It still counts.

**Persistence.** Goblins remember grudges and great deeds. A goblin with a legend entry gets a title, such as "Ugg the Stairholder", which other goblins react to.

## Prototype slice and fun tests

The first prototype answers one question: is it fun to dig a warren and watch goblins mess it up? Grey boxes, with approved visual work: Theo requested the starting Grunt's static sprite, close zoom, a first terrain pass, resource sprites and room fixtures. Build it in this order and play after each step.

**Build order**

- [x] **P1 — Map and digging.** 32×32×3 grid, view one level at a time, designate digging, one goblin digs it out.

  **P1 decisions**

  - **Map:** z0 is walkable Floor (Surface) made of dirt, so digging it yields dirt. z1 and z2 are Solid dirt. The map is flat and identical for every seed; the seed still goes through `SimRandom`. One Grunt starts on z0. There is no starting chamber and no fixed entrance.
  - **Designations:** Dig (Solid → Floor) and Dig stairs (Solid or Floor → Stairs). Two Stairs tiles directly above each other link their levels. Going down two levels means designating stairs on each level. Stairs on z2 lead nowhere further down.
  - **Digging:** the goblin digs from a walkable orthogonal neighbour, or from Stairs directly above or below when digging stairs. Each tile takes a fixed 20 ticks, set per material. Walking takes 3 ticks per tile, orthogonal steps only.
  - **Dug material:** a tile-dug Event carries the material, and nothing else happens. P2 turns that Event into hauling.
  - **Jobs:** the goblin takes the nearest reachable designation by path length, ties broken by lowest tile index. Unreachable designations stay designated, show greyed out, and are checked again whenever a tile is dug. When idle, the goblin wanders: after a pause of 3–6 seconds it walks to a random walkable tile within 4 tiles on its own level, then pauses again. Both the pause and the tile come from `SimRandom`, and a newly reachable designation interrupts the walk.
  - **Controls:** pause, plus 1×, 2× and 4× speed. Keys move the view up and down a z-level, and the whole map fits on screen. Two keys pick the Dig or Dig stairs tool. Click-drag designates a rectangle on the viewed level, and a single click designates one tile. Right-drag cancels; cancelling a tile mid-dig throws away the progress.
  - **View:** current level only, with a depth indicator. Goblins one level above or below show as faint markers. Stairs are marked on both levels they link. Designated tiles are outlined, and tiles being dug show a progress fill.
  - **Text:** no goblin names or status lines. The only text is a key-hint line, written with `goblin-voice`.
  - **Saves:** no save or load in the game. Sim tests replay a seed plus a command log and assert identical state, and round-trip the state through JSON.
  - **Judged on:** fun tests 1 and 4. The other three are answered and logged as a baseline. A no on test 4 pauses new features.

- [x] **P2 — Hauling and piles.** Dug material drops; goblins carry it to a pile. 5 goblins.

  **P2 decisions**

  **Pile capacity implementation status:** implemented. The rules below are what the build does.

  - **Map:** as P1, but z2 is Solid stone. This bends the band table (Stone is z4–9) because the prototype has only three levels. Stone digs in 40 ticks, dirt in 20.
  - **Goblins:** five Grunts start in a fixed cluster on z0 around the map centre. No other Roles yet.
  - **Loose items:** a dug tile, Stairs included, drops one unit of its material on that tile. Dirt is hauled like any other material; whether it is worth anything is decided later. Loose items do not block walking and are not subject to the Pile capacity limit.
  - **Piles:** every tile keeps a count per material. A Pile is a flag painted on Floor tiles with a third Tool. Units on a Pile tile are stored; units anywhere else are loose. Each Pile tile holds up to 30 units of each material, with no combined limit: 30 dirt and 30 stone can share a tile, but a 31st unit of either must go elsewhere. Goblins use the nearest reachable painted Pile tile with room for the material being hauled; they do not expand Piles onto unpainted tiles. The player paints more Piles to expand storage. The Pile is the first Room and needs no item to work.
  - **Painting and removing Piles:** painting over loose items stores them only if every material on that tile has at most 30 units. A tile with more than 30 of any material is skipped entirely, leaving all its items loose; the other eligible tiles in the rectangle are still painted. For example, 30 dirt and 30 stone can be painted, but a tile with 45 dirt and 5 stone is skipped. Painting neither moves nor deletes excess units. Right-drag with the Pile Tool removes Pile tiles, and their stock becomes loose. Dig stairs on a Pile tile clears the Pile once dug.
  - **Hauling:** every loose unit is a Haul Job. Goblins pick from one job list, digs and hauls together: the nearest reachable Job by path length (to the dig tile or the loose item) wins, ties broken by lowest tile index. A goblin carries one unit and drops it on the nearest reachable Pile tile with room for that material, destination ties broken by lowest tile index. Picking up and dropping off take 5 ticks each; carrying does not slow walking. A blocked material does not prevent hauling another material from the same source tile: if dirt storage is full but stone storage has room, stone can be hauled while dirt waits.
  - **Competing deliveries:** there are no advance reservations of Pile capacity. Capacity is checked again when a drop completes. If two goblins approach a tile holding 29 dirt, the first to finish dropping takes the last slot; the other retains its unit and searches again for available storage. Simultaneous completions follow the existing goblin index order. No delivery can exceed 30 units of its material on a Pile tile.
  - **Waiting hauls:** with no reachable Pile that has room for a loose unit's material, that unit stays put and its Haul waits, greyed out. A goblin already carrying a unit searches for another suitable Pile if its destination fills or is removed. If none is available, it waits holding the unit and takes no other Job until it can deliver; it does not drop the unit on the ground or overfill a Pile. Waiting work and carriers are reconsidered when storage availability or reachability changes, including when a Pile is painted or removed, a delivery fills a material's last slot, or a tile is dug.
  - **View:** a loose item uses its material sprite, greyed while its Haul waits (see the approved resource pass below). Pile tiles get a tinted fill and a count per material, drawn in that material's colour. At 30, that material's count is visibly highlighted; other material counts retain their normal appearance. Fullness is per material, so 30 dirt does not imply that the tile cannot accept stone. A carrying goblin shows its material on its marker, including while waiting for storage.
  - **Text:** no totals panel. The Pile Tool joins the key-hint line, written with `goblin-voice`. *Reversed after P3: see P3 decisions → HUD.*
  - **Saves:** as P1. Simulation saves containing a Pile tile with more than 30 units of any material are rejected, with no migration or grandfathered overflow. Loose item counts above 30 remain valid. There is still no player-facing save or load.
  - **Judged on:** fun tests 1 and 2. The other three are answered and logged as a baseline.

- [x] **P3 — Needs.** Grub, Grog and Sleep meters. Grub Pit, Fungus Farm, Brewery and Sleeping Heap rooms. Goblins eat, drink, sleep.

  **P3 decisions**

  - **Map and goblins:** as P2, but seven Grunts start in the cluster on z0, with 14 Grub and 7 Grog loose on one tile beside them. There is no starting Fungus.
  - **Materials:** Grub, Fungus and Grog are Materials. They drop loose, are hauled like dirt and stone, and obey the Pile limit of 30 units per material.
  - **Needs:** each goblin has Grub, Grog and Sleep meters, each starting at a random 70–100 from `SimRandom`. A goblin craves a Need when its meter falls below 30.
  - **Cravings interrupt:** a goblin craving a Need it can satisfy abandons its Job at once. Dig progress stays on the tile; Tend and Brew progress is lost. Anything it carries drops. This is the one exception to the P2 Waiting hauls rule against dropping a unit. A goblin on a Pile tile with room stores the unit there; on a Pile tile with no room for that material, the unit lands on the nearest walkable tile that can legally take it, ties broken by lowest tile index. Elsewhere the unit lands loose on the goblin's own tile.
  - **Which craving wins:** the lowest meter, ties broken Grub, then Grog, then Sleep. A goblin finishes satisfying one Need before it considers the next. With no reachable supply, a craving does not interrupt: the goblin keeps working and looks again when supply or reachability changes.
  - **Eating and drinking:** a craving goblin walks to the nearest reachable unit of Grub or Grog, on a Pile or loose, and consumes it there with no carrying. It may take a unit another goblin is about to haul; that hauler looks for other work. Nothing reserves a unit: when two goblins head for the last one, the first to finish consumes it and the other searches again.
  - **Sleeping:** at most one sleeping goblin occupies a tile (#58; this supersedes the shared Heap tiles of the first P3 build). Awake goblins may share a tile and walk through sleepers; no general movement collision exists. A craving goblin walks to the nearest reachable Sleeping Heap tile with no sleeper and sleeps there until the meter is full. With none, it sleeps on its current tile if no one sleeps there, otherwise it walks to the nearest reachable walkable tile with no sleeper (the same tile kinds a goblin could always sleep on), at half the recovery rate. Distance is path length, ties to the lowest tile index. Nothing is reserved: the first goblin to lie down has the tile, competing arrivals recheck before lying down and choose again, and a sleeper is never displaced. Other Needs keep draining and do not wake a sleeper, while the Sleep meter itself does not drain during sleep. The recovery rate follows the tile under the sleeper at each tick, so a Heap removed under it, or painted under it, changes the rate and nothing else. With no reachable tile free of sleepers, the goblin stops work and is AwaitingBed: it checks for space every tick, restores no Sleep, and its Sleep meter and other Needs keep draining like any awake goblin's. A lower Grub or Grog Craving still takes priority over a waiting goblin under the usual rule (lowest meter first); the goblin comes back to bed afterwards. A Craving for Sleep is otherwise never passed over. **Shared sleeping tiles (temporary compatibility exception):** an otherwise compatible save may hold several goblins asleep on one tile, as before #58. Those sleepers keep sleeping where they are; the one-sleeper rule applies only to goblins that lie down from then on, and none joins an occupied tile. The exception can go once no such saves remain.
  - **A Need at 0:** Grub at 0 means Starving: the goblin walks and works at half speed (eating and drinking are not slowed). Grog at 0 has no effect on speed or work; from P4 it raises Chaos like any unmet Need. Sleep at 0 means Collapse: the goblin drops what it carries, by the rule above, and sleeps until full, even if it was eating, walking to a meal or to a Heap, and nothing wakes it. Collapse takes priority over seeking a Heap and over every other Need. It sleeps on its current tile if no sleeper occupies it; otherwise it walks to the nearest reachable walkable tile with no sleeper (ties to the lowest tile index, rechecking before it lies down) and sleeps there. With no such tile it is AwaitingBed, checking every tick, and never displaces a sleeper; no Sleep is restored until it is actually asleep. If it cannot legally put down a unit it carries (every tile it can reach is a Pile full of that material), it keeps the unit and collapses on the first tick a place opens. Nothing dies in P3.
  - **Waiting carriers:** a goblin holding a unit with no Pile to take it drains Grog at double rate: 2 points per 35 ticks while it waits, 1 per 35 otherwise. Its craving eventually makes it drop the unit and go for a drink. With no Grog reachable it stays put, until Chaos takes over in P4. *Superseded in P4: the doubled drain is replaced by a Chaos contribution, below.*
  - **Rooms:** the Grub Pit, Fungus Farm, Brewery and Sleeping Heap each get a Tool and follow the Pile's painting rules: Floor tiles only, right-drag removes, Dig stairs clears. A tile holds one Room, so painting over a different Room skips that tile. All four work as soon as they are painted. The required-item rule returns once crafting and building exist.
  - **Farming:** a Tend Job appears on a Grub Pit or Fungus Farm tile that is untended and holds no unhauled unit of its crop. One Tend on a Grub Pit tile yields 3 Grub, spawned one at a time. One Tend on a Fungus Farm tile yields 1 Fungus after a growth timer. Fungus Farms work only on z1 or deeper. The first Grub of a Tend spawns 400 ticks after the Tend ends. Removing a farm tile discards anything it has not yet spawned. Tend Jobs join the one job list, nearest first, with no priorities.
  - **Brewing:** a Brew Job takes one reachable Fungus, on a Pile or loose, to a free Brewery tile, one brewer per tile, and works it into 1 Grog. The Grog drops loose on that tile and is hauled to the nearest Pile, as is anything a craft station makes. A Brew Job waits, greyed out, while Grog has no Pile with room. An interrupted brewer drops its Fungus.
    - *Clarified in implementation (#36):* the Brew Job sits at the Fungus and joins the one job list nearest first by path to it, ties to the lowest tile index, a Haul beating a Brew on the same tile. It is offered only while a free Brewery tile and a Pile with room for Grog are both in reach of that Fungus, and "waiting" is the Brewery tile drawn grey. A Fungus unit is claimed once, by a brewer or a hauler, and a brewer takes it off the tile when the pick-up ends (5 ticks, as for a Haul), claiming the nearest free Brewery tile then. Grog room is checked before the Fungus is taken and again on every working tick, and is never reserved: a brewer at work while no Pile in reach has room for Grog stops, holding its Fungus and keeping its progress, and carries on from that progress when room appears (a Pile painted, Grog drunk or hauled off, the way opened); no Grog is made while it waits. A brewer's claim on a loose Fungus is a claim on that unit only, so it costs a hauler nothing on any other unit of the tile, and a hauler never takes Fungus a brewer has claimed. A brewer whose Brewery is cleared or repainted carries its Fungus to a Pile, the progress lost; a Craving or Collapse drops it by the usual rule.
  - **Numbers:** kept together in one place in the sim, to be tuned after play.

    | Value | Number |
    | --- | --- |
    | Grub drain | 1 point per 25 ticks |
    | Grog drain | 1 point per 35 ticks |
    | Sleep drain | 1 point per 45 ticks |
    | Eating or drinking | 10 ticks, +50 to the meter |
    | Sleep recovery | 1 point per 5 ticks on a Heap, 1 per 10 on the floor |
    | Tend | 20 ticks |
    | Grub spawn | 1 per 400 ticks |
    | Fungus growth | 600 ticks |
    | Brew | 20 ticks |

  - **View:** each Room has a tile tint beneath its fixture and each Material a shared loose/carried resource sprite (see the approved visual pass below). A sleeping goblin shows a small "zzz", a craving goblin a pip coloured by its Need (the lower meter's, Grub on a tie, when it craves both), and a Starving goblin a tint. A Pile tile shows two counts, full materials first, then the largest. One hover line shows the meters of the goblin under the cursor, or every count on the Pile tile under it. *The hover line became the Inspector after P3: see HUD.*
  - **Text:** no event log until P6. New Tools join the key-hint line. All new text is written with `goblin-voice`.
  - **Saves:** as P2. New state goes in the JSON, and old saves are not migrated.
  - **Judged on:** fun test 2. The other four are answered and logged as a baseline. If test 2 is still a no, apply Tune before starting P4 (see `docs/playtests/2026-10-31-P2.md`).
  - **HUD (added after the P3 fun check, #46):** the key-hint line becomes a Tool palette: one button per Tool, showing its key, with its joke as the tooltip and a short hint for the picked Tool. A top bar holds Pause, Speed and level buttons and a tick clock. Every key still works, and keys and buttons stay in step. The hover line becomes the Inspector. A Warren summary shows, per material, units stored on Piles and units loose, and counts goblins by state. This reverses P2's "no totals panel": that rule kept attention on the map while the fun was unproven, and P3's five yeses settled it. The original HUD used grey boxes and plain Godot Controls; Theo's approved visual pass below adds sprites and Room tool icons. While paused, the top bar wears an amber "PAUSED" banner, always on screen whatever the Zoom, rather than the map being dimmed or framed (a frame at the map edge is clipped in the close view), because the player plans and designates while paused. *Rebuilt after P5's visual pass: see The HUD hangs over the map, below (#119).*
  - **Later, not P3:** a goblin whose Haul gets eaten is annoyed, which can become a Grudge or Chaos in P4. A waiting carrier's boredom can move to Chaos in P4. The "zzz" gets replaced with something better.

- [x] **P4 — Chaos.** Chaos meter from unmet needs. At least 3 acting-out behaviours (shirk, fight, steal).

  **P4 decisions — approved 2026-11-07**

  - **Purpose:** test a recoverable feedback loop: neglected Needs cause recognisable misbehaviour, misbehaviour disrupts production, and improving the warren lets goblins recover. Judged primarily on fun tests 2 and 3; the other three are answered and logged as a baseline.
  - **Scope:** Needs-driven Chaos with shirk, fight and steal, including waiting-carrier boredom and annoyance when a goblin's Haul gets eaten. Quirks, persistent Grudges, Boss Authority and fire are deferred.
  - **Shirking:** abandon the Job and loaf on the spot for 100 ticks, refusing available Jobs. Needs can interrupt. Unlike ordinary idling, shirking does not wander or accept work.
  - **Fights:** an instigator approaches another available, awake goblin and scuffles for 30 ticks. Both then lose 100 ticks of work, unless interrupted by Needs. There is no health, permanent injury or death. The victim gains 15 Chaos once, when the scuffle starts; only the instigator receives the usual completion relief. Goblins sleeping, already seeking or satisfying Needs, or in the acting-out cooldown are excluded as targets. Choose the nearest eligible goblin on the instigator's own z-level, ties by goblin index. Make contact on the same tile or an orthogonal neighbour within 100 ticks, or abandon the attempt. The victim keeps working until contact, when eligibility is checked again. Each goblin can participate in only one scuffle at a time.
  - **Theft:** take one Grub or Grog from a Pile, carry it to a nearby tile outside a Pile, and consume it privately, even without a Craving. Consumption removes the unit from communal supplies and restores 50 points to that Need, capped at 100, as ordinary consumption does. There is no private inventory or permanent stash and no new Shinies Material. Loose supplies remain for ordinary eating and hauling. Choose the nearest reachable Pile containing either supply, ties by tile index, then Grog before Grub. Pickup takes 5 ticks and private consumption 10. The destination is a reachable non-Pile tile on the source's z-level within four walking steps of the source: choose the farthest eligible tile within that range, ties by tile index. Without a valid destination theft is unavailable. Supplies are not reserved; losing the unit before pickup fails the attempt. Carried supplies are unavailable to others.
  - **Readability:** seven distinct authored names, assigned consistently by goblin index. Hover lists all goblins sharing the tile with their names, Needs, Chaos and current activity. Fight activity identifies the other participant; theft identifies the material. On-map indicators distinguish shirk, fight and steal while retaining Need and carried-material cues. No persistent event history until P6. All player-facing text goes through `goblin-voice`.
  - **Chat bubbles — provisional:** try small illustrative symbols with short, prewritten lines when shirking begins, a scuffle starts, stolen supplies are picked up or consumption cancels a Haul. Display for three seconds of unpaused real time, including at 4× speed. Allow one bubble per goblin and at most three overall, hidden ones included; newer bubbles replace older ones. A bubble follows its goblin's position and level and is drawn only while that level is viewed; changing level hides it without deleting it, and it keeps ageing off-level (#59). Bubbles are temporary presentation, leave no history and do not affect simulation randomness. Names and lines go through `goblin-voice`. Keep map indicators and hover information available after bubbles disappear. Theo will decide after play whether to retain this treatment, replace it with representative icons or try something else.
  - **Unmet Needs:** each Need below 30 contributes to Chaos, even if supply is reachable. The Need currently being restored by eating, drinking or sleeping is excluded; other low Needs still contribute, including during sleep.
  - **Waiting carriers:** replace P3's doubled Grog drain with a direct Chaos contribution while waiting for storage. Ordinary Grog drain continues. Being thirsty and being stuck are separate pressures.
  - **Lost Hauls:** when another goblin consumes supplies and thereby cancels a goblin's claimed Haul, the displaced hauler immediately gains Chaos. This records no persistent Grudge. Claims are quantities on a tile, not particular units; cancellation caused by painting a Pile or another hauler collecting supplies causes no annoyance.
  - **Starting trouble:** Collapse and existing sleep remain protected. A satisfiable Craving takes priority over starting an acting-out behaviour; Chaos does not divert a goblin already seeking or satisfying a Need. It can interrupt work, wandering or waiting with a carried unit. At 70 Chaos, choose with equal probability among currently eligible behaviours through `SimRandom`. Shirking is always an option, fighting requires an eligible target and theft requires supplies and a destination.
  - **Abandoning work and carrying:** starting an act preserves Dig progress, loses Tend/Brew progress, releases claims and puts down carried material by P3's legal-drop rules. With no legal reachable place for the material, retain it and defer starting the act. Interrupting a thief carrying stolen supplies uses the same legal-drop rules. Chaos never deletes materials or overfills Piles.
  - **Interruptions and completion:** a satisfiable Craving or Collapse can interrupt any awake stage, including shirking, pursuit, scuffling, post-fight recovery and theft. Interrupted acts are abandoned, never resumed. Completion relief requires finishing the shirking time, the scuffle or consumption of the stolen unit; ending early gives no relief.
  - **Cooldown:** after success, interruption or failure, wait 300 ticks before starting another act. Interrupted and failed attempts give no Chaos relief. Both participants in a fight receive the cooldown and cannot be targeted for another fight while it lasts. Chaos can still accumulate during the cooldown.
  - **Recovery:** Chaos is bounded at 0–100 and starts at 0 for every goblin. It fades gradually when no Need is below 30 and the goblin is not a waiting carrier. Completing an acting-out behaviour gives additional relief. One meal does not instantly clear accumulated Chaos.
  - **Initial tuning:** each unmet Need contributes 1 Chaos per 10 ticks; waiting for storage contributes another 1 per 20 ticks; a Haul cancelled by another goblin consuming supplies adds 15 immediately. Recovery removes 1 per 10 ticks. Acting out becomes possible at 70 Chaos. Completing an act removes 40 Chaos and is followed by 300 ticks before another act can start. These are starting values kept together for playtest tuning, not permanent balance.
  - **Shared fight outcome:** a satisfiable Craving or Collapse during the scuffle ends it for both participants, with no completion relief or post-fight recovery. The victim retains the Chaos gained when attacked. A full 30-tick scuffle grants the instigator relief immediately; both participants begin their 100-tick recovery and 300-tick cooldown together. Interrupting recovery does not restart the cooldown. Exclude targets already acting out or unable to legally put down a carried unit. An abandoned pursuit affects only the instigator.
  - **Changed theft plans:** the attempt fails if its source stops being a Pile before pickup, or its chosen destination becomes a Pile or unreachable. Before pickup nothing moves; after pickup the thief legally drops the unit, ending without relief. With no legal drop it retains the unit and waits until safe abandonment is possible. Do not repeatedly choose new theft destinations.
  - **Timing and starvation:** starvation slows pursuit and theft walking. Shirking, scuffling, post-fight recovery, theft pickup and consumption retain their stated durations. Chaos accumulation and cooldowns keep normal sim time. Apply accumulation and recovery on regular sim-wide 10-tick and 20-tick intervals, checking the relevant conditions at each interval.
  - **Starting setup and acceptance:** retain P3's starting map, goblins and supplies. Playtest by deliberately creating shortages or full storage, observing trouble and then fixing the conditions. Demonstrate all three behaviours, reduced trouble under good provisioning and recovery after disruption, without extra starting resources or debug controls. Headless tests cover each behaviour and deterministic replay. Record specific incidents; both fun tests 2 and 3 must be yes before P5, otherwise tune P4.
  - **Fun-check coverage:** every new fun check includes a short checklist of the current milestone's behaviours and retained behaviours from earlier milestones, with observed outcomes. For P4 cover shirk, fight, theft and recovery, plus digging/stairs, hauling/Pile capacity, production and Need interruption/sleep. Check bubble readability at 1× and 4×, pause behaviour and overlapping goblins; record Theo's preference on retaining bubbles or revising their presentation. Use the current cumulative design: P4's waiting-carrier Chaos deliberately replaces P3's doubled Grog drain.
  - **Built so far (#48):** Chaos, the Needs that raise it, waiting-carrier Chaos, lost Hauls, shirking with its cooldown, and the Inspector listing every goblin on a tile with its Chaos, with a lilac ring and band on a shirker. Fights (#49) are built: see below. Fights (#49), theft (#50) and bubbles (#51, below) have since been built, and the choice among the acts is the draw described under theft. The sim raises transient events for the bubbles, `ShirkStarted`, `HaulCancelled`, `ScuffleStarted` (instigator and victim) and, for theft, `TheftPickedUp`, and keeps no log of them. Two choices the decisions left open: an interval counts a Need as "being restored" only while the goblin is Eating, Drinking or Sleeping, not while it is walking to the meal or the Heap, and a shirking goblin counts as idle in the Warren summary.
  - **Built so far (#49):** fights. Choices the decisions left open: the pursuit, scuffle and recovery clocks (`GoblinFightTicks`) count down on every sim tick, so Starving slows only the pursuer's walking; a stage ends before any goblin's turn on the tick its clock reaches 0, so goblin order never decides whether a scuffle finished, while contact and contention between simultaneous pursuers are resolved in goblin index order (the lower index scuffles, the other's attempt fails with no replacement). The tick of contact is the first of the 30 scuffle ticks, and the tick a scuffle ends is the first of the 100 recovery ticks, as a shirk's first tick is the one it begins on. Contact is checked on arrival as well as at the start of each turn. A fight is the draw `NextInt(2)`, 1 for a fight and 0 for shirking, made only when both are eligible. Recovery names the partner and keeps no further link: interrupting one fighter's recovery leaves the other's running. The Warren summary counts every stage of a fight as idle. The map marks a fight with an orange ring (crossed while scuffling, duller while recovering); the lilac ring and band stay the shirk's.
  - **Built so far (#50):** theft. The acts open to a goblin at 70 Chaos are listed in this order: shirking (always), a fight (while a target is in reach), theft (while a source and a destination exist). One is drawn with equal chance, `NextInt(n)` over the `n` listed, and when only shirking is open nothing is drawn, so the earlier fight draw (`NextInt(2)`, 1 for a fight) is unchanged. Choices the decisions left open: only the nearest reachable Pile holding Grub or Grog is considered, and if no destination exists for it theft is unavailable (the next-nearest Pile is not tried). The supply is fixed at the start (Grog if the Pile holds both) and so is the destination; losing the supply it chose fails the attempt even if the other supply remains. The theft stages are `Sneaking` (walking to the Pile), `Pilfering` (5 ticks; the unit leaves the Pile on the fifth, the only moment stock is removed, and `TheftPickedUp` is raised for the later bubbles), `MakingOff` (walking with the unit in hand), `Scoffing` (10 ticks; consumed on the tenth) and `Stalled`. Before the pickup the plan is checked on every tick (source still a Pile holding the unit, destination still not a Pile) and the destination's reachability on every walking step and at the pickup; after it, the destination is checked while walking and while scoffing. A failure moves nothing before the pickup; after it the unit goes down by the Craving drop rule, and with no legal place the thief becomes `Stalled`: it holds the unit, consumes nothing, gets no relief and no cooldown, and looks for a place every tick, putting the unit down and starting the 300-tick cooldown the tick one opens. A Craving or Collapse takes a thief out of any stage, `Stalled` included, by the same drop rule. Walking is slowed by Starving, pickup, consuming and waiting are not. While scoffing, the Need the unit feeds counts as being restored for Chaos, as it would while eating or drinking. Every stage is acting out, so a thief starts no other act and is no fight target, and the Warren summary counts a thief as idle with its unit among the loose. The map marks a thief with a crimson ring and a crimson mask across the top of its body, the carried unit and Need pip drawing as before. A save has two more arrays (`GoblinTheftDestination`, `GoblinTheftSupply`); an older save without them is rejected, with no migration.
  - **Built so far (#51):** the provisional chat bubbles, with no change to the sim, its events, its RNG or the save format. `Main` drains the sim's events each frame (it still passes every other fact on to the HUD) and hands them to a `BubbleBoard`, which makes a bubble for those four events whichever level the goblin is on (#59 supersedes #51's viewed-level-only creation). A scuffle's bubble is the instigator's and its line names the victim; a theft's line may name the supply. Choices the decisions left open: a bubble is a cream box with a coloured symbol (a lilac slash-circle for shirking, an orange starburst for a scuffle, a crimson mask for theft, a grey crossed box for an eaten Haul), the goblin's name and one line from `BubbleCopy`, the one file that holds every label and line, so the presentation can be revised or swapped for icons without touching Chaos. Which of a kind's four lines a bubble gets is a plain count, never a draw. Lifetime is 3.0 s on a monotonic presentation clock while the sim is unpaused, so it does not depend on speed, capped frame delta or how many ticks a frame runs; a rendering hitch counts as elapsed time. Pause input settles the previous interval before changing the paused state. A bubble is aged before the frame's new events are added, so a new one starts whole. Placement (`BubbleLayout`) puts a bubble above its goblin, else below, beside or further out, inside the map and clear of its own tile and of other bubbles and, where there is room, of every goblin's tile, with a tail to its goblin. All tails draw before all bubble bodies and text, so a tail cannot overwrite another bubble’s words. A bubble is an item on the map view's draw and takes no input. Bubbles survive level changes (#59): see the lifetime policy below. Expired or replaced bubbles are never kept for later. The colour key explains the four symbols. P4 is not marked done: Theo's human playtest of head `cfa4e85` (seed 1794093817) has finished, but its fun-check verdict is not yet logged; `docs/playtests/P4-CHECKLIST.md` is prepared for recording it.
  - **Built so far (#59):** bubbles survive level changes, presentation only (no change to the sim, RNG or save format). Lifetime policy: every bubble ages three seconds of unpaused real time wherever it is, so a hidden bubble expires on schedule and the length is the same at 1× and 4×; pause freezes all of them, on every level. A bubble follows its goblin's current tile and level (stairs included), is drawn only while its goblin's level is viewed, and hangs over no other goblin or level. Switching level hides a bubble without deleting it; returning while it is live shows it with its remaining time. At most one per goblin and three across the whole warren, hidden bubbles counting, newest replacing oldest, so an incident on another level can push out a bubble you can see. Expired and replaced bubbles never return and nothing queues.
  - **Numbers:** kept together in `ChaosRules`, beside the Needs' own.

    | Value | Number |
    | --- | --- |
    | Unmet Need | +1 Chaos per 10 ticks each |
    | Waiting for storage | +1 Chaos per 20 ticks |
    | Haul cancelled by a meal | +15 Chaos once |
    | Recovery | −1 Chaos per 10 ticks |
    | Acting out begins | 70 Chaos |
    | Shirk | 100 ticks, −40 Chaos on finishing |
    | Cooldown | 300 ticks |
    | Pursuit | up to 100 ticks |
    | Scuffle | 30 ticks, victim +15 Chaos once, instigator −40 Chaos on finishing |
    | Recovery | 100 ticks of no work, after a full scuffle |
- [x] **P5 — One invasion.** A 3-hero party walks in from the surface. One trap type. Brutes fight back.

  **P5 decisions — approved 2026-12-13**

  - **Fun check:** [Go, five yeses](../playtests/2026-12-29-P5.md). A goblin death and the fate of stolen loot remain open playtest observations.

  - **Purpose:** test whether one invasion disturbs a settled, provisioned warren in a way worth retelling. Judged on: did the invasion disturb a settled warren in a way I wanted to tell someone about? Fun tests 2 and 3 are answered too.
  - **Scope:** one party of three Heroes per run, one trap (the Spike), Brutes, and death. The map stays P4's 32×32×3. No Boss, Shinies, Anger, Trophies, Wounds, Quirks or Chaos spreading: they arrive in A1–A3. Nothing ends the run, even if every goblin dies; the Fall arrives in A5.
  - **Icons first:** the first P5 ticket replaces the provisional chat bubbles with Event icons, the bubble text moving into the goblin's hover. Hero attacks, deaths and trap hits use Event icons from the start.
  - **The party:** a Knight, a Rogue and a Cleric. Without a Boss or Shinies, each gets a P5 stand-in goal:
    - **Knight:** walks to the nearest goblin that is not running from him.
    - **Rogue:** walks to the Pile holding the most Grub plus Grog, takes 1 unit every 5 ticks (Grog before Grub) into a sack of 10, and leaves once the sack is full or the Pile is empty. A downed Rogue's sack spills as loose items, which goblins Haul back as usual; a unit on a Pile tile would be stored, so from a Pile it spills onto the nearest tile that is not one, skipping armed Spikes where it can. A Rogue that has yet to find anything to take waits for a Pile rather than leaving.
    - **Cleric:** every 20 ticks, heals 3 Health to the most-hurt Hero within 3 tiles. It walks after the most-hurt Hero that is not Routed, or after the Knight when none is hurt. Within 5 tiles of the Cleric, Nerve drains at half rate.
  - **Heroes are not goblins:** no Needs, Chaos, Role or Jobs, and they take no goblin slot. They walk only open tiles, using the player's stairs, and never dig. They live in their own arrays ([ADR 0006](../adr/0006-heroes-have-their-own-arrays.md)). Hover shows a Hero's class, Health, Nerve and goal.
  - **Arrival:** a warning line shows the first time stored Grub plus Grog reaches 150, or at tick 11,400 if that never happens, and the party arrives 600 ticks later. The warning commits the arrival. The party enters on z0 from one map edge, picked by the seed, and leaves by the same edge. On arrival a top-bar banner shows and speed drops to 1× if it was faster; the game does not pause and the view does not move. A "summon heroes" Command on a key brings the party at once, for playtests; it is logged like any other Command.
  - **Built so far (#69):** the arrival. Choices the decisions left open: the warning line stays until the Party comes, and the banner stays for as long as any Hero is up in the warren, both read from the state so a save shows them again. A summoned Party gets no warning, or ends the one showing, and arrives as any other does: banner, and Speed 1×, even while paused. A later Speed choice is the player's to keep.
  - **Leaving:** the whole party heads for its edge when the Rogue leaves with a full sack, or 1,500 ticks after arrival. Before that, a Hero whose Nerve reaches 0 flees to the edge alone. A Hero that leaves has no later effect in P5. Downed Heroes stay where they fell.
  - **Combat:** every fighter has Health. A fighter on the same tile as an enemy or an orthogonal neighbour of it lands a fixed hit every 10 ticks, with no misses and no draw from the RNG. Goals only decide where a fighter walks. A goblin hit while asleep or at work stops and reacts by its Role. At 0 Health a fighter is Downed: a Downed goblin dies, a Downed Hero stays down.
  - **Grunts flee:** a Grunt drops its Job (keeping what it carries) when a Hero is within 5 tiles on its level. Each step it moves to the reachable neighbouring tile that most increases its distance from the nearest Hero. With no such tile it is cornered and fights back. Once no Hero is within 8 tiles it stands and catches its breath for 50 ticks, then returns to work.
  - **Brutes fight:** the starting roster is 5 Grunts and 2 Brutes. In peacetime a Brute takes the same Jobs as a Grunt. While any Hero is in the warren, every Brute drops its Job and walks to the nearest reachable Hero. Brutes never flee in P5.
  - **Healing:** a goblin with no enemy next to it regains 1 Health every 50 ticks. There are no lasting Wounds in P5.
  - **Death:** only violence kills: Hero hits and the Spike. Starving stays a slowdown. A dead goblin drops what it carries by the usual drop rules, leaves no corpse, shows a brief death Event icon where it fell, is counted dead in the Warren summary, and keeps its index ([ADR 0005](../adr/0005-goblin-indices-are-never-reused.md)). Legend lines for deaths wait for P6.
  - **Nerve:** every Hero starts at 100. An ally Downed drains 100, so it breaks any Hero without the Cleric near; stepping on a trap drains 30 from that Hero; being outnumbered (more goblins than Heroes within 3 tiles on its level) drains 1 every 2 ticks. The Cleric halves all three.
  - **Built so far (#75):** Nerve and the Cleric's healing. Choices the decisions left open:
    - **Nearness:** every "within N tiles" (outnumbered 3, the Cleric's 5 and its healing 3) is Manhattan distance on one level, the measure Hits and fights already use. Stairs do not connect levels for it.
    - **Outnumbered:** only living goblins count, asleep or not, against the Heroes still up within 3, the Hero itself and Routed ones included. The beat is the tick counter's (every even tick), so it needs no timer.
    - **Standing Cleric:** up and with Nerve left, so not Downed, Gone or Routed; one walking home with the Party still stands. It is within 5 tiles of itself, so its own drains are halved.
    - **Rounding:** near the Cleric, being outnumbered drains 1 every 4 ticks rather than half a point, and a one-off drain is halved rounding up (15 for a Spike, 50 for an ally), so a drain is never halved to nothing.
    - **Routed:** a Routed Hero is Leaving with 0 Nerve, not a new state. It leaves alone, and the rest carry on. It never recovers Nerve. It can still be hit, sprung on by a Spike, healed, and it still hits a goblin it passes. A routed Rogue stops looting and takes what its sack holds; it can no longer fill it, so it never sends the Party home. The Cleric does not follow one out: it stays with those who still stand, though it heals a Routed Hero within reach (#97).
    - **Drains:** the blow that Downs a Hero drains the others, whatever dealt it. A Spike that Downs its Hero drains only the others.
    - **Healing:** a standing Cleric counts 20 ticks from its arrival and heals on the twentieth: the Hero still up within 3 tiles that is missing the most Health, itself included, ties to the lowest index. A beat with nobody hurt is not saved up. Where the Cleric walks is as #68 built it.
    - **Order in a tick:** Spike and ally-Downed drains happen as the Spike springs or the Hero falls. After the Hits come the Cleric's healing and then the outnumbered drain, on where everyone ended the tick. A save has two more Hero arrays (`HeroNerve`, `HeroHealTicks`).
  - **The Spike:** the Trap Tool designates a tile, and a Grunt builds the Spike there from 1 Stone fetched from a Pile. Whoever steps on it, goblin or Hero, takes 9 damage, so a Grunt at full Health survives one with 1 Health, and the Spike is spent. Re-arming is an ordinary Job with another Stone. Goblins treat an armed Spike as solid unless no other path exists, and never wander onto one; Heroes walk straight onto it. A Spike tile holds no Room, and removing an armed Spike leaves its Stone on the floor. Tinkerers, Scrap and the Workbench replace this stand-in in A4.
  - **Chaos:** no new Chaos rules. The invasion reaches Chaos only through P4's: Jobs dropped while fleeing, Hauls lost, and Needs left unmet after the Rogue's theft.
  - **Readability:** Heroes have their own sprites, three looks per class, and an Event icon for what happens to them. A Health bar shows above any fighter below full Health. Brutes have a bigger sprite or a tint. The banner, warning and hover text go through `goblin-voice`.
  - **Starting setup and acceptance:** P4's starting map and supplies, with 5 Grunts and 2 Brutes. In a provisioned warren the party arrives through the Grub-plus-Grog threshold, not the summon key. Each of these is seen in play: a goblin killed, a Hero routed, a trap hit, a goblin on its own trap, and the Rogue's loot either escaping or being hauled back. Headless tests cover each rule and deterministic replay.
  - **Numbers:** first guesses, kept together for playtest tuning.

    | Fighter | Health | Hit every 10 ticks |
    | --- | --- | --- |
    | Grunt | 10 | 1, only when cornered |
    | Brute | 30 | 3 |
    | Knight | 30 | 4 |
    | Rogue | 15 | 2 |
    | Cleric | 20 | 1 (heals 3 every 20 ticks) |

    | Value | Number |
    | --- | --- |
    | Arrival | Warning when Grub + Grog stored first reaches 150, or at tick 11,400; party 600 ticks after the warning |
    | Party leaves | Rogue's sack full (10 units), or 1,500 ticks after arrival |
    | Rogue looting | 1 unit per 5 ticks |
    | Grunt flees / returns | Hero within 5 tiles / none within 8 for 50 ticks |
    | Goblin healing | +1 Health per 50 ticks with no enemy adjacent |
    | Nerve | 100; ally Downed −100, trap −30, outnumbered −1 per 2 ticks; halved within 5 tiles of the Cleric |
    | Spike | 9 damage, 1 Stone to build or re-arm |

  - **Built so far (#73):** Brutes fight back. While a Hero it can reach is in the warren a Brute is `Attacking`: it drops its work as a Craving would, walks toward its target at goblin speed (half while Starving), stops once the target is on or beside its tile, and hits it for 3, at once and then every 10 ticks. Heroes hit first, then goblins in index order. Choices the decisions left open: the target is the lowest-numbered Hero already in reach, else the nearest by walking distance, ties to the lowest number, chosen afresh every tick; of Brutes only an Attacking one hits, and a Hit does not interrupt it. A Brute with no Hero it can reach keeps to ordinary behaviour, Cravings and all. A Brute drops meals, walks to bed, shirks, fights and thefts for a Hero too, and while Attacking it starts no act of Chaos and is no scuffle target. Two things outrank a Hero: Collapse at Sleep 0, and a sleep not yet slept off (a sleeping Brute gets up once its Sleep is back to 30, or a Hit wakes it). A Brute with nowhere legal to put its unit keeps its unit and its Task, and tries again. An Attacking Brute counts as working in the Warren summary. The Inspector names the Hero it is after. Saves gain `GoblinHeroTarget` and `GoblinHitTicks`; older saves are rejected.
  - **Built so far (#74):** Grunts flee. Distance is counted in orthogonal steps on one level (|x| + |y|), the measure a Hit's reach uses, with walls not counted. Only Heroes still up (Visiting or Leaving) on the Grunt's level count. A step goes to an orthogonal neighbour, or by Stairs to the Stairs above or below, and must gain distance; among equal gains the tile farthest in a straight line wins, so that a Grunt runs directly away, then the lowest tile index. A tile another fleeing Grunt stands on comes after every free tile that gains, so Grunts who start together scatter instead of running as one stack (#93). A level with no Hero is farthest of all. An armed Spike is solid unless no other step gains, and a Grunt that runs onto one is left with 1 Health, or dies if it was hurt already. A Hit starts a Grunt fleeing. A cornered Grunt hits the lowest-numbered Hero in reach for 1, on the Brutes' 10-tick timer and in the same goblin index order. Two things outrank a Hero: a Collapse, and a sleep not yet slept off (a sleeper gets up once Sleep is no longer a Craving, or when hit). Other Cravings and all Chaos acts wait, and a fleeing Grunt is nobody's fight target. A Starving Grunt flees at half speed. The Warren summary counts fleeing and cornered Grunts as idle. A carried unit is hauled on once the Grunt calms down.
  - **Built so far (#97):** two loops that soak runs found. A Grunt and the Knight move at the same speed, so on open ground he followed one round the edge of the map for as long as he stayed: in the large Grub Pit runs, two thirds of his visit. He now leaves a runner alone while another goblin is not running, unless it is within 2 tiles of him when he steps; with everyone running, he chases the nearest as before. A cornered Grunt, one catching its breath, or a Starving one, which runs at half speed, is not a runner (#126). And a Grunt that had just calmed went straight back to the work it fled from, up to 131 times in one Invasion. Now it catches its breath first (50 ticks, started over if a Hero comes within 8), which brings the worst case down to 15. A chase of 300 ticks or more now happens in 13%, 3% and 2% of runs (food first, large Grub Pit, Spikes) instead of 37%, 37% and 12%. Slower Grunts were tried and dropped: the Knight then killed every goblin in 37% of runs.
  - **Built so far (#95):** the Heroes' facts. The sim says, at the moment each happens and with no Rng draw or change of outcome: the Arrival warning (`ArrivalWarned`, naming the arrival tick), the Party's arrival (`PartyArrived`, with its edge, before any Spike it lands on springs), a goblin's Hit on a Hero (`HeroHit`, the Hero then the goblin), a Hero Downed (`HeroDowned`, once, whether a Hit or a Spike did it), a Hero Routed (`HeroRouted`, once, whenever its Nerve reaches 0 while it is up), the Cleric's heal (`HeroHealed`: healer, healed, and the Health actually given), the Rogue taking a unit (`HeroLooted`) and a Hero reaching its edge (`HeroLeft`: whether it was Routed, and the Grog and Grub its Sack held). A Routed Hero later Downed gives both, in that order. Five of them earn an Event icon over the Hero, not over any goblin: hit (a cracked shield), Downed (a sword in the ground), Routed (an arrow for the exit), healed (a plus) and looting (a sack), each with a colour key entry, a caption and a line in the Hero's own voice in its hover. A Hero has one icon at a time, the newest replacing the older; a repeat of the kind it already wears (a fight's Hits every 10 ticks, the Rogue's unit every 5, the Cleric's heal every 20) only keeps that icon alive and its first line, so a burst is one icon. The icon sits beside the Hero's figure, Health bar included, clear of every other Hero's. The warning, the arrival and the leaving make no icon: the top bar already tells the first two, and a Hero that leaves has no body left to hang one on. The facts are for the Event icons now and P6's Legends next; nothing in the sim reads them.
  - **Built so far (#96):** the Spike's loose ends. Choices the decisions left open:
    - **What a tile refuses:** a tile that is not Floor, holds a Room (a Pile included), is designated for digging, or already holds a Spike refuses the Trap Tool, and the sim answers why as a pure query (`SpikeRules.Refusal`). The game only words it: with the Trap Tool picked, the Inspector shows one line in the goblin voice for the hovered tile, in the panel it already has. Loose items are no reason to refuse. A Spike is designated on a tile that has some; they are Hauled off as usual, the Spike's Job is not offered while any lie there, and its tile is greyed and its Inspector line says it waits for the floor to be cleared. Items that could not be hauled (no Pile with room) keep it waiting.
    - **Dig stairs and a Spike:** a tile designated for Dig stairs refuses a Spike. Designating Dig stairs over a Spike takes the Spike out at once, an armed one leaving its Stone loose, and frees whoever was building it, rather than letting it be built or kept only to be dug out.
    - **Items on an armed Spike:** nothing lying on an armed Spike is a Haul, a meal, a drink or Fungus to brew, so no goblin is sent onto it for them, and a goblin already on its way is freed at its next step. A goblin that stands on the tile when a Craving strikes, having just set the Spike, may still eat what lies there. Everything is wanted again the moment the Spike is spent or removed.
    - **Damage:** a Spike does 9, so a Grunt at full Health (10) survives one with 1 Health and a hurt one does not.
  - **Tuned before the fun check (#94, 2026-12-27):** soak runs with scripted players ([`tools/soak`](../../tools/soak/README.md)) never saw a Hero routed, lost 1.9 of 2 Brutes a run, and met the Party after about 3¼ minutes at 1×. Three numbers changed, and no rule:

    | Number | Was | Now | Why |
    | --- | --- | --- | --- |
    | Stores that draw the Party | 60 | 150 | It comes after about 8 minutes at 1× to a small Grub Pit, 5 to a large one, once the warren is running |
    | A Brute's Health | 20 | 30 | As much as the Knight. Two Brutes beat a Knight alone, and lose to a Knight with his Cleric. Usually one Brute falls and one lives |
    | Nerve for an ally Downed | 40 | 100 | One fallen friend breaks a Hero. Near the Cleric it takes two. So the Cleric is the one to kill |

    In 40 runs a player, a Hero was then routed in 33% (food first), 42% (large Grub Pit) and 68% (with Spikes); before it was 0%. Making Brutes hit for 4 as well was tried and dropped: half the invasions then killed nobody. Food yields were left alone, as decided for A1. The warren still goes quiet again after the Party has gone.
  - **P5 follow-up (approved 2026-12-29):** These rules supersede the original P5 values and the early baseline above. Grub grows every 400 ticks and Fungus after 600. Grub still yields three units per Tend, Fungus one, and a Brew takes 20 ticks. The hoard that draws the Party is now 100 stored Grub plus Grog. The warning still gives 600 ticks, and the fallback warning is still tick 11,400. A goblin entering an armed Spike has a 1-in-1,000 chance to spring it, drawn from the seeded RNG. Heroes always spring an armed Spike they enter. The build and re-arm Jobs still cost one Stone each.
  - **Inspection:** with no Tool picked, click to pin a tile or Shift-click to select and cycle through goblins on it. The camera can follow a selected goblin across levels. Selection issues no Commands.
  - **Recovery:** the dead leave Corpses. A survivor takes a disposal Job when it can reach the tile and no Hero remains standing. Work at the tile takes 20 ticks. The Invasion report shows losses, Heroes Downed or Routed, and the fate of loot. Downed Heroes remain where they fell. Legends still belong to P6.
  - **Guard Posts:** start with two posts, occupied by the starting Brutes. Designating a walkable tile requests a Brute, and removing it releases its Brute to civilian work. Requests settle after 100 ticks, with fighting, Needs and carried items able to delay assignment. The sim selects eligible goblins in index order among those who can reach each vacancy. Posted Brutes patrol near the post until they need to attend to a Need, act out, or fight a Hero.
  - **Audio foundation:** the P5 follow-up adds Surface and underground ambience, original music, gameplay sound effects and local volume settings. The broader sound pass remains at Beta.

- [ ] **P6 — Legends.** Event log with templated entries for deaths, invasion, and chaos. It uses the sifting, footnotes, counted repeats and Titles described in [Legends](#legends). The Chronicle waits for A5, when runs can end.

**Fun tests (answer honestly after each playthrough)**

1. Did I watch the goblins without wanting to speed up time?
2. Did something happen that I didn't plan and want to tell someone about?
3. Did a goblin's death or misbehaviour make me laugh or feel something?
4. Did I want to dig one more level to see what was there?
5. Would I play a second run with a different warren layout?

**Go / no-go:** if 3 or more are a clear yes after P6, the idea has legs. If questions 2 and 3 are no, the emergence is not working, and more content won't fix it.

## The road to 1.0

After P6 passes the go/no-go, the game grows in five more tracer bullets, built the same way as P1–P6: shape, ticket, TDD, play, log the fun check. Each one has a fun question it must answer, and a failed check pauses new features until the cause is understood. Sizes are relative, not estimates.

The plan comes from a research pass on 2026-12-12. It looked at Dwarf Fortress; at games where you play the villain or the dungeon (Dungeon Keeper, Evil Genius, Legend of Keepers); at colony-sim pacing (RimWorld, Oxygen Not Included, Against the Storm); and at emergent-narrative work (Caves of Qud, the Nemesis system, James Ryan's story sifting). An idea got in only if it reuses Needs, Chaos, Piles, Jobs, z-levels or Legends. Only three are new systems: the Director, Chaos that spreads, and Nerve. Everything else sharpens a line this document already had.

| Step | Size | Adds | Fun question |
| --- | --- | --- | --- |
| **A1 — The horde** | M | Litters, Quirks that pick the act, fire, Grudges, Chaos that spreads, Wounds and Titles | Did I recognise a goblin by what it had survived? |
| **A2 — The Boss** | M | The Boss and Boss Throne, Authority decay, Shiny hand-outs, the Brute challenge and succession | Did a change of Boss change how I played? |
| **A3 — Steal, don't produce** | M | Sneaks, Raids that bring Shinies and Scrap, heralded Anger, the villager mob | Did I send a Raid knowing it would bring trouble? |
| **A4 — Be the dungeon** | L | Tinkerer and Workbench, all four Traps, the Bard, Trophies, Stone walls and doors, the Director | Did my tunnel layout win or lose a fight? |
| **A5 — Deeper, and an ending** | L | The generated 64×64×10 map, one hazard per Band, the Deep Thing, the Fall, the Chronicle | Did I want a second run with a new warren? |
| **Beta** | M | A save menu, about 80 goblins (chunks, hierarchical paths), a few animation frames, a full sound pass and broader settings | — |

**The Ages and this table.** [The Ages](AGES.md) came after this plan. The recommendation is to play their smallest slice (the crystal, the first Age change, one cooked food) straight after the go/no-go, then shape A1–A5 around the result. That order is not decided.

Long-term food and drink balance is for A1, where Litters are meant to eat the surplus. P5’s follow-up tests slower production while preserving crop yields.

### The shelf

Ideas that are fun but wait until a fun check shows the warren needs them:

- **Fit of Greed,** after Dwarf Fortress's strange moods. A goblin seizes the Workbench and demands something only a Raid can bring. Success makes a named Trophy; failure sends it berserk.
- **Make an Example,** after Dungeon Keeper's slap. The Boss wallops a shirker. It would be the first order to a single goblin, so it waits until Authority needs a lever.
- **The Divvy:** a Stingy, Fair or Lavish split of loot after each Raid.
- **Returning heroes:** a routed hero comes back with a scar title.
- **Cut from the design but kept here:** the Shaman, the dwarf expedition, and rats and disease from messy Piles.
- **Small extras:** brag scrawls on walls, brawls in a Grog hall, the stink of unburied corpses, Grub spoilage, rats breeding out of control, deserters who guide heroes in, a sprite overlay for each standout, and a comic pause before a disaster.

### Rejected

- **A fourth Need,** such as Bloodlust or Loot-lust. Authority decay does the job with no new meter.
- **Laws, policy books, tech trees, or a choice of storytellers.** These are parallel control systems: they break designations-only and the solo budget. Goblins will learn technology in [the Ages](AGES.md), but through Jobs and materials in the warren, not a tree on a screen.
- **Converting heroes, possession, trap upgrade trees.** Each is a whole system for a small gain.
- **Fixed-clock waves.** Threats come from what the player did.
- **Fluid simulation, ghosts, vampires, necromancers.** These are out of scope, or magic.

## Tech plan in Godot

Keep the simulation separate from Godot. The sim is plain code that runs on fixed ticks; Godot only draws it and sends player commands in. This keeps the game engine-agnostic and makes it easy to test.

| Layer | Responsibility | Language |
| --- | --- | --- |
| Sim core | World grid, goblins, needs, jobs, pathfinding, events | C# (plain classes, no Godot types) |
| Command layer | Player orders in (dig, zone, raid), events out | C# |
| Renderer | One `WarrenView` Node2D draws the viewed z-level using shared textures; Godot owns zoom and pan | C# |
| UI | Godot Controls for the Tool belt, time plate, level shaft, Warren summary and Inspector; Legends remain planned | C# |

**Decisions for the prototype**

- **World storage:** flat arrays indexed by (x, y, z). The prototype redraws the viewed level; 16×16 chunks and dirty-flag redraws remain a scale target.
- **Tick rate:** sim at 10 ticks per second at normal speed, decoupled from frame rate. Speed controls multiply ticks.
- **Pathfinding:** breadth-first search on the uniform-cost 3D grid, behind `IPathfinder`. Hierarchical paths between chunks remain a future scale target.
- **Jobs:** one job list (dig, haul, tend, brew) that idle goblins claim. Needs override jobs when low. Build Jobs remain planned.
- **Saves:** serialise the sim core to JSON from day one. It also makes bugs reproducible. Saves carry a rules version (#123). Reject missing or mismatched versions without migration, and bump the version when the save layout or simulation rules change.
- **Determinism:** seeded random number generator in the sim, so a seed plus a command log replays a run. The game writes that log itself and can show it again ([README](../../README.md#record-and-replay-a-run)).

## Risks, scope, and open questions

The biggest risk for a solo colony sim is scope, not tech. The prototype is deliberately tiny so you can kill or commit to the idea in weeks, not months.

| Risk | Why it matters | Mitigation |
| --- | --- | --- |
| Scope creep | Colony sims invite endless systems | Nothing outside the Not-in-scope list until P6 passes the fun tests |
| Emergence feels flat | Simple systems can produce boring stories | Judge by fun tests 2 and 3; tune chaos and quirks before adding content |
| Pathfinding performance | Many agents on a 3D grid | Cap at 30 goblins in the prototype; a 64×64×10 map; chunks and hierarchical paths for about 80 goblins in Beta |
| Pressure goes flat | A provisioned warren went quiet in P4 | Success makes trouble: Litters, Authority decay and Anger |
| Comedy needs a lot of writing | Repeated jokes go stale fast | Templates with variants; write jokes after systems work |
| Readability of z-levels | Players get lost in layers | Faded lower level, clear stair markers, a depth indicator |
| Comparison to existing games | Players will compare it to DF and Rimworld | Lean hard into goblin identity: theft, chaos, the Boss |

**Open questions**

- [ ] How does the goblin brain choose between needs, jobs, and chaos? (P3 settles needs against jobs; chaos is the next design pass.)
- [x] Is there a win condition, or is it endless until the warren falls? **Endless, with a finale** (2026-12-12): a run ends in the Fall or by surviving the Deep, and both print the Chronicle. See [Pitch and pillars](#pitch-and-pillars). The alternative was short runs against an overlord's tribute deadline, after Against the Storm. It was rejected because it pushes play toward optimising and away from story.
- [x] Food and drink balance: Grub and Grog are too easy to over-produce, so a well-provisioned warren goes quiet (P4 playtest, 2026-11-21). **Don't nerf yields** (2026-12-12): Litters eat the surplus in A1. The P5 follow-up keeps crop yields and tunes the growth intervals. Authority decay and Anger are planned pressures for a fed warren.
- [x] Map size: **64×64×10 instead of 96×96×16** (2026-12-12), so goblins stay close enough to meet and paths stay cheap.
- [x] What happens to a goblin's identity when it dies? **Its index is never reused** within a run ([ADR 0005](../adr/0005-goblin-indices-are-never-reused.md)).
- [x] Cuts (2026-12-12): the Shaman, the dwarf expedition, the Shrine, rats and disease from messy Piles, wood as a resource, and ramp and water tiles. The Shaman, the expedition and the rats go to [the shelf](#the-shelf).
- [x] Real-time with pause, or a fixed set of speeds? **Both:** real-time with pause, plus 1×, 2× and 4× speeds. Speed changes how many ticks run per frame, never the tick length.
- [x] How much direct control: designations only, or can you order a specific goblin? **Designations only**, through 1.0 (extended 2026-12-12). The Boss's Authority is the player's indirect lever; Make an Example waits on [the shelf](#the-shelf).
- [x] Art direction for the visual version: **chunky pixel art**, with a square map viewed from above and characters drawn at a slight front angle so their faces, clothes and carried items are visible.
- [x] Camera: **whole-map overview plus a closer zoom** for watching goblins. Implemented for Theo's sprite check: wheel over the map zooms from 1× to 4× around the pointer; middle-drag pans within the map bounds. Home or the Overview slot restores 1× and the original position. Since #119 the map fills the window, the game opens at 2× on the goblins, and any corner of the map can be panned clear of the HUD. The HUD stays fixed, and zoom/pan persist when changing levels. Shift-wheel over a tile keeps the Inspector scrolling shortcut; ordinary wheel over the Inspector scrolls its list. Navigation does not change the simulation and zoom is ignored during a designation or Room drag.
- [x] First sprite pass: **32×32-pixel tiles and goblin frames, static poses**, starting with one Grunt idle frame. No animation sheets for now. Art tests live in `tools/prototypes/sprites/`, separate from the game and sim. The initial woodcut experiment is retained; the subsequent reference study follows the supplied Goblin Town control-room aesthetic.
- [x] First sprite integration: the approved rough starting Grunt is copied to `game/art/goblins/grunt-idle.png`. The renderer shares that texture, draws it with nearest-neighbour filtering inside the existing 18-pixel overview tiles, and preserves carried items, Need pips, sleep marks, Chaos marks and faint adjacent-level markers. The simulation is unchanged. Zoom enlarges tiles up to 72 screen pixels; native 32-pixel tiles remain future visual work.
- [x] First terrain pass: five opaque 32×32 textures in `game/art/terrain/` distinguish surface earth with sparse grass, packed dirt Floor, Solid dirt, stone Floor and Solid stone. Actual tile kind and material choose the texture; z0 dirt Floor uses the surface texture. Dug Floors are lighter than Solid terrain. Only exposed Solid edges receive a lip, preserving continuous undug masses; coordinate-based texture orientation is cosmetic and never advances the sim RNG. Stairs retain rungs on both levels, now drawn as a wooden ladder over a dark opening; Open air is dark. Room tints, loose materials, designation outlines and digging progress stay above terrain. The initial busy surface was simplified after an in-game render check. This adds no terrain generation, materials, obstacles or simulation rules.
- [x] First resource pass: five transparent 16×16 PixelLab sprites in `game/art/materials/` depict Dirt clods, slate Stone, pink Grub, purple Fungus and teal Grog jugs. Shared artwork identifies loose items, carried units, Pile counts and HUD stock rows. Loose waiting items retain their silhouette in grey; carried waiting units retain their colour. Piles retain two counts with full-first ordering and capacity highlights, adding an icon beside each. One- and two-pixel slots in crowded carrier tiles retain material-colour fallback. Artwork and waiting variants are cached outside the simulation; no rules, materials or RNG change. Generation prompts and seeds are in `tools/prototypes/materials/pixellab-manifest.json`.
- [x] First building visual pass: the five existing Room kinds now use transparent 32×32 PixelLab fixtures in `game/art/rooms/`: a rough storage rack (Pile), empty clay-rimmed compost bed (Grub Pit), empty log-edged soil bed (Fungus Farm), wooden brewing vat (Brewery), and straw bedding (Sleeping Heap). Every painted tile draws its fixture above its existing tint, below loose items, Pile icons/counts and goblins. The Grub Pit and Fungus Farm artwork contains no crops: only actual spawned Grub or Fungus supplies the visual production cue, disappearing from the bed when hauled away or consumed. A waiting Brewery uses a cached grey texture as well as its grey tint; the Room tools use matching fixture icons. Pile counts have dark backing for readability, retaining full-capacity highlights. Removing a Room removes its fixture. These static depictions add no construction Jobs, item requirements, costs, obstacles, growth stages or production rules. They represent the rough starting settlement, with roofs and more developed architecture left to a later pass. Prompts and generation provenance are in `tools/prototypes/rooms/pixellab-manifest.json`.
- [x] Terrain follow-up: improve the connections between dug walls. Done in the second visual pass (#88): Solid tiles join by quarter-tile edges.
- [x] Visual reference: the supplied Goblin Town control room establishes warm, detailed fantasy pixel art, with earthy stone and timber, rich foliage and amber lighting. Pay particular attention to its goblins: rounded yellow-green faces, broad sideways ears, compact bodies and small work outfits. Correct distorted anatomy rather than reproducing it. The reference is saved in `tools/prototypes/sprites/reference-study/control-room-reference.png`.
- [x] Second visual pass, requested by Theo for readability and polish: every map asset is redrawn at **twice the tile**, 36×36 (the Brute 48×48, materials 18×18), so 2× zoom shows the art pixel for pixel, 4× doubles it, and 1× is a clean half-size (bilinear at exactly half). Zoom steps become 1×, 2× and 4×, and the window scales by whole numbers. Floors and Solid tops come from seamless 8×8-tile atlases; Solid tiles join by quarter-tile edges, with a lit lip where open ground lies north, west or east, a wall face where it lies south, and a soft shadow cast on the Floor below and to the east. Grunts have eight looks and Brutes three (skin, clothes, headgear, weapon); each Hero class has three (skin, hair, colours, heraldry). A goblin or Hero keeps the look its index picks. The art is authored in Aseprite; sources and the generator that drew the first pass are in `tools/prototypes/art-36/`. See [ADR 0007](../adr/0007-art-at-twice-the-tile.md). This supersedes the 32×32 sprite and tile size above; the 18-pixel tile, the sim and every rule are unchanged.
- [x] Long-term visual progression: the control-room reference depicts a **mid-to-late-game society**. Starting goblins are rough versions of those inhabitants. With time, blessings of knowledge let them develop a society on top of the chaos; their clothing, tools and surroundings should express that growth while retaining their goblin identity. The first reference-led starting Grunt wears a ragged tunic and rope belt, with bare feet. The source and gameplay rules of knowledge blessings are proposed in [the Ages](AGES.md); this direction does not add a progression or magic system to the prototype.
- [x] Third visual pass, requested by Theo on 2026-12-15: gritty, muted and grown-up. The control-room reference sets the subject (a warren of goblins at work, walled Rooms, a dark wood above) but not its cosiness. A first, cute attempt with round heads and shiny eyes was rejected outright: **this is not a game for kids and must never be mistaken for one.**
  - **Goblins are goblins.** Hunched, long-eared, long-armed and underfed, in three-quarter view, with small sunken eyes and bad teeth. They are engaging because each is somebody, not because they are sweet. The five starting Grunts all differ: a digger in a cowl with a pick, one with a torn ear, a milky eye and a cleaver, one with a bound head and a hooked knife, an old one in an iron kettle helm leaning on a staff, and one in half a stolen mail shirt. The three Brutes are walls of meat with a nailed club, a butcher's hook, and somebody's door. Heroes are upright, armoured and tired, and stand a head taller than the goblins.
  - **Bodies stand on their tile** and rise over the one behind, instead of filling a square.
  - **A Room is one area.** Painted tiles of the same Room join into one yard, pit, bed or floor with a border round the whole of it and a few props placed irregularly. This replaces the first building pass's fixture on every tile, which repeated. Pile counts stay on each tile.
  - **Ground and stock are weathered.** Every Room floor, border, prop and material is worn, stained and low in colour, and darker than the bodies on it.
  - **Scenery** surrounds the Surface with an old, dark, half-dead wood in mist and scatters dead weeds and bones on its ground. It is presentation only and never misleads: nothing tall stands on a walkable tile, and trees cannot be felled until Wood exists.
  - **The HUD** gets its first polish: charcoal and worn iron frames, bone-coloured text, dim amber for what is picked, keycaps, portraits. It is a base to grow from, not the final interface. *Replaced by the next entry.*
  - **The HUD hangs over the map (#119):** Theo approved [a mock](mocks/119-hud-mock.png) of a HUD that looks like part of the game and not like a program, and [this is it built](mocks/119-hud-built.png). The map fills the window and the pieces hang over it: a cloth banner and wooden tags for the Warren summary, a sign on chains for the pause cue and the Party's news, an iron plate for the clock, Pause and Speed, a cut-away shaft for the levels, a wooden board for the Inspector and a belt of slots for the Tools. Pixel lettering throughout, blackletter only for names. Every readout and control of the old HUD is still there. The clock reads as a Day of 2,400 ticks, with the tick beside it; the sim knows nothing of Days. Later Ages can remake the same pieces in their own materials, as the mock's steel belt shows.
  - Sources and generators are in `tools/prototypes/goblin-town/`. The art scale, tile and zoom of the second pass are unchanged.
