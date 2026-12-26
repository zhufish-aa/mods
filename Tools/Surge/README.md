# 回潮纪 · 第二批武器

以怒潮权杖的正常游戏比例和能量传递为参照。刀尖带动刃光，短发力后留出消散时间。魔法聚焦在施法点，远程明确区分出膛、贯穿和回程。实际命中单独触发。

| 武器 | 第一眼 | 运动来源与余势 |
| --- | --- | --- |
| 5 翠风刀 | 翠绿薄刃在身前快速扫过 | 刃尖加速挥出，薄光在中段最强，第三刀把风刃甩向远处。末端碎光沿切线离开 |
| 51 冰棘杖 | 冰层在目标脚下连续破开 | 每次隆起更高，从底部冒出冷雾，冰棱断裂后独立旋转、下坠 |
| 54 雷铜重铳 | 枪口火舌压扁后弹头出膛 | 亮铜弹芯与细长尾烟分离，穿透后再次加速。右键将能量从瞄准点拉回 |
| 59 陨火杖 | 红热气流先内聚，陨火随后砸下 | 贴地的热浪让开中心位置，碎炭抛起后受重力回落 |
| 77 霜月大剑 | 银蓝重刃上挑后回身横扫 | 第一刀把气流带近，第二刀向外推开锋面，剑停下后细小碎光继续漂散 |

