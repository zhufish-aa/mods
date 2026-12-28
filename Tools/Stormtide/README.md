# 潮主战录 · 制作与复测

[战斗手册](../../Docs/Stormtide.zh-Hans.md)介绍 01 至 14 号的挑战路线、动作和反制。这里记录战斗开发、实帧回放与发行包复测方法。潮主编号从 1 开始，代码里的 `Index` 和日志里的阶段从 0 开始。全部时长以 60 Hz 为准。

## 从动作查到伤害

- 入口在 `Aftertides/Bosses/Stormtide/Director.cs`。原来的 NPC 类型、召唤物品、存档和掉落仍走潮主系统。战斗实例管理招式、阶段和目标。每次重开分配新的 `Stamp`，清除上一轮的随从和危险物。服务器同步招式、动作帧、朝向、锁定点和下一招。
- 11 至 14 号用连续位移估计拦截点。技能一旦锁定，玩家可以变向。换阶段时，`Reprise` 只保留下一招的编号。下一次锁定和抬手从头计算。起手被高伤害截断时有机会在下一阶段补完。
- `Hazards.cs` 管弹体所属的战斗、阶段、预热和有效期。`StormLimb` 由同一套关节坐标驱动画面和接触区。01 至 14 号的 `StormRound` 和 13 号的 `TimeGrain` 若没有单独预警，前两段运动不造成伤害。12 号灯碎和拳落后沿地面前进的两股油火也按这条规则处理，落点本身仍按原抬手判定。弹体绘制失败时由游戏绘制轮廓，碰撞检测独立执行。
- `Stage.cs` 负责打击声、特效、减闪和震动。`Signals.cs` 负责关节蓄力、落点接触光等提示。低特效画质仍需能看出哪一边先出手。不同 Boss 的反制测试集中在 `Checks`。例如 `ConductorCheck.cs` 逐一试射未闪躲、浮管截炮与直接飞离三条路线，同时检验双钳中央和铜管尚未发射时的判定。

## 制作资源

以下命令从仓库根目录执行。使用云环境中的 .NET 8、tModLoader、Effekseer 1.80.8 Linux、FFmpeg、Chromium、Node、sharp、playwright-core、Python 3、NumPy 和 SciPy。检查工具只在独立存档和本机回环地址运行。`AFTERTIDES_BASE` 可改指含 `activate.sh` 和 `mod.sh` 的环境目录。

```bash
source /workspace/.aftertides/activate.sh
export EFFEKSEER=/workspace/eff/editor/Effekseer1.80.8Linux/Tool/bin/Effekseer
export PYTHONDONTWRITEBYTECODE=1 OPENBLAS_NUM_THREADS=1
work=$(mktemp -d)
cast='1 2 3 4 5 6 7 8 9 10 11 12 13 14'
late='11 12 13 14'
```

`Art` 保存透明分件源图。`atlas.cjs` 按关节原点、可见边界和部件比例生成游戏图集与 `Registers.cs`。`foley.py` 输出独立单声道 44.1 kHz 战斗音效。以下两条命令会重建对应的工作树资源，单纯运行测试可以跳过。

```bash
node Tools/Stormtide/atlas.cjs
python3 Tools/Stormtide/foley.py
```

`furnace.py` 汇集 14 组运动函数和原生节点，复用 Harbour 的网格导出器、局部材质和纹理。检查时先看 `bare` 的无纹理动态几何，再看 `body` 的内部流动，最后看 `full` 的刃口、射流、颗粒、余韵。解压 `Stormtide.efkpack` 后，保持 `Model`、`Texture`、`Material` 的相对路径，可在编辑器中打开各个 `.efkefc`。改变形变或拓扑时同步改生成函数，避免下一次全量导出覆盖手工修改。

```bash
for pass in bare body full
do
    python3 Tools/Stormtide/furnace.py "$pass"
done
python3 Tools/Crest/reopen.py Output/Stormtide-full/Stormtide.efkpack
```

`--resume "Wellhead Plumb"` 可加速局部试做。`STORM_PACKS` 可指定独立输出目录，录制工具同样读取此变量。正式打包先清空这两个覆盖选项，全量导出并检查，再安装。使用 `--install` 只能安装全量 `full` 包。Windows 使用仓库的 `BuildMod.ps1`。Linux 使用同版本的 tModLoader 命令行构建。

```bash
unset STORM_PACKS STORM_REBUILD
install -m644 Output/Stormtide-full/Stormtide.efkpack Aftertides/Assets/Effekseer/Stormtide.efkpack
bash /workspace/.aftertides/mod.sh build Aftertides
export STORM_GAME=/workspace/.aftertides/lab/Mods/Aftertides.tmod
```

