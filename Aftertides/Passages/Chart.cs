using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Aftertides;

internal readonly record struct Port(string Title,string Story,string Notes,string Ending,int Steps,int Seconds);

/// <summary>Every errand starts from a relic left by its guardian. Completion is optional;
/// the core Atlas path, older world flags, and the two forks in each volume stay intact.</summary>
internal static class Soundings
{
    internal static Port At(int i) => Atlas.Zh?Chinese[i]:English[i];
    internal static readonly Port[] Chinese={
        new("拾贝人","第一口钟下，三只幼蟹躲在退潮后的小水洼里。最小的一只还不会倒着走。",
            "踩开贝壳，等浪尖卷起时原地跳。跟幼蟹一起越过白浪，下一池会多来一浪。","最小的那只学会了横着走。三个潮池都热闹起来了。",6,62),
        new("有人点过灯","芦苇熄灭了。雾里的摆渡人只会跟着那晚的三声哨音回来。",
            "循灯前行，在亮着的苇灯旁稍作停留。雾来时船长要停步护灯，等暖光重现。","船头搁着一盏灯，灯芯还暖。",7,72),
        new("追风缝帆","破帆被风举在空中。把金线穿回每一只风眼，风就会再次借路。",
            "依次穿过移动风环。每过一环会为翅膀补充风力；如果错过，停下来等它降下。","一孔、一针。一面认得回程的帆。",7,50),
        new("补月匠","碎瓷里画着半个月亮。剩下的一半，要用自己的影子拼回去。",
            "踩住高亮瓷片，等金线缝合再换下一块。裂纹闪红时离开，等光恢复。","碎片没有藏起来。新月多了一道金边。",5,64),
        new("最后一炉","潮下有一座炉子。火不可以熄，可烧得太旺，谁也去不了对岸。",
            "清退窃火者，再把炉火引向两侧风箱。依次完成三轮，别在热浪经过时停步。","火种藏进炉膛。明天，海水也能开花。",6,105),
        new("霜迹","白鹿离开后，冰上只剩一串空心脚印。仔细看，它们在慢慢消失。",
            "沿着雪印跑过两岸。脚下出现裂纹就跳开，在起雾前踩中下一枚。","踩到最后一道印子时，远方长出一片森林。",8,46),
        new("慢一齿","空港的齿轮多走了一拍。船会准点出发，可它总是昨天的船。",
            "在指针扫过金色刻度时踏入对应齿轮，或站在齿轮上等它到达。下一圈反转。","齿轮咬合。失约的汽笛终于响起。",5,65),
        new("迁林","红树连夜起锚。每一粒种子都在找一块和故乡一样温暖的泥土。",
            "跃摘四荚，站定实栽。每战食日圣甲，首次回潮：左暖每株回 6 血，右清每株扩 22；全清留 1 音。","树影映在船舷上。这里也有家了。",8,78),
        new("借影","食日者留下一片还在移动的夜色。一场白昼正从地平线赶来。",
            "听到倒数就追上月影，在日冕合拢的瞬间躲进蓝色影区。影区会随每一轮换位。","光没有夺走影子。它们暂时共用了一轮太阳。",5,54),
        new("风舵起城","鲸背的房屋一夜之间沉到了云下。第一扇窗仍然等着天亮。",
            "从下跃碰风舵，等两翼展开。最后一组外舵会牵动中央；清走每次惊起的鲸虱。","鲸翻了个身。今天的第一声钟响，来自云上。",6,112),
        new("倒悬井","井里的每一扇窗都开在相反的岸上。井沿的倒影从来不会撒谎。",
            "站到亮窗相对的倒影里。沿蓝线穿过井心去另一端；碰到真窗只会掀起涟漪。","井底也有星辰。只是那里没有上下。",6,59),
        new("无火守夜","圣徒留给你的火焰没有温度。只要两岸仍在彼此守望，它就不会灭。",
            "先清空熄烛的灰灵，再点亮该岸烛台。沿不断换边的烛光走，直至两岸相连。","守夜人交了班。到黎明时，谁也没落下。",6,112),
        new("把昨天送还","有一道航迹总比你晚十步。把时间带到尽头，再回去接它。",
            "先依次穿越三枚时间印。随后折返，接住倒放的航迹，在它经过时与它相逢。","昨天回到海底。你第一次听见了明天。",6,69),
        new("深海赋格","沉船的琴管进了水。有一行旋律，需要身体代替琴键。",
            "音珠落在琴键上时，站在对应音列里。提前看下一颗的落点；失拍会重奏这一小节。","末音落定，鲸群从水底唱出了另外一声部。",9,60),
        new("退场圆舞曲","女爵的舞会没有门。舞伴们说，只有退着走的人才能离开。",
            "跟随三拍舞影转身，第三拍靠近花环。避开蔷薇的刺，错误的舞步不会清空进度。","最后一步退回岸边。舞池还在转。",6,57),
        new("午夜花圃","莲花的花粉落在暗处，只有同时照亮三座花台，才能看清花心。",
            "用脚步让花台发亮，在光芒熄灭前连亮三处。再触碰花心采下种子，完成两轮。","花开时，连夜色也透出脉络。",8,72),
        new("无北之夜","所有罗盘都指向你。真正的北方只在仪盘重合的那一刻出现。",
            "循两支指针的交点找星。停留至定位完成，当箭头交叉变红时先避开。","你把北方写到了信封上。这次，地址只有一颗星。",6,66),
        new("引魂水道","白塔旋转，远处有一艘船迟迟没有靠岸。它在等一束不会伤人的光。",
            "击退岸上白影，穿过灯塔扫开的缺口，站住一轮点亮浮标。共三段水道。","空船进港。最后离船的，是一束光。",6,116),
        new("潮汐天平","白天和黑夜终于相遇，但迟迟不敢靠近。让两片海拥有同样的重量。",
            "在日、月两端间轮换停留。将两个水位同时推过金线，满溢的一侧会缓慢回落。","海面齐平。日月在同一个浪头上相逢。",3,75),
        new("给明天的海","二十段航程只缺一封归信。带着它去海最深的地方，放下一盏灯。",
            "拾三页信，寄给来时的自己或后来人。借两次月影曝光，清潮灵，走到海岸图重合，再回灯下读信。","你回来了。潮汐图志的最后一页，画的是出发的地方。",9,135)
    };
    internal static readonly Port[] English={
        new("The Beachcomber","Three small crabs are lost in the pools beneath the first bell.","Wake each shell underfoot. Jump as the wave curls. Each pool adds one more surge.","Three little pools stir back to life.",6,62),
        new("A Light Was Here","The ferryman in the fog remembers only three notes.","Linger by each warm light. The captain must stand still in fog, then lead on when the flame returns.","The wick is still warm.",7,72),
        new("Stitch the Wind","A torn sail catches high on the wind.","Thread the moving hoops in order. Each one restores your flight. Missed one? Wait for it to fall.","A sail that knows the way home.",7,50),
        new("Mend the Moon","Half a moon is painted on the broken porcelain.","Hold each shard to mend its seam. Step away while it glows red.","The moon wears a golden seam.",5,64),
        new("Last Firing","A single ember smoulders under the tide.","Defeat the fire thieves, then work the lit bellows. Move when the heat crosses you. Three firings.","Even seawater may blossom tomorrow.",6,105),
        new("Frost Tracks","A string of hollow prints recedes into the frost.","Run to the next print before the mist. Jump clear when the snow cracks underfoot.","A forest takes root beyond the last print.",8,46),
        new("One Tooth Slow","Yesterday's ship is always on time.","Occupy the marked cog as the hand crosses gold. Expect it to reverse after a catch.","The overdue whistle sounds at last.",5,65),
        new("Transplant","A mangrove has weighed anchor. Its seeds still need a home.","Pick four pods at sea. First Reprise vs Eclipse Scarab: left +6 HP per tree; right +22 reach. Four right keep one note.","A second home in the hull's shade.",8,78),
        new("Borrowed Shade","Daylight is racing across the horizon.","Follow the moon. Stay in blue shade as the corona closes. The shadow changes course each round.","For a while, they share a sun.",5,54),
        new("Windward City","A town on a whale sank below the clouds. One lit window waits for dawn.","Jump into the vanes from below. In the last bank the outer vanes toggle the center too. Defend the city after each lift.","On the far side of the sky, a bell rings.",6,112),
        new("Inverted Well","Every window opens on the opposite shore.","Cross the well to the reflection opposite the lit window. The real window only ripples.","There are stars below, too.",6,59),
        new("The Candle Watch","A cold flame survives as long as two shores keep watch.","Clear the ash shades, then kindle a candle. The light crosses to the other shore each round.","Nobody is left behind at dawn.",6,112),
        new("Yesterday's Courier","Something is following in your wake.","Pass three time seals. Retrace the route, meeting your own echo on the return.","Tomorrow can finally be heard.",6,69),
        new("Fugue in the Deep","Water fills the organ pipes of a shipwreck.","Stand on the key under each falling note at impact. Watch the next one. Misses replay the bar.","Whales sing the missing voice.",9,60),
        new("The Exit Waltz","Only a backward step opens the door.","Follow the dancer. Meet the rose on beat three, avoiding the thorns.","The ballroom keeps turning.",6,57),
        new("Midnight Garden","Three cups of light may call a flower from the dark.","Light all three petals before they fade, then harvest the heart. Repeat as the flower turns.","Even the darkness shows its veins.",8,72),
        new("No North Tonight","Every compass points at you.","Follow the intersection of the two needles. Hold to survey a star. Step away when the needles turn red.","A letter addressed to a single star.",6,66),
        new("The Lightship","A boat is waiting for something gentler than a searchlight.","Defeat the shadows and kindle a buoy in a break between sweeps. Light three channels.","A beam of light disembarks last.",6,116),
        new("Two Measures","Day and night have met but dare not draw near.","Alternate between the sun and moon. Bring both tides past gold together before they ebb.","Sun and moon share a single wave.",3,75),
        new("Tomorrow's Sea","One letter remains. Carry it to the deepest water.","Gather three pages and choose the addressee. Catch two moon shadows, rout the tide, align the coasts and read your reply by lamplight.","The last page shows where you started.",9,135)
    };
    internal static int Spool(int c)=>c switch{
        0=>ModContent.ItemType<SoundingSilk>(),1=>ModContent.ItemType<LanternGlass>(),
        2=>ModContent.ItemType<OrbitAmber>(),_=>ModContent.ItemType<SeabedInk>()
    };
    internal static string SpoolName(int c)=>Lang.GetItemNameValue(Spool(c));
    internal static string Trophy(int n)=>n switch{3=>Atlas.L("金帆","Gold"),2=>Atlas.L("银帆","Silver"),1=>Atlas.L("铜帆","Bronze"),_=>Atlas.L("待启航","Unsailed")};
    internal static string School(int s)=>s switch{0=>Atlas.L("近战","Melee"),1=>Atlas.L("远程","Ranged"),2=>Atlas.L("魔法","Magic"),_=>Atlas.L("召唤","Summon")};
}

public abstract class Spindrift : ModItem
{
    public abstract int Chapter {get;}
    public override string Texture=>"Aftertides/Assets/Passages/"+Name;
    public override void SetStaticDefaults()=>Item.ResearchUnlockCount=20;
    public override void SetDefaults()
    {
        Item.width=30;Item.height=30;Item.maxStack=Item.CommonMaxStack;
        Item.value=Item.sellPrice(silver:3+Chapter*4);
        Item.rare=Chapter switch{0=>ItemRarityID.Green,1=>ItemRarityID.LightPurple,2=>ItemRarityID.Red,_=>ItemRarityID.Purple};
    }
}
public sealed class SoundingSilk:Spindrift{public override int Chapter=>0;}
public sealed class LanternGlass:Spindrift{public override int Chapter=>1;}
public sealed class OrbitAmber:Spindrift{public override int Chapter=>2;}
public sealed class SeabedInk:Spindrift{public override int Chapter=>3;}
