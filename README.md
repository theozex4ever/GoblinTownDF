# A Thousand Goblins Deep

A top-down, z-level goblin colony sim inspired by Dwarf Fortress. Dig a warren, steal what you need, and survive the heroes who come to clean you out.

The economy is small. The goblins have needs, grudges, and opinions. The aim is a colony sim where stories come from the inhabitants: a hungry Grunt picking a fight, a Sneak stealing the Boss's shinies, or a forgotten trap saving the warren.

Built solo in Godot 4 and C#, with affectionate, Pratchett-inspired comedy.

## The game

The planned core loop is **dig → haul loot to piles → feed and grog the goblins → defend the warren → record the legends → dig deeper**.

- **Build downward.** Carve tunnels and rooms across z-levels, from surface dirt to stone, ore, and the hazards of the Deep. Your layout becomes your defence.
- **Keep the horde fed.** Manage six resources with short production chains. Raiding and scavenging supply the warren, but stolen loot brings angrier neighbours and stronger invasions.
- **Manage goblin chaos.** Grub, Grog, and Sleep keep goblins working. Unmet needs and grudges lead to shirking, fights, theft, and fires. The Boss holds things together for as long as their authority lasts.
- **Be the dungeon.** Heroes arrive looking for shinies and the Boss. Meet them with traps, chokepoints, and Brutes.
- **Leave a legend.** Deaths, raids, invasions, and disasters become a chronicle of the warren, complete with grand claims and undermining footnotes.
- **Grow through the Ages.** Planned: a crystal found by digging teaches goblins to cook, build and, in time, run real machines. They start as monsters and end as clever, armoured townsfolk ([The Ages](docs/design/AGES.md)).

Goblins are earnest underdogs who take absurd traditions seriously. Failure should have consequences—and leave you with a story worth sharing.

## Development status

> [!NOTE]
> **Early prototype, drawn in pixel art.** P1 to P5 have been played and logged. P3, P4 and P5 each passed their fun checks with five yeses out of five. The P5 follow-up starts with the invasion and survival balance experiment.

The first prototype asks one question: **is it fun to dig a warren and watch goblins mess it up?** It grows through six playable milestones, each tested for fun before new gameplay systems. The art has had three passes on the way.

| | Milestone | Adds | Status |
|:-:|---|---|---|
| ✅ | **P1 — Map and digging** | Designate tunnels and stairs; one goblin digs them out | [Played](docs/playtests/2026-10-30-P1.md) |
| ✅ | **P2 — Hauling and piles** | Goblins carry dug material to Piles | [Played](docs/playtests/2026-10-31-P2.md) |
| ✅ | **P3 — Needs** | Food, drink, sleep, Fungus farming and a Brewery | [Played, 5/5 yes](docs/playtests/2026-11-06-P3.md) |
| ✅ | **P4 — Chaos** | Unmet needs lead to shirking, fights and theft | [Played, 5/5 yes](docs/playtests/2026-11-21-P4.md) |
| ✅ | **P5 — One invasion** | Three Heroes, one trap type, and Brutes fighting back | [Played, 5/5 yes](docs/playtests/2026-12-29-P5.md) |
| ⬜ | **P6 — Legends** | A running event log of deaths, invasions and chaos | Planned |

See the [game design document](docs/design/GDD.md) for the full design and playtest questions.

### What's in the build

A **32×32 map** across **three z-levels**. **Five Grunts and two Brutes** start together on the surface beside 14 loose Grub and 7 loose Grog. Posted Brutes patrol while Grunts take civilian Jobs. When Heroes come, Brutes go after them (see **Heroes** below).

| | System | What the Grunts do |
|:-:|---|---|
| ⛏️ | **Digging** | Dig the tunnels and stairs you designate |
| 📦 | **Hauling** | Carry what they dig to Piles, and wander when idle |
| 🍖 | **Needs** | Eat, drink and sleep when their Grub, Grog or Sleep meter runs low |
| 🌱 | **Grub Pit** | Tend it to grow Grub |
| 🍄 | **Fungus Farm** | Tend it to grow Fungus, below the surface only |
| 🍺 | **Brewery** | Brew Fungus into Grog |
| 💤 | **Sleeping Heap** | Sleep there, faster than on the bare floor |
| 😤 | **Chaos** | Build up from neglect, then shirk, fight or steal |
| ⚔️ | **Invasion** | Flee from Heroes, while the Brutes go after them |
| 🪤 | **Spikes** | Fetch a Stone and set the trap you marked |

