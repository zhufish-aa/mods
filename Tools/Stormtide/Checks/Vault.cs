using System;
using System.Linq;
using Terraria;
using Terraria.ID;
using Microsoft.Xna.Framework;
using Aftertides;
using T=Terraria.Main;

namespace HarbourCheck;
public sealed partial class Studio
{
    partial void Maneuver(int serial)
    {
        if(serial==5) StoneTrial();
        else LateFights(serial);
    }
    partial void LateFights(int serial);
    static float Exposure(NPC n)=>(float)TypeOf("StormFight").GetProperty("Exposure",All).GetValue(Fight(n));
    void Shelter(NPC n,ref int run,ref bool jump,int tick,int how)
    {
        int age=State(n,"Frame"),move=State(n,"MoveIndex");
        int dir=Math.Sign(n.Center.X-sailor.Center.X);
        if(move==1) {
            if(how==0 && age>=52 && age<118) {
                foreach(var q in T.ActiveProjectiles)if(q.ModProjectile is CalderaCore plug) {
                    var rock=(Vector2)typeof(CalderaCore).GetProperty("Ledge",All).GetValue(plug);
                    float dx=rock.X-sailor.Center.X-dir*69;
                    if(Math.Abs(dx)>14)run=Math.Sign(dx);
                }
            } else if(how>0 && age>=how && age<how+14)jump=true;
            if(how==0 && age>=118 && age<=130)run=0;
        }
        if(move is 2 or 5) {
            if(move==2)jump=age is >=55 and <69;
            else jump=age is >=47 and <61;
        }
        if(move==3) {
            run=tick%112<56?1:-1;
            jump=age is >=38 and <52 or >=124 and <138;
        }
        if(move==4) {
            run=age>31 && age<72?-dir:0;
            jump=age is >=55 and <69;
        }
    }
    void StoneTrial()
    {
        Footings();
        foreach(int s in new[]{1,-1})
        foreach(int p in new[]{0,1}) {
            int first=-1,last=-1,choices=0;
            // An approach with boots, ordinary foot speed without boots, a
            // stationary control and every jump tick around the inhalation.
            for(int choice=-2;choice<23;choice++) {
                int how=choice==-1?390:choice<=0?0:choice+97;
                var n=FightAt(5,s,p);
                if(choice==-2)sailor.armor[3]=new Item();
                int cover=0,flame=0,stun=0;
                for(int t=0;t<402;t++) {
                    int run=0;bool jump=false;
                    Shelter(n,ref run,ref jump,t,how);
                    Keys(run,jump);
                    AdvanceCast(true);Bounds();
                    foreach(var q in T.ActiveProjectiles) {
                        if(q.ModProjectile is CalderaCore core && core.CanDamage()!=false) cover++;
                        if(q.ModProjectile is CalderaDraft breath && breath.CanDamage()!=false) flame++;
                    }
                    if(Exposure(n)>=1.55f)stun++;
                    if(State(n,"Count")>1)break;
                }
                if(choice<=0)Log($"Cover {s} phase {p} input {choice} hits {hurt.Count} stone {cover} flame {flame} stun {stun}");
                if(choice>0 && hurt.Count==0) {if(first<0)first=how;last=how;choices++;}
                Check(flame>18 && cover==5,"missing fire or stone");
                if(choice==-1)Check(hurt.Count>0 && stun==0,"shelter triggered in front");
                if(how==0)Check(stun>=60&&hurt.Count==0,"failed shelter or delayed return");
            }
            Log($"Jump {s} phase {p} from wind-up tick {first} to {last}: {choices} clean take-offs");
            Check(choices>=4,"no accessible jump");
        }
    }
}
