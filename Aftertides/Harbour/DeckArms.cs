using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Aftertides.Effects;
using static System.MathF;
using static Terraria.ModLoader.ModContent;
using Arm = Terraria.Player.CompositeArmStretchAmount;

namespace Aftertides;

internal enum Gun { Post, Line, Battery }

public abstract class DeckArm : HarbourItem
{
    internal abstract Gun Kind { get; }
    public override void SetDefaults()
    {
        (Item.width,Item.height,Item.damage,Item.useTime,Item.knockBack,Item.shootSpeed,Item.rare) = Kind switch {
            Gun.Post => (40,20,21,32,2.2f,14.2f,ItemRarityID.Green),
            Gun.Line => (70,22,53,25,4.8f,24f,ItemRarityID.Pink),
            _ => (58,24,129,41,7.2f,16.6f,ItemRarityID.Lime)
        };
        Item.DamageType = Kind == Gun.Battery ? DamageClass.Magic : DamageClass.Ranged;
        Item.shoot = ProjectileType<ShoulderGun>();
        Item.useStyle = ItemUseStyleID.Shoot;
        Item.mana = Kind == Gun.Battery ? 14 : 0;
        Item.useAnimation = Item.useTime;
        Item.noMelee = Item.noUseGraphic = Item.autoReuse = true;
        Item.value = Item.sellPrice(gold: 1+(int)Kind*2);
    }

    public override bool Shoot(Player player,EntitySource_ItemUse_WithAmmo source,Vector2 position,Vector2 velocity,
        int type,int damage,float knockback)
    {
        if (velocity.LengthSquared() > .25f)
            Projectile.NewProjectile(source,player.MountedCenter,velocity,type,damage,knockback,player.whoAmI,
                (int)Kind,Math.Max(3,player.itemAnimationMax));
        return false;
    }
}
public sealed class LetterPistol : DeckArm { internal override Gun Kind => Gun.Post; }
public sealed class RainHarpoon : DeckArm { internal override Gun Kind => Gun.Line; }
public sealed class LegionCannon : DeckArm { internal override Gun Kind => Gun.Battery; }

internal static class DeckSound
{
    internal static void Play(string sound,Vector2 position,float volume=1f)
    {
        if (!Main.dedServ)
            SoundEngine.PlaySound(new SoundStyle("Aftertides/Sounds/Harbour/"+sound) {
                Volume = volume, MaxInstances = 3, PitchVariance = .045f
            },position);
    }
}

// Hand, working point and trigger frame are shared by the draw and the
// owner-authoritative shot. Damage lives on the physical round alone.
internal readonly record struct GunPose(Vector2 Grip,Vector2 Mouth,Vector2 Axis,float Elbow,int Facing,string Body,Arm Stretch)
{
    internal static int Release(Gun gun, int duration) => Math.Clamp((int)MathF.Round(duration*
        (gun == Gun.Post ? .095f : gun == Gun.Line ? .16f : .245f)),1,duration-1);

    internal static GunPose At(Gun gun,int age,int duration,Vector2 forward,float gravity)
    {
        float late = age-Release(gun,duration);
        bool empty = gun == Gun.Line && late > 0 && age < duration*.78f;
        float arm = late < 0 ? late/Release(gun,duration) : 0;
        float elapsed = late/Math.Max(1,duration-Release(gun,duration));
        float recoil = elapsed <= 0 ? 0 : Math.Min(1,elapsed*11)*Exp(-elapsed*5);
        float returnStroke = elapsed < .35f ? 0 : Sin(MathHelper.Pi*(elapsed-.35f)/.65f);
        int side = forward.X < 0 ? -1 : 1;
        float pitch = gun switch {
            Gun.Line => -.115f*recoil + .11f*returnStroke,
            Gun.Post => -.51f*recoil+.055f*returnStroke,
            _ => -.38f*recoil+.075f*returnStroke
        };
        var axis = forward.RotatedBy(side*gravity*(pitch-.22f*arm));
        float elbow = Atan2(axis.Y*gravity,axis.X)-MathHelper.PiOver2 +
            side*(.22f+.57f*recoil);
        Arm pull = recoil > .38f ? Arm.ThreeQuarters : Arm.Full;
        return gun switch {
            Gun.Post => new(new(9,14),new(39,6),axis,elbow,side,"LetterPistol",pull),
            Gun.Line => new(new(23,15),new(44,8),axis,elbow,side,empty ? "HarpoonStock" : "RainHarpoon",pull),
            _ => new(new(10,16),new(57,9),axis,elbow,side,"LegionCannon",pull)
        };
    }
    internal int Sign(float gravity) => gravity<0 ? -Facing : Facing;
    internal Vector2 Nozzle(Vector2 wrist,float gravity) => wrist + Axis*(Mouth.X-Grip.X) +
        new Vector2(-Axis.Y,Axis.X)*((Mouth.Y-Grip.Y)*Sign(gravity));

    internal void Draw(SpriteBatch b,Vector2 wrist,float gravity,Color light)
    {
        var tex = Ink.Art("Harbour/"+Body);
        bool reverse = Sign(gravity) < 0;
        Vector2 pivot = reverse ? new(Grip.X,tex.Height-Grip.Y) : Grip;
        b.Draw(tex,wrist,null,Color.Lerp(light,Color.White,.17f),Axis.ToRotation(),pivot,1,
            reverse ? SpriteEffects.FlipVertically : SpriteEffects.None,0);
    }
}

