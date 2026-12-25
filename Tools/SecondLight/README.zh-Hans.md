# 迟到的秒针 · Second Light

用 Effekseer 1.80.8 打开 `Crossing.efkefc` 看蓄力合斩，打开 `Delay.efkefc` 看普攻补斩。播放速度设为 60 帧，镜头正对 XY 平面。示范采用正交视口，宽 5、高 2.8125，中心在原点。镜头里的月夜和水面只用于展示。

| 要看什么 | 左键 | 右键 |
| --- | --- | --- |
| 水面演示 | Delay | Crossing |
| 去掉场景 | Echo | SecondLight |
| 再关掉发光和装饰粒子 | EchoInk | Ink |

## 怎样改

在节点树里可以单独关掉角色、光带、刀锋、裂缝和碎片。模型用 Effekseer 的逐帧网格，角色关节、衣摆、弧线和裂缝的形状在源码里调整。改完重新构建到空目录，避免覆盖手工编辑的工程。

- 左键从第 0 帧数起。第 19 帧青色刀锋开始上挑（Draw、Lift）。第 24 至 26 帧，旧位置亮起金色缺口（Token）。第 27 帧旧手臂补斩（OldWrist、Repeat、Gilding）。本体后移时，第二刀仍围绕第一次挥出去的位置转。
- 右键第 18 帧起蓄力，第 66 帧两侧短线对齐（Fold、Wellspring、Omen）。第 83 帧金色分身先出手，第 87 帧本体追上（Far、Near、ArmSweep、Edge）。第 92 帧两股刀光向中央收紧（Fuse、Crest）。第 93 至 94 帧裂缝生效（Split、Nick）。
- 第 95 至 100 帧，青色向上撕开、金色向下反卷。第 101 至 106 帧，刃口破碎并倒收成一点光（Rewind）。这段余势不再造成伤害。调整两面刃口的形状和先后顺序，请改 Flux.py 中 fracture 的 tips 和起始时间。碎片轨迹由 reverse 控制，分身消散亮度由 arrival 控制。
- 游戏用的 17 个局部工程以 `SG_` 开头。Wind、Grip、Omen、Align 是蓄力。Present、Past、PastGrain 是普攻。Tap、Abort 表示提前松手。Cross、After、Future、White、Rewind 是合斩。TapBlue、TapGold、TapWhite 分别是三种接触光。局部工程需要游戏提供握点、方向和距离。
- 整体演示中的近侧人物是动作参考。游戏保留原玩家和装备。金色未来身按玩家大小缩小，交会位置随墙面和瞄准方向更新。游戏内的手持剑、配重和音效沿用这一把武器已有的素材。

## 重建

源码位于工程包的 Source，仓库中位于 Tools/SecondLight。需要 Python、NumPy、Pillow、resvg-py、PowerShell 7 和 Windows 版 Effekseer 1.80.8。验证使用 NumPy 2.5.3、Pillow 12.3.0、resvg-py 0.5.0。

解压后在工程包根目录执行。把第二行的程序路径换成本机路径。

```powershell
python -m pip install numpy pillow resvg-py
pwsh -File ./Source/Build.ps1 -Effekseer 'D:/Effekseer/Tool/bin/Effekseer.exe' -Destination ./Rebuilt
```

未传 Mod 时，游戏用的纹理和网格写到 Rebuilt/Game/Assets。要更新仓库里的资源，从仓库根目录执行下面两条命令。第二条使用本项目的模组构建脚本。

```powershell
pwsh -File ./Tools/SecondLight/Build.ps1 -Effekseer 'D:/Effekseer/Tool/bin/Effekseer.exe' -Destination ./Output/SecondLight -Mod ./Aftertides
pwsh -File ./BuildMod.ps1
```

Portrait、Brush 绘制角色和笔触。Dance 计算关节、布料和挥臂。Echo 和 Flux 控制普攻、蓄力和合斩。Moon 只负责示范场景。Stage 输出模型和工程。Compose 组合镜头。Game 用相同的动作生成局部工程，再从模型打包游戏网格。

游戏通过项目的 TideFX 逐帧绘制网格。特效使用独立纹理，发光层为 FNA 预处理透明度。游戏里没有播放演示视频。请用这套脚本生成 SG 网格，早期的 Tools/SandGlass/Art.py 会写回旧效果。
