using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using A=Aftertides.SunScarabArt;
namespace Aftertides;
internal sealed partial class HighNoon
{
    Vector2 PartAt(float x,float y)=>C+Local(x,y).RotatedBy(Tilt*Face);
    Vector2 WingHinge=>PartAt(14,-14);
    Vector2 Forehead=>Neck+Local(-A.Head.Pin.X*A.Head.Size.X,A.Head.Pin.Y*A.Head.Size.Y).RotatedBy(Nod);
    Vector2 Neck=>PartAt(43+3*clench,6-5*clench);
    Vector2 Jaw=>Neck+Local(26,5).RotatedBy(Nod);
    Vector2 SolarPin=>WingHinge+Local(-19,-10-31*shell).RotatedBy(Tilt*Face);
    Vector2 HornSeat=>Neck+Local(45,-34).RotatedBy(Nod);
    Vector2 Tail=>PartAt(-45,14);
    float Nod=>Face*(Tilt+.036f*Sin(Gait*.8f)+clench*.45f);
    float Carried=>Act==Eclipse?Gate(3,repeat==0?24:12,At-1,At+6) :
        Act==Pitch?Gate(4,Toss-22,Toss-1,Toss):0;
    protected override void Advance()
    {
        tip=Forehead+Speed;
        Gait=(Gait+.13f)%Tau;
        wing=(wing+.62f+Speed.Length()*.032f+Charge*.15f)%Tau;
        drift=Mix(drift,UnitVector(Speed)*Min(12,Speed.Length()),.162f);
        tiltSun=(tiltSun+.067f+.078f*Charge)%Tau;
        if(Age<=0)return;
        float open=Act switch {
            Eclipse=>.29f+.68f*Gate(0,repeat==0?Lift-7:13,repeat==0?Lift+12:17,Lock-14)
                    -.26f*Gate(Lock-18,Lock-4,At+4,At+19)
                    +(hidden?.62f*Gate(At,At+11,At+31,At+56):0),
            Gore=>.34f-.32f*Gate(Stab-26,Stab-8,Upturn+6,Upturn+26),
            Strafe=>.3f+.48f*Gate(0,FanStart-14,FanStart+43,FanStart+69),
            Pitch=>.4f+.28f*Gate(0,27,Toss-28,Toss),
            _=>.24f
        };
        shell+=(open-shell)*.35f;
        float wind=Act switch {
            Gore=>Gate(Stab-24,Stab-4,Upturn-2,Upturn+4)-
                  .66f*Gate(Upturn-2,Upturn+4,Upturn+14,Upturn+27),
            Pitch=>-.48f*Gate(0,24,Toss-29,Toss-15)+.81f*Gate(Toss-23,Toss-9,Toss-2,Toss+8),
            _=>-.27f*shell
        };
        clench+=(wind-clench)*.46f;
    }
    internal override bool Limb(int part,out Vector2 a,out Vector2 b,out float r)
    {
        a=Neck;b=Forehead;r=13;
        if(Act!=Gore)return false;
        if(Time>=Upturn) a=tip;
        return true;
    }
    void Feet(StormPen p,bool near)
    {
        var tint=near?Color.White:new Color(141,124,157);
        for(int i=0;i<3;i++) {
            float u=i-1;
            float phase=Gait+(near?0:1.87f)+1.28f*i;
            var hip=PartAt(29*u-(near?0:5),15);
            Vector2 knee=hip+Local(18*u-12*(1-shell)+6*Cos(phase),10+9*Sin(phase)+u*7).RotatedBy(Tilt*Face);
            var foot=knee+Local(-8+23*u+6*Sin(phase-.8f),25+6*u+6*Sin(phase)).RotatedBy(Tilt*Face)-drift;
            float folded=Act==Gore?Gate(Stab-19,Stab-4,Upturn,Upturn+24):0;
            if(Act==Eclipse && hidden)folded=.71f*Gate(At,At+5,At+27,At+45);
            knee=Mix(knee,hip+Local(-17,13),folded);
            foot=Mix(foot,hip+Local(-49+4*u,15+4*u),folded);
            p.Bone(A.Upper,hip,knee,tint:tint);
            p.Bone(A.Foot,knee,foot,tint:tint);
        }
    }
    void Wings(StormPen p,bool near)
    {
        var root=WingHinge+Local(near?1:10,near?0:-6);
        float beat=wing+(near?0:.43f);
        float back=near?.88f:1.01f;
        float wave=Sin(beat);
        float beatAngle=.27f+.73f*(wave*.5f+.5f);
        float flutter=EaseWings();
        float pitch=(Tilt+back*(shell*1.04f+beatAngle*.54f*flutter))*Face;
        if(shell>.08f) {
            p.Part(A.Fan,root,pitch,near?1.03f:.94f,
                  stretch:X(1,.54f+.46f*Abs(Cos(beat))),opacity:Unit((shell-.08f)*4)*.82f);
        }
        p.Part(A.Elytron,root,(Tilt+.84f*shell*back+(near?0:.27f))*Face,
            near?1:.91f,tint:near?Color.White:new Color(164,144,167));
    }
    float EaseWings()=>1-.71f*overheat;
    internal override void Protect(Vector2 camera)
    {
        base.Protect(camera);
        if(Act==Eclipse && Time>=Lock && Time<=At && !Returning)
            CuePocket.Eye(foot-camera,31,.86f);
    }
    void Day(StormPen p)
    {
        if(Age<=0 || Returning || Carried<.02f)return;
        int lift=repeat==0?Lift:14;
        var sun=Act==Pitch ? HornSeat : Time<lift?SolarPin:globe;
        float k=Carried;
        float angle=tiltSun*Face;
        var head=sun-p.Camera;
        float warm=Act==Eclipse && Time>=Lock?1.26f:1;
        p.Part(A.Cinder,sun,angle,k*warm);
        float fire=.51f+.18f*Cos(tiltSun*2)+.24f*Charge;
        StormCue.Incandesce(p.Batch,head,Quartz,k*fire,31*warm);
        StormCue.Glow(p.Batch,head,0,k*103,k*88,Gold,fire*.61f*Glass.Flash);
        if(Act==Eclipse && Time>=Lock-24 && Time<Lock && Abs(globe.X-C.X)<=62 && globe.Y<C.Y-45) {
            var spot=new Vector2(globe.X,C.Y-24)-p.Camera;
            StormCue.Incandesce(p.Batch,spot,new Color(127,197,255),.63f,27);
        }
        if(Act==Eclipse && Time>=Lock && Time<At) {
            float f=Rise(Lock,At);
            StormCue.Descend(p.Batch,head,foot-p.Camera,24,Gold,f);
            if(hidden) {
                StormCue.Incandesce(p.Batch,foot-p.Camera,new Color(127,197,255),.6f+.4f*f,41);
            } else {
                var end=foot-p.Camera;
                if(foot.Y-globe.Y<849.95f) StormCue.Settle(p.Batch,end,25,Gold,f);
            }
        }
    }
    protected override void Paint(StormPen p)
    {
        Feet(p,false);
        Wings(p,false);
        p.Part(A.Torso,C,Tilt*Face);
        Feet(p,true);
        p.Part(A.Head,Neck,Nod);
        p.Part(A.Mandible,Jaw,Nod+Face*(.17f+.32f*Charge+.16f*Sin(Gait)),.81f);
        Wings(p,true);
        var eye=Neck+Local(26,-9).RotatedBy(Nod)-p.Camera;
        StormCue.Incandesce(p.Batch,eye,Hot,.49f+.37f*Charge,14);
        if(Age>0 && !Returning) {
            Day(p);
            if(Act==Gore && Charge>.04f)
                StormCue.DrawIn(p.Batch,Forehead-p.Camera,Aim,27,Gold,Charge);
            if(Act==Strafe)StormCue.Incandesce(p.Batch,Tail-p.Camera,Hot,.32f+.55f*Charge,34);
            if(overheat>.04f)
                StormCue.Glow(p.Batch,C-p.Camera,Tilt*Face,145,91,Hot,.75f*overheat*Glass.Flash);
        }
    }
}
