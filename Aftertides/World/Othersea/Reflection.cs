using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.Generation;
using Terraria.IO;
using Terraria.GameContent;
using System.Runtime.InteropServices;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.WorldBuilding;
using static Aftertides.Atlas;

namespace Aftertides;

// Use the actual world, not a second roll of the seed. Compact material data
// preserves natural relief, caves and material. Never copy inventories,
// chests, mechanisms, NPCs, signs or tile entities into the echo.
internal static class Reflection
{
    internal const int Forest=1,Jungle=2,Dunes=3,Ice=4,Ocean=5,Rock=6,Shroom=7,Ember=8,
        Hallow=9,Rot=10,Blood=11,Fort=12,Cloud=13,Wood=14,Temple=15;
    internal const int Bands=15;
    const string DataKey="Aftertides.Relief1";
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
            uint[] col=new uint[H];ushort[] walls=new ushort[H];
            for(int x=0;x<W;x++){
                bool shore=x<315||x>W-315;
                for(int y=0;y<H;y++){
                    var t=Main.tile[x,y];
                    int code=t.HasUnactuatedTile?lut[t.TileType]:0;
                    if(shore&&code==Dunes&&y<Main.worldSurface+110)code=Ocean;
                    if(code==Forest&&y>Main.rockLayer+18)code=Rock;
                    uint sample=(uint)code;
                    if(code!=0&&t.TileType<TileID.Count&&!Main.tileFrameImportant[t.TileType]){
                        int fx=t.TileFrameX/18,fy=t.TileFrameY/18;
                        int frame=(uint)fx<32&&(uint)fy<31?fy*32+fx:0;
                        sample|=(uint)(t.TileType+1)<<4|(uint)frame<<16;
                    }
                    col[y]=sample;
                    walls[y]=t.WallType<WallID.Count?t.WallType:(ushort)0;
                }
                w.Write(MemoryMarshal.AsBytes(col.AsSpan()));
                w.Write(MemoryMarshal.AsBytes(walls.AsSpan()));
            }
        }
        copy(DataKey,stream.ToArray());
    }

    internal static Func<string,byte[]> Survey;
    internal static void Generate(GenerationProgress progress,GameConfiguration settings){
        if(!IsWorld)throw new InvalidOperationException("Only a reflection can receive a relief.");
        progress.Message=L("海水退去，露出故乡的另一面","The sea retreats from the shape of home");
        var bytes=Survey(DataKey);
        using var r=new BinaryReader(new DeflateStream(new MemoryStream(bytes),CompressionMode.Decompress));
        if(r.ReadInt32()!=W||r.ReadInt32()!=H)throw new InvalidDataException("The two shores have different sizes.");
        Main.spawnTileX=r.ReadInt32();Main.spawnTileY=r.ReadInt32();
        Main.worldSurface=r.ReadDouble();Main.rockLayer=r.ReadDouble();
        ushort type=(ushort)ModContent.TileType<MirrorStone>();
        ReadSky(r);Here=true;
        var records=new uint[H];var walls=new ushort[H];var col=new byte[H];var scores=new int[Bands+1];
        double seed=Main.ActiveWorldFileData.Seed*.00000021;
        Array.Clear(Sites);
        for(int x=0;x<W;x++){
            r.BaseStream.ReadExactly(MemoryMarshal.AsBytes(records.AsSpan()));
            r.BaseStream.ReadExactly(MemoryMarshal.AsBytes(walls.AsSpan()));
            for(int j=0;j<H;j++)col[j]=(byte)(records[j]&15);
            if(x<42||x>=W-42)continue;
            // The abandoned coast has subsided along fault lines. Ravines
            // interrupt the original slopes and fallen roofs plug old caves.
            double f=Math.Sin(.077*x+seed)+.34*Math.Sin(.192*x+3*seed);
            int slip=(int)(f*6+3*Math.Sin(.028*x+seed))+(x/71%3-1)*3;
            int crack=Math.Abs((x+18)%97-48);
            int depth=crack<6?24-3*crack:0;
            for(int y=42;y<H-42;y++){
                int old=col[y];
                bool nearSpawn=Math.Abs(x-Main.spawnTileX)<8&&Math.Abs(y-Main.spawnTileY)<12;
                int cut=slip+depth+(int)(3*Math.Sin(.054*y+.072*x));
                int ruin=nearSpawn?old:col[Math.Clamp(y-cut,42,H-43)];
                if(!nearSpawn&&ruin!=0&&y>Main.worldSurface-60){
                    // Erosion opens discontinuous tunnels in the collapsed side only.
                    int line=(int)(y+11*Math.Sin(.042*x+seed)+6*Math.Sin(.091*x+.03*y));
                    int span=(int)(x+5*Math.Sin(.079*y));
                    if((line+((span/114)*31))%68<4&&span%114>55&&span%114<105)ruin=0;
                }
                var t=Main.tile[x,y];
                if(old==0&&ruin==0){t.WallType=walls[y];continue;}
                t.ResetToType(type);t.WallType=walls[y];
                t.TileFrameX=(short)(records[y]&16383);t.TileFrameY=(short)((records[y]>>16)*16+ruin);
                t.IsActuated=ruin==0;
                if(old==0||col[y-1]!=0||col[y-2]!=0||col[y-3]!=0||col[y-4]!=0||col[y+1]==0)continue;
                int score=(col[y+1]==old?300:0)+(col[y+2]==old?240:0)+(col[y+3]==old?160:0)
                    +(ruin>0&&col[y-cut-1]==0?400:0)+(int)((uint)(x*370248451+y*723443)>>24);
                if(old<=Ocean&&y<Main.worldSurface+30){
                    bool open=true;
                    for(int a=5;a<=38;a++)if(col[y-a]!=0){open=false;break;}
                    if(open)score+=1800;
                }
                if(y>H-160&&old!=Ember)score-=300;
                if(old==Forest&&y>Main.worldSurface+40)score-=300;
                if(score>scores[old]){scores[old]=score;Sites[old]=new Point(x,y);}
            }
            if(x%100==0)progress.Set((double)x/W);
        }
        // Every marker has a clear, two-sided landing, even in a crevice.
        for(int i=1;i<Sites.Length;i++)if(Sites[i]!=default)Refuge(Sites[i],i,type);
        Refuge(new Point(Main.spawnTileX,Main.spawnTileY),Forest,type);
        Strata.SeedVeins(type,Main.ActiveWorldFileData.Seed);
        progress.Set(1);
    }
    static void Refuge(Point p,int kind,ushort type){
        for(int x=p.X-2;x<=p.X+2;x++){
            for(int y=p.Y-5;y<p.Y;y++)Main.tile[x,y].ClearTile();
            var t=Main.tile[x,p.Y];t.ResetToType(type);t.TileFrameX=t.TileFrameY=(short)kind;
        }
    }
    internal static void Clear(){
        Here=false;Saved=0;Array.Clear(Sites);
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

// The two frame coordinates encode the two materials (0 means air). Their
// values travel with vanilla tile sections, so joining clients need no
// second map packet. Rendering resolves the exposed edges after collision.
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
        data.tileLight=Color.Lerp(data.tileLight,Color.White,living?.86f:.83f);
        // Resolve locally installed texture packs at the moment of drawing.
        // No vanilla art is exported, read back from the GPU or redistributed.
        if(!living||Strata.IsOre(Main.tile[i,j],true))return;
        var t=Main.tile[i,j];
        int id=((t.TileFrameX&0x3fff)>>4)-1;if((uint)id>=TileID.Count)return;
        Main.instance.LoadTiles(id);
        var texture=TextureAssets.Tile[id].Value;
        int frame=(t.TileFrameY&0x3fff)>>4;
        int fx=frame%32*18,fy=frame/32*18;
        if(frame==0){
            int variant=(i*7+j*3)%3;
            fx=(1+variant)*18;fy=18;
            if(!Main.tile[i,j-1].HasUnactuatedTile)fy=0;
            else if(!Main.tile[i,j+1].HasUnactuatedTile)fy=36;
            else if(!Main.tile[i-1,j].HasUnactuatedTile){fx=0;fy=variant*18;}
            else if(!Main.tile[i+1,j].HasUnactuatedTile){fx=72;fy=variant*18;}
        }
        if(texture==null||fx+16>texture.Width||fy+16>texture.Height)return;
        data.drawTexture=texture;data.tileFrameX=(short)fx;data.tileFrameY=(short)fy;
    }
}
