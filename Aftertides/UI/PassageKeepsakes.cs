using Microsoft.Xna.Framework;
using Terraria;

namespace Aftertides;

public sealed partial class TideHud
{
    // Branches are stored in the world only after a successful field run.
    // Never read the live seed counters to describe a planted grove.
    static bool viewingGrove;
    static bool BackToNine()
    {
        bool take=viewingGrove&&selected==7;
        viewingGrove=false;
        if(take)GoToTide(8);
        return take;
    }
    static bool HasKeepsake(int i) => i is 7 or 19;
    // The task description on a chart can describe a lasting consequence.
    // Rehearsal panels must instead describe the action and what does NOT change.
    static string LocalCourse(int i, string instructions) => i switch {
        7 => S("跳摘四枚种荚，站稳选土：左暖，右清。就地只试栽，不改实地树林和第 09 战的回潮。",
            "Pluck four pods. Stand left for amber or right for glass. This trial changes neither the grove nor fight 09."),
        19 => S("拾三页信，踩印选收件人。借两次月影，清潮灵，合岸读信。就地试寄，不改港口留信。",
            "Find three pages. Choose a seal. Catch two shadows, clear the tide, align the shores and read. Trial mail is not saved."),
        _ => instructions
    };
    static string FiledLetter()
    {
        if(Crossing.Letter is not (0 or 1))return "";
        string line=Crossing.ReadLetter(Crossing.Letter);
        return S("「"+line+"」","\""+line+"\"");
    }
    static string Addressee(int value) => value switch {
        0 => S("出发前的自己", "Your old self"),
        1 => S("后来的人", "The next sailor"),
        _ => S("未署收件人", "Not addressed")
    };
    static string FieldNote(int i)
    {
        if(i==7)
        {
            int amber=Crossing.Grove;
            return amber<0 ? S("实地栽树 · 带入第 09 战","Plant here to aid fight 09") :
                S($"已栽 · 暖根 {amber}  清根 {4-amber}",$"Grove · {amber} amber / {4-amber} glass");
        }
        return Crossing.Letter<0 ? S("实地寄出，港口会记住","A letter stays at this port") :
            S("已寄给","Sent to ")+Addressee(Crossing.Letter);
    }
    static string FirstTide()
    {
        int amber=Crossing.Grove;
        if(amber<0)return S("去 08 实地栽树，选本战首次回潮的增益","Plant at port 08 to aid your first Countertide");
        int glass=4-amber;
        string gain=amber==0
            ? S("范围 +88 像素，返 1 音","Reach +88 px and 1 graze")
            : amber==4?S("回复 24 生命","Heal 24 HP")
            : S($"回复 {6*amber} 生命，范围 +{22*glass} 像素",$"Heal {6*amber} HP, reach +{22*glass} px");
        return S("本战首次回潮 · ","First Countertide · ")+gain;
    }
    static string GroveArrival()
    {
        int warm=Crossing.Grove;
        if(warm<0)return S("到实地栽树，为第 09 战蓄力","Plant at the port to aid fight 09");
        int range=228+22*(4-warm);
        return warm==0 ? S($"09 首潮 · 半径 {range} 像素，返一音",$"09 · First tide: {range} px, 1 graze")
            : S($"09 首潮 · 回 {6*warm} 生命，半径 {range} 像素",$"09 · First tide: +{6*warm} HP, {range} px");
    }
    static string FieldStory(int i)
    {
        string line=i==7
            ? S("第 09 战首次回潮：每株暖根回 6 生命；每株清根让清弹半径多 22 像素。\n基础半径 228 像素。四株全清再返 1 格擦弹。四次选土，可以混栽。",
                "Fight 09, first Countertide: +6 HP per amber root, +22 px reach per glass root.\nBase radius 228 px. Four glass roots also refund one graze. Mixed beds work too.")
            : S("左边写给出发前的自己，右边写给后来的人。只选一位。\n归途将两段海岸叠在一起。寄出的信会留在这座港口。",
                "Write to your old self on the left, or to the next sailor on the right. Choose one.\nAlign the shores on your return. The port keeps the letter.");
        if(i==19&&Crossing.Letter is 0 or 1)line=FiledLetter()+"\n"+line;
        return FieldNote(i)+"\n"+line+"\n"+S("只在实地归航后写入本世界，就地远征保留原样。",
            "Only a field victory changes this world. A local voyage leaves it as it was.");
    }
    static bool RootLink(bool click)
    {
        if(selected!=8||!Voyage.Cleared(7)||!Landfall.Site(7,out _))return false;
        bool hot=Over(411,540,459,29);
        Txt(FirstTide()+"   >",640,546,.72f,hot?White:Bone,.5f,451);
        if(hot)
        {
            Tooltip(FieldStory(7)+"\n"+S($"擦过五枚音符后按 [{Aftertides.Bound}]。光束与花种除外。点此查看 08 码头。",
                $"Graze 5, then press [{Aftertides.Bound}]. Beams and seeds stay. Click for port 08."));
            if(click){PassageFromNotes(7,true);viewingGrove=true;}
        }
        return true;
    }
}
