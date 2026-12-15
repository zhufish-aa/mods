using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.DataStructures;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Aftertides;

public sealed class Diadem : ModItem
{
    public override string Texture=>"Aftertides/Assets/Gear/Diadem";
    public override void SetDefaults(){
        Item.width=52;Item.height=32;Item.value=Item.sellPrice(gold:1);Item.rare=ItemRarityID.Orange;
        Item.accessory=true;Item.vanity=true;Item.hasVanityEffects=true;
    }
    public override void UpdateVanity(Player p)=>p.GetModPlayer<Navigator>().Gleaming=true;
    public override void UpdateAccessory(Player p,bool hideVisual){
        if(!hideVisual)UpdateVanity(p);
    }
    public override void ModifyTooltips(List<TooltipLine> lines){
        int count=ReefLedger.Adornments;
        string text=Atlas.L($"本世界已收集 {count} / 20 枚和鸣印记",$"{count} / 20 duets in this world");
        lines.Add(new TooltipLine(Mod,"Stamps",text){OverrideColor=new Color(113,239,220)});
    }
    public override void AddRecipes(){
        CreateRecipe().AddIngredient<SaltAzurite>(8).AddIngredient(ItemID.FallenStar,2)
            .AddIngredient(ItemID.Chain,2).AddTile(TileID.Anvils).Register();
    }
}
public sealed partial class Navigator {
    internal bool Gleaming;
}

// A head adornment in the vanity accessory slot: never overrides helmet, hair or wings.
// The six rows are the six iterations of the same tiny ceremonial vessel.
public sealed class Wreath : PlayerDrawLayer
{
    public override Position GetDefaultPosition()=>new AfterParent(PlayerDrawLayers.Head);
    public override bool GetDefaultVisibility(PlayerDrawSet d)
        =>d.drawPlayer.GetModPlayer<Navigator>().Gleaming&&d.shadow==0&&!d.drawPlayer.dead&&!d.drawPlayer.invis;
    public static int Row(int count)=>count switch{<1=>0,<5=>1,<10=>2,<15=>3,<20=>4,_=>5};
    protected override void Draw(ref PlayerDrawSet d){
        var p=d.drawPlayer;
        Vector2 pos=d.Position-Main.screenPosition+p.Size*.5f+p.headPosition+
            new Vector2(0,(-31+1.6f*MathF.Sin(Main.GlobalTimeWrappedHourly*2.5f))*p.gravDir+p.gfxOffY);
        pos=new Vector2(MathF.Round(pos.X),MathF.Round(pos.Y));
        Compose(d.DrawDataCache,pos,ReefLedger.Adornments,(int)(Main.GameUpdateCount/8%8),p.headRotation,p.gravDir);
    }
    public static void Compose(List<DrawData> data,Vector2 pos,int count,int frame,float turn,float gravity){
        int row=Row(count);
        SpriteEffects flip=gravity<0?SpriteEffects.FlipVertically:SpriteEffects.None;
        var rect=new Rectangle((frame%8)*52,row*32,52,32);
        var map=Ink.Art("FX/Diadem");
        if(row>0) {
            var glow=Ink.Art("FX/Halo");
            data.Add(new DrawData(glow,pos,null,Ink.Add(new Color(87,221,248),.1f+row*.022f),0,glow.Size()*.5f,
                new Vector2(81,47)/glow.Width,flip,0));
        }
        data.Add(new DrawData(map,pos,rect,Color.White,turn,new Vector2(26,16),1f,flip,0));
    }
}
