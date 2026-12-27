using Terraria;
using Terraria.ModLoader;
using Terraria.DataStructures;
using Terraria.GameContent.ObjectInteractions;
using Terraria.ID;
using Terraria.ObjectData;
using Microsoft.Xna.Framework;
namespace Aftertides;

// One vertical style per composition. In each row of 2x2 cells the left pair is closed,
// the right pair is open. MusicLoader's native wiring and right-click semantics are preserved.
public abstract class Carillon:CargoItem
{
    public override string Texture=>"Aftertides/Assets/Instruments/"+Atlas.Data[Index].Key;
    public override void SetStaticDefaults(){
        ItemID.Sets.CanGetPrefixes[Type]=false;
        ItemID.Sets.ShimmerTransformToItem[Type]=ItemID.MusicBox;
        MusicLoader.AddMusicBox(Mod,MusicLoader.GetMusicSlot(Mod,"Music/"+Atlas.Data[Index].Key),
            Type,ModContent.TileType<ReefCases>(),Index*36);
    }
    public override void SetDefaults(){
        Item.DefaultToMusicBox(ModContent.TileType<ReefCases>(),Index);
        Item.width=32;Item.height=32;Item.rare=Rarity;Item.value=Item.sellPrice(gold:1);
    }
    public override void AddRecipes()=>CreateRecipe().AddIngredient(Atlas.Material(Index/5),4)
        .AddIngredient<HarmonicShard>().AddIngredient(Atlas.Trinket(Index)).AddTile(TileID.WorkBenches).Register();
}
public sealed class ReefCases:ModTile
{
    public override string Texture=>"Aftertides/Assets/Tiles/ReefCases";
    public override void SetStaticDefaults(){
        Main.tileFrameImportant[Type]=true;
        Main.tileNoAttach[Type]=true;
        TileID.Sets.DisableSmartCursor[Type]=true;
        TileObjectData.newTile.CopyFrom(TileObjectData.Style2x2);
        TileObjectData.newTile.Origin=new Point16(0,1);
        TileObjectData.newTile.LavaDeath=false;
        TileObjectData.newTile.StyleHorizontal=false;
        TileObjectData.newTile.StyleWrapLimit=0;
        TileObjectData.newTile.StyleLineSkip=2;
        TileObjectData.newTile.DrawYOffset=2;
        TileObjectData.addTile(Type);
        DustType=DustID.GoldCoin;
        AddMapEntry(new Color(208,162,92),CreateMapEntryName());
    }
    public override bool HasSmartInteract(int i,int j,SmartInteractScanSettings settings)=>true;
    public override void MouseOver(int i,int j){
        int v=Main.tile[i,j].TileFrameY/36;if((uint)v>=Atlas.Count)return;
        var p=Main.LocalPlayer;
        p.cursorItemIconEnabled=true;p.cursorItemIconID=Atlas.Box(v);p.noThrow=2;
    }
    public override void EmitParticles(int i,int j,Tile tileCache,short x,short y,Color light,bool visible){
        if(!visible||x!=36||y%36!=0||(uint)y>=20*36||!Main.rand.NextBool(19))return;
        var c=Atlas.Data[y/36].Pearl;
        var d=Dust.NewDustPerfect(new Vector2(i*16+16,j*16+3),DustID.RainbowMk2,
            new Vector2(Main.rand.NextFloat(-.52f,.52f),-1.6f),20,c,.77f);
        d.noGravity=true;
    }
}
public sealed class HarmonicShard:ModItem
{
    public override string Texture=>"Aftertides/Assets/Gear/HarmonicShard";
    public override void SetStaticDefaults()=>Item.ResearchUnlockCount=20;
    public override void SetDefaults(){
        Item.width=25;Item.height=28;Item.maxStack=Item.CommonMaxStack;Item.rare=ItemRarityID.Blue;
        Item.value=Item.sellPrice(silver:11);
    }
}
public sealed class Cadence:ModItem
{
    public override string Texture=>"Aftertides/Assets/Gear/Cadence";
    public override void SetDefaults(){
        Item.width=32;Item.height=32;Item.rare=ItemRarityID.Green;Item.accessory=true;
        Item.value=Item.sellPrice(gold:2);
    }
    public override void UpdateAccessory(Player p,bool hideVisual){
        var nav=p.GetModPlayer<Navigator>();
        int n=nav.Charge;
        p.statDefense+=n;p.moveSpeed+=.025f*n;p.jumpSpeedBoost+=.19f*n;
        if(n>=nav.Need)p.lifeRegen+=4;
    }
    public override void AddRecipes()=>CreateRecipe().AddIngredient<HarmonicShard>(5)
        .AddIngredient<SaltAzurite>(10).AddIngredient(ItemID.Feather,3).AddTile(TileID.Anvils).Register();
}
