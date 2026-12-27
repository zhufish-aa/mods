using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using static Terraria.ModLoader.ModContent;

namespace Aftertides;

public sealed class BeachPack : HarbourItem
{
    public override void SetDefaults() => Gear(ItemRarityID.Green,1);
    public override void UpdateAccessory(Player player, bool hideVisual)
    {
        player.GetModPlayer<HarbourPlayer>().Pack = true;
        player.accOreFinder = true;
    }
}

public sealed class QuietMask : HarbourItem
{
    public override void SetDefaults() => Gear(ItemRarityID.Pink,3);
    public override void UpdateAccessory(Player player, bool hideVisual)
    {
        player.GetModPlayer<HarbourPlayer>().Diver = true;
        player.accDivingHelm = true;
        player.arcticDivingGear = true;
    }
}

public sealed class CoralHeart : HarbourItem
{
    public override void SetDefaults()
    {
        Gear(ItemRarityID.LightPurple,4);
        Item.defense = 3;
    }
    public override void UpdateAccessory(Player player, bool hideVisual)
    {
        player.statLifeMax2 += 20;
        if (player.wet && !player.lavaWet && !player.honeyWet) player.lifeRegen += 4;
        else player.lifeRegen += 1;
    }
    public override void AddRecipes() => CreateRecipe().AddIngredient<PearlBlank>(1).AddIngredient<UpwellingCoral>(3)
        .AddIngredient(ItemID.Ruby,2).AddTile(TileID.MythrilAnvil).Register();
}

public sealed class CrystalPick : HarbourItem
{
    public override void SetDefaults()
    {
        Item.width = 36; Item.height = 36;
        Item.pick = 59;
        Item.tileBoost = 1;
        Item.damage = 9;
        Item.DamageType = DamageClass.Melee;
        Item.knockBack = 2.1f;
        Item.useStyle = ItemUseStyleID.Swing;
        Item.useTime = 9; Item.useAnimation = 18;
        Item.useTurn = Item.autoReuse = true;
        Item.UseSound = SoundID.Item1;
        Item.rare = ItemRarityID.Green;
        Item.value = Item.sellPrice(gold: 1);
    }
}

public sealed class SaltPurse : HarbourItem
{
    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 3;
    public override void SetDefaults()
    {
        Stack(ItemRarityID.Green, Item.sellPrice(silver: 32));
        Item.consumable = true;
    }
    public override bool CanRightClick() => true;
    public override void ModifyItemLoot(ItemLoot loot)
    {
        loot.Add(ItemDropRule.Common(ItemType<SaltAzurite>(),1,22,32));
        loot.Add(ItemDropRule.Common(ItemID.SpelunkerPotion,1,1,2));
        loot.Add(ItemDropRule.Common(ItemID.Sapphire,3,1,3));
    }
}

public sealed class ReefRod : HarbourItem
{
    public override void SetDefaults()
    {
        Item.CloneDefaults(ItemID.FiberglassFishingPole);
        Item.fishingPole = 29;
        Item.shootSpeed = 14;
        Item.rare = ItemRarityID.Green;
        Item.value = Item.sellPrice(gold: 1);
    }
    public override void AddRecipes() => CreateRecipe().AddIngredient<BrineShell>(10)
        .AddIngredient<CloudDown>(4).AddIngredient(ItemID.Wood,15).AddTile(TileID.Anvils).Register();
}

public abstract class HarbourHook : HarbourItem
{
    protected abstract bool Kite { get; }
    public override void SetDefaults()
    {
        Item.CloneDefaults(ItemID.AmethystHook);
        Item.shoot = Kite ? ProjectileType<LongClasp>() : ProjectileType<ReefClasp>();
        Item.width = Item.height = 32;
        Item.shootSpeed = Kite ? 22f : 16.5f;
        Item.rare = Kite ? ItemRarityID.Pink : ItemRarityID.Green;
        Item.value = Item.sellPrice(gold: Kite ? 3 : 1);
    }
}

public sealed class TideLine : HarbourHook
{
    protected override bool Kite => false;
    public override void AddRecipes() => CreateRecipe().AddIngredient<BrineShell>(7)
        .AddIngredient(ItemID.Chain,8).AddIngredient<SaltAzurite>(5).AddTile(TileID.Anvils).Register();
}

