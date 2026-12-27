#!/usr/bin/env bash
# Use the local video clock. A headless CI worker can set SDL_VIDEODRIVER
# and SDL_AUDIODRIVER to dummy. Do not seek, skip or coalesce review frames.
set -euo pipefail
for take in "$@";do
  test -s "$take"
  ffprobe -v error -select_streams v:0 -show_entries stream=nb_frames,r_frame_rate,width,height -of csv=p=0 "$take"
  for speed in 1 4; do
    echo "$take • 1/$speed speed"
    # On a software-only wide display conversion to the SDL surface
    # can overrun the audio clock. Keep every frame, optionally scale
    # the display only. The source and the final MP4 stay untouched.
    display=
    if [[ ${STORM_DISPLAY:-} =~ ^[1-9][0-9]*$ ]];then
      display="scale='min(iw,$STORM_DISPLAY)':-2:flags=fast_bilinear,"
    fi
    if (( speed==1 )); then options=(-vf "${display}null")
    else options=(-an -vf "${display}setpts=4*PTS");fi
    ffplay -hide_banner -stats -loglevel info -threads 3 -autoexit -noframedrop -sync video "${options[@]}" "$take" 2>&1 |
      tr '\r' '\n' | awk '/fd=/ {line=$0} /[Ee]rror|invalid/{print;fail=1} END{print line;exit(fail||!length(line))}'
  done
done
