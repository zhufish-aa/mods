using System;
using Microsoft.Xna.Framework;
using Terraria;
using Aftertides;
using T=Terraria.Main;
namespace HarbourCheck;

public sealed partial class Studio
{
    static U Chair<U>(NPC n,string key)=>(U)TypeOf("Maestro").GetProperty(key,All).GetValue(Fight(n));

    static void CueJump(NPC n,int side,int style,int when,int hold,ref int run,ref bool jump)
    {
        if(style==0)return;
        int t=State(n,"Frame");
        switch(State(n,"MoveIndex")) {
            case 1:
                int rel=t-Chair<int>(n,"ReadAt");
                if(style==2 && rel>=when) {
                    int age=rel-when;
                    int brake=ReadNum("PIVOT",72);
                    run=age<brake?side:age<brake+38?-side:0;
                }
                if(style==3 && rel>=when && rel<when+67)run=-side;
                jump=rel>=when && rel<when+hold;
                break;
            case 2:
                run=side*(t%128<64?1:-1);
                jump=t%82 is >=18 and <50;
                break;
            case 3:
                if(t>Chair<int>(n,"Contraction")+6)run=-side;
                jump=t is >=14 and <25;
                break;
            case 4:
                run=side*(t%124<70?-1:1);
                jump=t%99 is >=19 and <59;
                break;
        }
    }

