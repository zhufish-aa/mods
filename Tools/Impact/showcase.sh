#!/usr/bin/env bash
# No post-processing. Two successive poses or two actions per row.
set -euo pipefail
cd "$(dirname "$0")/../../Aftertides-Studio"
mkdir -p build/Impact
font=${FONT:-/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc}
caption(){
    printf "drawtext=fontfile='%s':text='%s':fontsize=21:fontcolor=0xf4f8ff:shadowcolor=black@0.8:shadowx=1:shadowy=1:x=17:y=15" "$font" "$1"
}
shots(){
    local clip="public/media/w$1.mp4"
    ffmpeg -loglevel error -y -i "$clip" -vf "select=eq(n\\,$2),scale=600:-2:flags=lanczos,$(caption "$4")" -frames:v 1 -threads 1 "build/Impact/$1a.png"
    ffmpeg -loglevel error -y -i "$clip" -vf "select=eq(n\\,$3),scale=600:-2:flags=lanczos,$(caption "$5")" -frames:v 1 -threads 1 "build/Impact/$1b.png"
}
shots 69  4  9 '69   圣铸巨锤   ·   砸落' '余震   ·   炸岩'
shots 61 14 25 '61   爆裂拳铠   ·   上勾' '第三拳   ·   轰击'
shots 38  2 32 '38   翠隼狙击枪   ·   贯穿' '右键   ·   破片弹'
shots 3   5  8 '03   沧泉杖   ·   喷涌' '水冠   ·   碎落'
shots 63 11 62 '63   夜裁魔剑   ·   三连坠剑' '右键   ·   终裁'
montage build/Impact/{69,61,38,3,63}{a,b}.png -background '#152535' -tile 2x -geometry +1+2 public/Impact.png
# Trim each decoded AAC pad to the corresponding 30 fps video frame count.
tracks=
for i in 0 1 2 3 4; do
    keys=(69 61 38 3 63)
    frames=$(ffprobe -v error -select_streams v:0 -show_entries stream=nb_frames -of csv=p=0 "public/media/w${keys[i]}.mp4")
    tracks+="[$i:a]atrim=end_sample=$((1470*frames)),asetpts=PTS-STARTPTS[s$i];"
done
ffmpeg -v error -y -i public/media/w69.mp4 -i public/media/w61.mp4 -i public/media/w38.mp4 \
    -i public/media/w3.mp4 -i public/media/w63.mp4 -filter_complex \
    "[0:v]$(caption '69   圣铸巨锤')[a];[1:v]$(caption '61   爆裂拳铠')[b];[2:v]$(caption '38   翠隼狙击枪')[c];[3:v]$(caption '03   沧泉杖')[d];[4:v]$(caption '63   夜裁魔剑')[e];[a][b][c][d][e]concat=n=5:v=1:a=0[v];${tracks}[s0][s1][s2][s3][s4]concat=n=5:v=0:a=1[s]" \
    -map '[v]' -map '[s]' -shortest -c:a aac -b:a 128k -c:v libx264 -threads 2 -crf 14 -pix_fmt yuv420p -movflags +faststart public/Impact.mp4
