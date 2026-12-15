using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace Aftertides;

public abstract class StationKit : ModItem
{
    public abstract int Shore { get; }
    public override string Texture => "Aftertides/Assets/Islets/Map" + Shore;
    public override void SetDefaults()
    {
        Item.DefaultToPlaceableTile(IsletPost.Station(Shore));
        Item.width = 40; Item.height = 38; Item.rare = ItemRarityID.Blue; Item.value = 0;
    }
    public override void AddRecipes()
    {
        CreateRecipe().AddRecipeGroup(RecipeGroupID.Wood, 12)
            .AddIngredient(ItemID.StoneBlock, 10).AddIngredient(ItemID.Glass, 4)
            .AddIngredient(IsletPost.Ingredient(Shore), Shore == 0 ? 18 : 2)
            .AddTile(TileID.WorkBenches).DisableDecraft().Register();
    }
    public override void ModifyTooltips(List<TooltipLine> lines)
    {
        string day = IsletPost.Has(2 * Shore) ? Atlas.L("朝笺已收", "Day posted") : Atlas.L("朝笺待收", "Day pending");
        string night = IsletPost.Has(2 * Shore + 1) ? Atlas.L("夜笺已收", "Night posted") : Atlas.L("夜笺待收", "Night pending");
        lines.Add(new TooltipLine(Mod, "Postmarks", $"{day} · {night} · {IsletPost.Stamps}/8")
            { OverrideColor = IsletPost.Tint(Shore) });
    }
}
public sealed class SwallowmastKit : StationKit { public override int Shore => 0; }
public sealed class ReedglassKit : StationKit { public override int Shore => 1; }
public sealed class SlumberwhaleKit : StationKit { public override int Shore => 2; }
public sealed class AsterwheelKit : StationKit { public override int Shore => 3; }

public abstract class MasonryKit : ModItem
{
    public abstract int Shore { get; }
    public override string Texture => "Aftertides/Assets/Islets/Brick" + Shore;
    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 100;
    public override void SetDefaults()
    {
        Item.DefaultToPlaceableTile(IsletPost.Masonry(Shore));
        Item.width = Item.height = 20; Item.value = 0;
    }
    public override void AddRecipes() => CreateRecipe(24).AddIngredient(ItemID.StoneBlock, 24)
        .AddIngredient(IsletPost.Ingredient(Shore), Shore == 0 ? 6 : 1)
        .AddTile(TileID.WorkBenches).DisableDecraft().Register();
}
public sealed class KeelBrick : MasonryKit { public override int Shore => 0; }
public sealed class GardenBrick : MasonryKit { public override int Shore => 1; }
public sealed class ScrimshawBrick : MasonryKit { public override int Shore => 2; }
public sealed class StarvaultBrick : MasonryKit { public override int Shore => 3; }

public abstract class MemoryGlobe : ModItem
{
    public abstract int Shore { get; }
    public override string Texture => "Aftertides/Assets/Islets/Bottle" + Shore;
    public override void SetDefaults()
    {
        Item.DefaultToPlaceableTile(IsletPost.Diorama(Shore));
        Item.width = Item.height = 36;
        Item.rare = ItemRarityID.Green; Item.value = 0;
    }

    // A recovered set can always be rebuilt, including by friends who missed a
    // world's first delivery. No second resource parcel or sale value.
    public override void AddRecipes() => CreateRecipe().AddIngredient(ItemID.Glass, 4)
        .AddRecipeGroup(RecipeGroupID.Wood, 3).AddIngredient(ItemID.Torch)
        .AddCondition(Language.GetText("Mods.Aftertides.Conditions.SkyPost" + Shore),
            () => IsletPost.Has(2 * Shore) || IsletPost.Has(2 * Shore + 1))
        .AddTile(TileID.WorkBenches).DisableDecraft().Register();
}
public sealed class BottledSail : MemoryGlobe { public override int Shore => 0; }
public sealed class BottledReeds : MemoryGlobe { public override int Shore => 1; }
public sealed class BottledWhale : MemoryGlobe { public override int Shore => 2; }
public sealed class BottledOrbit : MemoryGlobe { public override int Shore => 3; }

public sealed class Letterwind : ModBuff
{
    public override string Texture => "Aftertides/Assets/Islets/Letterwind";
    public override void Update(Player p, ref int buffIndex)
    {
        p.noFallDmg = true;
        if (Main.dayTime) p.moveSpeed += .12f;
        else p.findTreasure = true;
    }
}

public sealed class Letterwhistle : ModItem
{
    public override string Texture => "Aftertides/Assets/Islets/Letterwhistle";
    public override void SetDefaults()
    {
        Item.DefaultToVanitypet(ModContent.ProjectileType<CourierSwallow>(), ModContent.BuffType<LetterwingBond>());
        Item.width = 34; Item.height = 32; Item.rare = ItemRarityID.Orange; Item.value = 0;
    }
    public override bool? UseItem(Player p)
    {
        if (p.whoAmI == Main.myPlayer) p.AddBuff(Item.buffType, 3600);
        return true;
    }
    public override bool Shoot(Player p, EntitySource_ItemUse_WithAmmo source, Vector2 position,
        Vector2 velocity, int type, int damage, float knockback) => false;
    public override void AddRecipes() => CreateRecipe().AddIngredient(ItemID.Cobweb, 6)
        .AddIngredient(ItemID.Glass, 2).AddIngredient(ItemID.FallenStar)
        .AddCondition(Language.GetText("Mods.Aftertides.Conditions.SkyPostComplete"), () => IsletPost.Stamps == 8)
        .AddTile(TileID.WorkBenches).DisableDecraft().Register();
}

