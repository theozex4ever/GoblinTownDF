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
