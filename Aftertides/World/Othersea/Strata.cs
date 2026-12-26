using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static Aftertides.Reflection;

namespace Aftertides;

// One mineable cell. The low four bits in each frame are the habitat, the
// next ten store the source tile / frame. Bit 14 marks an independent vein
// on that side. Terraria removes the entire cell with one successful hit.
internal static class Strata
{
    const int Vein=1<<14;
    internal static readonly Color[] Inks={
        new(157,105,73),new(102,171,78),new(172,97,69),new(230,177,88),
        new(98,148,176),new(192,227,248),new(121,109,109),new(120,123,151),
        new(239,116,55),new(54,217,169)
    };
    internal static bool IsOre(Tile tile,bool live)=>((live?tile.TileFrameX:tile.TileFrameY)&Vein)!=0;
    internal static int Kind(int x,int y){
        bool live=TwoShores.Living(x,y);
        var t=Main.tile[x,y];
        if(IsOre(t,live))return live?9:8;
        int habitat=(live?t.TileFrameX:t.TileFrameY)&15;
        int group=habitat switch{Forest or Jungle or Wood or Shroom=>0,Dunes or Ocean=>2,Ice=>4,_=>6};
        return group+(live?1:0);
    }
    internal static int Drop(int kind)=>kind switch{
        0=>ModContent.ItemType<RootClay>(),1=>ModContent.ItemType<SpringLoam>(),
        2=>ModContent.ItemType<Windstone>(),3=>ModContent.ItemType<HoneySand>(),
        4=>ModContent.ItemType<SplinterIce>(),5=>ModContent.ItemType<PetalSnow>(),
        6=>ModContent.ItemType<FaultRock>(),7=>ModContent.ItemType<VeilRock>(),
        8=>ModContent.ItemType<CinderAmber>(),_=>ModContent.ItemType<DewJade>()
    };
    internal static void SeedVeins(int tileType,int seed){
        // Separate random streams keep the seams independent of one another.
        // The two ores occasionally coincide. The miner chooses one.
        for(int side=0;side<2;side++){
            bool live=side!=0;
            var r=new Random(seed^(live?1510849:8373559));
            void Outcrop(int x,int y,int size){
                int bend=r.Next(2)*2-1;
                for(int u=-size;u<=size;u++){
                    int height=1+r.Next(2)+(size-Math.Abs(u))/3;
                    int v0=y+bend*u/2;
                    for(int v=0;v<height;v++){
                        int a=x+u,b=v0+v;
                        if(!WorldGen.InWorld(a,b,43)||Math.Abs(a-Main.spawnTileX)<6&&Math.Abs(b-Main.spawnTileY)<6)continue;
                        var t=Main.tile[a,b];
                        if(!t.HasTile||t.TileType!=tileType)continue;
                        int m=(live?t.TileFrameX:t.TileFrameY)&15;
                        if(m==0||m==Fort||m==Wood||m==Temple)continue;
                        var above=Main.tile[a,b-1];
                        if(!above.HasTile||((live?above.TileFrameX:above.TileFrameY)&15)==0)continue;
                        if(live)t.TileFrameX|=Vein;else t.TileFrameY|=Vein;
                    }
                }
            }
            for(int i=0;i<W*H/3950;i++)
                Outcrop(r.Next(52,W-52),r.Next((int)Main.worldSurface-24,H-52),r.Next(2,6));
            // A shallow, readable outcrop introduces the choice near each seed.
            for(int j=1;j<Sites.Length;j++){
                var p=Sites[j];if(p==default)continue;
                for(int direction=-1;direction<=1;direction+=2){
                    int x=p.X+direction*(live?13:8);
                    if(!WorldGen.InWorld(x,p.Y,43))continue;
                    for(int y=Math.Max(45,p.Y-10);y<Math.Min(H-51,p.Y+12);y++){
                        var t=Main.tile[x,y];
                        if(!t.HasTile||((live?t.TileFrameX:t.TileFrameY)&15)==0)continue;
                        Outcrop(x,y+4+r.Next(3),r.Next(2,5));break;
                    }
                }
            }
        }
    }
}

