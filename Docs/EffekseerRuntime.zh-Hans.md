# 回潮纪的 Effekseer 实时渲染

## 直接试用

默认开启「模组配置 → Effekseer 实时特效 → 编辑器还原」。对照 Effekseer 1.80.8 时使用高画质、1 倍内部分辨率，关闭线性色彩空间。所有经 EffectManager 播放的工程共用这个设置。修改还原模式后重载模组。见[全工程逐帧验收](EffekseerEditorMatch.zh-Hans.md)。

安装构建出的 Aftertides.tmod，进世界后把鼠标放在人物旁边。逐条输入以下聊天命令。预览只影响本机画面。

```text
/efx list
/efx bg gray
/efx play Fang/LavaFang 13217 ForegroundEffects
/efx loop
/efx speed 0.25
/efx pause
/efx step
/efx ratio 2
/efx bg world
/efx reset
```

通常直接用第一条列出资源，再用 `/efx play Flux/Pearl` 即可。短技能看不清时，先输入 `/efx loop` 和 `/efx pause`，再输入播放命令。暂停时新播放的工程会先走一帧。用 `/efx reset` 退出诊断。赤熔牙右键蓄力、松手向前斩击可以直接体验三份原工程。

| 命令参数 | 用途 |
|---|---|
| list、play 包名/路径 [种子] [层级]、stop | 列出工程、在鼠标的世界坐标播放、停止预览。默认种子 13217 |
| loop、pause、step、speed 0.25 | 循环当前预览、暂停或恢复、前进一步、设定 0 到 4 倍的时间倍率 |
| scale 1.2、ratio 1.5 | 改预览实例尺寸、改内部渲染倍率。倍率可选 0.75、1、1.5、2 |
| bg world / black / gray / white / transparent | 真实世界、黑底、灰底、白底、透明底。透明结果在不透明显示器上显示为黑底，保留独立光量 |
| blend original / opaque / alpha / add / sub / mul | 原工程、覆盖、透明、加、减、乘。强制混合仅供排查 |
| quality Low / Medium / High / Ultra | 覆盖本次画质并清掉手动倍率。常用配置可在模组设置里修改 |
| hud、reset | 性能显示开关、清除预览和本次诊断覆盖 |

诊断时钟、倍率、混合覆盖会影响这个客户端上所有通过本系统播放的特效。游戏逻辑照常推进，适合在测试世界里用。调试背景只清所选世界层的底图，上面的玩家、环境和界面仍按游戏顺序绘制。HUD 的粒子数来自 Manager.GetTotalInstanceCount，包含根和控制节点。绘制数含每个活跃层的两次全屏绘制。GPU 时间由四组不阻塞的时间戳查询估计，有几次提交的延迟，缺失时显示 --。

## 给武器或 Boss 接资源

客户端挂载一个包时会按包名和相对路径自动注册全部 .efkefc。保留工程目录结构，PNG 用原始直通道 RGBA。不要用已经被 FNA 预乘过的图。执行下面的命令，输出位置为 Aftertides/Assets/Effekseer。

```powershell
python Tools/Effekseer/Pack.py Output/LavaFang LavaFang
tar -xf C:/Users/admin/Downloads/Flux-Effekseer.zip -C Temp/Efk
python Tools/Effekseer/Pack.py Temp/Efk/Flux/Effekseer Flux
```

脚本只收集运行文件，跳过 Source 目录。可以把 .efkpack 当作 ZIP 检查。需要重开时解压到独立目录，在 Effekseer 1.80.8 里打开 .efkefc。嵌套引用可以使用包内的上级目录，禁止越出包根。文件名大小写保持一致。项目旁的 .efkproj、生成器、声音、网页预览均不参与运行时读取。

在客户端 ModSystem.Load 中调用一次 `EffectManager.RegisterPack(Mod,"Assets/Effekseer/Flux.efkpack","Flux",100,1600)`。本项目已挂载 Flux 和 Fang，不要重复注册。同一包中的工程采用统一的每单位世界像素数。末项是整个动画的保守半径，单位为世界像素。设 0 时不按中心点裁剪。通过 `Configure("Flux/Wake",1200,true)` 可以单独给一个次级发射器设半径和预算标记。可在客户端主线程预载 `EffectManager.Preload("Flux/Pearl")`。其余资源首次播放才解压，DX11 纹理、模型、材质通过 Runtime 的资源管理器按路径复用。

