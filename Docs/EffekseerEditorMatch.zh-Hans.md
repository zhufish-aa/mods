# Effekseer 全工程编辑器还原验收

2026 年 12 月 17 日。测试使用 Windows x64、NVIDIA RTX 5070 Ti、FNA3D D3D11、tModLoader 2026.10.3.1 和 Effekseer 1.80.8。

[新版模组](../Output/Effekseer/EditorMatch/Aftertides.tmod) · [两种背景对照](../Output/Effekseer/EditorMatch/Backdrop.png) · [全工程左右同步录像](../Output/Effekseer/EditorMatch/Comparison-60.mp4) · [三路对照](../Output/Effekseer/EditorMatch/Three-way-60.mp4) · [实机录像](../Output/Effekseer/EditorMatch/Live/game.mp4)

## 使用

模组配置 → Effekseer 实时特效 → 编辑器还原。默认开启，高画质、1 倍、Gamma。新注册的武器和 Boss 工程自动走同一条路径。已用旧版配置手动打开线性色彩空间时，复现这批结果需要关闭线性并重载。选择「极高」会改变采样密度，不能用它复核这里的逐像素结果。关闭「编辑器还原」并重载可以回到增强模式，随后「保留高光颜色」才会生效。

当前两个正式包共 26 个工程，Flux 有 23 个，Fang 有 3 个。没有改美术资源、武器判定或战斗节奏。原版 Dust、手绘网格和其他未接入 EffectManager 的画面不受这项设置控制。

## 实测

每组覆盖[清单](../Output/Effekseer/EditorMatch/shots.csv)中所有工程从第 0 帧到各自 EndFrame，合计 674 帧。表中误差单位为 8 位颜色的一级，取值 0 到 255。均值只算特效区域，峰值查整张图。两边任一个 RGB 通道与底色相差超过 5 级就纳入特效区域。按有效像素数加权，避免大块空背景稀释均值。

| 录制模式 | 底色 | 特效区域累计像素 | 单通道平均绝对误差 | 全画面最大单通道误差 | 任一通道差值超过 5 的像素 |
|---|---|---:|---:|---:|---:|
| [增强模式，固定相机](../Output/Effekseer/EditorMatch/Game/editor-errors.csv) | #0E1924 | 9,287,700 | 1.765767 | 225 | 1,377,399 |
| [编辑器还原，固定相机](../Output/Effekseer/EditorMatch/Exact/editor-errors.csv) | #0E1924 | 9,237,246 | 0.0000257 | 1 | 0 |
| [编辑器还原，固定相机](../Output/Effekseer/EditorMatch/69515b/Exact/editor-errors.csv) | #69515B | 9,206,525 | 0.0000542 | 1 | 0 |
| [编辑器还原，游戏相机](../Output/Effekseer/EditorMatch/GameView/editor-errors.csv) | #0E1924 | 9,238,980 | 0.075001 | 114 | 31,410 |

增强模式使用同一版模组关闭还原开关，与新模式在同一播放时刻比较。结果同时包含首帧推进、采样和颜色合成的差异。三路录像从左到右依次为编辑器、增强模式、编辑器还原。

左右同步录像和[四例截图](../Output/Effekseer/EditorMatch/Comparison.png)左边为编辑器，右边保留游戏相机。该组使用纯色背景，游戏视图矩阵在 X、Y 各有 1/256 像素平移，见[相机记录](../Output/Effekseer/EditorMatch/GameView/client.log)。约 0.34% 的有效像素至少一个通道相差超过 5 级，亮线边缘局部差值可达 114。正式游戏保留视图矩阵，便于和玩家、弹幕对齐。

绯棘书截图取 Bramble 第 4 帧。下排底色来自用户游戏截图人物左侧天空，取 x=70 至 144、y=218 至 222 的 RGB 中位数，用这一个颜色作为均匀背景。红光在编辑器和游戏里都更偏粉白。测试只隔离底色的影响，原截图里的技能方向、攻击距离、目标移动、命中叠加和场景后处理也会影响观感。

## 参考图和游戏取样

- 逐个校验正式包中工程、模型、贴图等文件和源目录的哈希。在独立进程中用本机官方编辑器的 Core、Viewer 和 EffectRecorder 重新打开每份 .efkefc，离屏录制 DX11 PNG。没有手动操作编辑器界面。录制日志里有独立进程的 EfkStorage 共享存储提示，所有工程均完成输出。暗底[无损录像](../Output/Effekseer/EditorMatch/editor-source.mp4)解码后和 674 张参考 PNG 逐像素相同。
- 统一为 1600×900、正交视野 16×9，每单位 100 像素，帧基准 60 Hz，单次播放、无 Bloom。相机朝向为负 Z，位置 Z=50，光照方向 (1,1,1)，主光 215、环境光 40。使用这版录制器对应的种子 35。Blunder 和 Bramble 在两端都左移 400 像素以容纳向右延伸的主体。
- 游戏端在独立存档 Driftglass07 进入真实 tModLoader 图形客户端。测试模组核对已注册工程清单。在世界绘制后清底，用同一批活跃实例和同一套渲染器重绘一遍，不再推进时间。固定相机使用单位矩阵，游戏相机读取当前 GameViewMatrix。记录无损 RGB，检查帧号、时长、有效像素和每通道误差。正式模组不含截图回读或视频播放。拼接视频缩小并转为 YUV 4:2:0，仅用于观察动作。
- 默认路径使用 SDK 内置着色器和纹理采样，先合并多重采样的浮点高亮再输出。关闭额外的高光改色。用固定局部原点和精确轴对齐正交视图减少大坐标抖动及细线偏移。只对新实例首次更新使用零步长，避免跳过起始状态。四重采样时 1600×900 增加约 11 MiB 的可复用颜色目标。

