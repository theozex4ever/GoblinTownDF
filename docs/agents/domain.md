# Domain Docs

How the engineering skills should consume this repo's domain documentation when exploring the codebase.

## Before exploring, read these

- **`docs/GLOSSARY.md`**: this repo keeps its glossary under `docs/`, not at the repo root.
- **`docs/adr/`**: read ADRs that touch the area you're about to work in.

If any of these files don't exist, **proceed silently**. Don't flag their absence; don't suggest creating them upfront. The `/domain-modeling` skill (reached via `/grill-with-docs` and `/improve-codebase-architecture`) creates them lazily when terms or decisions actually get resolved.

## File structure

This repo is single-context:

```
/
├── docs/
│   ├── GLOSSARY.md
│   └── adr/
│       ├── 0001-headless-sim.md
│       ├── 0002-data-oriented-goblins.md
│       ├── 0003-determinism.md
│       ├── 0004-derived-state-is-rebuilt-on-load.md
│       ├── 0005-goblin-indices-are-never-reused.md
│       └── 0006-heroes-have-their-own-arrays.md
├── sim/
└── game/
```

## Use the glossary's vocabulary

When your output names a domain concept (in an issue title, a refactor proposal, a hypothesis, a test name), use the term as defined in `docs/GLOSSARY.md`. Don't drift to synonyms the glossary explicitly avoids.

If the concept you need isn't in the glossary yet, add it there before using it (see `AGENTS.md`).

## Flag ADR conflicts

If your output contradicts an existing ADR, surface it explicitly rather than silently overriding:

> _Contradicts ADR-0001 (headless C# sim), but worth reopening because…_
