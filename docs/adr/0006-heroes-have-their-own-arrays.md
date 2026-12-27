# ADR 0006: Heroes live in their own arrays

**Status:** Accepted · 2026-12-13 · Extends [ADR 0002](0002-data-oriented-goblins.md) to a second kind of actor, and applies [ADR 0005](0005-goblin-indices-are-never-reused.md)'s identity rule to it.

## Context

P5 brings the first actors that are not goblins: a party of Heroes. A Hero walks, fights, has Health and Nerve, and the Rogue carries a sack. It has no Needs, no Chaos and no Role, and it never claims a Job. Every goblin system (Needs, Chaos, the job list, the Warren summary) loops over the goblin arrays. Goblin slots are also the population that Litters and the Fall will count from A1 on.

## Decision

Heroes get their own flat arrays in `SimState`, beside the goblin arrays: tile, class, Health, Nerve, sack contents, state and timers. A Hero is identified by its index in those arrays. Like a goblin's, the index is never reused in a run: a downed Hero stays as a tombstone, and the arrays grow as parties arrive. Anything that refers to a Hero (a target, a Legend event, later a Trophy) stores that index. Combat and Nerve are the only systems that read both sets of arrays.

## Considered options

- **Put Heroes in the goblin arrays, with a Hero Role.** Pathfinding, movement and the save format would come for free. But every goblin system would need an "is a Hero" check, Heroes would take goblin slots, and the population counts would have to subtract them. A missed check means a Knight getting thirsty or claiming a Haul.
- **A general actor table with a kind field.** This is the same problem one level up. It is worth revisiting only if a third kind of actor arrives that shares most of its fields with one of these two.

## Consequences

- The save format gains the Hero arrays; old saves are rejected, as before.
- Movement and fighting code used by both kinds take a tile and a few numbers, not a goblin index, so they can be shared without knowing which kind is moving.
- A goblin's index and a Hero's index are separate number spaces. A reference that can point at either (who hit whom, who killed whom) stores the kind with the index.

## What P5 added

Recorded 2026-12-27, once P5 was built. The decision held: every field below is a flat array indexed by Hero or by goblin, and nothing needed an "is a Hero" check in a goblin system.

- **Per Hero:** `HeroTile`, `HeroClass`, `HeroHealth`, `HeroState`, `HeroNerve`, the sack (`HeroSackGrog`, `HeroSackGrub`) and the timers `HeroStepTicks`, `HeroHitTicks`, `HeroLootTicks` and `HeroHealTicks`.
- **Per Party:** `PartyEdge`, `PartyWarningTick` and `PartyArrivalTick` are single values, because P5 has one Party per run. A second Party has to turn them into arrays, or give each Hero its Party.
- **Per goblin:** `GoblinHitTicks`, and `GoblinHeroTarget`, the Hero an Attacking Brute is after. It only ever names a Hero, so the array says the kind and none is stored with the index.
- **Who reads both sets:** `CombatSystem` and `NerveSystem`, as decided, and two more that need to know how near a Hero is: fleeing (`FleeRules`, `JobSystem.Flee.cs`) and the Brutes' attack (`JobSystem.Brutes.cs`). The Knight's walk reads goblin tiles for his goal. Goblin healing asks `CombatSystem` whether an enemy is in reach. None of them changes the other kind except through a Hit.
- **Events name the kind in their type.** `GoblinHit(Goblin, Hero)` and `HeroHit(Hero, Goblin)` are separate events, so no event carries a kind beside an index. P6's Legends can rely on that.
