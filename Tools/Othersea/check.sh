#!/usr/bin/env bash
# Usage: check.sh /absolute/path/SubworldLibrary.tmod [Aftertides.tmod]
# OTHERSEA_GATES=1 records a gate and a deep vault without the full biome tour.
# Optional: OTHERSEA_MOVIE=1 for a full FNA run, OTHERSEA_SHORT=1 for a contact sheet.
set -euo pipefail
base=${AFTERTIDES_BASE:-/workspace/.aftertides}
repo=$(cd "$(dirname "$0")/../.." && pwd)
library=$(realpath "${1:?provide SubworldLibrary.tmod}")
game=$(realpath "${2:-$base/lab/Mods/Aftertides.tmod}")
source "$base/activate.sh"
export HOME=$DOTNET_CLI_HOME
export LD_LIBRARY_PATH="$TMLRoot/Libraries/Native/Linux:${LD_LIBRARY_PATH:-}"
export SDL_VIDEODRIVER=offscreen FNA_PLATFORM_BACKEND=SDL2 FNA3D_FORCE_DRIVER=OpenGL LP_NUM_THREADS=3 LIBGL_ALWAYS_SOFTWARE=1
harbour=$(mktemp -d "${OTHERSEA_TMP:-$base}/othersea.XXXXXXXX")
echo "Isolated profile $harbour"
save=$harbour/build/save
d=$harbour/src/OtherseaCheck
mkdir -p "$save"/{Mods,Worlds,Players,EmptyWorkshop,ModConfigs} "$d"
cp "$library" "$save/Mods/SubworldLibrary.tmod"
ln "$game" "$save/Mods/Aftertides.tmod" 2>/dev/null || cp "$game" "$save/Mods/Aftertides.tmod"
cp "$base/fixture"/Driftglass07.{wld,twld} "$save/Worlds/"
echo '{"PreloadSubservers":false}' >"$save/ModConfigs/SubworldLibrary_Config.json"
echo '["SubworldLibrary","Aftertides","OtherseaCheck"]' >"$save/Mods/enabled.json"
args=(tModLoader.dll -server -nosteam -tmlsavedirectory "$save" -steamworkshopfolder "$save/EmptyWorkshop" -modpath "$save/Mods")
cd "$repo"
cp Tools/Othersea/SongChecks.cs Tools/Othersea/MoonChecks.cs Tools/Othersea/ForgeChecks.cs Tools/Othersea/Checks.cs Tools/Othersea/NativeScenery.cs Tools/Othersea/WildlifeChecks.cs "$d"/
sed -e 's/if(!T.dedServ||root/if(running||!T.dedServ||root/;s/W=800,H=450/W=1024,H=576/' -e 's/STUDIO_ROOT/OTHERSEA_TEST/g;s/STUDIO_ASSETS/OTHERSEA_ART/g;s/class CloudStage:Mod/class OtherseaCheck:Mod/;s/namespace CloudStage;/namespace OtherseaCheck;/' -e 's/Log("Loading preview");Init();Run()/Log("Opening isolated world");Run()/' -e 's/"Boss\/",.*"Cloudbank\/"/"Othersea\/","Whalesong\/","Moonfall\/","Harbour\/RainHarpoon","Harbour\/HarpoonStock","Harbour\/Bolt","FX\/","Wardrobe\/AtelierSkywhaleGuard","VFX\/","Ossuary\/"/' Aftertides-Studio/CloudStage/Stage.cs >"$d"/Stage.cs
sed -e 's/modReferences = Aftertides/modReferences = Aftertides, SubworldLibrary/' -e 's/Aftertides cloud preview recorder/Aftertides Othersea QA/' Aftertides-Studio/CloudStage/build.txt > "$d"/build.txt
cd "$TMLRoot"
dotnet "${args[@]}" -build "$d"
export OTHERSEA_TEST=$harbour OTHERSEA_ART="$repo/Aftertides/Assets"
timeout 360 dotnet "${args[@]}" -world "$save/Worlds/Driftglass07.wld" -noupnp -noprompt -ip 127.0.0.1 -port "${OTHERSEA_PORT:-17797}" -maxplayers 2 >"$harbour/server.log" 2>&1 || {
    tail -25 "$harbour/server.log"
    exit 1
}
for suffix in wld twld; do
    cmp "$base/fixture/Driftglass07.$suffix" "$save/Worlds/Driftglass07.$suffix"
done
echo 'Original .wld and .twld are byte-identical'
grep -Fx 'Finished' "$harbour/build/record.log"
if [[ ${OTHERSEA_MOVIE:-0} == 1 ]]; then
    for clip in sea biomes; do
        input=(-f rawvideo -framerate 30 -pixel_format rgba -video_size 1024x576 -i "$harbour/build/$clip.rgba")
        if [[ ${OTHERSEA_SHORT:-0} == 1 ]]; then
            ffmpeg -v error "${input[@]}" -vf "select='lt(n,15)*eq(mod(n,5),0)+lt(n,15)*eq(mod(n,5),2)',scale=820:-1,tile=2x3" -frames:v 1 "$harbour/$clip.png"
        else
            ffmpeg -v error "${input[@]}" -crf 15 -pix_fmt yuv420p -movflags +faststart "$harbour/$clip.mp4"
        fi
    done
fi

if [[ ${OTHERSEA_GATES:-0} == 1 ]]; then
    ffmpeg -v error -f rawvideo -framerate 30 -pixel_format rgba -video_size 1024x576 -i "$harbour/build/gates.rgba" \
        -c:v libx264 -crf 15 -pix_fmt yuv420p -movflags +faststart "$harbour/gates.mp4"
fi
if [[ ${OTHERSEA_FORGE:-0} == 1 ]]; then
    ffmpeg -v error -f rawvideo -pixel_format rgba -video_size 1024x576 -i "$harbour/build/forge.rgba" \
        -vf 'crop=512:240,tile=1x2' -frames:v 1 "$harbour/forge.png"
fi
