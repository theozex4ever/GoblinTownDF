# ADR 0005: A goblin's index is never reused within a run

**Status:** Accepted · 2026-12-12 · Refines [ADR 0002](0002-data-oriented-goblins.md): the index that addresses a goblin's arrays is also its identity.

## Context

From P5, goblins die, and from A1 they are born in Litters. Other state will point at goblins by index: Grudges, fight partners, Titles and Legend events. The name shown for a goblin is derived from its index in the Godot layer, not saved in the sim. If a dead goblin's slot went to a newborn, every one of those references would silently move to a different goblin. A Legend would name the wrong goblin, and a Grudge would land on a stranger.

## Decision

A goblin keeps its index from birth to the end of the run, and no other goblin ever gets that index. A dead goblin stays in the arrays as a tombstone: it is marked dead and every system skips it. Births append, and the arrays grow as needed. Legend events, Grudges and Titles store bare indices and never copy names.

## Considered options

- **Reuse slots, with a separate stable id or generation counter.** This keeps the arrays at the live population. But every reference would need an id-to-slot lookup and a staleness check, and the save format would carry both numbers. It is a lot of machinery for memory that doesn't matter at this scale.
- **Copy the name into every event and keep reusing slots.** This fixes Legends but not Grudges or fight partners. It also moves names into the sim.

## Consequences

- The arrays are sized by every goblin born in the run, not by the live population. Loops over goblins skip the dead, and a long run carries a few hundred tombstones at most.
- `SimState.MaxGoblins` stops being a fixed population cap. It becomes a capacity that grows with births, so the save format changes when deaths and births land; old saves are rejected, as before.
- Names stay a presentation function of the index, so a name never changes after a goblin dies.