<details>
<summary><strong>How Needs work</strong></summary>

<br>

Each Grunt has three meters: **Grub**, **Grog** and **Sleep**.

- **Craving.** When a meter falls below 30, the Grunt drops its work and anything it carries. It goes to eat or drink the nearest unit it can reach, or to sleep.
- **Priority.** The lowest meter goes first. A tie goes Grub, then Grog, then Sleep.
- **Stuck carrying.** A Grunt holding a unit with no Pile to take it waits, still carrying. Its Grog drains at the ordinary rate, but waiting raises its Chaos (below), and a Grog Craving still makes it drop the unit and go for a drink.
- **Sleeping.** A Grunt sleeps until its Sleep meter is full. Hunger and thirst do not wake it.

| Meter at 0 | Effect |
|---|---|
| Grub | **Starving:** moves at half speed |
| Grog | No slowdown, but Chaos keeps rising |
| Sleep | **Collapses** and sleeps where it stands |

</details>

<details>
<summary><strong>How Chaos works</strong></summary>

<br>

Each Grunt has a **Chaos** meter from 0 to 100, starting at 0. Neglect raises it, contentment lowers it, and a high enough meter makes a Grunt walk off the job.

| What happens | Chaos |
|---|---|
| Every 10 ticks, for each Need below 30, even when supply is within reach | +1 |
| Every 20 ticks a Grunt stands waiting for a Pile to take its unit | +1 more |
| Another Grunt eats or drinks the unit a hauler was walking to fetch | +15, once |
| Every 10 ticks with every Need at 30 or more, and no unit left waiting | −1 |

The Need a Grunt is eating, drinking or sleeping to restore adds nothing while it does, but any other low Need still does, even in its sleep. A meal does not clear Chaos; it only stops it growing. Painting a Pile over a claimed unit, or another hauler collecting it, annoys nobody.

- **Shirking.** From 70 Chaos, a Grunt with no cooldown abandons its Job and loafs where it stands for 100 ticks, taking no work and not wandering. A Craving it can satisfy, Collapse and sleep all come first. A dig keeps its progress, a Tend or a Brew loses it, and a unit it carries is put down by the same rules as for a Craving. With nowhere legal to put the unit it holds on to it and tries again.
- **Finishing.** A full 100 ticks of shirking removes 40 Chaos. A Craving it can meet, or Collapse, ends the shirk early for no relief, and it does not resume. Either way the Grunt then waits 300 ticks before it can act out again, though its Chaos can keep rising. Starving does not lengthen any of this.
- **Seeing it.** A shirking Grunt wears a lilac ring and a lilac band across its body, and the Inspector shows its Chaos beside its Needs.
- **Fighting.** At 70 Chaos with no cooldown, a Grunt chooses equally among the behaviours available: shirking, fighting when an eligible Grunt is reachable, and theft when supplies and a private destination are available. With neither a fight nor a theft available, it simply shirks. A fight picks the nearest reachable Grunt, ties to the lower number, and skips anyone asleep, meeting a Need, acting out, in a cooldown, or holding a unit with nowhere legal to put it. The instigator stomps after its target for up to 100 ticks while the target carries on working; on contact, the same tile or a side-on neighbour, the target is rechecked, and if it is still fair game it abandons its work as a shirker would. The two scuffle for 30 ticks: the victim gains 15 Chaos, once, and nobody is hurt. A scuffle that runs its course takes 40 Chaos off the instigator alone, then both sit out 100 ticks of recovery and start their 300-tick cooldown together. A Craving it can meet, or Collapse, in either Grunt ends the scuffle for both with no relief and no recovery, though the victim keeps its 15; a Need can also end recovery early without restarting the cooldown. A pursuit that times out, loses its path or finds its target gone ends with the instigator's cooldown and nobody else's. Starving slows only the pursuer's walk.
- **Seeing a fight.** An orange ring marks a Grunt chasing, scuffling or being scuffled, with an orange cross over the two scuffling; a duller ring marks the recovery. The Inspector names the other Grunt in each one's Task, and the Need pip and any carried resource still show.