更新游戏内头像时，先用分件绘制静息姿态，检查通过再给第二条命令加 `--install`。旧的 16 格尺寸用于兼容血条、展示与收藏品。攻击动作直接使用分件系统。

```bash
STORM_TEST="$work/cards" STORM_LIST="$cast" bash Tools/Stormtide/check.sh cards
node Tools/Stormtide/portraits.cjs "$work/cards" Bellback Reedlight GaleKite KilnMoth Caldera Rimehart Nautarch RootOracle SunScarab Skywhale WellIris LanternSaint Chronoray Fugue
```

## 发行包验证

`STORM_TEST` 指向空目录或由脚本创建的测试目录。第一次启动会生成测试世界，随后可复用同一版本的 `Jetty-Dawn.wld` 和 `Jetty-Dawn.twld` 的副本。不要指向常用存档。每个目录保留一份最新的 `build/record.log`。检查脚本以 `Finished` 和进程退出码共同判断完成。

```bash
for d in 0 1 2
do
    for mode in release motion stress
    do
        STORM_DIFFICULTY="$d" STORM_LIST="$cast" STORM_LENGTH=1400 \
            STORM_TEST="$work/$d-$mode" bash Tools/Stormtide/check.sh "$mode"
    done
    for layout in 0 1 2
    do
        STORM_DIFFICULTY="$d" STORM_LIST="$late" STORM_LENGTH=2160 STORM_FIELD=1 \
            STORM_ARENA="$layout" STORM_TEST="$work/arena-$layout-$d" bash Tools/Stormtide/check.sh flight
    done
    STORM_DIFFICULTY="$d" STORM_LIST="$late" STORM_TEMPO=1 STORM_EXPECT=1 \
        STORM_TEST="$work/$d-tempo" bash Tools/Stormtide/check.sh motion
    STORM_DIFFICULTY="$d" STORM_LIST='1 2 3 4 5 6 7 8 9 10' STORM_FIELD=1 STORM_LENGTH=1400 \
        STORM_TEST="$work/pier-$d" bash Tools/Stormtide/check.sh stress
    STORM_DIFFICULTY="$d" STORM_LIST='6 7 8 9 10' STORM_FIELD=1 STORM_LENGTH=2160 STORM_PROGRESSION=1 \
        STORM_TEST="$work/wings-$d" bash Tools/Stormtide/check.sh flight
done
python3 Tools/Stormtide/density.py --safety "$work/arena-"?-?
python3 Tools/Stormtide/density.py --safety --suite pier "$work/pier-"?
python3 Tools/Stormtide/density.py --safety --suite wings "$work/wings-"?
```

- `release` 读取正式模组中的资源，检查跨阶段、撤退、复战、击败、旧槽位复用及后加入时的额外 AI 数据。月后四战还模拟同一服务器上的两个玩家槽位，包括新目标靠近、掉线后重新选人、队友代踩井。网络延迟和两个独立联机客户端需要另测。
- `motion` 覆盖各自的动作、攻击位置、反制和伤害窗口。`stress` 在每一阶段用五套移动输入测试左右两侧。测试中用真实的 `Player.Update`、模组 AI、弹体更新与玩家受伤流程，在测试甲板上控制每次更新的顺序。
- `flight` 在每位月后 Boss 的三个阶段，以八组飞行输入从两个方向开始。包括长距离平飞、急升降、悬停、冲刺和女巫扫帚。每次运行 36 秒，跳过入场的 73 帧。视窗以角色为中心，1536 × 864，分九条各高 96 像素的横带。`density.py` 只数中心在视窗内、当前有伤害的 `StormRound` 和 `TimeGrain`，不计静止机关、光柱、钳子、Boss 躯干和未生效的预警。末三列依次为视窗内开始运动的弹数、首帧已生效且与角色重叠的次数、其中没有独立预警的次数。
- `STORM_ARENA=1` 将测试甲板换成五层间隔 12 格的单向平台。`STORM_ARENA=2` 清空场内的支撑，角色在空中起步。两种场地都沿用相同的装备与输入策略，额外检查角色始终留在测试区域。只在临时测试世界中使用。
- `pier` 在前十战的两个阶段各跑五种输入，`wings` 在 6 至 10 号的两个阶段各跑七种，均包含左右开场。后者按进度换装，使用天使之翼或猪鲨翅膀，落地才能重新起飞，跳过女巫扫帚。检查未单独倒计时的普通弹前两段飞行能否立即伤人时，包括屏幕外的弹体。近身打击和已经完成预警的光柱另测。
- `density.py --complete` 要求单张场地的三阶段、两侧、八条路线都跑完。`--safety` 另外要求无独立预警的弹体没有首帧重叠伤害。五层平台上的 12 号还要逐场检查油火的三个运动段，战斗中分别断言前两段无伤、第三段生效。日志的 `oil` 三个数字是各段的样本数，包含画面以外的油火。
- `STORM_TEMPO` 以每秒 6000、12000、18000 的固定结算伤害调用 `StrikeNPC`，在致死前结束，检查快速转阶段是否跳过整组招式。持续压力测试和该项测试为采满时长会补充低生命值。由此取得的受击频率只表示路线压力，不能用作玩家通关率。