### 弹体、尾迹和命中

以下为 ModProjectile 内可复用的调用示例。先引入 `Aftertides.Effects`、`Microsoft.Xna.Framework`、`Terraria` 和 `Terraria.DataStructures`。已有 AI 和命中回调时，把相应语句合入原回调。示例中的种子来自弹幕标识，游戏判定与画面相互独立。

```csharp
EffectInstance head;
Vector2 previous;
public override void OnSpawn(IEntitySource source)
{
    if (Main.dedServ) return;
    previous = Projectile.Center;
    head = EffectManager.Play("Flux/Pearl", previous, EffectRenderLayer.FrontProjectiles,
                              priority: 10, seed: Projectile.identity)
                        .AttachToProjectile(Projectile);
}
public override void AI()
{
    if (Main.dedServ || Projectile.numUpdates != 0) return;
    var current = Projectile.Center;
    var direction = Projectile.velocity.ToRotation();
    head?.SetRotation(direction);
    EffectManager.Play("Flux/Wake", Vector2.Lerp(previous, current, .58f),
                       EffectRenderLayer.BehindProjectiles).SetRotation(direction);
    previous = current;
}
public override void OnHitNPC(NPC npc, NPC.HitInfo hit, int damageDone)
{
    if (!Main.dedServ)
        EffectManager.Play("Flux/Spray", npc.Center, EffectRenderLayer.FrontPlayers,
                           seed: Projectile.identity);
}
```

`AttachToProjectile` 会在每次逻辑更新结束前采样最终位置。传入 `followRotation: true` 时，旋转和局部偏移跟随弹幕的 rotation。弹幕图像如果自带 90 度偏角，可像上例一样按速度指定方向。也可使用 `AttachToPlayer(player, offset, mirrorOffset: true)` 或 `AttachToNPC(npc, offset, mirrorOffset: true)`。后两者翻转偏移，玩家偏移还会跟随 gravDir。造型镜像由调用者设负的缩放轴。已绑定的实例下一次更新会重新取父对象位置。

飞行组件的实际长度由工程决定，例如 Pearl 的主模型只有 17 帧。需要更长飞行时间时选用相应的循环工程。尾迹可以使用源工程中只在出生时继承位置的节点，也可以像 Flux 一样沿轨迹独立释放 Wake。移动根使用 SetLocation，避免把所有已生成粒子整体变换。弹体销毁时自动 StopRoot，普通子粒子是否留存仍服从原工程的跟随和父节点死亡规则。要立即中断用 Stop。可用 IsAlive、SetPosition、SetRotation、SetScale、SetColor、SetSpeed、SetRandomSeed 访问单实例。旋转单位为游戏弧度，朝右为零。随机种子应在首次更新前指定，运行中变更只影响后续随机数。Play 的 startFrame 会执行原生预推进，适合迟到的技能事件和已经进入循环段的长蓄力。

正式样例见 Aftertides/Items/Armory/LavaFang.cs 的 UpdateFangEffects。蓄力时 Backdraft 跟玩家中心，Kindle 在手到剑尖的 16% 位置。满蓄闪光只出现一次，之后循环 56 到 87 帧。松手后斩面从第 0 帧开始，沿用原本的 FangScale 和速度方向。旧网格只在对应实时实例不可用时回退。伤害窗、碰撞曲线、蓄力时间、声音和原来的命中事件未改变。

## 相机、排序和画质

所有实例用世界坐标。原生层把 Y 和游戏旋转符号反向，正交镜头从 +Z 看向原点。镜头使用当前 Main.screenPosition，投影只乘一次 GameViewMatrix.TransformationMatrix。视口尺寸决定显示大小，内部倍率只影响采样密度。画面震动、缩放和反重力由当帧变换传入。相同层级按 priority 从小到大排序，同优先级按播放顺序。相邻且单位相同的实例共享一次 BeginRendering 和 EndRendering。

