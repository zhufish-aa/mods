using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Aftertides.Effects;
using static System.MathF;

namespace Aftertides;

// Projectile ownership lives in ai[0] for Navigator and multiplayer. The
// generation prevents an old encounter's hit from attaching to a reused slot.
// No sprite, sound handle or renderer setting participates in a collision.
public abstract class StormHazard : ModProjectile
{
    public override string Texture => "Aftertides/Assets/FX/Pixel";
    protected int Owner => (int)Projectile.ai[0];
    protected int Kind => (int)Projectile.ai[1];
    protected int Frame => (int)Projectile.ai[2];
    protected Vector2 Here { get => Projectile.Center; set => Projectile.Center = value; }
    protected Vector2 V { get => Projectile.velocity; set => Projectile.velocity = value; }
    protected int Span;
    protected float Radius;
    protected int Warning;
    protected Vector2 Origin;
    protected int Number;
    protected TideLord Captain => (uint)Owner < Main.maxNPCs && Main.npc[Owner].active ?
        Main.npc[Owner].ModNPC as TideLord : null;
    protected virtual bool Live => Frame>=0 && Frame<Span;
    protected virtual bool Ordinary => false;

    // Contact belongs to the striking claw, tail or beam. A new
    // projectile without its own countdown gets two visible steps
    // before it can deal damage. Keep its lifetime and path unchanged.
    protected bool Launched=>Warning>0 || Frame>=2;
    protected bool Canceled;
    protected bool Host => Main.netMode != NetmodeID.MultiplayerClient;
    int stamp, phase, waiting;
    protected abstract void Step();
    protected abstract void Render(SpriteBatch batch,Vector2 camera);
    internal abstract bool Hits(Vector2 point,Vector2 half);
    internal abstract void Protect(Vector2 camera);
    protected virtual void Pack(BinaryWriter w) { }
    protected virtual void Unpack(BinaryReader r) { }
    protected virtual void Finish() { }
    protected virtual void Ready() { }

