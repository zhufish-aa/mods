#!/usr/bin/env bash
# Make a trace-only build in a disposable profile. Never install it as a mod.
# HARBOUR_SCENE="w13 w21" bash Tools/Harbour/record.sh Dawn
set -euo pipefail
# A subset may span the firing range, a boss arena and a boarding scene.
# Decide which stages to open before building the disposable mod.
reels=${HARBOUR_REEL:-}
if [[ -n ${HARBOUR_SCENE:-} ]]; then
    read -r -a scenes <<< "$HARBOUR_SCENE"
    if (( ! ${#scenes[@]} )) || [[ $HARBOUR_SCENE == *$'\n'* ]]; then
        echo 'HARBOUR_SCENE expects a space separated list, e.g. "w9 w14".' >&2
        exit 2
    fi
    export HARBOUR_SCENE="${scenes[*]}"
    groups=""
    for scene in "${scenes[@]}"; do
        case $scene in
            w[1-9]) group=range ;;
            w1[0-9]) group=concert ;;
            w2[0-2]) group=crew ;;
            w2[3-7]) group=dodge ;;
            w2[89]|w3[01234]) group=response ;;
            *) echo "Unknown take $scene" >&2; exit 2 ;;
        esac
        if [[ " $groups " != *" $group "* ]]; then groups+=" $group"; fi
    done
    if [[ -z $reels ]]; then reels=$groups; fi
fi
base=${AFTERTIDES_BASE:-/workspace/.aftertides}
repo=$(cd "$(dirname "$0")/../.." && pwd)
source "$base/activate.sh"
export HOME="$DOTNET_CLI_HOME"
export LD_LIBRARY_PATH="$TMLRoot/Libraries/Native/Linux:${LD_LIBRARY_PATH:-}"
profile=${HARBOUR_TEST:-$(mktemp -d "$base/harbour.XXXXXXXX")}
mkdir -p "$profile"
export HARBOUR_TEST=$(realpath "$profile")
if [[ ! -e $HARBOUR_TEST/temporary.profile && -n $(ls -A "$HARBOUR_TEST") ]]; then
    echo "Use an empty directory or a previous Harbour test profile" >&2
    exit 2
fi
touch "$HARBOUR_TEST/temporary.profile"
trace=$HARBOUR_TEST/trace
mkdir -p "$trace"/{Mods,Worlds,Players,EmptyWorkshop,ModSources}
export HARBOUR_GAME="$trace/Mods/Aftertides.tmod"
printf 'Isolated capture at %s\n' "$HARBOUR_TEST"
if [[ ${REUSE_TRACE:-0} != 1 || ! -f $HARBOUR_GAME ]]; then
    temp=$(mktemp -d "$trace/src.XXXXXXXX")
    trap 'rm -rf -- "$temp"' EXIT
    mkdir -p "$temp/Aftertides"
    tar -C "$repo/Aftertides" --exclude=.vs --exclude=compile_temp --exclude=bin --exclude=obj -cf - . |
        tar -C "$temp/Aftertides" -xf -
    python3 "$repo/Tools/Harbour/capture.py" "$temp/Aftertides"
    (cd "$TMLRoot" && dotnet tModLoader.dll -server -nosteam -tmlsavedirectory "$trace" \
        -steamworkshopfolder "$trace/EmptyWorkshop" -modpath "$trace/Mods" -build "$temp/Aftertides")
fi
reports=()
for reel in ${reels:-range concert crew dodge response}; do
    case $reel in
        range|concert|setting|sparse|right|left|miss|crew|dodge|response) ;;
        *) echo "Unknown capture $reel" >&2; exit 2;;
    esac
    reports+=("$HARBOUR_TEST/$reel.log")
    HARBOUR_REEL="$reel" bash "$repo/Tools/Harbour/check.sh" stage "${1:-Dawn}" 1
    cp "$HARBOUR_TEST/build/record.log" "$HARBOUR_TEST/$reel.log"
    if [[ $reel == setting ]]; then
        for frame in wreck salt weather-0 weather-1 weather-2; do
            test -s "$HARBOUR_TEST/build/fx/$frame.png"
        done
    elif ! grep -q '^Filmed ' "$HARBOUR_TEST/$reel.log"; then
        echo "No takes for $reel. Check HARBOUR_SCENE." >&2
        exit 3
    fi
    export REUSE_CHECK=1
done
for scene in ${HARBOUR_SCENE:-}; do
    if [[ ! $scene =~ ^w[1-9][0-9]*$ ]] || ! grep -q "^Filmed $scene " \
        "${reports[@]}"; then
        echo "Missing take $scene. Check HARBOUR_REEL and HARBOUR_SCENE." >&2
        exit 3
    fi
done
printf 'Captures are in %s/build/fx\n' "$HARBOUR_TEST"