public sealed class ShoulderGun : ModProjectile
{
    public override string Texture => "Aftertides/Assets/Harbour/LetterPistol";
    Gun Kind => (Gun)(int)Projectile.ai[0];
    int Duration => Math.Clamp((int)Projectile.ai[1],3,600);
    GunPose pose;
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 8;
        Projectile.timeLeft = 610;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.aiStyle = -1;
        Projectile.penetrate = -1;
    }

    public override bool? CanDamage() => false;
    public override bool ShouldUpdatePosition() => false;

    internal static Vector2 SafeMuzzle(Player p,Vector2 tip)
    {
        Vector2 start = p.MountedCenter;
        if (Collision.CanHitLine(start,1,1,tip,1,1) && !Collision.SolidCollision(tip-new Vector2(5),10,10)) return tip;
        // A gun pressed into a wall must never shoot through it.
        for (int step = 6; step > 0; --step) {
            Vector2 at = Vector2.Lerp(start,tip,step/7f);
            if (Collision.CanHitLine(start,1,1,at,1,1) && !Collision.SolidCollision(at-new Vector2(6),12,12)) return at;
        }
        return start;
    }

    public override void AI()
    {
        var q = Projectile;
        if ((uint)q.owner >= Main.maxPlayers || (uint)Kind>2 || !float.IsFinite(q.velocity.LengthSquared())) { q.Kill(); return; }
        var p = Main.player[q.owner];
        int age = (int)q.ai[2]++;
        if (!HarbourWorld.Live(p) || p.noItems || p.frozen || p.stoned || p.webbed ||
            p.HeldItem.ModItem is not DeckArm item || item.Kind != Kind || age >= Duration) { q.Kill(); return; }
        var dir = q.velocity.SafeNormalize(Vector2.UnitX*p.direction);
        pose = GunPose.At(Kind,age,Duration,dir,p.gravDir);
        p.heldProj = q.whoAmI;
        p.ChangeDir(pose.Facing);
        p.SetCompositeArmFront(true,pose.Stretch,pose.Elbow);
        if (Kind != Gun.Post) p.SetCompositeArmBack(true,Arm.Full,pose.Elbow-.18f*pose.Facing);
        q.Center = p.GetFrontHandPosition(pose.Stretch,pose.Elbow) + new Vector2(0,p.gfxOffY);
        q.rotation = pose.Axis.ToRotation();
        p.itemRotation = (pose.Axis*p.direction).ToRotation();
        int release = GunPose.Release(Kind,Duration);
        Vector2 tip = pose.Nozzle(q.Center,p.gravDir);
        if (age < release && Kind == Gun.Battery && !Main.dedServ) {
            if (age == 0) DeckSound.Play("Charge",tip,.46f);
            Lighting.AddLight(tip,new Vector3(.17f,.76f,.56f)*(age/(float)release));
        }
        if (age != release) return;
        tip = SafeMuzzle(p,tip);
        if (!Main.dedServ) {
            if (Kind == Gun.Battery) Foredeck.Play("Salvo",tip,dir);
            else Foredeck.Flash(tip,dir,Kind == Gun.Line,1);
            DeckSound.Play(Kind switch { Gun.Post => "Snap", Gun.Line => "Valve", _ => "Boom" },tip,.86f);
        }
        if (q.owner != Main.myPlayer) return;
        Projectile.NewProjectile(q.GetSource_FromThis(),tip,q.velocity/DeckRound.Updates(Kind),ProjectileType<DeckRound>(),
            q.damage,q.knockBack,q.owner,(int)Kind);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (pose.Body == null) return false;
        var p = Main.player[Projectile.owner];
        var b = Main.spriteBatch;
        Vector2 grip = Projectile.Center-Main.screenPosition;
        pose.Draw(b,grip,p.gravDir,lightColor);
        if (Kind == Gun.Battery && Projectile.ai[2]<=GunPose.Release(Kind,Duration))
            HarbourShot.Cue(b,pose.Nozzle(grip,p.gravDir),pose.Axis,Projectile.ai[2]/GunPose.Release(Kind,Duration),false,Watch.Lights);
        return false;
    }
}
