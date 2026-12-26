#!/usr/bin/env bash
# No post-processing. Two successive poses or two actions per row.
set -euo pipefail
cd "$(dirname "$0")/../../Aftertides-Studio"
mkdir -p build/Breakwater
font=${FONT:-/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc}
caption(){
    printf "drawtext=fontfile='%s':text='%s':fontsize=21:fontcolor=0xf4f8ff:shadowcolor=black@0.8:shadowx=1:shadowy=1:x=17:y=15" "$font" "$1"
}
shots(){
    local clip="public/media/w$1.mp4" prefix=${6:-$1}
    ffmpeg -loglevel error -y -i "$clip" -vf "select=eq(n\\,$2),scale=600:-2:flags=lanczos,$(caption "$4")" -frames:v 1 -threads 1 "build/Breakwater/${prefix}a.png"
    ffmpeg -loglevel error -y -i "$clip" -vf "select=eq(n\\,$3),scale=600:-2:flags=lanczos,$(caption "$5")" -frames:v 1 -threads 1 "build/Breakwater/${prefix}b.png"
}
shots 81 4 20 '81   熔日巨剑   ·   突刺' '上挑   ·   反手再斩'
shots 81 43 46 '沉肩重劈' '剑气离刃' 81alt
shots 1 18 31 '01   碧潮双刃   ·   回旋投掷' '接刃   ·   双斩'
shots 83 3 8 '83   沧渊权杖   ·   急流合拢' '破水上冲'
shots 30 4 6 '30   穿林重弩   ·   出弩' '矢身裂为三支'
shots 42 4 5 '42   碎星长弓   ·   贯穿' '碎晶飞散'
montage build/Breakwater/{81,81alt,1,83,30,42}{a,b}.png -background '#152535' -tile 2x -geometry +1+2 public/Breakwater.png
# Trim each decoded AAC pad to the corresponding 30 fps video frame count.
tracks=
for i in 0 1 2 3 4; do
    keys=(81 1 83 30 42)
    frames=$(ffprobe -v error -select_streams v:0 -show_entries stream=nb_frames -of csv=p=0 "public/media/w${keys[i]}.mp4")
    tracks+="[$i:a]atrim=end_sample=$((1470*frames)),asetpts=PTS-STARTPTS[s$i];"
done
ffmpeg -v error -y -i public/media/w81.mp4 -i public/media/w1.mp4 -i public/media/w83.mp4 \
    -i public/media/w30.mp4 -i public/media/w42.mp4 -filter_complex \
    "[0:v]$(caption '81   熔日巨剑')[a];[1:v]$(caption '01   碧潮双刃')[b];[2:v]$(caption '83   沧渊权杖')[c];[3:v]$(caption '30   穿林重弩')[d];[4:v]$(caption '42   碎星长弓')[e];[a][b][c][d][e]concat=n=5:v=1:a=0[v];${tracks}[s0][s1][s2][s3][s4]concat=n=5:v=0:a=1[s]" \
    -map '[v]' -map '[s]' -shortest -c:a aac -b:a 128k -c:v libx264 -threads 2 -crf 14 -pix_fmt yuv420p -movflags +faststart public/Breakwater.mp4
