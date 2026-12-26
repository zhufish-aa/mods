#!/usr/bin/env bash
# Matched camera, capture and contact timing. Slow motion repeats frames
# without interpolating the spray. Sound plays only at the original speed.
set -euo pipefail
cd "$(dirname "$0")/../../Aftertides-Studio"
font=${FONT:-/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc}
old=${1:-a389a301dd475abd29021b468f7e3c1c543daf30}
mkdir -p build/Breakwater
git show "$old:Aftertides-Studio/public/media/w83.mp4" >build/Breakwater/geyser-prev.mp4
label(){
    printf "drawtext=fontfile='%s':text='%s':fontsize=22:fontcolor=%s:x=%s:y=10" "$font" "$1" "$2" "$3"
}
ffmpeg -v error -y -i public/media/w83.mp4 -i build/Breakwater/geyser-prev.mp4 -filter_complex "
    [0:v]pad=800:494:0:44:0x0c1d29,$(label '83   沧渊权杖    /    新版' 0x8df1df 18)[new];
    [1:v]pad=800:494:0:44:0x111923,$(label '83   沧渊权杖    /    上一版' 0xc4ccda 18)[old];
    [new][old]vstack=shortest=1,split[normal][slow];
    [normal]$(label '原速   ·   有声' 0xf5f8ff 'w-tw-18')[a];
    [slow]trim=end_frame=28,setpts=4*(PTS-STARTPTS),fps=30,$(label '四分之一速' 0xf5f8ff 'w-tw-18')[b];
    [a][b]concat=n=2:v=1:a=0,fps=30[v];[0:a]apad[s]" \
    -map '[v]' -map '[s]' -shortest -c:a aac -b:a 128k -c:v libx264 -threads 2 \
    -crf 14 -pix_fmt yuv420p -movflags +faststart public/Breakwater-83.mp4