    public override void SetStaticDefaults()
        => ProjectileID.Sets.DrawScreenCheckFluff[Type]=2000;
    public override void SetDefaults()
    {
        var p=Projectile;
        p.width=p.height=12;
        p.hostile=true;
        p.tileCollide=false;
        p.ignoreWater=true;
        p.penetrate=-1;
        p.aiStyle=-1;
        p.netImportant=true;
        p.timeLeft=720;
    }
    protected static T Spawn<T>(TideLord lord, Vector2 at, Vector2 velocity, int kind, float damage, int delay, int duration, float radius)
        where T:StormHazard
    {
        if (Main.netMode==NetmodeID.MultiplayerClient || !lord.StormLive ||
            !float.IsFinite(at.X+at.Y+velocity.X+velocity.Y) || !WorldGen.InWorld((int)(at.X/16),(int)(at.Y/16),3)) return null;
        var n=lord.NPC;
        float ratio=Main.masterMode ? .57f : Main.expertMode ? .69f : 1;
        int power=Math.Max(1,(int)Round(Atlas.Data[lord.Index].Contact * .46f * damage * ratio));
        int who=Projectile.NewProjectile(n.GetSource_FromAI(),at,velocity,ModContent.ProjectileType<T>(),
            power,1.5f,Main.myPlayer,n.whoAmI,kind,-delay-1);
        if ((uint)who>=Main.maxProjectiles || Main.projectile[who].ModProjectile is not T result) return null;
        result.stamp=lord.StormStamp;
        result.Number=lord.Index;
        result.phase=(int)n.ai[1];
        result.Span=duration;
        result.Origin=at;
        result.Warning=delay;
        result.Radius=radius;
        result.Bind();
        result.Projectile.netUpdate=true;
        return result;
    }
    void Bind()
    {
        int width=Math.Clamp((int)Ceiling(Radius*2),2,400);
        Projectile.Resize(width,width);
        Projectile.timeLeft=Math.Max(2,Span-Frame+3);
        Ready();
    }
    public sealed override void SendExtraAI(BinaryWriter w)
    {
        w.Write(stamp); w.Write((byte)Number); w.Write((byte)phase); w.Write((short)Span);
        w.Write((short)Warning); w.Write(Radius); w.Write(Origin.X); w.Write(Origin.Y);
        Pack(w);
    }
    public sealed override void ReceiveExtraAI(BinaryReader r)
    {
        stamp=r.ReadInt32(); Number=r.ReadByte(); phase=r.ReadByte(); Span=r.ReadInt16();
        Warning=r.ReadInt16(); Radius=r.ReadSingle(); Origin=new(r.ReadSingle(),r.ReadSingle());
        Unpack(r);
        // The projectile packet carries the occupied rectangle's top left.
        // Resize recentres it. On a late join the default width may differ.
        Vector2 topLeft=Projectile.position;
        Bind();
        Projectile.position=topLeft;
    }
    internal bool Belongs(TideLord lord) => lord != null && (uint)Owner<Main.maxNPCs && Owner==lord.NPC.whoAmI &&
        Number==lord.Index && stamp!=0 && stamp==lord.StormStamp;
    bool Linked(TideLord lord) => Span>0 && Belongs(lord) && phase==(int)lord.NPC.ai[1] && lord.StormLive;
    public sealed override bool ShouldUpdatePosition() => false;
    public sealed override bool? CanHitNPC(NPC target) => false;
    public sealed override bool? CanDamage() => !Canceled && Live && Linked(Captain) ? null : false;
    public sealed override bool CanHitPlayer(Player player) => CanDamage()!=false;
    public sealed override bool? Colliding(Rectangle box, Rectangle target)
        => CanDamage()!=false && Hits(target.Center.ToVector2(),target.Size()*.5f);
    public override void OnHitPlayer(Player player,Player.HurtInfo hit) => StormStage.Contact(player,hit,V,Number);
    internal bool Answerable(int id) => Owner==id && Ordinary && Projectile.hostile &&
        Projectile.damage>0 && Projectile.active && CanDamage()!=false;
    internal void Clear()
    {
        Canceled=true;
        Projectile.Kill();
    }
    public sealed override void AI()
    {
        if (!Linked(Captain)) {
            if (Host || ++waiting>18) Clear();
            return;
        }
        waiting=0;
        Projectile.ai[2]++;
        if (Frame>=Span) { Projectile.Kill(); return; }
        Step();
    }
    public sealed override bool PreDraw(ref Color lightColor)
    {
        if (Linked(Captain) && Frame>=-Warning && !Canceled) Render(Main.spriteBatch,Main.screenPosition);
        return false;
    }
    public sealed override void OnKill(int timeLeft) => Finish();
}

// Ordinary fire can be grazed and countered. Structural threats (the claw,
// a charge, a pillar or a break in the floor) are never counted as bullets.
internal enum StormAmmo : byte { Salt, Roller, Violet, Dew, Down, Glaze, Fireclay, Ember, Slag, Needle, Hail, Ball, Shell, Kernel, Mica, Spray, Tide, Pearl, Shard, Cinder, Wick, Oil, Fry, Reed, Ruby }

public sealed partial class StormRound : StormHazard
{
    StormAmmo Ammo => (StormAmmo)Kind;
    bool AlongGround=>Ammo is StormAmmo.Roller or StormAmmo.Slag or StormAmmo.Tide or StormAmmo.Oil;
    protected override bool Ordinary => !AlongGround;
    // A shattering lamp and a punch can both land on a one-way
    // platform. The impact and the two oil fronts are separate hits.
    // Let the fronts clear their origin just like the airborne shots.
    protected override bool Live => base.Live && Launched;
    Vector2 last, launch;
    float gravity;
    int hops;
    EffectInstance trail;
    internal static void Fire(TideLord from, StormAmmo ammo, Vector2 at, Vector2 velocity,
        float radius, int duration, float damage = 1, float gravity = 0, int bounces = 0, int delay = 0)
    {
        var orb=Spawn<StormRound>(from,at,velocity,(int)ammo,damage,delay,duration,radius);
        if (orb==null) return;
        orb.launch=velocity;
        orb.gravity=gravity;
        orb.hops=bounces;
        orb.last=at;
    }
    protected override void Pack(BinaryWriter w)
    {
        w.Write(launch.X); w.Write(launch.Y); w.Write(gravity); w.Write((byte)hops);
        w.Write(last.X); w.Write(last.Y);
    }
    protected override void Unpack(BinaryReader r)
    {
        launch=new(r.ReadSingle(),r.ReadSingle()); gravity=r.ReadSingle(); hops=r.ReadByte();
        last=new(r.ReadSingle(),r.ReadSingle());
    }
    internal override void Protect(Vector2 camera)
    {
        if (Frame>=0) CuePocket.Guard(last-camera,Here+V*.5f-camera,Radius+7,.92f);
    }
    internal override bool Hits(Vector2 point,Vector2 half) => StormMath.Test(point,half,last,Here,Radius);

