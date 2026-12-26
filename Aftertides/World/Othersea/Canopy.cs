using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using static Aftertides.Othersea;
using static Aftertides.Reflection;
using static System.MathF;
namespace Aftertides;

public sealed partial class Othersea
{
    // SceneMetrics normally counts TileIDs. Count the original classifications
    // over the same 169 x 124 area when the physical tiles are MirrorStone.
    public override void TileCountsAvailable(ReadOnlySpan<int> tileCounts){
        if(!Here||Main.dedServ||Main.gameMenu||Main.myPlayer>=Main.maxPlayers)return;
        var tile=ModContent.TileType<MirrorStone>();
        var centre=Main.LocalPlayer.Center.ToTileCoordinates();
        Span<int> biome=stackalloc int[Bands+1];biome.Clear();
        for(int x=Math.Max(0,centre.X-84);x<=Math.Min(Main.maxTilesX-1,centre.X+84);x++){
            for(int y=Math.Max(0,centre.Y-62);y<Math.Min(Main.maxTilesY,centre.Y+62);y++){
                var a=Main.tile[x,y];if(!a.HasTile||a.TileType!=tile)continue;
                biome[a.TileFrameX&15]++;
            }
        }
        var m=Main.SceneMetrics;
        m.SnowTileCount=biome[Ice];m.JungleTileCount=biome[Jungle]+biome[Temple];
        m.SandTileCount=biome[Dunes];m.MushroomTileCount=biome[Shroom];
        m.HolyTileCount=biome[Hallow];m.EvilTileCount=biome[Rot];m.BloodTileCount=biome[Blood];
        m.DungeonTileCount=biome[Fort];
    }
}
internal static partial class OtherseaArt
{
    static int RegionAt(Vector2 pos){
        Point q=pos.ToTileCoordinates();
        Span<int> seen=stackalloc int[Bands+1];seen.Clear();
        int stone=ModContent.TileType<MirrorStone>();
        for(int x=q.X-25;x<=q.X+25;x+=2){
            for(int y=q.Y-8;y<=q.Y+21;y++){
                if(!WorldGen.InWorld(x,y,1))continue;
                var t=Main.tile[x,y];if(t.HasTile&&t.TileType==stone)seen[t.TileFrameX&15]++;
            }
        }
        int region=Forest;
        for(int n=1;n<=Bands;n++)if(seen[n]>seen[region])region=n;
        return region;
    }
    // The actual Terraria panorama, weather and day/night cycle have already
    // rendered. Both sides keep those pixels. Only add near-field detail.
    static void Cutaway(SpriteBatch b,Matrix view){
        int region=RegionAt(Main.LocalPlayer.Center);
        bool masked=lights>0&&Prepare(b.GraphicsDevice,view);
        void Begin(Effect shader=null)=>b.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,
            DepthStencilState.None,RasterizerState.CullNone,shader,view);
        if(masked){
            Begin(lens);Margins(b,region,true);Flora(b,true);b.End();
            lens.Parameters["Outside"].SetValue(1f);
        }
        Begin(masked?lens:null);
        Margins(b,region,false);
        Flora(b,false);b.End();
        Begin();
        var offset=Main.screenPosition;
        foreach(var p in Main.ActivePlayers)if(Shining(p)){
            var v=Flame(p)-offset;
            if(p.HeldItem.pick>0)Ink.Line(b,p.MountedCenter-offset+new Vector2(0,-13*p.gravDir),v-new Vector2(0,11*p.gravDir),2,new Color(163,106,64));
            Ink.Haze(b,v,Gold,.88f,56);Icon(b,"Lamp",v,.71f,.055f*Sin(Clock*3));
        }
        foreach(var post in Posts)if(post!=default&&InFrame(post-offset))Beacon(b,post-offset);
        for(int j=1;j<=Bands;j++){
            if(Sites[j]==default)continue;
            var pos=Centre(j)-offset;
            if(!InFrame(pos))continue;
            Ink.Haze(b,pos,Gold,.58f,72);
            Icon(b,Lit(j)?"Lamp":"Glass",pos-new Vector2(0,9+3*Sin(Clock*3)),.9f);
        }
        b.End();
    }
    static void Margins(SpriteBatch b,int m,bool live){
        var cam=Main.screenPosition;
        if(Main.LocalPlayer.Center.Y>(Main.worldSurface+12)*16)return;
        int art=m switch{Jungle or Forest or Hallow or Wood=>0,Dunes or Ocean=>1,Ice=>2,_=>-1};
        if(art<0)return;
        if(m==Forest&&Main.LocalPlayer.ZoneSnow)art=2;
        var pale=art==0?new Color(255,192,118):art==1?new Color(255,178,110):new Color(193,223,240);
        float day=Main.dayTime?1f:.53f;
        var paper=Ink.Art("FX/Pixel");
        if(!live)b.Draw(paper,new Rectangle(0,0,(int)W,(int)H),pale*(day*(art==1?.29f:.21f)));
        var hills=Ink.Art("Othersea/Foothills");
        for(int depth=0;depth<2;depth++){
            int row=4*art+(live?2:0)+depth;
            int y=(int)(H*.5f-148+82*depth-27f*Sin((cam.Y+H*.5f)*.003f));
            int x=(int)(-cam.X*(depth==0?.39f:.57f))%1280;
            Color dusk=Color.Lerp(new Color(80,106,159),Color.White,day);
            Color tone=dusk*(depth==0?.67f:.84f);
            for(;x<W;x+=1280){
                int left=1280*(row%2),top=384*(row/2);
                b.Draw(hills,new Rectangle(x,y,1280,384),new Rectangle(left,top,1280,384),tone);
                if(y+384<H)b.Draw(hills,new Rectangle(x,y+384,1280,(int)H-y-384),new Rectangle(left,top+382,1280,2),tone);
            }
        }
        for(int i=0;i<44;i++){
            float t=Clock,wind=art==1?43:13;
            float x=Wrap(i*211.27f-cam.X*.86f+t*wind,W+20)-10;
            float h=Wrap(i*371.43f-cam.Y*.7f+t*(art==2?26:5)+9*Cos(t*1.6f+i),H+8)-4;
            b.Draw(paper,new Rectangle((int)x,(int)h,art==1?6:2,2),(live?art==2?Color.White:Gold:pale)*(.44f*day));
        }
    }
    static void Flora(SpriteBatch b,bool live){
        var cam=Main.screenPosition;
        int min=(int)Max(2,cam.X/16-12),max=(int)Min(Main.maxTilesX-2,(cam.X+W)/16+12);
        int top=(int)Max(3,cam.Y/16-2),bottom=(int)Min(Main.maxTilesY-3,(cam.Y+H)/16+18);
        int terrain=ModContent.TileType<MirrorStone>();
        int Read(int x,int y){
            Tile t=Main.tile[x,y];
            if(!t.HasTile||t.TileType!=terrain)return 0;
            return (live?t.TileFrameX:t.TileFrameY)&15;
        }
        for(int x=min;x<=max;x++)for(int y=top;y<=bottom;y++){
            int m=Read(x,y);
            if(m==0||Read(x,y-1)!=0)continue;
            Vector2 pos=new Vector2(16*x+8,16*y+3)-cam;
            int f=(int)((uint)(x*1973377+y*877349)%12);
            if(live&&m is Forest or Jungle or Hallow or Shroom or Ocean){
                b.Draw(Ink.Art("Othersea/Bloom"),pos,new Rectangle(28*f,m==Jungle?32:0,28,32),Color.White,.06f*Sin(Clock*2+x),
                    new Vector2(14,29),.6f+.025f*f,SpriteEffects.None,0);
            }
            if(x%13!=(x/13*37%5)+2||y<15||y>Main.worldSurface+14)continue;
            int art=m switch {Ice=>2,Ocean or Dunes=>1,Jungle or Forest or Hallow or Wood=>0,_=>-1};
            if(m==Forest&&Main.LocalPlayer.ZoneSnow)art=2;
            if(art<0)continue;
            int kind=(x/13)%6;
            bool clear=true;
            for(int h=2;h<12;h++)if(Read(x,y-h)!=0){clear=false;break;}
            if(!clear)continue;
            var tone=Main.dayTime?Color.White:new Color(142,161,200);
            b.Draw(Ink.Art("Othersea/Wayside"),pos,new Rectangle(192*kind,(art*2+(live?1:0))*240,192,240),
                tone,0,new Vector2(96,230),.89f+.022f*(x%9),x%3==0?SpriteEffects.None:SpriteEffects.FlipHorizontally,0);
        }
    }
}
