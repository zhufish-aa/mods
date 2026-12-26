#!/usr/bin/env bash
# Use actual FNA + Effekseer output at its native frame rate and pixel scale.
set -euo pipefail
cd "$(dirname "$0")/../../Aftertides-Studio"
mkdir -p build/Surge
font=${FONT:-/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc}
caption() {
  printf "drawtext=fontfile='%s':text='%s':fontsize=18:fontcolor=0xf4f8ff:shadowcolor=black@0.7:shadowx=1:shadowy=1:x=18:y=16" "$font" "$1"
}
shot() {
  ffmpeg -v error -y -i "public/media/w$1.mp4" -vf "select=eq(n\\,$2),crop=740:408:$3:$4,$(caption "$5")" \
      -frames:v 1 -threads 1 "build/Surge/$6.png"
}
shot  5 31 46 20 '05   翠风刀  ·  第三刀' 1
shot 77  9 36 19 '77   霜月大剑  ·  回斩' 2
shot 51 21 48 24 '51   冰棘杖  ·  碎冰' 3
shot 54  5 34 20 '54   雷铜重铳' 4
shot 59  7 40 26 '59   陨火杖  ·  坠落' 5
shot 59 13 40 42 '59   陨火杖  ·  爆发' 6
montage build/Surge/{1,2,3,4,5,6}.png -background '#0b1422' -tile 1x -geometry +0+2 public/Surge.png
ffmpeg -loglevel error -y -i public/media/w5.mp4 -i public/media/w77.mp4 -i public/media/w51.mp4 \
    -i public/media/w54.mp4 -i public/media/w59.mp4 -filter_complex \
    "[0:v]$(caption '05   翠风刀')[a];[1:v]$(caption '77   霜月大剑')[b];[2:v]$(caption '51   冰棘杖')[c];[3:v]$(caption '54   雷铜重铳')[d];[4:v]$(caption '59   陨火杖')[e];[a][b][c][d][e]concat=n=5:v=1:a=0[v]" \
    -map '[v]' -an -c:v libx264 -threads 2 -crf 14 -pix_fmt yuv420p -movflags +faststart public/Surge.mp4
