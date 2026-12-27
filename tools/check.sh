#!/usr/bin/env bash
# Runs the sim tests, builds the Godot C# project, and boots the game headless.
# Fails on any test failure, build error, or console error.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
export DOTNET_ROOT="${DOTNET_ROOT:-$HOME/.dotnet}"
export PATH="$DOTNET_ROOT:$PATH"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
GODOT="${GODOT_PATH:-godot-mono}"

echo "== sim tests"
dotnet test "$ROOT/sim/tests" --nologo -v q

echo "== godot build"
"$GODOT" --headless --path "$ROOT/game" --build-solutions --quit

echo "== godot headless boot"
OUT="$("$GODOT" --headless --path "$ROOT/game" --quit-after 3 2>&1)"
echo "$OUT"
if grep -qE "ERROR|SCRIPT ERROR|Unhandled exception" <<<"$OUT"; then
	echo "console errors found" >&2
	exit 1
fi

# Exercise the bridge with real Godot input events; the scene exits nonzero on a failed check.
echo "== selection input checks"
"$GODOT" --headless --path "$ROOT/game" res://tests/SelectionInputChecks.tscn

# Event icons: incidents to icons, lifetime, placement, the hover's words, timing through Main's _Process, and a run through Main against a bare run of the same seed.
echo "== event icon checks"
"$GODOT" --headless --path "$ROOT/game" res://tests/EventIconChecks.tscn

# Reads rendered pixels, so it opens a window when there is a display and skips itself when there is none. Windowed checks run without vsync:
# a desktop that throttles a hidden window would otherwise draw them at about one frame a second.
echo "== carry draw checks"
if [[ -n "${DISPLAY:-}${WAYLAND_DISPLAY:-}" ]]; then
	"$GODOT" --disable-vsync --path "$ROOT/game" res://tests/CarryDrawChecks.tscn
else
	"$GODOT" --headless --path "$ROOT/game" res://tests/CarryDrawChecks.tscn
fi

# A recorded run played back through the real Main, and the seed and replay arguments.
echo "== replay checks"
"$GODOT" --headless --path "$ROOT/game" res://tests/ReplayChecks.tscn

# Lays the real Main scene out at fixed viewport sizes and drives it with viewport input events; geometry needs no renderer.
echo "== inspector layout checks"
"$GODOT" --headless --path "$ROOT/game" res://tests/InspectorLayoutChecks.tscn

# Health and death as the player sees them: the summary, the Inspector, the Health bar and no sign of the dead. Pixel checks need a display.
echo "== health checks"
if [[ -n "${DISPLAY:-}${WAYLAND_DISPLAY:-}" ]]; then
	"$GODOT" --disable-vsync --path "$ROOT/game" res://tests/HealthChecks.tscn
else
	"$GODOT" --headless --path "$ROOT/game" res://tests/HealthChecks.tscn
fi

# The Heroes: the summon key, hover, Inspector entries and how the map draws them. Pixels need a display, as above.
echo "== hero checks"
if [[ -n "${DISPLAY:-}${WAYLAND_DISPLAY:-}" ]]; then
	"$GODOT" --disable-vsync --path "$ROOT/game" res://tests/HeroChecks.tscn
else
	"$GODOT" --headless --path "$ROOT/game" res://tests/HeroChecks.tscn
fi

# Spikes: the Trap Tool, the Inspector's words, the trap icon and how the map draws them. Pixels need a display, as above.
echo "== spike checks"
if [[ -n "${DISPLAY:-}${WAYLAND_DISPLAY:-}" ]]; then
	"$GODOT" --disable-vsync --path "$ROOT/game" res://tests/SpikeChecks.tscn
else
	"$GODOT" --headless --path "$ROOT/game" res://tests/SpikeChecks.tscn
fi

# Scenery: plants only on bare Surface ground, the surround only off the map and off the HUD, the sim untouched. Pixels need a display.
echo "== scenery checks"
if [[ -n "${DISPLAY:-}${WAYLAND_DISPLAY:-}" ]]; then
	"$GODOT" --disable-vsync --path "$ROOT/game" res://tests/SceneryChecks.tscn
else
	"$GODOT" --headless --path "$ROOT/game" res://tests/SceneryChecks.tscn
fi
