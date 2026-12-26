# 回潮纪 · 熔日巨剑与碧潮双刃

[打开图鉴](https://zhufish-aa.github.io/mods/#w81) · [原速有声](../../Aftertides-Studio/public/Breakwater.mp4) · [和怒潮权杖同批武器对照](../../Aftertides-Studio/public/Breakwater-Reference.mp4) · [重制前后与近战慢放](../../Aftertides-Studio/public/Breakwater-Compare.mp4) · [十二张实帧](../../Aftertides-Studio/public/Breakwater.png)

## 操作与伤害

按住攻击就能接续两套近战连招。五把保留原有存档物品 ID、制作来源、职业、基础伤害、耗魔与使用间隔。81 和 83 的原右键收缆、翻页随原武器退场，不影响同系列的弓和竖琴。新连招的命中次数和分段倍率有变化。

| 图鉴与旧名 | 新武器 | 原速下的动作 | 固定靶命中帧 |
| --- | --- | --- | --- |
| 81 断缆 | 熔日巨剑 · 近战 | 前刺后压低剑身，上挑接反斩。第三击在头顶蓄力，重劈时放出向前推进的剑气 | 8、40、51、86 |
| 01 磬壳 | 碧潮双刃 · 近战 | 贴身旋斩，掷出双刃，沿高低两条路径去回各切一次，接刃后下切再反撩 | 5、31、43、53、62 |
| 83 双汐书 | 沧渊权杖 · 魔法 | 对准施放点合拢两侧急流，水柱沿世界竖直方向上冲，浪冠分开后下落 | 5、10，间隔 23 帧重复 |
| 30 乘风种荚 | 穿林重弩 · 远程 | 弩臂回弹，重矢在距出手点 348 像素处分裂。三支短箭让开中线形成扇面 | 7，间隔 19 帧重复 |
| 42 深井重光 | 碎星长弓 · 远程 | 拉弦后放出单支贯穿光箭，边缘卷开。只有箭芯判伤，命中时晶屑沿前方剥离 | 8，间隔 15 帧重复 |

帧号从零开始，按游戏的 60 Hz 逻辑计时，随目标距离而变。剑刃和飞出的剑气共享第三击的受击冷却。双刃在折返时重新开放命中，回程最后一段跟随持有者当前位置。重矢和裂矢可以先后击中同一目标，三支裂矢共享一次命中。接触声、命中特效和局部震屏由命中回调触发。降低闪光或启用低干扰设置会限制震屏。图鉴使用固定机位。

## 画面和声音

- [Weapons.png](Weapons.png) 是 ImageGen 生成的透明武器原画。[import.cjs](import.cjs) 从中提取物品、持武图和回旋双刃。持武图的握点在 (128, 128)，刃尖或发射端在 (222, 128)。[WakeGrip.cs](../../Aftertides/Items/Armory/WakeGrip.cs) 根据手臂的实际位置校准朝向。双刃离手时隐藏手里的武器。
- [acts.py](acts.py) 从手腕、重心、刃尖和弹道生成动态网格及 [BreakwaterTracks.g.cs](../../Aftertides/Items/Armory/BreakwaterTracks.g.cs) 的动作和判定。[Breakwater.cs](../../Aftertides/Items/Armory/Breakwater.cs) 控制出手、镜像、独立飞行、回收和命中。专用服务器只计算游戏逻辑。
- [paint.py](paint.py) 复用 [Veins](../Jet/Veins.png)、[Fibers](../Impact/Fibers.png)、怒潮的局部笔触及 Rill 材质。薄膜、锋线和内部漂移各自取样，粒子从刃尖、前沿、浪冠和接触点脱落。按 ZIP 解压 [Breakwater.efkpack](../../Aftertides/Assets/Effekseer/Breakwater.efkpack)，保留 Model、Material 和 Texture 目录，使用 Effekseer 1.80.8 打开任一 .efkefc。19 个工程已在空目录重新导出，导出二进制逐个比对一致。重新生成会覆盖手动修改，请先备份编辑器内的调整。
- [sounds.py](sounds.py) 合成 21 个 44.1 kHz 单声道 PCM 音效。巨剑区分蓄力、抡动、出锋和斩中。双刃有独立回转和接柄声。重弩用两次短促木托敲击，长弓留弦振和碎晶衰减。带角色的录像默认静音，点喇叭可以听到游戏事件混音。

## 复现与验收

在仓库根目录使用 [Effekseer 环境](../../Docs/Effekseer.zh-Hans.md) 与 [云端录制环境](../../Aftertides-Studio/README.md)。生成贴图需要 Node.js 和 sharp，音效合成需要 NumPy 和 SciPy。

```bash
python3 Tools/Breakwater/sounds.py
export EFK_PACK=Breakwater
export TAKES=Lunge,Ripcut,Headsman,Skate,Castoff,Scissor,Geyser,Estuary,Arbalest,Longdraw
for mode in bare body full
do
    python3 Tools/Breakwater/forge.py --mode "$mode"
    node Tools/Overture/review.cjs "$mode" "breakwater-$mode"
done
python3 Tools/Breakwater/forge.py --mode full --install
node Tools/Overture/review.cjs full breakwater-light variant
node Tools/Overture/review.cjs full breakwater-stop interrupt
TAKES=Cleave,Grind,Foamshock,Splitwood,Starcrack node Tools/Overture/review.cjs full breakwater-contact
python3 Aftertides-Studio/viewer/build.py
bash Aftertides-Studio/capture.sh w81,w1,w83,w30,w42 full
python3 Tools/Breakwater/verify.py
bash Tools/Breakwater/showcase.sh
bash Tools/Breakwater/compare.sh
bash Tools/Breakwater/reference.sh
python3 Aftertides-Studio/publish.py --offline
```

[动作、材质、完整表现和中断](../../Aftertides-Studio/previews/Breakwater-ABC.mp4) 以固定机位每秒 60 帧展示。最后一格独立循环播放五种命中。[固定靶与反向挥空](../../Aftertides-Studio/previews/Breakwater-Hits.mp4) 上排采用实击混音，下排粉色线段只标出调试判定。两套轨迹各有 33 次出招音，固定靶 23 次接触均同帧触发画面和声音，反向测试没有命中事件。另存的反向测试轨迹可用 `python3 Tools/Breakwater/verify.py --miss 轨迹目录` 核对。

初版剑气后沿有三条抢眼的长刺。第二版把撕裂限制在锋面内，缩短双刃残影并校准回手角度。水柱首版浪冠顶出画面，第二版下调峰高，调整翻卷和水滴速度，留出顶部空间。新旧对照从各自第一次施放同步播放，后半段将两把近战放慢至四分之一速。与怒潮同批的对照保留原来各自的靶距、取景和速度，只播放上排新版的声音。

Linux tModLoader 2026.10.3.1 测试世界记录角色、武器逻辑和事件。Effekseer WebGL 1.80.8 合成 30 fps 图鉴录像。使用 Linux 的 tModLoader 构建独立发行包。未测试 Windows DX11、实体手机、多人联机及长时间战斗平衡。

Chromium SwiftShader 在 640 × 360 预热后逐帧绘制并读回一个像素，单次测量的帧耗时中位数分别为重劈 10.5 ms、回旋投掷 9.3 ms、水柱 39.5 ms、重弩 6.9 ms、长弓 10.3 ms。同机怒潮 12.7 ms，空帧 0.8–0.9 ms，WebGL 报错数为零。软件渲染下水柱的独立实时预览超过 16.7 ms，可能跳帧。图鉴主画面采用录制视频，实际 GPU 仍需另测。