    protected override void Step()
    {
        last=Here;
        if (Frame < 0) return;
        if (AlongGround) {
            float contact=StormMath.FloorAt(Here.X+V.X,Here.Y+Radius,17,25);
            if (!float.IsFinite(contact) || Collision.SolidCollision(Here+new Vector2(V.X-2,-4),4,4)) {
                Projectile.Kill();
                return;
            }
            Here=new(Here.X+V.X,contact-Radius);
        } else {
            if (gravity!=0) {
                V+=new Vector2(0,gravity);
                var below=StormMath.FloorAt(Here.X+V.X,Here.Y+Radius,1,V.Y);
                if (V.Y>0 && float.IsFinite(below)) {
                    if (hops<=0) { Projectile.Kill(); return; }
                    --hops;
                    V=new(V.X*.88f,-Min(7,Abs(V.Y)*.69f));
                    Here=new(Here.X,below-Radius);
                    if (Host) Projectile.netUpdate=true;
                    StormStage.Fx("Harbour/Chip",Here,V.ToRotation(),.42f);
                }
            }
            Here+=V;
        }
        Projectile.rotation=V.ToRotation();
        if (!EffectManager.CanRun) return;
        Follow();
    }

    void Follow()
    {
        string name=Ammo switch {
            StormAmmo.Roller => "Stormtide/Breakwater",
            StormAmmo.Violet => "Stormtide/Seed",
            StormAmmo.Dew => "Stormtide/Gilt",
            StormAmmo.Down => "Stormtide/Draft",
            StormAmmo.Glaze => "Stormtide/Frit",
            StormAmmo.Fireclay => "Stormtide/Fireclay",
            StormAmmo.Ember => "Stormtide/Coal",
            StormAmmo.Slag => "Stormtide/Harrow",
            StormAmmo.Needle => "Stormtide/Rime",
            StormAmmo.Hail => "Stormtide/Knuckle",
            StormAmmo.Ball => "Stormtide/Grape",
            StormAmmo.Shell => "Stormtide/HotShell",
            StormAmmo.Kernel => "Stormtide/Pollen",
            StormAmmo.Mica => "Stormtide/Fleck",
            StormAmmo.Spray => "Stormtide/Needlefish",
            StormAmmo.Tide => "Stormtide/Undertow",
            StormAmmo.Pearl => "Stormtide/Nacre",
            StormAmmo.Shard => "Stormtide/Stalactite",
            StormAmmo.Cinder => "Stormtide/Clinker",
            StormAmmo.Wick => "Stormtide/Match",
            StormAmmo.Oil => "Stormtide/Kindle",
            StormAmmo.Fry => "Stormtide/Fry",
            StormAmmo.Reed => "Stormtide/Reed",
            StormAmmo.Ruby => "Stormtide/Ruby",
            _ => "Stormtide/Quartz"
        };
        var angle=AlongGround ? 0 : Projectile.rotation;
        float scale=Radius/(AlongGround?12:7);
        if (trail==null || !trail.IsAlive() || Frame%28==0) {
            trail?.Stop();
            // Both well shots and the crossing shards pass through live
            // columns. Draw them over the water and rims, below the player.
            var layer=Ammo is StormAmmo.Pearl or StormAmmo.Shard ? EffectRenderLayer.FrontProjectiles : EffectRenderLayer.BehindProjectiles;
            trail=StormStage.Emit(name,Here,layer,6,Projectile.identity);
        }
        float facing=AlongGround && V.X<0 ? -1 : 1;
        trail?.SetPosition(Here).SetRotation(angle).SetScale(new Vector3(facing*scale,scale,1));
    }
    protected override void Finish() => trail?.Stop();
    protected override void Render(SpriteBatch batch,Vector2 camera)
    {
        var at=Here-camera;
        if (Frame<0) {
            StormCue.DrawIn(batch,at,launch.SafeNormalize(Vector2.UnitX),Radius*2.4f,StormCue.Light,1+Frame/(float)Max(1,Warning));
            return;
        }
        if (trail?.IsAlive()==true) return;
        var u=V.SafeNormalize(Vector2.UnitX);
        var hue=Ammo switch {
            StormAmmo.Roller => new Color(255,156,58),
            StormAmmo.Violet => new Color(197,140,255),
            StormAmmo.Dew => ReedMother.Honey,
            StormAmmo.Down => new Color(111,223,244),
            StormAmmo.Glaze => KilnMistress.Ivory,
            StormAmmo.Fireclay => KilnMistress.Heart,
            StormAmmo.Ember or StormAmmo.Slag => BlackGlass.Heat,
            StormAmmo.Needle or StormAmmo.Hail => Hoarfrost.Sleet,
            StormAmmo.Ball => Windlass.Brass,
            StormAmmo.Shell => Windlass.GlassBlue,
            StormAmmo.Kernel => Heartwood.Resin,
            StormAmmo.Mica => HighNoon.Gold,
            StormAmmo.Spray => Cloudpass.Foam,
            StormAmmo.Tide => Cloudpass.Sky,
            StormAmmo.Pearl => SoundingGlass.Lilac,
            StormAmmo.Shard => SoundingGlass.Ice,
            StormAmmo.Cinder => AshBearer.Orange,
            StormAmmo.Wick => AshBearer.Honey,
            StormAmmo.Oil => AshBearer.Red,
            StormAmmo.Fry => SecondHand.Aqua,
            StormAmmo.Reed => Maestro.Ivory,
            StormAmmo.Ruby => Maestro.Carmine,
            _ => new Color(76,225,214)
        };
        // A readable chiselled cross-section if a driver cannot draw
        // Effekseer. Never place a fallback square over frame zero.
        var n=new Vector2(-u.Y,u.X);
        int width=Math.Max(2,(int)Round(Radius));
        bool grounded=AlongGround;
        if (grounded) n=Vector2.UnitY;
        for(int i=-width;i<=width;++i) {
            float h=i/(float)width, f=1-h*h;
            float tail=grounded ? 1.2f+.52f*h : 1.30f;
            float nose=grounded ? .75f+.17f*h : .91f;
            Vector2 c=at+n*i;
            var left=c-u*Radius*(f*tail+.09f);
            var right=c+u*Radius*(.11f+f*nose);
            Ink.Line(batch,left-u,right+u,1.4f,StormCue.Black);
            float heat=Math.Clamp(f*.7f-h*.47f,.08f,1);
            Ink.Line(batch,left,right,1.4f,Color.Lerp(StormCue.Black,hue,heat));
            if(f>.56f) Ink.Line(batch,Vector2.Lerp(left,right,.65f+.10f*Sin(.55f*Frame)),right,1.4f,StormCue.Light*(f*.92f));
        }
    }
}

