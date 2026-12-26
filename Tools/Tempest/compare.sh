#!/usr/bin/env bash
# Pass the previous Tempest.mp4 as the only argument. Keep both captures at
# native size, show every original frame, and play only the new sound events.
set -euo pipefail
previous=$(realpath "${1:?Pass the old Tempest.mp4}")
cd "$(dirname "$0")/../../Aftertides-Studio"
font=${FONT:-/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc}
frames(){
    ffprobe -v error -select_streams v:0 -show_entries stream=nb_frames -of csv=p=0 "$1"
}
test "$(frames "$previous")" = "$(frames public/Tempest.mp4)"
end=$(frames public/media/w33.mp4)
label(){
    printf "drawtext=fontfile='%s':text='%s':fontsize=21:fontcolor=%s:x=%s:y=10" "$font" "$1" "$2" "$3"
}
ffmpeg -loglevel error -y -i public/Tempest.mp4 -i "$previous" -filter_complex "
    [0:v]pad=800:494:0:44:0x0c1d29,$(label '新版' 0x89f5df 18)[upper];
    [1:v]pad=800:494:0:44:0x111923,$(label '上一版' 0xc3cdda 18)[lower];
    [upper][lower]vstack=shortest=1,split[realtime][sword];
    [realtime]$(label '原速  ·  新版音效' 0xd4dfed 91)[a];
    [sword]trim=end_frame=$end,setpts=4*(PTS-STARTPTS),fps=30,$(label '巨剑三连  ·  四分之一速' 0xd4dfed 91)[b];
    [a][b]concat=n=2:v=1:a=0[v];[0:a]apad[a]" \
    -map '[v]' -map '[a]' -shortest -c:a aac -b:a 128k -c:v libx264 -threads 2 \
    -crf 15 -pix_fmt yuv420p -movflags +faststart public/Tempest-Compare.mp4
