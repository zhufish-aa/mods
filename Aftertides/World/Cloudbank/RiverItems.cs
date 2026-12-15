using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static Aftertides.Atlas;

namespace Aftertides;

// All five can be made before meeting the river. Register one of each in an
// empty world. A duplicate never silently redirects another player's route.
public abstract class RiverKit : ModItem
{
    public abstract int Dock { get; }
    public override string Texture => "Aftertides/Assets/Cloudbank/Kit" + Dock;
    public override void SetDefaults()
    {
        Item.DefaultToPlaceableTile(Cloudbank.Machine(Dock));
        Item.width = 38; Item.height = 42; Item.value = 0;
        Item.rare = ItemRarityID.Blue;
    }
    public override void AddRecipes()
    {
        var recipe = CreateRecipe().AddRecipeGroup(RecipeGroupID.Wood, 18).AddIngredient(ItemID.Glass, 5);
        switch (Dock) {
            case 0: recipe.AddIngredient(ItemID.Silk, 2); break;
            case 1: recipe.AddIngredient(ItemID.Chain, 6); break;
            case 2: recipe.AddIngredient(ItemID.WaterBucket); break;
            case 3: recipe.AddIngredient(ItemID.FallenStar, 2); break;
            case 4: recipe.AddIngredient(ItemID.Chain, 4).AddIngredient(ItemID.Torch, 3); break;
        }
        recipe.AddTile(TileID.WorkBenches).DisableDecraft().Register();
    }
    public override void ModifyTooltips(List<TooltipLine> lines)
    {
        lines.Add(new TooltipLine(Mod, "Network", L("各台相距 44～350 格，左右各留 20 格；放置后右键接通",
            "Keep stations 44–350 tiles apart; leave 20 tiles clear on each side. Right-click to link.")) {
            OverrideColor = Cloudbank.Tint(Dock)
        });
        if (Main.gameMenu || Main.myPlayer >= Main.maxPlayers) return;
        lines.Add(new TooltipLine(Mod, "Nearest", Cloudbank.Bearing(Dock, Main.LocalPlayer)));
    }
}
public sealed class SailKit : RiverKit { public override int Dock => 0; }
public sealed class MillKit : RiverKit { public override int Dock => 1; }
public sealed class WellKit : RiverKit { public override int Dock => 2; }
public sealed class SextantKit : RiverKit { public override int Dock => 3; }
public sealed class ScalesKit : RiverKit { public override int Dock => 4; }

public abstract class QuayMaterial : ModItem
{
    public abstract int Index { get; }
    public override string Texture => "Aftertides/Assets/Cloudbank/Block" + Index;
    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 100;
    public override void SetDefaults()
    {
        switch (Index) {
            case 0: Item.DefaultToPlaceableTile(ModContent.TileType<RainBasalt>()); break;
            case 1: Item.DefaultToPlaceableTile(ModContent.TileType<CopperSill>()); break;
            case 2: Item.DefaultToPlaceableTile(ModContent.TileType<VermilionTile>()); break;
            case 3: Item.DefaultToPlaceableWall(ModContent.WallType<GalleryWall>()); break;
            case 4: Item.DefaultToPlaceableWall(ModContent.WallType<UpflowWall>()); break;
            case 5: Item.DefaultToPlaceableTile(ModContent.TileType<RainLedger>()); break;
        }
        Item.width = Item.height = 22; Item.value = 0;
        if (Index == 4) Item.rare = ItemRarityID.Blue;
    }
    public override void AddRecipes()
    {
        var recipe = CreateRecipe(Index switch { 3 => 32, 4 => 60, 5 => 1, _ => 24 });
        switch (Index) {
            case 0: recipe.AddIngredient(ItemID.StoneBlock, 24).AddIngredient(ItemID.Glass, 2); break;
            case 1: recipe.AddIngredient(ItemID.StoneBlock, 24).AddIngredient(ItemID.Chain, 2); break;
            case 2: recipe.AddIngredient(ItemID.ClayBlock, 12).AddIngredient(ItemID.StoneBlock, 12); break;
            case 3: recipe.AddRecipeGroup(RecipeGroupID.Wood, 8); break;
            case 4: recipe.AddIngredient<RainSpar>().AddIngredient(ItemID.Glass, 10); break;
            case 5: recipe.AddRecipeGroup(RecipeGroupID.Wood, 2).AddIngredient(ItemID.Torch); break;
        }
        recipe.AddTile(TileID.WorkBenches).DisableDecraft().Register();
    }
}
public sealed class CloudStone : QuayMaterial { public override int Index => 0; }
public sealed class RivetBlock : QuayMaterial { public override int Index => 1; }
public sealed class LacquerEave : QuayMaterial { public override int Index => 2; }
public sealed class CypressPanel : QuayMaterial { public override int Index => 3; }
public sealed class RisingRill : QuayMaterial { public override int Index => 4; }
public sealed class WeatherBoard : QuayMaterial { public override int Index => 5; }

