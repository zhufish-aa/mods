using System;
using Terraria;
using Microsoft.Xna.Framework;
using static System.MathF;

namespace Aftertides;

// Shot is the original, serialized vector. Its components encode travel in
// hundreds of pixels so resync, late join, and forecast re-evaluate one curve.
// Only the head hits; no persistent collidable ribbon.
internal readonly record struct LowPitch(int Id,Vector2 Home,Vector2 Shot,int Score=0,Broadside Arc=Broadside.Native)
{
    internal bool Falling=>Id==1&&Abs(Shot.X)<1.4f;
    internal int Span=>Score>0?Score:Id==2?50:Falling?58:80;
    internal static int ScoreLength(int id,float trait)
        =>id<3&&trait==(int)trait?0:Math.Clamp((int)Round((trait-(int)trait)*128),16,96);
    internal Vector2 At(float step)
    {
        float u=Math.Clamp(step/Span,0,1);
        if(Arc!=Broadside.Native)return LowSheet.Move(Home,100*Shot,u,Arc);
        if(Id==0){
            float v=u-.028f*Sin(Tau*u);
            // A bell shoulder curls towards the water before peeling away.
            float scoop=Sin(PI*u)*Math.Sign(Shot.X);
            float x=100*Shot.X*v+scoop*(37-73*u);
            float y=100*Shot.Y*v-39*Sin(PI*u);
            return Home+new Vector2(x,y);
        }
        if(Id==4){
            float v=u-.024f*Sin(Tau*u);
            if(Abs(Shot.Y)<1.1f){
                float head=Min(153,Abs(Shot.X)*40);
                return Home+new Vector2(Shot.X*v*100,Shot.Y*u*100-4*head*u*(1-u));
            }
            float rise=u+.067f*Sin(PI*u);
            float belly=Math.Sign(Shot.X)*Sin(PI*u)*(u-.5f)*86;
            return Home+new Vector2(Shot.X*v*100+belly,Shot.Y*rise*100);
        }
        if(Id==3&&Score>=40){
            float v=u-.034f*Sin(Tau*u);
            float wing=Sin(PI*u)*Math.Sign(Shot.X);
            // The width of the wall, not its vertical drop, determines
            // its curvature. A short lip must never bow across the axis.
            float edge=Min(112,Abs(Shot.X)*123);
            float slip=wing*(edge+4*Sin(5*PI*v));
            return Home+new Vector2(Shot.X*u*100+slip,Shot.Y*v*100);
        }
        if(Id==3){
            float v=u-.013f*Sin(Tau*u);
            var normal=new Vector2(-Shot.Y,Shot.X).SafeNormalize(Vector2.UnitX);
            float flip=Shot.X*Shot.Y<0?-1:1;
            float chip=Sin(PI*v)*(5.73f+3.7f*Sin(5*PI*v)+2.5f*Sin(7*PI*v));
            return Home+Shot*(v*100)+normal*(flip*chip);
        }
        if(Id==2){
            float v=u-.026f*Sin(Tau*u);
            return Home+new Vector2(Shot.X*v,Shot.Y*(v+.18f*Sin(Tau*v)))*100;
        }
        if(Falling){
            float sway=u+.108f*Sin(PI*u);
            return Home+new Vector2(Shot.X*sway,Shot.Y*Pow(u,1.42f))*100;
        }
        return Home+new Vector2(Shot.X*50*(1-Cos(PI*u)),Shot.Y*100*Sin(PI*u));
    }
    internal Vector2 Tangent(float step)
        =>(At(step+.5f)-At(step-.5f)).SafeNormalize(Vector2.UnitY);
}

internal readonly record struct SaltLipScore(bool First,bool Deep)
{
    internal float Speed=>First?(Deep?10.68f:9.72f):(Deep?14.6f:13.21f);
    internal int Span=>First?89:68;
    internal static float Offset(bool high,float age)
    {
        float rise=Sin(PI*Min(1,age/27f));
        return high?-20*rise-6*Sin(.13f*age):3*Sin(.17f*age)+5*rise;
    }
    internal Vector2 At(int dir,float step)=>new(dir*Speed*step,-5+Offset(First,step));
}

public sealed partial class Echo
{
    internal int StampAge=>started&&index==0&&Kind==EchoMode.Crest&&Clock==BellVault.Stamp?Age-1:-1;
    internal int RollingAge=>started&&index==0&&Kind==EchoMode.Wave?Age-5:-9;
    internal bool HighRoll=>Trait>0;
    internal Vector2 LandingPoint=>home+new Vector2(0,Kind==EchoMode.Wave?5:0);
    bool Pitched=>index is >=0 and <=4&&Kind==EchoMode.Lance;
    LowPitch Score=>new(index,home,shot,LowPitch.ScoreLength(index,Trait),LowSheet.Read(Trait));
    void SetOpeningLife()
    {
        if(Pitched)Projectile.timeLeft=Clock-1+Score.Span;
        else if(index==4&&Kind==EchoMode.Ember)Projectile.timeLeft=BellowsPitch.Span;
        else if(index==0&&Kind==EchoMode.Wave)Projectile.timeLeft=4+new SaltLipScore(Trait>0,false).Span;
    }
    Vector2 Lip(float age)=>home+shot*age+new Vector2(0,SaltLipScore.Offset(Trait>0,age));
    bool StepOpening()
    {
        if(Pitched){
            var course=Score;
            int step=Age-Clock+1;
            if(step<=0){
                Projectile.Center=home;
                Projectile.velocity=Vector2.Zero;
                return true;
            }
            var point=course.At(step);
            Projectile.Center=point;
            Projectile.velocity=point-course.At(step-1);
            if(step==1&&SurgeFragments.Observe)
                SurgeFragments.Spawn(home,Projectile.velocity,index,SurgeFragments.Fire,Owner);
            return true;
        }
        if(index==0&&Kind==EchoMode.Wave){
            int step=Math.Max(0,Age-4);
            var point=Lip(step);
            Projectile.Center=point;
            Projectile.velocity=step>0?point-Lip(step-1):Vector2.Zero;
            return true;
        }
        return false;
    }
}
