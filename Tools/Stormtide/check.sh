#!/usr/bin/env bash
set -euo pipefail
base=${AFTERTIDES_BASE:-/workspace/.aftertides}
repo=$(cd "$(dirname "$0")/../.." && pwd)
source "$base/activate.sh"
export HOME="$DOTNET_CLI_HOME"
export LD_LIBRARY_PATH="$TMLRoot/Libraries/Native/Linux:${LD_LIBRARY_PATH:-}"
export SDL_VIDEODRIVER=offscreen FNA_PLATFORM_BACKEND=SDL2 FNA3D_FORCE_DRIVER=OpenGL LP_NUM_THREADS=2 LIBGL_ALWAYS_SOFTWARE=1
export HARBOUR_ART="${STORM_ASSETS:-$repo/Aftertides/Assets}"
export HARBOUR_MODE=${1:-release}
case "$HARBOUR_MODE" in
    film|track|release|drill|motion|stress|network|cards|flight) ;;
    *) echo "Unknown review $HARBOUR_MODE" >&2; exit 2;;
esac
export STORM_TEST=${STORM_TEST:-$(mktemp -d "$base/storm.XXXXXXXX")}
mkdir -p "$STORM_TEST"
export HARBOUR_TEST=$(realpath "$STORM_TEST")
if [[ ! -e $HARBOUR_TEST/storm.profile && -n $(ls -A "$HARBOUR_TEST") ]]; then
    echo 'Use an empty review profile.' >&2
    exit 2
fi
touch "$HARBOUR_TEST/storm.profile"
save=$HARBOUR_TEST/build/save
d=$HARBOUR_TEST/src/HarbourCheck
mkdir -p "$save"/{Mods,Worlds,Players,EmptyWorkshop,ModConfigs} "$d"
game=$(realpath -e "${STORM_GAME:-$base/lab/Mods/Aftertides.tmod}")
ln -sfn "$game" "$save/Mods/Aftertides.tmod"
cp "$repo"/Tools/{Harbour,Stormtide}/Checks/*.cs "$d/"
echo '["Aftertides","HarbourCheck"]' >"$save/Mods/enabled.json"
args=(tModLoader.dll -server -nosteam -tmlsavedirectory "$save" -steamworkshopfolder "$save/EmptyWorkshop" -modpath "$save/Mods")
# Inherit the lossless FNA plate capture, real gear, player update and
# hostile projectile resolution. Only the disposable test mod is edited.
sed -i '/string mode=Environment.GetEnvironmentVariable("HARBOUR_MODE");/a\        if(mode!=null){ RunStorm(mode); return; }' "$d/Survey.cs"
sed -i 's/HarbourShot or StrikeLane or DeckRound/StormHazard or HarbourShot or StrikeLane or DeckRound/g' "$d/Planes.cs"
sed -i 's/SeaWarden or FleetFoe/SeaWarden or FleetFoe or TideLord or StormEscort/g;s/HarbourShot or StrikeLane/HarbourShot or StrikeLane or StormHazard/g' "$d/Views.cs"
sed -i 's/SeaWarden or FleetFoe/SeaWarden or FleetFoe or TideLord or StormEscort/g; /is HarbourShot shot/i\            if (q.ModProjectile is StormHazard h \&\& h.CanHitPlayer(sailor)) AtHit(q.Hitbox,3);' "$d/Boundaries.cs"
sed -e 's/if(!T.dedServ||root/if(running||!T.dedServ||root/;s/||T.worldName!="Driftglass07"//;s/W=800,H=450/W=960,H=540/' \
    -e 's/STUDIO_ROOT/HARBOUR_TEST/g;s/STUDIO_ASSETS/HARBOUR_ART/g;s/class CloudStage:Mod/class HarbourCheck:Mod/;s/namespace CloudStage;/namespace HarbourCheck;/' \
    -e 's/Log("Loading preview");Init();Run()/running=true;Run()/' \
    -e 's/"Boss\/",.*"Cloudbank\/"/"Stormtide\/","Harbour\/","Weather\/","FX\/","UI\/","VFX\/","Wardrobe\/Atelier"/' \
    "$repo/Aftertides-Studio/CloudStage/Stage.cs" > "$d/Stage.cs"
# A wider client viewport at the same pixels per world tile. Keep the
# fixed 960x540 reference for portraits and 1:1 comparisons.
if [[ ${STORM_WIDE:-0} == 1 && ( $HARBOUR_MODE == film || $HARBOUR_MODE == track ) ]]; then
    sed -i 's/W=960,H=540/W=1536,H=864/' "$d/Stage.cs"
fi
sed -i 's|Wardrobe/AtelierSkywhaleGuard|Wardrobe/Atelier"+studioArmour+"Guard|g' "$d/Film.cs"
# Harbour clip IDs are local to that set. Replace their special camera
# tracks, and record both axes so a flying subject stays registered.
sed -i '/^                \/\/ A broadside/,/^                frame(t);/c\                int y=(int)T.screenPosition.Y; frame(t);' "$d/Concert.cs"
sed -i '/var shifts=new int\[ticks\]/a\        var drops=new int[ticks];' "$d/Concert.cs"
sed -i 's/if(t>0 \&\& key is "w33" or "w34")shifts\[t\]=x-(int)T.screenPosition.X;/if(t>0){ shifts[t]=x-(int)T.screenPosition.X; drops[t]=y-(int)T.screenPosition.Y; }/;s/if(shifts.Any(x=>x!=0))/if(shifts.Any(x=>x!=0)||drops.Any(x=>x!=0))/; /json\["cameraDx"\]=/a\            json["cameraDy"]=System.Text.Json.JsonSerializer.SerializeToNode(drops);' "$d/Concert.cs"
cp "$repo/Aftertides-Studio/CloudStage/build.txt" "$d/build.txt"
cd "$TMLRoot"
if [[ ${REUSE_CHECK:-0} != 1 || ! -e "$save/Mods/HarbourCheck.tmod" ]]; then
    dotnet "${args[@]}" -build "$d"
fi
name=Jetty-Dawn
log="$HARBOUR_TEST/$name.$HARBOUR_MODE.log"
: >"$HARBOUR_TEST/build/record.log"
timeout "${STORM_TIMEOUT:-1500}" dotnet "${args[@]}" -world "$save/Worlds/$name.wld" -autocreate 1 -worldname "$name" -seed "$name" \
    -difficulty "${STORM_DIFFICULTY:-0}" -noupnp -noprompt -ip 127.0.0.1 -port "${STORM_PORT:-17807}" -maxplayers 4 \
    >"$log" 2>&1 || { tail -24 "$log"; exit 1; }
cat "$HARBOUR_TEST/build/record.log"
grep -Fxq Finished "$HARBOUR_TEST/build/record.log"
