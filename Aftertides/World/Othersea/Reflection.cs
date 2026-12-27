using System;
using System.IO;
using System.IO.Compression;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.IO;
using System.Runtime.InteropServices;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.WorldBuilding;
using static Aftertides.Atlas;

namespace Aftertides;

// Use the actual world, not a second roll of the seed. Compact material data
// preserves natural relief, caves and material. Never copy inventories,
// chests, mechanisms, NPCs, signs or tile entities into the echo.
internal static partial class Reflection
{
    internal const int Forest=1,Jungle=2,Dunes=3,Ice=4,Ocean=5,Rock=6,Shroom=7,Ember=8,
        Hallow=9,Rot=10,Blood=11,Fort=12,Cloud=13,Wood=14,Temple=15;
    internal const int Bands=15;
    const string DataKey="Aftertides.Relief2";
    internal static bool Here;
    internal static int W=>Main.maxTilesX;
    internal static int H=>Main.maxTilesY;
    internal static int Saved;
    internal static Vector2 ReturnPoint;
    internal static readonly Point[] Sites=new Point[Bands+1];
    internal static string WorldKey(int w,int h)=>(w,h) switch{
        (4200,1200)=>"DrownedSmall",(6400,1800)=>"DrownedMedium",(8400,2400)=>"DrownedLarge",_=>null
    };
    internal static bool IsWorld=>Othersea.Library?.Call("Current") is string name&&name.StartsWith("Aftertides/Drowned",StringComparison.Ordinal);
    internal static string Land(int n)=>L(names[n],english[n]);
    static readonly string[] names={"空谷","林地","丛林","沙漠","冰原","海岸","洞窟","蘑菇林","地狱","神圣地","腐化地","猩红地","地牢","浮空岛","旧居","神庙"};
    static readonly string[] english={"Hollow","Forest","Jungle","Desert","Tundra","Ocean","Cavern","Fungal grove","Underworld","Hallow","Corruption","Crimson","Dungeon","Clouds","Homestead","Temple"};
    static byte Material(int t)=>t switch {
        TileID.JungleGrass or TileID.Mud or TileID.JungleThorns or TileID.Hive=>Jungle,
        TileID.Sand or TileID.Sandstone or TileID.HardenedSand or TileID.DesertFossil=>Dunes,
        TileID.SnowBlock or TileID.IceBlock or TileID.BreakableIce=>Ice,
        TileID.MushroomGrass or TileID.MushroomBlock=>Shroom,
        TileID.Ash or TileID.AshGrass or TileID.Hellstone or TileID.HellstoneBrick or TileID.ObsidianBrick=>Ember,
        TileID.HallowedGrass or TileID.Pearlstone or TileID.Pearlsand or TileID.HallowedIce=>Hallow,
        TileID.CorruptGrass or TileID.Ebonstone or TileID.Ebonsand or TileID.CorruptIce=>Rot,
        TileID.CrimsonGrass or TileID.Crimstone or TileID.Crimsand or TileID.FleshIce=>Blood,
        TileID.LihzahrdBrick=>Temple,
        TileID.Cloud or TileID.RainCloud or TileID.SnowCloud or TileID.Sunplate=>Cloud,
        TileID.WoodBlock or TileID.BorealWood or TileID.RichMahogany or TileID.LivingWood or TileID.PalmWood=>Wood,
        TileID.Dirt or TileID.Grass or TileID.ClayBlock or TileID.LeafBlock=>Forest,
        _=>(byte)(Main.tileDungeon[t]?Fort:Rock)
    };
    // Use the home world's chosen surface panoramas and cave backgrounds.
    // The normal engine still handles parallax, tree styles and weather.
    static void WriteSky(BinaryWriter w){
        foreach(int v in new[]{WorldGen.treeBG1,WorldGen.corruptBG,WorldGen.jungleBG,WorldGen.snowBG,WorldGen.hallowBG,
            WorldGen.crimsonBG,WorldGen.desertBG,WorldGen.oceanBG,WorldGen.mushroomBG,WorldGen.underworldBG,
            WorldGen.treeBG2,WorldGen.treeBG3,WorldGen.treeBG4})w.Write((byte)v);
        foreach(int[] list in new[]{Main.treeX,Main.treeStyle,Main.caveBackX,Main.caveBackStyle})foreach(int v in list)w.Write(v);
        w.Write(Main.iceBackStyle);w.Write(Main.jungleBackStyle);w.Write(Main.hellBackStyle);
    }
    static void ReadSky(BinaryReader r){
        for(int i=0;i<13;i++)WorldGen.setBG(i,r.ReadByte());
        foreach(int[] list in new[]{Main.treeX,Main.treeStyle,Main.caveBackX,Main.caveBackStyle})
            for(int k=0;k<list.Length;k++)list[k]=r.ReadInt32();
        Main.iceBackStyle=r.ReadInt32();Main.jungleBackStyle=r.ReadInt32();Main.hellBackStyle=r.ReadInt32();
    }
    // Source dimensions come from the save. SWL transports the compressed
    // survey through its world-data channel, including on dedicated servers.
    internal static void Capture(Action<string,object> copy){
        if(Here||Othersea.Active||WorldKey(W,H)==null||!NPC.downedMoonlord)return;
        if(Main.netMode==NetmodeID.SinglePlayer&&!IsWorld)return;
        var lut=new byte[TileLoader.TileCount];
        for(int i=0;i<lut.Length;i++)
            if(Main.tileSolid[i]&&!Main.tileSolidTop[i]&&!Main.tileContainer[i])lut[i]=Material(i);
        using var stream=new MemoryStream();
        using(var output=new DeflateStream(stream,CompressionLevel.Fastest,true))
        using(var w=new BinaryWriter(output)){
            w.Write(W);w.Write(H);w.Write(Main.spawnTileX);w.Write(Main.spawnTileY);
            w.Write(Main.worldSurface);w.Write(Main.rockLayer);
            WriteSky(w);
            var col=new byte[H];var walls=new ushort[H];
            for(int x=0;x<W;x++){
                bool shore=x<315||x>W-315;
                for(int y=0;y<H;y++){
                    var t=Main.tile[x,y];
                    int code=t.HasUnactuatedTile?lut[t.TileType]:0;
                    if(shore&&code==Dunes&&y<Main.worldSurface+110)code=Ocean;
                    if(code==Forest&&y>Main.rockLayer+18)code=Rock;
                    // A water sample occupies an empty cell, never a solid material id.
                    col[y]=code==0&&t.LiquidAmount>0&&t.LiquidType==LiquidID.Water?
                        (byte)(128+(t.LiquidAmount>>1)):(byte)code;
                    // The panorama takes the place of natural cave backing.
                    // Keep the built walls of the player's old settlements.
                    walls[y]=t.WallType<WallID.Count&&Main.wallHouse[t.WallType]?t.WallType:(ushort)0;
                }
                w.Write(col);
                w.Write(MemoryMarshal.AsBytes(walls.AsSpan()));
            }
        }
        copy(DataKey,stream.ToArray());
    }

