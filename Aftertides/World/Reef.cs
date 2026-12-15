using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.GameContent.Generation;
using Terraria.WorldBuilding;
using Terraria.Localization;
using Terraria.ObjectData;
namespace Aftertides;

public abstract class ReefOre:ModItem
{
    public abstract int Volume{get;}
    public override string Texture=>"Aftertides/Assets/Gear/Ore"+Volume;
    public override void SetStaticDefaults()=>Item.ResearchUnlockCount=50;
    public override void SetDefaults(){
        Item.DefaultToPlaceableTile(Atlas.Seam(Volume));
        Item.width=26;Item.height=24;Item.value=Item.sellPrice(silver:3+5*Volume);
        Item.rare=Volume switch {0=>ItemRarityID.Blue,1=>ItemRarityID.Pink,2=>ItemRarityID.Red,_=>ItemRarityID.Purple};
    }
}
public abstract partial class Vein:ModTile
{
    public abstract int Volume{get;}
    public override string Texture=>"Aftertides/Assets/Tiles/Reef"+Volume;
    public override void SetStaticDefaults()
    {
        Main.tileSolid[Type]=true;Main.tileMergeDirt[Type]=true;Main.tileBlockLight[Type]=true;
        Main.tileSpelunker[Type]=true;Main.tileLighted[Type]=true;Main.tileShine[Type]=725;
        Main.tileOreFinderPriority[Type]=(short)(305+Volume*105);
        TileID.Sets.Ore[Type]=true;
        DustType=DustID.GemSapphire;
        HitSound=SoundID.Tink;
        MinPick=Volume switch{0=>0,1=>100,2=>210,_=>225};
        MineResist=.9f+Volume*.54f;
        AddMapEntry(Atlas.Data[Volume*5+2].Crest,CreateMapEntryName());
        RegisterItemDrop(Atlas.Material(Volume));
    }
    public override void ModifyLight(int i,int j,ref float r,ref float g,ref float b)
    {
        var c=Atlas.Data[Volume*5+2].Pearl.ToVector3()*(.078f+((i*7+j*5)&7)*.017f);
        r=c.X;g=c.Y;b=c.Z;
    }
}
public sealed class SaltAzurite:ReefOre{public override int Volume=>0;}
public sealed class SonorousCopper:ReefOre{public override int Volume=>1;}
public sealed class OctaveInk:ReefOre{public override int Volume=>2;}
public sealed class HomingQuartz:ReefOre{public override int Volume=>3;}
public sealed class SaltAzuriteVein:Vein{public override int Volume=>0;}
public sealed class SonorousCopperVein:Vein{public override int Volume=>1;}
public sealed class OctaveInkVein:Vein{public override int Volume=>2;}
public sealed class HomingQuartzVein:Vein{public override int Volume=>3;}

