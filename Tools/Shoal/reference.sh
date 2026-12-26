#!/usr/bin/env bash
# Same playback clock. Loop shorter references, with no retiming.
set -euo pipefail
cd "$(dirname "$0")/../../Aftertides-Studio"
font=${FONT:-/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc}
keys=(7 10 58 64 80)
bench=(43 42 50 56 79)
names=(星涌法杖 翠羽长弓 赤膛连铳 花翎短杖 跃潮短杖)
previous=(引雷枝 碎星长弓 燧砂霰弹枪 雷鳍杖 怒潮权杖)
args=()
layers=''
label(){
    printf "pad=800:494:0:44:0x111923,drawtext=fontfile='%s':text='%s':fontsize=21:fontcolor=%s:x=18:y=10" "$font" "$1" "$2"
}
for i in 0 1 2 3 4; do
    clip="public/media/w${keys[i]}.mp4"
    frames=$(ffprobe -v error -select_streams v:0 -show_entries stream=nb_frames -of csv=p=0 "$clip")
    args+=(-i "$clip" -stream_loop -1 -i "public/media/w${bench[i]}.mp4")
    a=$((i*2))
    layers+="[$a:v]$(label "本期   ${keys[i]}   ${names[i]}" 0x89f5df)[v$i];"
    layers+="[$a:a]atrim=end_sample=$((1470*frames)),asetpts=PTS-STARTPTS[s$i];"
    layers+="[$((a+1)):v]trim=end_frame=$frames,setpts=PTS-STARTPTS,$(label "参照   ${bench[i]}   ${previous[i]}" 0xd4dfed)[r$i];"
    layers+="[v$i][r$i]vstack=shortest=1[m$i];"
done
ffmpeg -v error -y "${args[@]}" -filter_complex "${layers}[m0][s0][m1][s1][m2][s2][m3][s3][m4][s4]concat=n=5:v=1:a=1[v][a]" \
  -map '[v]' -map '[a]' -c:a aac -b:a 128k -c:v libx264 -threads 2 -crf 15 -pix_fmt yuv420p \
  -movflags +faststart public/Shoal-Reference.mp4
