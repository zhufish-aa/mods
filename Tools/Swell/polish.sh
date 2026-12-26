#!/usr/bin/env bash
# Side-by-side timing check of every weapon covered by LayerBalance.
set -euo pipefail
cd "$(dirname "$0")/../../Aftertides-Studio"
font=${FONT:-/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc}
old=${1:-ff2c41a735ff1cb1592e69068c5b3c885ba35bf6}
keys=(31 81 73 71 9 42 7 53 59 25 17 13 19 21 22 27 37 67 5 77 62 69 61 63 41 47 78 65 33 39 26 1 30)
out=build/Swell/polish
mkdir -p "$out"
python3 - <<'PY' >"$out/weapons.txt"
from pathlib import Path
from publish import catalog
for row in sorted(catalog(Path('..'))['weapons'],key=lambda w:w['id']):
    print(row['name'])
PY
mapfile -t names <"$out/weapons.txt"
label(){
    printf "pad=800:490:0:40:0x101e2b,drawtext=fontfile='%s':text='%s':fontsize=19:fontcolor=%s:x=18:y=10" "$font" "$1" "$2"
}
frames(){
    ffprobe -v error -select_streams v:0 -show_entries stream=nb_frames,r_frame_rate -of csv=p=0 "$1"
}
: >"$out/order.txt"
for i in "${keys[@]}";do
    git show "$old:Aftertides-Studio/public/media/w$i.mp4" >"$out/w$i-old.mp4"
    src="public/media/w$i.mp4"
    [[ $(frames "$src") == $(frames "$out/w$i-old.mp4") ]] || { echo "Retimed take w$i" >&2; exit 1; }
    ffmpeg -loglevel error -y -threads 1 -i "$src" -threads 1 -i "$out/w$i-old.mp4" -filter_complex_threads 1 -filter_complex "
        [0:v]$(label "调整后     $i    ${names[i-1]}" 0x89f5df)[now];
        [1:v]$(label "调整前     $i    ${names[i-1]}" 0xc3cdda)[then];
        [now][then]vstack=shortest=1[both]" -map '[both]' -an -pix_fmt yuv420p -threads 2 -c:v libx264 -crf 16 -preset veryfast "$out/$i.mp4"
    echo "file '$i.mp4'" >>"$out/order.txt"
done
ffmpeg -loglevel error -y -f concat -safe 0 -i "$out/order.txt" -c copy -movflags +faststart public/Swell-Polish.mp4
