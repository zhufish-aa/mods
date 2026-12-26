# 回潮纪 · 绯烬太刀与四把新武器

[图鉴](https://zhufish-aa.github.io/mods/#w41) · [太刀 60 帧近景](../../Aftertides-Studio/public/Katana.mp4) · [五把武器原速有声](../../Aftertides-Studio/public/Rush.mp4) · [十二张游戏实帧](../../Aftertides-Studio/public/Rush.png) · [动作、材质与中断](../../Aftertides-Studio/previews/Rush-ABC.mp4) · [命中和反向空挥](../../Aftertides-Studio/previews/Rush-Hits.mp4)

五把沿用原存档键、配方、面板伤害、魔力和使用间隔，重新设计贴身动作、攻击轨迹和判定区域。第一帧记作 0，每秒 60 个逻辑帧。图鉴战斗录像每秒 30 帧，独立特效可以逐个逻辑帧查看。图鉴里的喇叭可开启战斗录像音效。

## 太刀三式

在角色右侧约 145 像素放置固定靶，连续左键三次，再单独按右键。握腕、刀尖与躯干分别采样。前一刀的收势和下一刀的起势共用同一姿势，连招结束时也能回到起点。躯干的压低、前倾和回身仅改变绘制，角色坐标、碰撞箱和脚底保持原样。骑乘或角色整体旋转时关闭倾身。

| 动作 | 对照工程和时间 | 观察点 |
| --- | --- | --- |
| 拔刀 | Unsheathe，第 3 帧低身，第 5 帧发力 | 手腕抢先送出，刃口在腰线拉开一条细亮切痕。第 6 帧起切痕迅速穿过靶位 |
| 反撩 | Backcut，第 4 帧刀尖走低，第 6 帧挑起 | 刃尖从下方兜起，刀光由 Slash、Steel 和 Edge 三层沿同一刀尖轨迹推进。手臂继续上举，自然接到第三刀 |
| 重劈 | Sundering，第 4 至 6 帧蓄势，第 9 至 10 帧压住刀锋 | 肩臂先下压，刀尖追上。第 10 帧起 Fire 与 Edge 组成的刀气离刃前行。短暂停顿写在刀势里，击中才触发 Sunder 低频撞击、近身火星和本地镜头冲击 |
| 燎原 | PyreCut，第 7 帧挑出，第 8 帧起逐段点燃 | 四处火舌沿挑斩方向接续上扬，火尾退去时仍有余烬向外飞出 |

[太刀近景](../../Aftertides-Studio/public/Katana.mp4)先原速播放，再以四分之一速查看握腕和换势，最后恢复原速。两段原速有声，慢放静音。中间的近景集中展示挥刀范围，右键另用较宽的取景看全火舌。共 103 份原始逻辑采样，和图鉴用同一份游戏事件，未补帧。

## 另外四把

| 图鉴 | 操作和时序 | 反馈 |
| --- | --- | --- |
| [29 岚牙飞斧](https://zhufish-aa.github.io/mods/#w29) | Tomahawk 第 4 帧脱手，走高弧，转过远端后从下方回到当前手位，第 24 帧接斧 | 斧刃切开风带，出返各能命中一次。转向、劈中和接住的声音各自触发 |
| [47 紫霆权杖](https://zhufish-aa.github.io/mods/#w47) | Discharge 从杖尖分段导通。右键 Fulmination 向准星聚拢，第 6 帧开始向外放电 | 杖尖亮起、主雷和电击分开发声。目标在杖尖内侧时，放电和碰撞一起反向 |
| [78 白磷火箭筒](https://zhufish-aa.github.io/mods/#w78) | Booster 直射，右键 Battery 三枚分路包夹。Exhaust 留在发射端，第 16 帧 Detonation 引爆 | 弹头撞击、爆炸及爆炸命中独立触发。瞄准枪管以内时，第 1 帧在准星处直接引爆，消除火箭倒飞穿过角色的问题 |
| [14 霜翎长弓](https://zhufish-aa.github.io/mods/#w14) | Bowstring 在第 3 帧拉满，第 4 帧释放。前两发 Hailshot 穿透，第三发 Whiteout 追加四枚分时交错的冰矢 | 弓弦回弹和冰矢继续飞行，碎冰在接触点脱落。拉弓、松弦、第三箭与碎冰用独立采样 |

## 工程和音效

将 [Rush.efkpack](../../Aftertides/Assets/Effekseer/Rush.efkpack) 按 ZIP 解压，保留相对目录。用 Effekseer 1.80.8 打开根目录的 .efkefc 编辑节点。重建会覆盖导出物，运动修改应同步到 [rush.py](rush.py)。它同时生成动态模型、手臂姿势和[服务端判定轨迹](../../Aftertides/Items/Armory/RushTracks.g.cs)。[WakeGrip.cs](../../Aftertides/Items/Armory/WakeGrip.cs)定位手和武器，[Rush.cs](../../Aftertides/Items/Armory/Rush.cs)控制施放、命中和变换。命中闪光与声音按同一接触点触发，短时间多目标会合并反馈。低闪光或精简模式关闭本地重击震动。

- [原画](Armory.png)由本次 ImageGen 生成，1024 × 1536 RGBA。[import.cjs](import.cjs)按原图像素标定握点、刃尖、杖尖和炮口，清理透明边，另裁出飞行时使用的斧身。
- [局部笔触](Strokes.png)由本次 ImageGen 生成，1254 × 1254 RGB 灰度图。转换为 768 × 768 白色 RGB 和亮度遮罩 Alpha，取四个区域用于刀锋、风带、火焰和冰霜。[surface.py](surface.py)按动态截面设置 UV 滚动和扰动，配合 [Rill](../LavaFang/Rill.efkmat)、Sprite 和 Ribbon。脱离主体的粒子沿分离点切线和受力方向运动。
- [sounds.py](sounds.py)用瞬态噪声、衰减振动和金属泛音生成 19 个 44.1 kHz 单声道 PCM 音效。游戏调用 SoundEngine 定位，[录像混音](../../Aftertides-Studio/recorder/mix.py)按实际事件的帧与音量叠加。固定机位录像省略客户端的随机变调、距离衰减和震屏。

## 验收记录

- 官方 Effekseer for WebGL 1.80.8 播放了无纹理、无外发光、完整材质、浅底变向和七成中断版本。逐次对比原速与四分之一速，修正了拔刀轨迹与刀尖错位、过宽的火舌、过密的爆烟和动画模型末帧回跳。另在独立目录用 1.80.8 命令行重开 20 个工程，逐项核对贴图、模型和材质引用。二次导出的运行时数据与首次一致。
- Linux tModLoader 测试世界中，连续出招共触发 27 次命中反馈。三式分别在整段第 5、26、49 帧命中，右键在第 76 帧命中。反向空挥保留 39 次施放声音，命中特效和命中声均为零。判定对照下半屏的粉色线段只用于调试。[verify.py](verify.py)可复查每个命中事件的帧、工程名和音效名。
- 录像由 FNA 离屏绘制场景、示意护甲和实际持武姿势，WebGL 重放模组的特效调用。Linux 构建和专用服务器检查通过。Windows 的 BuildMod.ps1 依赖指定盘符下的 dotnet.exe。原生 DX11 客户端、编辑器图形窗口播放、实体手机与多人联机未验证。
- Chromium SwiftShader 软件渲染下，预热 11 个主动作，逐帧更新、绘制并读回一个像素。800 × 450 的各招耗时中位数为 6.3–15.2 毫秒，清屏基线 0.8–1.1 毫秒，太刀三式分别为 6.8、6.9、10.0 毫秒。600 × 338 下为 6.5–12.9 毫秒，清屏基线 0.7–1.2 毫秒。两组 WebGL 错误码均为 0。测量只覆盖单招预览，不能推算多人战斗帧率。

## 重建

在仓库根目录执行。需要 Effekseer 1.80.8、Python 的 numpy、scipy 和 resvg-py、Node 的 sharp 和 playwright-core、Chromium、FFmpeg、ImageMagick 和[云端录制环境](../../Aftertides-Studio/README.md)。将 EFFEKSEER 指向编辑器可执行文件。

```sh
python3 Tools/Rush/sounds.py
python3 Tools/Rush/forge.py --mode bare
python3 Tools/Rush/forge.py --mode body
python3 Tools/Rush/forge.py --mode full --install
python3 Aftertides-Studio/viewer/build.py
export EFK_PACK=Rush
export TAKES=Unsheathe,Backcut,Sundering,PyreCut,Tomahawk,Discharge,Fulmination,Booster,Battery,Hailshot,Whiteout
for mode in bare body full; do
    node Tools/Overture/review.cjs "$mode" "rush-$mode"
done
node Tools/Overture/review.cjs full rush-light variant
node Tools/Overture/review.cjs full rush-stop interrupt
bash Aftertides-Studio/capture.sh w41,w29,w47,w78,w14 full
python3 Tools/Rush/verify.py
bash Tools/Rush/showcase.sh
bash Aftertides-Studio/capture.sh w41 detail
bash Tools/Rush/katana.sh
```