| 先后 | 枚举 | tML 1.4.4.9 中的实际位置 |
|---|---|---|
| 1 | BehindNPCs | DoDraw_DrawNPCsOverTiles 前。处于普通地表 NPC 身后，特殊背墙 NPC 和背后玩家另有原版批次 |
| 2 | WorldEffects | PostDrawTiles，地表 NPC 之后、特殊缓存弹幕之前 |
| 3 | BehindProjectiles | DrawProjectiles 入口，常规弹幕之前 |
| 4 | FrontProjectiles | DrawProjectiles 返回，常规弹幕之后 |
| 5 | BehindPlayers | DrawPlayers_AfterProjectiles 入口，普通玩家之前 |
| 6 | FrontPlayers | 普通玩家返回，部分特殊覆盖弹幕之前 |
| 7 | ForegroundEffects | DrawDust 返回，仍在水面、场景后处理和 UI 之前 |

接入点都在原批次边界，不调用游戏 SpriteBatch.Begin 或 End。通过 [FNA3D 23.10 的设备扩展](https://raw.githubusercontent.com/FNA-XNA/FNA3D/23.10/include/FNA3D_SysRenderer.h) 获取实际 ID3D11Device 与即时上下文。FNA 的 GLDevice 字段只是本版原生设备指针的名字。类型必须为 D3D11。加载资源、绘制时用 D3D11.1 SwapDeviceContextState 切换独立状态，作用域退出时恢复所有管线绑定。无需改 FNA 状态缓存或创建额外窗口。依赖 Windows x64、D3D11 特性级别 11 及 D3D11.1 上下文。其他设备会记录原因并禁用该世界的原生播放。

| 档位 | 内部目标 | 次级粒子参考预算 |
|---|---|---|
| 低 | 0.75 倍，同类次级发射器两次生成至少间隔两次逻辑更新 | 2,048 |
| 中 | 1 倍，单采样 | 6,144 |
| 高，默认 | 1 倍，设备支持时用 4× MSAA，默认使用编辑器内置着色器 | 16,384 |
| 极高 | 2 倍，按面积缩小 | 32,768 |

次级发射器达到参考预算的 75% 或实例数达到预算的 1/64 时暂停接收新请求。主体不受这道限流影响。Manager 总容量 32,768，单批 8,192 个四边形。超量场景仍需给新增工程做压力测试。特效跟随实体时保守保留尾迹，静止实例使用注册半径做视野外裁剪。游戏每逻辑更新推进一次，设计帧基准为 60 Hz。绘制跳帧不改变动画速度，游戏本身减速时按游戏时间计算。调试倍率只改特效时钟。

游戏颜色先在 GPU 内复制到工作层。按原节点顺序执行覆盖、透明、加、减和乘法，背景扭曲从当时的合成结果取样。颜色附件为 RGBA16F，直通道输入由源 Alpha 参与混合，透明覆盖率单独累积，加法不改已有覆盖率。保留工程的点采样、寻址和 UV 设置。自定义材质与扭曲沿用原着色器。超采样时只对特效相对背景的颜色差做面积缩小，低倍率对差值做双线性放大，避免把底图一起滤糊。

**编辑器还原** 使用官方内置着色器、光照和纹理层级选择。高画质支持四重采样时，先把浮点样本合并到单采样 RGBA16F，再输出到屏幕。1600×900 时这个复用的中间目标约占 11 MiB。等大、同色彩空间时直接写回合成结果，不再乘 Alpha。特效和相机共用固定局部原点，最后一个活跃实例结束后才允许换原点。新实例首次更新先生成第 0 帧，其他实例继续按原速度前进。

默认与普通 WebGL 画布相同使用 Gamma 路径。线性模式只给颜色纹理做 sRGB 解码，法线和数据纹理保持原值，按目标视图格式处理最终编码。没有额外 Bloom 和全屏增曝。

**保留高光颜色** 仅在关闭「编辑器还原」后生效。黄昏天空、草地等亮背景会让彩色加法光偏白。在 SDR 的 Gamma 模式下，这个选项只对颜色通道没有净减弱且超出显示范围的彩色亮部，局部减弱混入的底色。越靠近白色亮芯，校正越弱。它不改变普通暗底、线性模式、强制混合诊断或调试纯色背景。

关闭「编辑器还原」后，高档使用前一版增强模式。内置受光和无光照材质逐样本着色，线性纹理在相邻两级之间平滑过渡。最终合成直接读取四个样本，每个样本在显示范围内限幅再平均。背景扭曲仍按需解析当时的背景。

## 构建与复验

使用 PowerShell 7、VS 2022 x64 C++ 工具、Windows SDK 的 fxc、CMake 和 Git。项目现有 BuildMod.ps1 指向 D 盘的 tModLoader。原生脚本在 Temp/Efk/sdk 取 [Effekseer 1.80.8](https://github.com/effekseer/Effekseer/releases/tag/1808) 的固定提交 b5700082b49bc5f919610880dafddc90211a9a4e，也接受 -Sdk 指向同一 Git 检出。CMake 在构建目录生成 RenderState、Renderer 和 ModelRenderer 变体以及着色器头文件，支持两种模式与诊断混合覆盖。原始 SDK 和美术资源保持原样。

```powershell
pwsh -File Tools/Effekseer/Build.ps1
pwsh -File BuildMod.ps1
```

DLL 随模组以 AftertidesFX.win64 打包。只在客户端按 SHA-256 写入本地 Mods/Cache/AftertidesFX 并校验后加载。世界卸载时释放特效和 GPU 对象，Mod 卸载再释放归档和 DLL。服务端不分配这些资源，不增加网络包。联机技能应从已同步的弹幕或 NPC 事件触发，避免所有端同时重发同一次命中。

测试需要本项目现有 Output/SandGlass/TestSave 中的 SecondWitness 和 Driftglass07 副本、Steam 正常登录、FFmpeg、Python 的 NumPy 和 Pillow。复查旧版网页还需要 Node.js、playwright-core 和 Chrome。先执行原生构建和上面的 Flux 解压步骤。测试均使用 Temp/Efk/TestSave。Diagnostics 会暂时切换真实游戏窗口的显示模式，结束时回到 1600×900。下列旧版对照命令显式沿用增强模式，会更新 Output/Effekseer 内的实测记录。复验当前默认模式请按[全工程逐帧验收](EffekseerEditorMatch.zh-Hans.md)的命令执行。

```powershell
pwsh -File Tools/Effekseer/Check.ps1
pwsh -File Tools/Effekseer/Check.ps1 -Diagnostics -SkipBuild
pwsh -File Tools/Effekseer/Check.ps1 -Samples -SkipBuild
pwsh -File Tools/Effekseer/Check.ps1 -Server -SkipBuild
pwsh -File Tools/Effekseer/Check.ps1 -Reload -SkipBuild
pwsh -File Tools/Effekseer/Check.ps1 -Linear -SkipBuild
$env:NODE_PATH="$pwd/Temp/Ossuary1808/node_modules"
node Tools/Effekseer/Reference.cjs
node Tools/Effekseer/Reference.cjs --samples
python Tools/Effekseer/Review.py
```

绯棘书的固定画面对照使用同一版测试 Mod。先用旧版原生库构建并跑 Before，再换新版原生库构建并跑 After。Original 复用新版包并关闭高光保护。检查脚本写入独立的 Output/Effekseer/Renderer 子目录。实测记录见 [渲染器优化验收](EffekseerRenderer.zh-Hans.md)。

```powershell
$env:NODE_PATH="$pwd/Temp/Ossuary1808/node_modules"
node Tools/Effekseer/Reference.cjs --compare
# 仅在持有旧版原生库时重新生成 Before。保留已有基线时跳过下一行。
# pwsh -File Tools/Effekseer/Check.ps1 -Comparison Before
pwsh -File Tools/Effekseer/Build.ps1
pwsh -File Tools/Effekseer/Check.ps1 -Comparison After
pwsh -File Tools/Effekseer/Check.ps1 -Comparison Original -OriginalColor -SkipBuild
python Tools/Effekseer/Compare.py Before Original After
```

EfkCheck 仅用于独立验收。它从游戏帧缓冲读取录像并交给 FFmpeg，未编入 Aftertides.tmod，任何录像像素都不会回传到渲染管线。脚本在完成录制后退出专用测试进程，不编辑正式角色、世界或玩家安装目录里的 Mod。
