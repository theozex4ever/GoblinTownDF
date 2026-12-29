#!/usr/bin/env bash
# Packages a Linux build for the playtest hub, which starts the newest one with its start.sh.
# Needs godot-mono and its .NET Linux export template. Set PLAYTEST_BUILDS to change where builds go.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
export DOTNET_ROOT="${DOTNET_ROOT:-$HOME/.dotnet}"
export PATH="$DOTNET_ROOT:$PATH"
export DOTNET_CLI_TELEMETRY_OPTOUT=1
GODOT="${GODOT_PATH:-godot-mono}"
BUILDS="$(realpath -m "${PLAYTEST_BUILDS:-/media/Games/GameDev/Godot}")"
OUT="$BUILDS/GoblinTownBuild-$(date +%Y%m%d-%H%M%S)"

# Export from a copy, so the preset and Godot's caches stay out of the repo.
# Hidden until it has passed, so the hub never offers a half-made build.
mkdir -p "$BUILDS"
STAGE="$(mktemp -d "$BUILDS/.playtest.XXXXXXXX")"
PART="$STAGE/build"
trap 'rm -rf "$STAGE"' EXIT
cp -r "$ROOT/game" "$ROOT/sim" "$ROOT/global.json" "$STAGE/"
rm -rf "$STAGE/game/.godot" "$STAGE"/sim/*/bin "$STAGE"/sim/*/obj
# The C# export wants a solution, with Godot's own configuration names.
(cd "$STAGE/game" && dotnet new sln -n AThousandGoblinsDeep >/dev/null &&
	dotnet sln add AThousandGoblinsDeep.csproj ../sim/src/Goblins.Sim.csproj >/dev/null &&
	sed -i 's/Release|Any CPU/ExportRelease|Any CPU/g' AThousandGoblinsDeep.sln)
cat >"$STAGE/game/export_presets.cfg" <<'EOF'
[preset.0]

name="Linux"
platform="Linux"
runnable=true
export_filter="all_resources"
include_filter="art/fonts/*.txt"
exclude_filter="tests/*"

[preset.0.options]

binary_format/embed_pck=false
binary_format/architecture="x86_64"
dotnet/include_scripts_content=false
dotnet/include_debug_symbols=false
EOF

mkdir -p "$PART"
"$GODOT" --headless --path "$STAGE/game" --import
"$GODOT" --headless --path "$STAGE/game" --export-release Linux "$PART/GoblinTown.x86_64"

"$GODOT" --headless --main-pack "$PART/GoblinTown.pck" --script "$ROOT/tools/check_font_licences.gd" -- \
	"$STAGE/game/art/fonts/OFL-Jacquard.txt" "$STAGE/game/art/fonts/OFL-Jersey.txt"

cat >"$PART/start.sh" <<'EOF'
#!/bin/sh
cd "$(dirname "$0")" && exec ./GoblinTown.x86_64 "$@"
EOF
chmod +x "$PART/start.sh"

# Godot can export a broken game without failing, so start it once before the hub can see it.
log="$STAGE/boot.log"
XDG_DATA_HOME="$STAGE/data" timeout 60 "$PART/start.sh" --headless --quit-after 30 >"$log" 2>&1 || { cat "$log"; exit 1; }
grep -q "A Thousand Goblins Deep: boot ok" "$log" || { cat "$log"; exit 1; }
! grep -qE "ERROR|Unhandled exception|Failed to load" "$log" || { cat "$log"; exit 1; }

mv -T "$PART" "$OUT"
echo "Built $OUT"
