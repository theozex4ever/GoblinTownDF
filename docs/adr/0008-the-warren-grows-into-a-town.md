# ADR 0008: The warren grows into a town

**Status:** Accepted as a direction · 2026-12-15, extended 2026-12-27 · Reopens four lines the GDD had closed through 1.0. The design is still to be shaped: see [The Ages](../design/AGES.md). The sim is untouched.

## Context

The GDD described a warren that stays a warren: six resources, no wood, no water, no technology, with its scope lists closed through 1.0. The control-room reference was already named as a mid-to-late-game society, but nothing said how goblins get there. Theo has now said that this picture is what the game should become, by way of a crystal, Ages, research, wood and, later, boats.

## Decision

- The run progresses through **Ages**, from the burrow to the town in the reference. A crystal found by digging begins it.
- This reopens, for later Ages only, four closed lines: wood as a resource, water tiles, food beyond Grub, and technology.
- The later Ages have **real machines**, in blues and blue-greys, not goblin imitations of them. *(2026-12-27)*
- **The goblins' looks grow with the Ages**, from the monsters of the Burrow to upright, intelligent, better-looking goblins, some in armour. Never cute, and always recognisably goblins. *(2026-12-27)*
- Learning happens through Jobs, Rooms and materials in the warren. A tech-tree screen stays rejected, and so do magic systems.
- Nothing of it enters the sim before it is shaped and ticketed. Until then new art and UI are made **so that they can grow that way**: the reference sets the palette, the shapes and the panels.
- What is not yet a rule is drawn only where it cannot mislead. Trees stand outside the map's edge until Wood exists.

## Consequences

- P5 and P6 are unchanged. Where the Ages sit relative to A1–A5 is open; right after the P6 go/no-go is the recommendation.
- The sim's materials, Rooms and tile kinds will grow in number. New code should read them from tables rather than assume five materials or three levels.
- Goblins will need a Look per Age as well as per index: five sets where there is one now. That is the largest art cost in the plan, so one goblin is drawn through every Age and approved before any set is made.
- The biggest risk in the GDD, scope, gets bigger. Each Age must be a playable slice with its own fun question, and a failed one stops the next.
