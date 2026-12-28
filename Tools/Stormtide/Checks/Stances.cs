using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Aftertides;
using T=Terraria.Main;

namespace HarbourCheck;

public sealed partial class Studio
{
    // Cross a real threshold, play two full measures in the same phase
    // and enter the third one. Damage thresholds are never crossed by
    // assigning the AI fields. Keep the test subject alive for sampling.
    void Stances(int id)
    {
        foreach(int phase in new[]{1,2})
        foreach(int side in new[]{1,-1})
        foreach(bool air in new[]{false,true}) {
            var n=FightAt(id,side,0);
            if(air)AirKit(1,3700);
            var origin=(int)sailor.Bottom.Y;
            var peer=new NPC();
            var set=TypeOf("StormFight").GetField("Countered",All);
            var spent=TypeOf("StormFight").GetProperty("Reprieve",All);
            int signature=4+phase, action=6+phase;
            int openings=0,links=0,counters=0,live=0,arms=0,still=0,delay=0;
            bool stored=false;
            int firstCasts=0,secondCasts=0,spaces=0;
            var rest=new Rectangle();
            var oldRest=new Rectangle();
            var order=new List<string>();
            for(int tick=0;tick<3600;tick++) {
                if(tick==96)n.life=n.lifeMax*(phase==1?48:20)/100;
                int walk=0;bool jump=false;
                if(air)FreeFlight(side,tick,1,0,origin,ref walk,ref jump);
                Keys(walk,jump);
                sailor.statLife=sailor.statLifeMax2;
                AdvanceCast(true);Bounds();
                Check(n.active && !sailor.dead && float.IsFinite(n.Center.X+n.Center.Y),"missing actors");
                int move=State(n,"MoveIndex"), frame=State(n,"Frame");
                if(n.ai[0]<=0) {
                    NoThreat(n,"changing stance");
                    Check(State(n,"Form")==0,"stance survived a break");
                    continue;
                }
                if(n.ai[1]!=phase || move==0)continue;
                Check(State(n,"Form")==phase,"lost the stage stance");
                if(frame==0) {
                    order.Add($"{move}.{tick}");
                    SendNpc(n,peer);
                    if(move==signature) {
                        Check(links==openings && counters==openings,"missing normal turns before reprise");
                        Check(openings==0 || stored==(bool)spent.GetValue(Fight(n)),"counter spent on wrong move");
                        Check(!(bool)set.GetValue(Fight(n)),"counter not cleared");
                        stored=false;
                        if(++openings==3)break;
                    } else if(move==1) {
                        Check(counters<openings,"repeating counter");
                        ++counters;
                    } else if(move==action) {
                        Check(links<counters,"no chance to counter");
                        ++links;
                    } else Check(move is >=2 and <=4,"wrong form attack");
                }
                // The separate motion tests operate the physical counter.
                // For the second lap force the stored outcome only, to test
                // every empowered follow-up with and without a successful parry.
                if(move==1 && frame==4 && openings==2)set.SetValue(Fight(n),true);
                if((bool)set.GetValue(Fight(n)))stored=true;
                if(move!=action)continue;
                if(frame%29==0)SendNpc(n,peer);
                int metre=phase==1?74:62;
                if(id==14 && frame>=5 && (frame-5)%metre==0 && frame<=5+metre*(phase+1)) {
                    oldRest=rest;
                    rest=new Rectangle((int)n.ai[2]-10,(int)n.ai[3]-21,20,42);
                }
                foreach(var shot in T.ActiveProjectiles) {
                    if(shot.ModProjectile is not StormHazard h)continue;
                    if(shot.ai[2]<0) {
                        Check(h.CanDamage()==false && !h.CanHitPlayer(sailor),"live during warning");
                        delay++;
                    }
                    if(shot.ai[2] is -1 or 0 || frame%53==0)SendShot(shot,new Projectile());
                    if(h.CanDamage()!=false)live++;
                    if(h is TimeGrain && h.CanDamage()==false && shot.ai[2]>20)still++;
                    if(id==12 && phase==2 && h is StormLimb && h.CanDamage()!=false) {
                        arms++;
                        var gap=new Rectangle((int)n.ai[2]-9,(int)n.ai[3]-19,18,38);
                        Check(h.Colliding(shot.Hitbox,gap)==false,"closed fist gap");
                    }
                    if(id==14 && h is WindChest)Check(h.CanDamage()==false,"harmful pipe");
                    // Only compare a pressure front with the opening
                    // called on its own beat, before the next relocation.
                    if(id==14 && h is ChoirBank && shot.ai[2] is >=0 and <=30) {
                        int beat=frame-(int)shot.ai[2]-56;
                        bool following=frame>=beat+5+metre && beat<metre*(phase+1);
                        Check(h.Colliding(shot.Hitbox,following?oldRest:rest)==false,"covered the silent voice");
                        spaces++;
                    }
                    bool primary=id switch {
                        11=>phase==1?h is Underwell:h is GlassFan,
                        12=>phase==1?h is FallingSun:h is StormLimb,
                        13=>h is TimeGrain,
                        _=>h is ChoirBank
                    };
                    if(primary && shot.ai[2]==0) {
                        if(links==1)firstCasts++;
                        else secondCasts++;
                    }
                }
            }
            Log($"Stances {id} p{phase} side{side} air{air} cue {delay} live {live} arms {arms} frozen {still} moves {string.Join(',',order)}");
            Check(openings==3 && links==2 && counters==2 && live>0,"incomplete stage loop");
            if(id==12 && phase==2)Check(arms==64 && secondCasts==2,"missing hand sweeps");
            else if(id==14)Check(secondCasts==0 && spaces>0,"partner ignored mute");
            else {
                int reduced=id switch {11=>phase==1?12:1,12=>2,_=>12};
                Check(firstCasts>=secondCasts && secondCasts==reduced,
                    $"missed counter reduction {id} {phase}, casts {firstCasts}/{secondCasts}");
            }
            if(id==13)Check(still>0,"missing pause");
        }
    }
}
