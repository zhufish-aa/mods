# 月裂残潮 · 裂月巨螯

对应《04》卷三初的现实大陆事件④。首遇需要携带里世提灯，在距离出生点水平至少 380 像素的露天地表累计探索 7 秒。可在铁砧或铅砧用 8 玻璃、3 坠落之星制作裂月铃再战。铃可重复使用。

## 战斗

两轮分别击败 6、9 只潮涌生物，同时在场最多 4、5 只。只统计带事件标记的击杀。灯下削甲并触发暴击，天然刷出的同种生物沿用原有规则。

- 一阶段双钳扎地，左右各找 10 处地面，相邻晶刺错开两批。单钳后拉预示突进，双钳抬高预示跳砸。巨螯出钳后锁定方向。落地时两排碎晶相隔 19 帧，第二排穿过第一排的空隙。半血后等当前攻击收招再蜕甲。
- 蜕甲后双钳插进地里，晶刺从近处向两侧逐根破土。晶片从刺尖脱落，升空、翻面，再从两边掠回巨螯头顶。贴地能穿过回飞的晶片。晶刺和晶片共用各自落点，缺少支撑或净空不足时跳过该处。
- 回收期间腹甲亮起。此时巨螯受灯光照射且受到伤害，下一帧双钳砸落，扑倒 84 帧，剩余回飞晶片解体。任一职业均能打断，无需瞄准腹甲上的特定像素。未打断时背甲射出 14 枚碎晶，随后 22 道晶雨交错落下。两条路线都会接腾空横扫和跳砸。
- 现实矿脉探测器放在背包里就能标出双侧矿。落点附近只有完整的原生地层能开坑。没有安全地层或上个宝箱尚未领取时，额外奖励直接掉落。未开宝箱会在地图上标出，照亮后用交互键开启。

## 动作与素材

游戏每秒更新 60 次。二阶段蓄力从双钳后收开始计时，第 32 帧扎地，第 51 帧起每隔 4 帧掀起一对晶刺，每处伤害持续 12 帧。第 92 至 158 帧可打断。MoonClaw.cs 控制主体动作，Carapace.cs 让钳口绘制与命中共用关节。Fault.cs 负责地形探查和破土，Undertow.cs 通过首领的动作时钟同步晶片回飞和破甲。

两张 ImageGen 分件母版在 Art 下。安装 pngjs 后从仓库根目录运行 `node Tools/Moonfall/atlas.cjs`。修改裁切时同步校准钳关节、刃尖和步足。

将 EFFEKSEER 指向 Effekseer 1.80.8 可执行文件。生成器从已发布的 Harbour 包读取材质和遮罩，分别导出破土 Reefbreak 与破甲 Sunder，重新打开两个可编辑工程并编译。仅最后一条命令写入游戏的 Moonfall.efkpack。

```sh
python3 Tools/Moonfall/crystal.py bare
python3 Tools/Moonfall/crystal.py body
python3 Tools/Moonfall/crystal.py full --install
```

## 复验

使用与当前源码一致的 tModLoader 包和 Subworld Library。测试在隔离存档最后一次保存后临时搭设平地。把第一条命令打印的隔离目录作为 profile。默认合成 FNA 实帧、Effekseer WebGL 1.80.8 与游戏音效。

```sh
OTHERSEA_MOON=1 bash Tools/Othersea/check.sh "$library" "$mod"
bash Tools/Moonfall/review.sh "$profile"
bash Tools/Stormtide/watch.sh "$profile/review/shipping/w1.mp4"
```

检查无纹理动作或去掉高光的主体时，先用同一模式生成两套工程，例如 `python3 Tools/Harbour/forge.py bare` 和 `python3 Tools/Moonfall/crystal.py bare`，再运行 `bash Tools/Moonfall/review.sh "$profile" bare`。主体版将 bare 换成 body。

固定镜头录制 1,110 帧。脚本控制玩家走位、灯光和开火，在第一轮落地第二排碎晶释放时将首领生命设为 43%，第 1,058 帧触发死亡。鲸叉须与首领实际相交才结算伤害。第一次命中不亮灯，第二次亮灯打断，随后补两枪。检查 build/record.log 中两次蓄力、一次释放、84 帧倒地，以及 60 根晶刺、40 枚回飞晶片、64 枚碎晶和 22 道晶雨。倒地后不得残留回飞晶片或晶雨。另检查首遇、团灭、再战、开坑、宝箱存取与存档往返。此脚本不评估真人战斗难度。
