using System;
using Terraria;
using Microsoft.Xna.Framework;
using static System.MathF;

namespace Aftertides;

internal sealed partial class Hoarfrost
{
    void ShakeRack()
    {
        int t=Time-Shake;
        int last=Phase==0?0:30;
        if(t<-23)FrameSide(Running && RunTo==Face?133:357,Running?16.5f:13.5f,1.56f);
        else Rest(1.85f);
        int k=t>7?t-30:t;
        if(t==-24 || last!=0 && t==10) {
            Look(29);
            float travel=Abs(D.X)/Max(5,10.6f+Mode*.67f+Phase-Face*V.X);
            Commit(Lead((t<0?24:20)+Min(travel,86),595,.13f));
            StormStage.Play("Stormtide/Horn",C,.83f);
        }
        Prime(k<=0?Ratio(-20,-2,k):0);
        if(k==-13 && t<last)FreezeTip(t<0?2:1,1.17f);
        if(t==0 || last!=0 && t==last) {
            var origin=Bud(t==0?2:1);
            var axis=UnitVector(Mark-origin);
            StormStage.Hit("Stormtide/Loose","Stormtide/Spur",origin,axis,1,1.78f);
            int count=t==0 ? 5 : 4;
            for(int j=0;j<count;j++) {
                float f=j-(count-1)*.5f;
                var root=Bud(1+j%3);
                var dir=UnitVector(Mark-root).RotatedBy(f*(t==0?.208f:.25f));
                StormRound.Fire(Lord,StormAmmo.Needle,root,dir*(10.6f+Mode*.67f+Phase-Abs(f)*.6f),7,107,1);
            }
        }
        if(t>last+27)Next(Chain==Bound?Run:Bound);
    }
    void ClearDrift()
    {
        // Commit the landing before the jump. Momentum, gravity, the
        // underside of a ceiling and the actual floor decide the landing.
        int t=Time-Leap;
        if(t<0) {
            if(t<-23)FrameSide(324,13);
            else Rest(2);
            if(t==-21) {
                Look(16);
                Commit(Lead(Running?67:44,506,.36f));
                StormStage.Play("Stormtide/Rut",C,.76f);
            }
            Prime(Rise(6,Leap-3));
            return;
        }
        if(t==0) {
            var goal=Mark+X(0,-47);
            float dy=goal.Y-C.Y;
            climbing=dy<-106;
            hurdle=Math.Clamp(Sqrt(2*.49f*(Max(0,-dy)+135)),11.2f,23.5f);
            float duration=(hurdle-.245f+Sqrt(Max(1,(hurdle-.245f)*(hurdle-.245f)+.98f*dy)))/.49f;
            pace=Math.Clamp((Mark.X-C.X)*1.064f/duration,-22.5f,22.5f);
            if(Abs(pace)>.6f)Face=Math.Sign(pace);
            StormStage.Hit("Stormtide/Hoof","Stormtide/Sprint",Body.Bottom,Local(-1,0),.92f,1.5f);
            Sync();
        }
        if(landed<0 && (t>=4&&Land || t>108)) {
            landed=Time;
            Sync();
            if(Land) {
                var feet=Body.Bottom+Local(46,-2);
                StormStage.Hit("Stormtide/Hoof","Stormtide/Heel",feet,Local(1,0),1.07f,3.6f);
                if(Phase>0) {
                    foreach(int s in new[]{-1,1})
                        StormRound.Fire(Lord,StormAmmo.Hail,feet+X(9*s,-10),X(10.5f*s,-4.4f),9,87,.95f,.31f,1);
                }
            }
        }
        if(landed>=0) {
            Rest(2.56f);
            if(Time-landed<22)Open(1.22f);
            if(Time-landed>(Phase==0?36:27))Next(Chain==Cast?Run:Cast);
            return;
        }
        Skate(C.X+Math.Sign(pace)*224,Abs(pace),4.8f,t==0?hurdle:0,0);
        Arm(t>=5);
        if(t==5)StormLimb.Reach(Lord,4,100,1.14f);
        if(t==10 && climbing)StormStage.Play("Stormtide/Paw",C,.65f);
    }

    internal override bool Collides(Vector2 point,Vector2 half)
    {
        if(!Touch)return false;
        var shoulder=Chest+Local(31,4);
        return StormMath.Test(point,half,shoulder-Speed,shoulder,Act==Run?20:26);
    }
    internal override bool Limb(int part,out Vector2 a,out Vector2 b,out float r)
    {
        a=b=C;r=0;
        switch(part) {
            case 1 when charging && Act==Run:
                a=Head+Local(-10,4);
                b=Bud(3)-Local(5,0);
                r=14;return true;
            case 2 when Act==Kick:
                a=Chest+Local(-35,13);b=Hoof(false,false);r=11;return true;
            case 3 when Act==Stampede:
                a=Hoof(true,false);b=Hoof(true,true);
                r=17;return true;
            case 4 when Act==Bound && landed<0:
                a=Chest+Local(26,0);
                b=Speed.Y<0?Head:Hoof(true,false);
                r=17;return true;
        }
        return false;
    }
}
