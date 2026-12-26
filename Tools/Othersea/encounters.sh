#!/usr/bin/env bash
# Pass a profile directory produced by OTHERSEA_FAUNA=1 OTHERSEA_CAPTURE=1
# or OTHERSEA_CAPTURE=2 for just the new residents.
set -euo pipefail
build=${1:?supply the isolated test directory}/build
dst=${2:-$1}
mkdir -p "$dst"
font=${CJK_BOLD:-/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc}
encode(){
local src=$1 suffix=$2
# The harness captures 156 game ticks per trial, two ticks per frame.
draw="drawtext=fontfile=$font:fontcolor=white:box=1:boxborderw=9:boxcolor=0x081727@0.84"
two=()
for i in "${!names[@]}";do
    title="${names[i]}  ·  ${zones[i]}"
    two+=("$draw:x=35:y=29:fontsize=35:text='$title':enable='eq(floor(n/78),$i)'")
    if [[ -n $suffix ]];then
        two+=("drawtext=fontfile=$font:fontcolor=0xffe0a7:x=(w-tw)/2:y=1314:fontsize=38:text='${tips[i]}':enable='eq(floor(n/78),$i)'")
    fi
done
readargs=(-v error -y -f rawvideo -framerate 30 -pixel_format rgba -video_size 1024x576 -i "$src")
writeargs=(-an -c:v libx264 -threads 4 -preset veryfast -crf 15 -pix_fmt yuv420p -movflags +faststart)
ffmpeg "${readargs[@]}" "${writeargs[@]}" "$dst/Encounters$suffix.mp4"
captions=$(IFS=,; echo "${two[*]}")
if [[ -n $suffix ]];then captions="pad=iw:ih+76:0:0:0x081727,$captions";fi
# The aligned comparison has no interpolated or retimed frames.
ffmpeg "${readargs[@]}" -filter_complex "
 [0]crop=640:324:146:84,split[ruins][lit];
 [ruins]select='lt(mod(n,156),78)',settb=1/30,setpts=N[a];
 [lit]select='gte(mod(n,156),78)',settb=1/30,setpts=N[b];
 [a][b]vstack,scale=1280:1296:flags=neighbor,$captions,
 $draw:x=1156:y=29:fontsize=35:text='收灯',
 $draw:x=1156:y=677:fontsize=35:text='举灯',
 drawbox=y=645:h=6:color=0x0f2235:t=fill" "${writeargs[@]}" "$dst/Lamplight$suffix.mp4"
}
trial=$((1024*576*4*78*2))
if [[ -s $build/fauna.rgba ]];then
    names=(苔冠蛙 砂铃蝎 霜翎鸮 镜粉蛾 伞灯菌 赤棘猎犬 窑火面守 引潮鳗)
    zones=(丛林 沙漠 冰原 神圣地 蘑菇林 猩红地 神庙 海岸)
    [[ $(stat -c '%s' "$build/fauna.rgba") == $((trial*8)) ]]
    encode "$build/fauna.rgba" ""
fi
if [[ -s $build/residents.rgba ]];then
    names=(榛甲野猪 兰刃螳螂 金沙穿山甲 雪松猞猁 礁珠寄居蟹 晶簇矿鼹 萤伞水母 熔脊火蜥 虹角鹿 噬光七鳃 血绡蛛 缄骨弩手 逐雷隼 拾钥貂 曜石豹 沉船炮手 暮渊乌贼 寄信锦鲤)
    zones=(林地 丛林 沙漠 冰原 海岸 洞窟 蘑菇林 地狱 神圣地 腐化地 猩红地 地牢 浮空岛 旧居 神庙 碎月港湾 沉镜深渊 倒悬天海)
    tips=(
        前蹄刨地后起跑，照亮它让冲锋提前停下
        双镰举过头顶时后退，灯光能缩短突刺
        黑暗中撞墙会反滚，灯下会提前展开鳞甲
        压低身子后飞扑，举灯从它腹下穿过
        钳子松开时海珠抛出，举灯让它提前落地
        在它身边举灯，寻找这一侧尚未采走的矿脉
        举灯让正中的孢子消失，站到伞心下方
        第一枚熔核飞出后，举灯截断后两发
        鹿角压低时照亮它，它会收角跃回
        看准张口的瞬间，用灯光逼它提早退开
        灯下三束血丝收成一束，跳开正面这一击
        躲过第一箭后举灯，阻止弩手再次发射
        收翅时侧移，灯光让它提前拉起
        在它身边举灯，寻找最近一处未复苏的生境
        它腾空后会突然下压，举灯缩短它的落点
        炮口抬起时照亮它，炮弹会落在近处
        墨滴飞来后举灯，打断两侧的追射
        让它游进灯光，寻找最近一只未读的漂流瓶
    )
    [[ $(stat -c '%s' "$build/residents.rgba") == $((trial*15)) ]]
    [[ $(stat -c '%s' "$build/islands.rgba") == $((trial*3)) ]]
    encode "concat:$build/residents.rgba|$build/islands.rgba" "2"
fi