[在线图鉴](https://zhufish-aa.github.io/mods/#w5) · [角色原速合集](../../Aftertides-Studio/public/Surge.mp4) · [六张实帧](../../Aftertides-Studio/public/Surge.png) · [拆层与中断测试](../../Aftertides-Studio/previews/Surge-ABC.mp4) · [命中和落空对照](../../Aftertides-Studio/previews/Surge-Hits.mp4) · [上期对照](../Undertow/README.md)

## 战斗与动画

每秒 60 个逻辑帧，首帧为 0。五件物品沿用存档键、配方、基础伤害、魔力与攻击间隔。名称、图标、持武图、动作和有效伤害区域按新武器制作。方向、连击序号和右键状态沿用投射物的同步参数。

| 图鉴 | 施放时序 | 只在命中时出现 |
| --- | --- | --- |
| [05 翠风刀](https://zhufish-aa.github.io/mods/#w5) | Jade 在 1–13 帧前斩，第二次反向。第三次的 Flourish 在第 7 帧甩出 Gale。右键 Whirl 持续到第 16 帧 | JadeChips |
| [77 霜月大剑](https://zhufish-aa.github.io/mods/#w77) | Moonbreak 在第 11 帧换向，第 13 帧触发 Rumble，前后冲击各自沿瞄准方向贴近脚下掠过 | MoonDust |
| [51 冰棘杖](https://zhufish-aa.github.io/mods/#w51) | 杖尖触发 Frostcast。Glacier 在 0、17、34 帧先向前撕开冰层，随后掀起错落的冰棱，最后突起主冰峰。右键 Shatter 直接释放第三段 | FrostChips |
| [54 雷铜重铳](https://zhufish-aa.github.io/mods/#w54) | 枪口触发 Breech，Longshot 到第 16 帧抵达瞄准点，第 20 帧后再加速贯穿。右键 Rebound 收束后沿瞄准线回到发射点 | Percussion |
| [59 陨火杖](https://zhufish-aa.github.io/mods/#w59) | 杖尖触发 Firecast。Meteor 先在地面聚热，第 18 帧陨火砸入热区并向外爆开。空中火尾没有独立判定 | Carbon |

[动作源](actions.py)生成动态网格的截面。[飞行风刃与贴地冲击](fronts.py)在各自释放时刻锁定起点。服务端使用相同轨迹的[采样表](../../Aftertides/Items/Armory/SurgeTracks.g.cs)。[战斗逻辑](../../Aftertides/Items/Armory/Surge.cs)在相邻挥砍姿势间补采样，按每根冰刺的尖端位置计算接触，剑气前后两段之间留空。已释放的魔法在施法点独立运行。原生命中粒子由 OnHitNPC 触发。图鉴中独立特效可逐项检查命中层，独立镜头用固定距离、种子和朝向。

## 美术与工程

- [Armory.png](Armory.png) 是本次 ImageGen 的透明武器原画，1024 × 1536。[导入脚本](pack.cjs)记录各行握点和尖端。每件物品导出一张 52 × 52 背包图和一张 128 × 72 手持图。在 [WakeGrip.cs](../../Aftertides/Items/Armory/WakeGrip.cs) 中，以图上 (30, 36) 为握点，根据翻转方向修正刀尖、杖尖或枪口。
- [Surface.png](Surface.png) 是本次 ImageGen 的 1254 × 1254 局部纹理图集。四行依次为刃面细丝、冰裂纹、压力烟尘和碎屑。沿网格采样，UV 随剪切和时间变化。[Brushes.png](../Undertow/Brushes.png) 提供水流、火舌和粉尘的局部笔触。
- [材质与脱落运动](finish.py)复用 [Rill](../LavaFang/Rill.efkmat) 及 Bias、Glaze 处理内流，Grain 负责雾团，Plasma 和 Mote 用于局部高光与碎粒。Model 层控制轮廓与材质。原生 Sprite 发射器从切线、冰尖或火焰前沿取初速，部分带独立 Ribbon 子节点。压缩包内没有视频和整招动画贴图。
- 动作测试中发现延时生成的 Model 节点比手持姿势慢一帧。此批共用零帧起点，出场前填空网格，各自独立收尾。可以对照挥刀第 6、8、10 帧的刀尖与判定边缘复查。

## 修改与复验

将 [Surge.efkpack](../../Aftertides/Assets/Effekseer/Surge.efkpack) 按 ZIP 解压，保留子目录，在 Effekseer 1.80.8 打开任意根目录下的 .efkefc。可在编辑器中调各层材质、时间和发射器。改变出刃轨迹、冰刺或火柱的位置时应修改动作源并重新导出。重新构建会覆盖输出目录和安装包中的手动修改。

在仓库根目录运行。需要 Effekseer 1.80.8 命令行、Python 的 numpy 和 resvg-py、Node 的 sharp 和 playwright-core、Chromium、FFmpeg。EFFEKSEER 环境变量指向编辑器可执行文件。录制步骤依赖[云端 tModLoader 环境](../../Aftertides-Studio/README.md)。

```sh
python3 Tools/Surge/forge.py --mode bare
python3 Tools/Surge/forge.py --mode body
python3 Tools/Surge/forge.py --mode full --install
EFK_PACK=Surge node Tools/Overture/review.cjs full surge
python3 Aftertides-Studio/viewer/build.py
bash Aftertides-Studio/capture.sh w5,w77,w51,w54,w59 full
bash Tools/Surge/showcase.sh
```

## 验收范围

- 逐个重开 19 个工程。解包后的模型、材质、纹理引用均存在，重新导出的运行文件与安装前逐字节一致。
- 拆层视频依次展示同一动作的无贴图稿、无外发光主体、完整效果、亮背景变向、七成中断和四分之一速回放。连发视频上方为正向打靶，下方为反向斜瞄。粉色显示本次录制额外标出的有效判定线段。五次反向打空均无靶伤，未触发命中工程。
- [远靶复验](../../Aftertides-Studio/public/Surge-Range.mp4)采用 1024 × 576 视野。上下两段按命中帧对齐，前半原速，后半四分之一速。翠风刀前两次挥空，从第三次攻击的第 7 帧甩出风刃，第 13 帧打中 410 像素处的靶。霜月大剑在 325 像素的测试距离下只由冲击波命中。飞出部分与同段近身斩共享局部无敌计时。
- 实测为 Linux tModLoader 离屏逻辑、FNA 场景与持武和官方 Effekseer for WebGL 1.80.8 合成。服务器验证包括 EfkCheck 和 SandGlassCheckMod。没有实测 Windows DX11 客户端、多人联机、编辑器交互播放和真机手机 GPU。
