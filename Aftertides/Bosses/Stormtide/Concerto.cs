using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Aftertides.Effects;
using static System.MathF;
namespace Aftertides;

internal sealed partial class Maestro
{
    const int LiftStick=38;
    int Beats=>Act==Tutti?4:(Reprieve?1:2);
    int Tempo=>Act==Tutti?48:63;
    int Measure=>Math.Clamp((Time-8)/Tempo,0,Beats-1);
    int Downbeat=>8+Measure*Tempo+LiftStick;
    int Solo=>Measure%2==0?Hand:-Hand;
    bool Chord=>Act==Tutti && Measure==Beats-1;
    bool Playing(int s)=>s==Solo || Chord && !Reprieve;
    float BatonLift(int s)=>Playing(s)?Gate(Downbeat-33,Downbeat-13,Downbeat-6,Downbeat+1):0;
    float BatonCut(int s)=>Playing(s)?Gate(Downbeat-7,Downbeat,Downbeat+4,Downbeat+16):0;
    void ConductChoir()
    {
        // The side of the raised baton is the side that will answer.
        // A sustained horizontal run brings the nearer bank forward.
        int t=Time-Downbeat;
        if(t< -8)GlideAt(X(-Hand*101,-226),42,.21f);
        else Brake(.85f);
        if(t==-LiftStick) {
            hand=Solo;
            // Anchor the low register just above the deck. A descending
            // player cannot send either a bank or the gap below the floor.
            var centre=Estimate(LiftStick+18,521,.16f);
            float deck=StormMath.FloorAt(P.X,P.Y,0,386);
            if(float.IsFinite(deck))centre.Y=Min(centre.Y,deck-(Chord?316:98));
            Commit(centre);
            if(Host)for(int s=-1;s<=1;s+=2) {
                if(!Playing(s))continue;
                float distance=Running && s==RunTo?416:476;
                float interval=Chord?s*207:(Measure==0?0:Measure%2==1?-132:41);
                var socket=Mark+X(s*distance,interval);
                ChoirBank.Raise(Lord,socket,s,LiftStick,Chord);
            }
            StormStage.Play("Stormtide/StackOpen",C,.82f);
        }
        Prime(Max(BatonLift(1),BatonLift(-1)));
        if(t==0)Speed+=X(Chord?0:-6*Solo,10);
        if(t==-11)StormStage.Play("Stormtide/Key",C,.71f);
        if(t>=53)Open(1.48f);
        if(t>=91)Begin(Stop);
    }
    void StrikeBeat()
    {
        if(Time!=Downbeat)return;
        for(int s=-1;s<=1;s+=2) {
            if(!Playing(s))continue;
            var tip=StickTip(s,C+Speed);
            StormStage.Fx("Stormtide/Carillon",tip,PI/2,2.1f);
            StormStage.Fx("Stormtide/Sforzando",tip,s>0?0:PI,1.6f);
            // At the cadence leave the middle unoccupied. The two
            // travelling fronts, not a hidden shot, define the passage.
            if(Chord)continue;
            int n=5+Mode;
            for(int j=-n;j<=n;j++) {
                if(Abs(j)<2)continue;
                var angle=j*1.32f/n;
                var v=X(Sin(angle),Cos(angle));
                StormRound.Fire(Lord,s<0?StormAmmo.Reed:StormAmmo.Ruby,tip,v*(9.7f+.38f*Mode),8,91);
            }
        }
        StormStage.Play("Stormtide/Stroke",C,.87f);
    }
}

public sealed class ChoirBank : ConcertHazard
{
    const int Travel=54;
    int Side=>Math.Sign(Kind);
    bool Chord=>Abs(Kind)>1;
    Vector2 Axis=>-Side*Vector2.UnitX;
    Color Hue=>Side>0?Maestro.Carmine:Maestro.Ivory;
    float Heading=>Side>0?PI:0;
    EffectInstance brass,wave;
    protected override bool Live=>Frame>=0 && Frame<Travel;
    internal static void Raise(TideLord lord,Vector2 at,int side,int lead,bool chord)
        =>Spawn<ChoirBank>(lord,at,Vector2.Zero,side*(chord?2:1),1.19f,lead,Travel+8,15);
    // The pressure face travels as a bowed sheet, not as a straight
    // line through the tips. Match the eight spans of Cantus in the mesh.
    Vector2 Point(int i)
    {
        float f=i*.25f;
        return Here-Axis*(43*f*f)+Vector2.UnitY*(f*122);
    }
    protected override void Step()
    {
        Here=Origin+Axis*(Math.Clamp(Frame,0,Travel-1)*22);
        int age=Frame+Warning;
        if(Frame==-12)StormStage.Play("Stormtide/PressKey",Origin,.66f);
        if(Frame==0) {
            StormStage.Hit("Stormtide/Vent",Chord?"Stormtide/Cannonade":Side>0?"Stormtide/Forte":"Stormtide/StackAttack",
                Origin,Axis,1.92f,Chord?1.8f:2.3f,Chord?.65f:.9f);
            for(int s=-1;s<=1;s+=2)
                StormStage.Fx("Stormtide/Tongue",Origin-Axis*49+Vector2.UnitY*(s*89),Heading,1.81f);
        }
        if(!StormStage.Presents)return;
        if(Frame<21) {
            float q=Ease((age+1)/19f)*(1-Ease((Frame-7)/14f));
            float recoil=Frame>=0?24*Sin(PI*Ease(Frame/17f)):0;
            var at=Origin-Axis*(recoil+(1-q)*113);
            Show(ref brass,"Choir",age,32,at,Heading,q*1.26f,q*1.15f,Color.White,Projectile.identity,EffectRenderLayer.BehindNPCs);
        } else { brass?.Stop();brass=null; }
        if(Frame>=0)
            Show(ref wave,"Cantus",Frame,20,Here,Heading,1,1,
                Color.Lerp(Hue,Color.White,.24f)*(1-Ease((Frame-Travel+1)/8f)),Projectile.identity);
    }
    internal override bool Hits(Vector2 p,Vector2 h)
    {
        for(int k=-4;k<4;k++)
            if(StormMath.Test(p,h,Point(k),Point(k+1),Radius))return true;
        return false;
    }
    internal override void Protect(Vector2 camera)
    {
        if(Live)CuePocket.Guard(Point(-4)-camera,Point(4)-camera,Radius+37,.9f);
    }
    protected override void Render(SpriteBatch b,Vector2 cam)
    {
        if(Frame<0) {
            float q=Ease((Frame+Warning)/Warning);
            if(brass?.IsAlive()!=true) {
                var pen=new StormPen(b,cam,13,Side,1,Color.White);
                for(int i=-2;i<=2;i++)
                    pen.Part(FugueArt.Organ,Origin-Axis*(40+Abs(i)*18)+Vector2.UnitY*(54*i),Heading+PI/2,1.23f);
            }
            for(int k=-4;k<=4;k+=2) {
                var at=Point(k)-cam;
                StormCue.DrawIn(b,at,Axis,38,Hue,q);
                StormCue.Glow(b,at,Heading,90,64,Hue,q*.5f);
            }
            Tell(b,Origin-cam,Axis,785,Hue,q,45);
        } else if(Live && wave?.IsAlive()!=true) {
            for(int k=-4;k<4;k++)Solid(b,Point(k)-cam,Point(k+1)-cam,Radius,Maestro.Bronze,Hue);
        }
    }
    protected override void Finish(){brass?.Stop();wave?.Stop();}
}
