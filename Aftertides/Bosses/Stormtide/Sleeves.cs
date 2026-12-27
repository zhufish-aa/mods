using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.KilnMothArt;

namespace Aftertides;

internal sealed partial class KilnMistress
{
    float drape,bob,incline,flap;
    protected override void Advance()
    {
        Gait+=.104f+Min(.048f,Speed.Length()*.0028f);
        kick*=.75f;spasm*=.86f;
        Tilt+=(Math.Clamp(Speed.X*.014f,-.22f,.22f)-Tilt)*.17f;
        float nod=Atan2(D.Y,Max(20,Abs(D.X)));
        incline+=(Math.Clamp(nod-.43f,-.47f,.33f)*.39f-incline)*.16f;
        drape+=(.19f*Sin(Gait-.94f)+.09f*Speed.Y-.73f*kick-drape)*.18f;
        var pressure=Age>0&&Act==Press?Gate(6,33,47,55):0;
        flap+=(.5f+.44f*Sin(Gait)-flap)*.34f;
        bob=4.3f*Cos(Gait)-8*pressure+4*kick;
    }
    Vector2 Bust=>C+X(0,bob-5);
    Vector2 Wear(Vector2 p)=>Bust+p.RotatedBy(Tilt);
    Vector2 Shoulder(int s)=>Wear(X(s*13,-2));
    Vector2 Gesture(int s)
    {
        Vector2 idle=X(s*(41+6*Sin(Gait-.7f)),33+3*Cos(Gait*.8f+1.3f*s)+drape*3);
        Vector2 q=idle;
        if(Age>0 && !Returning) {
            switch(Act) {
                case Duet: case Procession:
                    int start=FireHand(s),tap=HandDrop(s);
                    q=Mix(q,X(69*s,-24),Gate(start-16,start-2,start,start+14));
                    q=Mix(q,X(68*s,26),Gate(start,start+8,start+18,start+29));
                    if(!Reflected(s)) {
                        q=Mix(q,X(42*s,-59),Gate(tap-32,tap-15,tap-6,tap+2));
                        q=Mix(q,X(s*63,39),Gate(tap-5,tap+1,tap+7,tap+23));
                    }
                    break;
                case Needles:
                    for(int i=0;i<(Phase==0?2:3);i++) {
                        int fire=Shuttle+i*Midbeat;
                        if(s!=((i&1)==0?baton:-baton))continue;
                        q=Mix(q,X(46*s,-51),Gate(fire-32,fire-19,fire-8,fire+1));
                        q=Mix(q,X(74*s,9+4*i),Gate(fire-8,fire-1,fire+4,fire+18));
                    }
                    break;
                case Press:
                    q=Mix(q,X(s*50,-51),Gate(StampAt-42,StampAt-19,StampAt-7,StampAt+1));
                    q=Mix(q,X(s*27,59),Gate(StampAt-6,StampAt+1,StampAt+13,StampAt+28));
                    if(s==-baton&&Phase>0)q=Mix(q,X(s*69,21),Gate(StampAt+2,StampAt+11,StampAt+19,StampAt+35));
                    break;
            }
        }
        return Mix(q,X(s*72,7),spasm);
    }
    Vector2 Finger(int s)=>Wear(Gesture(s));
    void Sleeve(StormPen pen,int s)
    {
        Vector2 start=Shoulder(s),tip=Finger(s);
        Vector2 joint=StormMath.Elbow(start,tip,22,43,s);
        pen.Bone(KilnMothArt.Arm,start,joint,s);
        pen.Bone(Glove,joint,tip,s,null,1+.20f*Signal(s));
        if (Charge>.06f) {
            bool lit=Act switch {
                Duet or Procession=>!Reflected(s)&&Time>=HandDrop(s)-27&&Time<=HandDrop(s),
                Needles=>Time>=Shuttle-21&&s==(((Math.Max(0,Time-Shuttle+Midbeat-22)/Midbeat)&1)==0?baton:-baton),
                _=>true
            };
            if(lit) StormCue.Incandesce(pen.Batch,tip-pen.Camera,Act==Press?Ivory:Heart,Charge,16);
        }
    }
    float Signal(int s)
    {
        if(Age<0 || Returning)return 0;
        if(Act is Duet or Procession) {
            int stamp=HandDrop(s),call=FireHand(s);
            return Max(Gate(call-19,call-8,call+6,call+21),
                Reflected(s)?0:Gate(stamp-34,stamp-19,stamp-1,stamp+17));
        }
        if(Act==Press)return Gate(StampAt-39,StampAt-23,StampAt-1,StampAt+19);
        int t=Shuttle+(s==baton?0:Midbeat);
        return Max(Gate(t-30,t-16,t+2,t+18),s==baton&&Phase>0?
            Gate(t+2*Midbeat-30,t+2*Midbeat-16,t+2*Midbeat+2,t+2*Midbeat+18):0);
    }
    void Wing(StormPen pen,int s)
    {
        float longStroke=Age>0 && Act==Press ? Gate(15,38,StampAt-4,StampAt+6):0;
        float up=flap*.48f+.39f*longStroke-.21f*kick+.14f*spasm;
        var pos=Wear(X(8*s,-2));
        float signal=Signal(s);
        float t=(1-.31f*flap+.18f*kick)*(1-.24f*signal);
        var shadow=Color.Lerp(Color.White,new Color(98,116,184),signal*.74f);
        pen.Part(Bower,pos+X(s,6),Tilt+s*(.24f+.22f*Cos(Gait-.4f)-.14f*spasm),
            1,s,Color.Lerp(new Color(202,212,251),new Color(91,120,196),signal),X(t,1-.16f*flap));
        pen.Part(EyeWing,pos,Tilt+s*(.37f-up+(.42f+longStroke*.39f)*signal),
            1,s,shadow,X((1.08f-.31f*flap)*(1-.25f*signal),(1-.22f*(1-flap))*(1-.6f*signal)));
    }
    protected override void Paint(StormPen pen)
    {
        Wing(pen,-1);Wing(pen,1);
        pen.Part(Dress,Bust,Tilt+.12f*drape,1,-1);
        Sleeve(pen,-1);
        Sleeve(pen,1);
        pen.Part(Crown,Wear(X(Face*2,-8)),Tilt+incline*Face+.25f*spasm*Face,1,-1);
        if(interrupted>0) {
            var at=Wear(X(0,0));
            pen.Shine(at,Heart,.74f,25);
            StormCue.Incandesce(pen.Batch,at-pen.Camera,Heart,.72f,12);
        }
    }
}
