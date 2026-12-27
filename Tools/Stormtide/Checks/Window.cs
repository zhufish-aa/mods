using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Aftertides;
using T=Terraria.Main;
namespace HarbourCheck;
public sealed partial class Studio
{
    partial void SoundingTrial(int serial)
    {
        if(serial==10) { Climb(); WakeTrial(); }
        else PupilTrial(serial);
    }
    partial void PupilTrial(int serial);

    static void Lift(NPC boss,int way,int delay,ref int walk,ref bool jump)
    {
        bool strong=boss.ai[1]>0;
        int act=State(boss,"MoveIndex"),t=State(boss,"Frame");
        int face=Math.Sign(boss.Center.X-sailor.Center.X);
        int sail=strong?59:69;
        int wait=sail+delay;
        if(act==1) {
            if(way==1 && t>=wait && t<wait+27)jump=true;
            if(way==2 && t>=sail-15 && t<sail+51)jump=true;
            if(way==3 && t>=sail-8 && t<sail+61)walk=-face;
            return;
        }
        if(act==2) {
            if(t>=31 && t<70)walk=face;
            if(t>=43 && t<76)jump=true;
        } else if(act==3) {
            if(t>=27 && t<68)walk=-face;
            if(t>=47 && t<82)jump=true;
        } else if(act==4) {
            if(t>=37 && t<86)walk=face;
            if(t>=69 && t<102)jump=true;
        }
    }
    static int Boarded(NPC n)=>(int)TypeOf("Cloudpass").GetProperty("Passenger",All).GetValue(Fight(n));
    void Climb()
    {
        foreach(int side in new[]{1,-1})
        foreach(int phase in new[]{0,1})
        foreach(int wings in new[]{ItemID.AngelWings,ItemID.LeafWings,ItemID.FishronWings}) {
            int min=ReadNum("START",-18),stop=ReadNum("STOP",17);
            int lo=-31,hi=-31,run=0,best=0,total=0,issued=0;
            for(int j=min;j<=stop;j++) {
                var n=FightAt(10,side,phase);
                sailor.armor[5]=new Item(wings);
                int exposed=0,cast=0,take=0;
                float air=0;
                float height=0;
                for(int t=0;t<344;t++) {
                    bool fly=false;int move=0;
                    Lift(n,1,j,ref move,ref fly);
                    Keys(move,fly);
                    int before=Boarded(n);
                    float flight=sailor.wingTime;
                    AdvanceCast(true);
                    Bounds();
                    int actor=State(n,"MoveIndex");
                    if(actor==2)break;
                    height=Math.Max(height,pier*16-sailor.Bottom.Y);
                    if(Boarded(n)>0 && before==0) {
                        take++;
                        air=sailor.wingTime-flight;
                        if(ReadNum("TRACE",0)==2 && j==-6)
                            Log($"Lift {side} P{phase} from {flight} to {sailor.wingTime} max {sailor.wingTimeMax} wing {sailor.wingsLogic} player {sailor.whoAmI} code {Boarded(n)}");
                    }
                    if(Exposure(n)>1.47f)++exposed;
                    foreach(var q in T.ActiveProjectiles) if(q.ModProjectile is StormRound && q.ai[2]==0) ++cast;
                }
                Check(take<2,"Repeated thermal reward");
                if(ReadNum("TRACE",0)==2 && side>0 && wings==ItemID.FishronWings)
                    Log($"Rider P{phase} delay {j} height {height:F1}, air {air:F0} ride {take} open {exposed} wake {cast} hurts {string.Join(',',hurt.Select(v=>v[0]))}");
                if(take==1 && exposed>44 && cast==0 && hurt.Count==0) {
                    if(air>.5f)issued++;
                    run++; total++;
                    if(run>best) { lo=j-run+1;hi=j;best=run; }
                } else run=0;
            }
            Log($"Draft {side} P{phase} wings {wings} {lo}..{hi} consecutive {best} safe {total} lift {issued}");
            if(ReadNum("TRACE",0)!=2)Check(best>=10 && issued>=7,"no consistent route or wing refill over the city");
        }
    }
    void WakeTrial()
    {
        foreach(int side in new[]{1,-1}) foreach(int phase in new[]{0,1})
        foreach(int dodge in new[]{0,1,2,3}) {
            var boss=FightAt(10,side,phase);
            float error=0;
            int first=0,bucked=0,leap=0,rain=0,cannon=0,spouts=0,active=0;
            for(int t=0;t<1021;t++) {
                bool jump=false;int w=0;
                if(dodge>0)Lift(boss,dodge,-2,ref w,ref jump);
                Keys(w,jump);
                sailor.statLife=sailor.statLifeMax2;
                AdvanceCast(true);
                Bounds();
                int a=State(boss,"MoveIndex");
                if(a==1 && State(boss,"Count")>2)break;
                if(a==1) {
                    if(Boarded(boss)>0)leap++;
                    first=hurt.Count;
                }
                if(a==2 && State(boss,"Frame")== (phase==0?71:61)) {
                    var hit=(Vector2)TypeOf("Cloudpass").GetProperty("Strike",All).GetValue(Fight(boss));
                    error=Vector2.Distance(hit,new Vector2(boss.ai[2],boss.ai[3]));
                }
                foreach(var q in T.ActiveProjectiles) if(q.ai[2]==0) {
                    if(q.ModProjectile is BoreShot)cannon++;
                    if(q.ModProjectile is BoreJet)spouts++;
                    if(a==4 && q.ModProjectile is StormRound)rain++;
                    if(a==1 && q.ModProjectile is StormRound)bucked++;
                    if(q.ModProjectile is StormLimb)active++;
                }
            }
            Log($"Cloudpass {side} P{phase} input {dodge} boarded {leap} hurts {first} wake {bucked} limbs {active} tail err {error:F1} cannon {cannon} spout {spouts} rain {rain} total {hurt.Count}");
            if(ReadNum("TRACE",0)==2) continue;
            Check(active==2 && cannon==phase+1 && error<.26f,"truncated whale or slipped fluke");
            if(dodge==1)Check(leap>0 && first==0 && bucked==0,"leeward route");
            bool high=(bool)TypeOf("Cloudpass").GetField("skyRain",All).GetValue(Fight(boss));
            Check(rain==(high?(phase==0?24:36):(phase==0?15:24)),"bad rain");
            if(dodge==0)Check(first>0 && leap==0 && bucked>0 && spouts>=1,"idle whale");
        }
    }
}
