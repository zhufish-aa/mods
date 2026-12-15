using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Aftertides;
using T=Terraria.Main;
namespace SoundingLab;

public sealed partial class Probe
{
    void Topography()
    {
        Check(T.netMode==NetmodeID.Server&&T.dedServ&&T.worldName.StartsWith("Driftglass")&&
            Netplay.Clients?.Any(c=>c?.Socket?.IsConnected()==true)!=true&&File.Exists(Lab+@"\qa-local.flag"),"isolated map sample");
        var enclosed=typeof(KarstWorld);
        const BindingFlags info=BindingFlags.Static|BindingFlags.NonPublic;
        var types=(bool[])enclosed.GetMethod("Geology",info).Invoke(null,null);
        var eligible=enclosed.GetMethod("Rock",info).CreateDelegate<Func<Tile,bool[],bool>>();
        int roof=Math.Max(55,(int)(T.worldSurface*.5)-54);
        int high=Math.Min(T.maxTilesY-188,roof+605);
        int width=T.maxTilesX;
        var grid=new int[width+1,high-roof+1];
        var salt=new int[width,high-roof];
        var total=new Dictionary<int,int>();
        for(int x=0;x<width;x++){
            int count=0;
            for(int y=roof;y<high;y++){
                var tile=T.tile[x,y];
                if(!eligible(tile,types)){
                    int kind=tile.HasTile&&(tile.TileType>=types.Length||!types[tile.TileType])?tile.TileType:tile.LiquidAmount>0&&tile.LiquidType!=LiquidID.Water?-10000-tile.LiquidType:-tile.WallType-1;
                    total.TryGetValue(kind,out int old);total[kind]=old+1;
                    salt[x,y-roof]=kind;count++;
                }
                grid[x+1,y+1-roof]=count+grid[x,y+1-roof];
            }
        }
        int Sum(int x,int y,int w,int h)=>grid[x+w,y+h]+grid[x,y]-grid[x+w,y]-grid[x,y+h];
        string Explain(int x,int y,int w,int h){
            var v=new Dictionary<int,int>();
            for(int i=x;i<x+w;i++)for(int j=y;j<y+h;j++){
                if(salt[i,j]==0)continue;
                v.TryGetValue(salt[i,j],out int old);v[salt[i,j]]=old+1;
            }
            return String.Join(",",v.OrderByDescending(item=>item.Value).Take(7).Select(p=>$"{p.Key}:{p.Value}"));
        }
        Write($"TOPOGRAPHY {T.worldName} seed={T.ActiveWorldFileData.SeedText} dungeon={T.dungeonX} y={roof}..{high} karst={KarstWorld.Present} river={Cloudbank.Natural} region={DeepReef.Cap}");
        Write("TOP-BLOCKS "+String.Join(",",total.OrderByDescending(i=>i.Value).Take(30).Select(p=>$"{p.Key}:{p.Value}")));
        for(int sector=0;sector<8;sector++){
            int first=Math.Max(51,width*sector/8-92);
            int last=Math.Min(width-240,width*(sector+1)/8-92);
            int b=1000000,x0=0,y0=0,standard=0;int best=-1,x1=0,y1=0,highbank=-1,shelter=-1,hx=0,hy=0;
            for(int y=0;y<high-roof-129;y+=2)
            for(int x=first;x<=last;x+=2){
                int n=Sum(x,y,185,129);
                if(y+roof>=T.worldSurface+21&&n==0)standard++;
                if(n==0&&y>best){best=y;x1=x;y1=y+roof;}
                if(n==0&&y>=18&&y>highbank){
                    for(int lip=24;lip<=160;lip+=136){
                        bool clear=true;
                        for(int k=lip-3;k<=lip+3;k++)
                            for(int t=y-15;t<=y-7;t++){
                                var cell=T.tile[x+k,t+roof];
                                if(cell.LiquidAmount>0||!eligible(cell,types)||cell.HasTile&&(cell.TileType is TileID.Sand or TileID.Silt))clear=false;
                            }
                        if(!clear)continue;
                        highbank=y;hx=x;hy=y+roof;
                        bool ground=true;
                        for(int u=20;u<167;u+=6) {
                            bool any=false;
                            for(int b0=-3;b0<32;b0++)if(T.tile[x+u,y+b0+roof].HasTile)any=true;
                            if(!any)ground=false;
                        }
                        if(ground)shelter=hy;
                    }
                }
                if(n<b){b=n;x0=x;y0=y;}
            }
            Write($"SECTOR {sector} usable={standard} low={x1}x{y1} roof={hx}x{hy} bed={shelter} nearest={x0}x{roof+y0} vetoes={b}: {Explain(x0,y0,185,129)}");
        }
    }
}
