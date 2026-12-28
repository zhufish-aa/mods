using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Aftertides;
using T=Terraria.Main;
namespace HarbourCheck;

public sealed partial class Studio
{
    // A fixed POST-mitigation damage clock to test which moves a player
    // actually gets to see when their damage outpaces a complete pattern.
    // This is not a damage measurement of a specific build. Damage goes
    // through NPC.StrikeNPC, never the phase, position or clock fields.
    // Stop just before a lethal hit; do not trigger progression rewards.
    void Tempo()
    {
        foreach(int id in Actors) {
            if(id<11 || id>14)continue;
            foreach(int side in new[]{1,-1})
            foreach(int dps in new[]{6000,12000,18000})Pace(id,side,dps);
        }
    }
    void Pace(int id,int side,int dps)
    {
        var n=FightAt(id,side,0);
        AirKit(1,4400);
        var origin=(int)sailor.Bottom.Y;
        var history=new List<string>();
        int phase=0,turn=0,first=0,tick=0,seen=0,committed=0,divisions=0,volley=0,peak=0;
        int pending=0;
        var client=new NPC();
        int[] count=new int[9];
        int[] openers=new int[3];
        for(;tick<4400;tick++) {
            int run=0;bool fly=false;
            FreeFlight(side,tick,1,0,origin,ref run,ref fly);
            Keys(run,fly);
            if(sailor.statLife<247)sailor.statLife=sailor.statLifeMax2;
            AdvanceCast(true);Bounds();
            Check(n.active && !sailor.dead && float.IsFinite(n.Center.X+n.Center.Y),"tempo lost actors");
            if(n.ai[1]!=phase) {
                phase=(int)n.ai[1]; turn=first=0;
                history.Add("|");
                ++divisions;
                pending=State(n,"ResumeMove");
                if(ReadNum("EXPECT",0)>0)Check(pending==4+phase,"transition lost next move");
                SendNpc(n,client);
            }
            if(n.ai[0]<=0)NoThreat(n,"tempo transition");
            var move=State(n,"MoveIndex");
            var num=State(n,"Count");
            if(move!=0 && num!=turn) {
                Check(move is >=1 and <=4 || phase>0 && (move==4+phase || move==6+phase),"late move range");
                history.Add($"{move}.{tick}");
                seen|=1<<move;turn=num;
                if(first==0) {
                    if(pending!=0)Check(move==pending,"wrong motion after break");
                    Check(State(n,"Frame")==0 && State(n,"ResumeMove")==0,"skipped a windup");
                    SendNpc(n,client);
                    openers[phase]=first=move;
                }
            }
            if(move!=0 && State(n,"Frame")==58)committed|=1<<move;
            if(move!=0)count[move]++;
            int active=0;
            foreach(var p in T.ActiveProjectiles) {
                if(p.ModProjectile is not StormHazard h)continue;
                if(h.CanDamage()!=false)active++;
                if(p.ai[2]==0 && h is StormRound or TimeGrain)volley++;
            }
            peak=Math.Max(peak,active);
            if(n.dontTakeDamage || tick%6!=0)continue;
            if(n.life<=dps/10)break;
            Strike(n,dps/10);
        }
        int Bits(int value)=>System.Numerics.BitOperations.PopCount((uint)value);
        Log($"Tempo {id} side{side} dps{dps} life {n.lifeMax} duration {tick} unique {Bits(seen)} sustained {Bits(committed)} open {string.Join("",openers)} shots {volley} peak {peak} time {string.Join('/',count)} moves {string.Join(',',history)}");
        Check(divisions==2 && tick<4400 && tick>80,"tempo missed phase");
        if(ReadNum("EXPECT",0)>0) {
            Check(Bits(seen)>=3 && openers.All(i=>i>0),"pattern starvation");
            Check(peak>2 && volley>12,"no barrage in fast fight");
        }
    }
}
