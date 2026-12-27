using System;
using Terraria;
using Microsoft.Xna.Framework;
using T=Terraria.Main;
namespace HarbourCheck;

public sealed partial class Studio
{
    partial void LateFights(int serial)
    {
        if(serial==6) SaddleTrial();
        else DeepTrial(serial);
    }
    partial void DeepTrial(int serial);
    void Snow(NPC n,ref int run,ref bool jump,int choice)
    {
        int age=State(n,"Frame"),move=State(n,"MoveIndex");
        int dir=Math.Sign(n.Center.X-sailor.Center.X),phase=(int)n.ai[1];
        if(move==1)jump=age>=choice && age<choice+14;
        if(move==2)jump=age is >=23 and <40;
        if(move==3) {
            jump=age>=56-phase*6 && age<104-phase*6;
            if(age is >29 and <48)run=-dir;
        }
        if(move==4) {
            jump=age is >=35 and <70;
            if(age is >28 and <60)run=dir;
        }
        if(move==5)run=age>=24 ? -dir:0;
    }

    void SaddleTrial()
    {
        foreach(int s in new[]{1,-1})
        foreach(int p in new[]{0,1}) {
            int valid=0,first=-1,last=-1,block=0,best=0;
            for(int offset=-1;offset<40;offset++) {
                var n=FightAt(6,s,p);
                int choice=offset<0?999:offset+29-p*8;
                int fall=0,kick=0,skid=0;
                for(int t=0;t<258;t++) {
                    int dx=0;bool jump=false;
                    Snow(n,ref dx,ref jump,choice);
                    Keys(dx,jump);
                    AdvanceCast(true);Bounds();
                    var a=State(n,"MoveIndex");
                    if(a==2)kick++;
                    if(a==6 && Exposure(n)>1.5f) {
                        if(skid==0)fall=t;
                        ++skid;
                    }
                    if(a==3)break;
                    if(ReadNum("TRACE",0)==choice && s==1 && a==1 && State(n,"Frame")>35) {
                        var back=(Vector2)Fight(n).GetType().GetProperty("Saddle",All).GetValue(Fight(n));
                        var feet=sailor.Bottom-back;
                        Log($"Hoof {p} age {State(n,"Frame")} feet {feet.X:F1} {feet.Y:F1} vy {sailor.velocity.Y:F2} hp {sailor.statLife}");
                    }
                }
                if(offset<0)Check(hurt.Count>0 && kick>30 && skid==0,"unearned counter");
                if(skid>0)Check(kick==0 && skid>=60,"kick through a broken saddle");
                if(hurt.Count==0 && skid>=60) {
                    if(first<0)first=choice;
                    last=choice;
                    ++valid;best=Math.Max(best,++block);
                    if(ReadNum("TRACE",0)>0)Log($"Jump {p} {s} at {choice} success tick {fall}");
                } else block=0;
            }
            Log($"Withers side {s} phase {p} clean ice breaks {first}..{last} successes {valid}, consecutive {best}");
            Check(best>=5,"Saddle window too tight");
        }
    }
}
