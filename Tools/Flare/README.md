# 回潮纪 · 溯月长刀与小型仆从

[图鉴](https://zhufish-aa.github.io/mods/#w73) · [原速有声](../../Aftertides-Studio/public/Flare.mp4) · [新旧对照及长刀慢放](../../Aftertides-Studio/public/Flare-Compare.mp4) · [三只仆从换目标](../../Aftertides-Studio/public/Flare-Minions.mp4) · [十二张实帧](../../Aftertides-Studio/public/Flare.png) · [分层、转向和中断测试](../../Aftertides-Studio/previews/Flare-ABC.mp4) · [命中与落空](../../Aftertides-Studio/previews/Flare-Hits.mp4)

## 五把武器

同一个物品沿用旧存档的键、合成或掉落来源、伤害职业、基础面板、魔力和使用间隔。图鉴仍能按旧名搜索。下表从第 0 帧起按每秒 60 个逻辑帧计。列出的是固定靶的首轮接触时间，实战会随距离、敌人和武器姿态变化。

| 旧名与新入口 | 职业 | 发力和收尾 | 靶场命中帧 |
| --- | --- | --- | --- |
| 日蚀的另一端 → [73 溯月长刀](https://zhufish-aa.github.io/mods/#w73) | 近战 | 压低刀尖后转腕上挑，刃风脱手贯穿，浪头沿着切痕追上去。右键朝瞄准处重劈，刀光触底向两边分开。 | 左键 9、13，右键从自身起手算 11、13 |
| 星轨轮 → [26 铸炉重炮](https://zhufish-aa.github.io/mods/#w26) | 远程 | 枪机闭锁后第 3 帧出膛，炮身后坐，重弹带出卷烟并贯穿。接触处向前喷火，取消旧弹跳，不消耗弹药。 | 6，每 19 帧一发 |
| 白塔挽歌 → [71 日冕权杖](https://zhufish-aa.github.io/mods/#w71) | 魔法 | 前两束斜入，第三束压宽，光流从落点向上抽离。抬高施法角度时光束仍从上方落下。三段伤害系数为 0.49、0.49、0.86。 | 5、9、13，每 18 帧一轮 |
| 碎瓷小戏台 → [16 踏玉狮杖](https://zhufish-aa.github.io/mods/#w16) | 召唤 | 小玉狮先蹲下再腾身落爪。只有爪子扫过的短弧有判定，碎玉从接触点飞出。 | 16，每 36 帧一轮 |
| 风箱鳗 → [56 雷鳍杖](https://zhufish-aa.github.io/mods/#w56) | 召唤 | 小雷鳗下潜后翻身，分别从嘴前引出一束短电。尾鳍滞后摆动，蓄电时身体不碰伤敌人。 | 11、25，每 43 帧一轮 |

玉狮和雷鳗均为普通仆从，每只占一格。收杖后继续跟随、自动攻击，右键指定目标。原先瓷翼和风箱鳗的额外指挥手势退出使用。每轮动作的帧数只决定攻击节拍，维持召唤的状态仍按原规则工作。三只同类首轮依次延后 0、5、10 帧，换靶先收势，重新锁定后从起手开始。测试录像上下各为一组独立的三只仆从，先打右靶，再换左靶。

## 美术取舍与可编辑资源

参考录屏里先读出攻击方向，再看到接触和余波的节奏。对照视频从每把武器第一次施放同步起播，保留各自的靶距与镜头，声音来自新版。结束时无声慢放长刀。参考录屏的画面和音频均未写入工程。

- 刀身历史位置构成近身弧面。脱手时记下世界坐标，玩家离开后前沿和次生浪脊继续向前。二次调整提前了前沿到达远端的时间，增加沿浪尖移动的窄亮边。炮弹击中后的火团曾呈空心圆，改为偏向穿透方向的喷流，分开内焰和烟团的消散时间。
- 缩小玉狮和雷鳗的同时重算爪尖、嘴部、脊线和判定。玉狮去掉扇形落地浪，只保留短爪痕和四枚碎玉。雷鳗去掉额外的分叉链。待命、攻击、受击分开编辑，命中特效只在实际接触时生成。
- [Weapons.png](Weapons.png) 和 [Beasts.png](Beasts.png) 为 ImageGen 生成的透明素材。[import.cjs](import.cjs) 按握点、刃尖、炮口和杖尖切分并校准，分离鬃毛、前爪、躯干、鳗首和尾部。持武图的握点是 (64, 30)，工作点是 (158, 30)。
- [acts.py](acts.py) 驱动姿态、动态网格和接触线段，生成 [FlareTracks.g.cs](../../Aftertides/Items/Armory/FlareTracks.g.cs)。[Flare.cs](../../Aftertides/Items/Armory/Flare.cs) 对齐世界坐标、手臂、刀尖、击中回调和轻微震屏。[Tempest.cs](../../Aftertides/Items/Armory/Tempest.cs) 共享仆从起手、镜像与换靶控制。
- [paint.py](paint.py) 复用 [Veins](../Jet/Veins.png)、[Fibers](../Impact/Fibers.png) 和 Rill 材质。纹理在变化的网格上流动，局部亮边、碎屑和烟雾各自衰减。使用 Effekseer 1.80.8 打开 [Flare.efkpack](../../Aftertides/Assets/Effekseer/Flare.efkpack) 按 ZIP 解压后得到的任意一个 .efkefc。保留 Model、Material 和 Texture 相对路径。修改动作几何时同步更新生成器和判定，避免下次生成覆盖手工编辑。
- [sounds.py](sounds.py) 合成 20 个单声道 PCM 音效，采样率 44.1 kHz。[mix.py](../../Aftertides-Studio/recorder/mix.py) 按游戏事件还原起手、出招与命中声。图鉴默认静音，打开播放器下方的喇叭即可试听。

## 构建与验收

使用项目的 [Effekseer 工具链](../../Docs/Effekseer.zh-Hans.md) 和 [云端录制环境](../../Aftertides-Studio/README.md)。在仓库根目录运行下列命令。绘图导入需要 sharp，声音脚本需要 NumPy 和 SciPy。

```bash
python3 Tools/Flare/sounds.py
export EFK_PACK=Flare
export TAKES=Drawtide,Moonfall,Howitzer,Helios,Prayer,Pounce,Crouch,Disrupt,Glide
for mode in bare body full
do
    python3 Tools/Flare/forge.py --mode "$mode"
    node Tools/Overture/review.cjs "$mode" "flare-$mode"
done
python3 Tools/Flare/forge.py --mode full --install
node Tools/Overture/review.cjs full flare-light variant
node Tools/Overture/review.cjs full flare-stop interrupt
TAKES=Nick,Wildfire,Sunburst,Jadebreak,Ampere node Tools/Overture/review.cjs full flare-contact
python3 Aftertides-Studio/viewer/build.py
bash Aftertides-Studio/capture.sh w73,w26,w71,w16,w56 full
python3 Tools/Flare/verify.py
bash Tools/Flare/showcase.sh
bash Tools/Flare/compare.sh
python3 Aftertides-Studio/publish.py --offline
```

17 个工程在独立目录逐个重开并重导，运行时文件与构建输出逐字节一致。固定靶三连发及长刀右键共记录 29 次命中，受击声与对应工程逐帧配对。反向瞄准、目标移出索敌范围后命中声和受击特效均为零。粉色诊断线只存在于测试录像下半屏。专用服务器在没有原生渲染库的情况下仍能运行。

录制使用 Linux tModLoader 测试世界、简化套装人物、固定靶和实际武器逻辑。按每秒 60 个逻辑帧记录指令，Effekseer WebGL 渲染并合成每秒 30 帧的图鉴录像。单工程分层验收为每秒 60 帧。录像不包含游戏内震屏、随机变调和距离衰减。未在 Windows 客户端、真实手机或联机环境做实战和数值平衡测试。

### WebGL 软件渲染开销

Linux Chromium 使用 SwiftShader。分别预热十组工程后，在相同相机下每帧读回一个像素，测得下列中位耗时。WebGL 错误数为零。云端机器负载会影响结果，这些值不代表显卡、手机或 Windows 游戏性能。

| 画布 | 清屏基线 | 玉狮扑击 | 雷鳗放电 | 长刀上挑 | 单独放大重炮爆燃 |
| --- | --- | --- | --- | --- | --- |
| 800 × 450 | 1.1–1.8 ms | 11.9 ms | 10.3 ms | 23.6 ms | 81.5 ms |
| 640 × 360 | 0.7–1.2 ms | 6.6 ms | 8.0 ms | 22.4 ms | 37.0 ms |

放大查看重炮命中工程时，烟火覆盖的像素和叠层最多。纯软件播放的爆燃与长刀仍超过每帧 16.7 ms 的预算。图鉴主播放器使用完整渲染后的录像，独立特效窗口使用实时 WebGL。