public abstract class RiverOffering : ModItem
{
    public override string Texture => "Aftertides/Assets/Cloudbank/" + Name;
    public override void SetStaticDefaults() => Item.ResearchUnlockCount = this is RainSpar ? 25 : 1;
    public override void SetDefaults()
    {
        Item.width = 26; Item.height = 28;
        Item.maxStack = Item.CommonMaxStack;
        Item.rare = this is RainSpar ? ItemRarityID.Orange : ItemRarityID.LightRed;
        Item.value = 0;
    }
}
public sealed class RainSpar : RiverOffering { }
public sealed class SunScale : RiverOffering { }
public sealed class MoonScale : RiverOffering { }

// A mobility hook. It can catch on a strip of open upflow where a normal
// hook would miss. Chain and head have their own animated pixel art.
public sealed class ClimbingKoi : ModItem
{
    public override string Texture => "Aftertides/Assets/Cloudbank/ClimbingKoi";
    public override void SetDefaults()
    {
        Item.CloneDefaults(ItemID.AmethystHook);
        Item.shoot = ModContent.ProjectileType<KoiLine>();
        Item.width = 38; Item.height = 32; Item.shootSpeed = 19f;
        Item.rare = ItemRarityID.Pink; Item.value = 0;
    }
    public override void AddRecipes() => CreateRecipe().AddIngredient<SunScale>().AddIngredient<MoonScale>()
        .AddIngredient<RainSpar>(12).AddIngredient(ItemID.Chain, 8)
        .AddTile(TileID.Anvils).DisableDecraft().Register();
}
public sealed class KoiLine : ModProjectile
{
    public override string Texture => "Aftertides/Assets/Cloudbank/KoiLine";
    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.SingleGrappleHook[Type] = true;
        Main.projFrames[Type] = 8;
    }
    public override void SetDefaults()
    {
        Projectile.CloneDefaults(ProjectileID.GemHookAmethyst);
        Projectile.width = Projectile.height = 18;
    }
    public override bool? CanDamage() => false;
    public override float GrappleRange() => 620f;
    public override void NumGrappleHooks(Player p, ref int numHooks) => numHooks = 1;
    public override void GrapplePullSpeed(Player p, ref float speed) => speed = 15f;
    public override void GrappleRetreatSpeed(Player p, ref float speed) => speed = 22f;
    public override bool? GrappleCanLatchOnTo(Player p, int x, int y)
    {
        if (WorldGen.InWorld(x, y, 2) && Main.tile[x, y].WallType == ModContent.WallType<UpflowWall>()) return true;
        return null;
    }
    public override bool PreDrawExtras()
    {
        Vector2 start = Projectile.Center, v = Main.player[Projectile.owner].MountedCenter - start;
        float d = v.Length();
        if (d < 8 || d > 1024) return false;
        var art = Ink.Art("Cloudbank/Lacing");
        float a = v.ToRotation();
        int n = (int)Math.Ceiling(d / 12f);
        var scale = new Vector2(d / (n * 12f), 1f);
        for (int i = 0; i < n; i++)
        {
            var point = start + v * ((i+.5f) / n);
            Color c = Color.Lerp(Lighting.GetColor((int)point.X / 16, (int)point.Y / 16), Color.White, .38f);
            Main.spriteBatch.Draw(art, point - Main.screenPosition, new Rectangle(0,(i&3)*8,12,8),
                c, a, new Vector2(6,4), scale, SpriteEffects.None, 0);
        }
        return false;
    }
    public override bool PreDraw(ref Color lightColor)
    {
        Vector2 d = Projectile.Center - Main.player[Projectile.owner].MountedCenter;
        int frame = (int)(Main.GameUpdateCount / 4 % 8);
        Main.spriteBatch.Draw(Ink.Art("Cloudbank/KoiLine"), Projectile.Center - Main.screenPosition,
            new Rectangle(0,frame*32,44,32), Color.Lerp(lightColor,Color.White,.63f), d.ToRotation(),
            new Vector2(30,16), 1f, SpriteEffects.None, 0);
        return false;
    }
}
