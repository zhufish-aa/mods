#!/usr/bin/env bash
# No post-processing. Two successive poses or two actions per row.
set -euo pipefail
cd "$(dirname "$0")/../../Aftertides-Studio"
mkdir -p build/Tempest
font=${FONT:-/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc}
caption(){
    printf "drawtext=fontfile='%s':text='%s':fontsize=21:fontcolor=0xf4f8ff:shadowcolor=black@0.8:shadowx=1:shadowy=1:x=17:y=15" "$font" "$1"
}
shots(){
    local clip="public/media/w$1.mp4" prefix=${6:-$1}
    ffmpeg -loglevel error -y -i "$clip" -vf "select=eq(n\\,$2),scale=600:-2:flags=lanczos,$(caption "$4")" -frames:v 1 -threads 1 "build/Tempest/${prefix}a.png"
    ffmpeg -loglevel error -y -i "$clip" -vf "select=eq(n\\,$3),scale=600:-2:flags=lanczos,$(caption "$5")" -frames:v 1 -threads 1 "build/Tempest/${prefix}b.png"
}
shots 33 8 18 '33   烬山巨剑   ·   上挑剑气' '横斩   ·   贯穿'
shots 33 27 30 '第三击   ·   重劈' '离刃   ·   破阵' 33alt
shots 48 6 13 '48   冥锋剑杖   ·   飞剑穿刺' '凌空折返   ·   俯冲'
shots 32 5 7 '32   碧牙蛇杖   ·   蓄势' '扑咬   ·   毒牙'
shots 39 4 8 '39   暴风权杖   ·   起风' '风眼   ·   二段卷击'
shots 23 5 10 '23   极霜法杖   ·   首发' '第三发   ·   重冰枪'
montage build/Tempest/{33,33alt,48,32,39,23}{a,b}.png -background '#152535' -tile 2x -geometry +1+2 public/Tempest.png
# Trim each decoded AAC pad to the corresponding 30 fps video frame count.
tracks=
for i in 0 1 2 3 4; do
    keys=(33 48 32 39 23)
    frames=$(ffprobe -v error -select_streams v:0 -show_entries stream=nb_frames -of csv=p=0 "public/media/w${keys[i]}.mp4")
    tracks+="[$i:a]atrim=end_sample=$((1470*frames)),asetpts=PTS-STARTPTS[s$i];"
done
ffmpeg -v error -y -i public/media/w33.mp4 -i public/media/w48.mp4 -i public/media/w32.mp4 \
    -i public/media/w39.mp4 -i public/media/w23.mp4 -filter_complex \
    "[0:v]$(caption '33   烬山巨剑')[a];[1:v]$(caption '48   冥锋剑杖')[b];[2:v]$(caption '32   碧牙蛇杖')[c];[3:v]$(caption '39   暴风权杖')[d];[4:v]$(caption '23   极霜法杖')[e];[a][b][c][d][e]concat=n=5:v=1:a=0[v];${tracks}[s0][s1][s2][s3][s4]concat=n=5:v=0:a=1[s]" \
    -map '[v]' -map '[s]' -shortest -c:a aac -b:a 128k -c:v libx264 -threads 2 -crf 14 -pix_fmt yuv420p -movflags +faststart public/Tempest.mp4
