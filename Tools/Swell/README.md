# 断刻长刀、霆轨双铳和三把小仆从武器

[图鉴](https://zhufish-aa.github.io/mods/#w49) · [原速有声](../../Aftertides-Studio/public/Swell.mp4) · [同屏看旧版与慢放](../../Aftertides-Studio/public/Swell-Compare.mp4) · [与怒潮权杖这批对照](../../Aftertides-Studio/public/Swell-Reference.mp4) · [三只同场换靶](../../Aftertides-Studio/public/Swell-Minions.mp4) · [往期 33 把的调整前后](../../Aftertides-Studio/public/Swell-Polish.mp4)

![从录制中抽取的十个时刻](../../Aftertides-Studio/public/Swell.png)

## 动作设计

按原来的物品类型、职业、基础伤害、魔力和使用时间接入，替换攻击方式。旧存档沿用原来的物品 ID，图鉴搜索兼容旧名。表中时间以每秒 60 次的游戏更新计，从各次出手的第 0 帧开始。

|编号和旧名|新武器|首先要读到的动作|接触后还在动的部分|
|---|---|---|---|
|49 迟到的秒针|断刻长刀 · 近战|左键上挑、压身突刺、重劈。重劈第 9 帧脱刃。右键蓄力 48 帧，提前松手拔刀，蓄满后交错斩击|冷白刀口先行，刀身收住后薄刃前飞。重劈与剑气共享命中记录。只有蓄满的第二切重新开放命中|
|74 昼夜双生|霆轨双铳 · 远程|出枪时电荷在双轨间收束，第 2 帧锁定发射点，雷矢沿枪口贯穿，不消耗弹药|蓝电离开弹头后断开，枪管回落。金属排气跟着枪身，电弧碎屑跟着命中位置|
|08 芦苇夜班|琥萤杖 · 召唤|翅膀翻起后投下一点琥珀色火种，沿弧线下落|落点短燃，少量余烬向上卷，虫体先飞离|
|28 会认路的鱼|蒸汽拳杖 · 召唤|发条拳手先缩臂再喷气，拳头直线推出|拳头收回，后方仍有排气。回弹和金属敲击有时差|
|40 背着家的鲸|潮铃杖 · 召唤|小水母收紧伞盖，向目标压出一股水流|水流在接触面卷起，水珠按重力落下。水花保持水平，触须晚于伞盖舒展|

三种小仆从每只一格，持续跟随，右键重新指定目标。连续召出时错开首次攻击。旧版灯路、测距和降雨招式退出使用。撞击声、接触光和碎片从实际命中事件触发。断刻长刀的命中震动只给持有者，降低闪光或使用安静设置会减弱反馈。

## 视觉复核

[动作、材质和转向中断](../../Aftertides-Studio/previews/Swell-ABC.mp4) · [固定靶和反向挥空](../../Aftertides-Studio/previews/Swell-Hits.mp4)

先在固定机位看无纹理轮廓，再检查材质和完整特效。原速看重心、起势、打中后的停顿与连发遮挡，四分之一速检查出刃、握点、喷射源和碎屑。参照录像和本期录像都保留各自的播放速度，短片段循环补齐。对照录像中的粉色碰撞线仅在下排调试画面出现。

- 最初的重劈有不自然的矩形亮边，着色后两层橙色刀光又相互盖住。改掉边缘采样并删减多余的平行刀线，保留冷银前沿，暖色只强调触点和蓄满斩。
- 霆轨双铳先看高速弹头，再看短促的余电。仆从按小体型设计，优先让玩家看清出拳、俯冲投弹和压水三种动作。试听后重新分开爆燃、阀门排气和水滴的尾音。
- 固定靶中长刀命中 5 次，双铳 6 次，三把杖各 3 次。音效与受击工程逐帧对应。反向挥空及仆从没有可选目标时，受击事件共 0 次。三只同类仆从分别在第 14/19/24、11/16/21、15/20/25 帧首次命中，测试在第 42 帧换靶，三组都能再次命中。
- 专服测试覆盖短按、蓄满、蓄力时换武器、墙面、远端剑气和近身重叠。录制结合 Linux tModLoader 的战斗逻辑和 Effekseer WebGL 1.80.8 的渲染。角色、靶子及前后景使用图鉴场景。此处未验证 Windows DX11 原生客户端、真实手机 GPU 或多客户端网络延迟。

## 往期武器的层次

复看全部 84 把武器的战斗录像。除本次重做的五把，对下列 33 把分别修改了高光、内层、烟尘、碎片或残影。另 46 把保留，其中 15 把仍使用旧绘制方式。怒潮权杖同批保留原样。Boss 的模型、工程和录像均保留。

|复核重点|武器编号|
|---|---|
|白色中心是否吞掉命中位置和材质|31、71、9、17、13、19、21、22、25、47|
|前一击是否盖住离刃、收刀或下一段|81、73、1、5、33、41、61、63、65、69、77|
|主运动和烟气、余光、外层是否能分清|7、26、27、30、37、39、42、53、59、62、67、78|

[LayerBalance.py](../Effekseer/LayerBalance.py) 按各模型自身的逻辑帧设置顶点透明度。萤石杖缩短晶心白星，并让外侧比中心更透。熔日巨剑在剑气接手后迅速收掉贴身刀面。日冕权杖把光柱与落地碎光的消失时间分开。旧武器动作、判定、伤害、轨迹和音轨沿用既有设计。33 段对照按相同帧数和帧率上下排列，静音便于观察。

## 重建

在仓库根目录操作。沿用 [Undertow 的构建环境](../Undertow/README.md)，指定 Effekseer 1.80.8 的 EFFEKSEER 路径，另需 Node.js 的 sharp 和 Python 的 SciPy。Steel.png、Wings.png 与 Fluids.png 是 ImageGen 制作的武器、仆从部件和局部流体纹理。import.cjs 校准每把武器的握点与尖端。acts.py 生成动作和碰撞轨迹，paint.py 生成动态网格、材质和粒子发射参数。可在 Output/Swell-full 中直接打开各个 .efkefc 工程，保留同目录下的 Model、Texture 和材质文件。

```sh
python3 Tools/Swell/forge.py --mode bare
python3 Tools/Swell/forge.py --mode body
python3 Tools/Swell/forge.py --mode full --install
python3 Tools/Swell/sounds.py
python3 Aftertides-Studio/viewer/build.py
bash Aftertides-Studio/capture.sh w49,w74,w8,w28,w40 full
python3 Tools/Swell/verify.py
bash Tools/Swell/showcase.sh
bash Tools/Swell/compare.sh
bash Tools/Swell/reference.sh
python3 Aftertides-Studio/publish.py --offline
```

verify.py 默认读取最近一次正常固定靶的 build/fx 轨迹。加 --miss 和单独的反向无目标轨迹目录可核对空挥与待机。重录会清理上一轮临时轨迹，换靶和碰撞诊断使用独立的测试副本。

复现往期平衡时，以下命令从本次修改前的固定提交重新打包到单独目录，逐一验证模型及未调整资源。正常构建已经在 Undertow 和 Overture 导出流程中调用同一组参数。只对新生成的原始模型应用一次。对旧版 Flux、LavaFang 可用 --only 单独构建。更新对应录像之后再生成合集。

```sh
python3 Tools/Effekseer/LayerBalance.py --out Output/Swell-balance
bash Tools/Swell/polish.sh
```
