#!/usr/bin/env bash
# No post-processing. Two successive poses or two actions per row.
set -euo pipefail
cd "$(dirname "$0")/../../Aftertides-Studio"
mkdir -p build/Flare
font=${FONT:-/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc}
caption(){
    printf "drawtext=fontfile='%s':text='%s':fontsize=21:fontcolor=0xf4f8ff:shadowcolor=black@0.8:shadowx=1:shadowy=1:x=17:y=15" "$font" "$1"
}
shots(){
    local clip="public/media/w$1.mp4" prefix=${6:-$1}
    ffmpeg -loglevel error -y -i "$clip" -vf "select=eq(n\\,$2),scale=600:-2:flags=lanczos,$(caption "$4")" -frames:v 1 -threads 1 "build/Flare/${prefix}a.png"
    ffmpeg -loglevel error -y -i "$clip" -vf "select=eq(n\\,$3),scale=600:-2:flags=lanczos,$(caption "$5")" -frames:v 1 -threads 1 "build/Flare/${prefix}b.png"
}
shots 73 5 8 '73   溯月长刀   ·   上挑' '刃风过后   ·   翻浪'
shots 73 39 41 '右键   ·   压刀' '斩落   ·   分流' 73alt
shots 26 2 5 '26   铸炉重炮   ·   出膛' '贯穿   ·   爆燃'
shots 71 3 7 '71   日冕权杖   ·   侧光' '第三束   ·   落日'
shots 16 6 9 '16   踏玉狮杖   ·   跃起' '落爪   ·   碎玉'
shots 56 6 13 '56   雷鳍杖   ·   下潜放电' '翻身   ·   再击'
montage build/Flare/{73,73alt,26,71,16,56}{a,b}.png -background '#152535' -tile 2x -geometry +1+2 public/Flare.png
# Trim each decoded AAC pad to the corresponding 30 fps video frame count.
tracks=
for i in 0 1 2 3 4; do
    keys=(73 26 71 16 56)
    frames=$(ffprobe -v error -select_streams v:0 -show_entries stream=nb_frames -of csv=p=0 "public/media/w${keys[i]}.mp4")
    tracks+="[$i:a]atrim=end_sample=$((1470*frames)),asetpts=PTS-STARTPTS[s$i];"
done
ffmpeg -v error -y -i public/media/w73.mp4 -i public/media/w26.mp4 -i public/media/w71.mp4 \
    -i public/media/w16.mp4 -i public/media/w56.mp4 -filter_complex \
    "[0:v]$(caption '73   溯月长刀')[a];[1:v]$(caption '26   铸炉重炮')[b];[2:v]$(caption '71   日冕权杖')[c];[3:v]$(caption '16   踏玉狮杖')[d];[4:v]$(caption '56   雷鳍杖')[e];[a][b][c][d][e]concat=n=5:v=1:a=0[v];${tracks}[s0][s1][s2][s3][s4]concat=n=5:v=0:a=1[s]" \
    -map '[v]' -map '[s]' -shortest -c:a aac -b:a 128k -c:v libx264 -threads 2 -crf 14 -pix_fmt yuv420p -movflags +faststart public/Flare.mp4
