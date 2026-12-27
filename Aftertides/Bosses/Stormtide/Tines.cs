using System;
using Terraria;
using Aftertides.Effects;
using Microsoft.Xna.Framework;
using static Aftertides.RimehartArt;
using static System.MathF;

namespace Aftertides;
internal sealed partial class Hoarfrost
{
    EffectInstance tineGlow;
    int glowingTine;
    void FreezeTip(int index,float size)
    {
        Release();
        glowingTine=index;
        tineGlow=StormStage.Fx("Stormtide/Crown",Bud(index),0,size);
    }
    protected override void Release()
    {
        tineGlow?.Stop();
        tineGlow=null;
    }
    float Airborne=>Act==Bound&&Time>Leap&&landed<0?1:0;
    float Breath=>Sin(Age*Tau/74);
    float Stride=>Math.Clamp(Abs(Speed.X)*.11f,0,1);
    float Wince=>Act==Buckle?Gate(0,9,38,70):0;
    float Wind=>Act switch{
        Run=>Ease(Go-36,Go-7),
        Kick=>1-Ease(3,23),
        Buckle=>1-Ease(29,67),
        Stampede=>Gate(Front-8,Front+3,Front+5,Front+26)*.38f,
        _=>0
    };
    float Rear=>Act==Stampede?Gate(Front-46,Front-18,Front-9,Front):0;
    int Back=>Phase==0?36:31;
    float Flick=>Act==Kick?Gate(Back-17,Back-5,Back+2,Back+20):0;
    float Retract=>Act==Cast?Gate(0,Shake-22,Shake-7,Shake+2)+
        (Phase>0?Gate(Shake+3,Shake+14,Shake+23,Shake+32):0):0;
    float Squat=>Act==Bound?(landed>=0?Gate(landed,landed+5,landed+7,landed+25):
        Gate(4,Leap-10,Leap-3,Leap+3)):0;
    float Thrust=>Act==Cast?Gate(Shake-7,Shake,Shake+2,Shake+13)+
        (Phase>0?Gate(Shake+23,Shake+30,Shake+32,Shake+43):0):0;
    float Nod=>.045f*Breath+.66f*Wind-.30f*Rear-.39f*Retract+.45f*Thrust+.08f*Wince;
    float Pitch=>.12f*Wind+.24f*Wince-.53f*Rear+.37f*Flick-.11f*Retract+
        .052f*Stride*Sin(Gait)+Airborne*Math.Clamp(Speed.Y*.024f,-.26f,.30f);
    Vector2 Chest=>C+Local(-14*Rear,1.62f*Breath+9*Wind+12*Wince+13*Squat-
        18*Rear-8*Flick+3.6f*Stride*Cos(Gait));
    Vector2 Saddle=>Chest+Local(-7,-31).RotatedBy(Pitch*Face);
    Vector2 Withers=>Chest+Local(32,-7).RotatedBy(Pitch*Face);
    Vector2 Head=>Withers+Local(33+19*Wind-8*Rear-13*Retract+12*Thrust,
        -39+45*Wind-5*Retract+15*Thrust+5*Wince+Breath*1.8f);
    Vector2 Brow=>Head+Local(6,-9).RotatedBy(Nod*Face);
    float TurnRack=>Face*(.032f*Breath+2.74f*Wind+-.39f*Wince+.52f*Thrust-.21f*Retract-.18f*Rear);
    Vector2 Flatten=>X(1-.21f*Wind,.99f-.30f*Wind);
    Vector2 Bud(int joint) {
        // Distances relative to the pivot on the base of each antler.
        var v=joint switch{
            0=>Local(-6,-31),1=>Local(-31,-46),2=>Local(-58,-59),_=>Local(-98,-60)
        };
        return Brow+(v*Flatten).RotatedBy(TurnRack);
    }
    Vector2 Root(bool front,bool far)=>Chest+Local((front?38:-40)+(far?-4:4),front?10:5).RotatedBy(Pitch*Face);
    Vector2 Hoof(bool front,bool far)
    {
        float stride=Stride;
        float h=Gait+(front?0:2.45f)+(far?2.38f:0);
        // A hoof plants under the shoulder, stays behind as the torso
        // overtakes it, then circles forward with the knee tucked up.
        float x=(front?40:-43)+(far?-13:9);
        float y=65-(far?3:0);
        var p=C+Local(x+stride*(26*Cos(h)-3),y-stride*(23*Max(0,-Sin(h))+1));
        if(Act==Run && front && !far && Time<Go) {
            float f=Gate(0,5,6,11)+Gate(Go-30,Go-26,Go-24,Go-19);
            p+=Local(12*f-17*(Gate(7,10,12,17)+Gate(Go-23,Go-19,Go-17,Go-10)),-19*f);
        }
        if(front) {
            var knee=Root(true,far)+Local(far?9:28,far?28:21);
            p=Mix(p,knee,Rear);
            p=Mix(p,Body.Bottom+Local(far?32:72,far?-6:-4),Wince);
            p=Mix(p,C+Local(far?42:72,y),Flick);
        } else {
            p=Mix(p,C+Local(far?-63:-26,y),Rear);
            var kick=Gate(Back-6,Back+1,Back+4,Back+14);
            p=Mix(p,Root(false,far)+Local(-14-kick*(far?39:58),35-kick*(far?39:48)),Flick);
            p=Mix(p,C+Local(far?-45:-70,y),Wince);
        }
        if(Airborne>0) {
            float extend=Unit(.48f+Speed.Y*.077f);
            var q=Root(front,far);
            p=front? q+Local((far?-4:22)+28*extend,22+28*extend):
                q+Local((far?-55:-44)+39*extend,23+16*extend);
        }
        return p;
    }
    void Leg(in StormPen b,bool front,bool far)
    {
        var root=Root(front,far);
        var hoof=Hoof(front,far);
        // A quiet hoof is nearly under its shoulder. Fold the cannon
        // only while it is off the ground, or while the chest is sinking.
        float flex=Max(Stride,Max(Airborne,Max(Rear,Max(Wind,Flick))));
        float link=(front?27.7f:31.7f)+flex*(front?4:3.8f);
        var elbow=StormMath.Elbow(root,hoof,link,link+1,front?-Face:Face);
        var shade=far ? new Color(121,146,195):Color.White;
        b.Bone(front?Fetlock:Hock,elbow,hoof,tint:shade);
        b.Bone(front?RimehartArt.Arm:Haunch,root,elbow,tint:shade);
    }
    protected override void Advance()
    {
        Gait=(Gait+Abs(Speed.X)/35)%Tau;
        Tilt=Pitch;
        // Antlers are still tilting during the wind-up. Move the source
        // with the same end joint that will emit a dart, after gait changes.
        if(tineGlow!=null) {
            if(tineGlow.IsAlive() && !Returning)tineGlow.SetPosition(Bud(glowingTine)+Speed);
            else Release();
        }
        if(Age<=0||Returning)return;
        if(Stride>.55f && Land) {
            beat+=Abs(Speed.X);
            if(beat>=75) {
                beat-=75;
                var p=Hoof(beat%2<1,false);
                StormStage.Play("Stormtide/Paw",p,.42f);
                if(!Glass.Quiet)StormStage.Fx("Stormtide/Hoof",p,0,.31f,mirror:-Face);
            }
        }
    }
    protected override void Paint(StormPen b)
    {
        Leg(b,true,true);
        Leg(b,false,true);
        b.Part(RimehartArt.Chest,Chest,Pitch*Face);
        Leg(b,false,false);
        Leg(b,true,false);
        b.Bone(Ruff,Withers,Head);
        b.Part(Skull,Head,Nod*Face);
        b.Part(Crown,Brow,TurnRack,stretch:Flatten,tint:Color.Lerp(Color.White,new Color(110,133,171),Wince));
        if(Age<1||Returning)return;
        var cold=new Color(173,250,255);
        var flash=new Color(255,245,194);
        Vector2 tip=Bud(3)-b.Camera;
        switch(Act) {
            case Run:
                if(Time<Go)StormCue.DrawIn(b.Batch,tip,Local(1,0),20,Sleet,Charge);
                if(Time>Go-29) {
                    float raised=Ease(Go-29,Go-16);
                    float pulse=.63f+.22f*Cos(.32f*(Time-Go+4));
                    var anchor=Saddle+Local(-2,9);
                    var cap=anchor-b.Camera;
                    StormCue.Glow(b.Batch,cap,Face*Pitch,77,34,Sleet,pulse*raised*Glass.Flash);
                    var size=X(raised*1.21f,raised*1.35f);
                    b.Part(IcePlate,anchor,Face*(Pitch-.04f),stretch:size);
                    StormCue.Glow(b.Batch,cap-X(0,4),Face*Pitch,48,9,cold,.47f*raised);
                    if(!charging)StormCue.Incandesce(b.Batch,cap+Local(4,-3),flash,Gate(Go-13,Go-7,Go-5,Go),13);
                    if(charging)StormCue.Incandesce(b.Batch,tip,Sleet,.92f,15);
                }
                break;
            case Cast:
                for(int i=1;i<4;i++)StormCue.Incandesce(b.Batch,Bud(i)-b.Camera,Sleet,Charge,20);
                break;
            case Stampede:
            case Kick:
                for(int j=0;j<2;j++)StormCue.Incandesce(b.Batch,Hoof(Act==Stampede,j==0)-b.Camera,Sleet,Charge,21);
                break;
            case Bound:
                if(Time<Leap)StormCue.DrawIn(b.Batch,Hoof(false,false)-b.Camera,Local(1,-.6f),20,cold,Charge);
                break;
            case Buckle:
                if(Time<60)StormCue.Glow(b.Batch,Saddle+X(0,9)-b.Camera,Pitch*Face,52,20,flash,Wince*.42f);
                break;
        }
    }
}
