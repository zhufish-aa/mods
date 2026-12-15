using Terraria;
using Terraria.ModLoader;
namespace Aftertides;

// A cleared piece remains available while exploring. A live encounter overrides it
// and the chosen movement is a real alternate orchestration, not a speed change.
public sealed class Songbook : ModSceneEffect
{
    static int solo=-1,slot=-1;
    internal static int Movement{get;private set;}
    public override SceneEffectPriority Priority=>SceneEffectPriority.Environment;
    public override int Music=>slot;
    public override float GetWeight(Player player)=>.9f;
    public override bool IsSceneEffectActive(Player player)
        =>!Main.dedServ&&solo>=0&&player.whoAmI==Main.myPlayer&&!Main.gameMenu&&Voyage.Cleared(solo)&&!Crossing.Running&&!Atlas.Busy();
    internal static bool Playing(int i)=>i==solo;

    // These are album tracks, not a phase count. The first three Mirane tracks
    // retain their combat paths. #4 is the old finale; #5 is the six-star reply.
    // Durations are for the listening sleeve, rounded to the nearest second.
    // Never inspect a file, read tags or start a decoder in the drawing loop.
    readonly record struct Cut(string Suffix,string Time,string Zh,string En,string NoteZh,string NoteEn);
    static readonly Cut[][] Records=
    {
        new Cut[]{ // 01 Bellback
            new("","1:13","双响","Second Bell",
                "一高一低两声铃。等第二声，再跳。","Two bells, high and low. Jump on the second."),
            new("_2","1:15","碎礁","Shattered Shoal",
                "听木块敲两下，碎礁又接回了双铃。","Two wooden knocks bring the bells back.")
        },
        new Cut[]{ // 02 Reedlight
            new("","1:01","渡口","The Crossing",
                "数两次摇桨，听琴声在两桨间点灯。","Two oar strokes. Hear the keys light the gap."),
            new("_2","1:05","熄岸","The Unlit Bank",
                "风暴最静的地方，有一声越唱越高的挽歌。","The lament climbs as the storm falls quiet.")
        },
        new Cut[]{ // 03 GaleKite
            new("","0:56","借风","Borrowed Wind",
                "试着把两组三拍，数成三组两拍。风转了。","Count two threes as three pairs. The wind turns."),
            new("_2","0:55","断桅","Mastbreak",
                "鼓声忽然消失，船板上还剩谁的脚步？","When the drums drop out, listen for a footfall.")
        },
        new Cut[]{ // 04 KilnMoth
            new("","1:01","裂线","The Hairline",
                "拨弦数三二二，低弦却从另一头数。","The plucks count 3, 2, 2. The bows count back."),
            new("_2","1:01","满窑","Kiln Ablaze",
                "再点火之前，窑里空了整整四小节。","Four bars of cool air before the kiln relights.")
        },
        new Cut[]{ // 05 Caldera
            new("","1:12","炉口","Mouth of the Furnace",
                "低弦咬住一个音，高弦隔了两拍才落下。","The low strings hold. Two beats later, a bend falls."),
            new("_2","1:05","熔珠","The Sea on Fire",
                "火声最盛时，听清音吉他和圆号隔水说话。","Listen for clean guitar answering a distant horn.")
        },
        new Cut[]{ // 06 Rimehart
            new("","1:18","霜迹","A White Track",
                "冰花落下是琴声，最后化开的却是一口气。","A struck note freezes. A flute breath thaws it."),
            new("_2","1:17","白刺","Fields of Spears",
                "第一拍只有冰和风。下一拍，鹿才蹬地。","Ice and wind on one. Hooves land on two.")
        },
        new Cut[]{ // 07 Nautarch
            new("","1:15","公转","The Revolutions",
                "每圈三十一齿。听羽管键琴在哪里漏了一音。","Thirty-one teeth. Where does the harpsichord skip?"),
            new("_2","1:18","失齿","Missing Tooth",
                "发条卡住时，还有两下木棍敲在空处。","The spring jams. Two sticks tap empty air.")
        },
        new Cut[]{ // 08 RootOracle
            new("","1:17","扎根","Taking Root",
                "拇指琴走两步，枝头已拨了三声。","Two thumb-piano steps. Three plucks overhead."),
            new("_2","1:18","二次开花","The Second Bloom",
                "圆号托着长笛，树冠再开一次才听见人声。","A horn lifts the flute. Voices open the canopy.")
        },
        new Cut[]{ // 09 SunScarab
            new("","1:07","交日","Crossing Suns",
                "只数七小节。你等的第八小节被它吃了。","Count seven bars. The scarab swallows the eighth."),
            new("_2","1:07","黑午","Black Noon",
                "俯冲时吉他让开，低声吟唱与琴弓交替。","In the dive, low voices trade beats with bows.")
        },
        new Cut[]{ // 10 Skywhale
            new("","1:10","云脊","Cloudbreak",
                "低鸣跨过两小节，笛子和琴键才点亮那扇窗。","A low call spans two bars. Flute and keys light a window."),
            new("_2","1:16","鲸落","The Falling City",
                "乐队退去两小节，等高音浮出云顶。","The orchestra steps away for two bars. A voice rises.")
        },
        new Cut[]{ // 11 WellIris
            new("","0:58","回旋","The Iris",
                "听第一扇井闸。数到二、二，再落三步。","First shutter: two steps, two more, then three."),
            new("_2","1:05","内折","The Inward Fold",
                "还是七步，这次先落三步，再走两双。","Seven steps again. This time count 3, 2, 2."),
            new("_3","1:00","深井","The Vertical Sea",
                "第三扇井闸把三步藏在中间。听低声齐唱。","Last shutter: 2, 3, 2. Low voices hold one note.")
        },
        new Cut[]{ // 12 LanternSaint
            new("","1:19","无火","Where No Fire Burns",
                "独唱点灯。第三小节，低弦先察觉了风。","A lone voice lights the wick. Low strings sense wind."),
            new("_2","1:30","轮祷","Alternating Rites",
                "两边的人轮流祈祷，听谁先换气。","Two sides take turns in prayer. Who breathes first?"),
            new("_3","1:18","熄灯","Extinguishing",
                "最后留出一整个大拍，等管风琴自己熄灭。","One whole beat for the last organ chord to fade.")
        },
        new Cut[]{ // 13 Chronoray
            new("","1:05","指针","The Way Forward",
                "记住最初的琴锤。它还会从另一头游回来。","Remember the hammer strikes. They will swim back."),
            new("_2","1:17","倒游","Running Backward",
                "旋律往回游时，低弦的脚步还是向前的。","The melody turns back. The low strings walk on."),
            new("_3","1:10","断秒","The Missing Second",
                "听高弦把旧曲拉长一倍，急跑声已退到远处。","The strings stretch the old tune to twice its length.")
        },
        new Cut[]{ // 14 Fugue
            new("","1:08","前奏","The Entry",
                "先听管风琴说完两小节，再听双簧管作答。","Two bars of organ. The oboe replies a fifth above."),
            new("_2","1:04","应答","The Answer",
                "往双簧管下面听，大提琴另走了一条路。","Below the oboe, a cello takes a different path."),
            new("_3","1:09","静列","The Silent Register",
                "下一句会抢进来。空下来的拍子只留舱内回声。","The reply cuts in early. Echoes fill the missing beat.")
        },
        new Cut[]{ // 15 RubyCourt
            new("","0:58","第一支舞","First Waltz",
                "第二步总抢先，第三步却舍不得离开。","The second step hurries. The third lingers."),
            new("_2","1:13","逆步","Counterstep",
                "风箱停下，钢琴读信。读到最后四行提琴才来。","A piano reads a letter. Violin joins the last four lines."),
            new("_3","0:54","花墙","The Thorn Wall",
                "原来的三步舞，试着改跳两大步。","The waltz has changed. Try two long strides now.")
        },
        new Cut[]{ // 16 Noctiluca
            new("","1:27","花苞","Closed Bud",
                "听琴键先落下去，五滴雨却往上游。","The keys fall. Five drops of rain swim upward."),
            new("_2","1:22","夜粉","Black Pollen",
                "底下四次起伏，马林巴却能敲出六下。","Four swells below, six marimba taps above."),
            new("_3","1:16","万花","Night in Bloom",
                "让琴弓走完四小节。第五小节，花才开。","Four bars of bows. The flower opens in the fifth.")
        },
        new Cut[]{ // 17 Meridian
            new("","1:20","画线","Lay the Bearings",
                "听金属轻响。它每小节都晚半拍。","Follow the metal tick. It slips half a beat each bar."),
            new("_2","1:13","火图","The Burning Chart",
                "地图烧起来，电吉他接过口琴最初两个音。","An electric guitar takes two notes from the harmonica."),
            new("_3","1:08","盲航","Empty Compass",
                "失去北方，先等低弦问完四小节。","North is gone. Low strings ask for four bars.")
        },
        new Cut[]{ // 18 Ossuary
            new("","1:14","照潮","Beacon",
                "戴耳机听，海灯每五小节扫过一圈。","On headphones, follow the beam around every five bars."),
            new("_2","1:00","骨雨","Rains of Bone",
                "把九下拆成二二二三。鼓停后，骨声更近。","Count 2, 2, 2, 3. Hollow bones move closer."),
            new("_3","1:11","余骸","Bleached Channel",
                "开头没有钟。只留两小节琴键和长笛。","No bell at first. Two bars of piano and flute.")
        },
        new Cut[]{ // 19 Syzygy
            new("","1:04","双潮","Twin Currents",
                "左边长笛向上，右边大提琴向下。","Left: the flute climbs. Right: the cello descends."),
            new("_2","0:59","冲撞","Conjunction",
                "它们各唱半句，昼与夜轮流领先。","Half a phrase apiece. Day and night trade the lead."),
            new("_3","1:13","合引","A Single Orbit",
                "两条旋律终于同唱。听第五小节的人声。","Two melodies meet. Voices join them in bar five.")
        },
        new Cut[]{ // 20 LastTide
            new("","1:23","走针之序","Ink Waltz",
                "第一幕。听低音定下三拍。这也是八音匣里的曲子。","Act I. Hear the bass count the music-box waltz."),
            new("_2","1:29","碎镜狂想","Shattered Glass",
                "第二幕。玫瑰窗绽开，军鼓领起疾奏。","Act II. The rose window opens on a snare roll."),
            new("_3","0:13","最后十二秒","The Twelfth Chime",
                "第三幕。十二声大钟只在战斗中敲响。","Act III. The twelve bell strikes sound only in battle."),
            new("_4","1:33","复潮 · 旧终曲","The Waters Return",
                "留存的第四乐章。弥澜曾在这支曲子里谢幕。","The original fourth movement. Mirane's first curtain call."),
            new("_Ice","1:27","雪星回信","Snowfall",
                "专家与大师的第一幕。听雪星回赠的六个音。","Act I, Expert and Master. Listen for the six-note reply.")
        }
    };
    internal static int Movements(int i)=>Records[i].Length;
    internal static string Key(int i,int movement)
    {
        // A late NPC state packet may contain an out-of-range phase. Never
        // index the record past its cover or let bad state select the old coda.
        var record=Records[i];
        return "Music/"+Atlas.Data[i].Key+((uint)movement<record.Length?record[movement].Suffix:"");
    }
    internal static string Title(int i,int movement)
    {
        ref readonly var cut=ref Records[i][movement];
        return Atlas.L(cut.Zh,cut.En);
    }
    internal static string Sleeve(int i,int movement)
    {
        ref readonly var cut=ref Records[i][movement];
        return Atlas.Data[i].Song+"  /  "+Atlas.L(cut.Zh,cut.En)+"   "+cut.Time+"\n"+Atlas.L(cut.NoteZh,cut.NoteEn);
    }
    internal static void Pause(){slot=solo=-1;Movement=0;}
    internal static void Toggle(int i,int movement=0)
    {
        if(!Voyage.Cleared(i)||Main.dedServ||movement<0||movement>=Movements(i)||Crossing.Running)return;
        if(solo==i&&Movement==movement){Pause();return;}
        int next=MusicLoader.GetMusicSlot(ModContent.GetInstance<Aftertides>(),Key(i,movement));
        if(next>0){slot=next;Movement=movement;solo=i;}
    }
}
