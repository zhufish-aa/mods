using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static Terraria.ModLoader.ModContent;

namespace Aftertides;

public sealed class GlowJar : HarbourItem
{
    public override void SetDefaults()
    {
        Item.DefaultToVanitypet(ProjectileType<GlowJelly>(),BuffType<JarLight>());
        Item.rare = ItemRarityID.Green;
        Item.value = Item.sellPrice(gold:1);
    }
    public override bool Shoot(Player p, Terraria.DataStructures.EntitySource_ItemUse_WithAmmo source,
        Vector2 position,Vector2 velocity,int type,int damage,float knockback)
    {
        p.AddBuff(Item.buffType,2);
        return false;
    }
}

public sealed class JarLight : HarbourBoon
{
    protected override string Icon => nameof(GlowJar);
    public override void SetStaticDefaults()
    {
        Main.buffNoTimeDisplay[Type] = true;
        Main.lightPet[Type] = true;
    }
    public override void Update(Player player,ref int buffIndex)
    {
        var owner = player.GetModPlayer<HarbourPlayer>();
        player.BuffHandle_SpawnPetIfNeededAndSetTime(buffIndex,ref owner.HasJelly,ProjectileType<GlowJelly>(),18000);
    }
}

public sealed class GlowJelly : ModProjectile
{
    public override string Texture => "Aftertides/Assets/Harbour/GlowJelly";
    public override void SetStaticDefaults()
    {
        Main.projPet[Type] = true;
        Main.projFrames[Type] = 6;
        ProjectileID.Sets.LightPet[Type] = true;
    }
    public override void SetDefaults()
    {
        Projectile.width = 20;
        Projectile.height = 22;
        Projectile.penetrate = -1;
        Projectile.friendly = true;
        Projectile.ignoreWater = true;
        Projectile.tileCollide = false;
        Projectile.aiStyle = -1;
        Projectile.timeLeft = 60;
    }
    public override bool? CanDamage() => false;
    public override void AI()
    {
        Projectile q = Projectile;
        if ((uint)q.owner >= Main.maxPlayers) { q.Kill(); return; }
        Player p = Main.player[q.owner];
        if (!p.active || p.dead || !p.GetModPlayer<HarbourPlayer>().HasJelly) {
            q.timeLeft = Math.Min(2,q.timeLeft);
            return;
        }
        q.timeLeft = 2;
        if (++q.frameCounter >= 6) { q.frameCounter = 0; q.frame = (q.frame+1)%6; }
        float pulse = (float)Main.GameUpdateCount * MathHelper.TwoPi/36;
        var target = p.MountedCenter + new Vector2(-38*p.direction,(-46+MathF.Sin(pulse)*5)*p.gravDir) + p.velocity*6;
        Vector2 offset = target-q.Center;
        if (offset.LengthSquared() > 900*900) {
            q.Center = target;
            q.velocity = p.velocity;
            if (q.owner == Main.myPlayer) q.netUpdate = true;
        } else {
            q.velocity = Vector2.Lerp(q.velocity,offset*.14f,.16f);
            q.velocity.Y += MathF.Cos(pulse)*.21f;
        }
        q.rotation = Math.Clamp(q.velocity.X*.026f,-.28f,.28f);
        q.spriteDirection = p.direction;
        Lighting.AddLight(q.Center,new Vector3(.36f,.89f,.86f)*(.89f+.07f*MathF.Sin(pulse)));
    }
    public override Color? GetAlpha(Color c) => Color.White;
    public override bool PreDraw(ref Color lightColor)
    {
        Ink.Haze(Main.spriteBatch,Projectile.Center-Main.screenPosition,new Color(94,224,212),.22f,25);
        return true;
    }
}

public abstract class HarbourSaddle : HarbourItem
{
    protected abstract bool Boat { get; }
    public override void SetDefaults()
    {
        Item.DefaultToMount(Boat ? MountType<BoatRide>() : MountType<CrabRide>());
        Item.useTime = Item.useAnimation = 20;
        Item.useStyle = ItemUseStyleID.HoldUp;
        Item.UseSound = SoundID.Item79;
        Item.noMelee = true;
        Item.rare = Boat ? ItemRarityID.Lime : ItemRarityID.Green;
        Item.value = Item.sellPrice(gold:Boat ? 5 : 1);
    }
}
public sealed class CrabSaddle : HarbourSaddle { protected override bool Boat => false; }
public sealed class GhostDinghy : HarbourSaddle
{
    protected override bool Boat => true;
    public override void AddRecipes() => CreateRecipe().AddIngredient<GhostTimber>(24).AddIngredient(ItemID.Silk,8)
        .AddIngredient(ItemID.SoulofFlight,6).AddTile(TileID.MythrilAnvil)
        .AddCondition(new Condition(Terraria.Localization.Language.GetText("Mods.Aftertides.Harbour.CaptainGate"),
            () => HarbourWorld.Defeated(KeeperKind.Captain))).Register();
}

