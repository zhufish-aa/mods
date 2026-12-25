# 赤熔牙 · 蓄力前斩

用 Effekseer 1.80.8 打开解压后的工程。保留 Model、Texture、Material 的相对位置。右键蓄力时同时播放 Backdraft.efkefc 和 Kindle.efkefc，松手时播放 LavaFang.efkefc。左键普通挥剑不播放这三个工程。

## 两段动作

- Backdraft 跟着玩家中心。第 0、4、8 帧，Wind 和 GoldThreads 的三道火流先后起势。第 44 帧三道火流转到同一斜面。Ground 在脚下转动，Embers 提供地面映光和上升的余烬。松手后用 6 帧收尾。
- Kindle 的中心在从握点到剑尖的 16% 处。Wick 是火心，Inward 把星点分批吸到手边。第 43 到 48 帧，Veins 的横向星芒伸长，FullHeat 达到最亮。第 48 帧对应右键按住 0.8 秒。松手后手边的光用 4 帧收尾。
- 两份蓄力工程均为 88 帧。继续按住右键时，游戏只循环第 56 到 87 帧，满蓄闪光只出现一次。编辑器播放整个时间轴会重新出现闪光。对照视频用正交宽 3.84、高 2.16 的黑底镜头，中心在 (0, 0.36)。用游戏中每帧的握点驱动 Kindle。
- LavaFang 用玩家中心当原点。按 60 帧每秒制作，画面第 0 帧对应松手后的第 1 次更新。Mantle 是斩面，Striation 是内部流纹，FlameTips 是往后撕开的火舌，GoldEdge 是刃口，Cinders 是脱离刃口的余烬。
- 松手后第 3 到 10 次更新有伤害。第 4 次更新时前沿扫到正前方，第 7 次更新时斩面完整展开，第 10 次更新到达最远处。之后刃口开始断裂。命中反馈由游戏按实际接触触发，工程中不会预先播放。
- 关掉 GoldEdge 和 Cinders 可以单独看主体。模型坐标每单位对应游戏里 100 像素，正 X 指向出手方向。左右、斜向和未蓄满时的尺寸由游戏决定。

## 重新导出

工程放在仓库的 Output/LavaFang，生成器在 Tools/LavaFang。构建使用 PowerShell 7、Python、NumPy 和 Effekseer 1.80.8。脚本的第一个参数可指定 Effekseer 的 Tool/bin 目录。

编辑已有工程后执行 `pwsh -File Tools/LavaFang/Pack.ps1`。它重新打开工程，把模型三角面、颜色、纹理坐标、节点顺序和出现时间写进现有的双层网格格式。只支持本工程使用的无变换模型、普通或加法混合及 Rill 材质。新加的编辑器特性需要在游戏渲染器里另行支持。

改几何动作时，修改 Arc.py 并运行 `pwsh -File Tools/LavaFang/Export.ps1`。这会重新生成并覆盖三份工程和模型。改变前沿形状或时序时，同时核对 LavaFang.cs 里的判定。打包后运行 `pwsh -File BuildMod.ps1` 构建模组。

游戏读取 Aftertides/Assets/Ossuary 中的 Backdraft.mesh、Kindle.mesh 和 LavaFang.mesh。TideFX.Prism 调用项目现有的网格渲染器。着色器先乘一次透明度，FNA 的加法混合又乘一次。Pack.py 只对两份蓄力工程的加法层取透明度平方根，减轻细光变暗。玩家输入、朝向、剑尖历史位置和命中由 Aftertides/Items/Armory/LavaFang.cs 控制。

## 素材

模型由 Arc.py 生成。蓄力的三带绕流和汇星运动改编自用户提供的 Undertow 工程的 winding、gather 和 circles，按赤熔牙的时长、握点和火色重做。火流、星点和光晕用动态网格的顶点颜色与透明度绘制。

前斩的 Striation 使用项目已有的 Fresnel 工程材质 Rill.efkmat。Glaze.png 为 1024 × 384 RGBA 笔触，Bias.png 为 1024 × 256 RGBA 扰动纹理，材质读取红绿通道。两张图均来自项目已有的 Aftertides/Assets/Ossuary。游戏沿用 Armory/GaleSmith 图集里的赤熔牙和原有音效。
