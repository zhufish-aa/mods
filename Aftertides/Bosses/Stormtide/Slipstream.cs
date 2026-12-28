using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Aftertides.Effects;
using static System.MathF;
namespace Aftertides;

internal sealed partial class SecondHand
{
    const int RunUp=43, PulseGap=71;
    int PassCount=>Act==Rewind?(Reprieve?2:3):1;
    int PassIndex=>Math.Min(PassCount-1,Time/PulseGap);
    int Offset=>Time-PassIndex*PulseGap;
    int EchoAt=>RunUp+(PassCount-1)*PulseGap+52;
    float Bend=>(PassIndex%2==0?1:-1)*Face*86;
    void Slipstream()
    {
        // Bank, lock a bow-shaped cut, pull up. Each reverse attack owns
        // that same stroke in world space, including its acceleration.
        int t=Offset;
        if(t<18) {
            Look(45);
            GlideAt(X(-Face*450,PassIndex%2==0?-197:128),53,.32f);
            if(t==4)StormStage.Play("Stormtide/CatchAir",C,.7f);
        } else if(t<RunUp) {
            if(t==18) {
                Commit(Estimate(34,620,.72f));
                Aim=UnitVector(Mark-C);
                Face=Aim.X<0?-1:1;
                StormStage.Play("Stormtide/GlassTick",C,.88f);
            }
            Brake(.62f);
            Prime(Ease(PassIndex*PulseGap+18,PassIndex*PulseGap+40));
        } else if(t<RunUp+WakeMemory.Length) {
            int frame=t-RunUp;
            if(frame==0) {
                from=C;
                other=C+Aim*Math.Clamp(Vector2.Dot(Mark-C,Aim)+339,560,1050);
                int wait=EchoAt-Time+(PassCount-1-PassIndex)*29;
                WakeMemory.Store(Lord,from,other,Bend,wait);
                StormStage.Hit("Stormtide/Outrush","Stormtide/SurgeIn",Jaw,Aim,1.58f,3.2f);
                Sync();
            }
            Speed=WakeMemory.At(from,other,Bend,frame+1)-C;
            Aim=UnitVector(Speed);
            Arm();
            if(frame is 3 or 7 or 16 or 20) {
                var cross=X(-Aim.Y,Aim.X);
                for(int s=-1;s<=1;s+=2)
                    TimeGrain.Release(Lord,C+Speed,cross*(s*10.8f)+Aim*1.1f,23,11);
            }
        } else {
            if(t==RunUp+WakeMemory.Length) {
                StormStage.Hit("Stormtide/Hibernate","Stormtide/Standstill",C,Aim,1.53f,1.69f);
                Speed*=.1f;
            }
            if(t<RunUp+30)Brake(.76f);
            else {
                GlideAt(X(FarSide*346,-215),42,.23f);
                Look(70);
            }
            int post=Time-EchoAt-(PassCount-1)*29;
            if(post>=WakeMemory.Length)Open(Reprieve?1.68f:1.41f);
            if(post>=WakeMemory.Length+35)Begin(Barb);
        }
    }
}

public sealed class WakeMemory : ConcertHazard
{
    internal const int Length=23;
    Vector2 finish;
    float bend;
    EffectInstance echo;
    static Vector2 Normal(Vector2 delta)=>new Vector2(-delta.Y,delta.X).SafeNormalize(Vector2.UnitY);
    internal static Vector2 At(Vector2 a,Vector2 b,float bow,int i)
    {
        float q=i/(float)Length;
        q=q*(.71f+.29f*q*(3-2*q));
        return Vector2.Lerp(a,b,q)+Normal(b-a)*(4*q*(1-q)*bow);
    }
    internal static void Store(TideLord lord,Vector2 a,Vector2 b,float bow,int wait)
    {
        var p=Spawn<WakeMemory>(lord,a,Vector2.Zero,0,1.18f,wait,Length+8,27);
        if(p==null)return;
        p.finish=b;p.bend=bow;
    }
    protected override void Pack(BinaryWriter w){w.Write(finish.X);w.Write(finish.Y);w.Write(bend);}
    protected override void Unpack(BinaryReader r){finish=new(r.ReadSingle(),r.ReadSingle());bend=r.ReadSingle();}
    Vector2 At(int i)=>At(Origin,finish,bend,Math.Clamp(i,0,Length));
    protected override bool Live=>Frame>=0 && Frame<Length;
    Vector2 Heading(int i)=>(At(i-1)-At(i)).SafeNormalize(Vector2.UnitX);
    Vector2 Tail=>At(Length-Frame)-Heading(Length-Frame)*45;
    Vector2 Nose=>Here+Heading(Length-Frame)*50;
    protected override void Step()
    {
        int age=Frame+Warning;
        if(Frame<0 && age<Length) {
            Here=At(age+1);
            Show(ref echo,"Ghostwing",age,28,Here,(-Heading(age+1)).ToRotation(),1.02f,1.08f,
                new Color(81,223,255,184),Projectile.identity,EffectRenderLayer.BehindNPCs);
            return;
        }
        Here=At(Length-Frame-1);
        if(age==Length){echo?.Stop();echo=null;}
        if(Frame==-27)StormStage.Play("Stormtide/LatchFin",finish,.77f);
        if(Frame==0)StormStage.Hit("Stormtide/Spur","Stormtide/SurgeOut",finish,Heading(Length),1.35f,2.8f);
        if(Frame< -26)return;
        float q=Frame<0?Ease((Frame+26)/26f):1-Ease((Frame-Length)/7f);
        float stretch=Frame<0?.67f:1.18f;
        Show(ref echo,"Ghostwing",Frame+26,28,Here,Heading(Math.Max(1,Length-Frame)).ToRotation(),
            q*stretch,q*(Frame<0?1.33f:.94f),Color.White,Projectile.identity);
    }
    internal override bool Hits(Vector2 p,Vector2 h)=>StormMath.Test(p,h,Tail,Nose,Radius);
    internal override void Protect(Vector2 camera)
    {
        if(Live)CuePocket.Guard(Tail-camera,Nose-camera,Radius+8,.92f);
    }
    protected override void Render(SpriteBatch b,Vector2 cam)
    {
        if(Frame<0) {
            int distance=Math.Min(Length,Frame+Warning+1);
            float read=Ease((Frame+31)/27f);
            for(int k=1;k<=distance;k+=2) {
                float accent=.34f+.65f*read;
                var axis=Heading(k);
                var pos=At(k)-cam;
                StormCue.Glow(b,pos,axis.ToRotation(),74,27,SecondHand.Gold,.37f*accent);
                StormCue.Spark(b,pos,axis,11+13*read,3.4f,SecondHand.Gold,accent);
            }
        }
        if(Live && echo?.IsAlive()!=true)Solid(b,Tail-cam,Nose-cam,Radius,SecondHand.Dusk,SecondHand.Gold);
    }
    protected override void Finish()=>echo?.Stop();
}
