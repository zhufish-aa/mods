using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Aftertides.Effects;
using static Terraria.ModLoader.ModContent;

namespace Aftertides;

public sealed class DeckRound : ModProjectile
{
    public override string Texture => "Aftertides/Assets/Harbour/Shell";
    Gun Kind => (Gun)(int)Projectile.ai[0];
    bool Lodged => Projectile.ai[1] != 0;
    internal static int Updates(Gun kind) => kind == Gun.Line ? 4 : 2;
    internal static int Travel(Gun kind) => kind == Gun.Post ? 48 : kind == Gun.Line ? 43 : 49;
    EffectInstance plume;

    public override void SetDefaults()
    {
        var q = Projectile;
        q.width = q.height = 10;
        q.friendly = true;
        q.ignoreWater = true;
        q.tileCollide = true;
        q.aiStyle = -1;
        q.penetrate = 1;
        q.usesLocalNPCImmunity = true;
        q.localNPCHitCooldown = -1;
        q.timeLeft = 180;
    }
    public override void OnSpawn(Terraria.DataStructures.IEntitySource source)
    {
        var q = Projectile;
        q.DamageType = Kind == Gun.Battery ? DamageClass.Magic : DamageClass.Ranged;
        if (Kind == Gun.Line) q.penetrate = 4;
        if (Kind == Gun.Battery) q.Resize(16,16);
        q.extraUpdates = Lodged ? 0 : Updates(Kind)-1;
        q.timeLeft = Lodged ? 480 : Travel(Kind)*Updates(Kind);
        q.rotation = q.velocity.ToRotation();
    }
    public override bool? CanDamage() => Lodged ? false : null;

    public override void AI()
    {
        var q = Projectile;
        if ((uint)q.owner >= Main.maxPlayers || (uint)Kind > 2) { q.Kill(); return; }
        if (Lodged) {
            q.extraUpdates = 0;
            q.tileCollide = q.friendly = false;
            q.velocity = Vector2.Zero;
            if (!Main.dedServ) {
                Lighting.AddLight(q.Center,new Vector3(1.18f,.56f,.19f)*Math.Min(1,q.timeLeft*.025f));
                if (q.timeLeft%11 == 0) {
                    var d = Dust.NewDustPerfect(q.Center,DustID.Torch,new Vector2(.18f,-1.6f),0,default,.78f);
                    d.noGravity = true;
                }
            }
            return;
        }
        q.rotation = q.velocity.ToRotation();
        if (Main.dedServ) return;
        if (q.localAI[0]++ == 0 && !Glass.Quiet && EffectManager.CanRun) {
            string key = Kind switch { Gun.Post => "Ember", Gun.Line => "Slipstream", _ => "Furnace" };
            plume = Foredeck.Emit(key,q.Center,EffectRenderLayer.BehindProjectiles,
                12,q.identity).AttachToProjectile(q,default,true);
        }
        Lighting.AddLight(q.Center,Glass.Flash * (Kind switch {
            Gun.Post => new Vector3(.95f,.37f,.11f), Gun.Line => new Vector3(.13f,.45f,.69f),
            _ => new Vector3(.13f,.85f,.48f)
        }));
    }

    void Contact(Vector2 direction,int omit)
    {
        var q = Projectile;
        if (Kind == Gun.Battery && q.owner == Main.myPlayer && q.ai[2] == 0) {
            q.ai[2] = 1;
            Projectile.NewProjectile(q.GetSource_FromThis(),q.Center,Vector2.Zero,ProjectileType<BroadsideShock>(),
                (int)(q.damage*.66f),q.knockBack*.66f,q.owner,omit);
        }
        if (Main.dedServ) return;
        string effect = Kind switch { Gun.Post => "Chip", Gun.Line => "Pierce", _ => "Breach" };
        var facing = direction.SafeNormalize(Vector2.UnitX);
        if (!Foredeck.Play(effect,q.Center,facing)) {
            var dust = Kind switch { Gun.Post => DustID.Torch, Gun.Line => DustID.IceTorch, _ => DustID.GreenTorch };
            for (int i = -2; i<=2; i++) Dust.NewDustPerfect(q.Center,dust,
                facing.RotatedBy(.41f*i)*(4.4f-Math.Abs(i)),0,default,1.1f).noGravity = true;
        }
        DeckSound.Play(Kind switch { Gun.Post => "Tack", Gun.Line => "Shiver", _ => "Break" },q.Center,.72f);
    }

