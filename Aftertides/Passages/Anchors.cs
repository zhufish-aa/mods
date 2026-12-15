using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;

namespace Aftertides;

public sealed partial class Crossing
{
    internal static int Recipient=-1,Letter=-1;
    static int Sails=>Math.Clamp(1+Step/2,1,3);
    static float VaneFill=>System.Numerics.BitOperations.PopCount((uint)(Stock&Other))/(float)Sails;
    static void SetSails(){Stock=0;Marker=-1;Value=0;Other=(1<<Sails)-1;}
    internal static Vector2 VaneAt(int index)
    {
        int n=Sails;
        float lane=n==1?0:n==2?(index==0?-1.20f:1.20f):(index-1)*1.58f;
        return At(lane*Direction,86);
    }
    static int SuggestedVane(){
        int dark=(~Stock)&((1<<Sails)-1);
        // The two outer levers toggle the centre as well. Always point at an
        // unlit outside vane before suggesting the centre; never hint at a loop.
        return (dark&1)!=0?0:(dark&4)!=0?2:(dark&2)!=0?1:0;
    }
    static void TurnVane(Wake shot)
    {
        if(Stock==Other){
            if(++Value>=18)Next(null,24);
            return;
        }
        if(Value>0){--Value;return;}
        // Release the latch even if the next jump targets the same spindle.
        // No other wheel can be required to undo the previous press.
        if(Marker>=0) {
            if(AtPoint(VaneAt(Marker),shot.Radius+4)!=null)return;
            Marker=-1;
        }
        for(int j=0;j<Sails;j++){
            Vector2 h=VaneAt(j);
            foreach(var p in Main.ActivePlayers){
                if(!AtSea(p)||p.velocity.Y>-.1f||p.Center.Y<h.Y-5||Vector2.DistanceSquared(p.Center,h)>shot.Radius*shot.Radius)continue;
                int change=1<<j;
                if(Sails==3 && j!=1)change|=2;
                Stock^=change;Marker=j;CheckIn(p);
                Value=Stock==Other?0:11;
                return;
            }
        }
    }
    static void WaxChoice(Wake shot)
    {
        if(Elapsed<20)return;
        Player voter=null;int pair=-1;
        foreach(var p in Main.ActivePlayers){
            if(!AtSea(p)||p.velocity.Y<-.1f)continue;
            int side=Vector2.DistanceSquared(p.Center,shot.Spot)<=shot.Radius*shot.Radius?0:
                Vector2.DistanceSquared(p.Center,shot.Guide)<=shot.Radius*shot.Radius?1:-1;
            if(side==-1)continue;
            if(pair<0||side==Marker){voter=p;pair=side;}
        }
        if(voter==null){Marker=-1;Value=0;return;}
        if(Marker!=pair){Value=0;Marker=pair;}
        bool pressed=voter.velocity.Y>1.2f && voter.Center.Y < (pair==0?shot.Spot:shot.Guide).Y;
        if(!pressed&&InMotion(voter)){Value=0;return;}
        if(pressed||++Value>=shot.Ticks){
            Recipient=pair;
            Next(voter,38);
        }
    }
    static void PrintCoast(Wake shot)
    {
        // The registered state is sampled on the authority. Interrupted exposures
        // do not accumulate by repeatedly touching one side of the target.
        foreach(var p in Main.ActivePlayers){
            if(!AtSea(p)||Abs(p.Center.X-shot.Spot.X)>29 || Abs(p.Bottom.Y-shot.Spot.Y-21)>50)continue;
            CheckIn(p);
            if(++Value>=shot.Ticks)Next(p,35);
            return;
        }
        Value=0;
    }
    internal static string ReadLetter(int to)=>to==0?
        L("那时你问我能不能回来。你看。","You asked if we would return. Here we are."):
        L("若你来得晚，我给你留了灯。","If you arrive late, I left the light on.");
}
