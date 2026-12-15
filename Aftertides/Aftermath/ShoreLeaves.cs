using System;
using Terraria;
using static Aftertides.Atlas;
namespace Aftertides;

public sealed partial class ShoreBook
{
    // A title, a single readable invitation, an actionable field note, and
    // the line that changes after the player has brought the page home.
    sealed record Leaf(string Name,string Title,string Invitation,string Lead,
        string Note,string Detail,string Coda,string End);
    static readonly Leaf[] Chapters={
        new("螯尖上的再见","A Farewell in Claws",
            "把小蟹放回水里，听它道两次别。","Return the crab. Answer its two goodbyes.",
            "靠近清水放流。退至岸上，横向离它 4 至 23 格。\n面向水里的小蟹。每次它举螯亮金时，回一声。",
            "Release it by fresh water. Face it from dry land,\n4 to 23 tiles away. Answer twice on a gold wave.",
            "你一转身，背后又响了一小声。","One more chime, just as you turn away."),
        new("灯下过船","A Bridge for Boats",
            "用三支火把，给归船搭一道光拱。","Build an arch with three lit torches.",
            "依次走近三支亮着的火把，朝同一方向记灯。\n横向每段至少 4 格，中灯比两端至少高 2 格。",
            "Visit three lit torches in a row going east or west.\nAllow 4 tiles per span. Raise the middle by 2+.",
            "船底没有碰到任何一颗星。","Not one star grazed the hull."),
        new("一线东风","Pay Out the Line",
            "助跑起跳，在半空里放一次风筝。","Run, jump and set a kite free.",
            "在地面放线，横跑 7 格后起跳。\n升高 2.5 格以上松线，落地再收绳。",
            "Set the line on land. Run 7 tiles, jump 2½ tiles,\nlet go in the air, then reel in on landing.",
            "风筝剪了条尾巴，缝在你的鞋带上。","A sliver of kite tail is tied to your shoe."),
        new("釉里的月缺","The Missing Crescent",
            "在工作台拉坯，亲手烧一片月亮。","Shape a crescent. Fire it in a real furnace.",
            "在工作台取坯，到熔炉入窑。看火候表，\n上升与回落时各在金带内落一次釉。错过等下轮。",
            "Take a blank from a work bench to a furnace.\nSign the gold bands on the rise and on the fall.",
            "这一次，月牙没裂。","This time the crescent holds."),
        new("一碗海火","A Bowl of Sea Fire",
            "把炉火带到清水边，趁温度正好淬火。","Walk a live ember to water. Quench it warm.",
            "在熔炉取火。每走一格散 4 度热，站住保温。\n在清水边、热度 35 至 65 时淬火。太冷就回炉。",
            "Take an ember from a furnace. Each tile costs 4°.\nQuench by water at 35–65°. Reheat if cold.",
            "水沸过一回。碗底开了朵小花。","The bowl sings once. A small flower opens."),
        new("鹿角还小","A Fawn in Snow",
            "滚三个大小不同的雪球，给雪鹿塑像。","Roll three snowballs into a little fawn.",
            "在雪块或冰块边选址。沿地面来回滚雪球，\n依次滚满 10、7、4 格，各回原位堆好。",
            "Start on land beside snow or ice. Roll 10, 7, then\n4 tiles along the ground. Stack each at the start.",
            "过了一夜，雪地多了四个小坑。","Four small dents in the snow by morning."),
        new("本车往返","The Return Ticket",
            "坐矿车出站鸣铃，再慢慢刹回原点。","Ring the cart bell and brake at the old stop.",
            "坐上矿车记站，横向开出至少 28 格，途中鸣铃。\n别下车，掉头回站，刹到表边亮起金星再签票。",
            "Mark a station in a minecart. Ride out 28 tiles,\nring at speed, then roll back slowly. Stay aboard.",
            "那趟迟了三年的车，准点回来了。","Three years late, it returns on time."),
        new("两棵树之间","Room for Roots",
            "从两棵树借枝，给中间的土壤授粉。","Borrow from two trees. Pollinate the soil.",
            "走近两株相距 8 至 32 格的树或树苗，各取一枝。\n树高差不超 12 格。到中间的草、泥土或沙上授粉。",
            "Visit two trunks or saplings 8–32 tiles apart,\nwithin 12 in height. Find soil halfway between.",
            "新叶的一半像爸爸，一半像妈妈。","Each half of the leaf favours a different parent."),
        new("把日蚀洗出来","Two Half Shadows",
            "借屋檐遮住半边光，洗出两张底片。","Use a real roof edge to take two half prints.",
            "在两束斜光都通畅的地方开镜，不限昼夜。\n在屋檐两端，各拍一张只遮左光或只遮右光的照片。",
            "Open the lens with both rays clear, day or night.\nBlock just one with a roof edge. Print both sides.",
            "两张叠在一起，天才黑了。","Only the two prints together make night."),
        new("高空邮差","A Paper Pilot",
            "升到空中放飞纸飞机，追上它再接住。","Release a paper plane. Catch it in the air.",
            "落地定址，升高至少 20 格，横向不离 15 格。\n放飞机后第 2 至 6.6 秒，在空中接住它。",
            "Set a landing. Rise 20+ tiles within 15 sideways.\nLaunch, then meet the plane in midair at 2–6.6 s.",
            "信里没有字，只有折了又折的天空。","No words. Just sky, folded and folded."),
        new("井口的星","A Star in the Well",
            "潜到水里点星，亲手画一只星鳐。","Dive to draw a star ray, one point at a time.",
            "水面点头，正下方 5 至 26 格点尾。两翼各离中线\n3 至 10 格，落在头尾之间。回水面，放它游。",
            "Mark the surface, then a tail 5–26 tiles below.\nAdd wings 3–10 out on either side. Seal above.",
            "井里睁开了另一只眼。原来是它。","A second eye opens in the well. There you are."),
        new("都分到一盏","A Flame for Each",
            "从篝火借火，送给两位不同的人。","Share a campfire with two different people.",
            "在点燃的篝火借火，走近两位不同的城镇居民。\n同行玩家也能接火。最后回同一堆篝火。",
            "Borrow from a lit campfire. Share with two\ndifferent townsfolk or players. Return to the fire.",
            "营地的火并没有因分走两盏而暗下去。","Two lights given away. The fire is no dimmer."),
        new("等一等昨天","Wait for Yesterday",
            "给自己计时，第二程与昨天同时抵达。","Run twice. Match your own finish time.",
            "定起点，跑出至少 18 格，1.2 至 60 秒内记终点。\n回起点重跑，前后相差一秒内抵达并签收。",
            "Set a start. Run 18+ tiles in 1.2–60 s and mark.\nRun again, signing within 1 s of your first time.",
            "你终于和昨日的自己并了肩。","For once, you arrive beside yesterday."),
        new("给鲸的五个音","Five Notes for a Whale",
            "听一小段旋律，用转身和跳跃答歌。","Answer a melody with turns and jumps.",
            "起奏后记住五个音。朝左、朝右、腾空各是一音。\n依样奏回。弹错可重听，不限节拍，也能看图演奏。",
            "Memorise five notes. Face left, face right or rise\ninto the air to play. A wrong note replays the call.",
            "鲸群接过去，从第六个音开始唱。","The whales pick it up at the sixth note."),
        new("蔷薇花结","A Rose in Two Turns",
            "顺时针绕一圈，再逆时针系上花结。","Trace a rose clockwise, then reverse.",
            "空中定花心，在距中心 3 至 15 格的环内飞行。\n先顺时针，再逆时针各一圈，回花心打结。",
            "Place the heart in open air. Fly in a 3–15 tile\nring clockwise, then back. Tie it at the centre.",
            "女爵走后，花园还在转。","The ball is over. The garden keeps turning."),
        new("萤火寄宿","Room for a Glow-worm",
            "借你的影子，让一间叶子小屋打开。","Open a leaf lodge with your own shadow.",
            "草木边招萤，选亮火把，横隔 5 至 14 格在背景墙\n前挂叶房。用身体挡光半秒，再让开，点灯。",
            "Call at a plant. Mark a torch and a wall 5–14\ntiles aside. Shade the leaves, then step clear.",
            "它熄了灯，又偷偷亮了一下。","One last blink after lights out."),
        new("星落三角洲","Three Bearings",
            "测两次距离，在交点寻找一颗暗星。","Take two ranges. Seek the star where they cross.",
            "开阔地架第一站，移出 7 至 30 格架第二站。\n两圆交点之一藏星。找偏了会多出第三个测距圈。",
            "In the open, take two readings 7–30 tiles apart.\nTry either crossing. A miss adds a third circle.",
            "图上没有北，站着你的地方倒是亮了。","No north on the chart. Just a light where you stood."),
        new("守灯人值班","The Keeper's Watch",
            "架一盏探照灯，用脚步照亮三艘船。","Steer a beacon with your feet. Guide three boats.",
            "在亮火把处定水位，升高 8 格以上架灯。\n在高处左右移动摆动灯束。照准船时鸣笛，连引三艘。",
            "Mark the sea at a torch. Rise 8 tiles to set a lamp.\nWalk sideways to aim. Signal three boats in the beam.",
            "船都过去了，最后一道光才回家。","The light goes home after the last boat."),
        new("七刻相逢","Seven Notches",
            "转动互相牵引的七齿轮，让日月重合。","Bring two coupled dials to noon together.",
            "中心左右各留 8 格。左管日，右管月：近档走两刻，\n另一盘跟一刻；远档反转。让两盘都指向顶端。",
            "Allow 8 tiles either side. Left: sun; right: moon.\nNear adds 2 here, 1 there. Far reverses. Both to top.",
            "它们头一次知道对方的颜色。","At last, each knows the other's colour."),
        new("写给这片海","Six Ways Home",
            "从工作台寄信，选两处风景，回家落款。","Pick two landscapes. Bring a letter home.",
            "在工作台起笔，水、树、升高或下降 24 格，四选二。\n每站相隔至少 10 格，实地码头也算。回原台落款。",
            "Start at a bench. Pick two: water, tree, 24 up or\n24 down. Ports count. Leave 10 tiles. Return to sign.",
            "你写上了最后一个字，海念了出来。","You write the last word. The sea reads it aloud.")
    };

