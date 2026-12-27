using System;
using Terraria;
using Microsoft.Xna.Framework;
using static System.MathF;
using static Aftertides.GaleKiteArt;

namespace Aftertides;

internal sealed partial class SailHawk
{
    float fold,wrist,spread,grab,neck,tail,stun,tiltHead,belly;
    float BeatAt(int t)=>Gate(t-25,t-11,t-5,t+2)-Gate(t-5,t+2,t+6,t+15)*.83f;
    protected override void Advance()
    {
        Gait+=.146f+.057f*Math.Clamp(Speed.Length()*.082f,0,1);
        twitch*=.79f;
        yank*=.67f;
        float angle=Math.Clamp(Speed.Y*.023f,-.36f,.4f);
        int hit=Fold+diveTime;
        int release=hit+(broken?61:18);
        float rise=0;
        fold=grab=neck=stun=0;
        if(Age>0 && !Returning) {
            switch(Act) {
                case Squall:
                    rise=BeatAt(Cast)+BeatAt(Cast+(Phase==0?44:36));
                    neck=.62f*Max(0,rise);
                    angle+=-.26f*rise+.21f*twitch;
                    break;
                case Deposit:
                    fold=.34f*Gate(Cast-13,Cast,Last,Last+14);
                    grab=yank;
                    rise=yank*.42f;
                    break;
                case Stoop:
                    float flare=Gate(Fold-29,Fold-19,Fold-17,Fold-10);
                    fold=Gate(Fold-19,Fold-10,hit-5,hit+3);
                    rise=flare-.38f*Gate(hit-6,hit,hit+5,hit+13)+.96f*BeatAt(release);
                    neck=Gate(Fold-24,Fold-15,hit-8,hit);
                    grab=Gate(Fold-5,Fold+7,hit+9,release+1);
                    float diving=Gate(Fold-24,Fold-10,hit-7,hit+4);
                    float pitch=Atan2(heading.Y,Max(.015f,Abs(heading.X)));
                    angle=angle*(1-diving)+Math.Clamp(pitch,-.54f,1.35f)*diving;
                    if(broken && Time>=hit) {
                        stun=Gate(hit-1,hit+5,release-14,release);
                        angle+=stun*(.18f+.28f*twitch);
                        fold=Max(fold,stun*.67f);
                    }
                    break;
                case Snatch:
                    fold=Gate(Reach-6,Reach+5,Reach+25,Reach+36)*.78f;
                    rise=Gate(Reach-22,Reach-13,Reach-6,Reach+2)+.91f*BeatAt(Reach+37);
                    grab=Gate(Reach-22,Reach-9,Reach+27,Reach+36);
                    neck=.58f*Gate(Reach-24,Reach-15,Reach+13,Reach+32);
                    angle+=-.31f*Gate(Reach-22,Reach-11,Reach-5,Reach+2);
                    break;
            }
        }
        // The wrist trails the shoulder by a fifth of a beat. Moving the
        // flight feathers through depth avoids a rigid pinwheel motion.
        float drive=Math.Clamp(1-Abs(rise)*1.21f,0,1)*(1-fold);
        power=.78f*Sin(Gait)*drive+rise;
        recovery+=(rise-recovery)*.52f;
        wrist=.91f*Sin(Gait-.83f)*drive+recovery;
        spread=Max(0,rise);
        Tilt+=(angle-Tilt)*.28f;
        tail+=(.13f*Sin(Gait-1.1f)+Tilt*.42f-.43f*spread+.23f*fold-tail)*.24f;
        belly=3*Sin(Gait-.48f)*drive;
        var look=Atan2(D.Y,Max(15,Abs(D.X)));
        tiltHead+=(Math.Clamp(look-Tilt,-.42f,.64f)*.67f*(1-fold)+stun*.25f-tiltHead)*.29f;
    }
    Vector2 Relative(float x,float y)=>Local(x,y).RotatedBy(Face*Tilt);
    Vector2 Chest(Vector2 at)=>at+X(0,belly+3*stun);
    Vector2 HeadAt(Vector2 at)=>Chest(at)+Relative(22+6*neck,-8-4*spread+stun*11);
    Vector2 Beak(Vector2 at)=>HeadAt(at)+Local(21,-2).RotatedBy(Face*(Tilt+tiltHead));
    Vector2 Ankle(Vector2 at,int s)
        => Chest(at)+Relative(-4+s*8+17*grab,12+grab*3-stun*3);
    Vector2 Claw(Vector2 at,int s)
        => Ankle(at,s)+Local(11,12).RotatedBy(Face*(Tilt+.37f-.61f*grab));
    internal override bool Limb(int part,out Vector2 a,out Vector2 b,out float r)
    {
        a=b=C;r=9;
        switch(part) {
            case 0:
                a=HeadAt(C);
                b=Beak(C);
                return Act==Stoop;
            case 1:
                a=landing-X(26,8);
                b=landing+X(26,-8);
                r=8;
                return Act==Stoop&&!broken;
            case 2:
                a=Claw(C,-1); b=Claw(C,1);
                r=7;
                return Act==Snatch;
        }
        return false;
    }
    void Wing(StormPen p,bool far)
    {
        float wingBeat=power*(far?.83f:1), tip=wrist*(far?.89f:1);
        float f=fold;
        var where=Chest(C)+Relative(far?11:-4,far?-9:-6);
        float x=far?26:6;
        float upperX=-24+Max(0,wingBeat)*(24+x);
        float upperY=-34*wingBeat+(far?-7:1);
        float tx=far?34:-41;
        float newX=-65+Min(1,Max(0,tip))*(65+tx);
        float newY=-53*tip+(far?-12:1);
        var mid=where+Relative(upperX*(1-f)-29*f,upperY*(1-f)-6*f+13*stun);
        var end=mid+Relative(newX*(1-f)-35*f,newY*(1-f)+11*f+9*stun);
        int side=far?-Face:Face;
        var tint=far?new Color(148,180,212):Color.White;
        float thickness=(far?.86f:1)*(1-f*.51f);
        p.Bone(Flight,mid,end,side,tint,thickness);
        p.Bone(Coverts,where,mid,side,tint,thickness);
    }
    void Leg(StormPen p,int s)
    {
        float angle=Face*(Tilt+.37f-.61f*grab+.12f*s);
        p.Part(Talon,Ankle(C,s),angle,s<0?.88f:1,tint:s<0?new Color(132,143,158):Color.White);
    }
    protected override void Paint(StormPen p)
    {
        if (Act==Stoop && Time>=Fold-26 && Time<Fold+diveTime && Age>0)
            StormCue.Settle(p.Batch,landing-p.Camera,33,new Color(97,211,217),Rise(Fold-26,Fold+diveTime));
        var seat=Chest(C);
        Wing(p,true);
        p.Part(Fan,seat+Relative(-22,-1),Face*(Tilt+tail),1,stretch:X(1.06f-.13f*spread,1+.17f*spread-.37f*fold));
        Leg(p,-1);
        p.Part(Breast,seat,Face*Tilt);
        Leg(p,1);
        Wing(p,false);
        p.Part(Head,HeadAt(C),Face*(Tilt+tiltHead),.91f);
        if (Charge>.05f) {
            var eye=HeadAt(C)+Local(13,-8).RotatedBy(Face*(Tilt+tiltHead));
            p.Shine(eye,new Color(251,194,90),Charge*.66f,13);
        }
    }
}