## 实机和边界

[实机记录](../Output/Effekseer/EditorMatch/Live/frames.csv)共 1,160 帧，前 240 帧用于黑底和倍率对照，第 4 秒起可看完整世界。包含移动跟随、1 至 1.32 倍镜头、分层、密集并发、反重力及高速 Boss 战。记录到 15 次弹幕命中，最后活跃实例与粒子归零。另录制[官方雷击、火焰和咆哮样例](../Output/Effekseer/EditorMatch/Live/Samples/game.mp4)。全片按原速解码并查看连续抽帧，逐像素测量只针对上述四组受控录像。

在第 240 至 1159 帧中有 833 帧提交过特效绘制。GPU 延迟计时中位数 0.100 ms，95 分位 0.472 ms，CPU 提交中位数 0.067 ms、95 分位 0.244 ms。第 325 帧提交耗时达到 21.87 ms，有单帧尖峰。数据包含多档画质和多层绘制，采集时还在录屏，不能作为其他机器的帧率承诺。

[显示测试](../Output/Effekseer/EditorMatch/Live/Diagnostics/client.log)确认 1280×720 窗口、1920×1080 全屏、1600×900 窗口的目标尺寸均正确。[服务端检查](../Output/Effekseer/EditorMatch/Live/Server/dedicated.txt)未加载原生库。[热重载](../Output/Effekseer/EditorMatch/Live/Reload/cycles.txt)前后都成功绘制，重新初始化前原生库数为零。旧 Aftertides 托管上下文仍存活，[此前移除渲染系统的对照组](../Output/Effekseer/Control/cycles.txt)也存在这一现象，根因尚未定位。

这批数字适用于当前工程、固定输入和本机图形后端。新材质、不同显卡、透视镜头、场景深度、编辑器后期、真实战斗中的动态输入和多层叠加均需另测。原网页预览见[上一轮 WebGL 对照](EffekseerRenderer.zh-Hans.md)。

## 文件和复验

渲染接入位于 Aftertides/Common/Effekseer 下的 EffectManager.cs、EffectInstance.cs、Native.cs 以及两份本地化配置。原生实现位于 Tools/Effekseer/Native 下的 Bridge.cpp、Graphics.h、Composite.hlsl 和 CMakeLists.txt。测试使用 EditorReference.ps1、Check.ps1、EfkCheck/Probe.cs 和 CompareEditor.py。

按[接入文档](EffekseerRuntime.zh-Hans.md)准备资源、测试存档和构建环境。编辑器默认位置在 D 盘 VFXFoundry 的本地安装目录，可指定 -ToolBin。Check.ps1 在隔离的配置里用 -EditorMatch 显式开启还原，省略时运行增强模式。以下命令会更新验收文件。

```powershell
pwsh -File Tools/Effekseer/Build.ps1
pwsh -File BuildMod.ps1
pwsh -File Tools/Effekseer/EditorReference.ps1
pwsh -File Tools/Effekseer/Check.ps1 -Catalog -EditorMatch
python Tools/Effekseer/CompareEditor.py Exact --max-error 1
pwsh -File Tools/Effekseer/Check.ps1 -Catalog -SkipBuild
pwsh -File Tools/Effekseer/Check.ps1 -Catalog -EditorMatch -WorldCamera -SkipBuild
python Tools/Effekseer/CompareEditor.py Game GameView
pwsh -File Tools/Effekseer/EditorReference.ps1 -Background 69515B
pwsh -File Tools/Effekseer/Check.ps1 -Catalog -EditorMatch -Background 69515B -SkipBuild
python Tools/Effekseer/CompareEditor.py --background 69515B --max-error 1
pwsh -File Tools/Effekseer/Check.ps1 -Gameplay -EditorMatch -SkipBuild
pwsh -File Tools/Effekseer/Check.ps1 -Gameplay -EditorMatch -Samples -SkipBuild
pwsh -File Tools/Effekseer/Check.ps1 -Gameplay -EditorMatch -Diagnostics -SkipBuild
pwsh -File Tools/Effekseer/Check.ps1 -Gameplay -EditorMatch -Server -SkipBuild
pwsh -File Tools/Effekseer/Check.ps1 -Gameplay -EditorMatch -Reload -SkipBuild
```