    internal static Func<string,byte[]> Survey;
    internal static void Generate(GenerationProgress progress,GameConfiguration settings){
        if(!IsWorld)throw new InvalidOperationException("Only a reflection can receive a relief.");
        progress.Message=L("封印退去，露出破败的现实","The broken seal reveals the ruined world");
        var bytes=Survey(DataKey);
        using var r=new BinaryReader(new DeflateStream(new MemoryStream(bytes),CompressionMode.Decompress));
        if(r.ReadInt32()!=W||r.ReadInt32()!=H)throw new InvalidDataException("The two shores have different sizes.");
        Main.spawnTileX=r.ReadInt32();Main.spawnTileY=r.ReadInt32();
        Main.worldSurface=r.ReadDouble();Main.rockLayer=r.ReadDouble();
        ushort type=(ushort)ModContent.TileType<MirrorStone>();
        ReadSky(r);Here=true;
        var rock=new byte[W*H];
        var walls=new ushort[H];
        Array.Clear(Sites);
        int solids=0;
        for(int x=0;x<W;x++){
            r.BaseStream.ReadExactly(rock.AsSpan(x*H,H));
            r.BaseStream.ReadExactly(MemoryMarshal.AsBytes(walls.AsSpan()));
            if(x<42||x>=W-42)continue;
            for(int y=42;y<H-42;y++){
                if(rock[x*H+y]>=128){
                    Tile water=Main.tile[x,y];water.LiquidType=LiquidID.Water;
                    water.LiquidAmount=(byte)((rock[x*H+y]-128)*2+1);rock[x*H+y]=0;
                }
                if(rock[x*H+y]!=0)solids++;
                if(walls[y]!=0)Main.tile[x,y].WallType=walls[y];
            }
        }
        progress.Set(.25);
        // This pass runs once, in the outer world only. No refresh on load,
        // no propagation of mining back to the player's pre-Moon home.
        SurveyLand(rock,solids);
        progress.Set(.59);
        for(int x=42;x<W-42;x++){
            for(int y=42;y<H-42;y++){
                int m=rock[x*H+y];
                if(m==0)continue;
                var t=Main.tile[x,y];
                ushort wall=t.WallType;
                t.ResetToType(type);
                t.WallType=wall;
                t.TileFrameX=t.TileFrameY=(short)m;
            }
            if(x%100==0)progress.Set(.59+.37*x/W);
        }
        Strata.SeedVeins(type,Main.ActiveWorldFileData.Seed);
        HarbourWorld.OldGold();
        progress.Set(1);
    }
    internal static void Clear(){
        Here=false;Saved=0;Recovered=0;Array.Clear(Sites);
    }
    internal static bool Lit(int k)=>k>0&&k<=Bands&&(Saved&(1<<k))!=0;
    internal static Vector2 Centre(int k)=>Sites[k].ToVector2()*16+new Vector2(8,-21);
    internal static int Nearest(Vector2 at,bool undiscovered=false){
        float d=float.MaxValue;int result=0;
        for(int k=1;k<Sites.Length;k++){
            if(Sites[k]==default||undiscovered&&Lit(k))continue;
            float l=Vector2.DistanceSquared(at,Centre(k));
            if(l<d){d=l;result=k;}
        }
        return result;
    }
}

