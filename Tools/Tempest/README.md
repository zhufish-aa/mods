# 回潮纪 · 烬山巨剑与四把新武器

[图鉴](https://zhufish-aa.github.io/mods/#w33) · [新旧同帧对比](../../Aftertides-Studio/public/Tempest-Compare.mp4) · [原速有声](../../Aftertides-Studio/public/Tempest.mp4) · [巨剑双靶实录](../../Aftertides-Studio/public/Tempest-Range.mp4) · [十二张实帧](../../Aftertides-Studio/public/Tempest.png) · [无纹理、主体、完整、换向、中断和慢放](../../Aftertides-Studio/previews/Tempest-ABC.mp4) · [固定靶与反向落空](../../Aftertides-Studio/previews/Tempest-Hits.mp4)

五把沿用原物品键、掉落与合成入口、职业、基础伤害、魔力和使用间隔。图鉴能用旧名搜索。攻击范围、伤害段数和动作按新武器设计。下表的实测帧从第一次施放的第 0 帧计，每秒 60 帧。移动的敌人会改变实际接触时刻。

| 原名与图鉴入口 | 职业 | 动作与命中窗口 | 固定靶命中帧 |
| --- | --- | --- | --- |
| 蚀日双弧 → [33 烬山巨剑](https://zhufish-aa.github.io/mods/#w33) | 近战 | 拖刃上挑、回身横斩、举剑下砸。三击分别在局部第 8、8、12 帧放出上挑刃浪、贯穿横锋和重劈剑气。每击对同一目标结算一次，伤害系数为 1.85、1.85、2.54。 | 16、36、62 |
| 无火龛 → [48 冥锋剑杖](https://zhufish-aa.github.io/mods/#w48) | 召唤 | 飞剑穿过目标，剑柄带着剑尖在上方转向再俯冲。第 7 至 13 帧和第 24 至 29 帧由剑身扫过的线段判定。42 帧一轮。 | 8、25，每 42 帧重复 |
| 寄生兰 → [32 碧牙蛇杖](https://zhufish-aa.github.io/mods/#w32) | 召唤 | 头部先后撤再咬合，颈部压缩传到尾部。只有第 10 至 19 帧张口扑咬的前端带伤害，附加中毒。 | 11、47、83 |
| 云海号角 → [39 暴风权杖](https://zhufish-aa.github.io/mods/#w39) | 魔法 | 杖尖扬风，瞄准点的龙卷从下往上展开。第 5 帧起风柱可以命中，第 14 帧重开判定。两段各为 0.85。 | 5、14，每 23 帧重复 |
| 霜弦 → [23 极霜法杖](https://zhufish-aa.github.io/mods/#w23) | 魔法 | 三支冰枪交替凝结，在第 5、11、17 帧从上、下、中路发射。命中附加霜火，穿透时同一支对同一目标只结算一次。伤害系数为 0.78、0.78、0.95。 | 7、13、19，每 23 帧重复 |

两种召唤物各占一栏，均使用原版右键指定攻击目标。旧版两把召唤杖的额外标记手势退出使用。多只仆从初次锁定时分批待命，避免从一个已经有伤害的动作中途起步。测试用的固定靶不能替代装备成长、实际走位与多目标伤害平衡测试。

巨剑在主图鉴中的靶距为 32 格。另录制了一组双靶实测，近靶 10 格，远靶 68 格。三击分别在第 7、29、54 帧命中近靶，第 27、45、74 帧命中远靶。第一击脱手后角色在测试中后撤约 70 像素，剑气的世界坐标原点保持不动。飞出去的剑气与当次挥砍共用命中次数，穿过多个目标时各自结算一次。

## 第二轮动作与材质

对照视频上方为新版，下方为上一版。两段保留同样的机位、游戏动作、目标和命中时间，只播放新版音效。五把武器原速结束后，按四分之一速静音回看巨剑三连。录屏参考只用于分析动作与时间差，图鉴和工程都没有嵌入参考画面、模型或音频。

- **烬山巨剑**。蓄力亮点沿实际剑锋上行。切入后，近身刃迹仍由剑尖历史位置驱动，离刃的热浪从放手处继续向前。上挑时热浪向后翻卷，横斩把低处的火流拉长，重劈的下沿先压低再回卷。高温位置沿刃口移动，冷却的尾端裂成数股细流。火屑在脱离时继承前沿与切向速度。
- **冥锋剑杖**。飞剑先穿过目标，身后的切口才沿飞行轨迹拉开。剑首转向时只保留薄薄的刃迹，第二击沿俯冲方向撕开更深的切口。
- **碧牙蛇杖**。发力从尾端传向头部，毒液由上下颚的轨迹拉开。合口后余滴靠惯性飞出，蛇身收回时不会把余滴带走。
- **暴风权杖**。气流先从下方卷入。近侧较亮，背风面较暗，每一股气流以自己的速度升高和脱离。第二段风压把碎屑抛到外圈，风柱从下方收散。
- **极霜法杖**。冷气由杖尖向上、下和正前方凝结。冰枪射出时才长到全尺寸，枪身沿途剥落小片，接触点另行长出破裂的冰晶。

## 编辑与复现

按 ZIP 格式解开 [Tempest.efkpack](../../Aftertides/Assets/Effekseer/Tempest.efkpack)，保留目录结构。使用 Effekseer 1.80.8 打开任一 `.efkefc`。直接编辑前请另存工程，生成脚本会重写输出。

- [Weapons.png](Weapons.png) 和 [Familiars.png](Familiars.png) 是本批由 ImageGen 生成的透明原画。[import.cjs](import.cjs) 依原画量取握柄和工作点，把持武图统一到握点 (64, 30)、刃尖或杖尖 (158, 30)。蛇首、鳞片、飞剑、冰晶分别切出。
- [acts.py](acts.py) 生成动作、动态网格和判定。修改 `pose`、`crest`、`rapier`、`coils`、`whirl` 或 `needle` 后，用 `--install` 同步更新 [游戏动作采样](../../Aftertides/Items/Armory/TempestTracks.g.cs)。[Tempest.cs](../../Aftertides/Items/Armory/Tempest.cs) 负责放置工程、切换周期、持武和命中反馈。
- [paint.py](paint.py) 在网格上处理鳞片的弧长采样、咬合变形、刃口亮面和碎屑发射。本轮用 [Fibers](../Impact/Fibers.png) 和 [Veins](../Jet/Veins.png) 的 ImageGen 局部纹理处理飞沫、碎冰和烟气，底层沿用 [Rush 的表面处理](../Rush/surface.py) 及 Rill 材质。用网格切线生成局部法线，按这一段的实际弧长限制宽度。编辑器里可单独隐藏 Undercurrent、Shreds、EdgeLight 或 Spray。[导出工具](../Undertow/build.py) 按可选的 layer_order 排序，未指定顺序的工程仍按首次出现顺序排列。强光层可以单独关闭，粒子仅从运动中的局部结构或实际命中点放出。
- [sounds.py](sounds.py) 合成 22 个 44.1 kHz 单声道 PCM 音效。游戏按位置播放，命中声和命中特效共用事件。巨剑向使用者提供轻微镜头反馈，终击加重。简化特效或减少闪光时抑制震动。网页录像按 [mix.py](../../Aftertides-Studio/recorder/mix.py) 混音，省略随机变调、距离衰减和震屏。

从仓库根目录运行，环境见 [Effekseer 说明](../../Docs/Effekseer.zh-Hans.md) 和 [云端录制说明](../../Aftertides-Studio/README.md)。音效需要 NumPy 和 SciPy，图像导入需要 sharp。

```bash
python3 Tools/Tempest/sounds.py
export EFK_PACK=Tempest
export TAKES=Dragcut,Stoke,Caldera,Revenant,Vigil,Sidewinder,Nest,Maelstrom,Zephyr,Serac
for mode in bare body full
do
    python3 Tools/Tempest/forge.py --mode "$mode"
    node Tools/Overture/review.cjs "$mode" "tempest-$mode"
done
python3 Tools/Tempest/forge.py --mode full --install
node Tools/Overture/review.cjs full tempest-light variant
node Tools/Overture/review.cjs full tempest-stop interrupt
python3 Aftertides-Studio/viewer/build.py
bash Aftertides-Studio/capture.sh w33,w48,w32,w39,w23 full
python3 Tools/Tempest/verify.py
bash Tools/Tempest/showcase.sh
git show 659cc11:Aftertides-Studio/public/Tempest.mp4 > Aftertides-Studio/build/Tempest/previous.mp4
bash Tools/Tempest/compare.sh Aftertides-Studio/build/Tempest/previous.mp4
bash Aftertides-Studio/capture.sh w33 detail
python3 Tools/Tempest/verify.py --range
bash Tools/Tempest/range.sh
python3 Aftertides-Studio/publish.py --offline
```

## 验收记录

按同一批游戏指令重放无纹理、无外发光、完整、浅底换向与提前中断五种情况。第一轮转向时冒出直色块，烟雾遮住蛇头和飞剑。第二轮删去跨过低速折返点的大面积亮带，把近、远层分别排序。再把重劈尾端的连续亮边分成逐渐冷却的火丝，收窄命中余焰，重新检查原速连发和四分之一速回放。最终重录的五份游戏指令和未叠加特效的场景帧与对照用输入逐字节相同，游戏姿势与判定采样文件没有变化。

[固定靶时序检查](verify.py) 记录到 39 次出招声和 27 次命中，命中特效与命中声逐帧一致。反向打空时仍有 27 次出招声，命中声和命中特效均为零。判定视频下半段的粉色仅用于标示有效判定。此前在同一个角色召出三只同类仆从的场景中，于第 42 帧把指定目标从右侧换到左侧。按仆从栏位顺序，飞剑初次命中为 8、13、18，换靶后为 50、60、70。碧蛇初次命中为 11、16、21，换靶后为 59、69、67。

在 Linux Chromium 的 SwiftShader 上，预热 10 组攻击与待机，再逐帧同步读回一个像素。保留多重采样时，800 × 450 下各组单帧耗时的中位数为 4.0 至 35.5 毫秒，600 × 338 下为 3.8 至 24.1 毫秒。龙卷开销最大。单独保持 640 × 360 尺寸，开启和关闭多重采样时，龙卷的中位数分别为 43.2 和 23.9 毫秒。云端软件渲染的耗时随负载波动，龙卷仍超过每帧 16.7 毫秒的预算。没有检测到 WebGL 错误。这些数据仅用于比较软件渲染开销。

独立播放器在窄屏启动时关闭多重采样，播放期间按画布显示宽度的 2 至 2.5 倍设置缓冲区，最窄为 640 像素。暂停、逐帧和导出时恢复原始尺寸。在 390 像素宽、像素比为 2 的独立窗口中，实测播放为 736 × 414，暂停和下载 PNG 均为 1280 × 720。录制接口仍由录制端指定尺寸。

18 个工程都经 Effekseer 1.80.8 命令行重开，重新导出的运行数据与打包前逐一相同。Linux tModLoader 在测试世界成功构建并运行，录制时逐把检查物品、攻击物的伤害职业以及仆从栏位。画面由 FNA 离屏场景、示意护甲与前臂、游戏持武姿势和官方 Effekseer WebGL 运行时重放的攻击组成。图鉴的 105 段视频都通过了解码检查。五把武器的独立特效通过了手机视口原速和四分之一速播放检查，通用播放器的 10 个资源包与单文件版展开后逐项一致。

Windows BuildMod.ps1 依赖本地盘符下的 dotnet.exe。本轮未验证 Windows 原生 DX11、图形编辑器内播放、多人联机和实体手机。