    partial void OrchestraTrial(int id)
    {
        if(id!=14)return;
        bool study=ReadNum("TRACE",0)>0;
        foreach(int phase in Phases(id))foreach(int dir in new[]{1,-1}) {
            if(ReadNum("SLIP",0)>0) {
                if(ReadNum("SLIP",0)==2)PassingNotes(phase,dir);
                else OrganWindow(phase,dir);
                continue;
            }
            for(int path=0;path<4;path++) {
                var n=FightAt(id,dir,phase);
                int trap=0,first=0,burst=0,rank=0,hit=0,open=0,clamp=0,vacant=0;
                int[] shots=new int[5];
                var a=Vector2.Zero;
                bool set=false;
                for(int i=0;i<1560;i++) {
                    int run=0;bool jump=false;
                    CueJump(n,dir,path,ReadNum("WHEN",path==2?0:-16),ReadNum("JUMP",path==2?68:23),ref run,ref jump);
                    Keys(run,jump);
                    sailor.statLife=sailor.statLifeMax2;
                    int prior=hurt.Count;
                    AdvanceCast(true);Bounds();
                    int act=State(n,"MoveIndex"),frame=State(n,"Frame");
                    Check(n.active,"lost conductor");
                    if(act==1 && State(n,"Count")>1)break;
                    if(act==1) {
                        first=hurt.Count;
                        int r=frame-Chair<int>(n,"ReadAt");
                        if(study && path==2 && dir>0 && hurt.Count>prior)
                            Log($"Echo {phase} at {r} around {Chair<Vector2>(n,"Bell")-sailor.Center} v{sailor.velocity}");
                        bool muted=Chair<bool>(n,"Muted");
                        if(muted)trap++;
                        if(Exposure(n)>1.68f)open++;
                        if(r==0) {a=Chair<Vector2>(n,"Direction");set=true;}
                        if(r>0 && frame<=Chair<int>(n,"ShotAt"))
                            Check(set && Vector2.Distance(a,Chair<Vector2>(n,"Direction"))<.0001f,"tracked after commitment");
                        if(study && dir>0 && path==1 && r>=-23 && r<=24 && r%3==0) {
                            var at=Chair<Vector2>(n,"Bell")-sailor.Center;
                            Log($"Stop {phase} t{r} gap {at.X:F2},{at.Y:F2} alt {pier*16-sailor.Bottom.Y:F2} blocked {muted} hurt {hurt.Count}");
                        }
                    }
                    if(act==3 && frame==1)clamp++;
                    int count=0;var middle=Vector2.Zero;
                    foreach(var p in T.ActiveProjectiles) {
                        if(p.ModProjectile is WindChest flute) {
                            Check(flute.CanDamage()==false,"rank hit before firing");
                            if(p.ai[2]==0)rank++;
                        }
                        if(p.ModProjectile is PneumaticBlast beam && beam.CanDamage()!=false)burst++;
                        if(p.ModProjectile is StormRound && p.ai[2]==0)shots[act]++;
                        if(p.ModProjectile is StormLimb limb && limb.CanDamage()!=false) {
                            Check(act==3 && frame>=Chair<int>(n,"Contraction"),"early strike");
                            count++;middle+=p.Center*.5f;
                            Check(limb.Colliding(p.Hitbox,p.Hitbox)==true,"empty hammer");
                            hit++;
                        }
                    }
                    if(count>0) {
                        Check(count==2,"single jaw");
                        var centre=new Rectangle((int)middle.X-10,(int)middle.Y-21,20,42);
                        foreach(var p in T.ActiveProjectiles)if(p.ModProjectile is StormLimb g)
                            Check(g.Colliding(p.Hitbox,centre)==false,"blocked corridor");
                        vacant++;
                    }
                }
                Log($"Choir14 p{phase} s{dir} test{path} first {first} blocked {trap} open {open} jet {burst} dash {clamp} armed {hit} gap {vacant} ranks {rank} fired {string.Join('/',shots)} hits {hurt.Count}");
                if(study)continue;
                Check(clamp==(phase==2?2:1) && vacant>9 && hit==vacant*2,"failed squeeze");
                Check(rank>=22 && shots[2]>32 && shots[3]>12 && shots[4]>53,"incomplete barrage");
                // Each response omits the tracked lane and its two neighbours.
                int reach=6+phase+(T.masterMode?2:T.expertMode?1:0);
                int answers=(2+phase)*(2*reach-2);
                if(path==0)Check(first>0 && trap==0 && burst==15 && shots[1]==answers,"standing in shot");
                if(path==1)Check(first==0 && trap>0 && open==58 && burst==4 && shots[1]==0,"stop failed");
                if(path==2)Check(first==0 && trap==0 && burst==15 && shots[1]==answers,"missing alternative");
            }
        }
    }
    void PassingNotes(int phase,int dir)
    {
        if(dir<0)return;
        // Search a family of two-stick reversals. The return input
        // happens a constant time after the jump, independent of the AI.
        foreach(int hold in new[]{34,44,55,68,80,97})
        for(int pivot=24;pivot<=84;pivot+=6) {
            int best=0,last=0,span=0;
            for(int when=-4;when<=13;when++) {
                var n=FightAt(14,dir,phase);
                bool ok=false;
                for(int t=0;t<437;t++) {
                    int age=State(n,"Frame")-Chair<int>(n,"ReadAt")-when;
                    int step=age<0?0:age<pivot?1:age<pivot+38?-1:0;
                    Keys(step,age>=0 && age<hold);
                    AdvanceCast(true);Bounds();
                    if(hurt.Count!=0)break;
                    if(State(n,"MoveIndex")==2){ok=Chair<int>(n,"Exits")==0;break;}
                }
                if(!ok){span=0;continue;}
                if(++span>best){best=span;last=when;}
            }
            if(best>=2)Log($"Passing p{phase} hold {hold} pivot {pivot} clear {best} start {last-best+1}..{last}");
        }
    }
    void OrganWindow(int phase,int dir)
    {
        foreach(int path in new[]{1,2})foreach(int hold in path==1?new[]{9,16,23,30}:new[]{34,55,68,80}) {
            int best=0,span=0,last=0;
            int total=0;
            for(int when=path==1?-40:-7;when<=(path==1?0:24);when++) {
                var n=FightAt(14,dir,phase);
                bool ok=false;
                for(int t=0;t<449;t++) {
                    int move=0;bool jump=false;
                    CueJump(n,dir,path,when,hold,ref move,ref jump);
                    Keys(move,jump);
                    AdvanceCast(true);Bounds();
                    if(hurt.Count!=0)break;
                    if(State(n,"MoveIndex")==2){ok=Chair<int>(n,"Exits")== (path==1?1:0);break;}
                }
                if(!ok){span=0;continue;}
                total++;
                if(++span>best){best=span;last=when;}
            }
            Log($"Wake14 p{phase} s{dir} test{path} hold {hold} best {best} start {last-best+1}..{last} clear {total}");
        }
    }
}
