#!/usr/bin/env bash
# Use the same first cast and the same wall-clock duration on both rows.
# Only the top (new) recording is audible. Cameras follow each weapon's range.
set -euo pipefail
cd "$(dirname "$0")/../../Aftertides-Studio"
font=${FONT:-/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc}
old=${1:-3019cbf9744883b156152adfb7dd9bf8c774872f}
mkdir -p build/Flare
keys=(73 26 71 16 56)
names=(日蚀的另一端 星轨轮 白塔挽歌 碎瓷小戏台 风箱鳗)
args=()
layers=''
label(){
    printf "drawtext=fontfile='%s':text='%s':fontsize=21:fontcolor=%s:x=%s:y=10" "$font" "$1" "$2" "$3"
}
for i in 0 1 2 3 4;do
    key=w${keys[i]}
    git show "$old:Aftertides-Studio/public/media/$key.mp4" >"build/Flare/$key-old.mp4"
    args+=(-i "build/Flare/$key-old.mp4")
    frames=$(ffprobe -v error -select_streams v:0 -show_entries stream=nb_frames -of csv=p=0 "public/media/$key.mp4")
    if ((i==0));then end=$frames;fi
    layers+="[$((i+1)):v]trim=end_frame=$frames,setpts=PTS-STARTPTS,pad=800:494:0:44:0x111923,$(label "旧版   ${names[i]}" 0xc3cdda 18)[old$i];"
done
ffmpeg -loglevel error -y -i public/Flare.mp4 "${args[@]}" -filter_complex "
    ${layers}[old0][old1][old2][old3][old4]concat=n=5:v=1:a=0[lower];
    [0:v]pad=800:494:0:44:0x0c1d29,$(label '新版' 0x89f5df 18)[upper];
    [upper][lower]vstack=shortest=1,fps=30,split[realtime][sword];
    [realtime]$(label '原速  ·  新版音效' 0xd4dfed 91)[a];
    [sword]trim=end_frame=$end,setpts=4*(PTS-STARTPTS),fps=30,$(label '溯月长刀  ·  四分之一速' 0xd4dfed 91)[b];
    [a][b]concat=n=2:v=1:a=0,fps=30[v];[0:a]apad[a]" \
    -map '[v]' -map '[a]' -shortest -c:a aac -b:a 128k -c:v libx264 -threads 2 \
    -crf 15 -pix_fmt yuv420p -movflags +faststart public/Flare-Compare.mp4
