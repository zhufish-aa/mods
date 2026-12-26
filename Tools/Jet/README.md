# 回潮纪 · 逐岚弩等五把武器

[图鉴](https://zhufish-aa.github.io/mods/#w66) · [角色原速合集](../../Aftertides-Studio/public/Jet.mp4) · [十张实帧](../../Aftertides-Studio/public/Jet.png) · [分层、转向、中断与慢放](../../Aftertides-Studio/previews/Jet-ABC.mp4) · [连发命中和反向落空](../../Aftertides-Studio/previews/Jet-Hits.mp4)

## 动作与打击

这五把武器保留存档键、配方、伤害、魔力和基础使用时间。持武图、出手动作、飞行路径与伤害区域按新武器制作。下面的时间按每秒 60 帧计算，出手为第 0 帧。

| 图鉴 | 主体与余势 | 实际命中 |
| --- | --- | --- |
| [66 逐岚弩](https://zhufish-aa.github.io/mods/#w66) | Squall 从弩口射出。第三箭 Shear 在第 3 帧后从箭头两侧分出风刃，落后于中间的箭芯。右键 Nock 留在弩端，Twister 从瞄准处向上翻卷，顶部随风偏移 | JetDust |
| [70 熔日重炮](https://zhufish-aa.github.io/mods/#w70) | Sunjet 先向前贯穿，接着从炮口端切断供能，尾部追上前沿。右键 Primer 跟随后坐，Daybreak 在第 9 帧砸下，碎火沿地面向外溅开 | Slag |
| [62 蚀夜榴弹炮](https://zhufish-aa.github.io/mods/#w62) | Gravity 沿抛物线飞行。第 13 帧切到落点的 Collapse，外围烟流卷进暗核，收紧后沿斜线裂开，余烟继续外扩 | UmbraDust |
| [46 绯羽飞刀](https://zhufish-aa.github.io/mods/#w46) | Scissors 的两柄飞刀从同一只手抛出，走两条弧线交错穿过目标。第三投 Downpour 将五柄飞刀送上高处，错时俯冲。每柄刀尖朝向各自的飞行切线 | Bloodsilk |
| [25 霆击长枪](https://zhufish-aa.github.io/mods/#w25) | Jab 先回撤再刺出，电弧从枪尖前伸。第三刺 Overload 的主电流贯穿后依次向两侧分叉，右键 Uppercut 由低处挑起雷电 | Spark |

[运动源](kinetic.py)同时定义动态网格、枪尖姿态和服务端[碰撞采样](../../Aftertides/Items/Armory/JetTracks.g.cs)。[战斗代码](../../Aftertides/Items/Armory/Jet.cs)按出手方向、目标距离与连击序号变换各段。飞刀远投时额外移动整组轨迹，限制刀身拉伸。暗核沿相邻两帧的真实位置连线检测。命中特效由 OnHitNPC 在接触处触发，打空仍有武器自身的收尾。

## 可编辑资源

将 [Jet.efkpack](../../Aftertides/Assets/Effekseer/Jet.efkpack) 按 ZIP 解压并保留目录结构，用 Effekseer 1.80.8 打开根目录的 19 个 .efkefc。可单独调节模型、材质、混合与粒子发射器。更改动作时请同步更新碰撞采样，重新生成会覆盖导出物。

- [Armory.png](Armory.png) 和 [Veins.png](Veins.png) 是 ImageGen 生成的透明武器原画与四行局部笔触。[导入脚本](pack.cjs)记录握把和武器端点，游戏在 [WakeGrip.cs](../../Aftertides/Items/Armory/WakeGrip.cs) 校正持武角度与位置。[通道转换](channels.cjs)生成覆盖蒙版并截取飞行时的刀身。
- [材质与粒子](coating.py)按网格截面映射气流、熔流、烟墨和闪电笔触。沿用 [Rill 材质](../LavaFang/Rill.efkmat)控制流向和边缘变化。Sprite 和 Ribbon 从运动轨迹上取发射点与初速度，网格停止后保留短暂余势。
- 录制由 Linux 上的 tModLoader 测试世界驱动，FNA 绘制场景和简化持武角色，Effekseer for WebGL 1.80.8 重放模组记录的调用。视频只用于验收和图鉴。原生 DX11、真实手机与多人联机需另行验证。

## 从源码重建

在仓库根目录运行。依赖 Effekseer 1.80.8 命令行、Python 的 numpy 和 resvg-py、Node 的 sharp 和 playwright-core、Chromium、FFmpeg、ImageMagick 与[云端录制环境](../../Aftertides-Studio/README.md)。将 EFFEKSEER 设为编辑器可执行文件路径。

```sh
python3 Tools/Jet/forge.py --mode bare
python3 Tools/Jet/forge.py --mode body
python3 Tools/Jet/forge.py --mode full --install
python3 Aftertides-Studio/viewer/build.py
for mode in bare body full; do
    EFK_PACK=Jet node Tools/Overture/review.cjs "$mode" "jet-$mode"
done
EFK_PACK=Jet node Tools/Overture/review.cjs full jet-light variant
EFK_PACK=Jet node Tools/Overture/review.cjs full jet-stop interrupt
bash Aftertides-Studio/capture.sh w66,w70,w62,w46,w25 full
bash Tools/Jet/showcase.sh
```

动作版关闭纹理和辉光，主体版关闭外发光，完整版补回局部高光与发射器。以相同固定机位对照三版，再改用浅底、不同朝向和随机种子。中断测试在每招约七成时同时停止关联工程。判定对照视频下半屏的粉色线段仅供诊断。
