#!/usr/bin/env bash
# Use the same first cast and the same wall-clock duration on both rows.
# Only the top (new) recording is audible. Cameras follow each weapon's range.
set -euo pipefail
cd "$(dirname "$0")/../../Aftertides-Studio"
font=${FONT:-/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc}
old=${1:-16526da6dd4bc36020ab61f006464b7e19f71ae3}
mkdir -p build/Breakwater
keys=(81 1 83 30 42)
names=(断缆 磬壳 双汐书 乘风种荚 深井重光)
args=()
layers=''
label(){
    printf "drawtext=fontfile='%s':text='%s':fontsize=21:fontcolor=%s:x=%s:y=10" "$font" "$1" "$2" "$3"
}
for i in 0 1 2 3 4;do
    key=w${keys[i]}
    git show "$old:Aftertides-Studio/public/media/$key.mp4" >"build/Breakwater/$key-old.mp4"
    args+=(-i "build/Breakwater/$key-old.mp4")
    frames=$(ffprobe -v error -select_streams v:0 -show_entries stream=nb_frames -of csv=p=0 "public/media/$key.mp4")
    if ((i<2));then end=$((${end:-0}+frames));fi
    layers+="[$((i+1)):v]tpad=stop=120:stop_mode=clone,trim=end_frame=$frames,setpts=PTS-STARTPTS,pad=800:494:0:44:0x111923,$(label "旧版   ${names[i]}" 0xc3cdda 18)[old$i];"
done
ffmpeg -loglevel error -y -i public/Breakwater.mp4 "${args[@]}" -filter_complex "
    ${layers}[old0][old1][old2][old3][old4]concat=n=5:v=1:a=0[lower];
    [0:v]pad=800:494:0:44:0x0c1d29,$(label '新版' 0x89f5df 18)[upper];
    [upper][lower]vstack=shortest=1,fps=30,split[realtime][sword];
    [realtime]$(label '原速  ·  新版音效' 0xd4dfed 91)[a];
    [sword]trim=end_frame=$end,setpts=4*(PTS-STARTPTS),fps=30,$(label '巨剑与双刃  ·  四分之一速' 0xd4dfed 91)[b];
    [a][b]concat=n=2:v=1:a=0,fps=30[v];[0:a]apad[a]" \
    -map '[v]' -map '[a]' -shortest -c:a aac -b:a 128k -c:v libx264 -threads 2 \
    -crf 15 -pix_fmt yuv420p -movflags +faststart public/Breakwater-Compare.mp4
