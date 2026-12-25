# Effekseer 渲染器优化验收

2026 年 12 月 17 日，Windows x64、RTX 5070 Ti、FNA3D D3D11、Effekseer 1.80.8。当前交付包和记录在 [Renderer 目录](../Output/Effekseer/Renderer)。上次的 [基础系统验收](EffekseerValidation.zh-Hans.md) 对应另一版构建。

## 先看绯棘书

[上下同步录像](../Output/Effekseer/Renderer/Bramble-60.mp4) 上方为旧库，下方为新库。也可打开 [旧版完整画面](../Output/Effekseer/Renderer/FixedOld/battle.mp4) 和 [新版完整画面](../Output/Effekseer/Renderer/FixedNew/battle.mp4)。武器画面由项目私有的 SoundingLab 武器预览器在离屏 FNA 设备录制，1280×720，60 帧每秒，250 帧，无声。对照版仅裁切、上下拼接和添加文字。视频使用 YUV 4:2:0，判断一像素亮丝请看下方无损帧。

工作区在本次开发中有武器代码更新。两条录像用同一份源代码快照，仅更换原生库，武器编号 19，场景 0，距离 464。两次都从第 14 帧开始，第 19 帧首次命中，第 96 帧开始右键，共 4 次命中。第 18 帧看藤身与细丝，第 19 帧看前沿及花影，第 100 帧看双藤汇合。按首帧为 0 计数。[旧版报告](../Output/Effekseer/Renderer/FixedOld/report.log) 和 [新版报告](../Output/Effekseer/Renderer/FixedNew/report.log) 留有逐次记录。此处使用的武器版本与最初用户截图有差别，攻击距离、动作时序和判定由武器实现决定。

## 与 WebGL 逐帧对照

对照用附件内的 WebGL 2 和 WebAssembly 运行库、相同工程、种子 13217、1600×900 正交画布、每单位 100 像素。游戏侧为真实 tModLoader 图形客户端，用独立存档进入 Driftglass07。只在验收 Mod 里固定镜头、清测试底色、截取帧缓冲并录制无损 RGB 视频。第 240 帧起回到世界背景。每次录制 360 帧，末帧活跃实例和粒子均为 0。

[深底无损图](../Output/Effekseer/Renderer/Bramble-dark.png) 从上到下为 WebGL、旧版和新版默认设置。[黄昏色无损图](../Output/Effekseer/Renderer/Bramble-sky.png) 依次为 WebGL、旧版、新版关闭高光保护、新版默认设置。两图都取各自施放后的第 4 帧。黄昏色是均匀背景 RGB (83,65,84)，实战场景另见武器录像。

| 测试 | 旧版 | 新版关闭高光保护 | 新版默认开启 |
|---|---:|---:|---:|
| 绯棘书，暗底 | 2.110 | 1.589 | 1.588 |
| 绯棘书，黄昏色 | 1.790 | 1.368 | 5.572 |
| 绯棘书，暗底斜射 | 1.502 | 1.144 | 1.143 |
| 赤熔牙，黑底 | 3.783 | 3.521 | 3.521 |
| 水弹，黑底 | 4.545 | 3.734 | 3.734 |
| GPU 用时中位数，毫秒 | 0.0503 | 0.0437 | 0.0501 |

前五行是每组第 0 至 15 帧与同底色 WebGL 的 RGB 平均绝对误差，每通道范围 0 至 255。计算区域从 (416,270) 起，宽 880、高 360。固定使用参考图中任一通道与底色相差超过 5 的像素，这个统计不测区域外的漏光。GPU 行取首 30 帧以后的 1 倍有效绘制及有效延迟计时，含世界背景片段。GPU 时间会波动，不代表整帧性能。原始数据见 [旧版](../Output/Effekseer/Renderer/Before/metrics.json)、[关闭保护](../Output/Effekseer/Renderer/Original/metrics.json) 和 [默认设置](../Output/Effekseer/Renderer/After/metrics.json)。

高光保护是主动的显示调整。默认模式下，黄昏色背景的绯棘书保留更多红色，因此偏离同底色 WebGL 的直接加法结果。要按原始颜色对照，请在客户端设置的「Effekseer 实时特效」里关闭「保留高光颜色」。默认高档下白芯的断续亮点减少，暗红倒刺和主体之间仍有层次。2 倍模式关闭保护时，黄昏色误差由 1.443 变为 1.450，并非每个倍率都更贴近网页。

## 实现和验证范围

- 原生工程的 CMakeLists.txt 对选为线性过滤的纹理启用三线性过滤，使用固定 SDK 源码重新编译内置受光和无光照像素着色器。设备支持四重采样时，每个采样点单独计算纹理坐标和颜色。自定义材质与扭曲着色器保留原实现。
- Bridge.cpp、Graphics.h 和 Composite.hlsl 直接从多重采样纹理完成最终合成，在 SDR 上先逐样本处理高亮再求平均。去掉一张常驻的单采样 RGBA16F 纹理，1600×900 时减少约 11 MiB 的颜色纹理容量。扭曲按需保留独立背景副本。没有增加游戏帧回读、额外发光层或全屏曝光。
- EffectManager.cs、Native.cs 和中英文配置提供高光保护开关。测试代码在 Tools/Effekseer 的 Check.ps1、EfkCheck/Probe.cs、Reference.cjs 和 Compare.py。构建和复验命令见 [运行说明](EffekseerRuntime.zh-Hans.md)。
- BuildMod.ps1 构建通过。[图形客户端记录](../Output/Effekseer/Renderer/After/client.log) 可查实际后端和资源加载。[样例录像](../Output/Effekseer/Renderer/After/Samples/game.mp4) 覆盖闪电、火焰和背景扭曲，闪电及火焰仍有大面积强闪。[专服检查](../Output/Effekseer/Renderer/After/Server/dedicated.txt) 确认常规服务器未载入图形库。[重载记录](../Output/Effekseer/Renderer/After/Reload/cycles.txt) 确认旧原生库卸载并成功重建，tModLoader 仍报告旧的 Aftertides 托管程序集存活。尚未定位这一既有问题。
- 本次未覆盖联机旁观、低端显卡、非 D3D11 环境或所有未来自定义材质。没有改写原始 Effekseer 工程、武器参数或碰撞代码。
