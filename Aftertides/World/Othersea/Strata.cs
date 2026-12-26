using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static Aftertides.Reflection;

namespace Aftertides;

// One mineable cell. The low four bits in each frame are the habitat, and
// bit 14 marks a vein on that side. A successful hit removes the whole cell.
internal static class Strata
{
    const int Vein=1<<14;
    internal static readonly Color[] Inks={
        new(157,105,73),new(102,171,78),new(172,97,69),new(230,177,88),
        new(98,148,176),new(192,227,248),new(121,109,109),new(120,123,151),
        new(239,116,55),new(54,217,169),
        new(152,100,69),new(88,149,67),new(164,114,87),new(232,206,154),
        new(134,106,131),new(51,124,216),new(100,72,82),new(197,71,37),
        new(176,138,150),new(132,204,221),new(99,71,96),new(136,83,183),
        new(142,85,68),new(180,54,79),new(101,87,107),new(81,106,156),
        new(141,140,162),new(210,231,255),new(135,97,74),new(196,132,53),
        new(128,83,68),new(227,137,52)
    };
    internal static bool IsOre(Tile tile,bool live)=>((live?tile.TileFrameX:tile.TileFrameY)&Vein)!=0;
    // First five pairs keep their published item names and atlas indexes.
    static readonly int[] BandsByItem={Jungle,Dunes,Ice,Rock,16,Forest,Ocean,Shroom,Ember,Hallow,Rot,Blood,Fort,Reflection.Cloud,Wood,Temple};
    internal static int Band(int index)=>BandsByItem[index/2];
    internal static bool Mineral(int index)=>index is 8 or 9;
    internal static int Kind(int x,int y){
        bool live=TwoShores.Living(x,y);
        var t=Main.tile[x,y];
        if(IsOre(t,live))return live?9:8;
        int habitat=(live?t.TileFrameX:t.TileFrameY)&15;
        int pair=Array.IndexOf(BandsByItem,habitat);
        return (pair<0?6:pair*2)+(live?1:0);
    }
    internal static int Drop(int kind)=>kind switch{
        0=>ModContent.ItemType<RootClay>(),1=>ModContent.ItemType<SpringLoam>(),
        2=>ModContent.ItemType<Windstone>(),3=>ModContent.ItemType<HoneySand>(),
        4=>ModContent.ItemType<SplinterIce>(),5=>ModContent.ItemType<PetalSnow>(),
        6=>ModContent.ItemType<FaultRock>(),7=>ModContent.ItemType<VeilRock>(),
        8=>ModContent.ItemType<CinderAmber>(),9=>ModContent.ItemType<DewJade>(),
        10=>ModContent.ItemType<LitterSoil>(),11=>ModContent.ItemType<FernLoam>(),
        12=>ModContent.ItemType<SaltShale>(),13=>ModContent.ItemType<ShellSand>(),
        14=>ModContent.ItemType<DryHyphae>(),15=>ModContent.ItemType<GlowMycelium>(),
        16=>ModContent.ItemType<SpentBasalt>(),17=>ModContent.ItemType<EmberBasalt>(),
        18=>ModContent.ItemType<DimOpal>(),19=>ModContent.ItemType<IrisOpal>(),
        20=>ModContent.ItemType<ThornFossil>(),21=>ModContent.ItemType<NightBloomStone>(),
        22=>ModContent.ItemType<RibStone>(),23=>ModContent.ItemType<PulseStone>(),
        24=>ModContent.ItemType<BrokenVaultBrick>(),25=>ModContent.ItemType<RoyalVaultBrick>(),
        26=>ModContent.ItemType<StormPumice>(),27=>ModContent.ItemType<DawnCloud>(),
        28=>ModContent.ItemType<SpentTimber>(),29=>ModContent.ItemType<HeartTimber>(),
        30=>ModContent.ItemType<DullSunBrick>(),31=>ModContent.ItemType<SunJadeBrick>(),
        _=>throw new ArgumentOutOfRangeException(nameof(kind))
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
                    // Vary offsets so sites are not flanked by a repeated
                    // pair of identical, symmetrically placed ore seams.
                    if(j!=Dunes&&direction==(live?1:-1)&&r.Next(4)!=0)continue;
                    int x=p.X+direction*(live?r.Next(10,16):r.Next(5,11));
                    if(!WorldGen.InWorld(x,p.Y,43))continue;
                    for(int y=Math.Max(45,p.Y-10);y<Math.Min(H-51,p.Y+12);y++){
                        var t=Main.tile[x,y];
                        if(!t.HasTile||((live?t.TileFrameX:t.TileFrameY)&15)==0)continue;
                        Outcrop(x,y+3+r.Next(5),r.Next(2,5));break;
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
    public override void SetStaticDefaults()=>Item.ResearchUnlockCount=Strata.Mineral(Index)?25:100;
    public override void SetDefaults(){
        Item.DefaultToPlaceableTile(Mod.Find<ModTile>(Name+"Tile").Type);
        Item.width=22;Item.height=22;Item.maxStack=Item.CommonMaxStack;
        if(Strata.Mineral(Index)){Item.rare=ItemRarityID.Cyan;Item.value=Item.sellPrice(silver:4);}
    }
}
public abstract class ShoreSampleTile : ModTile
{
    public abstract int Index {get;}
    public override string Texture=>"Aftertides/Assets/Othersea/Earth";
    public override void SetStaticDefaults(){
        Main.tileSolid[Type]=Main.tileBlockLight[Type]=true;
        int band=Strata.Band(Index);
        DustType=band switch{
            Forest or Jungle or Dunes or Ocean or Shroom=>DustID.Dirt,
            Ice or Reflection.Cloud=>DustID.Ice,Wood=>DustID.WoodFurniture,_=>DustID.Stone};
        HitSound=DustType==DustID.Stone?SoundID.Tink:SoundID.Dig;
        if(Strata.Mineral(Index)){Main.tileSpelunker[Type]=true;TileID.Sets.Ore[Type]=true;MinPick=200;}
        AddMapEntry(Strata.Inks[Index],Terraria.Localization.Language.GetOrRegister("Mods.Aftertides.Items."+Name[..^4]+".DisplayName"));
        RegisterItemDrop(Strata.Drop(Index));
    }
    public override void SetDrawPositions(int i,int j,ref int width,ref int offsetY,ref int height,ref short x,ref short y){
        int band=Strata.Band(Index);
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

public sealed class LitterSoil : ShoreSample {public override int Index=>10;}
public sealed class LitterSoilTile : ShoreSampleTile {public override int Index=>10;}
public sealed class FernLoam : ShoreSample {public override int Index=>11;}
public sealed class FernLoamTile : ShoreSampleTile {public override int Index=>11;}
public sealed class SaltShale : ShoreSample {public override int Index=>12;}
public sealed class SaltShaleTile : ShoreSampleTile {public override int Index=>12;}
public sealed class ShellSand : ShoreSample {public override int Index=>13;}
public sealed class ShellSandTile : ShoreSampleTile {public override int Index=>13;}
public sealed class DryHyphae : ShoreSample {public override int Index=>14;}
public sealed class DryHyphaeTile : ShoreSampleTile {public override int Index=>14;}
public sealed class GlowMycelium : ShoreSample {public override int Index=>15;}
public sealed class GlowMyceliumTile : ShoreSampleTile {public override int Index=>15;}
public sealed class SpentBasalt : ShoreSample {public override int Index=>16;}
public sealed class SpentBasaltTile : ShoreSampleTile {public override int Index=>16;}
public sealed class EmberBasalt : ShoreSample {public override int Index=>17;}
public sealed class EmberBasaltTile : ShoreSampleTile {public override int Index=>17;}
public sealed class DimOpal : ShoreSample {public override int Index=>18;}
public sealed class DimOpalTile : ShoreSampleTile {public override int Index=>18;}
public sealed class IrisOpal : ShoreSample {public override int Index=>19;}
public sealed class IrisOpalTile : ShoreSampleTile {public override int Index=>19;}
public sealed class ThornFossil : ShoreSample {public override int Index=>20;}
public sealed class ThornFossilTile : ShoreSampleTile {public override int Index=>20;}
public sealed class NightBloomStone : ShoreSample {public override int Index=>21;}
public sealed class NightBloomStoneTile : ShoreSampleTile {public override int Index=>21;}
public sealed class RibStone : ShoreSample {public override int Index=>22;}
public sealed class RibStoneTile : ShoreSampleTile {public override int Index=>22;}
public sealed class PulseStone : ShoreSample {public override int Index=>23;}
public sealed class PulseStoneTile : ShoreSampleTile {public override int Index=>23;}
public sealed class BrokenVaultBrick : ShoreSample {public override int Index=>24;}
public sealed class BrokenVaultBrickTile : ShoreSampleTile {public override int Index=>24;}
public sealed class RoyalVaultBrick : ShoreSample {public override int Index=>25;}
public sealed class RoyalVaultBrickTile : ShoreSampleTile {public override int Index=>25;}
public sealed class StormPumice : ShoreSample {public override int Index=>26;}
public sealed class StormPumiceTile : ShoreSampleTile {public override int Index=>26;}
public sealed class DawnCloud : ShoreSample {public override int Index=>27;}
public sealed class DawnCloudTile : ShoreSampleTile {public override int Index=>27;}
public sealed class SpentTimber : ShoreSample {public override int Index=>28;}
public sealed class SpentTimberTile : ShoreSampleTile {public override int Index=>28;}
public sealed class HeartTimber : ShoreSample {public override int Index=>29;}
public sealed class HeartTimberTile : ShoreSampleTile {public override int Index=>29;}
public sealed class DullSunBrick : ShoreSample {public override int Index=>30;}
public sealed class DullSunBrickTile : ShoreSampleTile {public override int Index=>30;}
public sealed class SunJadeBrick : ShoreSample {public override int Index=>31;}
public sealed class SunJadeBrickTile : ShoreSampleTile {public override int Index=>31;}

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