- **Event icons.** When a shirk begins, a scuffle starts, a thief picks up its unit, another goblin's meal eats a Haul, a Hero hits it or it dies, a small icon appears over the goblin for three seconds of unpaused real time, so it lasts as long at 4× as at 1× and holds still while paused. A goblin has at most one icon, a newer one replacing the older; a dead goblin's one icon stays briefly over the tile where it fell, and hovering that tile reads its last words; goblins sharing a tile show theirs side by side. An icon sits above its goblin, or below, beside or at a corner of it, never over or right alongside another goblin, and with each icon clearly nearer its own goblin than any other (by at least 3 px); with no such room it shows on the goblin's own body, where icons sharing a tile overlap to stay within it. It follows its goblin and is shown only while you view that goblin's level; changing level hides it, it keeps ticking down, and it is back if you return before its time is up. While it lasts, the Inspector gives the goblin's line in that goblin's block, under a caption naming a scuffle's other goblin or the stolen supply. It is only presentation: nothing is logged or saved, and every marker works as before once it has gone ([playtest record](docs/playtests/2026-11-21-P4.md) for why the P4 chat bubbles became icons).

**Try it: neglect, then recover.** Start the game, give no orders and press <kbd>4</kbd>. The starting Grub and Grog are eaten once; when the Needs run low again with nothing left, Chaos climbs on the Inspector's bars, and around tick 3000 the first Grunt loafs under a lilac ring and band. Then fix it as a player would: paint a Pile, a Grub Pit and a Brewery, dig stairs down and paint a Fungus Farm below, paint a Heap. Once the Grunts eat, drink and sleep again, Chaos drains away and the shirking stops. For a storage blockage instead, paint a one-tile Pile, dig a large area so it fills, and watch the Grunts left holding dirt; painting more Pile ends their wait.

</details>

<details>
<summary><strong>How Rooms work</strong></summary>

<br>

| Room | Where | Work | Output |
|---|---|---|---|
| 🌱 **Grub Pit** | Any floor | One Grunt tends a tile for 20 ticks | 3 Grub, one every 400 ticks |
| 🍄 **Fungus Farm** | z1 or deeper | One Grunt tends a tile for 20 ticks | 1 Fungus, 600 ticks later. Nobody eats it. |
| 🍺 **Brewery** | Any floor | One brewer per tile works 1 Fungus for 20 ticks | 1 Grog, loose on the tile |
| 💤 **Sleeping Heap** | Any floor | One sleeping Grunt per tile; awake Grunts may share it | +1 Sleep per 5 ticks (bare floor: +1 per 10) |

All produce lies loose until the Grunts haul it to a Pile. A sleepy Grunt walks to the nearest Heap it can reach, or lies down on the floor if none is in reach.

**Brewing in detail.** A brewer takes one Fungus, from a Pile or off the floor, to a free Brewery tile. While no Pile has room for Grog, the Brew waits and its tile turns grey: a brewer at work stops where it is, holding its Fungus, and carries on from its progress when room appears. A Craving that interrupts a brewer loses the brew and drops the Fungus.

</details>

## Run locally

Use Godot's **.NET build** and the .NET 8 SDK. The Godot C# project currently uses `Godot.NET.Sdk/4.7.2`; [global.json](global.json) selects .NET SDK 8.0.400 or a later 8.0 feature band.

From the repository root, with `dotnet` and `godot-mono` on your `PATH`:

```bash
godot-mono --headless --path game --build-solutions --quit
godot-mono --path game
```

You can also open `game/project.godot` in the Godot .NET editor and build and run it there.

### Record and replay a run

The game writes every run down as it is played: the seed and each order you gave, in `user://runs` (on Linux `~/.local/share/godot/app_userdata/A Thousand Goblins Deep/runs`). The console prints the file's name. The same rules always play a run back exactly.

```bash
godot-mono --path game -- --seed=123        # start from a chosen seed
godot-mono --path game -- --replay=last     # watch the newest recorded run again
godot-mono --path game -- --replay=FILE     # watch any recorded run
```

A replay gives its own orders; speed, pause and the view stay yours. When it ends the warren is paused and handed to you. If the rules have changed since the run was recorded, the console says from which tick it was no longer the same run.

### Controls

