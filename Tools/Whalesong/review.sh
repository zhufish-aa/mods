#!/usr/bin/env bash
# OTHERSEA_SONG=1 bash Tools/Othersea/check.sh LIBRARY MOD
set -euo pipefail
profile=$(realpath "$1")
cd "$(dirname "$0")/../.."
mode=${2:-shipping}
key=${3:-w1}
pack=Aftertides/Assets/Effekseer/Whalesong.efkpack
if [[ $mode != shipping ]];then pack=Output/Whalesong-$mode/Whalesong.efkpack;fi
python3 Tools/Harbour/review.py "$profile" "$mode" "$key" --song "$pack"
