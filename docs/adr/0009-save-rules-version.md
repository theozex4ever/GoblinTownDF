# ADR 0009: Saves identify their simulation rules

**Status:** Accepted · 2026-12-29 · Extends [ADR 0003](0003-determinism.md) and [ADR 0004](0004-derived-state-is-rebuilt-on-load.md).

## Context

A balance change can alter the next tick without changing a single field in a save. Checking the shape of the saved state alone cannot detect that change.

## Decision

`SimJson` writes an integer `RulesVersion` alongside the state fields. Bump it when the save layout or simulation rules change, including balance changes. Reject a missing, malformed or different version before loading the state. There is no migration.

## Consequences

Unversioned saves no longer load. Developers must bump the number deliberately. Keeping it outside `SimState` preserves the Run log fingerprint for the same simulation state.
