# 回潮纪 · 四把武器与沉管乐团

[战斗图鉴](https://zhufish-aa.github.io/mods/#w37) · [源工程包](../../Aftertides/Assets/Effekseer/Overture.efkpack)

使用 Effekseer 1.80.8，60 Hz，局部坐标每单位 100 游戏像素。以下帧号从 0 起算，游戏里的 Frame 和 Age 从 1 起算。武器的命中火花由 OnHitNPC 提供接触位置，脱离玩家后独立播放。伤害、射程、攻速和无敌帧仍由原有游戏逻辑控制。

|动作|先看哪里|动作驱动和余势|
|---|---|---|
|37 城阙行舟|刀尖挑起，回手向前下方压出长弧|CloudGate 的 TwinCuts 在 0 至 7 帧上挑，7 帧开始交叠，8 帧切换持刀方向，17 帧到达前端。Steel 只覆盖内沿，碎光按脱离那帧的切向速度飞出。第 12 帧允许第二次命中。没有远程弹幕。|
|53 休止符|指挥棒先动，第三次幅度更大|Downbeat 和 Cadenza 共用 24 帧节奏，第二拍沿瞄准轴镜像。第三拍把棒尖转向扇面前缘，前 70 像素让给实体指挥棒。尾端亮度随挥动速度减弱。|
|27 黄铜回旋厅|齿轮横向、纵向各合拢一次|Escapement 的轮齿随间距退让，链节随行程收放。第 8、30 帧夹合，短促火星沿接触切线离开。齿轮保持世界坐标朝向。|
|67 没有北的地图|扫线经过施放目标时的亮边|MeridianWake 的 SplitSky 在第 18 帧切换扫动方向。星屑沿上个采样点速度脱离，不跨两次扫线补轨迹。|
|14 沉管乐团|暖色预警线和蓝色实伤水柱之间的安全通道|仅处理 PipeRank 的 Beam。ReedBreath 向源头收束。Age 达到 Clock 后切换 ReedJet，沿原判定轴喷出，投射物结束就停止。|

## 源文件与复现

把压缩包解压到空目录，保留 Model、Texture、Material 的相对路径。直接打开任一 .efkefc。模型层由 score.py、portico.py 和 energy.py 生成动态顶点，编辑器可分别控制各层的生存期、变换、混合和材质。要改刀锋轨迹，编辑 portico.py 中的 arc 和 swing，重新生成网格与握持采样表 PorticoBlade.g.cs。单独改粒子可在编辑器里调整 Edge3 等节点的生成延迟及 PVA。Sprite 绑定出生位置，Ribbon 子节点追踪短时轨迹。

- Foundry.svg 绘制轮毂、齿、轴与链节。Plasma.svg 提供局部光点、星屑和线段。Mote.svg 只用于脱离主体的小粒子。Block.svg 只供动作稿使用。
- Rill.efkmat 复用 Tools/LavaFang 的项目材质，采样模组 Ossuary 的 Bias 和 Glaze 两张噪声图。沿网格弧长及局部时间滚动，保留刀锋的实色边。
- Weapons.svg 是九件武器的原始像素画。weapons.py 同源输出背包图标和手持贴图，局部正 X 为刀锋或发射方向，握点在 (24, 36)。不改项目其他武器原画。
- WakeGrip.cs 从投射物获取方向、连击、时序和有效握点。新动作与上一动作重叠时以较年轻的投射物为准。CloudStage 调用同一持武代码，离屏套装补绘简化前臂。老的三把近战战利品沿用 BladeHand。
- 赤铜短刃读取 CopperPlane 前缘的七次采样。青芽弓的放弦、蛛丝弩的箭头、潮泡杖与萤石杖的晶核、燧火铳的枪口都从手部位置和原画握点计算。远程特效只在施放时取一次坐标，之后独立飞行。第七帧之前回到原有轨迹，枪火缩短纵向长度以保留原射程和末端宽度。命中效果始终读取游戏提供的接触点。

仓库根目录需要 Python、numpy、resvg-py 和官方 Effekseer 1.80.8 可执行文件。通过环境变量 EFFEKSEER 指定其路径。Linux 环境的构建、WebGL 复验和离屏录制命令如下。

```sh
python3 Tools/Overture/build.py --mode bare
python3 Tools/Overture/build.py --mode body
python3 Tools/Overture/build.py --install
node Tools/Overture/review.cjs bare bare
node Tools/Overture/review.cjs body body
node Tools/Overture/review.cjs full full
node Tools/Overture/review.cjs full day variant
node Tools/Overture/review.cjs full stop interrupt
cd Aftertides-Studio
python3 viewer/build.py
bash capture.sh w37,w53,w27,w67,b14 full
python3 publish.py --offline
```

review.cjs 需要 Chromium、playwright-core 和 FFmpeg。每个工程逐帧输出到 Output/review-*。bare 关闭材质贴图及加法层，齿轮使用轮齿运动稿。body 保留主形和材质。full 加回光效及脱离粒子。variant 更换明亮底色与种子。interrupt 在约 70% 时强制停止，检查残留。完整验收还需要 Windows 客户端核对原生 DX11 混合、染色护甲、低画质、联机观战和 GPU 负载。

## 云端复验

- 用官方 1.80.8 命令行重新打开 11 个项目，逐个检查资源引用。重新导出的运行时文件与打包前的导出一致。
- [四画面对比录像](../../Aftertides-Studio/previews/Overture-ABC.mp4) 依次播放全部工程。左上是主体，右上是完成版，左下是提前中断，右下是更换随机种子和背景后的版本。
- [战斗预览](../../Aftertides-Studio/public/Overture.png) 使用模组动作事件和 WebGL 重放。行舟移除房屋轮廓，短刃修正挥动方向，碎岩锤调整落点时序，休止符给棒尖留出空间。霜旋刃在回手帧将正弦值限制为非负，避免浮点误差让位置失效。
- 图鉴的 105 段视频在 Chromium 中完整播放并检查画面变化。五个重制入口在手机视口验证了独立播放、四分之一速和关闭后恢复战斗录像。