## 无伤路线与逐帧比对

`routes.py` 用天界星盘与飞升之证，通过方向键、跳跃、悬停、冲刺跑完大师末阶段一轮，继续到下一轮第一招开始后 38 帧。固定输入只负责演示存在的走法，不参与 Boss 决策。此项和对应录像都不回写位置、速度、无敌时间、飞行时间或生命值。装备、按键表与输入时长见 `Checks/HighFlight.cs`、`Checks/CourseNotes.cs` 和 `routes.py`。

```bash
python3 Tools/Stormtide/routes.py "$work/routes"
python3 Tools/Stormtide/routes.py "$work/escape" --arenas
python3 Tools/Stormtide/routes.py "$work/finite" --wings
# 有同一测试世界的录像记录时，可加 --world 指定测试世界所在目录。
python3 Tools/Stormtide/routes.py "$work/alignment" --match /path/to/Flight
python3 Tools/Stormtide/routes.py "$work/block" --match-block /path/to/Comparison/Cannon/Intercept
python3 Tools/Stormtide/routes.py "$work/finite-match" --match-wings /path/to/Wings/Film
```

`--wings` 的两场取大师二阶段，使用猪鲨翅膀和忍者袜。9 号必须引出光柱侧射和高空扇射，10 号必须引出高空落雨。通过贴地移动让这些招式跳过，测试会失败。单独录制用 `--capture-wing 9` 或 `--capture-wing 10`，对应的画面记录以 `w9`、`w10` 命名。

`--match` 读取同一目录下的 `w11` 至 `w14` 的 `.csv`、`.boxes`、`.hurt`。比较画面中的角色与 Boss 相对位置、速度、朝向、招式、阶段、血量、弹体数和各帧危险物外接矩形。录像数据只读，模拟不会据此修正轨迹。矩形用于核对对象位置。线段、动态关节和圆形实际判定仍通过模组执行。

`--arenas` 针对 11 至 14 号分别重放五层平台和纯空中的按键，逐场核对场地、无伤结果与最后一帧。两种地形各有独立路线，均从召唤开始。`--match-block` 核对 14 号截炮的 375 帧，随后继续走完一轮，并重放左右镜像。要检查截炮前后各一帧的按键容差，用默认的 `routes.py` 或 `--match`。

## 单招和反制复测

另外二十段常规交手、破招和受击录像使用 `takes.py` 中的按键和出手时刻。编号带 a、b 的两段按回放中的先后排列。例如 07a 向红锁射击，07b 放任绞盘收索。12 在铜灯飞出后第三帧按下扳机。射击使用游戏里的穿云鲸叉，是否击中仍取决于弹丸速度和交会位置。04a 直接通过受击接口击破护心瓷，单独检查窑狮反扑。前三战和 04a 在中途压低生命值，演示转阶段。

```bash
python3 Tools/Stormtide/takes.py "$work/ordinary" --only 07a --only 07b
python3 Tools/Stormtide/takes.py "$work/normal-checks" --match /path/to/Tracks
python3 Tools/Stormtide/takes.py "$work/clutch" --capture 07a
python3 Tools/Stormtide/review.py "$work/clutch/07a" shipping w7
```

省略 `--only` 会跑完这二十段。默认用正式模组执行 `track`，直接记录走位和碰撞。复测使用固定的随机数种子 7214，避免两次独立运行因暴击打断时刻不同而错位。复查同一个版本时，`--match` 逐字节比较这次记录和 `Tracks/编号/` 下的招式位置表、受击表、碰撞体表。`--capture` 用独立录制包渲染选定的一段。两种模式都可用 `--world` 指向同一临时测试世界所在目录。

## 原速、慢放和分层检查

`capture.sh` 在一次性目录里构建记录版。它从 tModLoader 采集动作和命中事件，用 FNA 离屏绘制场景、关节、玩家等图层，记录特效挂点和相机移动。然后由 Effekseer WebGL 实际运行导出的工程，按帧组合各层并混入战斗音效。该流程与 Windows 游戏客户端直接录屏有差异，不能据此推算客户端性能。回放文件和记录接口均不进发行包。

