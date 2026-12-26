#!/usr/bin/env bash
# No post-processing. Two successive poses or two actions per row.
set -euo pipefail
cd "$(dirname "$0")/../../Aftertides-Studio"
mkdir -p build/Swell
font=${FONT:-/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc}
caption(){
    printf "drawtext=fontfile='%s':text='%s':fontsize=21:fontcolor=0xf4f8ff:shadowcolor=black@0.8:shadowx=1:shadowy=1:x=17:y=15" "$font" "$1"
}
shots(){
    local clip="public/media/w$1.mp4" prefix=${6:-$1}
    ffmpeg -loglevel error -y -i "$clip" -vf "select=eq(n\\,$2),scale=600:-2:flags=lanczos,$(caption "$4")" -frames:v 1 -threads 1 "build/Swell/${prefix}a.png"
    ffmpeg -loglevel error -y -i "$clip" -vf "select=eq(n\\,$3),scale=600:-2:flags=lanczos,$(caption "$5")" -frames:v 1 -threads 1 "build/Swell/${prefix}b.png"
}
shots 49 4 29 '49   断刻长刀   ·   上挑' '重劈出刃'
shots 74 2 4 '74   霆轨双铳   ·   击发' '贯穿'
shots 8 7 9 '08   琥萤杖   ·   俯冲投弹' '琥珀燃起'
shots 28 5 7 '28   蒸汽拳杖   ·   推进' '冲拳排气'
shots 40 8 11 '40   潮铃杖   ·   压水' '涌浪回卷'
montage build/Swell/{49,74,8,28,40}{a,b}.png -background '#152535' -tile 2x -geometry +1+2 public/Swell.png
# Trim each decoded AAC pad to the corresponding 30 fps video frame count.
tracks=
for i in 0 1 2 3 4; do
    keys=(49 74 8 28 40)
    frames=$(ffprobe -v error -select_streams v:0 -show_entries stream=nb_frames -of csv=p=0 "public/media/w${keys[i]}.mp4")
    tracks+="[$i:a]atrim=end_sample=$((1470*frames)),asetpts=PTS-STARTPTS[s$i];"
done
ffmpeg -v error -y -i public/media/w49.mp4 -i public/media/w74.mp4 -i public/media/w8.mp4 \
    -i public/media/w28.mp4 -i public/media/w40.mp4 -filter_complex \
    "[0:v]$(caption '49   断刻长刀')[a];[1:v]$(caption '74   霆轨双铳')[b];[2:v]$(caption '08   琥萤杖')[c];[3:v]$(caption '28   蒸汽拳杖')[d];[4:v]$(caption '40   潮铃杖')[e];[a][b][c][d][e]concat=n=5:v=1:a=0[v];${tracks}[s0][s1][s2][s3][s4]concat=n=5:v=0:a=1[s]" \
    -map '[v]' -map '[s]' -shortest -c:a aac -b:a 128k -c:v libx264 -threads 2 -crf 14 -pix_fmt yuv420p -movflags +faststart public/Swell.mp4
