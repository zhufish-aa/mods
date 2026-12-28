# 深渊鲸歌潮的制作和复核

游戏入口在 `Aftertides/World/Whalesong`。事件由世界主机管理，巨鳗的头和八个脊节共享生命。撞击取头部碰撞箱。渲染、脊节受击箱和放电起点共用 `Anatomy.cs` 的姿态时钟和沿脊线积分得到的位置。抬头、合颌、摆尾和转身分别由动作控制。垂灯是放电前摇。直接命中头部和脊节使用同一基础防御，穿透弹在多次命中时有衰减。

## 素材

在仓库根目录运行。需要 Node 与 pngjs、Harbour 和 Crest 已用的 Python 依赖，以及 Effekseer 1.80.8 的命令行导出器。

```sh
node Tools/Whalesong/atlas.cjs
python3 Tools/Whalesong/sound.py
export EFFEKSEER=/path/to/Effekseer
python3 Tools/Whalesong/discharge.py bare
python3 Tools/Whalesong/discharge.py body
python3 Tools/Whalesong/discharge.py full --install
```

- `Lantern.png` 保存原画。atlas 按像素覆盖率拆出上颌、下颌、身体与灯饵等部件。调整分界时一并检查嘴部连接点和发射位置。
- `Whalesong.efkpack` 可按 ZIP 解开。保留目录结构，直接在编辑器打开 Voltaic、BreakerPulse 或 Hatch 的 efkefc。修改生成器时，以 60 Hz 为单位。Voltaic 的局部 X 轴标准长度是 900，运行时只沿 X 轴拉到预警长度。复用 Harbour 的 Temper 和 Rill 材质。前两条测试命令只写 Output。
- Sounder、Induction 和 ArcCrack 分别对应鲸鸣、蓄能与电击，独立于背景音乐。

## 回放与判定

沿用 Tools/Othersea 的隔离世界、tModLoader 和图形依赖。先构建当前 Aftertides，再执行以下命令。profile 取第一行 Isolated profile 输出的目录。

```sh
OTHERSEA_SONG=1 bash Tools/Othersea/check.sh "$library" "$mod"
for mode in bare body shipping; do
    bash Tools/Whalesong/review.sh "$profile" "$mode"
done
bash Tools/Stormtide/watch.sh "$profile"/review/{bare,body,shipping}/w1.mp4
HARBOUR_GAME="$mod" bash Tools/Harbour/check.sh marrow Dawn 1
```

只跑逻辑可在第一条命令前另加 `SONG_DRY=1`，此时跳过录像和后续回放。marrow 检查在未加载子世界库的里世界深礁下层进行。它还会在团灭后用号角重开，通过游戏的死亡流程逐只击杀并核对巨鳗实际掉落。

SongChecks 记录固定机位下的游戏绘制和逐帧事件。玩家移动、射击、波次击杀、调血和收尾由脚本控制。怪物出招、子弹运动和电弧碰撞走模组代码。review 以同一份记录在 WebGL 中重放 Effekseer 并混入音效。三种版本只替换本批特效，分别用于检查无材质动作、去光晕的材质和发布版。

| 片段 | 复核点 |
| --- | --- |
| 第二阶段连续口炮 | 前两次单发，第三次扇开。口腔在预警前到位，放电后再后坐 |
| 灯饵第一次垂落 | 五道斜电同时落下，随后接扇射 |
| 第三阶段游电 | 逐节放电到尾，尾端扇射。跟随节奏换位 |
| 两次斜切 | 第一击留空，第二击穿过原空隙。预警和余辉均无伤害 |
| 灯饵第二次垂落 | 五道斜电每隔 5 帧依次落下，受击和光照均不影响出招。战斗结束后清空残弹和脊节 |

同步检查会在口炮蓄力中途把头部网络数据交给另一个实例，比对全部脊节位置。真机联机延迟、玩家装备强度和通关时长仍需另测。
