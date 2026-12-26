#!/usr/bin/env bash
# No post-processing. Two successive poses or two actions per row.
set -euo pipefail
cd "$(dirname "$0")/../../Aftertides-Studio"
mkdir -p build/Rush
font=${FONT:-/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc}
caption(){
    printf "drawtext=fontfile='%s':text='%s':fontsize=21:fontcolor=0xf4f8ff:shadowcolor=black@0.8:shadowx=1:shadowy=1:x=17:y=15" "$font" "$1"
}
shots(){
    local clip="public/media/w$1.mp4" prefix=${6:-$1}
    ffmpeg -loglevel error -y -i "$clip" -vf "select=eq(n\\,$2),scale=600:-2:flags=lanczos,$(caption "$4")" -frames:v 1 -threads 1 "build/Rush/${prefix}a.png"
    ffmpeg -loglevel error -y -i "$clip" -vf "select=eq(n\\,$3),scale=600:-2:flags=lanczos,$(caption "$5")" -frames:v 1 -threads 1 "build/Rush/${prefix}b.png"
}
shots 41  4 14 '41   绯烬太刀   ·   拔刀' '第二式   ·   反挑'
shots 41 26 41 '第三式   ·   重劈' '右键   ·   燎原' 41alt
shots 29  5 10 '29   岚牙飞斧   ·   旋出' '折返   ·   回手'
shots 47  3 45 '47   紫霆权杖   ·   放电' '右键   ·   雷暴'
shots 78 40 45 '78   白磷火箭筒   ·   齐射' '汇合   ·   引爆'
shots 14  5 26 '14   霜翎长弓   ·   穿透' '第三箭   ·   交错冰矢'
montage build/Rush/{41,41alt,29,47,78,14}{a,b}.png -background '#152535' -tile 2x -geometry +1+2 public/Rush.png
# Trim each decoded AAC pad to the corresponding 30 fps video frame count.
tracks=
for i in 0 1 2 3 4; do
    keys=(41 29 47 78 14)
    frames=$(ffprobe -v error -select_streams v:0 -show_entries stream=nb_frames -of csv=p=0 "public/media/w${keys[i]}.mp4")
    tracks+="[$i:a]atrim=end_sample=$((1470*frames)),asetpts=PTS-STARTPTS[s$i];"
done
ffmpeg -v error -y -i public/media/w41.mp4 -i public/media/w29.mp4 -i public/media/w47.mp4 \
    -i public/media/w78.mp4 -i public/media/w14.mp4 -filter_complex \
    "[0:v]$(caption '41   绯烬太刀')[a];[1:v]$(caption '29   岚牙飞斧')[b];[2:v]$(caption '47   紫霆权杖')[c];[3:v]$(caption '78   白磷火箭筒')[d];[4:v]$(caption '14   霜翎长弓')[e];[a][b][c][d][e]concat=n=5:v=1:a=0[v];${tracks}[s0][s1][s2][s3][s4]concat=n=5:v=0:a=1[s]" \
    -map '[v]' -map '[s]' -shortest -c:a aac -b:a 128k -c:v libx264 -threads 2 -crf 14 -pix_fmt yuv420p -movflags +faststart public/Rush.mp4
