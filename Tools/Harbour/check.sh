#!/usr/bin/env bash
# Disposable profile. Never use an existing player or world for these checks.
# ./check.sh [survey|play|legacy|stage|contact|dodge|pier|marrow] [seed-suffix] [1, 2 or 3]
set -euo pipefail
base=${AFTERTIDES_BASE:-/workspace/.aftertides}
repo=$(cd "$(dirname "$0")/../.." && pwd)
source "$base/activate.sh"
export HOME="$DOTNET_CLI_HOME"
export LD_LIBRARY_PATH="$TMLRoot/Libraries/Native/Linux:${LD_LIBRARY_PATH:-}"
export SDL_VIDEODRIVER=offscreen FNA_PLATFORM_BACKEND=SDL2 FNA3D_FORCE_DRIVER=OpenGL LP_NUM_THREADS=2 LIBGL_ALWAYS_SOFTWARE=1
export HARBOUR_ART="$repo/Aftertides/Assets"
export HARBOUR_MODE=${1:-survey}
export HARBOUR_TEST=${HARBOUR_TEST:-$(mktemp -d "$base/harbour.XXXXXXXX")}
case "$HARBOUR_MODE" in
    survey|play|legacy|stage|contact|dodge|pier|marrow) ;;
    *) echo "Invalid check: $HARBOUR_MODE" >&2; exit 2;;
esac
[[ ${2:-Rose} =~ ^[[:alnum:]_-]+$ && ${3:-1} =~ ^[123]$ ]] || { echo 'Invalid seed suffix or world size' >&2; exit 2; }
mkdir -p "$HARBOUR_TEST"
export HARBOUR_TEST=$(realpath "$HARBOUR_TEST")
save="$HARBOUR_TEST/build/save"
d="$HARBOUR_TEST/src/HarbourCheck"
if [[ ! -f "$HARBOUR_TEST/temporary.profile" && -n $(ls -A -I check.log "$HARBOUR_TEST") ]]; then
    echo "Refusing non-test profile $save" >&2
    exit 2
fi
mkdir -p "$save"/{Mods,Worlds,Players,EmptyWorkshop,ModConfigs} "$d"
touch "$HARBOUR_TEST/temporary.profile"
echo "Test profile $HARBOUR_TEST"
game=$(realpath -e "${HARBOUR_GAME:-$base/lab/Mods/Aftertides.tmod}")
ln -sfn "$game" "$save/Mods/Aftertides.tmod"
cp "$repo"/Tools/Harbour/Checks/*.cs "$d/"
echo '["Aftertides","HarbourCheck"]' >"$save/Mods/enabled.json"
args=(tModLoader.dll -server -nosteam -tmlsavedirectory "$save" -steamworkshopfolder "$save/EmptyWorkshop" -modpath "$save/Mods")
sed -e 's/if(!T.dedServ||root/if(running||!T.dedServ||root/;s/||T.worldName!="Driftglass07"//;s/W=800,H=450/W=960,H=540/' \
    -e 's/STUDIO_ROOT/HARBOUR_TEST/g;s/STUDIO_ASSETS/HARBOUR_ART/g;s/class CloudStage:Mod/class HarbourCheck:Mod/;s/namespace CloudStage;/namespace HarbourCheck;/' \
    -e 's/Log("Loading preview");Init();Run()/running=true;Run()/' \
    -e 's/"Boss\/",.*"Cloudbank\/"/"Harbour\/","DeepReef\/","Weather\/","FX\/","UI\/","Cloudbank\/Lacing","Soundings\/BreathingSeam","Soundings\/MarlBed","Soundings\/Bubbles","Soundings\/FluteBed","Sky\/","VFX\/","Wardrobe\/AtelierSkywhaleGuard","Islets\/Stone1"/' \
    "$repo/Aftertides-Studio/CloudStage/Stage.cs" >"$d/Stage.cs"
sed 's/Aftertides cloud preview recorder/Aftertides Harbour QA/' "$repo/Aftertides-Studio/CloudStage/build.txt" > "$d/build.txt"
cd "$TMLRoot"
if [[ ${REUSE_CHECK:-0} != 1 || ! -e "$save/Mods/HarbourCheck.tmod" ]]; then
    dotnet "${args[@]}" -build "$d"
fi
name="Jetty-${2:-Rose}"
if [[ $HARBOUR_MODE == legacy ]]; then
    name=Driftglass07
    cp "$base/fixture"/Driftglass07.{wld,twld} "$save/Worlds/"
fi
log="$HARBOUR_TEST/$name.$HARBOUR_MODE.log"
: >"$HARBOUR_TEST/build/record.log"
timeout "${HARBOUR_TIMEOUT:-1200}" dotnet "${args[@]}" -world "$save/Worlds/$name.wld" -autocreate "${3:-1}" -worldname "$name" -seed "$name" \
    -difficulty "${HARBOUR_DIFFICULTY:-0}" -noupnp -noprompt -ip 127.0.0.1 -port "${HARBOUR_PORT:-17984}" -maxplayers 4 \
    >"$log" 2>&1 || { tail -24 "$log"; exit 1; }
if [[ $HARBOUR_MODE == legacy ]]; then
    for s in wld twld; do cmp "$base/fixture/$name.$s" "$save/Worlds/$name.$s"; done
fi
cat "$HARBOUR_TEST/build/record.log"
grep -Fxq Finished "$HARBOUR_TEST/build/record.log"