    public override void OnHitNPC(NPC target,NPC.HitInfo hit,int damageDone)
    {
        if (Kind == Gun.Post) target.AddBuff(BuffID.OnFire,150);
        Contact(Projectile.velocity,target.whoAmI);
        if (Kind == Gun.Line) Projectile.damage = Math.Max(1,(int)(Projectile.damage*.85f));
    }
    public override bool OnTileCollide(Vector2 oldVelocity)
    {
        var q = Projectile;
        Contact(-oldVelocity,-1);
        if (Kind != Gun.Post) return true;
        plume?.Stop();
        q.velocity = Vector2.Zero;
        q.ai[1] = 1;
        q.extraUpdates = 0;
        q.friendly = q.tileCollide = false;
        q.timeLeft = 480;
        q.netUpdate = true;
        if (q.owner == Main.myPlayer) {
            // Limit light left on a wall even with extreme use-speed bonuses.
            int count = 0;
            Projectile oldest = null;
            foreach (var v in Main.ActiveProjectiles) {
                if (q == v || v.owner != q.owner || v.type != Type || v.ai[1] == 0) continue;
                if (oldest == null || v.timeLeft < oldest.timeLeft) oldest = v;
                count++;
            }
            if (count>=3) oldest?.Kill();
        }
        return false;
    }
    public override void OnKill(int timeLeft) => plume?.Stop();
    public override bool PreDraw(ref Color lightColor)
    {
        var q = Projectile;
        var b = Main.spriteBatch;
        var at = q.Center-Main.screenPosition;
        if (Kind == Gun.Post) {
            float fade = Lodged ? Math.Min(1,q.timeLeft*.025f) : 1;
            Ink.Haze(b,at,new Color(255,110,37),.79f*fade*(Lodged ? 1 : Glass.Flash),Lodged ? 22 : 13);
            Ink.Line(b,at,at-q.rotation.ToRotationVector2()*(Lodged ? 4 : 10),3,new Color(255,225,154)*fade);
            return false;
        }
        bool bolt = Kind == Gun.Line;
        var art = Ink.Art(bolt ? "Harbour/Bolt" : "Harbour/Shell");
        b.Draw(art,at,null,bolt ? Color.White : new Color(145,249,193),q.rotation,
            bolt ? new Vector2(35,4) : art.Size()*.5f,1,SpriteEffects.None,0);
        if (!bolt) Ink.Haze(b,at,new Color(89,255,198),.62f*Glass.Flash,11);
        return false;
    }
}

public sealed class BroadsideShock : ModProjectile
{
    public override string Texture => "Aftertides/Assets/FX/Pixel";
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 148;
        Projectile.aiStyle = -1;
        Projectile.timeLeft = 3;
        Projectile.penetrate = -1;
        Projectile.friendly = true;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.hide = true;
        Projectile.DamageType = DamageClass.Magic;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
    }
    // The struck target already took the direct hit. The aftershock affects
    // exposed neighbours only, never a second hit on another worm segment.
    public override bool? CanHitNPC(NPC target)
    {
        int old = (int)Projectile.ai[0];
        if (old == target.whoAmI) return false;
        if ((uint)old<Main.maxNPCs && target.realLife >= 0 &&
            (target.realLife == old || target.realLife == Main.npc[old].realLife)) return false;
        return Collision.CanHitLine(Projectile.Center,1,1,target.Center,1,1) ? null : false;
    }
    public override bool? Colliding(Rectangle box,Rectangle target) =>
        Vector2.DistanceSquared(Projectile.Center,target.ClosestPointInRect(Projectile.Center))<=74*74;
}
