#!/usr/bin/env bash
# Runs the sim tests, builds the Godot C# project, boots the game, and runs every Godot check scene.
# Fails on any test failure, build error, or console error, and prints the output of whatever failed.
# The checks do not depend on each other, so they run side by side.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
export DOTNET_ROOT="${DOTNET_ROOT:-$HOME/.dotnet}"
export PATH="$DOTNET_ROOT:$PATH"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
GODOT="${GODOT_PATH:-godot-mono}"

LOGS="$(mktemp -d)"
trap 'rm -rf "$LOGS"' EXIT
NAMES=()
PIDS=()

# start NAME COMMAND...: runs the command in the background with its output in a file.
start() {
	local name="$1"
	shift
	"$@" >"$LOGS/$name" 2>&1 &
	NAMES+=("$name")
	PIDS+=($!)
}

boot() {
	local out
	out="$("$GODOT" --headless --path "$ROOT/game" --quit-after 3 2>&1)" || { echo "$out"; return 1; }
	echo "$out"
	! grep -qE "ERROR|SCRIPT ERROR|Unhandled exception" <<<"$out"
}

echo "== godot build"
"$GODOT" --headless --path "$ROOT/game" --build-solutions --quit

# Release runs the same tests about four times as fast, and builds beside the Debug sim the game uses.
start "sim tests" dotnet test "$ROOT/sim/tests" -c Release --nologo -v q
start "godot headless boot" boot

# These need no renderer:
#   SelectionInputChecks   the bridge, with real Godot input events
#   EventIconChecks        incidents to icons, lifetime, placement, the hover's words, and a run through Main against a bare run of the same seed
#   ReplayChecks           a recorded run played back through Main, and the seed and replay arguments
#   InspectorLayoutChecks  the real Main scene laid out at fixed viewport sizes
for check in SelectionInputChecks EventIconChecks ReplayChecks InspectorLayoutChecks; do
	start "$check" "$GODOT" --headless --path "$ROOT/game" "res://tests/$check.tscn"
done

# These read rendered pixels, so they open a window when there is a display and skip their pixel scenarios when there is none. No vsync: a
# desktop that throttles a hidden window would otherwise draw them at about one frame a second.
#   CarryDrawChecks  carried and stored resources, terrain and layering
#   HealthChecks     Health and death: the summary, the Inspector, the Health bar and no sign of the dead
#   HeroChecks       the summon key, hover, Inspector entries and how the map draws Heroes
#   SpikeChecks      the Trap Tool, the Inspector's words, the trap icon and how the map draws Spikes
#   SceneryChecks    plants only on bare Surface ground, the surround off the map and the HUD, the sim untouched
MODE=(--headless)
if [[ -n "${DISPLAY:-}${WAYLAND_DISPLAY:-}" ]]; then
	MODE=(--disable-vsync)
else
	echo "No display: the pixel scenarios skip themselves."
fi
for check in CarryDrawChecks HealthChecks HeroChecks SpikeChecks SceneryChecks; do
	start "$check" "$GODOT" "${MODE[@]}" --path "$ROOT/game" "res://tests/$check.tscn"
done

FAILED=0
for i in "${!PIDS[@]}"; do
	name="${NAMES[$i]}"
	log="$LOGS/$name"
	status=0
	wait "${PIDS[$i]}" || status=$?
	reason=""
	# A scene prints its result immediately before Quit(). Godot can still crash during shutdown.
	if [[ "$name" == *Checks ]]; then
		if ! grep -q 'checks passed' "$log"; then
			reason="scene did not report success (exit $status)"
		elif (( status != 0 )); then
			reason="scene passed, Godot failed during shutdown (exit $status)"
		elif grep -qE 'ERROR|Unhandled exception' "$log"; then
			reason="Godot reported a console error"
		fi
	fi
	if (( status == 0 )) && [[ -z "$reason" ]]; then
		echo "ok      $name: $(grep -E 'passed|Passed!|boot ok' "$log" | tail -1)"
	else
		FAILED=1
		echo "FAILED  $name: ${reason:-exit $status}" >&2
		sed 's/^/        /' "$log" >&2
	fi
done
exit "$FAILED"
