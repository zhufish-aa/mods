#!/usr/bin/env bash
# Use the same first cast and the same wall-clock duration on both rows.
# Only the top (new) recording is audible. Cameras follow each weapon's range.
set -euo pipefail
cd "$(dirname "$0")/../../Aftertides-Studio"
font=${FONT:-/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc}
old=${1:-c89fb6b7d5e1bee96349cd64caf4e45db284cb37}
mkdir -p build/Shoal
keys=(7 10 58 64 80)
names=(苇书 风筝线 猩红回廊 夜莲籽 大海的心跳)
args=()
layers=''
label(){
    printf "drawtext=fontfile='%s':text='%s':fontsize=21:fontcolor=%s:x=%s:y=10" "$font" "$1" "$2" "$3"
}
for i in 0 1 2 3 4;do
    key=w${keys[i]}
    git show "$old:Aftertides-Studio/public/media/$key.mp4" >"build/Shoal/$key-old.mp4"
    args+=(-i "build/Shoal/$key-old.mp4")
    frames=$(ffprobe -v error -select_streams v:0 -show_entries stream=nb_frames -of csv=p=0 "public/media/$key.mp4")
    end=$((${end:-0}+frames))
    layers+="[$((i+1)):v]tpad=stop=120:stop_mode=clone,trim=end_frame=$frames,setpts=PTS-STARTPTS,pad=800:494:0:44:0x111923,$(label "旧版   ${names[i]}" 0xc3cdda 18)[old$i];"
done
ffmpeg -loglevel error -y -i public/Shoal.mp4 "${args[@]}" -filter_complex "
    ${layers}[old0][old1][old2][old3][old4]concat=n=5:v=1:a=0[lower];
    [0:v]pad=800:494:0:44:0x0c1d29,$(label '新版' 0x89f5df 18)[upper];
    [upper][lower]vstack=shortest=1,fps=30,split[realtime][slow];
    [realtime]$(label '原速  ·  新版音效' 0xd4dfed 91)[a];
    [slow]trim=end_frame=$end,setpts=4*(PTS-STARTPTS),fps=30,$(label '五把武器  ·  四分之一速' 0xd4dfed 91)[b];
    [a][b]concat=n=2:v=1:a=0,fps=30[v];[0:a]apad[a]" \
    -map '[v]' -map '[a]' -shortest -c:a aac -b:a 128k -c:v libx264 -threads 2 \
    -crf 15 -pix_fmt yuv420p -movflags +faststart public/Shoal-Compare.mp4
