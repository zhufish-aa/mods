using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Aftertides.Effects;
using static System.MathF;

namespace Aftertides;

// The slug has already left the baleen at frame zero. It carries a locked
// end point, and bursts there or earlier if new terrain intercepts it.
public sealed class BoreShot : StormHazard
{
    Vector2 aim,last;
    bool shore;
    EffectInstance tip;
    int arrival;
    internal static void Loose(TideLord lord,Vector2 from,Vector2 to,int stage,bool pier)
    {
        float length=Vector2.Distance(from,to);
        if(length<5)return;
        int steps=Math.Clamp((int)Ceiling(length/(17f+stage*1.8f)),11,48);
        var p=Spawn<BoreShot>(lord,from,(to-from)/steps,stage,1.39f,0,steps+1,17);
        if(p==null)return;
        p.aim=to;p.shore=pier;p.last=from;p.arrival=steps;
    }
    protected override void Pack(BinaryWriter w)
    {
        w.Write(aim.X);w.Write(aim.Y);w.Write(last.X);w.Write(last.Y);w.Write(shore);w.Write((byte)arrival);
    }
    protected override void Unpack(BinaryReader r)
    {
        aim=new(r.ReadSingle(),r.ReadSingle());last=new(r.ReadSingle(),r.ReadSingle());
        shore=r.ReadBoolean();arrival=r.ReadByte();
    }
    internal override bool Hits(Vector2 point,Vector2 half)=>StormMath.Test(point,half,last,Here,Radius);
    internal override void Protect(Vector2 camera)=>CuePocket.Guard(last-camera,Here-camera,Radius+11,.96f);

    protected override void Step()
    {
        if(Frame>=arrival) { Clear();return; }
        last=Here;
        var step=V.SafeNormalize(Vector2.UnitY);
        var d=V.Length();
        float clip=StormMath.ClipLength(Here,step,d);
        bool wall=clip+.05f<d;
        Here=wall?last+step*clip:Vector2.Lerp(Origin,aim,Math.Clamp((Frame+1f)/arrival,0,1));
        if(wall || Frame+1>=arrival) {
            // After contact the sheet peels away from the surface. An
            // oblique incoming direction would draw half below the pier.
            Vector2 inward=step;
            if(shore || wall) {
                var sample=Here+step*.4f;
                float y=StormMath.FloorAt(sample.X,sample.Y,1.6f,1.6f);
                if(step.Y>0 && float.IsFinite(y)) {
                    float l=StormMath.FloorAt(sample.X-1,y,2,2);
                    float r=StormMath.FloorAt(sample.X+1,y,2,2);
                    inward=float.IsFinite(l+r) ? new Vector2(l-r,2).SafeNormalize(Vector2.UnitY) : Vector2.UnitY;
                } else if(Abs(step.X)>.002f && StormMath.ClipLength(Here,Vector2.UnitX*Sign(step.X),2)<1.8f)
                    inward=Vector2.UnitX*Sign(step.X);
                else if(step.Y<0)inward=-Vector2.UnitY;
            }
            StormStage.Hit("Stormtide/Breaker","Stormtide/Crash",Here-inward*4,inward,1.08f,3.1f);
            // No fictitious floor in open air. In a tunnel both pressure
            // and collision stop below the first full block above the hit.
            if(shore || wall) {
                var nozzle=Here-step*2-Vector2.UnitY*2;
                float high=StormMath.ClipLength(nozzle,-Vector2.UnitY,191+36*Kind);
                if(high>=33)BoreJet.Burst(Captain,nozzle,high);
            }
            int n=Kind==0?2:3;
            for(int i=-n;i<=n;i++) {
                if(i==0)continue;
                float slope=(.87f+.16f*Abs(i))*Math.Sign(i);
                if(!shore && !wall)slope=i*.62f;
                var v=new Vector2(Sin(slope),-Cos(slope))*10.1f;
                StormRound.Fire(Captain,StormAmmo.Spray,Here+new Vector2(0,-10),v,7,74,.98f,.089f);
            }
            arrival=Frame+1;
            tip?.Stop();
            return;
        }
        if(tip==null || !tip.IsAlive() || Frame%28==0) {
            tip?.Stop();
            tip=StormStage.Emit("Stormtide/Spout",Here,EffectRenderLayer.BehindProjectiles,8,Projectile.identity);
        }
        tip?.SetPosition(Here).SetRotation(step.ToRotation());
    }
    protected override void Finish()=>tip?.Stop();
    protected override void Render(SpriteBatch batch,Vector2 camera)
    {
        if(Frame+1>=arrival)return;
        if(shore)StormCue.Pool(batch,aim-camera,32,Cloudpass.Sky,.86f+.14f*(Frame+1)/Max(1,arrival));
        if(tip?.IsAlive()==true)return;
        StormCue.Spark(batch,Here-camera,V.SafeNormalize(Vector2.UnitY),31,23,Cloudpass.Sky,.94f);
        StormCue.Incandesce(batch,Here-camera,Cloudpass.Foam,1,36);
    }
}

public sealed class BoreJet : StormHazard
{
    Vector2 end;
    float reach;
    EffectInstance stream;
    protected override bool Live=>Frame>=1 && Frame<=15;
    internal static void Burst(TideLord owner,Vector2 point,float height)
    {
        var q=Spawn<BoreJet>(owner,point,Vector2.Zero,0,1.24f,0,25,21);
        if(q!=null) { q.reach=height;q.end=point; }
    }
    protected override void Pack(BinaryWriter w) {w.Write(reach);w.Write(end.Y);}
    protected override void Unpack(BinaryReader r) {reach=r.ReadSingle();end=new(Origin.X,r.ReadSingle());}
    internal override bool Hits(Vector2 point,Vector2 half)=>StormMath.Test(point,half,Origin,end,Radius);
    internal override void Protect(Vector2 camera)
    {
        if(Live)CuePocket.Guard(Origin-camera,end-camera,Radius+13,.95f);
    }
    protected override void Step()
    {
        float u=Math.Clamp((Frame+1)/10f,0,1);
        float rise=(1-(1-u)*(1-u))*Math.Clamp((22-Frame)/8f,0,1);
        end=Origin-Vector2.UnitY*reach*rise;
        Here=(Origin+end)*.5f;
        if(Frame==0) {
            StormStage.Play("Stormtide/Geyser",Origin,.75f);
            stream=StormStage.Emit("Stormtide/Sluice",Origin,EffectRenderLayer.BehindProjectiles,8,Projectile.identity);
        }
        stream?.SetRotation(-PI*.5f).SetScale(new Vector3(reach/211,1,1));
    }
    protected override void Finish()=>stream?.Stop();
    protected override void Render(SpriteBatch batch,Vector2 camera)
    {
        if(Live && stream?.IsAlive()!=true)StormCue.BeamBody(batch,Origin-camera,end-camera,41,Cloudpass.Sky,.91f);
    }
}
