#!/usr/bin/env bash
# Pass a profile directory produced by OTHERSEA_FAUNA=1 OTHERSEA_CAPTURE=1.
set -euo pipefail
src=${1:?supply the isolated test directory}/build/fauna.rgba
dst=${2:-$1}
mkdir -p "$dst"
font=${CJK_BOLD:-/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc}
names=(苔冠蛙 砂铃蝎 霜翎鸮 镜粉蛾 伞灯菌 赤棘猎犬 窑火面守 引潮鳗)
zones=(丛林 沙漠 冰原 神圣地 蘑菇林 猩红地 神庙 海岸)
# The harness captures 156 game ticks per trial, two ticks per frame.
[[ $(stat -c '%s' "$src") == $((1024*576*4*78*16)) ]]
draw="drawtext=fontfile=$font:fontcolor=white:box=1:boxborderw=9:boxcolor=0x081727@0.84"
two=()
for i in "${!names[@]}";do
    title="${names[i]}  ·  ${zones[i]}"
    two+=("$draw:x=35:y=29:fontsize=35:text='$title':enable='eq(floor(n/78),$i)'")
done
readargs=(-v error -y -f rawvideo -framerate 30 -pixel_format rgba -video_size 1024x576 -i "$src")
writeargs=(-an -c:v libx264 -threads 4 -preset veryfast -crf 15 -pix_fmt yuv420p -movflags +faststart)
ffmpeg "${readargs[@]}" "${writeargs[@]}" "$dst/Encounters.mp4"
captions=$(IFS=,; echo "${two[*]}")
# The aligned comparison has no interpolated or retimed frames.
ffmpeg "${readargs[@]}" -filter_complex "
 [0]crop=640:324:146:84,split[ruins][lit];
 [ruins]select='lt(mod(n,156),78)',settb=1/30,setpts=N[a];
 [lit]select='gte(mod(n,156),78)',settb=1/30,setpts=N[b];
 [a][b]vstack,scale=1280:1296:flags=neighbor,$captions,
 $draw:x=1156:y=29:fontsize=35:text='收灯',
 $draw:x=1156:y=677:fontsize=35:text='举灯',
 drawbox=y=645:h=6:color=0x0f2235:t=fill" "${writeargs[@]}" "$dst/Lamplight.mp4"
