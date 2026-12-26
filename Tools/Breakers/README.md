# 回潮纪 · 熔狱链锤与四把新武器

[本期图鉴](https://zhufish-aa.github.io/mods/#w45) · [五把原速有声](../../Aftertides-Studio/public/Breakers.mp4) · [十二张实帧](../../Aftertides-Studio/public/Breakers.png) · [分层与慢放](../../Aftertides-Studio/previews/Breakers-ABC.mp4) · [连发命中与反向落空](../../Aftertides-Studio/previews/Breakers-Hits.mp4)

五把沿用旧存档键、掉落与合成入口、基础伤害、魔力和使用间隔。攻击动作和命中区域重新设计。图鉴可搜索旧中文名和英文名。下表的时间从施放当帧 0 开始，每秒 60 个逻辑帧。

| 图鉴 | 操作、动力与收势 | 固定靶实测命中帧 |
| --- | --- | --- |
| [45 熔狱链锤](https://zhufish-aa.github.io/mods/#w45) | 手腕领起锁链，锤头滞后，从背后越过肩膀。甩直时锤头先撞，反手猛拉时再撞。链节沿弧长排布，锁链本身没有伤害 | 9、14，隔 24 帧重复 |
| [68 烈羽猎隼](https://zhufish-aa.github.io/mods/#w68) | 振翅爬升，收拢初级飞羽俯冲，翻身回扑。近翼和远翼分开变形。无目标时跟随主人，右键指定猎物。只在掠过时沿身体路径判定 | 9、23，隔 35 帧重复 |
| [57 绯月战镰](https://zhufish-aa.github.io/mods/#w57) | 上挑、回劈、旋身。第三击依次掀起三道刃风。右键放出回旋镰，离手期间隐藏手中版本，收势回到当前手位 | 5、25、43，右键在 66 帧施放，71 帧击中 |
| [65 破晓圣剑](https://zhufish-aa.github.io/mods/#w65) | 肩后蓄势，下压停刃后上挑。最后一劈加重下沉，冲击前沿依次推出六股向上崩裂的光刃。保留灵液破甲 | 7、22、44 |
| [55 星陨魔典](https://zhufish-aa.github.io/mods/#w55) | 掌上翻页，左右交替引落星火。第三次施法从三个高度和方向引落三颗。翻页随人，落点固定在施法时选中的位置 | 8、26、44 |

圣剑和魔典都由原先的多发弹体改为一次挥击或施法对每个目标结算一次。圣剑前两击的伤害系数为 1.38，终击为 2.07。魔典前两次为 1.47，第三次为 2.04。战镰保留第三击加成和右键倍率。链锤去回分开结算。固定靶只用于核对动作与反馈时序，未据此推断实战 DPS。

## 编辑与复现

将 [Breakers.efkpack](../../Aftertides/Assets/Effekseer/Breakers.efkpack) 按 ZIP 解压，保留相对目录。用 Effekseer 1.80.8 打开任一 .efkefc。改工程前请另存副本，重建会覆盖输出。运行时用 Model 动画网格表现弧面、形变和局部器物，用 Sprite、Ribbon 表现散射和余迹。主体网格和接触采样都来自 [swings.py](swings.py)，游戏在 [Breakers.cs](../../Aftertides/Items/Armory/Breakers.cs) 使用同一帧、同一锚点和镜像方向。服务器只计算判定和动作。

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