| Key | Action |
|---|---|
| <kbd>Space</kbd> | Pause (the hanging sign says so, at any zoom) |
| <kbd>1</kbd> <kbd>2</kbd> <kbd>4</kbd> | Set speed |
| <kbd>,</kbd> <kbd>.</kbd> | Move up / down a z-level |
| Mouse wheel over the map | Zoom towards / away from the pointer, from 1× to 4× |
| Middle-drag | Pan the map. The view opens at 2× on your goblins |
| <kbd>Home</kbd> or the map slot | Reset zoom and pan to show the whole map |
| The **?** slot | Hang up, or take down, the board saying what the map's colours mean |
| <kbd>I</kbd> | Summon the Party of Heroes at once, for playtests. One Party per run. |
| <kbd>Shift</kbd> + mouse wheel over a tile | Scroll that tile's Inspector list |
| Click a tile with no Tool picked | Pin the Inspector so the pointer can move to its scrollbar. Click the tile again to release it |
| <kbd>Shift</kbd> + click a goblin's tile with no Tool picked | Inspect an individual. Repeat to cycle through a crowd |
| <kbd>L</kbd> | Toggle camera following for the selected goblin, including across levels |
| <kbd>M</kbd> or **Audio** | Master, music, ambience and effects volume. Settings are saved locally |
| <kbd>Esc</kbd> | Clear the Inspector pin, the selected goblin, the Tool and any active drag |

Pick a tool, then **click a tile or left-drag a rectangle** to designate it or paint a Room on its Floor tiles. **Right-drag removes** what the active tool makes. With no tool picked, right-drag cancels designations.

| Key | Tool | Right-drag removes… |
|---|---|---|
| <kbd>D</kbd> | Dig | Dig designations |
| <kbd>S</kbd> | Dig stairs | Stair designations. Digging stairs through a Room clears it. |
| <kbd>P</kbd> | Pile | Piles. Their stock stays as loose items. |
| <kbd>G</kbd> | Grub Pit | Grub Pits. Grub not yet spawned is lost. |
| <kbd>F</kbd> | Fungus Farm | Farms. Fungus still growing is lost. Painting skips the Surface. |
| <kbd>B</kbd> | Brewery | Breweries. A brewer on one carries its Fungus to a Pile. |
| <kbd>H</kbd> | Sleeping Heap | Heaps. A sleeper on one carries on at the floor rate. |
| <kbd>T</kbd> | Trap | Spikes. An armed one leaves its Stone behind. |
| <kbd>U</kbd> | Guard | Guard Posts. Removing a post releases its Brute to civilian work after reassignment. |

A tile holds one Room, so painting skips a tile that already holds a different one. A Spike and a Room never share a tile.

### Reading the map

**Goblins.** Hunched, underfed and each somebody: Grunts come in five looks and Brutes in three, picked by the goblin's index, and a Brute stands taller and broader. Each has one still picture; they do not turn or move their legs yet. Carried materials and Need, Sleep and Chaos markers draw over them, and goblins one level away show as faint markers. The mouse wheel zooms the map to 1×, 2× or 4×. The map fills the window, the HUD hangs over it, and zoom and pan carry across level changes.

**Heroes.** <kbd>I</kbd> brings a Party: a Knight, a Rogue and a Cleric walk in from one edge of the Surface, picked by the seed. They walk at goblin speed through your open tunnels and stairs and never dig. The Knight goes to the nearest goblin that is not running from him (a Starving one is too slow to count as running), the Rogue to the Pile holding the most Grub plus Grog, and the Cleric after the most-hurt Hero, or the Knight while none is hurt; it does not follow a Hero whose Nerve has broken. A Hero with no goal in reach waits. After 1,500 ticks they walk back to their edge and leave. A bar over a Hero shows Health below full, and a Downed Hero lies flat where it fell. Hover shows class, goal and Health. A Hero still up hits a goblin on its own tile or one beside it, at once and then every 10 ticks: the Knight for 4 Health, the Rogue for 2, the Cleric for 1. A hit Grunt flees, keeping what it carries; a hit Brute drops what it was doing and then carries on as usual. A hit goblin does not heal while a Hero is next to it, and dies at 0 Health. While a Hero it can reach is in the warren, a Brute drops its work, stomps to the nearest one and hits it for 3 every 10 ticks, without fleeing; Cravings wait, though a Brute out of Sleep still collapses. Hover a Brute to see which Hero it is after. A Hero at 0 Health is Downed.

**Fleeing.** A Grunt with a Hero within 5 tiles on its level drops its Job, keeps what it carries and runs, until no Hero is within 8. It then stands and catches its breath for 50 ticks before it goes back to work. With no step that gets it farther away it is cornered: it stays put and hits a Hero beside it for 1 every 10 ticks. It runs onto an armed Spike only when no other step gets it away.

