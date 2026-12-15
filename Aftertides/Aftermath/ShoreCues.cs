using System;
using Microsoft.Xna.Framework;
using Terraria;
using static Aftertides.Atlas;
using static System.MathF;

namespace Aftertides;

internal sealed partial class ShoreWalk
{
    internal int Stations=>Page switch {
        0 or 1 or 7 or 8 or 9 or 13 or 16=>3, 4 or 18=>2, 10 or 15 or 17=>5, _=>4
    };
    internal static string Range(Vector2 to,Vector2 from) {
        var d=to-from;
        if(d.LengthSquared()<36*36)return L("已到","HERE");
        string x=Abs(d.X)<20?"":(d.X>0?L("东","E "):L("西","W "))+Tiles(d.X);
        string y=Abs(d.Y)<20?"":(d.Y>0?L("下","D "):L("上","U "))+Tiles(d.Y);
        return x+(x!=""&&y!=""?"  ":"")+y;
    }
    internal static string Landscape(int i)=>i switch {
        1=>L("水","Water"),2=>L("树","Tree"),4=>L("云","Sky"),8=>L("渊","Deep"),_=>""
    };
    internal static string Pair(int bits){
        int first=bits&-bits;
        return Landscape(first)+(first==bits?"":" + "+Landscape(bits^first));
    }
    internal string Voice(int n)=>n switch{0=>L("左","L"),1=>L("右","R"),_=>L("跳","UP")};
    internal string Measure(in ShoreView v)
    {
        if(Step==0)return L("第一笔","START");
        var p=v.P;
        int across=(int)(Abs(p.X-A.X)/16);
        string distance=L($"{across} 格",$"{across} tiles");
        return Page switch{
            0=>CrabBeat?L("举螯！","NOW"):L("看水波","WAIT"),
            1=>Step==1?Range(A,p):(B.X>A.X?L("继续向东","EAST"):L("继续向西","WEST")),
            2=>Step==1?distance:Step==2?L($"升高 {Max(0,B.Y-p.Y)/16:0.0} 格",$"Rise {Max(0,B.Y-p.Y)/16:0.0}"):L("收线","REEL"),
            3=>Step==1?L("入窑","FIRE"):FireNow?L("现在！","NOW"):(Age%300<150?L("升温","RISING"):L("降温","COOLING")),
            4=>L($"热度 {Amount:0.0}",$"Heat {Amount:0.0}"),
            5=>Amount<SnowSpan?$"{Amount/16:0.0} / {SnowSpan/16}":Range(A,p),
            6=>Step==3?Range(A,p):distance,
            7=>Step==1?distance:Range((A+B)*.5f,p),
            8=>v.Glare switch {0=>L("两束通畅","Both clear"),1=>L("左光已遮","Left cut"),2=>L("右光已遮","Right cut"),_=>L("全暗","Both cut")},
            9=>Step==1?L($"升高 {Max(0,(int)((A.Y-p.Y)/16))} 格",$"Rise {Max(0,(int)((A.Y-p.Y)/16))}"):$"{Age/60f:0.0} s",
            10=>Step==1?L($"深 {Max(0,(int)((p.Y-A.Y)/16))} 格",$"Depth {Max(0,(int)((p.Y-A.Y)/16))}"):
                Step==4?Range(A,p):CanWing(p)&&!SameBank(p)&&v.Submerged?L("可点星","INK HERE"):
                L($"横移 {Abs(p.X-A.X)/16:0.0} 格",$"Out {Abs(p.X-A.X)/16:0.0}"),
            11=>Step==3?Range(A,p):$"{Step-1} / 2",
            12=>Step==2?Range(A,p):Step==1?$"{Age/60f:0.0} s":$"{Age/60f:0.0} / {Count/60f:0.0} s",
            13=>Step==1?CallIndex>=0?Voice(Key(CallIndex)):L("听","LISTEN"):$"{Count} / 5",
            14=>Step==3?Range(A,p):$"{(int)(Amount/6.045f*100)}%",
            15=>Step==1?L("选火把","TORCH"):
                Step==2?L($"横隔 {Abs(v.Near.X-C.X)/16:0} 格",$"Span {Abs(v.Near.X-C.X)/16:0}"):
                Step==3?L($"影 {Count*100/ShadeTime}%",$"Shade {Count*100/ShadeTime}%"):
                LightReturned(v)?L("点灯！","LIGHT!"):L("让光进来","STEP CLEAR"),
            16=>Step==1?L($"星距 {Amount/16:0.0}",$"Range {Amount/16:0.0}"):Step==2?L("二圆交点","Two circles"):L($"星距 {Count/16f:0.0}",$"Range {Count/16f:0.0}"),
            17=>Step==1?L($"升高 {Max(0,(int)((A.Y-p.Y)/16))} 格",$"Rise {Max(0,(int)((A.Y-p.Y)/16))}"):BeamAligned(p)?L("照准了！","NOW"):$"{Step-2} / 3",
            18=>L($"日 {Count}   月 {Other}",$"Sun {Count}   Moon {Other}"),
            19=>Step==3?Range(A,p):Step==1?L("未落印","No ink"):Pair(Bits),
            _=>""
        };
    }
    internal string Cue(in ShoreView v)
    {
        int j=Step;
        var p=v.P;
        switch(Page){
            case 0:
                if(j==0)return L("在池塘或海边，靠近清水表面放流。","Release the crab close to the surface of fresh water.");
                if(v.Wet || !v.Ground || Abs(p.X-A.X)<64 || !Close(p,A,380))return L("退上干岸，与小蟹横向隔开 4 至 23 格。","On dry land, stand 4 to 23 tiles to one side.");
                if((A.X-p.X)*v.Face<=0)return L("面向水里的小蟹。","Turn to face the crab.");
                return CrabBeat?L("它举螯了！现在回一声。","Claws up! Send a reply."):L("等小蟹举螯、海浪变金时回应。","Wait for the gold ripple, then answer.");
            case 1:
                if(j==0)return L("靠近光拱左端或右端的第一支亮火把。","Start at the first lit torch, at either end.");
                if(j==1)return L("记第二支火把：横移至少 4 格，抬高至少 2 格。","Second torch: at least 4 tiles across and 2 up.");
                return L("沿同一方向再过 4 格，记低至少 2 格的尾灯。","Third: go 4 more in the same direction, 2 down.");
            case 2:
                if(j==0)return L("在平地上放线，前方留一段助跑空间。","Set your line on level ground with room to run.");
                if(j==1)return Abs(p.X-A.X)>=112&&Amount<96?
                    L("脚步还不够。请在地面上继续跑。","Not enough footfalls. Keep running on land."):
                    L("朝任一侧沿地面助跑，离起点至少 7 格。","Get 7 tiles to either side on the ground.");
                if(j==2)return L("起跳！升高 2.5 格以上时，在空中松手。","Jump! Let go in the air, at least 2½ tiles up.");
                return L("落回地面，收回风筝线。","Land and reel in the kite string.");
            case 3:
                if(j==0)return L("在工作台拉一块生坯。","Take a clay blank at a work bench.");
                if(j==1)return L("靠近熔炉、地狱熔炉或困难模式熔炉入窑。","Put it in a furnace, hellforge or hardmode forge.");
                if(!Close(p,B,78))return L("回到原来的炉边，等下一次火候。","Return to the same kiln for the next band.");
                return j==2?L("第一釉：温度上升时，在金色带内落釉。","First glaze: sign the gold band on the rise."):
                    L("第二釉：等温度回落，再在金色带内落釉。","Second glaze: sign the band on the way down.");
            case 4:
                if(j==0)return L("在熔炉取火。先看看附近哪里有清水。","Borrow fire at a furnace. Find water nearby first.");
                if(Amount<35)return L("炉火已凉，回到任一熔炉边重新取火。","Too cold. Return to any furnace to reheat.");
                if(Amount>65)return L("带火走向水边。每格散热 4 度，可绕圈。","Carry it to water. Lose 4° per tile. Loops work.");
                return L("火候正好，趁热度在 35 至 65 之间临水淬火！","Quench by the water while heat is 35 to 65!");
            case 5:
                if(j==0)return L("在雪块或冰块旁，站定选一处鹿窝。","Pick a site on land beside a snow or ice block.");
                if(Amount<SnowSpan)return L($"沿地面来回滚动第 {j} 个雪球，滚满 {SnowSpan/16} 格。",$"Roll ball {j} along the ground for {SnowSpan/16} tiles.");
                return L("雪球滚好了，回到鹿窝把它堆起来。","Stack it at the fawn's starting point.");
            case 6:
                if(j==0)return L("在矿车上记下出发站，沿铁轨横向行驶。","Mark a station on a minecart. Follow the rails.");
                if(j==1)return L("继续乘车，横向离站至少 28 格。","Stay aboard. Travel 28 tiles across.");
                if(j==2)return L("离站至少 25 格，保持车速鸣铃。","Ring while moving, at least 25 tiles from home.");
                if(!Close(p,A,80))return L("不下车，回到原站 5 格以内。","Stay aboard. Come within 5 tiles of home.");
                return Abs(v.V.X)<=2.6f?L("到站了！现在签票。","At the station! Sign your ticket."):
                    L("站口就在这里，按反方向键刹车。","Brake here by steering the other way.");
            case 7:
                if(j==0)return L("从一株活树或树苗借一条枝。","Borrow a cutting from a tree or sapling.");
                if(j==1)return L("再找一株：横隔 8 至 32 格，高差 12 格以内。","Another: 8–32 tiles across, within 12 up or down.");
                return L("到两株正中的草地、土、泥或沙上授粉。","Pollinate the grass, dirt, mud or sand halfway.");
            case 8:
                if(j==0)return L("到头顶开阔处开镜，两束光都要通畅。","Open the lens with both light rays clear.");
                if(j==1)return L("在屋檐下移动，只挡住一束斜光时拍照。","Move under an eave. Block only one ray to print.");
                return Bits==1?L("换另一端。只挡住右光时再拍一张。","Change sides. Block only the right ray."):
                    L("换另一端。只挡住左光时再拍一张。","Change sides. Block only the left ray.");
            case 9:
                if(j==0)return L("落地选址，在空中留出纸飞机下滑的空间。","Mark open ground under a clear stretch of sky.");
                if(j==1)return L("升高至少 20 格，水平离起点不超 15 格，放飞。","Rise 20+ within 15 tiles sideways, then launch.");
                return Age<120?L("先让飞机滑翔两秒，再靠近它。","Give the plane two seconds to glide."):
                    L("在 6.6 秒前靠近纸飞机，腾空接住它！","Catch the plane before 6.6 s, in the air!");
            case 10:
                if(j==0)return L("水面点头。找一汪深 7 格、左右各宽 4 格的水。","Mark the surface. Try 7 deep with 4 on each side.");
                if(j==1)return L("正下方潜入 5 至 26 格，点出星鳐的尾巴。","Dive 5–26 tiles straight down. Mark the tail.");
                if(j==2)return L("两侧任选，横移 3 至 10 格，在头尾之间点翼。","Go 3–10 tiles either way between head and tail.");
                if(j==3)return C.X>A.X?L("到井口左下方 3 至 10 格，点另一只翼。","Add the left wing, 3–10 tiles from the spine."):
                    L("到井口右下方 3 至 10 格，点另一只翼。","Add the right wing, 3–10 from the spine.");
                return L("回到第一颗星，放出你点的星鳐。","Return to the first star. Let your ray swim.");
            case 11:
                if(j==0)return L("靠近一堆点燃的篝火，借一盏火。","Borrow a spark from a burning campfire.");
                if(j==1)return L("到城镇居民或同行玩家身边送灯。","Give it to a townsperson or fellow player.");
                return j==2?L("请把另一盏灯送给不同的人。","Give another flame to a different person."):
                    L("回到最初的篝火，熄灭引火捻。","Return the wick to the first campfire.");
            case 12:
                if(j==0)return L("选择起点。第一程由你自己计时。","Set the starting mark. You'll set your own pace.");
                if(j==1)return L("记终点：距起点至少 18 格，用时 1.2 至 60 秒。","Mark the finish 18+ tiles away in 1.2–60 s.");
                if(j==2)return L("回起点，准备好后按键重跑。","Return to the start. Ring to race your time.");
                return L("靠近终点时签收，与第一程相差不超一秒。","Sign at the finish within 1 s of the first time.");
            case 13:
                if(j==0)return L("选一处能起跳的空地，听五个音。","Find space to jump. Listen to five notes.");
                if(j==1)return L("先记谱：左、右看朝向，跳是腾空。","Listen: face left or right; jump for the high note.");
                return L("每个音各按一次。转身或腾空决定音高。","Play one at a time. Turn or jump to set the note.");
            case 14:
                if(j==0)return L("在空中定下花心，上下左右各留 4 格以上。","Set a heart in the air. Leave room all around.");
                if(j==1)return L("保持 3 至 15 格距离，顺时针绕花心飞一圈。","Circle clockwise, staying 3 to 15 tiles away.");
                return j==2?L("反过来。保持 3 至 15 格，逆时针再绕一圈。","Reverse. Stay 3–15 tiles away. Fly anticlockwise."):
                    L("回到花心，打上最后一个结。","Return to the heart and tie the knot.");
            case 15:
                if(j==0)return L("走近花草、药草或树木，招来萤火。","Call a glow-worm from a plant, herb or tree.");
                if(j==1)return L("走近一支亮着的火把，借一点光。","Mark a lit torch to borrow its light.");
                if(j==2)return L("横隔 5 至 14 格，站在背景墙前挂叶房。","Hang the nest at a wall, 5–14 tiles sideways.");
                if(j==3)return L("站在火把和叶房之间，挡住光半秒。","Stand in the light path for half a second.");
                return LightReturned(v)?L("光路通了。让萤火住进去吧。","The path is clear. Settle your firefly."):
                    L("跳起或走到光路外，再给叶房点灯。","Step clear or jump, then light the nest.");
            case 16:
                if(j==0)return L("在开阔处架站。金圈是测得的星距。","Take a reading in the open. Gold shows the range.");
                if(j==1)return L("离第一站 7 至 30 格，再测一次星距。","Move 7–30 tiles away and take a second reading.");
                return L("在两圈交点附近寻星。找偏会补第三圈。","Try the crossings. A miss adds a third circle.");
            case 17:
                if(j==0)return L("走近亮火把，把这里定作海平面。","Mark the waterline beside a lit torch.");
                if(j==1)return L("在火把上方至少 8 格，左右不超 4 格，架灯。","Set a lamp 8+ tiles up, within 4 tiles across.");
                if(!AtLamp(p))return L("靠近高处的灯头，回到光束上方。","Move back to the lamp above the beam.");
                return L("高处横移控制灯束，照准船时鸣笛。","Move sideways up high. Signal in the beam.");
            case 18:
                if(j==0)return L("左右各留 8 格，选定日月仪中心。","Set the dial. Allow 8 tiles on each side.");
                return L("左日右月。近档本盘 +2 另盘 +1，远档反转。","Left sun, right moon. Near +2/+1; far reverses.");
            default:
                if(j==0)return L("在工作台写信，挑两处不同的风景盖印。","Start at a work bench. Find two landscapes.");
                if(j==3)return L("回到原来的工作台，给这封信落款。","Return to the original bench to sign.");
                return L("找水、树、上或下 24 格。每站相隔至少 10 格。","Water, tree, 24 up or down. Leave 10 tiles.");
        }
    }
}
