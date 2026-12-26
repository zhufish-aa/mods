#!/usr/bin/env bash
# No post-processing. Two successive poses or two actions per row.
set -euo pipefail
cd "$(dirname "$0")/../../Aftertides-Studio"
mkdir -p build/Shoal
font=${FONT:-/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc}
caption(){
    printf "drawtext=fontfile='%s':text='%s':fontsize=21:fontcolor=0xf4f8ff:shadowcolor=black@0.8:shadowx=1:shadowy=1:x=17:y=15" "$font" "$1"
}
shots(){
    local clip="public/media/w$1.mp4" prefix=${6:-$1}
    ffmpeg -loglevel error -y -i "$clip" -vf "select=eq(n\\,$2),scale=600:-2:flags=lanczos,$(caption "$4")" -frames:v 1 -threads 1 "build/Shoal/${prefix}a.png"
    ffmpeg -loglevel error -y -i "$clip" -vf "select=eq(n\\,$3),scale=600:-2:flags=lanczos,$(caption "$5")" -frames:v 1 -threads 1 "build/Shoal/${prefix}b.png"
}
shots 7 4 8 '07   星涌法杖   ·   星弹' '贯穿   ·   星涌'
shots 10 4 5 '10   翠羽长弓   ·   离弦' '侧箭绕行'
shots 58 2 4 '58   赤膛连铳   ·   后坐' '穿透   ·   退壳'
shots 64 6 12 '64   花翎短杖   ·   上挑' '低空追射'
shots 80 7 10 '80   跃潮短杖   ·   下潜' '破水穿击'
montage build/Shoal/{7,10,58,64,80}{a,b}.png -background '#152535' -tile 2x -geometry +1+2 public/Shoal.png
# Trim each decoded AAC pad to the corresponding 30 fps video frame count.
tracks=
for i in 0 1 2 3 4; do
    keys=(7 10 58 64 80)
    frames=$(ffprobe -v error -select_streams v:0 -show_entries stream=nb_frames -of csv=p=0 "public/media/w${keys[i]}.mp4")
    tracks+="[$i:a]atrim=end_sample=$((1470*frames)),asetpts=PTS-STARTPTS[s$i];"
done
ffmpeg -v error -y -i public/media/w7.mp4 -i public/media/w10.mp4 -i public/media/w58.mp4 \
    -i public/media/w64.mp4 -i public/media/w80.mp4 -filter_complex \
    "[0:v]$(caption '07   星涌法杖')[a];[1:v]$(caption '10   翠羽长弓')[b];[2:v]$(caption '58   赤膛连铳')[c];[3:v]$(caption '64   花翎短杖')[d];[4:v]$(caption '80   跃潮短杖')[e];[a][b][c][d][e]concat=n=5:v=1:a=0[v];${tracks}[s0][s1][s2][s3][s4]concat=n=5:v=0:a=1[s]" \
    -map '[v]' -map '[s]' -shortest -c:a aac -b:a 128k -c:v libx264 -threads 2 -crf 14 -pix_fmt yuv420p -movflags +faststart public/Shoal.mp4
