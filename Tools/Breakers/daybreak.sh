#!/usr/bin/env bash
# Only uses the captured gameplay and the fixed-camera Effekseer passes.
set -euo pipefail
cd "$(dirname "$0")/../../Aftertides-Studio"
take=build/fx/w65-60.mp4
font=${FONT:-/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc}
label(){
    printf "drawtext=fontfile='%s':text='%s':fontsize=18:fontcolor=0xfff0cc:shadowcolor=black@0.95:shadowx=1:shadowy=1:x=18:y=14" "$font" "$1"
}
ffmpeg -v error -y -i "$take" -filter_complex_threads 2 -filter_complex "
    [0:v]select=eq(n\,48),split[game][close];
    [game]$(label '65    破晓圣剑     /     第三击')[a];
    [close]crop=400:224:214:82,scale=800:448:flags=lanczos,$(label '第 48 帧    ·    局部 2×')[b];
    [a][b]vstack" -frames:v 1 -threads 1 public/Dawnbreaker.png
ffmpeg -v error -y -i "$take" -filter_complex_threads 2 -filter_complex "
    [0:v]split=5[a][b][c][d][still];
    [a]$(label '65    破晓圣剑     /     原速')[one];
    [b]$(label '65    破晓圣剑     /     原速')[two];
    [c]setpts=4*(PTS-STARTPTS),fps=60,$(label '三连击     /     0.25×')[slow];
    [d]trim=start_frame=40:end_frame=59,crop=416:234:230:72,scale=800:450:flags=lanczos,setpts=4*(PTS-STARTPTS),fps=60,$(label '重劈     /     0.25×  局部')[crop];
    [still]trim=start_frame=48:end_frame=49,crop=416:234:230:72,scale=800:450:flags=lanczos,loop=loop=65:size=1:start=0,setpts=N/60/TB,$(label '重劈     /     第 48 帧')[hold];
    [one][two][slow][crop][hold]concat=n=5:v=1:a=0,fps=60[v];
    [0:a]atrim=end_sample=51450,asetpts=PTS-STARTPTS,aloop=loop=1:size=51450,apad[s]" \
    -map '[v]' -map '[s]' -shortest -c:v libx264 -threads 3 -crf 13 -pix_fmt yuv420p -c:a aac -b:a 160k -movflags +faststart public/Dawnbreaker.mp4
ffmpeg -v error -y -i "../Output/review-dawn-bare/Daystar.mp4" \
    -i "../Output/review-dawn-body/Daystar.mp4" -i "../Output/review-dawn-full/Daystar.mp4" \
    -i "../Output/review-dawn-stop/Daystar.mp4" -filter_complex_threads 2 -filter_complex "
    [0:v]$(label '动作    ·    无纹理')[plain];[1:v]$(label '材质    ·    无外发光')[a];
    [2:v]$(label '完整光刃')[b];[3:v]$(label '第 17 帧打断')[c];
    [plain][a][b][c]xstack=inputs=4:layout=0_0|640_0|0_360|640_360,split[normal][slow];
    [slow]setpts=4*(PTS-STARTPTS),fps=60[q];
    [normal][q]concat=n=2:v=1:a=0,fps=60[v]" -map '[v]' -an -c:v libx264 -threads 3 -crf 13 -pix_fmt yuv420p -movflags +faststart previews/Dawnbreaker-ABC.mp4