**Guard Posts.** The starting two posts each have a Brute. Paint more on walkable tiles to train more Brutes, or erase posts to release them. After 100 ticks, reachable posts are assigned to eligible goblins in index order. A battle or a goblin still meeting a Need can delay its reassignment. Posted Brutes patrol around their tiles between Needs and fights. The Warren summary shows the number of Brutes and requested posts.

**The arrival.** The Party also comes on its own, once per run. A warning hangs on the sign at the top of the screen the first time your Piles hold 100 units of Grub plus Grog, or at tick 11,400 if they never do, and the Party arrives 600 ticks later, however the stores fare meanwhile. The sign stays up while any Hero is on its feet in the warren, and the Speed drops to 1×; the game does not pause and the view does not move. A summoned Party counts as the run's one Party.

**Nerve.** Each Hero arrives with 100 Nerve and never gets any back. A fallen ally costs every other Hero all 100, stepping on a Spike costs 30, and being outnumbered (more goblins than Heroes within 3 tiles) costs 1 every 2 ticks. A Cleric still on its feet halves all of these within 5 tiles of itself, and every 20 ticks heals 3 Health to the most-hurt Hero within 3 tiles, so it is the one to kill first. At 0 Nerve a Hero flees to the Party's edge alone, ringed and sweating, and is gone; a fleeing Rogue takes its sack with it. Hover shows Nerve.

**Spikes.** <kbd>T</kbd> picks the Trap tool, which marks Floor for Spikes; anything loose on it is hauled off first, and the Inspector says why a tile will not take one. A goblin fetches one Stone from a Pile and sets it on the tile; with none to hand the Spike waits, greyed. A Hero always springs an armed Spike on entry. A goblin does so once per 1,000 entries on average, using the run’s seeded randomness. A Spike deals 9 damage and another Stone re-arms it. Goblins walk round an armed Spike unless there is no other way, and will not wander onto one. Heroes walk straight over. Right-drag with the tool removes Spikes, leaving an armed one's Stone on the floor.

**After an invasion.** The sign tallies goblins lost, Heroes Downed or Routed and what the Rogue carried off or spilled. Fallen goblins leave a marker until a survivor reaches the tile and clears it. Downed Heroes stay where they fell.

**Audio.** The Surface and the underground have different ambience, and the game plays an original score, *Lanterns Under Earth*. Digging, Spikes, combat, an arrival and clearing a body each have a sound.

**Terrain.** The Surface is filthy earth with an old, dark wood round the map; underground, packed-earth and slate Floors are lighter than the Solid dirt and stone round them. Dug walls join up, with a lit lip, a wall face and a shadow on the Floor. Stairs show ladder rungs on both levels, and Open air is dark. The wood and the weeds are only scenery: they block nothing.

**Rooms.** Each connected patch of a Room is drawn as one area, with its own ground, one border round the whole and a few props: racks for Piles, clay-rimmed pits for Grub, log-edged beds for Fungus, vats for the Brewery, straw for the Heap. Matching icons appear on the Room tools. Pits and Farms are drawn empty; the Grub and Fungus you see on them is really there. A Brewery with no Pile room for its Grog turns grey. Right-drag removes the artwork with the Room.

**Resources.** Earth clods, slate rocks, pink Grub, purple Fungus and teal Grog jugs look the same loose, carried, beside Pile counts, in the Inspector and in the Warren summary. A loose item waiting for storage turns grey. In a very crowded tile, a carried unit shrinks to a dot of its colour.

**Piles.** Each Pile tile holds up to 30 units of each material. Goblins carry to the nearest Pile with room, or wait holding the unit until one appears. Painting skips any tile holding more than 30 of a material. A Pile tile draws two material icons and counts: a full material first (highlighted), then the largest. Counts keep their material colours.

**Inspector.** The board at the bottom left shows what is under the cursor, and shrinks to a plank when nothing is: over goblins, one block for each goblin on the tile in order, with its name and Role, its Task, the words of its Event icon while that shows, its Grub, Grog and Sleep meters as ten pips each with the Craving threshold marked, and its Chaos with the acting-out threshold marked (a crowd taller than the board scrolls inside it, by Shift + mouse wheel over the tile, or over the board itself, or by its scrollbar; Inspector scrolling keeps the camera in place); over a Pile tile, every count; over any other tile, what it is, what is marked on it and what lies loose there.

