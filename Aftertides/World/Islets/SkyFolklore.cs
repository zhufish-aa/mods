using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Map;
using Terraria.ModLoader;
using Terraria.UI;
using static Aftertides.Atlas;

namespace Aftertides;

// Map coordinates stay in tiles. No remote tile reads: a newly joined client
// has the four validated addresses before it has their terrain sections.
public sealed class SkyPostLayer : ModMapLayer
{
    public override void Draw(ref MapOverlayDrawContext context, ref string text)
    {
        if (Main.dedServ || Main.gameMenu) return;
        for (int i = 0; i < 4; i++)
        {
            Point o = IsletPost.Origin(i);
            if (o == default) continue;
            var result = context.Draw(Ink.Art("Islets/Relay/Port" + i),
                o.ToVector2() + new Vector2(4.5f, 2.5f), Alignment.Center);
            if (result.IsMouseOver) text = SkyRelay.MapCaption(i);
        }
    }
}

public sealed partial class SkyRelay
{
    static string Caption => L("候鸟航路", "The Swallows' Passage");
    static string RingName(int k) => k switch
    {
        0 => L("红绳过峡", "Red Thread"),
        1 => L("苇灯照夜", "Eyes of Reed"),
        2 => L("鲸背换气", "Borrowed Breath"),
        _ => L("星下归航", "Last Crossing")
    };
    static string LetterFrom(int k) => k switch
    {
        0 => L("信燕拖着半截红绳，没飞出风峡。另一头缠住了一筐雏鸟。", "The swallow is caught in the pass. Her red thread is tied to a basket of chicks."),
        1 when Choice(0) == 1 => L("雏鸟怕黑。姑娘照着母亲的样子编了苇灯，两个小窟窿眨起了眼。", "The chicks fear the dark. In a lantern like Mother's, two little holes blink awake."),
        1 => L("红梭号捎回一截灯芯。船还在雾里，苇灯上的两只眼睛先醒了。", "The Shuttle brought a wick. Two eyes open before the ship emerges from the fog."),
        2 when Choice(1) == 3 => L("两条渡船之间，鲸背擦过灯影。摆渡人捞起一只小碗，冒出三个泡。", "A whale surfaces between the ferries. Three bubbles escape a bowl in the oarsman's hand."),
        2 => L("灯塔照见了搁浅的鲸群。一排倒扣的碗里，还存着它们来时的空气。", "The beacon reveals stranded whales. The bowls on their backs still hold a little air."),
        3 when Choice(2) == 5 => L("鲸群潜到船底，一颗颗星在水下亮起来。姑娘要沿着倒影去接爹。", "The pod dives under her hull. She will find her father by the stars under the water."),
        _ => L("孩子已经有了自己的船。今夜，她要用那半截红绳，为父亲画出回家的路。", "The girl now has a ship. Tonight she will thread the stars to guide her father home.")
    };

    static string Course(int route) => route switch
    {
        0 => L("送老燕穿峡", "See the elder through"),
        1 => L("放下育雏篮", "Cradle the chicks"),
        2 => L("让一盏灯守岸", "Light the headland"),
        3 => L("让两盏灯同行", "Join the two ferries"),
        4 => L("先托起幼鲸", "Lift the little whale"),
        5 => L("与鲸群分一口气", "Share the last breath"),
        6 => L("留一条星路", "Leave a star trail"),
        _ => L("让两道航迹相遇", "Meet in the middle")
    };

    static string Dwelling(int route) => route switch
    {
        0 => L("红梭号", "Red Shuttle"),
        1 => L("云巢", "The Cloud Nest"),
        2 => L("独眼灯塔", "One-Eye Light"),
        3 => L("双盏渡", "Twin Lanterns"),
        4 => L("背屋幼鲸", "The House Calf"),
        5 => L("鲸群驿诊所", "The Whale Ward"),
        6 => L("定星台", "Northstar Deck"),
        _ => L("双燕之家", "Swallow House")
    };

    static string Errand(int r) => r switch
    {
        0 => L("走位调帆，用船头接两段红绳。", "Steer the bow through both red knots."),
        1 => L("带着慢一拍的吊篮，捎上三窝雏鸟。", "Swing the trailing basket through three nests."),
        2 => L("折一束灯火，穿过两颗露珠。", "Bend one ray through both dewdrops."),
        3 => L("联动两面铜镜，对调两束灯火。", "Swap the beams with linked mirrors."),
        4 => L("从云里取气，量出四口给小鲸。", "Measure four breaths from the clouds."),
        5 => L("不丢一口气，将八口平分给两只鲸。", "Split eight breaths without spilling any."),
        6 => L("一根线，走完老燕留下的每条路。", "Sew every trail with a single thread."),
        _ => L("两只燕子各执一头，同时缝合星图。", "Stitch both halves in a mirror flight.")
    };

