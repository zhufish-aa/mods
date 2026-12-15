using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Aftertides;

// The projectile owns its whole score, not a target pointer. No state from a
// renderer ever reaches a launch decision, collision or networking branch.
public sealed partial class CanticleSeed : CantataNote
{
    internal CanticleMark Mark {get;private set;}
    internal int Age {get;private set;}
    internal const int Strips=24;
    bool bound;
    int Host=>(int)Projectile.ai[0];
    public override string Texture=>"Aftertides/Assets/FX/Seed";
    public override string Voice=>Mark.Figure switch{
        CanticleKind.Eyelid=>"Eyelid",CanticleKind.Blind=>"Blind",CanticleKind.Arch=>"Arch",
        CanticleKind.Spout=>"Spout",CanticleKind.Teardrop=>"Teardrop",
        CanticleKind.Vigil=>"Vigil",CanticleKind.Ferry=>"Ferry",CanticleKind.Incense=>"Incense",
        CanticleKind.Orison=>"Orison",CanticleKind.Cinder=>"Cinder",
        CanticleKind.Sand=>"Sand",CanticleKind.Quill=>"Quill",CanticleKind.Footprint=>"Footprint",
        CanticleKind.Corona=>"Corona",CanticleKind.Coronet=>"Coronet",
        CanticleKind.Catafalque=>"Catafalque",CanticleKind.Flotsam=>"Flotsam",
        CanticleKind.Wickflight=>"Wickflight",_=>"Absent"};
    public override bool Live=>bound&&Mark.Active(Age);
    public override bool Warning=>bound&&Mark.Warning(Age);
    public override bool Clearable=>Live&&!Mark.Ribbon&&Mark.Figure!=CanticleKind.Incense;
    public override bool? CanDamage()=>Live?null:false;
    public override bool ShouldUpdatePosition()=>false;
    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.DrawScreenCheckFluff[Type]=1860;
    }
    public override void SetDefaults()
    {
        Projectile.width=Projectile.height=14;
        Projectile.friendly=false;Projectile.hostile=true;
        Projectile.tileCollide=false;Projectile.ignoreWater=true;
        Projectile.penetrate=-1;Projectile.aiStyle=-1;
        Projectile.timeLeft=390;Projectile.netImportant=true;
    }
    internal void Bind(CanticleMark spec,int tick)
    {
        if(!spec.Safe)return;
        bound=true;Mark=spec;
        Age=tick-spec.Hit;
        Projectile.Resize(spec.Span,spec.Span);
        Projectile.netUpdate=true;
    }
    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write(bound);if(!bound)return;
        var m=Mark;
        w.Write((byte)m.Figure);w.Write((byte)m.Stage);w.Write((sbyte)m.Side);
        w.Write((byte)m.Row);w.Write((sbyte)m.Lane);w.Write((byte)m.Count);
        w.Write(m.Hit);w.Write((byte)m.Lead);w.Write((byte)m.Life);
        w.Write(m.Origin.X);w.Write(m.Origin.Y);w.Write(m.Arm.X);w.Write(m.Arm.Y);
        w.Write((short)Age);
    }
    public override void ReceiveExtraAI(BinaryReader r)
    {
        if(!r.ReadBoolean())return;
        var spec=new CanticleMark((CanticleKind)r.ReadByte(),r.ReadByte(),r.ReadSByte(),r.ReadByte(),
            r.ReadSByte(),r.ReadByte(),r.ReadInt32(),r.ReadByte(),r.ReadByte(),
            new(r.ReadSingle(),r.ReadSingle()),new(r.ReadSingle(),r.ReadSingle()));
        int age=r.ReadInt16();
        if(Main.netMode==NetmodeID.Server||!spec.Safe||age is <-150 or >220)return;
        Mark=spec;bound=true;Age=age;
        Projectile.Resize(spec.Span,spec.Span);
    }
    public override void AI()
    {
        if(!bound){
            if(Main.netMode!=NetmodeID.MultiplayerClient||Projectile.timeLeft<=365)Projectile.Kill();
            return;
        }
        if((uint)Host>=Main.maxNPCs||!Main.npc[Host].active||Main.npc[Host].ModNPC is not TideLord actor||
            actor.Index!=Mark.Id){
            Projectile.Kill();return;
        }
        var cue=actor.SprayCue;
        if(cue.phase!=Mark.Stage||cue.tick<0||cue.away){
            if(Main.netMode!=NetmodeID.MultiplayerClient||cue.away)Projectile.Kill();
            else Age=-180; // an NPC snapshot can arrive after its projectile
            return;
        }
        Age=cue.tick-Mark.Hit;
        if(Age>=Mark.Life||Age< -165){
            Projectile.Kill();return;
        }
        if(Mark.Ribbon){
            Projectile.Center=Mark.RibbonAt(Age,0);
            Projectile.velocity=Vector2.Zero;
        }else{
            Vector2 p=Mark.Position(Age);
            Projectile.Center=p;
            Projectile.velocity=Age<=0||Mark.Waiting(Age)?Vector2.Zero:p-Mark.Position(Age-1);
        }
    }
    public override bool? Colliding(Rectangle hitbox,Rectangle target)
    {
        if(!Live)return false;
        float where=0;
        if(!Mark.Ribbon)
            return hitbox.Intersects(target)||
                Projectile.velocity.LengthSquared()>.01f&&Collision.CheckAABBvLineCollision(target.TopLeft(),target.Size(),
                    Projectile.Center-Projectile.velocity,Projectile.Center,Mark.Span*.9f,ref where);
        Vector2 p=Mark.RibbonAt(Age,0);
        for(int i=1;i<=Strips;i++){
            var q=Mark.RibbonAt(Age,i/(float)Strips);
            if(Collision.CheckAABBvLineCollision(target.TopLeft(),target.Size(),p,q,Mark.Span,ref where))
                return true;
            p=q;
        }
        return false;
    }
    internal override void Protect(Vector2 camera)
    {
        if(!bound||(!Live&&!Warning))return;
        if(!Mark.Ribbon){base.Protect(camera);return;}
        var p=Mark.RibbonAt(Age,0)-camera;
        for(int i=1;i<=Strips;i+=2){
            var q=Mark.RibbonAt(Age,(i+1)/(float)Strips)-camera;
            CuePocket.Guard(p,q,12+Mark.Span*.60f,Live?.93f:.74f);p=q;
        }
    }
    public override void OnHitPlayer(Player target,Player.HurtInfo info)
    {
        if(Live&&SurgeFragments.Watches(target.whoAmI))
            SurgeFragments.Spawn(target.Center,Mark.Ribbon?-Vector2.UnitY*7:Projectile.velocity,
                Mark.Id,SurgeFragments.Hit,Host);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        if(Live||Warning)CanticleLight.Note(this,Main.screenPosition);
        return false;
    }
}