public sealed class LetterwingBond : ModBuff
{
    public override string Texture => "Aftertides/Assets/Islets/LetterwingBond";
    public override void SetStaticDefaults() { Main.vanityPet[Type] = true; Main.buffNoTimeDisplay[Type] = true; }
    public override void Update(Player p, ref int buffIndex)
    {
        p.buffTime[buffIndex] = 18000;
        if (p.whoAmI != Main.myPlayer || p.dead) return;
        int type = ModContent.ProjectileType<CourierSwallow>();
        if (p.ownedProjectileCounts[type] == 0)
            Projectile.NewProjectile(p.GetSource_Buff(buffIndex), p.Center, Vector2.Zero, type, 0, 0, p.whoAmI);
    }
}

// A fork-tailed postbird. It arches above the wake at speed and folds its
// wings on the owner's shoulder after a pause. No hitbox, aura or combat AI.
public sealed class CourierSwallow : ModProjectile
{
    public override string Texture => "Aftertides/Assets/Islets/CourierSwallow";
    public override void SetStaticDefaults() { Main.projPet[Type] = true; Main.projFrames[Type] = 16; }
    public override void SetDefaults()
    {
        Projectile.width = 26; Projectile.height = 18;
        Projectile.tileCollide = false; Projectile.ignoreWater = true;
        Projectile.friendly = true; Projectile.penetrate = -1; Projectile.timeLeft = 5;
    }
    public override bool? CanDamage() => false;
    public override void AI()
    {
        if ((uint)Projectile.owner >= Main.maxPlayers) { Projectile.Kill(); return; }
        var p = Main.player[Projectile.owner];
        if (!p.active || p.dead || !p.HasBuff(ModContent.BuffType<LetterwingBond>())) return;
        Projectile.timeLeft = 3;
        float t = ++Projectile.localAI[0];
        if (p.velocity.LengthSquared() < .13f && !p.mount.Active && !p.pulley && !p.sleeping.isSleeping)
            Projectile.localAI[1] = Math.Min(300f, Projectile.localAI[1] + 1f);
        else Projectile.localAI[1] = 0;
        bool landing = Projectile.localAI[1] > 110;
        float flutter = MathF.Sin(t * .079f);
        var perch = p.Center + new Vector2(-p.direction * 26, -13 * p.gravDir + p.gfxOffY);
        var sail = p.Center + new Vector2(-p.direction * (52 + 13 * MathF.Sin(t * .041f)),
            (-46 + flutter * 10 + 6 * MathF.Sin(t * .035f)) * p.gravDir);
        var target = Vector2.Lerp(sail, perch, MathHelper.SmoothStep(0, 1,
            MathHelper.Clamp((Projectile.localAI[1] - 110f) / 38f, 0f, 1f)));
        var d = target - Projectile.Center;
        if (d.LengthSquared() > 1450 * 1450)
        {
            Projectile.Center = target;
            Projectile.velocity = Vector2.Zero;
            if (Projectile.owner == Main.myPlayer) Projectile.netUpdate = true;
        }
        else
        {
            var wanted = d.SafeNormalize(Vector2.Zero) * Math.Min(d.Length() * .135f, 21f);
            Projectile.velocity = Vector2.Lerp(Projectile.velocity, wanted, landing ? .32f : .16f);
        }
        bool perched = landing && Vector2.DistanceSquared(Projectile.Center, perch) < 3 * 3;
        if (perched) { Projectile.Center = perch; Projectile.velocity = Vector2.Zero; }
        Projectile.spriteDirection = landing || Math.Abs(Projectile.velocity.X) < 1.1f ?
            p.direction : Math.Sign(Projectile.velocity.X);
        Projectile.rotation = perched ? 0f : MathHelper.Clamp(Projectile.velocity.Y * .024f, -.30f, .30f) * Projectile.spriteDirection;
        Projectile.frame = perched ? 12 + (int)(t / 14 % 4) : (int)(t / 3 % 12);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        if ((uint)Projectile.owner >= Main.maxPlayers) return false;
        var p = Main.player[Projectile.owner];
        if (p.dead || !p.active || p.invis) return false;
        var tex = Ink.Art("Islets/CourierSwallow");
        var frame = new Rectangle(0, Projectile.frame * 40, 52, 40);
        var facing = Projectile.spriteDirection < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        if (p.gravDir < 0) facing |= SpriteEffects.FlipVertically;
        Main.EntitySpriteDraw(tex, Projectile.Center - Main.screenPosition, frame,
            Color.Lerp(lightColor, Color.White, .19f), Projectile.rotation, new Vector2(26, 20),
            Projectile.frame >= 12 ? .75f : 1f, facing);
        return false;
    }
}

