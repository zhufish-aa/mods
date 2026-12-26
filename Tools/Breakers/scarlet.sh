#!/usr/bin/env bash
# Review only. All inputs are rendered takes, none are shipped in the mod.
set -euo pipefail
cd "$(dirname "$0")/../../Aftertides-Studio"
font=${FONT:-/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc}
label(){
    printf "drawtext=fontfile='%s':text='%s':fontsize=18:fontcolor=0xfff4e7:shadowcolor=black@0.95:shadowx=1:shadowy=1:x=18:y=13" "$font" "$1"
}
take=build/fx/w57-60.mp4
ffmpeg -v error -y -i "$take" -filter_complex_threads 2 -filter_complex "
    [0:v]split=4[a][b][c][d];
    [a]$(label '57   绯月战镰    ·    原速')[normal];
    [b]setpts=4*(PTS-STARTPTS),fps=60,$(label '完整连招    ·    0.25×')[slow];
    [c]trim=start_frame=45:end_frame=59,crop=320:180:342:90,scale=800:450:flags=lanczos,setpts=4*(PTS-STARTPTS),fps=60,$(label '第三击    ·    0.25×  局部')[crop];
    [d]trim=start_frame=51:end_frame=52,crop=320:180:342:90,scale=800:450:flags=lanczos,loop=loop=96:size=1:start=0,setpts=N/60/TB,$(label '猩红月牙    ·    第 51 帧')[still];
    [normal][slow][crop][still]concat=n=4:v=1:a=0,fps=60[v];[0:a]apad[audio]" \
    -map '[v]' -map '[audio]' -shortest -c:v libx264 -threads 2 -crf 14 -pix_fmt yuv420p -c:a aac -b:a 144k -movflags +faststart public/Scarlet.mp4

# Keep the original resolution above the detail crop. No interpolation
# between ticks, colour grading, retouching or post-process glow.
ffmpeg -v error -y -i "$take" -filter_complex_threads 2 -filter_complex "
    [0:v]select=eq(n\\,51),split[game][close];
    [game]$(label '57   绯月战镰    ·    第三击')[a];
    [close]crop=320:180:342:90,scale=800:450:flags=lanczos,$(label '第 51 帧    ·    局部 2.5×')[b];
    [a][b]vstack" -frames:v 1 -threads 1 public/Scarlet.png

# In each fixed-camera pass, run once in real time and then at quarter speed.
ffmpeg -v error -y -i ../Output/review-scarlet-bare/Reaping.mp4 \
    -i ../Output/review-scarlet-body/Reaping.mp4 -i ../Output/review-scarlet-full/Reaping.mp4 \
    -i ../Output/review-scarlet-stop/Reaping.mp4 -filter_complex_threads 2 -filter_complex "
    [0:v]$(label '无纹理动作')[plain];[1:v]$(label 'A    材质  ·  无外发光')[a];
    [2:v]$(label 'B    完整工程')[b];[3:v]$(label 'C    第 14 帧打断')[c];
    [plain][a][b][c]xstack=inputs=4:layout=0_0|640_0|0_360|640_360,split[normal][slow];
    [slow]setpts=4*(PTS-STARTPTS),fps=60[q];
    [normal][q]concat=n=2:v=1:a=0,fps=60[v]" -map '[v]' -an -c:v libx264 -threads 2 -crf 13 -pix_fmt yuv420p -movflags +faststart previews/Scarlet-ABC.mp4
