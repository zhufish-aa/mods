# 潮墨 · 动作特效分镜和技术验收 / 开发设计，不是通过结论
禁止将这份表当实玩样本。每列由真实状态/确认命中驱动；UI、音乐、世界构造、负载与联机另设等价验证。使用 VertexPositionColorTexture 三角带的宽度来自划迹、速度和着力，不拼直尺；路径交错时不从上一扫接到新一刀。连续技每次触发偏移按实际 AI，表中“拍”为动作相位，不齐刷刷同拍产生新威胁。
- L1 背面：Edge 预乘 AlphaBlend。脚下或目标前贴一层 SmokePuff 或 Fissure，牌面浓度 22–30%，体积动作加冷色虚影；不往 HUD 上叠。
- L2 主势：NoiseRibbon+微粒流光沿实际轨迹蚀边，白核落在受力侧；近战使用 SlashArc，远程 SharpSpark 或 Crest，法术 RuneCircle，召唤物保留具象主躯并延迟抖翅。Body、Core 由 Additive 分离计算。0–.18 周期 EaseInCubic，.18–.48 EaseOutBack，击发后四帧 EaseOutExpo。高亮时短白核只占能量纹理约 1/5；受击反馈最多四帧，层叠减亮。
- L3 单次峰：ImpactStar 真实击中帧 0–2 或起势松弦帧 0–3，低闪模式保留形状。L4 位移：TornRing 或 Crest 在命中后 2–18 帧从局部向外非均匀卷起，错相分离；.64–1 的末势 EaseInOutQuint 阈值溶解。L5 碎屑颗粒沿切线、背光或落点法向飞出；15–39 帧，阻力、旋转、亮斑与拖拽，末端先降粒子量再减主色。泡/沫=Foam；羽=Feather；花/叶=Petal；甲瓷岩霜屑=Shard；时焰虹=SharpSpark。双潮一冷一暖。20 把直接掉落在施法时套用装备动作，60 件分流装备按真实运动段，召唤绝不在每个代理单位重复高亮全屏。
- 编译 → 自有 FNA 画布校验真实材质/顶点、边缘、缩放与混合状态 → 亮暗环境及正常尺寸实战逐招复核 → 独立评审。缺实战证据不得标作成品。评委需在不读说明的情况下从正常速度说出攻击起点、可避方向、真正危险时刻。游戏版本、实战帧、判退原因与下一次交付分开保存。
   
