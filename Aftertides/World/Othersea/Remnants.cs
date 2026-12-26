using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using static System.Math;

namespace Aftertides;

internal static partial class Reflection
{
    // Only the initial generation pass can rebuild ground. A mined .wld is
    // authoritative, even when every removable block has since been mined.
    internal static int Recovered;
    internal const int Rebuilt=1;
    internal static bool WasMissing(int band)=>(Recovered&(Rebuilt|1<<band))!=0;
    readonly record struct Landing(int X,int Y,int Kind,int Merit);

    static void SurveyLand(byte[] land,int solids){
        int seed=Main.ActiveWorldFileData.Seed;
        Recovered=0;
        if(solids<(W-84)*(H-84)/100){
            Recovered=Rebuilt;
            RaiseMainland(land,seed);
        }
        var places=new List<Landing>();
        var density=new int[Bands+1];
        // Pick an existing ledge. Favor wide clearings and deep, continuous
        // strata over scraps of furniture, narrow tunnels and lone ore tiles.
        for(int x=80;x<W-80;x++)for(int y=65;y<H-67;y++){
            int index=x*H+y,m=land[index];
            if(m==0)continue;
            density[m]++;
            if(land[index-1]!=0||land[index+1]==0)continue;
            int clear=0;
            while(clear<23&&land[index-clear-1]==0)clear++;
            if(clear<5||land[index-H]==0||land[index+H]==0)continue;
            bool room=true;
            for(int d=1;d<=5;d++)if(land[index-H-d]!=0||land[index+H-d]!=0){room=false;break;}
            if(!room)continue;
            int merit=clear*16+(int)((uint)(x*370248451+y*723443+seed)>>26);
            for(int u=-14;u<=14;u+=2){
                int at=index+u*H;
                for(int v=1;v<=13;v+=3){
                    if(land[at-v]==0)merit+=4;
                    if(land[at+v]==m)merit+=6;
                }
            }
            if(m is Forest or Dunes or Ice or Jungle or Ocean or Hallow or Rot or Blood or Wood)
                merit+=y<Main.worldSurface+18?640:-180;
            else if(m==Rock&&y<Main.rockLayer)merit-=600;
            places.Add(new(x,y,m,merit));
        }
        // Rare sites get first choice so a nearby forest doesn't prevent a
        // single tiny temple or mushroom grove from appearing in the journal.
        int[] order={Temple,Fort,Cloud,Wood,Shroom,Blood,Rot,Hallow,Ocean,Ember,Ice,Jungle,Dunes,Forest,Rock};
        bool Free(int x,int y){
            foreach(var p in Sites)if(p!=default&&Abs(x-p.X)<104&&Abs(y-p.Y)<59)return false;
            return true;
        }
        foreach(int m in order){
            if(density[m]<140)continue;
            int best=int.MinValue;
            foreach(var a in places){
                if(a.Kind!=m||a.Merit<=best||!Free(a.X,a.Y))continue;
                best=a.Merit;Sites[m]=new(a.X,a.Y);
            }
        }
        foreach(int m in order){
            if(Sites[m]!=default)continue;
            Recovered|=1<<m;
            Point aim=Preferred(m);
            Point at=default;
            int best=int.MinValue;
            foreach(var a in places){
                int score=a.Merit/5-Abs(a.X-aim.X)/3-Abs(a.Y-aim.Y)*3;
                if(score<=best||!Free(a.X,a.Y))continue;
                // Do not bury a shaft or fill an old tunnel to fit a replacement.
                int solid=0;
                for(int u=-29;u<=29;u+=3)for(int v=1;v<=18;v+=3)
                    if(land[(a.X+u)*H+a.Y+v]!=0)solid++;
                if(solid<64)continue;
                best=score;at=new(a.X,a.Y);
            }
            if(at==default){
                // An extreme custom map can have no usable ledge at all.
                // Open a niche in rock, otherwise use an isolated sky skerry.
                for(int x=90;x<W-90;x+=53)for(int y=90;y<H-90;y+=42){
                    int score=-Abs(x-aim.X)-Abs(y-aim.Y)*2;
                    if(score<=best||!Free(x,y))continue;
                    best=score;at=new(x,y);
                }
                for(int u=-35;u<=35;u++){
                    int i=(at.X+u)*H+at.Y;
                    int h=Max(0,24-u*u/50);
                    Array.Clear(land,i-h,h);
                    for(int j=0;j<h;j++)land[i+j]=(byte)m;
                }
            }
            Sites[m]=at;
            for(int u=-49;u<=49;u++){
                int depth=26-u*u/94+(int)(3*Sin(.29*u+m));
                int i=(at.X+u)*H+at.Y;
                for(int v=-15;v<depth;v++)
                    if(land[i+v]!=0)land[i+v]=(byte)m;
            }
        }
        // A vanished spawn (or one above a long shaft) uses a surveyed ledge.
        int sx=Main.spawnTileX,sy=Main.spawnTileY;
        bool safe=WorldGen.InWorld(sx,sy,51);
        for(int dx=-1;safe&&dx<=1;dx++){
            int index=(sx+dx)*H+sy;
            if(land[index]==0)safe=false;
            for(int dy=1;dy<=5;dy++)if(land[index-dy]!=0)safe=false;
        }
        if(!safe){
            Main.spawnTileX=Sites[Forest].X;Main.spawnTileY=Sites[Forest].Y;
        }
    }
    static Point Preferred(int m){
        (double x,double y)=m switch{
            Forest=>(.5,.21),Jungle=>(.79,.21),Dunes=>(.38,.21),Ice=>(.22,.20),Ocean=>(.04,.23),
            Rock=>(.56,.53),Shroom=>(.29,.56),Ember=>(.68,.9),Hallow=>(.61,.21),Rot=>(.14,.21),
            Blood=>(.89,.21),Fort=>(.12,.42),Cloud=>(.41,.10),Wood=>(.7,.21),_=>(.79,.61)
        };
        return new((int)(W*x),(int)(H*y));
    }

    // Upgrade physical cells only. Never recreate cells missing from an
    // existing save. Prefer the old living profile at a mixed-material seam.
    internal static void UpgradeGround(){
        int type=ModContent.TileType<MirrorStone>();
        for(int x=42;x<W-42;x++)for(int y=42;y<H-42;y++){
            var t=Main.tile[x,y];
            if(!t.HasTile||t.TileType!=type)continue;
            int m=t.TileFrameX&15;
            if(m==0)m=t.TileFrameY&15;
            if(m==0)continue;
            t.TileFrameX=(short)((t.TileFrameX&16384)|m);
            t.TileFrameY=(short)((t.TileFrameY&16384)|m);
            t.IsActuated=false;
        }
    }
}
