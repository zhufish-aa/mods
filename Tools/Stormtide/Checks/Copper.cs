using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Aftertides;
using T=Terraria.Main;
namespace HarbourCheck;

public sealed partial class Studio
{
    partial void LanternTrial(int id)
    {
        if(id==12) LampTrial();
        else UndertowTrial(id);
    }
    partial void UndertowTrial(int id);

    static int BatCount(NPC n)=>(int)TypeOf("AshBearer").GetProperty("Reflections",All).GetValue(Fight(n));
    static int ReleaseFrame(NPC n)=>(int)TypeOf("AshBearer").GetProperty("LaunchTime",All).GetValue(Fight(n));
    static NPC Copper()
    {
        foreach(var part in T.ActiveNPCs)if(part.ModNPC is ProcessionFlame && !part.dontTakeDamage)return part;
        return null;
    }
    static void SaintSteps(NPC n,int style,int timing,ref int run,ref bool jump)
    {
        int face=Math.Sign(n.Center.X-sailor.Center.X);
        int t=State(n,"Frame"),act=State(n,"MoveIndex"),phase=(int)n.ai[1];
        if(style==0)return;
        if(act==1) {
            if(style==2) {
                int age=t-ReleaseFrame(n);
                if(age>=timing-18 && age<timing+20)run=face;
                jump=age>=timing-18 && age<timing+13;
            }
        } else if(act==2) {
            if(t>19 && t<60)run=face;
            if(t>=35-3*phase && t<61)jump=true;
        } else if(act==3) {
            run=t<63||t>142?face:-face;
            jump=t is >=33 and <62 or >=96 and <129;
        } else if(act==4) {
            jump=t is >=42 and <80 or >=116 and <146;
            if(t>21 && t<83)run=face;
            if(t>92 && t<146)run=-face;
        }
    }
    // Shoot the actual Rain Harpoon through the animated shoulder joint.
    // Delay is the number of visible lamp frames before the trigger.
    static void Bat(int kind,int delay)
    {
        int old=T.netMode;
        try {
            T.netMode=NetmodeID.SinglePlayer;
            var target=Copper();
            if(target!=null && target.ai[1]==delay) {
                if(kind==1)Strike(target,1);
                else if(kind==2) {
                    var delta=target.Center-sailor.MountedCenter;
                    var lead=delta+target.velocity*(3+delta.Length()/38f);
                    Fire(ModContent.ItemType<RainHarpoon>(),lead.SafeNormalize(Vector2.UnitX));
                }
            }
            foreach(var q in T.ActiveProjectiles)if(q.ModProjectile is ShoulderGun)q.Update(q.whoAmI);
            foreach(var q in T.ActiveProjectiles)if(q.ModProjectile is DeckRound)q.Update(q.whoAmI);
        } finally {T.netMode=old;}
    }
    void SkirtLamp()
    {
        foreach(int phase in Phases(12))foreach(int s in new[]{1,-1})
        foreach(int direction in new[]{1,-1,0})foreach(int up in new[]{17,31,51}) {
            int low=-99,high=-99,run=0,best=0;
            for(int t=-25;t<17;t++) {
                var n=FightAt(12,s,phase);
                bool survived=false;
                for(int i=0;i<337;i++) {
                    int act=State(n,"MoveIndex"),f=State(n,"Frame")-ReleaseFrame(n);
                    bool input=act==1 && f>=t;
                    Keys(input && f<t+38?direction*s:0,input && f<t+up);
                    AdvanceCast(true);Bounds();
                    if(hurt.Count>0)break;
                    if(State(n,"MoveIndex")==2){survived=true;break;}
                }
                if(!survived){run=0;continue;}
                if(++run>best){best=run;high=t;low=t-run+1;}
            }
            Log($"Step12 p{phase} s{s} walk {direction} up {up} start {low}..{high} safe {best}");
        }
    }
    void LampTrial()
    {
        if(ReadNum("SLIP",0)>0){SkirtLamp();return;}
        bool trace=ReadNum("TRACE",0)>0;
        foreach(int phase in Phases(12))foreach(int side in new[]{1,-1}) {
            for(int style=0;style<4;style++) {
                bool direct=style==1,gun=style==3,feet=style==2;
                for(int delay=feet?-6:1;delay<=(feet?12:gun?11:direct?9:1);delay++) {
                    var n=FightAt(12,side,phase);
                    int visible=0,parries=0,max=0,first=0,waves=0,guard=0,active=0,contact=0,open=0,back=0,bat=0;
                    int min=900,prev=0,blows=0,last=0;
                    float lead=0;
                    for(int t=0;t<1341;t++) {
                        int run=0;bool jump=false;
                        SaintSteps(n,style,delay,ref run,ref jump);
                        Keys(run,jump);
                        sailor.statLife=sailor.statLifeMax2;
                        AdvanceCast(true);Bounds();
                        if(State(n,"Count")>1 && (State(n,"MoveIndex")==1||delay!=(feet?1:2) && style>0))break;
                        int act=State(n,"MoveIndex");
                        if(act==1) {
                            var part=Copper();
                            if(part!=null) {
                                ++visible;
                                if(part.ai[1]==1)++max;
                                Check(Vector2.Distance(part.Center,(Vector2)TypeOf("AshBearer").GetProperty("Lantern",All).GetValue(Fight(n)))<.1f,"detached lamp");
                                lead=Math.Max(lead,part.velocity.Length());
                            }
                            if(Exposure(n)>1.6f)open++;
                            Bat(gun?2:direct?1:0,delay);
                            parries=Math.Max(parries,BatCount(n));
                            first=hurt.Count;
                            if(parries>prev) {
                                if(prev>0)min=Math.Min(min,t-last);
                                last=t;prev=parries;
                            }
                        }
                        if(act==2) {
                            if(State(n,"Frame")==1)blows++;
                            var pair=Fight(n);
                            var cls=TypeOf("AshBearer");
                            int duration=(int)cls.GetField("drive",All).GetValue(pair);
                            int frame=(int)cls.GetProperty("FistAt",All).GetValue(pair);
                            if(duration>0 && State(n,"Frame")==frame+duration-1) {
                                var pos=(Vector2)cls.GetField("fist",All).GetValue(pair);
                                var hand=(Vector2)cls.GetMethod("Knuckle",All).Invoke(pair,new object[]{(int)cls.GetField("carrier",All).GetValue(pair)});
                                Check(Vector2.Distance(hand,pos)<.18f && Vector2.Distance(pos,new(n.ai[2],n.ai[3]))<.18f,"glove missed its mark");
                                ++contact;
                            }
                        }
                        foreach(var q in T.ActiveProjectiles) {
                            if(q.ModProjectile is StormLimb l && l.CanDamage()!=false) {
                                active++;
                                if(act==1 && Copper()==null && (int)q.ai[2]>0 && !direct && !gun)guard++;
                            }
                            if(q.ModProjectile is StormRound && q.ai[2]==0) {
                                if(act==1)bat++;
                                if(act==3)waves++;
                                if(act==4)back++;
                            }
                        }
                    }
                    bool full=style==0 || delay==(feet?1:2);
                    Log($"Lamp12 p{phase} s{side} test{style} delay{delay} frames {visible} lamps {max} parry {parries} gap {min} expose {open} first {first} volley {bat} fist {contact}/{blows} coals {waves} blasts {back} framesLive {active} hurt {hurt.Count} speed{lead:F1}");
                    if(trace)continue;
                    Check(guard==0 && visible>0,"invisible attack");
                    if(direct || gun && delay==2)
                        Check(open==60 && first==0 && bat==0 && parries==(phase==0?1:2) && min>=25,"cannot return lamp");
                    if(style==0)Check(open==0 && first>0 && bat>=8,"missed lamp not armed");
                    if(feet && delay==1)Check(open==0 && first==0,"ordinary dodge");
                    if(full)Check(contact==blows && blows==(phase==2?3:2) && waves>25 && back>=24 && active>0,"lost a hand");
                }
            }
        }
    }
}