    static string Pennant(int r) => r switch
    {
        0 => L("掠风", "Slipstream"),
        1 => L("归巢", "Roost"),
        2 => L("迎光壁", "Frontlight"),
        3 => L("牵灯", "Lampline"),
        4 => L("破云", "Breach"),
        5 => L("鲸息", "Spout"),
        6 => L("横星", "Crossing"),
        7 => L("星结", "Star Knot"),
        _ => L("无引航", "No guide")
    };
    static string Practise(int r) => r switch
    {
        0 => L("朝逃生方向回潮。信燕贴着前方横飞，扫出一条窄路。", "Face your escape. A swallow clears a narrow lane straight ahead."),
        1 => L("离开原位七格再折返，巢边会荡开第二圈回声。", "Leave the nest by seven tiles and return for a second pulse."),
        2 => L("在面前九格立镜；留在镜后，拦住迎面飞来的音符。", "Stay behind the mirror nine tiles ahead. It blocks notes coming at its face."),
        3 => L("朝任意方向走十格，在起点与落灯处拉一道拦线。", "Travel ten tiles in any direction to string a barrier back to the first lamp."),
        4 => L("升过两格时头顶撑开气伞。停止上升，伞就合上。", "Climb two tiles. A canopy guards your head only while rising."),
        5 => L("下潜五格再刹住，从停下的位置向上喷出气柱。", "Dive five tiles, then brake to send up a column of air."),
        6 => L("依次踏过左右各七格的星点，横切整条星线。", "Step on both stars, seven tiles either side, to sweep the whole row."),
        _ => L("走两段各八格的折线，转弯别太浅。三角边缘会拦截音符。", "Travel eight tiles, turn sharply, then eight more to close a triangle of thread.")
    };

    // A retelling may unlock another way to play, not erase another sailor's home.
    static string Ending(int route) => route switch
    {
        0 => L("她把找回的红绳缝进帆角。此后，峡口总会有一条小船，抢在迷路的船前面。", "She stitched the thread to a sail. Since then a little boat has always been first into the pass."),
        1 => L("雏鸟都活了下来。入夜后，育雏篮下会探出一排小脑袋，等老燕点名。", "All the chicks made it. At dusk they peer over the basket for roll call."),
        2 => L("灯守在岸上。姑娘发现，少一面镜子也不要紧，老燕会把那束光衔回来。", "The lantern stayed ashore. When a mirror fogs, the old swallow brings back the light."),
        3 => L("每晚两条渡船靠近时，雾里就睁开一双眼。两位摆渡人终于看清了彼此。", "When the ferries meet, two eyes open in the mist. The ferrymen can finally see each other."),
        4 => L("幼鲸打了个嗝，把屋里的碗一只只吹正。姑娘给它背上的小屋添了一扇窗。", "The calf hiccupped every bowl upright. The girl cut a window into the little house on its back."),
        5 => L("鲸群在云下排成队，把空碗送到渡口。后来，这就是每年开春的第一桩生意。", "The whales lined up with empty bowls. Refills became the first business of spring."),
        6 => L("爹靠岸时，看见女儿在定星台上值夜。他解下帽子，第一次向她叫了声船长。", "Her father came ashore to find her on watch. He took off his hat. For the first time he called her Captain."),
        _ => L("船在半道相遇。两只燕子解开脚上的线，姑娘和父亲一人握着一头，谁也没松手。", "The ships met halfway. The birds untied the thread. Father and daughter each held one end, and neither let go.")
    };

    static string AidLine(int chapter, int aid) => chapter switch
    {
        1 => aid == 0 ? L("老燕替你扶稳第一面镜。", "The elder steadies mirror one.") :
            L("雏鸟衔住末镜的销子。", "Chicks secure the last mirror."),
        2 => aid == 0 ? L("灯塔先替大碗聚了五口气。", "The headland filled the large bowl.") :
            L("渡船送来三口气，装在小碗里。", "The ferries filled the small bowl."),
        3 => aid == 0 ? L("幼鲸托着燕子先走了上弦。", "The calf sewed the high path.") :
            L("鲸群潜下去缝好了下弦。", "The pod sewed the low path."),
        _ => L("横走到柜台左、中、右调帆。", "Move left, centre or right at the post.")
    };

    static string LockText(int k)
    {
        if (k > 0 && Choice(k - 1) < 0)
            return L("先走完上一段航路的任一分支。", "Complete either route in the previous chapter first.");
        return L("击败" + Atlas.Data[k * 5].Name + "后，候鸟将飞抵这里。",
            "The flock arrives after " + Atlas.Data[k * 5].Name + ".");
    }
    static string NextLine()
    {
        int n = Next();
        if (n == 4) return ReturnHint();
        return Ready(n) ? RingName(n) : L("等待" + Atlas.Data[n * 5].Name, "After " + Atlas.Data[n * 5].Name);
    }
    internal static string MapCaption(int i)
    {
        string marks = L("朝", "Day") + (IsletPost.Has(2 * i) ? " +" : " -") + "  " +
            L("夜", "Night") + (IsletPost.Has(2 * i + 1) ? " +" : " -");
        string text = IsletPost.NameOf(i) + "   " + marks + "\n" + Caption + " · " + NextLine();
        string change = HarbourNote(i);
        if (change.Length != 0) text += "\n" + change;
        for (int k = 0; k < 4; k++) if (Home(k) == i) text += "\n" + Dwelling(Choice(k));
        return text;
    }
    public static string Hint(Player player)
    {
        bool any = false;
        for (int i = 0; i < 4; i++) any |= IsletPost.Origin(i) != default;
        string where = any ? L("地图找驿旗，右键柜台底角", "Right-click a lower corner at a map flag") :
            L("工作台造邮驿，右键柜台底角", "Craft a post at a work bench; use either bottom corner");
        int selected = player?.GetModPlayer<SkyCrew>().Style ?? -1;
        string part = selected >= 0 ? " · " + Pennant(selected) : "";
        if (selected >= 0 && player.GetModPlayer<HomeGuide>().Paired && MayPair(player))
            part += L(" / 上升", " / Rise: ") + Pennant(selected ^ 1);
        else if (Next() == 4 && !Homeflight.Knotted) part = " · " + ReturnHint();
        return Caption + " " + Next() + "/4 · " + where + part;
    }
}
