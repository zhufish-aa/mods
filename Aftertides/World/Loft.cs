using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;
using Terraria.GameContent.ObjectInteractions;
using Terraria.Enums;

namespace Aftertides;

public sealed class LoftKey : ModItem
{
    public override string Texture=>"Aftertides/Assets/Gear/TideLoft";
    public override void SetDefaults(){
        Item.DefaultToPlaceableTile(ModContent.TileType<TideLoft>());
        Item.width=48;Item.height=60;
        Item.value=Item.sellPrice(silver:30);Item.rare=ItemRarityID.Blue;
    }
    public override void AddRecipes()=>CreateRecipe()
        .AddIngredient<SaltAzurite>(24)
        .AddRecipeGroup(RecipeGroupID.Wood,12)
        .AddIngredient(ItemID.Glass,8).AddIngredient(ItemID.Torch,5)
        .AddTile(TileID.WorkBenches).Register();
}
public sealed class Waylight : ModBuff
{
    public override string Texture=>"Aftertides/Assets/Buff/Waylight";
    public override void Update(Player p,ref int buffIndex) {
        p.noFallDmg=true;
        p.jumpSpeedBoost+=1.2f;
    }
}
public sealed class TideLoft : ModTile
{
    public override string Texture=>"Aftertides/Assets/Tiles/TideLoft";
    public const int W=7,H=10;
    public override void SetStaticDefaults(){
        Main.tileFrameImportant[Type]=true;Main.tileLighted[Type]=true;Main.tileNoAttach[Type]=true;
        TileID.Sets.DisableSmartCursor[Type]=true;
        TileObjectData.newTile.CopyFrom(TileObjectData.Style3x4);
        TileObjectData.newTile.Width=W;
        TileObjectData.newTile.Height=H;
        TileObjectData.newTile.Origin=new Point16(W/2,H-1);
        TileObjectData.newTile.CoordinateHeights=new int[]{16,16,16,16,16,16,16,16,16,16};
        TileObjectData.newTile.CoordinateWidth=16;
        TileObjectData.newTile.CoordinatePadding=2;
        TileObjectData.newTile.LavaDeath=false;
        TileObjectData.newTile.AnchorBottom=new AnchorData(AnchorType.SolidTile|AnchorType.SolidWithTop|AnchorType.SolidSide,W,0);
        TileObjectData.newTile.DrawYOffset=0;
        TileObjectData.addTile(Type);
        AnimationFrameHeight=H*18;
        AddMapEntry(new Color(246,198,112),CreateMapEntryName());
        DustType=DustID.GoldCoin;
    }
    public override bool HasSmartInteract(int i,int j,SmartInteractScanSettings settings)=>true;
    public override void AnimateTile(ref int frame,ref int frameCounter){
        if(++frameCounter>=8){frame=(frame+1)%8;frameCounter=0;}
    }
    public override void ModifyLight(int i,int j,ref float r,ref float g,ref float b){
        var t=Main.tile[i,j];
        if(t.TileFrameY==54&&t.TileFrameX==54){r=1.12f;g=.84f;b=.45f;}
        else if(t.TileFrameY==90&&t.TileFrameX==54){r=.64f;g=.45f;b=.18f;}
        else if(t.TileFrameY==144&&t.TileFrameX==54){r=.15f;g=.42f;b=.45f;}
    }
    public override void EmitParticles(int i,int j,Tile tile,short x,short y,Color lighting,bool visible) {
        if(!visible||x!=54||y!=54||!Main.rand.NextBool(8))return;
        var v=Main.rand.NextVector2Circular(16,5);
        var d=Dust.NewDustPerfect(new Vector2(i*16+8,j*16+7)+v,DustID.RainbowMk2,
            new Vector2(v.X*.046f,-Main.rand.NextFloat(.32f,.66f)),30,new Color(255,203,113),Main.rand.NextFloat(.48f,.81f));
        d.noGravity=true;
    }
    public override void MouseOver(int i,int j){
        var p=Main.LocalPlayer;
        p.cursorItemIconEnabled=true;p.cursorItemIconID=ModContent.ItemType<LoftKey>();p.noThrow=2;
    }
    public override bool RightClick(int i,int j) {
        if(Main.netMode==NetmodeID.Server)return false;
        Player p=Main.LocalPlayer;
        if(!p.active||p.dead||p.ghost)return false;
        bool first=!p.HasBuff(ModContent.BuffType<Waylight>());
        p.AddBuff(ModContent.BuffType<Waylight>(),60*300);
        Tile t=Main.tile[i,j];
        var tip=new Vector2((i+W/2-t.TileFrameX/18)*16+8,(j+3-t.TileFrameY/18)*16+8);
        Soundboard.Chime(tip,5);
        Flourish.Gather(tip,5);
        if(!first)return true;
        int next=-1;
        for(int k=0;k<4;k++)if(ReefWorld.Open(k)&&(ReefWorld.Voices&(1<<k))==0){next=k;break;}
        string msg=next>=0
            ? Atlas.L($"去听「{ReefWorld.Title(next)}」的歌。", $"Listen for {ReefWorld.Title(next)}.")
            : Atlas.L("船回到了天上，海也睡了。","The ship has returned to the sky. The sea sleeps.");
        Main.NewText(Atlas.L("归航灯塔  ·  五分钟内免疫坠落。","Waylight  ·  Fall safely for five minutes. ")+msg,new Color(250,218,146));
        return true;
    }
}
