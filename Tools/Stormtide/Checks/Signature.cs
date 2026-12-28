using System;
using Microsoft.Xna.Framework;
using Terraria;
using Aftertides;
using T=Terraria.Main;
namespace HarbourCheck;

public sealed partial class Studio
{
    // Run the new moves through real thresholds, including a second
    // threshold before the previous intro ends. Separate from the
    // pre-damaged start used by the four physical counter studies.
    void Signature(int id)
    {
        foreach(int side in new[]{1,-1})foreach(int test in new[]{1,2,3,4,5}) {
            var boss=FightAt(id,side,0);
            var peer=new NPC();
            int interrupt=id switch {11=>214,12=>226,13=>251,_=>209};
            int phase=test is 1 or 4?1:2;
            bool answered=test>=4;
            var counter=TypeOf("StormFight").GetField("Countered",All);
            var reprieve=TypeOf("StormFight").GetProperty("Reprieve",All);
            int expected=phase+4;
            int count=0,last=-1,moving=0,preview=0,live=0,complete=0;
            string key=id switch {11=>nameof(GlassFan),12=>nameof(FallingSun),13=>nameof(WakeMemory),_=>nameof(ChoirBank)};
            // 1. natural entry, 2. threshold during intermission,
            // 3. threshold during active danger, 4/5. a stored counter
            // crossing into each phase. Physical counters have their own trials.
            for(int t=0;t<730;t++) {
                if(t==103) {
                    if(answered)counter.SetValue(Fight(boss),true);
                    boss.life=boss.lifeMax*(test==5?20:48)/100;
                }
                if(test==2 && t==130)boss.life=boss.lifeMax*20/100;
                if(test==3 && t==interrupt) {
                    bool active=false;
                    foreach(var p in T.ActiveProjectiles)
                        if(p.ModProjectile is ConcertHazard h && h.CanDamage()!=false)active=true;
                    Check(active,"interruption missed the live frames");
                    boss.life=boss.lifeMax*20/100;
                }
                Keys(0,t%70<9);
                sailor.statLife=sailor.statLifeMax2;
                AdvanceCast(true);
                Bounds();
                int move=State(boss,"MoveIndex");
                if(boss.ai[0]<=0)NoThreat(boss,"signature break");
                if(boss.ai[1]!=phase || move==0)continue;
                if(last<0) {
                    Check(move==expected && State(boss,"Frame")==0,"missing stage opening");
                    SendNpc(boss,peer);
                    Check((bool)reprieve.GetValue(Fight(peer))==answered &&
                          !(bool)counter.GetValue(Fight(peer)),"counter was lost or reused");
                }
                if(move!=expected) {
                    Check(move==1,"counter opportunity skipped");
                    Check(!(bool)reprieve.GetValue(Fight(boss)),"reprieve leaked into ordinary turn");
                    ++complete;
                    break;
                }
                last=t;
                foreach(var p in T.ActiveProjectiles) {
                    if(p.ModProjectile is not ConcertHazard h)continue;
                    Check(h.Name==key,"signature crossed encounters");
                    if(p.ai[2]==0)++count;
                    if(p.ai[2]<0) {
                        Check(h.CanDamage()==false,"arming hit during cue");
                        preview++;
                    }
                    if(p.ai[2]==-1 || p.ai[2]==0 || p.ai[2]==8)SendShot(p,new Projectile());
                    if(h.CanDamage()==false)continue;
                    ++live;
                    if(p.ai[2]==0) {
                        var box=new Rectangle((int)p.Center.X-9,(int)p.Center.Y-19,18,38);
                        Check(h.Colliding(p.Hitbox,box)==(id!=11),"incorrect centre contact");
                    }
                }
                if(id==13 && (bool)TypeOf("StormFight").GetProperty("Touch",All).GetValue(Fight(boss)))moving++;
            }
            int casts=phase==1?(id==14?2:1):id switch {11=>2,12=>3,13=>3,_=>5};
            if(answered)casts=phase==1?1:id switch {13=>2,14=>4,_=>1};
            int duration=id switch {11=>47*casts,12=>33+(casts-1)*28,13=>23*casts,_=>54*casts};
            Log($"Signature {id} {side} case {test}, move {expected}, casts {count}, cue {preview}, damaging {live}, lunges {moving}");
            Check(complete==1 && count==casts && live==duration && preview>=24*casts,"signature incomplete");
            if(id==13)Check(moving==live,"memory duration differs from the dash");
        }
    }
}
