#!/usr/bin/env bash
# Make a 60 Hz full-speed take, a silent close-up of the hands and the original again.
# All frames come from CloudStage and Effekseer. No interpolation or motion smoothing.
set -euo pipefail
cd "$(dirname "$0")/../../Aftertides-Studio"
input=build/fx/w41-60.mp4
font=${FONT:-/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc}
frames=$(ffprobe -v error -select_streams v:0 -show_entries stream=nb_frames -of csv=p=0 "$input")
label="drawtext=fontfile='$font':fontsize=22:fontcolor=0xfff4df:shadowcolor=black@0.85:shadowx=1:shadowy=2:x=22:y=17"
ffmpeg -y -v error -i "$input" -filter_complex "
    [0:v]split=3[open][close][again];
    [open]$label:text='绯烬太刀   ·   原速'[a];
    [close]split=2[combo][alt];
    [combo]trim=end_frame=69,crop=512:288:86:104,scale=800:450:flags=lanczos[hand];
    [alt]trim=start_frame=69,setpts=PTS-STARTPTS,crop=640:360:104:16,scale=800:450:flags=lanczos[fire];
    [hand][fire]concat=n=2:v=1:a=0,settb=1/60,setpts=N,
        $label:text='拔刀   ·   0.25×':enable='lt(n,20)',
        $label:text='反撩   ·   0.25×':enable='between(n,20,39)',
        $label:text='重劈   ·   0.25×':enable='between(n,40,68)',
        $label:text='燎原   ·   0.25×':enable='gte(n,69)',
        setpts=4*PTS,tpad=stop_mode=clone:stop=3,fps=60,trim=end_frame=$((frames*4))[b];
    [again]$label:text='绯烬太刀   ·   原速'[c];
    [a][b][c]concat=n=3:v=1:a=0[v];
    [0:a]atrim=end_sample=$((frames*735)),asplit=2[start][end];
    [start]apad=pad_len=$((frames*4*735))[gap];
    [gap][end]concat=n=2:v=0:a=1[s]" \
    -map '[v]' -map '[s]' -c:v libx264 -threads 2 -crf 14 -pix_fmt yuv420p -r 60 \
    -c:a aac -b:a 128k -movflags +faststart public/Katana.mp4
