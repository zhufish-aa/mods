#!/usr/bin/env bash
# Label the FNA filmstrip from check.sh. Run with the same OTHERSEA_SHORT setting.
set -euo pipefail
profile=${1:?directory printed by check.sh}
out=${2:-$profile}
mkdir -p "$out"
font=${CJK_FONT:-/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc}
test -r "$font" || { echo "Set CJK_FONT to a Chinese font" >&2; exit 1; }
label="drawtext=fontfile=$font:fontsize=33:fontcolor=0xffe3a5:box=1:boxborderw=10:boxcolor=0x091625@0.88"
frames=150
if [[ ${OTHERSEA_SHORT:-0} == 1 ]]; then frames=5; fi
lit=$((frames*3/5))
normal=$((frames/5))
late=$((frames*4/5))
draw(){
    local select=$1 layout=$2 caption=$3 file=$4
    ffmpeg -v error -y -f rawvideo -pixel_format rgba -video_size 1024x576 -framerate 30 -i "$profile/build/biomes.rgba" \
      -vf "select='$select',tile=$layout:padding=6:margin=6:color=0x111c29,$caption" -frames:v 1 "$out/$file.png"
}
caption=""
regions=(丛林 沙漠 冰原 林地 海岸 洞窟 蘑菇林 地狱 神圣地 腐化地 猩红地 地牢 浮空岛 旧居 神庙)
groups=(Biomes Highlands Flames Ruins Heights)
movie=LightRange
if [[ ${OTHERSEA_DEPTH:-0} == 1 ]]; then
    regions=(地下丛林 地下沙漠 冰洞 浅层土穴 地下神圣地 地下腐化地 地下猩红地 地下旧居 测试竖井)
    groups=(Below Crystal Buried)
    movie=Underground
fi
for group in "${!groups[@]}"; do
    caption=""
    for row in 0 1 2; do
        y=$((34+582*row))
        name=${regions[group*3+row]}
        if [[ $name == 测试竖井 ]]; then
            caption+="$label:x=34:y=$y:text='竖井  ·  井口',$label:x=1064:y=$y:text='竖井  ·  井下',"
            continue
        fi
        caption+="$label:x=34:y=$y:text='$name  ·  破败现实',$label:x=1064:y=$y:text='$name  ·  里世投影',"
    done
    start=$((group*3*frames))
    select="between(n,$start,$((start+3*frames-1)))*(eq(mod(n,$frames),0)+eq(mod(n,$frames),$lit))"
    if [[ ${groups[group]} == Buried ]]; then
        select="($select)*lt(n,$((8*frames+1)))+eq(n,$((9*frames-1)))"
    fi
    draw "$select" 2x3 "${caption%,}" "${groups[group]}"
done
if [[ $movie == LightRange ]]; then
draw "eq(mod(n,$frames),$normal)" 1x3 \
    "$label:x=34:y=34:text='丛林   ·   8 格',$label:x=34:y=616:text='沙漠   ·   8 格',$label:x=34:y=1198:text='冰原   ·   8 格'" Midlight
draw "eq(n,$((frames+normal)))+eq(n,$((frames+lit)))+eq(n,$((frames+late)))" 1x3 \
    "$label:x=34:y=34:text='初始  ·  半径 8 格',$label:x=34:y=616:text='后期站定蓄满  ·  约 35 格',$label:x=34:y=1198:text='后期未蓄力  ·  13.5 格'" Range
draw "eq(mod(n,$frames),0)+eq(mod(n,$frames),$normal)+eq(mod(n,$frames),$lit)" 3x3 \
    "$label:x=34:y=34:text='收灯',$label:x=1064:y=34:text='初始  ·  8 格',$label:x=2094:y=34:text='后期蓄满'" Lantern
fi
if [[ $frames == 150 ]]; then
    caption=""
    for i in "${!regions[@]}"; do
        caption+="$label:x=28:y=28:text='${regions[i]}':enable='between(n,$((i*150)),$((i*150+149)))',"
    done
    mark(){
        caption+="$label:x=w-tw-28:y=28:text='$3':enable='between(mod(n,150),$1,$2)',"
    }
    mark 0 22 '收灯'
    mark 23 40 '初始  ·  8 格'
    mark 41 74 '后期  ·  展开'
    mark 75 91 '后期  ·  约 35 格'
    mark 92 103 '后期  ·  收拢'
    mark 104 138 '后期  ·  13.5 格'
    mark 139 149 '收灯'
    ffmpeg -v error -y -f rawvideo -pixel_format rgba -video_size 1024x576 -framerate 30 -i "$profile/build/biomes.rgba" \
      -vf "${caption%,}" -crf 15 -pix_fmt yuv420p -movflags +faststart "$out/$movie.mp4"
fi