```bash
python3 Tools/Stormtide/routes.py "$work/organ" --capture 14
python3 Tools/Stormtide/review.py "$work/organ" shipping w14
bash Tools/Stormtide/watch.sh "$work/organ/review/shipping/w14.mp4"
python3 Tools/Stormtide/visibility.py "$work/organ/review/shipping/w14.mp4" --csv "$work/organ-heads.csv"

# 同一招的第二种走法。两次录制均从召唤起算，在第 256 帧开炮。
python3 Tools/Stormtide/routes.py "$work/intercept" --intercept
python3 Tools/Stormtide/review.py "$work/intercept" shipping w14
node Tools/Harbour/theatre.cjs "$work/organ/build/fx" "$work/organ/review/shipping" --capacity w14

# 无录影片段参数时，生成全部独立工程的离线查看器。
python3 Tools/Stormtide/review.py "$work/organ" shipping
node Tools/Harbour/lens-check.cjs "$work/organ/review/shipping/Effects.html" "$work/lens"
```

对照 `organ` 和 `intercept` 的前 375 帧。两者都用相同的镜头、难度、阶段和飞行装备，按键不同。上一次直接躲开炮口，阀门与腕炮从第 277 帧起交替回击。后一次让浮管挡在自己与炮口之间，能听到第 235 帧扣锁、第 258 帧撞碎的区别，后续四轮回击取消。第 325 帧已经开始下一招。实际发射数量、风炮判定持续时间与反击窗口由 `ConductorCheck.cs` 在战斗中单独计数。

`--capacity` 用同一套 Effekseer 播放、移动、停止和更新操作逐帧统计效果句柄、占用和剩余的粒子槽，结果写入 `w14-slots.csv`。它只需要事件记录和匹配的 `Effects.html`，不用重新编码视频。粒子余量用于排查效果漏播，不能据此判断显卡帧率。弹体数量和伤害以 `flight` 的战斗记录为准。

`visibility.py` 从实际视频中查找可能被遮住的移动弹。它把当前帧的特效挂点和可造成伤害的弹体中心配对，每轴容许一像素的取整差，跳过离画面边缘不足 14 像素的弹头。每个弹头附近最亮九个像素的平均亮度记作 `top9`。默认列出低于 108 且不与角色或敌人外接矩形重叠的帧，便于回看。低亮度只用来定位画面，不能决定材质是否合格。尤其要看万井之瞳的侧射穿过邻井时，珠弹是否仍在水柱和井沿前、玩家身后。

检查 `bare`、`body`、`full` 时，将 `shipping` 换成相应模式。片段若还用到了 Harbour 的通用命中反馈，需要先按 [Harbour 制作说明](../Harbour/README.md)生成该模式的 Harbour 包。无显示器时可用 SDL 的 dummy 驱动验证完整播放与帧时钟，画面另从同一录像提取连续关键帧检查。独立工程查看器只显示局部特效，战斗回放以实际挂点、缩放和生命周期为准。

```bash
python3 Tools/Stormtide/review.py "$work/organ" full w14
python3 Tools/Stormtide/theatre.py "$work/reel" --layers --archive "$work/reel.zip" \
    --take 大师末段 "$work/organ/review/full/w14.mp4"
mkdir -p "$work/check"
node Tools/Stormtide/verify.cjs "$work/reel/index.html" "$work/check" --quick
```

重复传入 `--take` 即可按名称添加不同片段。`--layers` 自动收录同一段的 `body` 和 `bare`。完整 14 位的回放目录可省略 `--quick` 做控件与逐帧测试。分卷复测时用 `STORM_SET="11 12 13"` 指定该卷包含的全部编号。默认通过本机回环地址读取文件，改用 `--file` 可测试本地文件权限。`--play` 会原速及四分之一速播放全部完整画面，记录解码帧数与掉帧。

## 更新 GitHub Pages 图鉴

在仓库根目录执行 `python3 Tools/Stormtide/album.py` 可从游戏的 Stormtide.efkpack 重新生成独立播放器。网页按 Boss 加载模型，材质和纹理由各工程共享。

要更新战斗录像，请在同一条命令中为全部 14 位 Boss 重复传入 `--take 名称 PROFILE/review/full/wN.mp4`。每位的第一段使用原有地址 `#bN`，后续为 `#bN-2`、`#bN-3` 等。导入器核对录制日志、动作、伤害、分辨率、帧数与音轨，用 FFmpeg 生成 H.264/AAC 片段并写入图鉴。已有对应网页转码时，可用 `--encoded 目录` 复用同名文件。

执行 `python3 Aftertides-Studio/publish.py --viewer Aftertides-Studio/public/effects.html` 重建首页。在 Aftertides-Studio 下运行 `node serve.mjs`，另开终端运行 `node stormtide.cjs` 和 `node verify.cjs`。发布内容为 public 目录的全部文件，放在 gh-pages 分支根目录，保留 .nojekyll。仅推送开发分支不会更新网站。
