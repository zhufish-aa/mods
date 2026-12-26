#!/usr/bin/env bash
# No post-processing. Two successive poses or two actions per row.
set -euo pipefail
cd "$(dirname "$0")/../../Aftertides-Studio"
mkdir -p build/Jet
font=${FONT:-/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc}
caption(){
    printf "drawtext=fontfile='%s':text='%s':fontsize=21:fontcolor=0xf4f8ff:shadowcolor=black@0.8:shadowx=1:shadowy=1:x=17:y=15" "$font" "$1"
}
shots(){
    local clip="public/media/w$1.mp4"
    ffmpeg -loglevel error -y -i "$clip" -vf "select=eq(n\\,$2),scale=600:-2:flags=lanczos,$(caption "$4")" -frames:v 1 -threads 1 "build/Jet/$1a.png"
    ffmpeg -loglevel error -y -i "$clip" -vf "select=eq(n\\,$3),scale=600:-2:flags=lanczos,$(caption "$5")" -frames:v 1 -threads 1 "build/Jet/$1b.png"
}
shots 66 21 35 '66   逐岚弩   ·   第三箭' '右键   ·   风卷'
shots 70  4 35 '70   熔日重炮   ·   熔流' '右键   ·   日落'
shots 62  9 20 '62   蚀夜榴弹炮   ·   内聚' '坍缩   ·   撕裂'
shots 46  6 22 '46   绯羽飞刀   ·   交错' '第三投   ·   俯冲'
shots 25 28 47 '25   霆击长枪   ·   第三刺' '右键   ·   挑雷'
montage build/Jet/{66,70,62,46,25}{a,b}.png -background '#152535' -tile 2x -geometry +1+2 public/Jet.png
ffmpeg -v error -y -i public/media/w66.mp4 -i public/media/w70.mp4 -i public/media/w62.mp4 \
    -i public/media/w46.mp4 -i public/media/w25.mp4 -filter_complex \
    "[0:v]$(caption '66   逐岚弩')[a];[1:v]$(caption '70   熔日重炮')[b];[2:v]$(caption '62   蚀夜榴弹炮')[c];[3:v]$(caption '46   绯羽飞刀')[d];[4:v]$(caption '25   霆击长枪')[e];[a][b][c][d][e]concat=n=5:v=1:a=0[v]" \
    -map '[v]' -an -c:v libx264 -threads 2 -crf 14 -pix_fmt yuv420p -movflags +faststart public/Jet.mp4
