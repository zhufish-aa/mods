#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
export STUDIO_ROOT="$PWD"
source /workspace/.aftertides/activate.sh
export STUDIO_ASSETS="$(dirname "$STUDIO_ROOT")/Aftertides/Assets"
export HOME="$DOTNET_CLI_HOME" SDL_VIDEODRIVER=offscreen FNA_PLATFORM_BACKEND=SDL2 FNA3D_FORCE_DRIVER=OpenGL LP_NUM_THREADS=3 LIBGL_ALWAYS_SOFTWARE=1
export LD_LIBRARY_PATH="$TMLRoot/Libraries/Native/Linux:${LD_LIBRARY_PATH:-}"
export STUDIO_SET="${1:-w1,b1}" STUDIO_MODE="${2:-test}"
# Variant tests use the detail lane. Never replace public clips or the
# standalone inspector with a miss, cancellation or crowd exercise.
if [[ -n "${STUDIO_CASE:-}" || -n "${STUDIO_PASS:-}" ]]; then export STUDIO_MODE=detail; fi
save="$PWD/build/save"
mkdir -p "$save"/{Worlds,Players,Mods,EmptyWorkshop} public/media
cp /workspace/.aftertides/fixture/Driftglass07.{wld,twld} "$save/Worlds/"
# Keep this test-only package separate from the normal mod build.
if [[ -L "$save/Mods/Aftertides.tmod" ]]; then unlink "$save/Mods/Aftertides.tmod"; fi
mkdir -p build/fx
rm -f build/fx/[wb]*.json build/fx/[wb]*.rgba
cd "$TMLRoot"
args=(tModLoader.dll -server -nosteam -tmlsavedirectory "$save" -steamworkshopfolder "$save/EmptyWorkshop" -modpath "$save/Mods")
python3 "$STUDIO_ROOT/recorder/prepare.py" dotnet "${args[@]}"
if [[ ! -f "$save/Mods/CloudStage.tmod" || -n "$(find "$STUDIO_ROOT/CloudStage" -newer "$save/Mods/CloudStage.tmod" -print -quit)" ]]; then
  dotnet "${args[@]}" -build "$STUDIO_ROOT/CloudStage"
fi
echo '["Aftertides","CloudStage"]' > "$save/Mods/enabled.json"
dotnet "${args[@]}" -world "$save/Worlds/Driftglass07.wld" -noupnp -noprompt -ip 127.0.0.1 -port 17794 -maxplayers 1
cd "$STUDIO_ROOT"
# Always use the current viewer resources, including newly built packs.
if compgen -G 'build/fx/[wb]*.json' >/dev/null; then
    if [[ -z "${STUDIO_PASS:-}" ]] && grep -q 'Crest/' build/fx/[wb]*.json; then
        if [[ "$STUDIO_MODE" != detail ]]; then
            python3 viewer/crest.py build/fx --partial
        fi
        python3 viewer/build.py
    fi
    node recorder/composite.cjs
    if [[ "$STUDIO_MODE" != detail ]]; then python3 publish.py; fi
fi