    public static string Title(int i)=>(uint)i<20?L(Chapters[i].Name,Chapters[i].Title):"";
    internal static string MissingPair(int stamp=0){
        int n=NextLetter(-1,false,stamp);
        return n<0?"":ShoreWalk.Pair(ShoreWalk.LetterCode(n));
    }
    public static string Pitch(int i){
        if((uint)i>=20)return "";
        if(i==5&&Done(i)&&sites[i].Root!=0&&!Active(i))
            return L("面对小鹿轻按几下「下」，等它回礼。","Face the fawn. Tap Down. Wait for a bow.");
        if(i==6&&Done(i)&&sites[i].Root!=0&&!Active(i))
            return L("回原站停好矿车，等票起，再发车。","Park at the old stop. Leave when the ticket lifts.");
        if(i==12&&Done(i)&&sites[i].Splits.Recorded&&!Active(i))
            return L("原旗旁停一停，追上两趟旧时光。","Pause by the first flag. Race both past times.");
        if(i==13&&Done(i)&&sites[i].Root!=0&&!Active(i))
            return L("音符下停步，来回走、跳着换音。","Pause by a note. Walk or jump to play the rest.");
        if(i==19&&Done(19)){
            string pair=MissingPair();
            if(pair==""&&sites[19].Root!=0)return L("原台签下站定，跳摘两景重读回信。","Wait, then jump at two tags by the old bench.");
            return pair==""?L("已收齐六封回信。佩挂后可换信。","All six replies. Pin the page to switch letters."):
                L($"回信 {Letters}/6 · 下封试试：{pair}",$"{Letters}/6 replies. Try {pair} next.");
        }
        return L(Chapters[i].Invitation,Chapters[i].Lead);
    }
    public static string Label(int i)=>Active(i)?Shift?L("重来","RESTART"):L("收起","STOP"):
        !Done(i)?L("出发","BEGIN"):Shift?L("重游","REPLAY"):Pinned(i)?L("卸下","UNPIN"):L("佩挂","PIN");
    internal static string PauseText=>L("拾遗要等战斗和其他行程结束。请恢复正重力并关闭 PvP。",
        "Fieldwork waits for bosses and trips to end. Use normal gravity and turn PvP off.");
    internal static string Favour(int i)=>Landfall.Region(i) switch {
        0=>L("探矿","Ore"),1=>L("寻人","People"),2=>L("探水","Pools"),_=>L("寻药","Herbs")
    };
    internal static int Radius(int i)
    {
        int reach=14;
        for(int n=0;n<20;n++)if(Landfall.Region(i)==Landfall.Region(n)){
            if(Done(n))reach++;
            if(Voyage.Cleared(n)&&Landfall.Has(n))reach+=2;
        }
        return reach;
    }
    internal static string Equipped(int i)=>i==19&&Letters>0?
        L($"已佩挂「{Title(i)}」。[{Aftertides.Bound}] 轮换两种探测，Shift + [{Aftertides.Bound}] 换信。",
          $"Pinned {Title(i)}. [{Aftertides.Bound}] alternates readings. Shift + [{Aftertides.Bound}] changes letters."):L($"已佩挂「{Title(i)}」  ·  闲时按 [{Aftertides.Bound}] {Favour(i)}，半径 {Radius(i)} 格。",
        $"Pinned: {Title(i)}  ·  [{Aftertides.Bound}] {Favour(i)} within {Radius(i)} tiles outside battles and tasks.");
    internal static string Coda(int i,int marks)=>i!=19?L(Chapters[i].Coda,Chapters[i].End):ShoreWalk.Ending(marks) switch {
        0=>L("根须把回信送到河心。","Roots carry the answer into the river."),
        1=>L("天和海约好，交换一次颜色。","Sky and sea trade colours."),
        2=>L("地下的河，终于听见了浪。","An underground river hears the waves."),
        3=>L("树梢上，云多停了一小会儿。","A cloud lingers in the branches."),
        4=>L("你寄出一枚种子，回信是一座森林。","You send a seed. A forest replies."),
        5=>L("井口刚好装得下一整片天。","A well is just wide enough for the sky."),
        _=>L(Chapters[19].Coda,Chapters[19].End)
    };
    internal static string Reward(int i)=>L($"工作台：{Soundings.SpoolName(i/5)} ×2 换 {Lang.GetItemNameValue(Heritage.Seal(i))} ×1",
        $"Bench: 2 {Soundings.SpoolName(i/5)} = 1 {Lang.GetItemNameValue(Heritage.Seal(i))}");
    public static string Hint(int i)
    {
        if((uint)i>=20)return "";
        var leaf=Chapters[i];string key=Aftertides.Bound;
        string head=L($"海边拾遗 · {leaf.Name}    [{key}] 互动",$"Field notes: {leaf.Title}    [{key}] Interact");
        string note=L(leaf.Note,leaf.Detail);
        string perk=L($"佩挂后，闲时按 [{key}] {Favour(i)}。{Landfall.Area(i)}的拾遗每页 +1 格，实地印每枚 +2 格。",
            $"Pin for [{key}] {Favour(i)}. Same region: +1 tile per leaf, +2 per port seal.");
        string how=Active(i)?L("Shift + 点击重来；直接点击收起。","Shift-click to restart. Click to put away."):
            Done(i)?L("可佩挂一页。Shift + 点击重游。","Pin one leaf. Shift-click to replay."):
            Current>=0?L("出发会替换当前拾遗。","Starting replaces your current walk."):
            L("可选，完成后全世界解锁。","Optional. Unlocks for the whole world.");
        if(i==19){
            how+="  "+L($"回信 {Letters}/6",$"Letters {Letters}/6");
            perk=L($"佩挂后按 [{key}] 交替探两处风景。Shift + [{key}] 切换已收回信。",
                   $"Pin: [{key}] alternates both readings. Shift + [{key}] switches letters.");
        }
        if(Done(i)&&sites[i].Root!=0&&Local is { } visitor){
            var route=ShoreWalk.Range(sites[i].A,visitor.Player.Center);
            if(i==5)how+="\n"+L($"鹿窝：{route}。隔三至七格，在实地面朝它。\n长短按「下」最多三次，松手等它回礼。",
                $"Fawn: {route}. Face it 3–7 tiles away on solid ground.\nTap or hold Down up to three times, then wait.");
            else if(i==6)how+="\n"+L($"站口：{route}。在原轨停稳，等车票升起。\n向左或向右发车。雪地留过景，乘客就换了。",
                $"Stop: {route}. Park until the ticket lifts.\nDepart either way. Sign the fawn page for a guest.");
            else if(i==12&&sites[i].Splits.Recorded){
                var w=sites[i].Splits;
                string split=$"{w.Outbound/60f:0.00}s / {w.Repeat/60f:0.00}s";
                how+="\n"+L($"起旗：{route}。停步再跑，试着同时抵达。\n金表／青星 {split}，比两趟均时。", 
                    $"Flag: {route}. Pause, then race the mean.\nGold / teal: {split}.");
            }else if(i==12)how+="\n"+L($"起旗：{route}。旧页无分段，重游补记。",$"Flag: {route}. Replay to time both laps.");
            else if(i==13)how+="\n"+L($"琴台：{route}。音符下站定，沿谱走、反走或跳音。",
                $"Keys: {route}. Pause under a note.\nWalk either way or jump to skip a note.");
            else if(i==19&&Letters>0)how+="\n"+L($"信台：{route}。两侧各留十格。\n在两枚亮签下分别站稳、起跳，重读回信。", 
                $"Bench: {route}. Clear 10 tiles each side.\nPause and jump under two lit tags to reread.");
            else how+="\n"+L($"回访：{route}。重游可移址，实物撤走后暂隐。",
                $"Revisit: {route}. Replay to move it. Keep the props.");
        }else if(Done(i)&&sites[i].Root==0){
            how+="\n"+L("这页尚未留景，重游即可。","No scene recorded yet. Replay to leave one.");
        }else how+="\n"+L("原址留景，重游可移址。实物撤走后暂隐。","A scene stays at the site. Replay to move it. Missing props hide it.");
        return head+"\n"+note+"\n"+Reward(i)+"\n"+perk+"\n"+how;
    }
}
