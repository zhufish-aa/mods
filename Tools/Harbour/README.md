# 里世界航路 · 制作与复测

玩家路线、出现条件与战利品见 [游玩指南](../../Docs/Harbour.zh-Hans.md)。游戏代码在 `Aftertides/Harbour`。这里的测试模组、录制器、源画和中间文件均在发行模组之外。

## 战斗入口

- `SeaWarden` 以 60 Hz 推进走位、起势、攻击、收招。`ai[0]` 的整数部分记录招数，小数部分为 0.5 时表示本招已进入半血阶段。`ai[1]` 是本招时钟。`ai[2..3]` 在找路重试时保存可见的落点，起势开始后保存锁定方向。
- `Countermoves` 从第二轮起读取首招期间玩家实际经过的范围和连续滞空时间。服务器只在首招收尾时选一次后续出招顺序。连续直跑时的抢位单独判断，服务器在每招开头锁定横向。`BoardingActions` 的路线字节低两位记录出招顺序，接下来两位记录抢位方向，平台行号单独同步。`Carriage` 给炮管、枪口、刀柄及武器姿态提供同一组支点。
- `HarbourShot` 管飞行、碰撞和爆心。`StrikeLane` 的尺寸由落点、墙面和真实位移决定。预警、有效期与消退期分别处理。伤害与亮度、画质和原生渲染器的可用性无关。`DeckArms` 与 `Ordnance` 控制玩家持械、出膛和命中。
- `Seasons` 与 `Guardians` 处理遭遇、暂停、归队、撤退。`HarbourWorld` 保存发现与事件状态，校验委托、交易和战斗反馈。`SoundingRooms` 和 `FishingPools` 只在新世界建造。老世界按 `Guardians` 的补偿条件走原有地形。

## 资源

`Art` 保存透明源画。`atlas.cjs` 依照各图的注册点、格子与原生大小输出图标、分部件和姿态。改炮管或军刀时一起检查 `Carriage.cs` 的支点与翻转方向。`sound.py` 使用项目已有的音效合成工具生成单声道 44.1 kHz 音效。它不会导入音乐或录屏音轨。

`forge.py` 使用 Effekseer 1.80.8。`artillery`、`wardens`、`cutlass`、`siege`、`storm` 等模块生成各自的网格截面和运动。`patina.cjs` 从 `Surge/Surface` 与 `Undertow/Brushes` 裁取局部材质。`temper.py` 输出可编辑材质，另复用 `Rill`、`Glaze` 与 `Bias`。解开 `Harbour.efkpack` 可直接用编辑器打开各 `.efkefc`。保留其相对的 `Model`、`Material`、`Texture` 目录。修改拓扑或运动曲线后重新导出。

以下命令在仓库根目录运行。云环境使用 .NET 8、tModLoader、FFmpeg、Chromium、Node 20+、sharp、playwright-core、Python 3.11+、NumPy 和 SciPy。其他环境可指定 `AFTERTIDES_BASE`、`EFFEKSEER` 和 `CHROMIUM`。

```bash
source /workspace/.aftertides/activate.sh
export EFFEKSEER=/workspace/eff/editor/Effekseer1.80.8Linux/Tool/bin/Effekseer

# 仅在需要重建对应素材时执行
node Tools/Harbour/atlas.cjs
python3 Tools/Harbour/sound.py
for pass in bare body full
do
    python3 Tools/Harbour/forge.py "$pass"
done
python3 Tools/Crest/reopen.py Output/Harbour-full/Harbour.efkpack
```

`bare` 检查无纹理、无光晕时的形变与轮廓。`body` 检查带材质的实体、内流和侵蚀。`full` 检查局部高光、脱落颗粒和完整余韵。检查通过后安装同一份全量包，再构建发行版本。Windows 按仓库的 `BuildMod.ps1` 验证。Linux 执行以下命令。

```bash
install -m644 Output/Harbour-full/Harbour.efkpack Aftertides/Assets/Effekseer/Harbour.efkpack
bash /workspace/.aftertides/mod.sh build Aftertides
```

## 专用服务器回归

测试必须指向空目录或由本工具创建的临时目录。仅使用本地回环地址。`HARBOUR_GAME` 可以改指其他发行包。第三个参数为尺寸，1、2、3 对应小、中、大世界。相同目录及后缀会复用已有测试世界。换尺寸、难度或验证生成改动时务必另建目录。