// A strike outside the body lives on the same measured joint the artist
// draws. It expires on a move change and has no independently aimed path.
public sealed class StormLimb : StormHazard
{
    int beat;
    Vector2 a,b;
    internal static void Reach(TideLord owner,int part,int frames,float damage = 1)
    {
        var attack=Spawn<StormLimb>(owner,owner.NPC.Center,Vector2.Zero,part,damage,0,frames,10);
        if (attack!=null) attack.beat=owner.Storm.Count;
    }
    protected override void Pack(BinaryWriter w)
    {
        w.Write(beat); w.Write(a.X); w.Write(a.Y); w.Write(b.X); w.Write(b.Y);
    }
    protected override void Unpack(BinaryReader r)
    {
        beat=r.ReadInt32();
        a=new(r.ReadSingle(),r.ReadSingle()); b=new(r.ReadSingle(),r.ReadSingle());
    }
    protected override void Step()
    {
        var fight=Captain.Storm;
        if (beat!=fight.Count || !fight.Limb(Kind,out a,out b,out Radius)) {
            Clear();
            return;
        }
        Here=(a+b)*.5f; V=b-a;
    }
    internal override void Protect(Vector2 camera) => CuePocket.Guard(a-camera,b-camera,Radius+9,.95f);
    internal override bool Hits(Vector2 point,Vector2 half) => StormMath.Test(point,half,a,b,Radius);
    protected override void Render(SpriteBatch batch,Vector2 camera) { }
}
