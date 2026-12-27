# 余下 15 把武器的 Effekseer 工程

[只看这 15 把](https://zhufish-aa.github.io/mods/?set=crest#w11) · [原速与音效](../../Aftertides-Studio/public/Crest.mp4) · [与旧版对照](../../Aftertides-Studio/public/Crest-Compare.mp4) · [三只仆从换靶](../../Aftertides-Studio/public/Crest-Minions.mp4) · [游戏资源包](../../Aftertides/Assets/Effekseer/Crest.efkpack)

范围取自 `391ae45` 的武器清单。原有 69 把已接入 Effekseer，保留已有的工程、独立素材包和实录，包括 21 号霜旋刃和 65 号破晓圣剑。本次接入 3 把远程、1 把魔法和 11 把召唤武器。物品和职业沿用旧存档，所有仆从仍各占一格，持续跟随，失去增益时退场。没有改 Boss。

在图鉴暂停录像，点「独立特效」，可以用同一帧、同一速度查看「完整动作」。切到「游戏视野」能对照录像中的位置。「上一击」「下一击」按实际命中定位。「回到录像对照这一帧」会带着选定的帧号和速度回到实录。直接关闭窗口会回到打开前的录像位置。「命中特写」适合看接触和碎片，可能截去较远的发射端。单选工程只看局部运动，音效在录像的扬声器按钮开启。

## 动作与反馈

| 编号 | 主动作 | 命中后和出手后的运动 |
|---|---|---|
| 02 打水漂的月亮 | 掷出月片，依次点水。右键抬腕引水，月片从上方砸下 | 月片向前时，旧水花留在落点。右键的水面先下压再顶起，水珠脱离后继续下落 |
| 11 削风燕 | 手腕下压、回挑，两道风刃错时穿过目标。右键从杖尖直射 | 刃锋先过，刃面收窄，缺口留在后缘。右键的风压前沿与后方风道分开推进 |
| 18 沸石荚 | 炮管后坐，黑色熔石带火飞出 | 命中先迸出短亮口，熔岩随后竖直喷起，较重的石块回落。斜射也保持重力方向 |
| 82 穿梭 | 弓梢分别跟随三支箭的起射方向。右键开弓蓄力，去程水蓝、折返金色 | 折返时重取玩家位置，不接回去程的旧拖尾。穿透的亮点留在被扫到的敌人身上 |
| 04 背钟小工 | 举钟后手腕回弹，小蟹伸钳前撞 | 钳尖敲出短促金屑，尘土晚半拍落下 |
| 12 纸上晴空 | 纸翼侧折，收成窄锋俯冲 | 翼尖扫过后展开，纸屑顺势翻飞 |
| 20 小小火山 | 熔螺吐出炽热煤块，壳口反冲 | 红芯先裂，炭火沿射向洒落，余烬留在路径上 |
| 24 雪印 | 雪兔收腿跃起，在落脚处踏碎冰面 | 兔子已经蹬离，冰片还在分开、崩裂 |
| 36 负阳虫 | 甲虫在身前推起琥珀，跟着冲过去 | 琥珀棱面随滚动转明转暗，撞击落下硬质小片 |
| 44 瞳孔里的魟 | 镜魟侧身，青光在真实折点转为紫光 | 转折处保留短暂棱面，接触位置崩出冷暖晶屑 |
| 52 偷秒狐 | 狐狸压低身子穿过敌人，足下由橙转青 | 足印停在原地，回身时重新确定移动方向 |
| 60 绯宴孔雀 | 每根尾羽各自开合、回弹，沿原有攻击方向刺出 | 侧羽先收，羽尖的短亮点在命中位置剥离 |
| 72 守塔人 | 猫头鹰提灯沿视线扫射，光束长度受实墙限制 | 碰墙的微尘和打中敌人的闪点、声音分别触发 |
| 76 一尾两乡 | 两条小鱼交替冲刺，各自保留冷暖水迹 | 薄水膜先鼓起再开口，破裂后只留下小水滴 |
| 84 应鲸弦 | 拨弦，幼鲸贴身游过再折返。指令让幼鲸从标记下方跃出 | 喷水留在跃出点，尾鳍继续拍动，回身再命中时另发一次短响 |

## 复看三个时间点

下表按 60 Hz 逻辑刻计数，首刻为 `t0`。录像和完整动作的计数器从第 1 帧开始，画面帧号等于逻辑刻加一。窗口中的局部工程仍按 Effekseer 的零起点显示。

| 操作 | 游戏时刻 | 工程或参数 |
|---|---|---|
| 02 右键 | t90 手上出现水膜，t101 月片触敌，t104 出水，t110 水柱达到高位 | `Palm` 跟随手掌，`Plummet` 锁在落点。查看 `Waterline` 与 `Whitewater0…2` 的分离时间。命中水沫为 `Dewbreak` |
| 18 第一次开火 | t0 炮口点火，t6 第一次触敌，t7 从落点开始喷发 | `Kindling`、`Meltstrike` 与 `Fumarole` 分开触发。改变目标距离会改变 `FlightTicks`，喷发按剩余时间调整速度。观察 `Ignition` 和四组 `Cinder` |
| 82 第一轮三射与右键 | t3、7、11 依次离弦，t15、19、23 触敌。t92 开始拉大弓，t110 发射，t122 转向，t126 回程触敌 | `Trebled/String` 配合 `Shuttle`。转向时改用 `Gilt` 和 `Comet`，沿 `WhaleArrow.Sample` 重新采样前端和尾端 |

## 打开和编辑

将 [Crest.efkpack](../../Aftertides/Assets/Effekseer/Crest.efkpack) 当作 ZIP 解到新目录，保留 `Model`、`Texture`、`Material` 的相对位置。用 Effekseer 1.80.8 打开目录根部的任意 `.efkefc`。例如 `Plummet.efkefc` 可观察从落石到涌水的变化，应鲸弦的身体、游动、指令跃出与接触水花可分别打开 `Bluecalf`、`Skim`、`Blowhole`、`Soundwave`。游戏按投射物状态组装这些部件。

- [工程对应表](../../Aftertides-Studio/viewer/crest.py)列出每把武器使用的工程名。游戏入口见 [Crest.cs](../../Aftertides/Items/Armory/Crest.cs)、[CrestFriend.cs](../../Aftertides/Items/Armory/CrestFriend.cs)、[CrestWhale.cs](../../Aftertides/Items/Armory/CrestWhale.cs) 和 [CrestBalance.cs](../../Aftertides/Items/Armory/CrestBalance.cs)。C# 槽位从 0 开始，图鉴编号从 1 开始。
- 五张 ImageGen 素材原图保存在本目录。用 `rig.json` 调整关节，`import.cjs` 中的取样框和握点决定手持图的朝向及比例。手臂、武器、受力前沿和飞散物各有自己的位置和时间。
- `spray.py` 控制出手和手持武器，`flock.py` 控制仆从和附属攻击，`blows.py` 控制接触。几何源数据经项目的模型写入器导出为 Effekseer 动态网格，材质和粒子继续独立运算。修改网格形变时改源参数再导出。调整节点时间、透明度、粒子或材质可直接在编辑器里做。重新构建前另存手改工程。
- `surfacing.py` 只调整本包的 `Rill.efkmat`。可在材质编辑器查看两组方向和速度不同的 UV 滚动、局部噪声偏移与边缘削薄。刃口外形由网格控制。工程不读取预览视频或整招序列帧。
- `sounds.py` 用固定随机种子合成 44.1 kHz 单声道音效。每位玩家独立计算同种仆从的音量与亮度，同伴在 8 刻内的重复打击声、10 刻内的重复出手声可共用一次起音。同一只的连续两击仍保留。游戏中的伤害计时独立运行。

### 单独延后水花

复制 `Surf.efkefc` 及其依赖。只把 `Spatter` 的生成开始时间从 2 改为 5，或在 `Surf.efkproj` 中将该节点 `GenerationTimeOffset` 的中心、最小和最大值都改为 5。用同一轨迹回放 02，主水面和接触时间保持原位，只有离开水面的细小飞沫稍晚出现。测试后恢复原文件。

![同一次落水，上一行是随包版本，下一行只把脱离延后了 3 刻](../../Aftertides-Studio/previews/Crest-Edit.png)

## 重建与复验

使用 Python 3、NumPy、SciPy、Node.js、sharp 和 Effekseer 1.80.8。模型写入器和基础材质来自同仓库的 Undertow 工具目录。使用 Linux 编辑器原生回放还需要 .NET 8 SDK、Xvfb、xauth 和 OpenGL 3.3。下列命令在仓库根目录执行。将 `EFFEKSEER` 指向编辑器可执行文件。

```bash
export EFFEKSEER=/path/to/Effekseer
python3 Tools/Crest/forge.py --mode bare
python3 Tools/Crest/forge.py --mode body
python3 Tools/Crest/forge.py --mode full --install
python3 Tools/Crest/sounds.py
python3 Tools/Crest/reopen.py
python3 Tools/Crest/Reference/render.py --output Output/Crest-editor
```

`bare` 保留关节轮廓和实际运动，去掉纹理与辉光。`body` 保留表面材质，关闭外光与附加粒子。`full` 交付完整节点。三个目录都在 `Output` 下。再次构建会重写对应目录。参数 `--install` 会更新游戏包和物品资源。只查看个别工程时可以使用 `PROJECTS=Surf,Plummet python3 Tools/Crest/forge.py --mode full`，独立输出到 `Crest-full-study`。检查包内的特定工程可运行 `python3 Tools/Crest/Reference/render.py Surf Plummet`。

### 实录与对照

按[图鉴构建说明](../../Aftertides-Studio/README.md)准备 tModLoader、测试世界、Chromium、playwright-core 和 FFmpeg。Linux 上用 `bash /workspace/.aftertides/mod.sh build Aftertides` 和 `bash /workspace/.aftertides/mod.sh check` 验证正常游戏包。以下录制器另外构建测试包，使用临时的渲染和声音调用记录。录制只读取独立测试世界，采用固定视角和简化的套装、手臂及场景。

```bash
cd Aftertides-Studio
ids=w2,w4,w11,w12,w18,w20,w24,w36,w44,w52,w60,w72,w76,w82,w84
mkdir -p build
set -o pipefail
bash capture.sh "$ids" full 2>&1 | tee build/crest-normal.log
python3 ../Tools/Crest/verify.py build/fx --log build/crest-normal.log
STUDIO_PASS=body STUDIO_MODE=detail node recorder/composite.cjs ${ids//,/ }
```

标准录制更新 `public/media` 下的 15 段视频和 `viewer/tracks` 下的控制指令。控制指令仅记录游戏实际调用，如播放、位置、朝向、缩放、变色、停止，播放时重新计算每一帧。独立播放器与录像使用同一批工程。轨迹不参与游戏伤害计算。只改图鉴或工程资源时，依次运行 `python3 viewer/build.py` 和 `python3 publish.py --offline`。

重放 `body` 复用本次的 FNA 画面与事件，输出到 `build/fx/w编号-60.mp4`。可换成 `bare` 看无纹理动作。下一次录制会刷新 `build/fx`，请先将要保留的片段和事件另存。环境变量 `STUDIO_CASE` 会自动选择 detail 模式，变体不会写回公开影片或正式动作轨迹。

| STUDIO_CASE | 录制列表 | 复查项 |
|---|---|---|
| left | 上述 15 把 | 向左上瞄准，角色、握把与出手方向一起翻转 |
| day | 上述 15 把 | 明亮场景的轮廓和受击亮度 |
| miss | 上述 15 把 | 无目标或瞄空时不得冒出命中反馈 |
| cancel | 上述 15 把 | t12 停手、撤掉仆从，已脱离的碎片独立结束 |
| near、far | w2,w11,w18,w82 | 靶心距离分别为 58 和 695 游戏像素 |
| wall | w72 | t6 在扫射中插入实体墙，观察灯光截断和墙面碎光 |
| crowd | w4,w12,w20,w24,w36,w44,w52,w60,w72,w76,w84 | 三只同种仆从，t91 换靶 |
| swarm | w44,w60,w84 | 八只同种仆从，复查遮挡与声音叠放 |

以扫射遇墙为例，仍在 `Aftertides-Studio` 目录内运行。

```bash
STUDIO_CASE=wall bash capture.sh w72 detail 2>&1 | tee build/crest-wall.log
python3 ../Tools/Crest/verify.py build/fx --case wall --log build/crest-wall.log
```

用下列命令可另行导出两段对照视频。原速 `Crest-ABC.mp4` 从上到下为保留主体、完整效果、反向瞄准。`Crest-Hits.mp4` 从上到下为命中和落空。对照视频只放完整命中一栏的声音。制作时在同一临时目录下建立 `ship-b`、`ship-a`、`left`、`miss`、`crowd`、`original`，分别存放标准版、主体、反向、落空、三只仆从和旧图鉴片段，统一命名为 `w编号.mp4`。从仓库根目录执行下列命令。旧影片按原 30 帧播放，其余按 60 帧播放。

```bash
python3 Tools/Crest/showcase.py /path/to/takes poster main compare minions layers hits
```

### 独立复查战斗记录

使用同版本 tModLoader 分别从 `391ae45` 和当前分支构建两个正式的 `Aftertides.tmod`，保存在不同目录。在云端仓库根目录执行以下命令。它会复制测试世界，用原封不动的两个正式包各运行一次相同输入，检查物品数据、逐刻 NPC 生命、玩家位置、弹药、法力、仆从占位、活跃投射物的伤害、位置、速度、存活时间、AI 状态和此次武器的伤害事件。仅允许这 15 个物品的贴图路径改变。

```bash
source /workspace/.aftertides/activate.sh
python3 Tools/Crest/Reference/combat.py /path/before/Aftertides.tmod /path/after/Aftertides.tmod \
  --cases normal left near far crowd swarm cancel wall miss
```

### 浏览器回归

在 `Aftertides-Studio` 运行 `node serve.mjs`，另开终端运行 `node crest.cjs`。可以用 `ONLY=11,82 node crest.cjs` 缩小范围。测试会检查手机窗口、帧号、音效开关、独立播放器、寻帧与反向拖动的确定性、画面边界和所有部件。输出到 `build/crest`。用 `node crest-cost.cjs` 测量预热后的完整动作，或在 swarm 录制后传入 `build/fx/w44.json build/fx/w60.json build/fx/w84.json` 评估八只仆从。

## 本次核验范围

- 工程已重开。Effekseer 1.80.8 在独立目录重新读取 90 个工程和 626 个依赖。
- 编辑器已播放。Linux OpenGL 下导出 [90 个局部工程的定格](../../Aftertides-Studio/previews/Crest-Editor.jpg)，共检查 2,027 帧。浏览器另检查局部工程与完整动作合计 4,280 帧。
- 游戏已验证的部分包括 Linux tModLoader 构建、专用服务器载入、84 把武器的基线对照，以及反向、远近、换靶、密集召唤、取消、遇墙和落空。15 把常规录制共 87 次命中，落空为 0 次。图鉴由游戏事件和离屏场景配合 WebGL 生成。
- Windows DX11 客户端、多人联机和目标设备性能未验证。
