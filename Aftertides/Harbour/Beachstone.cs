using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static Terraria.ModLoader.ModContent;

namespace Aftertides;

// The 7 by 5 painted areas run continuously across adjacent blocks. Only
// exposed edges get a lip. Let TileDrawing handle paint, slopes and coatings.
public abstract class SalvagedTile : ModTile
{
    public override string Texture => "Aftertides/Assets/Harbour/" + Name;
    protected abstract Color Chart { get; }
    bool Timber => this is DeckTimber or KeelTimber;
    public override void SetStaticDefaults()
    {
        Main.tileSolid[Type] = Main.tileBlockLight[Type] = true;
        Main.tileLighted[Type] = this is GeodeRock;
        MineResist = Timber ? .72f : .95f;
        DustType = Timber ? DustID.WoodFurniture : DustID.Stone;
        HitSound = Timber ? SoundID.Dig : SoundID.Tink;
        AddMapEntry(Chart, CreateMapEntryName());
    }

    static bool Air(int i, int j)
    {
        Tile t = Main.tile[i,j];
        return !t.HasUnactuatedTile || !Main.tileSolid[t.TileType] || Main.tileSolidTop[t.TileType];
    }

    public override void SetDrawPositions(int i, int j, ref int width, ref int offsetY,
        ref int height, ref short tileFrameX, ref short tileFrameY)
    {
        int mask = !WorldGen.InWorld(i,j,2) ? 0 : (Air(i,j-1) ? 1 : 0) | (Air(i,j+1) ? 2 : 0) |
            (Air(i-1,j) ? 4 : 0) | (Air(i+1,j) ? 8 : 0);
        tileFrameX = (short)(18 * (i%7));
        tileFrameY = (short)(18 * (j%5 + 5 * mask));
    }
}
public sealed class DeckTimber : SalvagedTile { protected override Color Chart => new(166,89,49); }
public sealed class KeelTimber : SalvagedTile { protected override Color Chart => new(94,53,42); }
public sealed class SaltLedge : SalvagedTile { protected override Color Chart => new(188,165,190); }
public sealed class GeodeRock : SalvagedTile
{
    protected override Color Chart => new(65,91,126);
    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        Tile t = Main.tile[i,j];
        if (t.IsTileInvisible || t.TileColor != 0 || (i + j * 2) % 3 != 0) return;
        r=.15f; g=.27f; b=.36f;
    }
}

public abstract class SalvagedBlock : KarstBlock
{
    public override string Texture => "Aftertides/Assets/Harbour/" + Name;

    // Make full-size builds possible in old worlds without stripping each
    // dungeon. No dismantling a handful of blocks into progression materials.
    public override void AddRecipes()
    {
        var recipe = CreateRecipe(32);
        if (this is DeckTimberBlock or KeelTimberBlock) recipe.AddRecipeGroup(RecipeGroupID.Wood,32);
        else recipe.AddIngredient(ItemID.StoneBlock,32);
        if (this is KeelTimberBlock) recipe.AddRecipeGroup(RecipeGroupID.IronBar);
        if (this is GeodeRockBlock) recipe.AddIngredient<SaltAzurite>();
        recipe.AddIngredient<BrineShell>().AddTile(TileID.WorkBenches).DisableDecraft().Register();
    }
}
public sealed class DeckTimberBlock : SalvagedBlock { protected override int Ground => TileType<DeckTimber>(); }
public sealed class KeelTimberBlock : SalvagedBlock { protected override int Ground => TileType<KeelTimber>(); }
public sealed class SaltLedgeBlock : SalvagedBlock { protected override int Ground => TileType<SaltLedge>(); }
public sealed class GeodeRockBlock : SalvagedBlock { protected override int Ground => TileType<GeodeRock>(); }

public sealed class Rungs : ModTile
{
    public override string Texture => "Aftertides/Assets/Harbour/Rungs";
    public override void SetStaticDefaults()
    {
        Main.tileRope[Type] = Main.tileFrameImportant[Type] = true;
        Main.tileNoAttach[Type] = Main.tileNoFail[Type] = true;
        DustType = DustID.WoodFurniture;
        RegisterItemDrop(ItemID.Rope);
        AddMapEntry(new Color(172,126,81),CreateMapEntryName());
    }
    public override void SetDrawPositions(int i, int j, ref int width, ref int offsetY,
        ref int height, ref short tileFrameX, ref short tileFrameY)
    {
        tileFrameX = 0;
        tileFrameY = (short)(16*(j&1));
    }
}
