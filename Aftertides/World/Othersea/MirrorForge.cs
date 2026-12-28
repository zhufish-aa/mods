using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;
using static Terraria.ModLoader.ModContent;

namespace Aftertides;

public abstract class ShoreReagent : ModItem
{
    internal const string Art="Aftertides/Assets/Othersea/Forge/";
    public override string Texture=>Art+Name;
    public override void SetStaticDefaults()=>Item.ResearchUnlockCount=25;
    public override void SetDefaults(){
        Item.width=26;Item.height=26;Item.maxStack=Item.CommonMaxStack;
        Item.rare=ItemRarityID.LightPurple;Item.value=Item.sellPrice(silver:12);
    }
}
public sealed class MirrorDust : ShoreReagent { }
public sealed class PhosphorSac : ShoreReagent { }
public sealed class AbyssalMarrow : ShoreReagent
{
    public override void SetDefaults(){
        base.SetDefaults();
        Item.rare=ItemRarityID.Red;Item.value=Item.sellPrice(silver:28);
    }
}

public sealed class MirrorForge : ModItem
{
    public override string Texture=>ShoreReagent.Art+Name;
    public override void SetDefaults(){
        Item.DefaultToPlaceableTile(TileType<MirrorForgeTile>());
        Item.width=40;Item.height=36;Item.rare=ItemRarityID.Red;
        Item.value=Item.sellPrice(gold:4);
    }

    public override void AddRecipes(){
        foreach(int furnace in new[]{ItemID.AdamantiteForge,ItemID.TitaniumForge})
            CreateRecipe().AddIngredient(furnace).AddIngredient<WindowGlass>(10).AddIngredient<OctaveInk>(8)
                .AddTile(TileID.MythrilAnvil).DisableDecraft().Register();

        int station=TileType<MirrorForgeTile>();
        Recipe.Create(ItemType<WindowGlass>(),4).AddIngredient<CinderAmber>(3).AddIngredient<DewJade>(3)
            .AddIngredient(ItemID.Glass,2).AddIngredient<MirrorDust>().AddTile(station).DisableDecraft().Register();
        Recipe.Create(ItemID.SpelunkerPotion,2).AddIngredient(ItemID.BottledWater,2)
            .AddIngredient<MirrorDust>(2).AddIngredient(ItemID.Moonglow).AddTile(station).DisableDecraft().Register();
        Recipe.Create(ItemID.GillsPotion,2).AddIngredient(ItemID.BottledWater,2)
            .AddIngredient<PhosphorSac>().AddIngredient(ItemID.Waterleaf).AddTile(station).DisableDecraft().Register();

        // Leave the original scale-only recipes intact for existing and library-free worlds.
        // A scale still ties every piece to the Whalebinder encounter.
        void Armour(int item)=>Recipe.Create(item).AddIngredient<WhalebinderScale>().AddIngredient<AbyssalMarrow>(4)
            .AddTile(station).DisableDecraft().Register();
        Armour(RavelDress.Piece(0,1));
        Armour(RavelDress.Piece(0,2));
        for(int school=0;school<4;school++){
            Armour(RavelDress.Piece(school,0));
            Recipe.Create(RavelDress.Instrument(school)).AddIngredient<WhalebinderScale>(3)
                .AddIngredient<AbyssalMarrow>(9).AddTile(station).DisableDecraft().Register();
            Recipe.Create(RavelDress.Charm(school)).AddIngredient<WhalebinderScale>().AddIngredient<AbyssalMarrow>(2)
                .AddIngredient<PhosphorSac>(3).AddTile(station).DisableDecraft().Register();
        }
    }
}

public sealed class MirrorForgeTile : ModTile
{
    public override string Texture=>ShoreReagent.Art+Name;
    public override void SetStaticDefaults(){
        Main.tileFrameImportant[Type]=Main.tileNoAttach[Type]=Main.tileLighted[Type]=true;
        var d=TileObjectData.newTile;
        d.CopyFrom(TileObjectData.Style3x2);
        d.Width=4;d.Height=3;
        d.CoordinateHeights=new[]{16,16,16};
        d.Origin=new Point16(1,2);
        d.AnchorBottom=new AnchorData(AnchorType.SolidTile|AnchorType.SolidWithTop|AnchorType.SolidSide,4,0);
        d.LavaDeath=false;
        TileObjectData.addTile(Type);
        AdjTiles=new int[]{TileID.Furnaces,TileID.Hellforge,TileID.AdamantiteForge};
        DustType=DustID.Copper;HitSound=SoundID.Tink;
        AddMapEntry(new Color(68,194,199),CreateMapEntryName());
    }
    public override void ModifyLight(int i,int j,ref float r,ref float g,ref float b){
        var t=Main.tile[i,j];
        if(t.TileFrameY!=18||t.TileFrameX is not (18 or 36))return;
        bool warm=t.TileFrameX==18;
        float time=Main.GameUpdateCount*.077f+(i-t.TileFrameX/18)*.69f;
        float pulse=.84f+.08f*MathF.Sin(time*(warm?1.1f:1.7f))+.04f*MathF.Sin(time*3);
        r=(warm?.92f:.12f)*pulse;g=(warm?.46f:.68f)*pulse;b=(warm?.12f:.88f)*pulse;
    }
}
