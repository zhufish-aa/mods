using System;
using Terraria;

namespace Aftertides;

// Alternate courses are a pure function of *existing world* facts. They consume
// nothing and share the same guard on both sides of a call packet. The default
// route remains playable in old worlds without a single sky island.
internal static partial class Atlas
{
    static bool Signed(int i)=>Voyage.Cleared(i)&&Crossing.Stars(i)>0;
    static bool Silver(int i)=>Voyage.Cleared(i)&&Crossing.Stars(i)>=2;
    static int HarbourPairs()
    {
        int n=0;
        for(int i=0;i<4;i++)if(IsletPost.Has(i*2)&&IsletPost.Has(i*2+1))n++;
        return n;
    }
    static int GoldBound()
    {
        int n=0;
        for(int i=0;i<18;i++)if(Voyage.Cleared(i)&&Crossing.Stars(i)==3)n++;
        return n;
    }
    internal static bool Alternate(int index)
    {
        if(index is not (8 or 13 or 18))return false;
        int first=index-3;
        if(!Voyage.Cleared(first)||!Voyage.Cleared(first+1)&&!Voyage.Cleared(first+2))return false;
        return index switch
        {
            8=>Signed(5)&&(Silver(6)||Silver(7)),           // one full fair run, then a clean run
            13=>HarbourPairs()>=2,                        // two day/night conversations
            18=>GoldBound()>=3 && Crossing.Stars(15)>0,  // mastery from prior volumes, and a live witness
            _=>false
        };
    }
    internal static string SoundingName(int i)=>i switch
    {
        8=>L("银帆水道","Silver passage"),
        13=>L("两封家书","A pair of replies"),
        18=>L("星图暗线","The hidden meridian"),
        _=>""
    };
    internal static string Course(int index)
    {
        switch(index)
        {
            case 8:
                return L($"还可走银帆水道：完成 06 远征（{(Signed(5)?"已成":"未成")}），在 07 或 08 取得银帆。\n已击败其中一位即可。仍需击败世纪之花。\n银帆：顺风时提前四分之一时间归航，失误不超过一次。",
                    $"Silver passage: finish voyage 06 ({(Signed(5)?"done":"open")}) and earn silver on 07 or 08.\nBeat only that middle tide, plus Plantera.\nSilver: save a quarter of the clock with at most one miss.");
            case 13:
                return L($"还可走信道：完成 11，击败 12 或 13，集齐任意两座邮驿的朝笺和夜笺（{HarbourPairs()}/2 对）。\n高空没有邮驿？在工作台做一座。",
                    $"A pair of replies: beat 11 and either 12 or 13. Finish both letters\nat any two sky posts ({HarbourPairs()}/2 pairs). Build missing posts at a work bench.");
            case 18:
                return L($"还可走暗线：完成 16 远征（{(Signed(15)?"已成":"未成")}），击败 17 或 18，并在任意三条不同航线上取得金帆（{GoldBound()}/3）。\n金帆：逆风归航，失误不超过两次。",
                    $"Hidden meridian: finish voyage 16 ({(Signed(15)?"done":"open")}), beat 17 or 18, and earn gold\non three different routes ({GoldBound()}/3). Gold: at most two misses on a gale.");
            default:return "";
        }
    }
    internal static bool TookCut(int index)=>Alternate(index)&&(!Voyage.Cleared(index-1)||!Voyage.Cleared(index-2));
}