|槽|装备与实际目标|三段色 Edge / Body / Core|L1|L2|L3|L4|L5|
|---|---|---|---|---|---|---|---|
|0|磬壳 掷出会循声偏转的钟壳，归途可再次命中|112539 22d9cc fffce2|Fissure|钟檐偏轴扇缘|击中 0–3|碎沫拍钟口|泡|
|1|SkipperTile 月片沿弧线连跳，落点溅起水花|112539 22d9cc fffce2|Fissure|掷片月牙|击中 0–2|每次落点短浪|泡|
|2|UndertoneJar 在指向处敲响一圈向内收紧的水纹|112539 22d9cc fffce2|Fissure|空瓮凹环|击中 0–2|反向水谷|沫|
|3|SaltPorter 小蟹侧身冲过目标，带着钟声折返|112539 22d9cc fffce2|Fissure|偏身蟹钳|出手 0–2|弹跳破水|甲|
|4|ReedCurtain 荡开柳帘，第三次挥动会伸展到远端|20212d 6ee47a f7ffca|SmokePuff|湿重叶帘|击中 0–3|第三鞭露珠|叶|
|5|WickPost 递出灯笺，信封在指向处向两边展开|20212d 6ee47a f7ffca|SmokePuff|剪角花笺|击中 0–2|向左右开灯|叶|
|6|苇书 两盏灯先散开，再追向最近的敌人|20212d 6ee47a f7ffca|SmokePuff|两瓣冷灯|击中 0–2|并飞后向内|焰|
|7|MarshWisp 萤火停在目标头顶，点亮一条垂直灯路|20212d 6ee47a f7ffca|SmokePuff|沼气垂灯|出手 0–2|萤囊燃后下坠|焰|
|8|LeewardKnot 左右交替抖开帆索，第三下结成双环|122343 42bef6 e5fff5|SmokePuff|两股帆索|击中 0–3|收尾打扣弹回|羽|
|9|风筝线 同时送出三片逐渐收束的飞羽，不消耗弹药|122343 42bef6 e5fff5|SmokePuff|三枚鹰羽|击中 0–2|尖端并锋|羽|
|10|StormVane 两股侧风错时穿过指向处|122343 42bef6 e5fff5|SmokePuff|双股岬风|击中 0–2|交换出入口|羽|
|11|Foldling 纸燕高高飞起，再沿斜线俯冲|122343 42bef6 e5fff5|SmokePuff|双折纸燕|出手 0–2|降落弹开翼缘|羽|
|12|KintsugiFan 折扇徐徐张开，合扇时金线扫过扇面|1c2549 74d4dd fff7d2|SmokePuff|金缮扇骨|击中 0–3|落闩时扫过扇面|瓷|
|13|KilnBead 每第三颗釉珠会在落点裂成三角瓷片|1c2549 74d4dd fff7d2|SmokePuff|开釉瓷弹|击中 0–2|第三颗外翻裂片|瓷|
|14|GlazeSeal 在指向处印一枚瓷章，裂纹从中央生长两次|1c2549 74d4dd fff7d2|SmokePuff|开片纹瓷印|击中 0–2|内叶与绕身裂纹|瓷|
|15|碎瓷小戏台 召唤一只瓷蛾，交替射出一对釉线|1c2549 74d4dd fff7d2|SmokePuff|双纱夜蛾|出手 0–2|釉粉分两次下垂|瓷|
|16|赤熔牙 挥斩送出炽热的拱形熔浪，使敌人着火|2f132f ff6919 fff09b|Fissure|熔牙火浪|击中 0–3|下缘卷墨|岩|
|17|PumicePod 黑石直行后破壳，火花从落点向上喷涌|2f132f ff6919 fff09b|Fissure|掩火晶壳|击中 0–2|向上翻涌|岩|
|18|MantleCup 热泉先在脚下开口，再在指向处喷发两次|2f132f ff6919 fff09b|Fissure|泉眼暗窟|击中 0–2|沸孔两喷|焰|
|19|CoalSnail 熔螺绕行，拖出的余烬短暂停留|2f132f ff6919 fff09b|Fissure|活焰螺旋|出手 0–2|螺尾留星|焰|
|20|Hoarfork 冰枝沿手臂抽长，前端分出两叉|171743 699efe e4ffff|SmokePuff|枝杈划霜|击中 0–3|两角追生|霜|
|21|GlacierComb 霜梳划出一条冰道，下一阵风将它吹回|171743 699efe e4ffff|SmokePuff|霜齿结台|击中 0–2|反卷冰风|霜|
|22|霜弦 三根冰弦依次散开并滞留后向前刺出|171743 699efe e4ffff|SmokePuff|三弦弓臂|击中 0–2|悬置齐发|霜|
|23|WinterHare 雪兔在两岸起跳，每次着地都震出冰花|171743 699efe e4ffff|SmokePuff|兔足碎冰|出手 0–2|两岸奇数绽冰|霜|
|24|GiltEscapement 机括分三拍推进，第三次越过常规行程|24152b eba640 fff6bc|Fissure|暗金轮簧|击中 0–3|第三棘越界拉紧|屑|
|25|星轨轮 抛出能在地形间反弹四次的飞轮，不消耗弹药|24152b eba640 fff6bc|Fissure|风箱轮辐|击中 0–2|反弹侧擦火|屑|
|26|BrassHelix 两枚偏心齿轮相遇两次，夹住中央的敌人|24152b eba640 fff6bc|Fissure|错齿咬盘|击中 0–2|轴心剪切|屑|
|27|TinFin 黄铜飞鱼绕到身后，用测距线划过目标|24152b eba640 fff6bc|Fissure|金属鱼鳞|出手 0–2|回声折束后飞散|屑|
|28|MangroveHeel 挥出根须，稍后在原地再长一簇|0a3339 57ec7e f0ffc6|SmokePuff|攀附树根|击中 0–3|从把手到根尖二次生长|叶|
|29|SeedKite 种荚飞到指向处，三枚嫩芽顺风滑向更远处|0a3339 57ec7e f0ffc6|SmokePuff|种荚弹舌|击中 0–2|三道嫩芽|叶|
|30|RingReader 年轮从内向外扩张，树心稍后再响|0a3339 57ec7e f0ffc6|SmokePuff|藤芯年轮|击中 0–2|脉纹再响|叶|
|31|寄生兰 召唤一株流浪兰，投放会分裂的种球|0a3339 57ec7e f0ffc6|SmokePuff|寄生兰瓣|出手 0–2|弹囊开裂|叶|
|32|蚀日双弧 两轮日弧反向旋绕，穿透敌人|351031 ff9026 fff3b4|SmokePuff|日冠与新月|击中 0–3|双弧交错|焰|
|33|NoonShutter 光圈在指向处闭合，第三次照亮整条来路|351031 ff9026 fff3b4|SmokePuff|向内熔合火线|击中 0–2|三度反烧|焰|
|34|UmbraFolio 一弯暗月移过日面，食甚和复明各响一次|351031 ff9026 fff3b4|SmokePuff|明火绕乌轮|击中 0–2|目眩后日冕|焰|
|35|WaxBeetle 甲虫绕日滚动，一圈内两次推过目标|351031 ff9026 fff3b4|SmokePuff|琥珀滚珠|出手 0–2|两次浪起|屑|
|36|Portico 向上挑斩，随即向前劈落，可命中两次|0f2456 55beda f7ffff|Fissure|上挑回斩|击中 0–3|收刃|冷光|
|37|CloudMail 飞信越过窗格，信尾在落点垂下一道雨帘|0f2456 55beda f7ffff|Fissure|雨信拉帘|击中 0–2|银线织水|泡|
|38|云海号角 命中时震出一圈浮空声波|0f2456 55beda f7ffff|Fissure|鲸喉弧浪|击中 0–2|纵深回声|沫|
|39|RoofWhale 幼鲸巡游，经过目标上空时落下一座屋檐|0f2456 55beda f7ffff|Fissure|鲸背飞檐|出手 0–2|摇翅抖出雨幕|泡|
|40|WellWinch 井绳兜住前方的月影，收绳时扫回身前|251443 895ff5 f5efff|SmokePuff|绳月对折|击中 0–3|井纹收束|虹|
|41|深井重光 交替射出折射光束与分叉光束，不消耗弹药|251443 895ff5 f5efff|SmokePuff|折射瞳棱|击中 0–2|两路线虹|虹|
|42|PupilMirror 在指向处开井，瞳孔张合时各映出一道天光|251443 895ff5 f5efff|SmokePuff|井瞳瞬开|击中 0–2|两束反光|虹|
|43|LensManta 镜魟在两侧折光，折线经过它锁定的目标|251443 895ff5 f5efff|SmokePuff|翼镜折光|出手 0–2|侧翼重折|虹|
|44|VesperLoom 交叉两道祷带，离手后在原处再织一次|350f2d fd5950 fff6ca|SmokePuff|十字风带|击中 0–3|脱手后反织|焰|
|45|PilgrimLine 灯队次第向前，第三队会列成一道横阵|350f2d fd5950 fff6ca|SmokePuff|祈灯上巡|击中 0–2|第三排齐燃|焰|
|46|ColdVotive 把指向处的无火灯向最近的敌人倾倒|350f2d fd5950 fff6ca|SmokePuff|折灯一挑|击中 0–2|倾落余烬|焰|
|47|无火龛 召唤一座巡游灵龛，定时放出三束灯焰|350f2d fd5950 fff6ca|SmokePuff|圣龛灯羽|出手 0–2|三朵升焰|焰|
|48|迟到的秒针 斩出三道时痕，悬停后倒转|251037 fea855 fff8d3|SmokePuff|偏光时钟刃|击中 0–3|停针后逆痕回切|时|
|49|SandFerry 沙舟掠过后，在指向处留下倒流的砂瀑|251037 fea855 fff8d3|SmokePuff|沙舟沿星潮|击中 0–2|返回逆砂瀑|时|
|50|HourTulip 花苞在指向处停留，依次开放三层花瓣|251037 fea855 fff8d3|SmokePuff|旋瓣刻痕|击中 0–2|三次逆开|时|
|51|MinuteFox 小狐穿过目标后停一拍，循足迹倒走|251037 fea855 fff8d3|SmokePuff|狐足星刻|出手 0–2|踏痕自放回|时|
|52|Choirmaster 拍棒依次落下，第三拍同时指挥整个半圆|101d48 55dcd4 e6fffe|SmokePuff|拍棒金裂|击中 0–3|第三拍向外荡开|沫|
|53|FugueReel 一行乐谱飞出，停顿后倒数第二音再响|101d48 55dcd4 e6fffe|SmokePuff|声浪柔页|击中 0–2|倒数二拍回落|沫|
|54|鲸骨管风琴 轮奏三个音位；第三拍同时奏响和弦|101d48 55dcd4 e6fffe|SmokePuff|偏谐泛音|击中 0–2|第三度交响|泡|
|55|BellowsEel 风箱鳗伸缩身体，放出两道竖直的和声|101d48 55dcd4 e6fffe|SmokePuff|呼吸风箱|出手 0–2|海雾回柱|沫|
|56|CourtyardWaltz 沿三拍舞步交替旋转，最后一拍绕身一周|390e3c f63f6d fff1d5|SmokePuff|舞裙旋刃|击中 0–3|末步绕身|花|
|57|猩红回廊 把玫瑰射向敌人，绽出回旋花瓣，不消耗弹药|390e3c f63f6d fff1d5|SmokePuff|蔷薇螺旋|击中 0–2|反转绯瓣|花|
|58|GlassCorsage 镜花旋开，先响花心，再响交错的花萼|390e3c f63f6d fff1d5|SmokePuff|镜萼尖心|击中 0–2|萼片错开|花|
|59|CourtPeacock 孔雀在目标身后开屏，再将翎羽合回中央|390e3c f63f6d fff1d5|SmokePuff|孔雀羽刃|出手 0–2|逆羽合屏|羽|
|60|NectarMoth 引飞蛾沿身前的花瓣游走，第三拍绽开整朵花|21123d b963ff ffeaff|SmokePuff|流萤掠花|击中 0–3|最后一圈旋蕊|花|
|61|PlumeSpool 送出花粉，在落点聚成一朵向上游的花|21123d b963ff ffeaff|SmokePuff|逆风筒芯|击中 0–2|花冠上浮|花|
|62|MidnightRain 三阵花雨穿过指向处，越落越高|21123d b963ff ffeaff|SmokePuff|花瓣雨帘|击中 0–2|层层逆落|花|
|63|夜莲籽 召唤夜光花，绽出追逐敌人的花粉|21123d b963ff ffeaff|SmokePuff|莲火花粉|出手 0–2|聚合光蕊|花|
|64|寻北针 挥斩送出三道追踪最近目标的罗盘针|091747 44bdfe f0ffff|SmokePuff|三叉磁针|击中 0–3|急转微曜|时|
|65|Draftsman 展开折尺，第三次将前方风向折成直角|091747 44bdfe f0ffff|SmokePuff|尺骨旋开|击中 0–2|第三次折角|屑|
|66|WindAtlas 两条航线在指向处相交，各自扫过一遍|091747 44bdfe f0ffff|SmokePuff|星径分野|击中 0–2|交切两次|时|
|67|LongitudeTern 燕鸥环行测绘，两条相垂的经线轮流亮起|091747 44bdfe f0ffff|SmokePuff|燕翼测绘|出手 0–2|经纬反照|羽|
|68|IvoryKey 拧动塔匙，灯芒先近后远扫出两道弧|3a1320 f89925 fff2bd|Fissure|匙齿卷光|击中 0–3|两道摇摆弧|屑|
|69|EmberLift 把一粒火送到塔顶，照亮下方一线海面|3a1320 f89925 fff2bd|Fissure|翻折海面|击中 0–2|顶部返照两侧破浪|焰|
|70|白塔挽歌 照出一束贯穿的白光，命中后裂成骨雨|3a1320 f89925 fff2bd|Fissure|夜明灯塔束|击中 0–2|棱骨雨下|屑|
|71|Watchling 守塔鸮原地转头，让灯束来回扫过敌人|3a1320 f89925 fff2bd|Fissure|夜鸮转头|出手 0–2|双向返照|羽|
|72|EbbThread 昼丝向前抽动，夜丝从远端反向折回|091332 32c7eb fffce2|SmokePuff|昼丝与暗纱|击中 0–3|迎潮回卷|虹|
|73|昼夜双生 每次射出两条交织的光鱼，不消耗弹药|091332 32c7eb fffce2|SmokePuff|两尾光鳞|击中 0–2|绕旋后交汇|泡|
|74|LunarEstuary 日月从相反方向汇合，潮水随后漫过河口|091332 32c7eb fffce2|SmokePuff|双潮对流|击中 0–2|合口坠潮|沫|
|75|TwoHomes 双头鱼以明暗两面交替靠近，尾迹相交|091332 32c7eb fffce2|SmokePuff|双鳞异色|出手 0–2|尾尖缠结|虹|
|76|ShoreOfAll 收拢三条河，继而向外送出环身回潮|1b143d 63ead9 fffbe2|SmokePuff|三河合朔|击中 0–3|围绕玩家回流|沫|
|77|AddressToSea 送出一艘纸船，海面从终点逐格折回|1b143d 63ead9 fffbe2|SmokePuff|逆行纸船|击中 0–2|折返卷页|羽|
|78|OceanCadenza 三拍终止式：引潮、合流、绽开海上繁星|1b143d 63ead9 fffbe2|SmokePuff|水雾绽星|击中 0–2|三拍归海|虹|
|79|大海的心跳 召唤微型海神，交替使出潮汐齐射与追猎|1b143d 63ead9 fffbe2|SmokePuff|星潮掌纹|出手 0–2|鱼群散啸|沫|
