using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace Aftertides;

// The visible, reachable candidates have already been checked during local AI.
// Keep no NPC or player references between worlds and do not rescan the room.
public abstract partial class EstuaryGuest
{
    static uint noticeAt;
    static int resident=-1,visitor=-1;
    static float rank;
    static int shown;
    static Point address;

    static partial void Whistle(EstuaryGuest guest,Player p,int stage,ref bool mounted)
    {
        mounted=true;
        float score=Math.Min(Vector2.DistanceSquared(guest.NPC.Center,p.Center),
                              Vector2.DistanceSquared(guest.Home,p.Center));
        if(guest.Open)score-=260*260;
        if(noticeAt==Main.GameUpdateCount&&resident>=0&&score>=rank)return;
        rank=score;noticeAt=Main.GameUpdateCount;
        visitor=p.whoAmI;resident=guest.NPC.whoAmI;address=guest.Site;shown=stage;
    }

    internal static EstuaryGuest ActiveCall(Player p,out int stage)
    {
        stage=shown;
        if(Main.dedServ||Main.gameMenu||p.whoAmI!=visitor||unchecked(Main.GameUpdateCount-noticeAt)>1||
           (uint)resident>=Main.maxNPCs||Main.npc[resident] is not {active:true,ModNPC:EstuaryGuest n}||
           n.Site!=address||n.State>=4||n.Prompt(p)!=stage||!EstuaryLife.SafeTime)return null;
        return n;
    }
    internal static void ClearCall()=>resident=visitor=-1;
}

public sealed partial class DeepReef
{
    static partial void NearbyAnimal(Player p,ref Cue cue)
    {
        var n=EstuaryGuest.ActiveCall(p,out int stage);
        if(n==null)return;
        var text=n.Help(stage);
        if(string.IsNullOrEmpty(text))return;
        cue=n.Band switch {
            0=>new("WindMark",text,Reed,100+stage),
            1=>new(stage==3?"BreathMark":"BellMark",text,Mint,115+stage),
            _=>new("SongMark",text,Pearl,130+stage)
        };
    }
}

public sealed partial class EstuaryLife
{
    static partial void ForgetWhistle()=>EstuaryGuest.ClearCall();
}
