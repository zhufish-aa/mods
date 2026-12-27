#!/usr/bin/env bash
set -euo pipefail
# The trace server does not load client music or textures. The drawing
# harness reads production assets directly, with no second copy in the
# trace mod. Always rerun "check.sh release" against a full shipping build.
base=${AFTERTIDES_BASE:-/workspace/.aftertides}
repo=$(cd "$(dirname "$0")/../.." && pwd)
source "$base/activate.sh"
export HOME="$DOTNET_CLI_HOME"
export LD_LIBRARY_PATH="$TMLRoot/Libraries/Native/Linux:${LD_LIBRARY_PATH:-}"
export STORM_TEST=${STORM_TEST:-$(mktemp -d "$base/storm.XXXXXXXX")}
mkdir -p "$STORM_TEST"
STORM_TEST=$(realpath "$STORM_TEST")
if [[ ! -e $STORM_TEST/storm.profile && -n $(ls -A "$STORM_TEST") ]]; then
    echo "Use an empty directory or a Stormtide test profile" >&2
    exit 2
fi
touch "$STORM_TEST/storm.profile" "$STORM_TEST/temporary.profile"
trace=$STORM_TEST/trace
mkdir -p "$trace"/{Mods,Worlds,Players,EmptyWorkshop,ModSources}
export STORM_GAME="$trace/Mods/Aftertides.tmod"
echo "Test profile $STORM_TEST"
if [[ ${REUSE_TRACE:-0} != 1 || ! -f $STORM_GAME ]]; then
    temp=$(mktemp -d "$trace/trace.XXXXXXXX")
    trap 'rm -rf -- "$temp"' EXIT
    mkdir -p "$temp/Aftertides"
    tar -C "$repo/Aftertides" --exclude=.vs --exclude=compile_temp --exclude=bin --exclude=obj --exclude=Assets --exclude=Music --exclude=Sounds -cf - . |
        tar -C "$temp/Aftertides" -xf -
    python3 "$repo/Tools/Stormtide/trace.py" "$temp/Aftertides"
    (cd "$TMLRoot" && dotnet tModLoader.dll -server -nosteam -tmlsavedirectory "$trace" \
        -steamworkshopfolder "$trace/EmptyWorkshop" -modpath "$trace/Mods" -build "$temp/Aftertides")
fi
if [[ ${1:-film} != build ]]; then
    bash "$repo/Tools/Stormtide/check.sh" "${1:-film}"
fi
