using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Aftertides.Effects;
using static System.MathF;

namespace Aftertides;

internal enum Beam : byte { Dewfall }

public sealed class StormRay : StormHazard
{
    Vector2 delta;
    Beam BeamType => (Beam)Kind;
    Vector2 End => Origin+delta;
    int hot;
    protected override bool Live => Frame>=0 && Frame<hot;
    EffectInstance column;
    internal static void Cast(TideLord who,Beam type,Vector2 from,Vector2 line,float radius,
        int tell,int active,float power=1)
    {
        if (line.LengthSquared()<16) return;
        var beam=Spawn<StormRay>(who,from,Vector2.Zero,(int)type,power,tell,active+8,radius);
        if (beam==null) return;
        beam.delta=line;
        beam.hot=active;
    }
    protected override void Pack(BinaryWriter w) {
        w.Write(delta.X); w.Write(delta.Y); w.Write((short)hot);
    }
    protected override void Unpack(BinaryReader r) {
        delta=new(r.ReadSingle(),r.ReadSingle()); hot=r.ReadInt16();
    }
    internal override bool Hits(Vector2 point, Vector2 half)
        => StormMath.Test(point,half,Origin,End,Radius);
    internal override void Protect(Vector2 camera)
    {
        if (Frame<hot) CuePocket.Guard(Origin-camera,End-camera,Radius+6,Frame<0?.66f:.97f);
    }
    Color ColorOf => BeamType switch {
        Beam.Dewfall => ReedMother.Honey,
        _ => StormCue.Light
    };
    protected override void Step()
    {
        if (Frame<0 || Frame>=hot) return;
        if (Frame==0) {
            if (BeamType==Beam.Dewfall) {
                StormStage.Hit("Stormtide/Dewstop","Stormtide/Lustral",End,delta,.83f,1.35f,.73f);
            }
        }
        if (!EffectManager.CanRun || column!=null) return;
        column=StormStage.Emit("Stormtide/Dewfall",Origin,EffectRenderLayer.BehindProjectiles,6,Projectile.identity);
        column?.SetRotation(delta.ToRotation()).SetScale(new Vector3(delta.Length()/200,Radius/13,1));
    }
    protected override void Finish() { if (Canceled) column?.Stop(); else column?.StopRoot(); }
    protected override void Render(SpriteBatch batch,Vector2 camera)
    {
        var a=Origin-camera;
        var b=End-camera;
        if (Frame<0) StormCue.Descend(batch,a,b,Radius,ColorOf,1+Frame/(float)Math.Max(1,Warning));
        else if (Live && column?.IsAlive()!=true) {
            float s=.75f+.17f*Cos(Frame*.97f);
            StormCue.BeamBody(batch,a,b,Radius*2,ColorOf,s);
        }
    }
}
