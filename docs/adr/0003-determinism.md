# ADR 0003: The sim is deterministic

**Status:** Accepted · 2026-10-19

## Context

Emergent bugs are hard to reproduce. Agents and tests need exact, repeatable outcomes.

## Decision

One seeded RNG for all randomness, fixed ticks, no wall-clock time in the sim, full state serialisable to JSON. A seed plus a command log replays a run exactly.

## Consequences

- Any bug report can be a save file plus a command log.
- Tests assert exact outcomes from a seed.
- Cost: discipline. Every random draw goes through the sim RNG.
- *(2026-12-27, #91)* The game keeps this promise by itself: `RunRecorder` writes the seed and every Command to a **Run log** as a run is played, and `RunReplay` plays it back. The log also holds a fingerprint of the state every 1,000 ticks, so a replay on changed rules says where it stopped being the same run. How fast a run was watched is not part of it.