**The rest of the HUD.** The **Warren summary** hangs at the top left: a banner with how many goblins live and how many are working, idle, craving and asleep, then one tag per material with what is stored on Piles and, smaller, what lies loose (`+14`). Grub and Grog turn red when there are fewer units than goblins. The iron plate at the top right holds the Day, the exact tick, Pause and Speed; a **Day** is 2,400 ticks and only the HUD counts it. Under it the shaft shows which level you are on, and its two keys move up and down. The **Tool belt** runs along the foot of the screen, with a note over it saying what the picked Tool does.

| You see | It means |
|---|---|
| Pink pip | Craving Grub |
| Teal pip | Craving Grog |
| Blue pip | Craving Sleep (with several Cravings, the lowest meter's colour shows) |
| "zzz" | Sleeping |
| Yellow goblin | Starving |
| Lilac ring and band | Shirking |
| Orange ring (crossed while scuffling) | Pursuing, scuffling or being scuffled |
| Pale blue ring and "!" | A Grunt fleeing a Hero |
| Pink ring and "!!" | A cornered Grunt, hitting back |
| Dull orange ring | Recovering from a scuffle |
| Small cream badge over a Hero, three seconds | It was hit (cracked shield), Downed (sword in the ground), its Nerve broke (arrow for the exit), it was healed (plus) or it took loot (sack) |
| Small cream badge over a goblin, three seconds | Something has just happened to it: it started shirking (lilac ⊘), started a scuffle (orange starburst), picked up stolen supplies (crimson mask), or had its Haul eaten (grey crossed box). Hover the goblin while it shows to read its line. |
| Grey Brewery | Its Brews wait for room to put the Grog |
| Faint spikes in a yellow outline | A Spike marked, waiting to be built |
| Grey spikes in a grey outline | A Spike waiting for Stone on a Pile |
| White spikes | Armed |
| Low red stubs | Sprung, waiting to be re-armed |
| Blue badge on a tile, three seconds | A Spike has just gone off there |

### Saves

Saves hold the whole simulation state as JSON. The loader rejects saves with a missing or different `RulesVersion` and reports the version it expects. This includes all saves from before versioning. There is no migration or player-facing save or load yet.

Bump `RulesVersion` in [SimJson.cs](sim/src/SimJson.cs) whenever the save layout or simulation rules change, including balance changes. Run log fingerprints are independent of this number.

## Development

The simulation is a pure C# library that runs without Godot. Godot renders the world and sends player commands to it. Fixed ticks and a seeded random number generator keep runs reproducible.

- [`sim/src/`](sim/src/) — simulation state and logic.
- [`sim/tests/`](sim/tests/) — headless simulation tests using xUnit.
- [`game/`](game/) — Godot rendering, input, and UI.
- [`game/art/`](game/art/README.md) — runtime sprite sizes, draw order, provenance and art validation.
- [`docs/design/GDD.md`](docs/design/GDD.md) — game design and prototype milestones.
- [`docs/GLOSSARY.md`](docs/GLOSSARY.md) — game and simulation vocabulary.
- [`docs/adr/`](docs/adr/) — architecture decisions.
- [`docs/playtests/`](docs/playtests/) — playtest records.

Run the simulation tests with:

```bash
dotnet test sim/tests
```

For the full local check—simulation tests, Godot C# build, a headless boot that checks for console errors, and selection input checks, Event icon checks, replay checks, render checks, Inspector layout checks, Health checks, Hero checks and Spike checks—run:

```bash
bash tools/check.sh
```

If your Godot executable has another name or location, set `GODOT_PATH` when running the check script.

Rendered checks need a display; under `--headless` their pixel scenarios are skipped, not passed. Set `GOBLINTOWN_CAPTURE_DIR` to save captures, and see the [visual-pass evidence](docs/evidence/pixel-art-pass/README.md) for before/after images and the checked commands.

### Linux playtest build

With Godot 4.7.2 .NET and its Linux export templates installed, run `PLAYTEST_BUILDS="$HOME/builds" bash tools/build_playtest.sh` to make a local build. Set `GODOT_PATH` as for the checks above. The script checks the Jersey and Jacquard licences inside the exported pack against the source files and boots the game headlessly before making the build available. Run the resulting directory’s `start.sh` to play.

Omitting `PLAYTEST_BUILDS` writes to the Workshop build directory at `/media/Games/GameDev/Godot`, where the hub picks up the latest build.
