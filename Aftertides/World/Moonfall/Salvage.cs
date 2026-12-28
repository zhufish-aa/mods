using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Aftertides;

public sealed class SplitBell:ModItem
{
    public override string Texture=>"Aftertides/Assets/Moonfall/SplitBell";
    public override void SetDefaults(){
        Item.width=34;Item.height=38;Item.rare=ItemRarityID.Cyan;
        Item.useTime=Item.useAnimation=36;Item.useStyle=ItemUseStyleID.HoldUp;
    }
    public override void AddRecipes()=>CreateRecipe().AddIngredient(ItemID.Glass,8)
        .AddIngredient(ItemID.FallenStar,3).AddTile(TileID.Anvils).Register();
    public override bool CanUseItem(Player player)=>Moonfall.CanRing(player);
    public override bool? UseItem(Player player){
        if(!Main.dedServ&&player.whoAmI==Main.myPlayer){
            Othersea.Request(ReachOrder.Ring);DeckSound.Play("Bell",player.Center,.73f);
        }
        return true;
    }
}

public sealed class VeinCompass:ModItem
{
    public override string Texture=>"Aftertides/Assets/Moonfall/VeinCompass";
    public override void SetDefaults(){
        Item.width=34;Item.height=36;Item.rare=ItemRarityID.Red;Item.value=Item.sellPrice(gold:3);
    }
    public override void UpdateInventory(Player player)=>player.GetModPlayer<VeinSight>().Active=true;
}
public sealed class VeinSight:ModPlayer
{
    internal bool Active;
    public override void ResetEffects()=>Active=false;
}

public sealed partial class MirrorStone
{
    public override void PostDraw(int i,int j,SpriteBatch batch){
        var rock=Main.tile[i,j];
        if(!rock.HasUnactuatedTile||rock.IsTileInvisible||!Reflection.Here)return;
        bool ash=Strata.IsOre(rock,false),jade=Strata.IsOre(rock,true);
        if(!(ash||jade)||Main.myPlayer>=Main.maxPlayers||!Main.LocalPlayer.GetModPlayer<VeinSight>().Active)return;
        Vector2 at=GalleryWall.DrawAt(i,j);
        // Map each exposed edge once. A two-sided vein gets both colour bands.
        bool Same(int x,int y){
            if(!WorldGen.InWorld(x,y))return false;
            var t=Main.tile[x,y];
            return t.HasUnactuatedTile&&!t.IsTileInvisible&&t.TileType==Type&&
                ash==Strata.IsOre(t,false)&&jade==Strata.IsOre(t,true);
        }
        void Edge(Vector2 a,Vector2 b,Vector2 step){
            if(ash)Ink.Line(batch,at+a,at+b,2,new Color(255,187,80));
            if(!jade)return;
            var inset=ash?step*2:Vector2.Zero;
            Ink.Line(batch,at+a+inset,at+b+inset,2,new Color(89,255,229));
        }
        if(!Same(i,j-1))Edge(new(0,1),new(16,1),Vector2.UnitY);
        if(!Same(i,j+1))Edge(new(0,15),new(16,15),-Vector2.UnitY);
        if(!Same(i-1,j))Edge(new(1,0),new(1,16),Vector2.UnitX);
        if(!Same(i+1,j))Edge(new(15,0),new(15,16),-Vector2.UnitX);
    }
}

public sealed partial class Moonfall
{
    // Find a dry, intact lip of native material. Never excavate player
    // tiles, a two-sided vein, a seed's foundation, wiring or a supporting wall.
    static bool Shelf(int x,int y){
        if(!WorldGen.InWorld(x,y,12))return false;
        foreach(var s in Reflection.Sites)if(Math.Abs(s.X-x)<9&&Math.Abs(s.Y-y)<6)return false;
        int stone=ModContent.TileType<MirrorStone>();
        for(int i=x-2;i<=x+2;i++)for(int j=y-3;j<=y+2;j++){
            Tile t=Main.tile[i,j];
            if(t.WallType!=0||t.LiquidAmount!=0||t.RedWire||t.BlueWire||t.GreenWire||t.YellowWire||t.HasActuator)return false;
            if(j<y){if(t.HasTile)return false;continue;}
            if(!t.HasUnactuatedTile||t.TileType!=stone||t.TileColor!=0||t.IsTileInvisible||
               t.IsHalfBlock||t.Slope!=SlopeType.Solid||Strata.IsOre(t,false)||Strata.IsOre(t,true))return false;
        }
        return true;
    }
    static bool Unearth(Vector2 near){
        Point from=near.ToTileCoordinates();
        for(int dx=0;dx<=88;dx++){
            int x=from.X+(dx%2==0?dx/2:-(dx+1)/2);
            for(int y=from.Y-10;y<=from.Y+44;y++){
                if(!Shelf(x,y))continue;
                for(int i=x-1;i<=x+1;i++)for(int j=y;j<=y+1;j++)WorldGen.KillTile(i,j,noItem:true);
                if(Main.netMode==NetmodeID.Server)NetMessage.SendTileSquare(-1,x-2,y-1,5,5);
                cache=new Point(x,y+2);
                return true;
            }
        }
        return false;
    }
    static void Pay(Terraria.DataStructures.IEntitySource source,Vector2 position){
        var r=new Rectangle((int)position.X-12,(int)position.Y-8,24,16);
        Item.NewItem(source,r,ModContent.ItemType<WindowGlass>(),Main.rand.Next(6,10));
        Item.NewItem(source,r,ModContent.ItemType<MirrorDust>(),Main.rand.Next(8,15));
        Item.NewItem(source,r,ItemID.GoldCoin,2);
    }
    internal static void Victory(NPC n){
        if(Main.netMode==NetmodeID.MultiplayerClient||!Duel)return;
        if(cache!=default||!Unearth(n.Center))Pay(n.GetSource_Loot(),n.Center);
        Stop();
    }
    internal static bool Near(Vector2 pos)=>cache!=default&&Vector2.DistanceSquared(pos,Treasure)<104*104;
    internal static bool Open(Player p){
        if(Main.netMode==NetmodeID.MultiplayerClient||!Near(p.Center)||!Othersea.Bright(Treasure))return false;
        cache=default;
        Pay(p.GetSource_Misc("MoonCache"),p.Center);
        Publish();
        return true;
    }
    public override void PostDrawTiles(){
        if(!Reflection.Here||cache==default||Main.dedServ||Main.gameMenu||Main.mapFullscreen)return;
        var b=Main.spriteBatch;
        b.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null,null,Main.Transform);
        DrawTreasure(b);
        b.End();
    }
    internal static void DrawTreasure(SpriteBatch b){
        if(cache==default)return;
        var at=Treasure-Main.screenPosition;
        float phase=Main.GameUpdateCount*.057f;
        var gold=new Color(255,190,76);
        Ink.Haze(b,at,gold,.34f,49);
        b.Draw(Ink.Art("Moonfall/Cache"),at-new Vector2(22,16),Color.White);
        Ink.Cross(b,at-new Vector2(0,2),gold,11+4*MathF.Sin(phase),.82f,phase*.23f);
    }
}
