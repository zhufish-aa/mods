#!/usr/bin/env bash
# Pass the directory of the version containing the twin comets.
set -euo pipefail
prev=$(realpath "$1")
cd "$(dirname "$0")/../../Aftertides-Studio"
font=${FONT:-/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc}
title(){
    printf "pad=800:490:0:40:0x101d2d,drawtext=fontfile='%s':text='%s':fontsize=20:fontcolor=%s:x=17:y=9" "$font" "$1" "$2"
}
frames=$(ffprobe -v error -select_streams v:0 -show_entries stream=nb_frames -of csv=p=0 public/media/w7.mp4)
ffmpeg -v error -y -threads 1 -i public/Shoal.mp4 -threads 1 -i "$prev/Shoal.mp4" -filter_complex_threads 2 -filter_complex "
[0:v]$(title '新版   ·   原速有声' 0x94f8eb)[a];
[1:v]$(title '上一版' 0xd9cbf0)[b];
[a][b]vstack=shortest=1,split[normal][detail];
[detail]trim=end_frame=$frames,setpts=4*(PTS-STARTPTS),fps=30,drawbox=0:0:800:40:0x101d2d:t=fill,drawtext=fontfile='$font':text='新版   ·   7 号四分之一速':fontsize=20:fontcolor=0x94f8eb:x=17:y=9[d];
[normal][d]concat=n=2:v=1:a=0,fps=30[v];[0:a]apad[s]" -map '[v]' -map '[s]' -shortest -c:v libx264 -threads 2 -pix_fmt yuv420p -crf 15 -c:a aac -b:a 128k -movflags +faststart public/Shoal-Revision.mp4
