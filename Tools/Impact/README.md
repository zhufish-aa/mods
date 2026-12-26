# 回潮纪 · 圣铸巨锤等五把武器

[进入图鉴](https://zhufish-aa.github.io/mods/#w61) · [有声原速合集](../../Aftertides-Studio/public/Impact.mp4) · [十张实帧](../../Aftertides-Studio/public/Impact.png) · [动作、材质、转向与中断对照](../../Aftertides-Studio/previews/Impact-ABC.mp4) · [命中和反向落空](../../Aftertides-Studio/previews/Impact-Hits.mp4)

## 观察攻击

这五把保留存档键、配方、伤害、魔力和使用间隔，重新设计了持武、攻击方式与命中范围。下表按每秒 60 次逻辑更新计时，从每次出手的第 0 帧开始。独立预览可逐帧看动作，图鉴录像每帧对应两次更新。

| 图鉴 | 怎样复现 | 接触时的反馈 |
| --- | --- | --- |
| [69 圣铸巨锤](https://zhufish-aa.github.io/mods/#w69) | Forgefall 的 Weight 跟随锤头，第 8 帧砸下，压住约两帧。Fault 锁住落点，第 13 帧起五段 Crust 错时翻起，Lava 沿断面散去 | Crush 在挥锤和余震各可触发一次，第一击带镜头冲击 |
| [61 爆裂拳铠](https://zhufish-aa.github.io/mods/#w61) | 连打三次。Drive 直拳和 Hook 上勾拳在第 3 帧发力，Knockout 蓄到第 5 帧再放。Heat 跟随路径上每一段的法线，Steel 从拳面向后逐渐透明 | 前两次用 Smash，第三次用低沉的 Ruin。固定靶实测分别在整段第 5、25、47 帧接触 |
| [38 翠隼狙击枪](https://zhufish-aa.github.io/mods/#w38) | Sabot 的弹芯先穿过，Slip 留下卷起的气流，弹壳单独向后翻落。右键 Breach 的弹芯在第 4 帧抵达准星，向前分出五枚破片 | ExitWound 朝命中的那一段弹道飞溅。破片展开声和命中声分别触发 |
| [03 沧泉杖](https://zhufish-aa.github.io/mods/#w3) | Wellcast 跟随杖尖。Spring 的 Pool 先鼓起，第 11 帧水柱到顶。Foam 的两侧先后扯开，脱离的水珠继续受重力下落 | SplashHit 从实际接触点溅出，水柱退去后仍有水滴落下 |
| [63 夜裁魔剑](https://zhufish-aa.github.io/mods/#w63) | Judgment 的三柄剑在第 6、21、36 帧从三个方向刺下。右键 Decree 第 8 帧贯入，第 15、30 帧随剑身回弹再次下压，分别引出横切和斜切 | Sever 使用短促的切入与金属余响，终裁最后一击附带一次镜头冲击 |

## 运动、碰撞与声音

[运动源](blows.py)同时生成动态模型和[服务端判定数据](../../Aftertides/Items/Armory/ImpactTracks.g.cs)。[战斗代码](../../Aftertides/Items/Armory/Impact.cs)将局部坐标变换到角色、枪口或瞄准点。[持武代码](../../Aftertides/Items/Armory/WakeGrip.cs)按同一帧的手臂姿态放置武器。碰撞确认后，从穿过目标的线段上选取最近点。三帧内连续穿过多个敌人时合并反馈，伤害仍逐个判断。

[声音生成器](impulses.py)用噪声、气压脉冲和金属振动生成 15 个单声道 PCM 音效。游戏用 SoundEngine 在世界中定位。镜头冲击只给本地玩家的重击，低闪光或精简设置下关闭。图鉴用 [mix.py](../../Aftertides-Studio/recorder/mix.py) 按游戏事件和音量混音，固定机位，不模拟客户端随机音高、距离衰减或镜头晃动。图鉴默认静音，点击喇叭开启。

## 可编辑工程

将 [Impact.efkpack](../../Aftertides/Assets/Effekseer/Impact.efkpack) 按 ZIP 解压，保留 Material、Model、Texture 目录。用 Effekseer 1.80.8 打开根目录的 .efkefc，可以分别编辑模型层、混合、材质和粒子发射。改运动时请在源脚本更新采样，重新生成会覆盖导出工程。

- [武器原画](Armory.png)和[四行局部笔触](Fibers.png)由 ImageGen 生成。[pack.cjs](pack.cjs)标出握点、枪口与杖尖。[channels.cjs](channels.cjs)提取笔触遮罩与拳甲、剑身。
- [材质与粒子](finish.py)在动态截面上滚动和扭曲 UV，调用 [Rill 材质](../LavaFang/Rill.efkmat)处理边缘。Sprite 与 Ribbon 继承碎岩、拳面、水冠等分离点的速度。
- 第一版上勾拳的外弧与接触弧叠成两个圈。定稿移除两层弧线，按弧长采样拳路，用局部切线决定火焰方向。逐帧对照 w61 的第 14 帧和第 25 帧，确认火焰跟随勾拳上扬，重拳穿出后接触火星留在靶位。

## 验证范围

- 工程已重开。在独立目录用 1.80.8 命令行重开 19 个工程，逐项检查相对引用，二次导出的运行时文件与首次导出一致。
- 编辑器图形窗口播放未验证。实际播放采用官方 Effekseer for WebGL 1.80.8。分层录像依次展示无纹理动作、无外发光主体、完整材质、浅底变向和七成时中断，附四分之一速回放。
- 游戏已在 Linux tModLoader 测试世界验证。FNA 离屏绘制场景和持武示意，WebGL 重放游戏发出的特效调用。判定录像下半屏的粉色线段只用于调试。五段正向录像共 31 次命中，音效和对应工程在同一逻辑帧触发。反向空挥未触发任何命中工程或命中声。
- 性能已在 Chromium 的 SwiftShader 软件渲染下采样。800 × 450，预热各招完整动画后逐帧更新并读回一个像素。九招各自的帧耗时中位数为 9.9–29.2 毫秒，空帧为 0.8–1.0 毫秒，所有 WebGL 错误码均为 0。直拳最慢，云端软件渲染无法稳定达到每秒 60 帧。这一数据仅适用于当前测试环境。
- Windows 原生 DX11 的表现、实体手机和多人联机未验证。

## 从源码重建

在仓库根目录运行。需要 Effekseer 1.80.8 命令行、Python 的 numpy、scipy 和 resvg-py、Node 的 sharp 和 playwright-core、Chromium、FFmpeg、ImageMagick 与[云端录制环境](../../Aftertides-Studio/README.md)。将 EFFEKSEER 指向编辑器可执行文件。

```sh
python3 Tools/Impact/impulses.py
python3 Tools/Impact/forge.py --mode bare
python3 Tools/Impact/forge.py --mode body
python3 Tools/Impact/forge.py --mode full --install
python3 Aftertides-Studio/viewer/build.py
export EFK_PACK=Impact
export TAKES=Forgefall,Drive,Hook,Knockout,Sabot,Breach,Spring,Judgment,Decree
for mode in bare body full; do
    node Tools/Overture/review.cjs "$mode" "impact-$mode"
done
node Tools/Overture/review.cjs full impact-light variant
node Tools/Overture/review.cjs full impact-stop interrupt
bash Aftertides-Studio/capture.sh w69,w61,w38,w3,w63 full
bash Tools/Impact/showcase.sh
```