public sealed class KiteClasp : HarbourHook { protected override bool Kite => true; }

public abstract class HarbourClasp : ModProjectile
{
    protected abstract bool Kite { get; }
    public override string Texture => "Aftertides/Assets/Harbour/" + (Kite ? "KiteClasp" : "TideLine");
    public override void SetStaticDefaults() => ProjectileID.Sets.SingleGrappleHook[Type] = true;
    public override void SetDefaults()
    {
        Projectile.CloneDefaults(ProjectileID.GemHookAmethyst);
        Projectile.width = Projectile.height = 18;
    }
    public override bool? CanDamage() => false;
    public override float GrappleRange() => Kite ? 676 : 390;
    public override void NumGrappleHooks(Player player, ref int numHooks) => numHooks = 1;
    public override void GrapplePullSpeed(Player player, ref float speed) => speed = Kite ? 16.5f : 12;
    public override void GrappleRetreatSpeed(Player player, ref float speed) => speed = Kite ? 26 : 19;
    public override bool PreDrawExtras()
    {
        var hand = Main.player[Projectile.owner].MountedCenter;
        Vector2 v = hand - Projectile.Center;
        float d = v.Length();
        if (!float.IsFinite(d) || d is < 8 or > 1080) return false;
        var tex = Ink.Art("Cloudbank/Lacing");
        int count = (int)MathF.Ceiling(d / 11);
        Vector2 scale = new(d / (count*12),Kite ? .84f : .74f);
        Color material = Kite ? new Color(178,211,255) : new Color(255,197,126);
        float angle = v.ToRotation();
        for (int i=0; i<count; i++) {
            Vector2 at = Projectile.Center + v*((i+.5f)/count);
            var light = Lighting.GetColor(at.ToTileCoordinates());
            Main.spriteBatch.Draw(tex,at-Main.screenPosition,new Rectangle(0,(i&3)*8,12,8),
                Color.Lerp(light,material,.52f),angle,new Vector2(6,4),scale,SpriteEffects.None,0);
        }
        return false;
    }
    public override bool PreDraw(ref Color lightColor)
    {
        var tex = Ink.Art("Harbour/" + (Kite ? "KiteClasp" : "TideLine"));
        float rotation = (Projectile.Center-Main.player[Projectile.owner].MountedCenter).ToRotation();
        Main.spriteBatch.Draw(tex,Projectile.Center-Main.screenPosition,null,Color.Lerp(lightColor,Color.White,.43f),
            rotation+(Kite ? -2.28f : 1.10f),tex.Size()*.5f,.77f,SpriteEffects.None,0);
        return false;
    }
}
public sealed class ReefClasp : HarbourClasp { protected override bool Kite => false; }
public sealed class LongClasp : HarbourClasp { protected override bool Kite => true; }

[AutoloadEquip(EquipType.Wings)]
public sealed class SailingWing : HarbourItem
{
    public override void SetStaticDefaults() => ArmorIDs.Wing.Sets.Stats[Item.wingSlot] = new WingStats(116,6.5f,1.14f);
    public override void SetDefaults() => Gear(ItemRarityID.Pink,3);
    public override void VerticalWingSpeeds(Player p,ref float down,ref float up,ref float cap,ref float peak,ref float constant)
    {
        down = .75f;
        up = .15f;
        cap = 1;
        peak = 1.7f;
        constant = .09f;
    }
    public override void UpdateAccessory(Player player,bool hideVisual)
    {
        if (player.controlJump && !player.controlDown && player.velocity.Y*player.gravDir > 0 &&
            player.wingTime <= 0 && !player.mount.Active && !player.wet) {
            player.slowFall = true;
            player.maxFallSpeed = Math.Min(player.maxFallSpeed,3.2f);
        }
    }
    public override void AddRecipes() => CreateRecipe().AddIngredient<HangingDew>(12).AddIngredient<CloudDown>(6)
        .AddIngredient(ItemID.SoulofFlight,15).AddTile(TileID.MythrilAnvil).Register();
}