public sealed partial class ReefWorld:ModSystem
{
    public static int Nearby{get;private set;}
    public override void ClearWorld(){Nearby=duration=Voices=0;Survey.Clear();}
    public override void TileCountsAvailable(ReadOnlySpan<int> counts)
    {
        int n=0;
        for(int j=0;j<4;j++)n+=counts[Atlas.Seam(j)];
        Nearby=n;
    }
    public override void ModifyWorldGenTasks(List<GenPass> tasks,ref double totalWeight)
    {
        tasks.Add(new PassLegacy("Aftertides: Drift Reefs",(progress,configuration)=>{
            progress.Message=Atlas.L("一片海悬在天上…","Suspending the drift reefs…");
            int groups=Math.Min(6,Math.Max(2,Main.maxTilesX/1680));
            var rand=WorldGen.genRand;int built=0;
            for(int group=0;group<groups;group++){
                progress.Set((float)group/groups);
                for(int attempt=0;attempt<85;attempt++){
                    int x=rand.Next(215,Main.maxTilesX-215);
                    if(Math.Abs(x-Main.spawnTileX)<300)continue;
                    int y=rand.Next(76,Math.Max(80,(int)(Main.worldSurface*.55)));
                    int span=rand.Next(21,36);
                    if(!Clear(x,y,span+17,28))continue;
                    Make(x,y,span,1);
                    int towerX=x-span/3;
                    WorldGen.PlaceObject(towerX,y-3,ModContent.TileType<TideLoft>(),true);
                    if(Main.tile[towerX,y-3].TileType!=ModContent.TileType<TideLoft>())Mod.Logger.Warn("No clear base for a waylight at this reef.");
                    Make(x+span/2,y-13,7,1);
                    Make(x-span+3,y+17,8,1);
                    Survey.Add(new Point(x,y));built++;break;
                }
            }
            Mod.Logger.Info("Aftertides: generated "+built+" drift reefs; all placements were in empty sky.");
            progress.Set(1);
        }));
    }
    static bool Clear(int x,int y,int w,int h)
    {
        if(!WorldGen.InWorld(x-w,y-h,33)||!WorldGen.InWorld(x+w,y+h,33))return false;
        if(GenVars.structures==null||!GenVars.structures.CanPlace(new Rectangle(x-w,y-h,2*w+1,2*h+1)))return false;
        for(int xx=x-w;xx<=x+w;xx++)for(int yy=y-h;yy<=y+h;yy++){
            var tile=Main.tile[xx,yy];
            if(tile.HasTile||tile.WallType!=0||tile.LiquidAmount>0||tile.RedWire||tile.BlueWire||tile.GreenWire||tile.YellowWire)return false;
        }
        return true;
    }
    static void Make(int x,int y,int w,int baseVolume)
    {
        for(int k=-w;k<=w;k++){
            float z=k/(float)w;
            int elevation=(int)(MathF.Cos(k*.27f)*1.5f+MathF.Sin(k*.4f)*1.1f);
            if(w>=21&&Math.Abs(k+w/3)<=3)elevation=-2;
            int h=Math.Max(1,(int)((1-z*z)*(w*.36f+2+MathF.Cos(k*.55f)*2)));
            for(int j=0;j<h;j++){
                int a=x+k,b=y+elevation+j;
                Tile tile=Main.tile[a,b];
                if(tile.HasTile)continue;
                int grade=j switch {
                    0=>0,
                    _ when h>8&&Math.Abs(k)<4&&j>h-4=>3,
                    _ when h>6&&j>=h*.56&&j<h-1=>2,
                    _ when (k+2*j)%7<3=>baseVolume,
                    _=>0
                };
                tile.ResetToType((ushort)Atlas.Seam(grade));
            }
        }
        for(int a=x-w-1;a<=x+w+1;a++)for(int b=y-4;b<=y+w*.5f+5;b++)
            if(Main.tile[a,b].HasTile)WorldGen.SquareTileFrame(a,b,true);
    }
}
public sealed class DriftReef:ModBiome
{
    public override string BestiaryIcon=>"Aftertides/Assets/Gear/Ore0";
    public override string BackgroundPath=>"Aftertides/Assets/ReefSky";
    public override SceneEffectPriority Priority=>SceneEffectPriority.BiomeMedium;
    public override int Music=>Main.dedServ?-1:MusicLoader.GetMusicSlot(Mod,"Music/DriftReef");
    public override bool IsBiomeActive(Player player)=>ReefWorld.Nearby>=62;
    public override void OnInBiome(Player player)
    {
        if(Main.dedServ||player.whoAmI!=Main.myPlayer||!Main.rand.NextBool(3))return;
        var p=player.Center+Main.rand.NextVector2Circular(590,359);
        var d=Dust.NewDustPerfect(p,DustID.RainbowMk2,new Vector2(.5f,-Main.rand.NextFloat(.45f,1.55f)),65,
            new Color(112,226,223),Main.rand.NextFloat(.63f,1f));d.noGravity=true;
    }
}
public sealed partial class Navigator:ModPlayer
{
    public override void PostUpdateMiscEffects()
    {
        if(!Player.InModBiome<DriftReef>())return;
        Player.noFallDmg=true;Player.jumpSpeedBoost+=1.2f;
        if(!Atlas.Busy())Player.lifeRegen+=2;
    }
}
public abstract class Weave:ModItem
{
    public abstract int Step{get;}
    public override string Texture=>"Aftertides/Assets/Gear/Weave"+Step;
    public override void SetDefaults(){
        Item.width=34;Item.height=34;Item.accessory=true;Item.value=Item.sellPrice(gold:3+Step*8);
        Item.rare=Step switch{0=>ItemRarityID.Green,1=>ItemRarityID.LightPurple,2=>ItemRarityID.Red,_=>ItemRarityID.Purple};
    }
    public override void UpdateAccessory(Player p,bool hidden){
        if(Step is 0 or 3){p.accFlipper=true;p.ignoreWater=true;p.moveSpeed+=Step==0?.08f:.28f;}
        if(Step is 1 or 3){p.nightVision=true;p.GetCritChance(DamageClass.Generic)+=Step==1?5:12;}
        if(Step is 2 or 3){p.maxMinions+=Step==2?1:2;p.manaCost-=Step==2?.12f:.15f;}
        p.GetDamage(DamageClass.Generic)+=Step switch{1=>.08f,2=>.12f,3=>.2f,_=>0};
    }
    public override void AddRecipes()
    {
        var r=CreateRecipe().AddIngredient(Atlas.Material(Step),Step==3?28:15);
        switch(Step){
            case 0:r.AddIngredient(ItemID.Coral,2).AddTile(TileID.Anvils);break;
            case 1:r.AddIngredient(ItemID.SoulofLight,6).AddIngredient(ItemID.SoulofNight,6).AddTile(TileID.MythrilAnvil);break;
            case 2:r.AddIngredient(ItemID.LunarBar,8).AddTile(TileID.LunarCraftingStation);break;
            case 3:r.AddIngredient<DiverCord>().AddIngredient<GyreLens>().AddIngredient<ChorusPendant>()
                .AddIngredient<LastPearl>().AddTile(TileID.LunarCraftingStation);break;
        }
        r.Register();
    }
}
public sealed class DiverCord:Weave{public override int Step=>0;}
public sealed class GyreLens:Weave{public override int Step=>1;}
public sealed class ChorusPendant:Weave{public override int Step=>2;}
public sealed class Horizon:Weave{public override int Step=>3;}
public sealed class CurrentTea:ModItem
{
    public override string Texture=>"Aftertides/Assets/Gear/Tea";
    public override void SetDefaults(){
        Item.width=26;Item.height=32;Item.maxStack=Item.CommonMaxStack;Item.consumable=true;
        Item.useStyle=ItemUseStyleID.DrinkLiquid;Item.useTime=Item.useAnimation=17;
        Item.UseSound=SoundID.Item3;Item.buffType=BuffID.WellFed;Item.buffTime=18000;
        Item.rare=ItemRarityID.Green;Item.value=Item.sellPrice(silver:2);
    }
    public override bool? UseItem(Player p){if(p.whoAmI==Main.myPlayer)p.AddBuff(BuffID.Flipper,18000);return true;}
    public override void AddRecipes()=>CreateRecipe(2).AddIngredient<SaltAzurite>().AddIngredient(ItemID.BottledWater,2)
        .AddIngredient(ItemID.Daybloom).AddTile(TileID.Bottles).Register();
}