```bash
export HARBOUR_GAME=/workspace/.aftertides/lab/Mods/Aftertides.tmod
export HARBOUR_TEST=$(mktemp -d)
bash Tools/Harbour/check.sh play Dawn 1
bash Tools/Harbour/check.sh pier Dawn 1
HARBOUR_SPRINT=1 bash Tools/Harbour/check.sh pier Dawn 1
HARBOUR_TACTICS=1 bash Tools/Harbour/check.sh pier Dawn 1
HARBOUR_RUN=1 bash Tools/Harbour/check.sh pier Dawn 1
HARBOUR_RESPONSE=1 bash Tools/Harbour/check.sh pier Dawn 1
HARBOUR_COUNTER=1 bash Tools/Harbour/check.sh dodge Dawn 1
HARBOUR_TEST=$(mktemp -d) bash Tools/Harbour/check.sh legacy
HARBOUR_TEST=$(mktemp -d) HARBOUR_DIFFICULTY=2 bash Tools/Harbour/check.sh play Master 1
```

`play` 检查打包内容、地图、NPC、事件、守宝者、钓鱼、药水、武器及网络校验。`legacy` 使用基准旧存档的副本并逐字节比对。`pier` 覆盖实心甲板、一层和三层木平台，以及起势后按下穿层。`HARBOUR_RUN` 在长桥上检查船长、巡洋舰、浮艇的两种生命阶段、两个方向和两档跑速。三轮中后两轮必须都能拦住直跑。`SPRINT`、`TACTICS`、`RUN` 这几组耐久测试在低血量时会补血，以观察后续招式。录制场次全程保留真实伤害，额外输出每次扣血所在的帧。`COUNTER` 在首轮交锋中让玩家用鲸叉把船长打过半血线。检查时允许正常的暴击与伤害浮动。

## 复现战斗样片

`record.sh` 生成仅供采集的隔离模组，使用同一套游戏控制器与绘制钩子。`.mkv` 是无 Effekseer 的无损底片，`.layers` 记录单独的前景和角色，`.json` 记录实时工程调用，`.boxes`、`.hurt`、`.dealt` 记录有效区域与生命变化。编辑器包和游戏中均不含样片。录制版禁止安装到玩家目录。

```bash
export HARBOUR_TEST=$(mktemp -d)
bash Tools/Harbour/record.sh Dawn
REUSE_TRACE=1 REUSE_CHECK=1 HARBOUR_REEL=setting bash Tools/Harbour/record.sh Dawn
python3 Tools/Harbour/verify.py "$HARBOUR_TEST"
for pass in bare body full
do
    python3 Tools/Harbour/review.py "$HARBOUR_TEST" "$pass" w{1..15} w{17..34} --out "$HARBOUR_TEST/review/edit-$pass"
done
python3 Tools/Harbour/reel.py "$HARBOUR_TEST/preview" --all "$HARBOUR_TEST" "$HARBOUR_TEST/review/edit-full"
python3 Tools/Harbour/reel.py "$HARBOUR_TEST/proof" --all "$HARBOUR_TEST" "$HARBOUR_TEST/review/edit-full" --proof --no-movie
node Tools/Harbour/screen-check.cjs "$HARBOUR_TEST/preview/Harbour.html" "$HARBOUR_TEST/screens"
node Tools/Harbour/screen-check.cjs "$HARBOUR_TEST/proof/index.html" "$HARBOUR_TEST/comparisons"
node Tools/Harbour/screen-check.cjs "$HARBOUR_TEST/preview/Harbour.html" --play
node Tools/Harbour/lens-check.cjs "$HARBOUR_TEST/review/edit-full/Effects.html" "$HARBOUR_TEST/lenses"
```

- 只录某几段可以设置 `HARBOUR_SCENE="w13 w23 w30"`。改过游戏逻辑或 `capture.py` 后须重建采集版。只改 `Checks` 时可用 `REUSE_TRACE=1`。`REUSE_CHECK=1` 仅适用于检查代码和引用的模组均未变化时。
- `w1–9` 依次为三把武器右射、左射、射空。`w10–15、17` 为守宝者和事件首领，`w16` 是独立的开放场地测试。`w18–19` 为中断与降特效，`w20–22` 为三组敌军，`w23–26` 为四场半血闪避，`w27` 为玩家还击，`w28–32` 保留首轮状态继续打第二轮。`w33–34` 从同一位置穿闪电靴起跑，仅在船长抬刀后改变一次跳跃输入。核对时先扣除相机位移，再逐帧比对船长的移动和攻击区域。测试输入通过方向、跳跃与开火驱动。调试框显示接触区域或碰撞检测的外接矩形，最终扣血还会经过视线、免疫和逐项碰撞检测。
- 要比较武器的降特效版本，在独立目录设置 `HARBOUR_REEL=sparse` 录制前三段，用 `verify.py --sparse` 指向此目录，`reel.py --proof --quiet` 后依次传入该目录和渲染输出路径。
- 片源为 Linux 上 tModLoader 隔离场景、FNA 离屏绘制和官方 Effekseer WebGL 回放。棚内房间用近似材质表示原版围岩、普通箱子、绳索与液体。玩家射击靶场与可控战斗分别记录。色彩、原版光照、原生桥、真实输入延迟和多人网络抖动需在目标客户端额外确认。
