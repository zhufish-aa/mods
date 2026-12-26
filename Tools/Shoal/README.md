# 回潮纪 · 星涌法杖等五把武器

[入口](https://zhufish-aa.github.io/mods/#w7) · [实录](../../Aftertides-Studio/public/Shoal.mp4) · [本次材质与双彗版同屏](../../Aftertides-Studio/public/Shoal-Revision.mp4) · [原武器与本次重制](../../Aftertides-Studio/public/Shoal-Compare.mp4) · [与前几期同速对照](../../Aftertides-Studio/public/Shoal-Reference.mp4) · [三只同场换靶](../../Aftertides-Studio/public/Shoal-Minions.mp4)

![五把武器的两段动作](../../Aftertides-Studio/public/Shoal.png)

## 动作和实战

沿用原来的五个物品 ID、职业、基础伤害、魔力消耗和使用间隔。下表中的帧从 0 开始，每秒 60 帧。命中时刻取自 CloudStage 固定靶。距离和目标大小会改变实战命中时间。

| 编号和旧名 | 新武器 | 目标距离 | 施放与判定 |
| --- | --- | --- | --- |
| 07 苇书 | 星涌法杖 · 魔法 | 376 px | 第 5 帧发射星弹，弹体离杖后独立飞行。第 12 帧开炮，光束随杖尖移动至第 19 帧。固定靶在第 10、14 帧命中，两次倍率分别为 0.62 和 0.92。 |
| 10 风筝线 | 翠羽长弓 · 远程 | 392 px | 两段弦跟随箭尾，弓臂受力弯曲，松弦后回弹。第 5 帧放箭，两侧箭稍晚张开再交汇。同一轮对同一个敌人只命中一次，倍率 1.61。 |
| 58 猩红回廊 | 赤膛连铳 · 远程 | 361 px | 每 14 帧一次。第 2 帧点火，第 4 帧贯穿固定靶。后坐带动根部的高温气体，子弹沿出膛方向飞行，退壳声晚于枪声。 |
| 64 夜莲籽 | 花翎短杖 · 召唤 | 300 px | 蜂鸟每 36 帧在两个高度放针，在第 11、21 帧各命中一次。喙、两侧翅膀和针的起点跟随同一只蜂鸟。 |
| 80 大海的心跳 | 跃潮短杖 · 召唤 | 339 px | 小鲸先潜再跃，每 48 帧循环一次。仅第 14 到 23 帧跃击时有接触伤害，水花和回游不伤敌。 |

两把召唤杖都是持续仆从，每只占一格。右键指定目标，失去目标时回到玩家身边。旧的莲花暂眠与复点追击已经移除。多只同时出手时按席位错开起手并交替朝向。实际命中回调单独播放命中工程和声音。玩家自己的星涌光束和连铳命中会有轻微镜头震动，开启弱化效果后停用。

## 资源和制作

[Equipment.png](Equipment.png) 和 [Fliers.png](Fliers.png) 是 ImageGen 生成的透明零件原图。`import.cjs` 按握柄、武器发射端、弦、翅膀关节和箭头定位裁片。`acts.py` 从同一组运动曲线导出网格、握持采样和 C# 扫掠判定。`paint.py` 处理材质、流动、高光和击中细节。主体用可编辑的 Effekseer 1.80.8 动态模型节点，配合 Rill 材质、局部遮罩、独立粒子和延时发射。15 个工程共用一个 [Shoal.efkpack](../../Aftertides/Assets/Effekseer/Shoal.efkpack)，可解压后用编辑器打开各自的 `.efkefc`。动作和网格的源文件保留在此目录。重新生成会覆盖手工改过的导出件。

[Drift.png](Drift.png) 是 ImageGen 生成的局部灰度素材。取烟气、浪沫和碎点的不同区域，随网格上的 UV 流动。实际的轮廓、速度和断裂位置来自运动曲线。

复用 [Undertow 工具链](../Undertow/README.md)。从仓库根目录执行以下命令，提前设置好 `EFFEKSEER`、Node.js 的 sharp 和 playwright-core、Python 的 NumPy、SciPy、resvg-py 及项目中已有的素材依赖。

```bash
python3 Tools/Shoal/forge.py --mode bare
python3 Tools/Shoal/forge.py --mode body
python3 Tools/Shoal/forge.py --mode full --install
python3 Tools/Shoal/sounds.py
python3 Aftertides-Studio/viewer/build.py
bash Aftertides-Studio/capture.sh w7,w10,w58,w64,w80 full
python3 Tools/Shoal/verify.py
bash Tools/Shoal/showcase.sh
bash Tools/Shoal/compare.sh
bash Tools/Shoal/reference.sh
python3 Aftertides-Studio/publish.py --offline
```

`compare.sh` 默认读取本轮改动前的开发分支提交，浅克隆需要提供包含旧版五段录像的提交号作为第一个参数。对照视频保留原速与各自机位，旧片不足时停在末帧。前几期参照视频较短时循环，声音取自新版。

`revision.sh` 读取双彗版合集所在的目录，追加 7 号的四分之一速回放。已拉取对应的 gh-pages 历史时，可以这样复现。

```bash
previous=$(mktemp -d)
git show b0a611c593e41b43ea9d372a0a79545e231dcf7a:Shoal.mp4 > "$previous/Shoal.mp4"
bash Tools/Shoal/revision.sh "$previous"
```

## 观察与回测

- [分层和中断](../../Aftertides-Studio/previews/Shoal-ABC.mp4) 同步展示无纹理动作、无辉光材质、完整表现、转向、提前中断和命中。选择 7 号时，独立页从第 7 帧叠加第二个工程。命中工程单独选择，由战斗录像展示具体触发位置。
- 7 号双彗版的内外层亮度太接近，连续出手像两条布带。新版用短星弹引出贯穿光束，光芯收窄，让翻卷的蓝紫气流从两侧显出来。放慢后能看清杖尖、星弹和收束后的残光分别怎么走。
- 10 号两支侧箭的尾迹过长，原速下会连成三角形。缩短侧箭尾迹，留下主箭的飞行线。58 号出膛瞬间有方头红条，调整了火舌的速度与宽度，按枪口后坐的轨迹校准焰根。
- 64 号保留小蜂鸟的尺寸，短促的飞针在手机上仍偏细。80 号把整片尾浪打散成局部浪沫。三只同时穿过目标时浪花有短暂重合。
- [固定靶和反向挥空](../../Aftertides-Studio/previews/Shoal-Hits.mp4) 对照了 23 次实际命中和无目标状态。粉色线仅出现在诊断录像。对反向瞄准并将靶移出射程的 CloudStage 录制目录执行 `python3 Tools/Shoal/verify.py --miss 路径`，检查五把都没有命中音画，无目标的两只仆从只待机。
- 移动测试在独立 CloudStage 副本里于每帧选取 aim 前设置 `player.Center=home-new Vector2(5*(k%26),0)`。录制 w7 后执行 `python3 Tools/Shoal/verify.py --moving 路径`。三次施法都验证了星弹离手后保持发射原点、光束随杖尖移动至收束、余光留在原地。
- 多仆从测试让三只仆从同时出现，再将指令目标切到玩家另一侧。两种仆从的三个席位均先后命中两只靶。测试覆盖本地逻辑和离屏合成，联机延迟、正式客户端的地形遮挡和真机性能仍需实机确认。
