using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Aftertides.Effects;
using static System.MathF;
namespace Aftertides;

// A finite column is violent light for eleven ticks. The marks and the
// collider use a clipped segment. The pale afterglow has no damage.
public sealed class ZenithBeam : StormHazard
{
    Vector2 end;
    EffectInstance flash;
    protected override bool Live=>Frame>=0 && Frame<11;
    internal static void Fire(TideLord owner,Vector2 top,Vector2 floor,bool shell)
    {
        if(floor.Y-top.Y<3)return;
        var ray=Spawn<ZenithBeam>(owner,top,Vector2.Zero,shell?1:0,1.32f,0,18,22);
        if(ray==null)return;
        ray.end=floor;
    }
    protected override void Pack(BinaryWriter w){w.Write(end.X);w.Write(end.Y);}
    protected override void Unpack(BinaryReader r)=>end=new(r.ReadSingle(),r.ReadSingle());
    internal override bool Hits(Vector2 p,Vector2 half)=>StormMath.Test(p,half,Origin,end,Radius);
    internal override void Protect(Vector2 camera)
    {
        if(Live)CuePocket.Guard(Origin-camera,end-camera,29,.96f);
    }
    protected override void Step()
    {
        if(Frame==0) {
            Here=(Origin+end)*.5f;
            if(Kind==1) {
                StormStage.Hit("Stormtide/Breakshell","Stormtide/Slagged",end,Vector2.UnitY,1.19f,3.66f);
            } else if(end.Y-Origin.Y<849.95f) {
                StormStage.Hit("Stormtide/Flareout","Stormtide/Sunfall",end,Vector2.UnitY,1.08f,2.69f,.79f);
                // Keep the low lanes clear. The shaft is the first hit.
                // Chips rip free only after the surface has begun to cool,
                // so a grounded escape can clear both before the next lock.
                int n=Main.expertMode?4:3;
                for(int j=-n;j<=n;j++) {
                    if(j==0)continue;
                    float angle=.131f*Math.Sign(j)+j*.176f;
                    var d=new Vector2(Sin(angle),-Cos(angle));
                    StormRound.Fire(Captain,StormAmmo.Mica,end+d*9,d*(8.2f+Abs(j)*.46f),6,72,.94f,.098f,delay:7);
                }
            } else StormStage.Play("Stormtide/Sunfall",Origin,.53f);
            // The exposed segment throws hot chips to both sides. Keep
            // their source on the lit shaft, including near a low ceiling.
            if(Kind==0 && end.Y-Origin.Y>=440 && Host) {
                int bands=Captain.NPC.ai[1]==0?5:7;
                float speed=Main.masterMode?14.05f:Main.expertMode?13.45f:12.95f;
                float stride=Min(79,(end.Y-Origin.Y-62)/(bands-1));
                float mid=Min(314,end.Y-Origin.Y-31-(bands-1)*.5f*stride);
                for(int row=0;row<bands;row++) {
                    int offset=row-bands/2;
                    var from=Origin+new Vector2(0,mid+stride*offset);
                    for(int side=-1;side<=1;side+=2) {
                        var v=new Vector2(speed*side,.44f*offset-.50f);
                        StormRound.Fire(Captain,StormAmmo.Mica,from+new Vector2(12*side,0),v,6,65,.89f,.019f,delay:6);
                    }
                }
            }
        }
        if(!Live || flash!=null)return;
        flash=StormStage.Emit("Stormtide/Zenith",Origin,EffectRenderLayer.BehindProjectiles,9,Projectile.identity);
        flash?.SetRotation(PI*.5f).SetScale(new Vector3(Vector2.Distance(Origin,end)/240f,1,1));
    }
    protected override void Finish() { if(Canceled)flash?.Stop(); else flash?.StopRoot(); }
    protected override void Render(SpriteBatch batch,Vector2 camera)
    {
        if(Live && flash?.IsAlive()!=true)
            StormCue.BeamBody(batch,Origin-camera,end-camera,43,HighNoon.Gold,.94f);
    }
}

