using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Aftertides.Effects;
using static System.MathF;

namespace Aftertides;

// The white shoulders are real thrown quills, not ground markers. They
// carry a swept capsule when moving. Buried quills are safe until the
// bird's wingbeat tears them free. Steer its feet onto any one to break
// the whole return volley.
public sealed class GroundQuill : StormHazard
{
    int fall,returnAt=int.MaxValue;
    Vector2 point,previous,exit;
    EffectInstance vane;
    bool lodged;
    float bank;
    internal Vector2 Point => point;
    internal bool Buried=>Frame>=fall && Frame<returnAt;
    internal bool Leaving=>Frame>=returnAt;
    protected override bool Live => Frame>=0 && !Buried;
    protected override bool Ordinary => Live;
    static readonly Color Blue = new(113,230,241);
    internal static void Drop(TideLord tide,Vector2 start,Vector2 end,int index)
    {
        var dart=Spawn<GroundQuill>(tide,start,Vector2.Zero,index,.78f,0,343,7);
        if (dart==null) return;
        dart.point=end;
        dart.previous=start;
        dart.lodged=float.IsFinite(StormMath.FloorAt(end.X,end.Y,6,7));
        dart.fall=(int)Math.Clamp((end-start).Length()/8.4f,23,46);
        dart.bank=Math.Clamp((end-start).SafeNormalize(Vector2.UnitY).X*.78f,-.43f,.43f);
    }
    internal void Pull(int delay,Vector2 vector)
    {
        if (!Host || !Buried) return;
        returnAt=Frame+delay;
        exit=vector;
        Projectile.netUpdate=true;
    }
    protected override void Pack(BinaryWriter w)
    {
        w.Write((short)fall);w.Write(returnAt);
        w.Write(point.X);w.Write(point.Y);
        w.Write(exit.X);w.Write(exit.Y);
        w.Write(bank);w.Write(lodged);w.Write(previous.X);w.Write(previous.Y);
    }
    protected override void Unpack(BinaryReader r)
    {
        fall=r.ReadInt16();returnAt=r.ReadInt32();
        point=new(r.ReadSingle(),r.ReadSingle());exit=new(r.ReadSingle(),r.ReadSingle());
        bank=r.ReadSingle();lodged=r.ReadBoolean();
        previous=new(r.ReadSingle(),r.ReadSingle());
    }
    protected override void Step()
    {
        previous=Here;
        float q=0;
        if (Frame<fall) {
            float t=(Frame+1)/(float)Max(1,fall);
            var end=point-new Vector2(0,11);
            Here=Vector2.Lerp(Origin,end,t)+new Vector2(0,-t*(1-t)*87);
            V=Here-previous;
            Projectile.rotation=V.ToRotation();
        } else if (Buried) {
            q=returnAt==int.MaxValue ? 0 : Math.Clamp(1-(returnAt-Frame)/24f,0,1);
            if(Frame==fall) {
                StormStage.Play("Stormtide/Plink",point,.52f);
                StormStage.Fx(lodged?"Harbour/Chip":"Harbour/Point",point,-PI*.5f,.41f);
            }
            float ring=Frame-fall;
            float settle=Sin(ring*.92f)*Exp(-.19f*ring);
            float sway=lodged?0:2.1f*Sin(ring*.115f);
            Projectile.rotation=PI*.5f-bank+.19f*settle+.084f*Sin(Frame*1.53f)*q;
            V=Vector2.Zero;
            Here=point-Projectile.rotation.ToRotationVector2()*(10+q*7+sway);
        } else {
            if (Frame==returnAt) {
                StormStage.Fx("Stormtide/Keelwind",point,exit.ToRotation(),.63f);
                StormStage.Play("Stormtide/Flick",point,.49f);
            }
            V=exit;
            Here+=V;
            Projectile.rotation=V.ToRotation();
            if (Frame-returnAt>=83) { Clear(); return; }
        }
        if (!EffectManager.CanRun) return;
        if (vane==null || !vane.IsAlive() || Frame%28==0) {
            vane?.Stop();
            vane=StormStage.Emit("Stormtide/Barb",Here,EffectRenderLayer.BehindProjectiles,5,Projectile.identity);
        }
        float scale=Buried ? .90f+.13f*q : 1;
        vane?.SetPosition(Here).SetRotation(Projectile.rotation).SetScale(new Vector3(scale));
    }
    protected override void Finish()=>vane?.Stop();
    internal override bool Hits(Vector2 p,Vector2 h)
    {
        var axis=Projectile.rotation.ToRotationVector2();
        return StormMath.Test(p,h,previous-axis*7,Here+axis*5,Radius);
    }
    internal override void Protect(Vector2 camera)
    {
        var at=Here-camera;
        CuePocket.Eye(at,Buried?19:24,Buried?.56f:.97f);
    }
    protected override void Render(SpriteBatch batch,Vector2 camera)
    {
        var at=Here-camera;
        if (vane?.IsAlive()!=true) {
            var axis=Projectile.rotation.ToRotationVector2();
            var normal=new Vector2(-axis.Y,axis.X);
            for(int i=-5;i<=5;i++) {
                var start=at+normal*i;
                float taper=1-Abs(i)*.161f;
                var a=start-axis*21*taper;
                var z=start+axis*13*taper;
                Ink.Line(batch,a,z,2,Color.Lerp(new Color(19,65,112),Blue,taper));
            }
            StormCue.Spark(batch,at-axis*18,axis,29,2.5f,Color.White,1);
        }
        if (Buried && returnAt!=int.MaxValue)
            StormCue.Incandesce(batch,at,Blue,Math.Clamp(1-(returnAt-Frame)/24f,0,1),21);
    }
}
