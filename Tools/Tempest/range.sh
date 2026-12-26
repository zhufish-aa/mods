#!/usr/bin/env bash
# The range take is captured separately, once per tModLoader tick.
set -euo pipefail
cd "$(dirname "$0")/../../Aftertides-Studio"
font=${FONT:-/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc}
clip=${1:-build/fx/w33-60.mp4}
caption(){
    printf "drawtext=fontfile='%s':text='%s':fontsize=19:fontcolor=0xf4f8ff:shadowcolor=black@0.85:shadowx=1:shadowy=1:x=14:y=13" "$font" "$1"
}
ffmpeg -y -loglevel error -i "$clip" -filter_complex \
    "[0:v]split=2[fast][slow];[fast]$(caption '烬山巨剑   ·   10 格与 68 格   ·   原速')[a];[slow]setpts=4*PTS,fps=60,$(caption '近靶与远靶   ·   四分之一速')[b];[a][b]concat=n=2:v=1:a=0[v];[0:a]apad[audio]" \
    -map '[v]' -map '[audio]' -shortest -c:a aac -b:a 128k -c:v libx264 -threads 2 -crf 14 -pix_fmt yuv420p -movflags +faststart public/Tempest-Range.mp4