// The stone is thrown off the horn. Its first arc is committed; the two
// subsequent skips obey actual terrain and have no aim correction.
public sealed class Daystone : StormHazard
{
    Vector2 bed,last;
    const int Fly=26;
    int skips;
    float roll;
    EffectInstance wake;
    internal static void Throw(TideLord owner,Vector2 from,Vector2 to,int phase)
    {
        var p=Spawn<Daystone>(owner,from,Vector2.Zero,phase,1.24f,0,127,21);
        if(p==null)return;
        p.bed=to;p.last=from;
    }
    protected override void Pack(BinaryWriter w)
    {
        w.Write(last.X); w.Write(last.Y); w.Write(bed.X); w.Write(bed.Y); w.Write(roll); w.Write((byte)skips);
    }
    protected override void Unpack(BinaryReader r)
    {
        last=new(r.ReadSingle(),r.ReadSingle()); bed=new(r.ReadSingle(),r.ReadSingle());
        roll=r.ReadSingle();skips=r.ReadByte();
    }
    internal override bool Hits(Vector2 p,Vector2 h)=>StormMath.Test(p,h,last,Here,Radius);
    internal override void Protect(Vector2 camera)=>CuePocket.Eye(Here-camera,26,.97f);
    protected override void Step()
    {
        last=Here;
        if(Frame<Fly && skips==0) {
            float t=(Frame+1f)/Fly;
            var p=Vector2.Lerp(Origin,bed,t)-Vector2.UnitY*(t*(1-t)*244);
            V=p-Here;
            // Look for a real receiver when the arc descends. A drop
            // aimed at open sky continues ballistically until it hits.
            BounceOrTravel();
        } else {
            V+=Vector2.UnitY*.49f;
            BounceOrTravel();
            if(Frame==Fly+82 && Projectile.active)Shatter();
        }
        if(!Projectile.active)return;
        roll+=V.X*.032f;
        if(EffectManager.CanRun && (wake==null || !wake.IsAlive()))
            wake=StormStage.Fx("Stormtide/Kilnstone",Here,V.ToRotation(),1,EffectRenderLayer.BehindProjectiles);
        wake?.SetPosition(Here).SetRotation(V.ToRotation());
    }
    void BounceOrTravel()
    {
        var next=Here+V;
        if(V.Y>0) {
            float y=Here.Y+Radius;
            float tile=StormMath.FloorAt(next.X,y,2,Max(3,V.Y+2));
            if(float.IsFinite(tile) && tile<=y+V.Y+.1f) {
                Here=new Vector2(next.X,tile-Radius);
                Skip();
                return;
            }
        }
        Here=next;
    }
    void Skip()
    {
        if(skips>=2) { Shatter();return; }
        ++skips;
        float sign=bed.X<Origin.X?-1:1;
        V=new Vector2(sign*(9.33f+Kind)*(.99f-.13f*(skips-1)),skips==1?-9.65f:-6.76f);
        StormStage.Hit("Stormtide/Flareout","Stormtide/Sunfall",Here+Vector2.UnitY*Radius,Vector2.UnitY,1-skips*.14f,2.56f,.82f);
        if(Kind!=0)
            for(int i=0;i<3;i++) {
                var d=new Vector2(-sign*Sin(.27f+.41f*i),-Cos(.27f+.41f*i));
                StormRound.Fire(Captain,StormAmmo.Mica,Here+d*8,d*8.4f,6,66,.9f,.086f);
            }
        if(Host)Projectile.netUpdate=true;
    }
    void Shatter()
    {
        StormStage.Hit("Stormtide/Breach","Stormtide/Chip",Here,-Vector2.UnitY,.93f,1.44f);
        Clear();
    }
    protected override void Finish()=>wake?.Stop();
    protected override void Render(SpriteBatch batch,Vector2 camera)
    {
        if(Frame<Fly && skips==0) {
            float tile=StormMath.FloorAt(bed.X,bed.Y+Radius,1,1);
            if(float.IsFinite(tile))
                StormCue.Settle(batch,bed-camera+Vector2.UnitY*Radius,25,HighNoon.Gold,Frame/(float)Fly);
        }
        var pen=new StormPen(batch,camera,Number,-1,1,Color.White);
        pen.Part(SunScarabArt.Cinder,Here,roll);
        StormCue.Glow(batch,Here-camera,roll,73,63,HighNoon.Gold,.67f*Glass.Flash);
        StormCue.Incandesce(batch,Here-camera+new Vector2(-3,-8),HighNoon.Quartz,.56f+.2f*Cos(roll),18);
    }
}
