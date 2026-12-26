# 回潮纪 · 武器特效质量对照

[五把武器原速合集](../../Aftertides-Studio/public/Undertow.mp4) · [实际画面](../../Aftertides-Studio/public/Undertow.png) · [分层、中断与慢放](../../Aftertides-Studio/previews/Undertow-ABC.mp4) · [连发、落空与判定](../../Aftertides-Studio/previews/Undertow-Hits.mp4) · [在线图鉴](https://zhufish-aa.github.io/mods/#w79)

先看原速合集中怒潮权杖的第一发。在人物大小不变时，可以看出浪头前冲、浪肩压缩、回流变矮。转向前甩出的飞沫仍向前落。后续制作对照[项目规范](../../Docs/SkillVFX.zh-Hans.md)，根据武器自身的动作选择结构。合集中只有原速回放和左上角标注，画面中的光效均来自工程。

## 技能和事件

时间从施放起算，单位为 60 Hz 游戏逻辑帧，首帧记作 0。沿用物品键以兼容存档、配方和掉落。名称、外观、攻击动作、命中判定和特效已重新制作。武器编号从 1 起算，代码中的槽位从 0 起算。

| 图鉴 | 按时间触发的工程 | 真实命中事件 |
| --- | --- | --- |
| [79 怒潮权杖](https://zhufish-aa.github.io/mods/#w79) | Tidewall 的 Water 和 Breaker 在第 0–17 帧推向前方。第 18 帧开始回流，回程可再命中一次。Crest 发射器和 Spray 保留之前的惯性 | SaltSpray |
| [75 霜焰双杖](https://zhufish-aa.github.io/mods/#w75) | 第 0 帧上晶尖发出 Frostfire，第 12 帧下晶尖发出 EmberLance。压力前沿最亮，后方的 Reflections 先后熄灭 | 冰矛 Spindrift，追焰 Cinders |
| [50 燧砂霰弹枪](https://zhufish-aa.github.io/mods/#w50) | 第 0 帧上管扇射五发 Sandshot，第 9 帧下管集束三发 Volley。每次发射后枪口才上抬 | Silica |
| [43 引雷枝](https://zhufish-aa.github.io/mods/#w43) | Thunder 在第 3、13、23 帧接地。后两击沿朝向各前移 82 像素，雷柱按世界竖直方向下落 | Rain |
| [35 燎原杖](https://zhufish-aa.github.io/mods/#w35) | Fireball 飞行 12 帧后在瞄准点触发 Inferno。右键是独立的 FlameJet，近端持续补充火舌，远端逐渐散开 | Cinders |

[Undertow.cs](../../Aftertides/Items/Armory/Undertow.cs) 在服务端和客户端计算判定。飞行终点的爆燃和落雷接地是技能自身动作，落空也会发生。命中特效只由 OnHitNPC 触发。多发武器在第二次发射时重新取角色位置，已发射部分保留各自的世界坐标。网页独立模式按同一时间差衔接两次发射或爆燃，单个命中层可单独选择。靶子录像记录真实命中事件，含多次施放。

## 编辑

用 ZIP 工具解开 [Undertow.efkpack](../../Aftertides/Assets/Effekseer/Undertow.efkpack)，保留 Model、Material、Texture 文件夹，直接用 Effekseer 1.80.8 打开根目录的 14 个 .efkefc 工程。修改某一层时可暂时隐藏其他层。原生 Sprite 和 Ribbon 节点控制生成时间、速度、重力、颜色与寿命。动态 Model 节点按层保存顶点、UV、颜色和拓扑。工程没有整张技能动画帧或视频。

- [motion.py](motion.py) 定义浪、弹道、闪电、冰火和喷流的运动曲线。[tracks.py](tracks.py) 从相同函数导出 C# 采样表。改变运动后同时检查判定和技能时间窗。
- [art.py](art.py) 编排形变表面、Rill 材质、局部高光、引擎粒子和脱落物。需要改变浪沫脱离时机时可调整 Crest 的时间及其取样位置，Wave 伤害轨迹独立。
- [Armory.png](Armory.png) 为 ImageGen 原创 1024 × 1536 透明 RGBA 五武器图集。[pack.cjs](pack.cjs) 依测量的握点和枪口导出 128 × 72 手持图和 52 × 52 物品图。握点位于 (30, 36)，各喷口的纵向差由 [WakeGrip](../../Aftertides/Items/Armory/WakeGrip.cs) 补偿。
- [Brushes.png](Brushes.png) 为 ImageGen 原创 1254 × 1254 透明 RGBA 局部纹理。自上而下是浪沫、透光水纹、火舌和砂尘。SurfaceDetail 节点按区域采样亮度与透明度，扭曲 UV 随表面速度变化。安全间隔见 art.py 的四组纵向范围。
- 复用本项目 LavaFang 的 Rill.efkmat、Ossuary 的 Glaze 和 Bias、Spray 的 Grain，以及 Overture 的 Mote、Plasma 和原生粒子导出器。参考录像仅用于研究发力节奏和明暗关系。

## 重建

在仓库根目录运行。依赖 Python 3、NumPy、resvg-py、Node.js、sharp、Effekseer 1.80.8 命令行。设置 EFFEKSEER 指向可执行文件。生成器会重建对应的 Output 目录，手改工程请先另存。只有 full 模式的 --install 会更新打包资源、采样表和武器图。

```sh
python3 Tools/Undertow/build.py --mode bare
python3 Tools/Undertow/build.py --mode body
python3 Tools/Undertow/build.py --mode full --install
python3 Aftertides-Studio/viewer/build.py
```

用 Chromium、playwright-core 和 FFmpeg 渲染三个模式。下列命令从工程读取真实帧数，并在暗底固定镜头、换方向的浅底镜头和中断三种条件下回放。每个输出均为 60 fps。

```sh
export EFK_PACK=Undertow
export TAKES=Tidewall,Sandshot,Thunder,Frostfire,Fireball,FlameJet
for mode in bare body full
do
  node Tools/Overture/review.cjs "$mode" "Undertow-$mode"
done
node Tools/Overture/review.cjs full Undertow-day variant
node Tools/Overture/review.cjs full Undertow-stop interrupt
```

在[已配置的录制环境](../../Aftertides-Studio/README.md)中可按下列命令重录。最后一步使用 FFmpeg、ImageMagick 和 Noto Sans CJK 从五段录像提取实帧和原速合集。

```sh
bash Aftertides-Studio/capture.sh w79,w50,w43,w75,w35 full
bash Tools/Undertow/showcase.sh
```

## 本版复核

- 14 个工程解包后用 1.80.8 命令行逐个重开，检查资源路径并重新导出。运行时文件逐字节相同。
- 分层视频前段同步展示无纹理动作、无外发光主体、完整效果和浅色变体。随后对照播放到七成时的中断和完整动画，末段四分之一速。判定视频上半是正常连发，下半是反向斜射落空，粉色线段为调试判定。五次落空测试均无靶伤和命中特效。
- Linux tModLoader 离屏运行攻击与碰撞，FNA 绘制场景和持武，官方 Effekseer for WebGL 1.80.8 按游戏事件渲染。桌面和手机尺寸用 Chromium 测试。未验证 Windows DX11 客户端、编辑器交互播放、真实手机 GPU 或多人联机。
- 800 × 450 的 Chromium SwiftShader 软件渲染，预热一遍后逐帧同步读回一个像素。单次施放每帧耗时中位数为怒潮 15.9 ms、霰弹 14.1 ms、落雷 13.4 ms、霜焰 12.9 ms、火球加爆燃 28.1 ms、喷火 22.9 ms。清屏并读回约 0.9–1.1 ms。此数据含同步等待，无法据此估算 Windows 或手机实战帧率。