public abstract class HarbourRider : HarbourBoon
{
    protected abstract int Ride { get; }
    public override void SetStaticDefaults()
    {
        Main.buffNoTimeDisplay[Type] = true;
        Main.buffNoSave[Type] = true;
    }
    public override void Update(Player player, ref int buffIndex)
    {
        player.mount.SetMount(Ride, player);
        player.buffTime[buffIndex] = 10;
    }
}
public sealed class CrabRider : HarbourRider
{
    protected override int Ride => MountType<CrabRide>();
    protected override string Icon => nameof(CrabSaddle);
}
public sealed class BoatRider : HarbourRider
{
    protected override int Ride => MountType<BoatRide>();
    protected override string Icon => nameof(GhostDinghy);
}

public abstract class HarbourRide : ModMount
{
    public override string Texture => "Aftertides/Assets/Harbour/"+Name;
    protected abstract bool Boat { get; }
    public override void SetStaticDefaults()
    {
        var m = MountData;
        m.buff = Boat ? BuffType<BoatRider>() : BuffType<CrabRider>();
        m.spawnDust = Boat ? DustID.GreenTorch : DustID.Sand;
        m.heightBoost = Boat ? 12 : 18;
        m.fallDamage = Boat ? 0 : .4f;
        m.runSpeed = Boat ? 8.8f : 5.65f;
        m.dashSpeed = Boat ? 10 : 5.65f;
        m.acceleration = Boat ? .17f : .29f;
        m.swimSpeed = Boat ? 11 : 4.5f;
        m.jumpHeight = Boat ? 12 : 14;
        m.jumpSpeed = Boat ? 6.1f : 5.85f;
        m.fatigueMax = m.flightTimeMax = 0;
        m.blockExtraJumps = true;
        m.totalFrames = 4;
        m.playerYOffsets = Boat ? new[] { 12,13,12,11 } : new[] { 13,12,13,14 };
        m.xOffset = 0;
        m.yOffset = Boat ? -3 : -1;
        m.playerHeadOffset = Boat ? 12 : 16;
        m.bodyFrame = 3;
        m.standingFrameCount = m.runningFrameCount = m.flyingFrameCount = m.inAirFrameCount = m.swimFrameCount = m.dashingFrameCount = 4;
        m.standingFrameDelay = Boat ? 12 : 18;
        m.runningFrameDelay = m.dashingFrameDelay = Boat ? 16 : 12;
        m.flyingFrameDelay = m.inAirFrameDelay = m.swimFrameDelay = 7;
        m.idleFrameCount = 0;
        if (!Main.dedServ) {
            var art = (Boat ? m.frontTexture : m.backTexture).Value;
            m.textureWidth = art.Width;
            m.textureHeight = art.Height;
        }
    }
    public override void Dismount(Player player,ref bool skipDust) => skipDust = true;
    public override void SetMount(Player player,ref bool skipDust) => skipDust = true;
}
public sealed class CrabRide : HarbourRide { protected override bool Boat => false; }
public sealed class BoatRide : HarbourRide
{
    protected override bool Boat => true;
    public override void UpdateEffects(Player p)
    {
        p.waterWalk2 = !p.controlDown;
        p.ignoreWater = true;
        p.noFallDmg = true;
        if (!Main.dedServ) Lighting.AddLight(p.Bottom-new Vector2(36*p.direction,14),.09f,.58f,.37f);
    }
}

public sealed partial class HarbourPlayer
{
    internal bool HasJelly;
    public override void PreUpdateMovement()
    {
        var p = Player;
        if (!p.mount.Active || p.dead || p.frozen || p.webbed || p.stoned || p.grappling[0] >= 0) return;
        if (p.mount.Type == MountType<CrabRide>()) Climb(p);
        if (p.mount.Type == MountType<BoatRide>()) Glide(p);
    }

    // Only velocity changes. Solid tiles, slopes, doorways, inverted gravity
    // and the rider's actual height still go through the vanilla solver.
    internal static void Climb(Player p)
    {
        if (p.controlLeft == p.controlRight || p.controlDown) return;
        int side = p.controlLeft ? -1 : 1;
        Vector2 along = new(side < 0 ? p.position.X-4 : p.Right.X, p.position.Y+3);
        if (!Collision.SolidCollision(along,4,p.height-6)) return;
        p.fallStart = (int)(p.position.Y / 16);
        if (p.controlUp || p.controlJump) {
            p.velocity.Y = -4.7f*p.gravDir;
        } else if (p.velocity.Y*p.gravDir > 0) p.velocity.Y = 0;
    }

    internal static void Glide(Player p)
    {
        if (p.lavaWet || p.honeyWet || p.controlDown) return;
        if (p.wet) {
            p.velocity.Y = Math.Max(-5.8f,p.velocity.Y*p.gravDir-.59f)*p.gravDir;
        } else if (p.controlJump && p.velocity.Y*p.gravDir > 1.4f) {
            p.velocity.Y = 1.4f*p.gravDir;
        }
    }
}
