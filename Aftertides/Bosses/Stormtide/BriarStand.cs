using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
namespace Aftertides;

// The plant warning is physical: the seed arcs from a hand and lands at the
// exact future origin. On open sky arenas a pod suspends its own rootstock.
public sealed class BriarStand : StormHazard
{
    const int Flight=24, Need=11, Return=20;
    bool Knotted=>Kind is -1 or 1;
    bool Sown=>Kind>=-2 && Kind<=2;
    Vector2 bed,tip;
    int sap,tier;
    bool Tended=>Knotted && sap>=Need;
    protected override bool Live=>!Tended && Frame>=0 && Frame<19;
    float Grown=>Frame<0?0:(1-Pow(1-Unit((Frame+1)/6f),3))*Unit((24-Frame)/6f);
    float Height=>Sown ? (Kind==0?185:Kind is -1 or 1 ? 132:154)+14*tier : 73+Kind*10;
    static float Unit(float q)=>Math.Clamp(q,0,1);
    internal static void Sow(TideLord lord,Vector2 source,Vector2 at,int lane,int delay,int tier)
    {
        var b=Spawn<BriarStand>(lord,source,Vector2.Zero,lane,1.1f,delay,25,12);
        if(b==null) return;
        b.bed=b.tip=at;b.tier=tier;
    }
    internal static void Knock(TideLord lord,Vector2 at,int index,int tier)
    {
        var b=Spawn<BriarStand>(lord,at,Vector2.Zero,index+2,1.04f,16+index*(11-2*tier),25,11);
        if(b==null)return;
        b.tier=tier;b.bed=b.tip=at;
    }
    protected override void Pack(BinaryWriter w)
    {
        w.Write(bed.X);w.Write(bed.Y);w.Write(tip.X);w.Write(tip.Y);
        w.Write((byte)sap);w.Write((byte)tier);
    }
    protected override void Unpack(BinaryReader r)
    {
        bed=new(r.ReadSingle(),r.ReadSingle());tip=new(r.ReadSingle(),r.ReadSingle());
        sap=r.ReadByte();tier=r.ReadByte();
    }
    bool Near()
    {
        foreach(var p in Main.ActivePlayers) {
            var d=p.Center-bed;
            if(!p.dead && !p.ghost && Abs(d.X)<=32 && d.Y>=-52 && d.Y<=7)return true;
        }
        return false;
    }
    void Tend()
    {
        if(!Knotted || Tended)return;
        if(Host) {
            int last=sap;
            if(Near())sap++;else sap=Math.Max(0,sap-2);
            if(last!=sap && (sap==0 || Tended || sap%4==1))Projectile.netUpdate=true;
        }
        if(Tended) Light();
    }
    bool lit;
    void Light()
    {
        if(lit || !StormStage.Presents)return;
        lit=true;
        StormStage.Play("Stormtide/Graft",bed,.86f);
        StormStage.Fx("Stormtide/Sap",bed-new Vector2(0,11),-PI*.5f,.65f);
    }
    protected override void Step()
    {
        var boss=Captain.Storm as Heartwood;
        if(boss==null) {Clear();return;}
        int t=Frame+Warning;
        if(Sown && t<Flight) {
            float f=t/(float)Flight;
            var at=Vector2.Lerp(Origin,bed,f)-Vector2.UnitY*((51+Abs(Kind)*14)*4*f*(1-f));
            V=at-Here;Here=at;
            return;
        }
        if(Frame<0) {
            V=Vector2.Zero;
            Here=bed;
            if(Sown && t==Flight) {
                if(Kind==0) StormStage.Play("Stormtide/Loam",Here,.85f);
                StormStage.Fx("Stormtide/Plant",Here,-PI*.5f,.39f);
            }
            if(Frame==-16 && Kind==0)StormStage.Play("Stormtide/Crease",Here,.84f);
            Tend();
            if(Tended)Light();
            return;
        }
        if(Tended) {
            float f=Unit((Frame+1)/(float)Return);
            var target=Vector2.Lerp(bed-new Vector2(0,14),boss.Chest,f*(.53f+.47f*f));
            V=target-Here;
            Here=target;
            if(Frame==0) {
                StormStage.Play("Stormtide/Scion",bed,.83f);
                StormStage.Fx("Stormtide/Sap",bed-Vector2.UnitY*10,(boss.Chest-bed).ToRotation(),.83f);
            }
            if(Frame==Return-1) {
                boss.Answer(bed);
                Clear();
            }
            return;
        }
        var old=tip;
        tip=bed+new Vector2(Sown?Kind*7:0,-Height)*Grown;
        V=tip-old;
        Here=(tip+bed)*.5f;
        if(Frame==0) {
            float gain=Sown?.84f:.63f;
            StormStage.Fx("Stormtide/Sprout",bed,(tip-bed).ToRotation(),gain);
            if(!Sown || Kind==0)
                StormStage.Hit("Stormtide/Bark","Stormtide/RootSnap",bed,-Vector2.UnitY,gain,Sown?1.82f:.82f,Sown?.86f:.47f);
        }
    }
    internal override bool Hits(Vector2 p,Vector2 h)=>StormMath.Test(p,h,bed,tip,Radius);
    internal override void Protect(Vector2 camera)
    {
        if(Tended)return;
        if(Frame<0)CuePocket.Eye(Here-camera,23,.37f);
        else CuePocket.Guard(bed-camera,tip-camera,Radius+8,.9f);
    }
    protected override void Render(SpriteBatch batch,Vector2 camera)
    {
        var brush=new StormPen(batch,camera,Number,1,1,Color.White);
        var green=Heartwood.LiveSap;
        float charge=sap/(float)Need;
        var amber=Heartwood.Resin;
        var hot=Color.Lerp(amber,green,charge);
        if(Frame<0) {
            int t=Frame+Warning;
            bool flight=Sown && t<Flight;
            var at=Here-camera;
            if(flight) {
                if(Knotted)brush.Part(RootOracleArt.Bud,Here,Kind*(.51f-.016f*t),.55f+.01f*t);
                else brush.Bone(RootOracleArt.Barb,Here,Here+V.SafeNormalize(Vector2.UnitY)*19,thickness:.54f);
                brush.Shine(Here,hot,.56f,22);
                return;
            }
            float q=Unit((Frame+28)/24f);
            if(Knotted) {
                float shake=Tended?0:q*.055f*Sin(t*1.21f);
                var tint=Tended?new Color(75,170,173):Color.White;
                brush.Part(RootOracleArt.Bud,Here,shake,1+.17f*charge,tint:tint);
                var pollen=at-new Vector2(0,13+charge*4);
                StormCue.Incandesce(batch,pollen,hot,.44f+.24f*charge+.17f*q,23);
                if(sap>0)StormCue.DrawIn(batch,pollen,-Vector2.UnitY,27,green,charge);
                if(Tended) {
                    var aim=(((Heartwood)Captain.Storm).Chest-Here).SafeNormalize(-Vector2.UnitY);
                    var start=Here-Vector2.UnitY*13;
                    brush.Bone(RootOracleArt.Barb,start,start+aim*(16+q*14),tint:green,thickness:.88f);
                    StormCue.Glow(batch,pollen,aim.ToRotation(),62,25,green,.91f);
                }
            } else {
                StormCue.Settle(batch,at,18,amber,q);
                var point=Here-new Vector2(Sin(Frame*1.31f)*q,14+13*q);
                brush.Bone(RootOracleArt.Barb,Here,point,thickness:1.22f);
                StormCue.Glow(batch,point-camera,-PI*.5f,14,9,amber,.66f+.24f*q);
            }
            return;
        }
        if(Tended) {
            var d=V.SafeNormalize(-Vector2.UnitY);
            brush.Bone(RootOracleArt.Barb,Here-d*36,Here,tint:green,thickness:1.14f);
            StormCue.Glow(batch,Here-camera-22*d,d.ToRotation(),76,29,green,.96f);
            StormCue.Incandesce(batch,Here-camera,green,.86f,18);
        } else {
            float op=Unit((24-Frame)/6f);
            float length=Vector2.Distance(tip,bed);
            if(length<1)return;
            var u=(tip-bed)/length;
            // Two genuinely separate parts. The spearhead retains its bevel
            // and point as the woody lower segment grows out of the ground.
            var join=tip-u*Min(67,length);
            if(length>65)brush.Bone(RootOracleArt.Beam,bed,join+u*7,thickness:1.17f,opacity:op);
            brush.Bone(RootOracleArt.Barb,join,tip,thickness:1.66f,opacity:op);
            StormCue.Glow(batch,tip-camera-15*u,u.ToRotation(),48,13,amber,op*Unit((12-Frame)/10f)*.72f);
        }
    }
}