// One physical tile, two visible faces. The per-face ore flags travel with
// vanilla tile sections. Light never toggles collision on this tile.
public sealed partial class MirrorStone : ModTile
{
    public override string Texture=>"Aftertides/Assets/Othersea/Earth";
    public override void SetStaticDefaults(){
        Main.tileSolid[Type]=Main.tileFrameImportant[Type]=true;
        Main.tileNoAttach[Type]=true;Main.tileBlockLight[Type]=true;
        MinPick=200;MineResist=.92f;DustType=DustID.Stone;HitSound=SoundID.Dig;
        foreach(var color in Strata.Inks)AddMapEntry(color,CreateMapEntryName());
    }
    public override bool PreDraw(int i,int j,Microsoft.Xna.Framework.Graphics.SpriteBatch batch)=>Main.tile[i,j].HasUnactuatedTile;
    public override bool CanKillTile(int i,int j,ref bool damaged)=>HereAndAway(i,j);
    static bool HereAndAway(int i,int j){
        if(!Reflection.Here||!Main.tile[i,j].HasUnactuatedTile)return false;
        foreach(var point in Reflection.Sites)if(point.Y==j&&Math.Abs(point.X-i)<=2)return false;
        return true;
    }
    public override bool CanExplode(int i,int j)=>false;
    public override bool CanReplace(int i,int j,int type)=>false;
    public override bool Slope(int i,int j)=>false;
    public override bool TileFrame(int i,int j,ref bool reset,ref bool noBreak)=>false;
    public override void SetDrawPositions(int i,int j,ref int width,ref int offsetY,ref int height,ref short x,ref short y){
        if(!WorldGen.InWorld(i,j,2))return;
        bool lit=TwoShores.Living(i,j);
        var t=Main.tile[i,j];int m=Math.Clamp((lit?t.TileFrameX:t.TileFrameY)&15,1,Reflection.Bands);
        if(Strata.IsOre(t,lit))m=16;
        int row=!Main.tile[i,j-1].HasUnactuatedTile?8:!Main.tile[i,j+1].HasUnactuatedTile?9:
            !Main.tile[i-1,j].HasUnactuatedTile?10:!Main.tile[i+1,j].HasUnactuatedTile?11:j%8;
        x=(short)(16*((i%16)+(lit?16:0)));y=(short)((m-1)*192+16*row);
    }
    public override void DrawEffects(int i,int j,Microsoft.Xna.Framework.Graphics.SpriteBatch spriteBatch,ref Terraria.DataStructures.TileDrawInfo data){
        bool living=TwoShores.Living(i,j);
        float depth=MathHelper.SmoothStep(0,1,Math.Clamp((j-(float)Main.worldSurface)/30f,0,1));
        data.tileLight=Color.Lerp(data.tileLight,Color.White,(living?.86f:.83f)-depth*.13f);
    }
}
