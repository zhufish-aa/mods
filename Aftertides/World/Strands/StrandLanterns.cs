using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.GameContent.ObjectInteractions;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace Aftertides;

public abstract class StrandBrick : ModItem
{
    public abstract int Site { get; }
    public override string Texture => "Aftertides/Assets/Strands/Brick" + Site;
    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 100;
    public override void SetDefaults()
    {
        Item.DefaultToPlaceableTile(Strand.Material(Site));
        Item.width = Item.height = 20;
        Item.value = 0;
    }
    public override void AddRecipes()
    {
        int accent = Site switch
        {
            0 => ItemID.ClayBlock, 1 => ItemID.SnowBlock, 2 => ItemID.SandBlock,
            3 => ItemID.Daybloom, _ => ItemID.Coral
        };
        CreateRecipe(30).AddIngredient(ItemID.StoneBlock, 30).AddIngredient(accent)
            .AddTile(TileID.WorkBenches).DisableDecraft().Register();
    }
}
public sealed class KintsugiBrick : StrandBrick { public override int Site => 0; }
public sealed class HartshoreBrick : StrandBrick { public override int Site => 1; }
public sealed class SuntrapBrick : StrandBrick { public override int Site => 2; }
public sealed class RosebalconyBrick : StrandBrick { public override int Site => 3; }
public sealed class NightwatchBrick : StrandBrick { public override int Site => 4; }

// Replicas are cosmetic, not portable world checkpoints. No lamp or placed
// brick can issue a travel stamp or unlock a second copy of a unique reward.
public abstract class StrandLantern : ModItem
{
    public abstract int Site { get; }
    public override string Texture => "Aftertides/Assets/Strands/Lantern" + Site;
    public override void SetDefaults()
    {
        int tile = Site switch
        {
            0 => ModContent.TileType<KintsugiLamp>(), 1 => ModContent.TileType<HartshoreLamp>(),
            2 => ModContent.TileType<SuntrapLamp>(), 3 => ModContent.TileType<RosebalconyLamp>(),
            _ => ModContent.TileType<NightwatchLamp>()
        };
        Item.DefaultToPlaceableTile(tile);
        Item.width = Item.height = 36; Item.rare = ItemRarityID.Blue; Item.value = 0;
    }
    public override void AddRecipes() => CreateRecipe().AddIngredient(ItemID.StoneBlock, 8)
        .AddIngredient(ItemID.Glass, 3).AddIngredient(ItemID.Torch)
        .AddCondition(Language.GetText("Mods.Aftertides.Conditions.Strand" + Site), () => Strand.CanMake(Site))
        .AddTile(TileID.WorkBenches).DisableDecraft().Register();
}
public sealed class KintsugiLantern : StrandLantern { public override int Site => 0; }
public sealed class HartshoreLantern : StrandLantern { public override int Site => 1; }
public sealed class SuntrapLantern : StrandLantern { public override int Site => 2; }
public sealed class RosebalconyLantern : StrandLantern { public override int Site => 3; }
public sealed class NightwatchLantern : StrandLantern { public override int Site => 4; }

public abstract class StrandLamp : ModTile
{
    public abstract int Site { get; }
    public override string Texture => "Aftertides/Assets/Strands/Lamp" + Site;
    public override void SetStaticDefaults()
    {
        Main.tileFrameImportant[Type] = Main.tileLighted[Type] = Main.tileNoAttach[Type] = true;
        TileID.Sets.DisableSmartCursor[Type] = true;
        TileObjectData.newTile.CopyFrom(TileObjectData.Style3x4);
        var o = TileObjectData.newTile;
        o.Width = o.Height = 3;
        o.Origin = new Point16(1, 2);
        o.CoordinateHeights = new[] { 16, 16, 16 };
        o.CoordinateWidth = 16; o.CoordinatePadding = 2;
        o.DrawYOffset = 0; o.LavaDeath = false;
        o.AnchorBottom = new AnchorData(AnchorType.SolidTile | AnchorType.SolidWithTop | AnchorType.SolidSide | AnchorType.Table, 3, 0);
        TileObjectData.addTile(Type);
        AnimationFrameHeight = 54;
        AddMapEntry(Strand.Tint(Site), CreateMapEntryName());
        DustType = DustID.GemSapphire;
    }
    public override void AnimateTile(ref int frame, ref int frameCounter)
    {
        if (++frameCounter < 9) return;
        frameCounter = 0; frame = Glass.Quiet ? 0 : (frame + 1) % 8;
    }
    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        var t = Main.tile[i, j];
        if (t.IsActuated || t.TileFrameX != 18 || t.TileFrameY != 18) return;
        Vector3 color = Strand.Tint(Site).ToVector3() * .86f;
        r = color.X; g = color.Y; b = color.Z;
    }
    public override bool HasSmartInteract(int i, int j, SmartInteractScanSettings settings) => true;
    public override void MouseOver(int i, int j)
    {
        var p = Main.LocalPlayer;
        p.noThrow = 2; p.cursorItemIconEnabled = true; p.cursorItemIconID = -1;
        p.cursorItemIconText = Strand.NameFor(Strand.RouteAt(Site)) + Atlas.L(" · 右键读题记", " · Read inscription");
    }
    public override bool RightClick(int i, int j)
    {
        if (Main.netMode == NetmodeID.Server) return false;
        Main.NewText(Strand.Line(Site), Strand.Tint(Site));
        if (!Crossing.Running && !Atlas.Busy()) Soundboard.Chime(Main.LocalPlayer.Center, 1 + Site);
        return true;
    }
}
public sealed class KintsugiLamp : StrandLamp { public override int Site => 0; }
public sealed class HartshoreLamp : StrandLamp { public override int Site => 1; }
public sealed class SuntrapLamp : StrandLamp { public override int Site => 2; }
public sealed class RosebalconyLamp : StrandLamp { public override int Site => 3; }
public sealed class NightwatchLamp : StrandLamp { public override int Site => 4; }