public sealed partial class MirrorStone
{
    public override ushort GetMapOption(int i,int j)=>(ushort)Strata.Kind(i,j);
    public override bool IsTileSpelunkable(int i,int j)=>Main.tile[i,j].HasUnactuatedTile&&Strata.IsOre(Main.tile[i,j],TwoShores.Living(i,j));
    // Standard server-side tile drop processing handles noItem, partial strikes
    // and network replication. There is no secondary drop on a lamp change.
    public override IEnumerable<Item> GetItemDrops(int i,int j){
        if(Main.tile[i,j].HasUnactuatedTile&&HereAndAway(i,j))yield return new Item(Strata.Drop(Strata.Kind(i,j)));
    }
    public override void MouseOver(int i,int j){
        if(!Main.tile[i,j].HasUnactuatedTile||!HereAndAway(i,j))return;
        var p=Main.LocalPlayer;
        if(p.HeldItem.pick<=0)return;
        p.cursorItemIconEnabled=true;p.cursorItemIconID=Strata.Drop(Strata.Kind(i,j));
    }
}

// Carried blocks have a single identity, even when built into the home world.
public abstract class ShoreSample : ModItem
{
    public abstract int Index {get;}
    public override string Texture=>"Aftertides/Assets/Othersea/Sample"+Index;
    public override void SetStaticDefaults()=>Item.ResearchUnlockCount=Index>=8?25:100;
    public override void SetDefaults(){
        Item.DefaultToPlaceableTile(Mod.Find<ModTile>(Name+"Tile").Type);
        Item.width=22;Item.height=22;Item.maxStack=Item.CommonMaxStack;
        if(Index>=8){Item.rare=ItemRarityID.Cyan;Item.value=Item.sellPrice(silver:4);}
    }
}
public abstract class ShoreSampleTile : ModTile
{
    public abstract int Index {get;}
    public override string Texture=>"Aftertides/Assets/Othersea/Earth";
    public override void SetStaticDefaults(){
        Main.tileSolid[Type]=Main.tileBlockLight[Type]=true;
        DustType=Index<4?DustID.Dirt:Index<6?DustID.Ice:DustID.Stone;
        HitSound=Index>=6?SoundID.Tink:SoundID.Dig;
        if(Index>=8){Main.tileSpelunker[Type]=true;TileID.Sets.Ore[Type]=true;MinPick=200;}
        AddMapEntry(Strata.Inks[Index],Terraria.Localization.Language.GetOrRegister("Mods.Aftertides.Items."+Name[..^4]+".DisplayName"));
        RegisterItemDrop(Strata.Drop(Index));
    }
    public override void SetDrawPositions(int i,int j,ref int width,ref int offsetY,ref int height,ref short x,ref short y){
        int band=(Index/2) switch{0=>2,1=>3,2=>4,3=>6,_=>16};
        int row=j>0&&!Main.tile[i,j-1].HasUnactuatedTile?8:j%8;
        x=(short)(16*((i%16)+(Index%2)*16));y=(short)((band-1)*192+16*row);
    }
}
public sealed class RootClay : ShoreSample {public override int Index=>0;}
public sealed class RootClayTile : ShoreSampleTile {public override int Index=>0;}
public sealed class SpringLoam : ShoreSample {public override int Index=>1;}
public sealed class SpringLoamTile : ShoreSampleTile {public override int Index=>1;}
public sealed class Windstone : ShoreSample {public override int Index=>2;}
public sealed class WindstoneTile : ShoreSampleTile {public override int Index=>2;}
public sealed class HoneySand : ShoreSample {public override int Index=>3;}
public sealed class HoneySandTile : ShoreSampleTile {public override int Index=>3;}
public sealed class SplinterIce : ShoreSample {public override int Index=>4;}
public sealed class SplinterIceTile : ShoreSampleTile {public override int Index=>4;}
public sealed class PetalSnow : ShoreSample {public override int Index=>5;}
public sealed class PetalSnowTile : ShoreSampleTile {public override int Index=>5;}
public sealed class FaultRock : ShoreSample {public override int Index=>6;}
public sealed class FaultRockTile : ShoreSampleTile {public override int Index=>6;}
public sealed class VeilRock : ShoreSample {public override int Index=>7;}
public sealed class VeilRockTile : ShoreSampleTile {public override int Index=>7;}
public sealed class CinderAmber : ShoreSample {public override int Index=>8;}
public sealed class CinderAmberTile : ShoreSampleTile {public override int Index=>8;}
public sealed class DewJade : ShoreSample {public override int Index=>9;}
public sealed class DewJadeTile : ShoreSampleTile {public override int Index=>9;}

// A reason to revisit a vein from both sides. Trade surplus ore for
// restoration materials even after all the one-time caches have been found.
public sealed partial class Othersea
{
    public override void AddRecipes(){
        Recipe.Create(ModContent.ItemType<WindowGlass>(),2)
            .AddIngredient<CinderAmber>(3).AddIngredient<DewJade>(3)
            .AddIngredient(ItemID.Glass,2).AddTile(TileID.AdamantiteForge).Register();
    }
}
