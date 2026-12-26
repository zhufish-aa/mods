# 回潮纪 · 熔狱链锤与四把新武器

[本期图鉴](https://zhufish-aa.github.io/mods/#w45) · [五把原速有声](../../Aftertides-Studio/public/Breakers.mp4) · [十二张实帧](../../Aftertides-Studio/public/Breakers.png) · [分层与慢放](../../Aftertides-Studio/previews/Breakers-ABC.mp4) · [连发命中与反向落空](../../Aftertides-Studio/previews/Breakers-Hits.mp4)

五把沿用旧存档键、掉落与合成入口、基础伤害、魔力和使用间隔。攻击动作和命中区域重新设计。图鉴可搜索旧中文名和英文名。下表的时间从施放当帧 0 开始，每秒 60 个逻辑帧。

| 图鉴 | 操作、动力与收势 | 固定靶实测命中帧 |
| --- | --- | --- |
| [45 熔狱链锤](https://zhufish-aa.github.io/mods/#w45) | 手腕领起锁链，锤头滞后，从背后越过肩膀。甩直时锤头先撞，反手猛拉时再撞。链节沿弧长排布，锁链本身没有伤害 | 9、14，隔 24 帧重复 |
| [68 烈羽猎隼](https://zhufish-aa.github.io/mods/#w68) | 振翅爬升，收拢初级飞羽俯冲，翻身回扑。近翼和远翼分开变形。无目标时跟随主人，右键指定猎物。只在掠过时沿身体路径判定 | 9、23，隔 35 帧重复 |
| [57 绯月战镰](https://zhufish-aa.github.io/mods/#w57) | 上挑、回劈、旋身。第三击依次掀起三道刃风。右键放出回旋镰，离手期间隐藏手中版本，收势回到当前手位 | 5、25、43，右键在 66 帧施放，71 帧击中 |
| [65 破晓圣剑](https://zhufish-aa.github.io/mods/#w65) | 肩后蓄势，下压停刃后上挑。三击分别破出 4、3、6 道金色光刃，终击冲得最高。保留灵液破甲 | 7、22、44 |
| [55 星陨魔典](https://zhufish-aa.github.io/mods/#w55) | 掌上翻页，左右交替引落星火。第三次施法从三个高度和方向引落三颗。翻页随人，落点固定在施法时选中的位置 | 8、26、44 |

圣剑和魔典都由原先的多发弹体改为一次挥击或施法对每个目标结算一次。圣剑前两击的伤害系数为 1.38，终击为 2.07。魔典前两次为 1.47，第三次为 2.04。战镰保留第三击加成和右键倍率。链锤去回分开结算。固定靶只用于核对动作与反馈时序，未据此推断实战 DPS。

## 65 号的破地光刃

[60 帧原速与四分之一速](../../Aftertides-Studio/public/Dawnbreaker.mp4) · [第 48 帧原比例与局部](../../Aftertides-Studio/public/Dawnbreaker.png) · [动作、材质、完整效果与打断](../../Aftertides-Studio/previews/Dawnbreaker-ABC.mp4) · [命中与反向挥空](../../Aftertides-Studio/previews/Dawnbreaker-Hits.mp4)

下劈、反挑、重劈分别打开 `Sunfall`、`Sunsurge`、`Daystar`。[daybreak.py](daybreak.py) 采样剑尖生成挥动面。三击分别从工程帧 8、6、10 开始破地，沿用 [swings.py](swings.py) 的 `fissure`，每隔 1.14 帧推进 53 像素。每道光刃的 5 帧判定和宽度 34 像素都没有改动。重新导出的 `BreakerTracks.g.cs` 与上一版逐字节一致。

|终击工程帧|实录帧|画面与判定|
|---|---|---|
|10|44|剑尖压下，第一处 Bed 和 Whitebreak 照亮刃根。Fault 随破地播放。只有击中才触发 Rayburst 和命中声。|
|14|48|前四道光刃高度错开。DawnEdge 保持白金刃线，Sunsteel 塑造暗面，Quartz 采样局部笔触，Conduction 用 Rill 让光沿刃面上行。|
|18–22|52–56|前方继续破地，后方刃背先消退。Spit 按各自离开刃面的速度飞出。最后一道判定到第 20 帧，随后只剩收尾。|

本次重录的两段 60 帧视频与确认的预览逐字节一致。固定靶命中帧为 7、22、44，反向挥空没有命中特效或命中声。两段录制的破地音都出现在 8、23、44 帧。4 个相关工程在独立目录用 Effekseer 1.80.8 命令行重开，重导出的运行数据一致。640 × 360 的 Chromium SwiftShader 同步读回测试中，三个单独挥击的帧耗时中位数依次为 8.6、6.9、9.8 毫秒，终击第 8–16 帧的中位数为 22 毫秒。游戏实机帧率未测。

复现分层视频时，在下方构建循环中每次导出后执行 `EFK_PACK=Breakers PROJECTS=Daystar node Tools/Overture/review.cjs "$mode" "dawn-$mode"`，再在图鉴构建完成后执行以下命令。录制器会重建本地录制缓存。

```bash
EFK_PACK=Breakers PROJECTS=Daystar node Tools/Overture/review.cjs full dawn-stop interrupt
bash Aftertides-Studio/capture.sh w65 detail
bash Tools/Breakers/daybreak.sh
```

## 57 号的第三击

[60 帧原速、四分之一速和局部定格](../../Aftertides-Studio/public/Scarlet.mp4) · [第 51 帧和原比例画面](../../Aftertides-Studio/public/Scarlet.png) · [同步分层与打断](../../Aftertides-Studio/previews/Scarlet-ABC.mp4) · [固定靶与反向挥空](../../Aftertides-Studio/previews/Scarlet-Hits.mp4)

打开 `Breakers.efkpack` 中的 `Reaping.efkefc`。下面的帧号从旋斩开始计数。固定靶实录中，旋斩从第 38 帧开始。游戏和特效共用 [scarlet.py](scarlet.py) 的 `launch`、`controls` 和 `edge`。三道刃风的起点横坐标为 134、199 和 264 像素，依次延迟 1.5 帧。每道判定仍使用原先的 5 帧扫掠和 29 像素宽度。重新生成的 [BreakerTracks.g.cs](../../Aftertides/Items/Armory/BreakerTracks.g.cs) 与修改前逐字节一致。

|工程帧|实录帧|观察重点|
|---|---|---|
|8|46|第一道从刃根展开。HonedEdge 沿实际判定轨迹前进，受光宽度在两端收窄。内侧的切口不参与外刃形变。|
|13|51|第一道开始变薄，第二道通过峰值，第三道仍在抬升。GarnetBody 的暗面衬出 SplitFaces 的断面，Cleavage 和 Refraction 只在刃身上取样局部笔触。|
|15–18|53–56|内侧侵蚀先于白刃。Wake 采样较早的刃面，Spall 继承剥离点速度。三个 Cut spark 发射器各带一条短寿命子 Ribbon。最后一帧收净。|

[可编辑材质 Garnet](Garnet.efkmat) 从 Rill 分出独立图。Capillaries 节点以两组不同速度的 Panner 驱动 Bias 和 Glaze，RG 只扰动内流，透明度平方保留暗部。修改 UV 和遮罩时在解包目录的 Material 下操作，保留同级 Texture 目录，再将保存的材质放回本目录。网格离线生成，Effekseer 在运行时逐帧播放顶点动画、计算材质和生成独立粒子。视频只用于检查。

第一版在无抗锯齿的游戏画面中出现刃尖断点和高频杂点。减少细纹覆盖，改用倾斜断面控制明暗，最后两个采样点再收尖。固定靶在第 5、25、43、71 帧同时触发 Drain 和命中声。反向打空时两者均未触发。上下对照视频左声道为上方固定靶，右声道为下方挥空。

本轮用 Effekseer 1.80.8 命令行重开并导出工程。Linux tModLoader 负责动作、判定、音效事件和 FNA 场景，Effekseer WebGL 依照事件逐帧合成。640 × 360 Chromium SwiftShader 预热一轮，每帧绘制后同步读回一个像素，19 帧中位耗时 9.5 毫秒，第 8–16 帧中位 16.0 毫秒，WebGL 无报错。此数据只反映本次软件渲染。未测试 Windows DX11 客户端、编辑器 GUI 播放或多人联机。

复现专用对照时，在下方构建循环每次导出后另执行 `EFK_PACK=Breakers PROJECTS=Reaping TAKES=Reaping node Tools/Overture/review.cjs "$mode" "scarlet-$mode"`。完成正式安装和图鉴构建后执行以下命令。录制器会重建本地录制缓存。

```bash
EFK_PACK=Breakers PROJECTS=Reaping TAKES=Reaping node Tools/Overture/review.cjs full scarlet-stop interrupt
bash Aftertides-Studio/capture.sh w57 detail
bash Tools/Breakers/scarlet.sh
```

## 编辑与复现

将 [Breakers.efkpack](../../Aftertides/Assets/Effekseer/Breakers.efkpack) 按 ZIP 解压，保留相对目录。用 Effekseer 1.80.8 打开任一 .efkefc。改工程前请另存副本，重建会覆盖输出。运行时用 Model 动画网格表现弧面、形变和局部器物，用 Sprite、Ribbon 表现散射和余迹。主体网格和接触采样由 [swings.py](swings.py)、[daybreak.py](daybreak.py) 和 [scarlet.py](scarlet.py) 生成，游戏在 [Breakers.cs](../../Aftertides/Items/Armory/Breakers.cs) 使用同一帧、同一锚点和镜像方向。服务器只计算判定和动作。

- [Arms.png](Arms.png) 和 [Flight.png](Flight.png) 是本期 ImageGen 生成的 1024 × 1536 RGBA 透明原画。[import.cjs](import.cjs) 分离图层并清理透明边缘。握柄与工作点在持武图中相距 94 像素。魔典另以书脊定位。锤头、飞镰、猎隼身体、翅膀分别裁成 146 × 146、254 × 144、182 × 55、168 × 102 的贴图。飞羽沿翼根弯曲，翻转和俯冲分别驱动俯仰与拍翼。
- [finish.py](finish.py) 复用 [Rush 的原始笔触](../Rush/Strokes.png) 和 [表面处理](../Rush/surface.py)。768 × 768 的 Strokes 以白色 RGB 和亮度 Alpha 保存局部笔触。刃口、火焰、冷光和风带按不同速度滚动并扰动 UV。Rill 使用仓库内的 [原生材质](../LavaFang/Rill.efkmat)。Glaze、Bias 和 Grain 取自模组 Ossuary 和 Spray 的 RGBA 图集，Plasma 和 Mote 由 Overture 的 SVG 导出。资源映射见 [art.py](../Undertow/art.py)。
- [sounds.py](sounds.py) 生成 20 个 44.1 kHz 单声道 PCM 音效。每把武器有独立的出招和命中声。游戏中按声源位置播放并轻微变调。图鉴使用 [mix.py](../../Aftertides-Studio/recorder/mix.py) 复现每帧音量与时间，省略距离衰减、随机变调和客户端震屏。重击反馈受降低闪光和简化特效设置控制。

在仓库根目录按 [Effekseer 环境说明](../../Docs/Effekseer.zh-Hans.md) 设置 EFFEKSEER 并装好 Python、Node 和录制依赖。先做无纹理和无外发光检查，再安装完整版。

```bash
python3 Tools/Breakers/sounds.py
export EFK_PACK=Breakers
for mode in bare body full
do
    python3 Tools/Breakers/forge.py --mode "$mode"
    node Tools/Overture/review.cjs "$mode" "breakers-$mode"
done
python3 Tools/Breakers/forge.py --mode full --install
node Tools/Overture/review.cjs full breakers-light variant
node Tools/Overture/review.cjs full breakers-stop interrupt
python3 Aftertides-Studio/viewer/build.py
bash Aftertides-Studio/capture.sh w45,w68,w57,w65,w55 full
python3 Tools/Breakers/verify.py
bash Tools/Breakers/showcase.sh
python3 Aftertides-Studio/publish.py --offline
```

## 验收

原速与四分之一速检查了固定机位的动作、关闭外发光、完整材质、换向浅底和中断版本。第一轮战镰起手过早触发命中，第二轮将首次判定延后到发力段。魔典落点的水平亮线改成弯曲的碎光。第二轮两颗陨星在小画面重叠，第三轮分开了起点和来路。对照视频的下半屏用粉色标出有效判定，猎隼没有目标时只显示待机动作。

[时序检查](verify.py)记录到 33 次出招声和 22 次命中。每次命中反馈都与对应的命中声出现在同一逻辑帧。反向瞄准打空时保留 27 次出招声，没有命中声或命中特效。图鉴 105 段录像均通过解码检查，五把武器的独立播放器均通过手机视口原速和四分之一速播放检查。

在 Linux Chromium 的 SwiftShader 软件渲染器上逐个预热 13 组独立动作，逐帧渲染并同步读回一个像素。800 × 450 下各动作的单帧耗时中位数为 6.0 至 17.9 毫秒，600 × 338 下为 4.3 至 17.4 毫秒。最重的圣剑终击在这两档均超出每帧 16.7 毫秒，未检测到 WebGL 错误。这组数据只供比较图鉴中单个工程的开销，游戏里的同屏战斗帧率还需实机测量。

18 个工程经 1.80.8 命令行重开，重新导出的运行数据和打包前逐一比对。录像中场景和示意护甲用 Linux tModLoader 离屏 FNA 绘制，握点和上身倾角取自动作代码，前臂为示意。特效由官方 WebGL 运行时重放模组事件。Windows BuildMod.ps1 依赖本地盘符的 dotnet.exe，尚未验证 Windows 原生 DX11、图形编辑器播放、多人联机和实体手机。
