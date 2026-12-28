using Terraria;
using System;
using Microsoft.Xna.Framework;
using static Aftertides.Atlas;

namespace Aftertides;

// Addresses are in tile coordinates. A station is a safe landing, a local
// story and a set of physical locations, not a quest at a menu button.
internal enum Inquiry { Keeper, Letter, Chimes, Rescue, Siege, Dawn }

internal sealed record Mooring(int X, int Y, Inquiry Kind, string Zh, string En, string Memory, string English) {
    public Vector2 Floor => new(X * 16 + 8, Y * 16);
    public Vector2 At => Floor - new Vector2(0,24);
    public string Name => L(Zh,En);
    public string Line => L(Memory,English);
    public int Region => Y<480 ? 2 : Y>920 ? 1 : 0;
    public int Side => (X/10%2==0) ? 1 : -1;
    // Each landing has a high perch, a sheltered landing and a lower vault.
    public Point Offset(int part) => part switch {
        0 => new Point(35*Side,0),
        1 => new Point(-(24+Leading*4)*Side,-(9+X/10%6*3)),
        _ => new Point(-(44+X/10%4*5)*Side,8+Y%6*3)
    };
    public Vector2 Find(int part) => At+Offset(part).ToVector2()*16;
    public int Leading => (X/10+Y)%3;
    // The original islands stay where they were generated. Any one of a
    // station's landmarks can light its gate, including on an existing save.
    public bool Landmark(int part) => Kind switch {
        Inquiry.Letter => part==Leading,
        Inquiry.Chimes => (uint)part<3,
        Inquiry.Rescue => part==Leading || part==(Leading+(X/10%3==0?2:1))%3,
        _ => false
    };
}

