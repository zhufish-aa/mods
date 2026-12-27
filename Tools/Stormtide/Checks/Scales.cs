using System;
using System.Reflection;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Aftertides;
using T=Terraria.Main;
namespace HarbourCheck;

public sealed partial class Studio
{
    partial void UndertowTrial(int id)
    {
        if(id==13)RayTrial();
        else OrchestraTrial(id);
    }
    partial void OrchestraTrial(int id);
    static U RayValue<U>(NPC n,string key)=>(U)TypeOf("SecondHand").GetProperty(key,All).GetValue(Fight(n));
    static void Skim(NPC n,int side,int style,int when,int hold,int wait,ref int run,ref bool jump)
    {
        if(style==0)return;
        int t=State(n,"Frame");
        switch(State(n,"MoveIndex")) {
            case 1:
                int rel=t-RayValue<int>(n,"CastAt");
                if(style==1 && rel>=when+wait && rel<when+wait+21)run=-side;
                if(style==2 && rel>=when-2 && rel<when+35)run=side;
                if(style==3 && rel>=when && rel<when+42)run=-side;
                jump=rel>=when && rel<when+hold;
                break;
            case 3:
                run=t%120<59?-side:side;
                jump=t%97 is >=23 and <54;
                break;
            case 2:
                run=(t<62?1:-1)*side;
                jump=t is >=32 and <60 or >=84 and <121;
                break;
            case 4:
                run=t%146<51?side:-side;
                jump=t%89 is >=37 and <63;
                break;
        }
    }
    void RayTrial()
    {
        bool study=ReadNum("TRACE",0)!=0;
        foreach(int phase in Phases(13))foreach(int side in new[]{1,-1}) {
            if(ReadNum("SLIP",0)>0) {
                RayWindow(phase,side);
                continue;
            }
            for(int style=0;style<4;style++) {
                var n=FightAt(13,side,phase);
                int barbs=0,broken=0,glide=0,dart=0,open=0,silent=0,first=0,turn=0,reverse=0;
                int coast=0,latched=0,arm=0,threat=0,aimed=0;
                int when=ReadNum("WHEN",style==2?-12:-10),hold=ReadNum("JUMP",style==2?41:11),wait=ReadNum("WAIT",12);
                var sample=new List<Vector2>();
                for(int t=0;t<1557;t++) {
                    int run=0;bool jump=false;
                    Skim(n,side,style,when,hold,wait,ref run,ref jump);
                    Keys(run,jump);
                    sailor.statLife=sailor.statLifeMax2;
                    AdvanceCast(true);Bounds();
                    Check(n.active,"actor lost");
                    int act=State(n,"MoveIndex"),frame=State(n,"Frame");
                    if(act==1 && State(n,"Count")>1)break;
                    if(act==1) {
                        first=hurt.Count;
                        bool snapped=RayValue<bool>(n,"Snapped");
                        if(snapped)broken++;
                        if(Exposure(n)>1.65f)open++;
                        bool stopped=RayValue<bool>(n,"Stopped");
                        if(stopped)silent++;
                        bool live=RayValue<bool>(n,"LiveBarb");
                        if(live)dart++;
                        bool present=false;
                        foreach(var q in T.ActiveProjectiles) {
                            if(q.ModProjectile is StormLimb limb && limb.CanDamage()!=false) {
                                Check(live && !snapped && !stopped,"invisible barb");
                                present=true;
                            }
                            if(q.ModProjectile is StormRound && q.ai[2]==0)barbs++;
                        }
                        if(live)Check(present,"unarmed barb");
                        if(study && side==1 && (style==1 || style==0) && frame>=RayValue<int>(n,"CastAt") && frame%4==0) {
                            var tip=RayValue<Vector2>(n,"Dart")-sailor.Center;
                            Log($"Tip p{phase} test{style} t{frame-RayValue<int>(n,"CastAt")} delta {tip.X:F1} {tip.Y:F1} live {live} stop {stopped} caught {snapped} hits {hurt.Count}");
                        }
                    }
                    if(act==2) {
                        bool back=RayValue<bool>(n,"Retreating");
                        bool active=(bool)TypeOf("StormFight").GetProperty("Touch",All).GetValue(Fight(n));
                        if(active) {
                            if(!back){sample.Add(n.Center);glide++;}
                            else {
                                ++reverse;
                                var home=RayValue<Vector2>(n,"PlungeStart");
                                int j=sample.Count-2;
                                var expected=j<0?home:sample[j];
                                Check(Vector2.Distance(n.Center,expected)<.33f,"reverse missed original position");
                                if(sample.Count>0)sample.RemoveAt(sample.Count-1);
                            }
                        } else if(State(n,"Frame")>0 && glide>0 && reverse==0)++coast;
                        if(frame==1)turn++;
                    }
                    foreach(var q in T.ActiveProjectiles) {
                        if(q.ModProjectile is TimeGrain g) {
                            bool pause=(bool)g.GetType().GetProperty("Still",All).GetValue(g);
                            if(pause) {
                                Check(g.CanDamage()==false && q.velocity.Length()<.005f,"unsafe stopped grain");
                                latched++;
                            } else if(g.CanDamage()!=false)arm++;
                            if(q.ai[2]==0)threat++;
                        } else if(q.ModProjectile is StormRound && q.ai[2]==0 && act==4)aimed++;
                    }
                }
                Log($"Scale13 p{phase} s{side} test{style} first {first} broken {broken} expose {open} still {silent} live {dart} missed {barbs} dash {turn} travel {glide}/{reverse} coast {coast} grains {threat} warm {arm} cold {latched} comb {aimed} hits {hurt.Count}");
                if(study)continue;
                Check(arm>latched && latched>0 && threat>31 && aimed>21,"missing curtain");
                Check(turn>0 && glide>8 && glide==reverse && coast>=12,"incomplete or unreadable crossing");
                if(style==0)Check(first>0 && silent>=30 && barbs>=10 && open==0,"idle response");
                if(style==1)Check(first==0 && open==55 && broken>0 && barbs==0,"counter window");
                if(style==2)Check(first==0 && broken==0 && barbs>=10,"alternate safe route");
            }
        }
    }
    void RayWindow(int phase,int side)
    {
        foreach(int style in new[]{1,2})foreach(int hold in style==1?new[]{1,6,11}:new[]{14,26,41})
        foreach(int wait in style==1?new[]{4,12,20}:new[]{0}) {
            int best=0,run=0,end=0;
            for(int when=-21;when<=16;when++) {
                var n=FightAt(13,side,phase);
                bool win=false;
                for(int i=0;i<425;i++) {
                    int move=0;bool jump=false;
                    Skim(n,side,style,when,hold,wait,ref move,ref jump);
                    Keys(move,jump);
                    AdvanceCast(true);Bounds();
                    if(hurt.Count!=0)break;
                    if(RayValue<bool>(n,"Snapped")){win=style==1;break;}
                    if(State(n,"MoveIndex")==3){win=style==2;break;}
                }
                if(!win){run=0;continue;}
                if(++run>best){best=run;end=when;}
            }
            Log($"Wake13 p{phase} s{side} test{style} hold {hold} wait {wait} best {best} start {end-best+1}..{end}");
        }
    }
}
