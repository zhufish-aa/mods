using System;
using Microsoft.Xna.Framework;
using Terraria;
using Aftertides;
using T=Terraria.Main;
namespace HarbourCheck;
public sealed partial class Studio
{
    partial void PupilTrial(int serial)
    {
        if(serial==11) MirrorTrial();
        else LanternTrial(serial);
    }
    partial void LanternTrial(int serial);
    static Vector2 Pool(NPC n)=>(Vector2)TypeOf("SoundingGlass").GetProperty("Reflection",All).GetValue(Fight(n));
    static int Covered(NPC n)=>(int)TypeOf("SoundingGlass").GetProperty("Witness",All).GetValue(Fight(n));
    static void Obscure(NPC n,int style,int when,ref int walk,ref bool jump)
    {
        int act=State(n,"MoveIndex"),t=State(n,"Frame"),phase=(int)n.ai[1];
        int face=Math.Sign(n.Center.X-sailor.Center.X);
        int lockOn=88-phase*3-(T.masterMode?4:T.expertMode?2:0);
        if(act==1) {
            if(style==1 && t>=Math.Max(9,when) && t<lockOn) {
                float dx=Pool(n).X-sailor.Center.X;
                // Brake using real Lightning Boots. No velocity writes.
                if(Math.Abs(dx)>6 || Math.Abs(sailor.velocity.X)>1.5f)
                    walk=Math.Sign(dx-sailor.velocity.X*3.7f);
            }
            if(style==2 && t>=lockOn+when && t<lockOn+21)walk=-face;
            int jumpAt=vaultTime< -50 ? (phase==0?7:12):vaultTime;
            if(style==2 && t>=lockOn+jumpAt && t<lockOn+jumpAt+vaultSpan)jump=true;
            if(style==3 && t>=Math.Max(9,when) && t<=lockOn+12)walk=-Math.Sign(Pool(n).X-sailor.Center.X);
            return;
        }
        if(act==2) {
            if(t>26 && t<70)walk=face;
            if(t>=42-phase*3 && t<76)jump=true;
        } else if(act==3) {
            if(t>16 && t<102)walk=face;
            if(t>22 && t<75)jump=true;
        } else if(act==4) {
            if(t is >8 and <107)walk=-face;
            if(t>47 && t<84)jump=true;
        }
    }
    static int vaultTime=-99,vaultSpan=31;
    void SlipPast()
    {
        foreach(int phase in Phases(11))foreach(int side in new[]{1,-1}) {
            foreach(var pair in ReadNum("SLIP",0)==2 ? new(int,int)[]{(7,28)} : new(int,int)[]{(-3,22),(7,28),(12,31),(16,30),(0,0),(0,16),(-15,18),(6,43)}) {
                (vaultTime,vaultSpan)=pair;
                int current=0,best=0,lo=0,hi=0;
                for(int when=-41;when< -4;when++) {
                    if(ReadNum("SLIP",0)==2 && when!= -27)continue;
                    var n=FightAt(11,side,phase);
                    bool inPlay=false;
                    for(int t=0;t<336;t++) {
                        bool jump=false;int move=0;
                        Obscure(n,2,when,ref move,ref jump);
                        Keys(move,jump);AdvanceCast(true);
                        Bounds();
                        if(when==-27 && side>0 && vaultTime==7 && State(n,"MoveIndex")==1) {
                            int age=State(n,"Frame")-(88-phase*3-(T.masterMode?4:T.expertMode?2:0));
                            if(age>= -2 && age%2==0 || hurt.Count>0) {
                                string shots="";
                                foreach(var q in T.ActiveProjectiles)if(q.ModProjectile is StormHazard h && h.CanDamage()!=false) {
                                    string gap=$"{q.Center.X-sailor.Center.X:F0}/{q.Center.Y-sailor.Center.Y:F0}";
                                    if(q.ModProjectile is StormRound && age>=18)shots+=" "+gap;
                                    if(h.Colliding(q.Hitbox,sailor.Hitbox)==true)shots+=" CONTACT "+q.ModProjectile.Name+":"+gap;
                                }
                                Log($"Exit p{phase} age{age} pos{sailor.Center.X-(int)n.ai[2]:F1}/{sailor.Center.Y-n.ai[3]:F1} body{n.Center.X-sailor.Center.X:F1}/{n.Center.Y-sailor.Center.Y:F1} hits{hurt.Count} {shots}");
                            }
                        }
                        if(hurt.Count>0 || Covered(n)>0)break;
                        if(State(n,"MoveIndex")==2) { inPlay=true;break; }
                    }
                    if(!inPlay) {current=0;continue;}
                    if(++current>best){best=current;lo=when-current+1;hi=when;}
                }
                Log($"Walk11 p{phase} s{side} jump{vaultTime}/{vaultSpan} {lo}..{hi} safe {best}");
            }
        }
        vaultTime=-99;vaultSpan=31;
    }
    void MirrorTrial()
    {
        if(ReadNum("SLIP",0)>0){SlipPast();return;}
        bool trace=ReadNum("TRACE",0)==2;
        foreach(int phase in Phases(11))foreach(int side in new[]{1,-1}) {
            int lo=-1,hi=-1,best=0,count=0;
            for(int i=ReadNum("START",9);i<=ReadNum("STOP",41);i++) {
                var n=FightAt(11,side,phase);
                int open=0,plumes=0,boarded=0;
                float dx=0;
                for(int t=0;t<402;t++) {
                    bool fly=false;int move=0;
                    Obscure(n,1,i,ref move,ref fly);
                    Keys(move,fly);AdvanceCast(true);
                    Bounds();
                    int act=State(n,"MoveIndex");
                    if(act==2)break;
                    if(act==1 && Covered(n)>0)boarded++;
                    if(act==1 && State(n,"Frame")==88-phase*3-(T.masterMode?4:T.expertMode?2:0))dx=Pool(n).X-sailor.Center.X;
                    if(Exposure(n)>1.6f)open++;
                    foreach(var q in T.ActiveProjectiles)if(q.ModProjectile is Underwell w && w.CanDamage()!=false)plumes++;
                }
                bool safe=boarded>=51 && open==53 && plumes==0 && hurt.Count==0;
                if(trace && side==1)Log($"Shade11 p{phase} when {i} diff {dx:F1} cover {boarded} hurts {hurt.Count} duration {open}, well {plumes}");
                if(safe) {
                    ++count;
                    if(count>best) {best=count;lo=i-count+1;hi=i;}
                } else count=0;
            }
            Log($"Mirror p{phase} side {side} interval {lo}..{hi}, consecutive {best}");
            if(!trace)Check(best>=15,"No room to cover the mirror");
            for(int style=0;style<=3;style++) {
                var n=FightAt(11,side,phase);
                int first=0,plumes=0,volley=0,dives=0,contacts=0,active=0,ports=0,escapes=0;
                var ventRims=new System.Collections.Generic.List<(int tick,int side,Vector2 lip)>();
                float tip=0;int arrivals=0;
                for(int t=0;t<1041;t++) {
                    int move=0; bool fly=false;
                    if(style!=0)Obscure(n,style,style==2?-23:19,ref move,ref fly);
                    Keys(move,fly);
                    sailor.statLife=sailor.statLifeMax2;
                    AdvanceCast(true);Bounds();
                    int act=State(n,"MoveIndex");
                    if(act==1 && State(n,"Count")>=4)break;
                    if(act==1)first=hurt.Count;
                    if(act==2 && n.damage>0 && (bool)TypeOf("StormFight").GetProperty("Touch",All).GetValue(Fight(n)))contacts++;
                    if(act==4) {
                        foreach(var q in T.ActiveProjectiles) {
                            if(q.ModProjectile is not Underwell well || q.ai[2]!=5)continue;
                            int sign=(int)typeof(Underwell).GetField("outlet",All).GetValue(well);
                            float length=(float)typeof(Underwell).GetField("reach",All).GetValue(well);
                            if(sign==0 || length<=48)continue;
                            var lip=(Vector2)typeof(Underwell).GetProperty("Lip",All).GetValue(well);
                            ventRims.Add((t,sign,lip));
                            ports++;
                        }
                    }
                    foreach(var q in T.ActiveProjectiles) {
                        if(q.ModProjectile is Underwell w) {
                            if(w.CanDamage()!=false)active++;
                            if(q.ai[2]==1 && act==1 && w.CanDamage()!=false)plumes++;
                        }
                        if(q.ModProjectile is StormRound && q.ai[2]==0) {
                            if(act==2)dives++;
                            if(act==3)volley++;
                            if(act==4) {
                                var origin=q.Center-q.velocity;
                                Check(ventRims.Exists(r=>t-r.tick<=1 && r.side*q.velocity.X>0 &&
                                    Vector2.Distance(r.lip,origin)<.1f),"side discharge crossed the opening");
                                Check(q.ModProjectile.CanDamage()==false,"hot vent spawn");
                                escapes++;
                            }
                        }
                    }
                    if(act==2) {
                        int distance=(int)TypeOf("SoundingGlass").GetField("span",All).GetValue(Fight(n));
                        int launch=(int)TypeOf("SoundingGlass").GetProperty("Launch",All).GetValue(Fight(n));
                        if(distance>0 && State(n,"Frame")==launch+distance-1) {
                            arrivals++;
                            tip=Math.Max(tip,Vector2.Distance(new(n.ai[2],n.ai[3]),n.Center));
                        }
                    }
                }
                Log($"Witness p{phase} side {side} input {style} first {first} geysers {plumes} active {active} dive {dives} contact {contacts} volley {volley} outlets {ports}/{escapes} hurt total {hurt.Count}, landings {arrivals} err {tip:F2}");
                if(trace)continue;
                if(style==0)Check(first>0 && plumes==5,"idle escape");
                if(style==1)Check(first==0 && plumes==0,"cover failure");
                if(style==2)Check(first==0 && plumes==5,"no ordinary escape between the shafts");
                Check(arrivals==(phase==0?1:2) && tip<.12f,"plunge anchor");
                int shots=(6+phase+(T.masterMode?2:T.expertMode?1:0))*(3+phase)+2;
                int perPort=4+phase+(T.expertMode?1:0);
                Check(ports==(phase==0?0:phase==1?4:6) && escapes==perPort*ports,"unpaired ports");
                Check(active>0 && dives==(phase==0?8:4*(4+phase)) && contacts>0 && volley==shots,"unfinished eye");
            }
        }
    }
}