public sealed partial class Othersea
{
    internal static readonly Mooring[] Ports={
        new(2100,694,Inquiry.Keeper,"最后一班渡船","Last Ferry",
            "守灯人递来一张船票。背面写着你家的地址，日期早于这座城沉没的那一天。",
            "The keeper hands you a ticket addressed to your house. It predates the flood."),
        new(1870,730,Inquiry.Letter,"无人签收的邮局","Dead Letter Office",
            "拆开那封寄给过去的信。信纸背面，有个孩子用你的笔迹画了一头鲸。",
            "On the back of your letter to the past, a child drew a whale in your hand."),
        new(2410,650,Inquiry.Chimes,"盐钟浅滩","Saltbell Shoal",
            "潮汐钟没有停摆。每响一次，另一边的海岸就退回一天。",
            "The clock never stopped. Each toll turns the other shore back one day."),
        new(1300,608,Inquiry.Rescue,"苇灯小剧院","Reedlight Theatre",
            "演员谢幕三次，第三次才望见你。她向空荡荡的前排介绍了最后一位观众。",
            "At the third bow she sees you and introduces the last guest to an empty house."),
        new(3090,760,Inquiry.Siege,"风暴船坞","Squall Shipyard",
            "船坞里没有逃生船，只有把整座城推入梦乡的巨锚。",
            "There were no lifeboats here. The anchor held a whole town inside a dream."),
        new(460,784,Inquiry.Chimes,"月蚀堤","Moonbreak",
            "守堤人测了三遍，海面与天顶的距离正好是一盏灯的高度。",
            "Three measurements agree. The gap between sea and sky is one lantern high."),
        new(3740,569,Inquiry.Letter,"无字航标","Blank Beacon",
            "一张空白海图在灯下显字。请把北方留给还没回家的人。",
            "A chart reveals a note in lamplight. Leave north to those still finding home."),

        new(2140,1070,Inquiry.Rescue,"沉镜回廊","Drowned Mirrors",
            "镜子里的人比你慢了一步。你转身离开时，他终于迈出了第二步。",
            "Your reflection was a step behind. Only as you left did it take another step."),
        new(1510,1258,Inquiry.Chimes,"白鲸肋谷","The Ivory Ribs",
            "鲸腹里挤满了陆地的声音。推门，磨麦，孩子在石板路上跑。",
            "The whale kept the sounds of land. Hinges, a mill, bare feet on paving stone."),
        new(2750,1170,Inquiry.Letter,"万井档案馆","Well Archive",
            "井底存着一千轮不同的月亮。碎裂的那一轮，编号是今天。",
            "A thousand moons lie filed at the bottom of the wells. The broken one is dated today."),
        new(810,1482,Inquiry.Siege,"无声管风琴","Silent Organ",
            "最后一个音符回到管中。深海里的灯一盏接一盏地亮起来。",
            "The last note returns to its pipe. One by one, the deep lights come on."),
        new(3480,1390,Inquiry.Rescue,"绯红舞厅","Crimson Ballroom",
            "长裙上还沾着盐。她说这一支曲子很短，你却已经听了整整一生。",
            "Salt clings to her dress. A short dance, she says. It lasted your whole life."),

        new(1980,368,Inquiry.Letter,"倒悬邮路","Inverted Post",
            "回信终于换了笔迹。有人从天空那端写道，我已经看得见陆地了。",
            "At last a letter in a different hand. I can see land now, it says."),
        new(1340,246,Inquiry.Rescue,"云背花园","Cloud Orchard",
            "孩子把一粒种子按进鲸背。第一年只有叶子，第二年长出了窗户。",
            "The child planted a seed on the whale. The first year brought leaves. The next, windows."),
        new(2860,264,Inquiry.Chimes,"无北星台","Northless Observatory",
            "星盘停下时，每根指针都指向你亲手建起的那间小屋。",
            "Every needle on the still astrolabe points to the house you built."),
        new(610,322,Inquiry.Siege,"白骨灯群","Bone Lights",
            "灯塔逐座熄灭。远海有另一排灯火升起，正是失踪的归航船队。",
            "The towers go dark. Far out, the lost fleet answers light for light."),
        new(3600,179,Inquiry.Siege,"日月交泊处","Eclipse Anchorage",
            "太阳借给月亮一把火。这一次，轮到海替你记住回家的路。",
            "The sun lends the moon a flame. Now the sea will remember the way home for you."),
        new(2080,1580,Inquiry.Dawn,"归海神殿","Sanctuary of Tides",
            "岸上传来碗筷的声音。你把提灯放在门口，留给下一个走夜路的人。",
            "Dishes clink on shore. You leave your light by the door for the next traveller.")
    };

    internal static string RegionName(int r) => r switch {
        1=>L("沉镜深渊","Mirror Deep"),2=>L("倒悬天海","Inverted Sea"),_=>L("碎月港湾","Moonfall Harbour")
    };
    internal static Color Hue(int r) => r switch {
        1=>new(88,239,198),2=>new(211,173,255),_=>new(108,214,255)
    };
    internal static readonly Color Gold=new(255,210,121);
    internal const int End=17;
    internal const int Width=4200, Height=1800;
    internal static int Nearest(Vector2 point,float distance,bool skipLit=false) {
        if(Reflection.Here)return -1;
        float best=distance*distance;
        int id=-1;
        for(int i=0;i<Ports.Length;i++){
            if(skipLit && IsLit(i))continue;
            float d=Vector2.DistanceSquared(point,Ports[i].At);
            if(d<best){id=i;best=d;}
        }
        return id;
    }
    internal static string DirectionText(Vector2 delta) {
        if(delta.LengthSquared()<64*64)return L("附近","Nearby");
        int k=((int)MathF.Round(delta.ToRotation()/MathHelper.PiOver4)+8)%8;
        return L(bearings[k],bearings[k+8])+"  "+(int)(delta.Length()/16)+L(" 格"," tiles");
    }
    static readonly string[] bearings={"东","东南","南","西南","西","西北","北","东北","E","SE","S","SW","W","NW","N","NE"};
}
