using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Aftertides;

public abstract class KarstItem : ModItem
{
    public override string Texture => "Aftertides/Assets/Soundings/" + Name;
}

public abstract class KarstBlock : KarstItem
{
    protected abstract int Ground { get; }
    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 100;
    public override void SetDefaults()
    {
        Item.DefaultToPlaceableTile(Ground);
        Item.width = Item.height = 24; Item.value = 0;
    }
    protected void Blend(int ingredient, int count = 1, int amount = 8) =>
        CreateRecipe(amount).AddIngredient<ShellMarl>(amount).AddIngredient(ingredient, count)
            .AddTile(TileID.WorkBenches).DisableDecraft().Register();
}

public sealed class ShellMarl : KarstBlock
{
    protected override int Ground => ModContent.TileType<MarlBed>();
    public override void AddRecipes() => CreateRecipe(12).AddIngredient(ItemID.StoneBlock, 8)
        .AddIngredient(ItemID.SandBlock, 4).AddTile(TileID.WorkBenches).DisableDecraft().Register();
}
public sealed class Rustroot : KarstBlock
{
    protected override int Ground => ModContent.TileType<RootBed>();
    public override void AddRecipes() => Blend(ItemID.Acorn);
}
public sealed class KilnStone : KarstBlock
{
    protected override int Ground => ModContent.TileType<ClinkerBed>();
    public override void AddRecipes() => Blend(ItemID.Torch);
}
public sealed class FluteStone : KarstBlock
{
    protected override int Ground => ModContent.TileType<FluteBed>();
    public override void AddRecipes() => Blend(ItemID.ClayBlock, 2);
}
public sealed class BreathingLens : KarstBlock
{
    protected override int Ground => ModContent.TileType<BreathingSeam>();
    public override void AddRecipes() => Blend(ModContent.ItemType<GillPearl>(), 1, 12);
}

public abstract class GillKit : KarstItem
{
    protected abstract int Part { get; }
    public override void SetDefaults()
    {
        Item.DefaultToPlaceableTile(KarstWorld.StationType(Part));
        Item.width = 34; Item.height = 38; Item.rare = ItemRarityID.Blue; Item.value = 0;
    }
    public override void AddRecipes()
    {
        var recipe = CreateRecipe().AddIngredient<ShellMarl>(8).AddRecipeGroup(RecipeGroupID.Wood, 6);
        if (Part == 0) recipe.AddIngredient(ItemID.Cobweb, 6);
        if (Part == 1) recipe.AddIngredient(ItemID.ClayBlock, 4);
        if (Part == 2) recipe.AddIngredient(ItemID.Glass, 3).AddIngredient(ItemID.Torch);
        recipe.AddTile(TileID.WorkBenches).DisableDecraft().Register();
    }
    public override void ModifyTooltips(List<TooltipLine> lines)
    {
        if (Main.gameMenu || Main.dedServ) return;
        lines.Add(new TooltipLine(Mod, "FishPass", KarstWorld.Next(Main.LocalPlayer))
            { OverrideColor = KarstWorld.Tone(Part) });
    }
}

public sealed class NurseryKit : GillKit { protected override int Part => 0; }
public sealed class GillwheelKit : GillKit { protected override int Part => 1; }
public sealed class HomingKit : GillKit { protected override int Part => 2; }

public sealed class GillPearl : KarstItem
{
    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 4;
    public override void SetDefaults()
    {
        Item.maxStack = Item.CommonMaxStack; Item.width = 24; Item.height = 26;
        Item.rare = ItemRarityID.Blue; Item.value = 0;
    }
}

public sealed class MigrantGill : KarstItem
{
    public override void SetDefaults()
    {
        Item.width = 32; Item.height = 34; Item.rare = ItemRarityID.Green;
        Item.accessory = true; Item.value = 0;
    }
    public override void UpdateAccessory(Player player, bool hideVisual)
    {
        player.accFlipper = true;
        if (!player.wet || player.lavaWet || player.honeyWet) return;
        player.moveSpeed += .12f;
        player.findTreasure = true;
    }
    public override void AddRecipes() => CreateRecipe().AddIngredient<GillPearl>(4)
        .AddIngredient(ItemID.Glass, 6).AddIngredient(ItemID.Silk, 2)
        .AddTile(TileID.WorkBenches).DisableDecraft().Register();
}

public sealed class SoundingLead : KarstItem
{
    public override void SetDefaults()
    {
        Item.width = 28; Item.height = 36; Item.value = 0;
        Item.useStyle = ItemUseStyleID.HoldUp; Item.useTime = Item.useAnimation = 25;
        Item.UseSound = SoundID.Item4;
    }
    public override void AddRecipes() => CreateRecipe().AddIngredient(ItemID.StoneBlock, 3)
        .AddIngredient(ItemID.SandBlock).AddIngredient(ItemID.Cobweb, 2)
        .AddTile(TileID.WorkBenches).DisableDecraft().Register();
    public override bool? UseItem(Player p)
    {
        if (!Main.dedServ && p.whoAmI == Main.myPlayer)
        {
            var d = p.GetModPlayer<KarstDiver>();
            bool diver = KarstWorld.HomePond || KarstWorld.Inside(p.Center) || d.Stage > 0;
            Main.NewText(diver ? KarstWorld.Next(p) : KarstWorld.Direction(p), KarstWorld.Tone(1));
        }
        return true;
    }
    public override void ModifyTooltips(List<TooltipLine> lines)
    {
        if (Main.gameMenu || Main.dedServ) return;
        var p = Main.LocalPlayer;
        string tide = (KarstWorld.Crossed(false) ? Atlas.L("已放流", "Nursery stocked") : Atlas.L("白昼待放流", "Day run open")) +
            " · " + (KarstWorld.Crossed(true) ? Atlas.L("已归巢", "Fish returned") : Atlas.L("夜里待归巢", "Night run open"));
        lines.Add(new TooltipLine(Mod, "Inlet", KarstWorld.Direction(p)) { OverrideColor = KarstWorld.Tone(1) });
        lines.Add(new TooltipLine(Mod, "Fishmonger", tide) { OverrideColor = KarstWorld.Tone(0) });
    }
}
