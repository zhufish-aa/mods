#!/usr/bin/env bash
# OTHERSEA_MOON=1 bash Tools/Othersea/check.sh path/to/SubworldLibrary.tmod path/to/Aftertides.tmod
# bash Tools/Moonfall/review.sh <the isolated profile printed by check.sh>
set -euo pipefail
profile=$(realpath "$1")
repo=$(cd "$(dirname "$0")/../.." && pwd)
cd "$repo"
d="$profile/build/fx"
test -s "$d/w1.json"
test -s "$d/moon.rgba"
ffmpeg -v error -y -f rawvideo -pixel_format rgba -video_size 1024x576 -framerate 60 -i "$d/moon.rgba" \
  -c:v libx264rgb -crf 0 -preset ultrafast -threads 3 "$d/w1.mkv"
touch "$profile/temporary.profile"
mode=${2:-shipping}
pack="Aftertides/Assets/Effekseer/Moonfall.efkpack"
if [[ $mode != shipping ]];then pack="Output/Moonfall-$mode/Moonfall.efkpack";fi
python3 Tools/Harbour/review.py "$profile" "$mode" w1 --moonfall "$pack"
