#!/usr/bin/env bash
# No post-processing. Two successive poses or two actions per row.
set -euo pipefail
cd "$(dirname "$0")/../../Aftertides-Studio"
mkdir -p build/Breakers
font=${FONT:-/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc}
caption(){
    printf "drawtext=fontfile='%s':text='%s':fontsize=21:fontcolor=0xf4f8ff:shadowcolor=black@0.8:shadowx=1:shadowy=1:x=17:y=15" "$font" "$1"
}
shots(){
    local clip="public/media/w$1.mp4" prefix=${6:-$1}
    ffmpeg -loglevel error -y -i "$clip" -vf "select=eq(n\\,$2),scale=600:-2:flags=lanczos,$(caption "$4")" -frames:v 1 -threads 1 "build/Breakers/${prefix}a.png"
    ffmpeg -loglevel error -y -i "$clip" -vf "select=eq(n\\,$3),scale=600:-2:flags=lanczos,$(caption "$5")" -frames:v 1 -threads 1 "build/Breakers/${prefix}b.png"
}
shots 45 4 8 '45   熔狱链锤   ·   甩锤' '收链   ·   回击'
shots 68 5 13 '68   烈羽猎隼   ·   扑击' '翻身   ·   反扑'
shots 57 4 25 '57   绯月战镰   ·   钩挑' '第三击   ·   旋身裂斩'
shots 57 38 41 '右键   ·   脱手旋掷' '折返   ·   接镰' 57alt
shots 65 4 24 '65   破晓圣剑   ·   压刃' '终击   ·   圣光破地'
shots 55 13 22 '55   星陨魔典   ·   引星' '第三次施法   ·   群星坠落'
montage build/Breakers/{45,68,57,57alt,65,55}{a,b}.png -background '#152535' -tile 2x -geometry +1+2 public/Breakers.png
# Trim each decoded AAC pad to the corresponding 30 fps video frame count.
tracks=
for i in 0 1 2 3 4; do
    keys=(45 68 57 65 55)
    frames=$(ffprobe -v error -select_streams v:0 -show_entries stream=nb_frames -of csv=p=0 "public/media/w${keys[i]}.mp4")
    tracks+="[$i:a]atrim=end_sample=$((1470*frames)),asetpts=PTS-STARTPTS[s$i];"
done
ffmpeg -v error -y -i public/media/w45.mp4 -i public/media/w68.mp4 -i public/media/w57.mp4 \
    -i public/media/w65.mp4 -i public/media/w55.mp4 -filter_complex \
    "[0:v]$(caption '45   熔狱链锤')[a];[1:v]$(caption '68   烈羽猎隼')[b];[2:v]$(caption '57   绯月战镰')[c];[3:v]$(caption '65   破晓圣剑')[d];[4:v]$(caption '55   星陨魔典')[e];[a][b][c][d][e]concat=n=5:v=1:a=0[v];${tracks}[s0][s1][s2][s3][s4]concat=n=5:v=0:a=1[s]" \
    -map '[v]' -map '[s]' -shortest -c:a aac -b:a 128k -c:v libx264 -threads 2 -crf 14 -pix_fmt yuv420p -movflags +faststart public/Breakers.mp4
