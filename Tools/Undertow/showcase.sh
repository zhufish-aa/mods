#!/usr/bin/env bash
# Export actual FNA + WebGL frames from the five recordings for the art guide.
set -euo pipefail
cd "$(dirname "$0")/../../Aftertides-Studio"
mkdir -p build/Undertow
font=${FONT:-/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc}
caption() {
  printf "drawtext=fontfile='%s':text='%s':fontsize=18:fontcolor=0xf4f8ff:shadowcolor=black@0.7:shadowx=1:shadowy=1:x=18:y=16" "$font" "$1"
}
shot() {
  ffmpeg -v error -y -i "public/media/w$1.mp4" -vf "select=eq(n\\,$2),crop=650:282:$3:$4,$(caption "$5")" \
      -frames:v 1 -threads 1 "build/Undertow/$6.png"
}
shot 79 6 73 86 '79   怒潮权杖' 1
shot 75 3 87 97 '75   霜焰双杖' 2
shot 50 3 90 93 '50   燧砂霰弹枪' 3
shot 43 3 86 88 '43   引雷枝' 4
shot 35 8 87 106 '35   燎原杖  ·  爆燃' 5
shot 35 54 87 106 '35   燎原杖  ·  右键喷火' 6
montage build/Undertow/{1,2,3,4,5,6}.png -background '#0b1422' -tile 1x -geometry +0+2 public/Undertow.png
ffmpeg -loglevel error -y -i public/media/w79.mp4 -i public/media/w75.mp4 -i public/media/w50.mp4 \
    -i public/media/w43.mp4 -i public/media/w35.mp4 -filter_complex \
    "[0:v]$(caption '79   怒潮权杖')[a];[1:v]$(caption '75   霜焰双杖')[b];[2:v]$(caption '50   燧砂霰弹枪')[c];[3:v]$(caption '43   引雷枝')[d];[4:v]$(caption '35   燎原杖')[e];[a][b][c][d][e]concat=n=5:v=1:a=0[v]" \
    -map '[v]' -an -c:v libx264 -threads 2 -crf 14 -pix_fmt yuv420p -movflags +faststart public/Undertow.mp4
