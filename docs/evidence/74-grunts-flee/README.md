# #74: Grunts flee Heroes

`1-knight-closing.png` and `2-scattered.png` were captured from the real Main scene, run through the Godot MCP server with no console errors. The server cannot send input, so a temporary, uncommitted scene sent Main the I key and saved the frames. The Party, the fleeing and the fighting are the game's own.

- `1-knight-closing.png` (tick 53): the Knight is within 5 tiles of the first Grunts, which now show the ring and "!".
- `2-scattered.png` (tick 74): four Grunts have run north and share one tile, so they read as one goblin. A Brute is left with the Knight.
- `fleeing.png`, `cornered.png`: the Hero pixel checks' fleeing and cornered marks.
