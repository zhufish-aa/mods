using System;
using Microsoft.Xna.Framework;
using Terraria;
using Aftertides.Effects;
using static System.MathF;
using A=Aftertides.WellIrisArt;

namespace Aftertides;

internal sealed partial class SoundingGlass
{
    Vector2 Pupil=>C+sight.RotatedBy(pitch);
    Vector2 Hinge(int side)=>C+X(65*side,4).RotatedBy(pitch);
    float Wing(int side)=>pitch+side*(flutter+bias*side);
    Vector2 Tip(int side)=>Hinge(side)+X(-A.Fan.Pin.X*side*A.Fan.Size.X,A.Fan.Pin.Y*A.Fan.Size.Y).RotatedBy(Wing(side));
    EffectInstance reflected,slip;
    protected override void Release()
    {
        reflected?.Stop();slip?.Stop();
        reflected=slip=null;
    }
    protected override void Advance()
    {
        Gait=(Gait+.094f+.002f*Speed.Length())%Tau;
        // Draw pressure on the advancing shell. The fighter accelerates
        // nonlinearly and never moves parallel to a fixed launch vector.
        if(Age>0 && !Returning && Act==Plunge && Time>=Launch && Time<Launch+span) {
            slip??=StormStage.Emit("Stormtide/Drift",C+Speed,EffectRenderLayer.BehindNPCs,7,Body.whoAmI);
            float extension=Math.Clamp(Speed.Length()/22,.55f,1.38f);
            slip?.SetPosition(C+Speed).SetRotation(Speed.ToRotation()).SetScale(new Vector3(extension,1,1));
        } else if(slip!=null) {
            slip.Stop();
            slip=null;
        }
        var follow=P;
        float yaw=Math.Clamp(.009f*Speed.X,-.23f,.23f);
        float shut=.97f;
        float tuck=(Form==1?-.23f:Form==2?.37f:.085f)+.198f*Sin(Gait+.8f),uneven=0,focal=.036f;
        if(Age>0 && !Returning) {
            switch(Act) {
                case Mirror:
                    int elapsed=Time-Blink;
                    float tension=Gate(Blink-45,Blink-15,Blink+1,Blink+15);
                    if(Time>=Reveal)follow=elapsed<2 || won!=0?still:Mark;
                    tuck+=.89f*tension;
                    yaw-=.17f*markSide*tension;
                    focal+=.56f*Gate(Blink-34,Blink-6,Blink,Blink+10);
                    shut=1-Gate(Blink-11,Blink,Blink+6,Blink+15);
                    if(won!=0) {
                        float impact=Gate(Blink+Rebound-2,Blink+Rebound+2,Blink+Rebound+13,Blink+Rebound+53);
                        shut+=.19f*impact;
                        tuck+=.42f*impact;
                        focal-=.12f*impact;
                        yaw+=markSide*impact*(.26f+.13f*Sin(elapsed*.52f));
                        if(elapsed<Rebound && elapsed>=0) {
                            float u=Unit((elapsed+1f)/Rebound);
                            light=Mix(still,Pupil+Speed,.42f*u+.58f*u*u);
                            if(reflected==null)
                                reflected=StormStage.Emit("Stormtide/Return",light,EffectRenderLayer.FrontProjectiles,9,Body.whoAmI);
                            reflected?.SetPosition(light).SetRotation(UnitVector(Pupil-still).ToRotation());
                        } else Release();
                    }
                    break;
                case Plunge:
                    int last=Launch+(span==0?20:span);
                    float high=Gate(Launch-37,Launch-14,Launch-4,Launch+6);
                    float fold=Gate(Launch-10,Launch+1,last-2,last+3);
                    if(Time>=Lock)follow=Mark;
                    shut=.93f-.92f*Gate(Launch-9,Launch-2,last+4,last+15);
                    tuck+=-1.22f*high-1.47f*fold+.78f*Gate(last-4,last+3,last+6,last+18);
                    yaw+=.21f*Aim.X*fold;
                    focal+=.42f*high;
                    break;
                case Volley:
                    float effort=0;
                    shut=.72f;
                    for(int i=0;i<Rank;i++) {
                        int frame=Shot+i*Interval;
                        int lead=((i+cycle)%2==0?1:-1)*cross;
                        float wind=Gate(frame-18,frame-6,frame-1,frame+6);
                        float spring=Gate(frame-1,frame+6,frame+8,frame+15);
                        effort+=wind;
                        uneven+=lead*(-.93f*wind+.68f*spring);
                        yaw-=lead*(.18f*wind-.16f*spring);
                        shut+=.36f*wind-.55f*spring;
                        if(Time>=frame-14 && Time<frame+6)follow=Mark;
                    }
                    focal=.25f*effort;
                    tuck+=.28f;
                    break;
                case Ford: case Strait:
                    follow=lure;
                    float bank=Act==Ford?Math.Clamp(Speed.X*.027f,-.61f,.61f):cross*.32f;
                    uneven+=bank;
                    yaw+=bank*.48f;
                    tuck+=.74f*Charge-.31f;
                    shut=.93f-.81f*Charge*Charge;
                    focal=.47f*Charge;
                    break;
                case Spectrum: case Eclipse:
                    float curl=Gate(FocusBeat+3,FocusBeat+14,FocusBeat+41,FocusBeat+52);
                    tuck+=1.04f*curl-.84f*Gate(FocusBeat+48,FocusBeat+54,FocusBeat+66,FocusBeat+81);
                    shut=1-.96f*Gate(FocusBeat+8,FocusBeat+16,FocusBeat+21,FocusBeat+32);
                    if(LidTime>=16)follow=Mark;
                    focal=.55f*curl;
                    break;
                case Cistern:
                    if(Time>=12)follow=lure;
                    float cadence=Cos((Time-Torrent)*PI/(24-Phase*3));
                    tuck+=cadence*.8f*Charge;
                    pitch*=.8f;
                    shut=.68f+.37f*Charge*Abs(cadence);
                    focal=.39f*Charge;
                    break;
            }
        } else {
            float rest=.5f+.5f*Sin(Gait);
            shut=.81f+.19f*rest;
            if(Age<0 && Age> -25 && Time==Age)shut*=Ease(-14,-3);
        }
        gape+=.61f*(shut-gape);
        bias+=.54f*(uneven-bias);
        flutter+=.42f*(tuck-flutter);
        pitch+=.37f*(yaw-pitch);
        squint+=.47f*(focal-squint);
        var look=UnitVector(follow-C).RotatedBy(-pitch);
        sight=Mix(sight,X(look.X*19,look.Y*6.9f)*Unit(gape*1.4f),.39f);
    }
    internal override void Protect(Vector2 camera)
    {
        base.Protect(camera);
        if(Act==Mirror && won==0 && Time>=Reveal && Time<Blink)
            CuePocket.Eye(still-camera,49,.94f);
        if(Act==Plunge && Time>=Lock && Time<Launch)
            CuePocket.Eye(Mark-camera,58,.91f);
    }
    protected override void Paint(StormPen p)
    {
        var camera=p.Camera;
        for(int side=-1;side<=1;side+=2)
            p.Part(A.Fan,Hinge(side),Wing(side),face:side);
        p.Part(A.Socket,C,pitch,face:-1);
        if(gape>.035f) {
            p.Shine(Pupil,Ice,.45f+.18f*Charge,26);
            p.Part(A.Iris,Pupil,pitch,face:-1,stretch:X((1-squint)*Min(1.04f,gape+.25f),Min(1.03f,.28f+.75f*gape)));
        }
        // The gold lips travel in from the two actual shell valves.
        // Close above the iris. Occlusion, not a fade, produces the blink.
        float opening=25*gape-2.6f;
        var travel=X(0,opening).RotatedBy(pitch);
        p.Part(A.Lid,C-travel,pitch,face:-1);
        p.Part(A.Valve,C+travel*.96f,pitch,face:-1);
        if(Age<=0 || Returning)return;
        if(Act==Mirror) {
            if(won>0 && Time>=Blink && Time<Blink+Rebound && reflected?.IsAlive()!=true)
                StormCue.Incandesce(p.Batch,light-camera,Ice,1,31);
            if(Time>=Blink+Rebound && won>0 && Exposure>1)p.Shine(Pupil,Ice,.5f,42);
            if(won==0 && Time>=Blink+6 && Time<Blink+19)
                StormCue.DrawIn(p.Batch,Pupil-camera,Aim,35,Ice,Charge);
        }
        if(Act==Plunge && Time>=Lock && Time<Launch) {
            if(floor)StormCue.Pool(p.Batch,Mark-camera+X(0,48),54,Lilac,Charge);
            else StormCue.Incandesce(p.Batch,Mark-camera,Lilac,Charge,21);
            p.Shine(C+Aim*32,Lilac,.59f*Charge,36);
        }
        if(Act==Volley)for(int j=0;j<Rank;j++) {
            int d=Shot+j*Interval-Time;
            if(d>14 || d<=0)continue;
            int hand=((j+cycle)%2==0?1:-1)*cross;
            var from=Tip(hand);
            StormCue.DrawIn(p.Batch,from-camera,UnitVector(Mark-from),38,
                j+1==Rank ? Ice:Lilac,Charge);
        }
    }
}
