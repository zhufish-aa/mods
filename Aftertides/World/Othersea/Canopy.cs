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
    internal static int RegionAt(Vector2 pos){
        Point q=pos.ToTileCoordinates();
        // The fragile core of an old ruin or a narrow fungal ledge should
        // still have its own panorama when another habitat surrounds it.
        int closest=Reflection.Nearest(pos);
        if(closest>0&&Vector2.DistanceSquared(pos,Centre(closest))<19*19*256)return closest;
        Span<int> seen=stackalloc int[Bands+1];seen.Clear();
        int stone=ModContent.TileType<MirrorStone>();
        for(int x=q.X-25;x<=q.X+25;x+=2){
            for(int y=q.Y-8;y<=q.Y+21;y++){
                if(!WorldGen.InWorld(x,y,1))continue;
                var t=Main.tile[x,y];if(t.HasTile&&t.TileType==stone)seen[t.TileFrameX&15]++;
            }
        }
        int region=0;
        for(int n=1;n<=Bands;n++){
            if(n is Fort or Temple or Shroom or Wood or Reflection.Cloud)seen[n]*=3;
            if(seen[n]>seen[region])region=n;
        }
        if(region>0)return region;
        if(q.Y>Main.maxTilesY-170)return Ember;
        if(q.Y>Main.worldSurface)return Rock;
        if(q.Y<Main.worldSurface*.53)return Reflection.Cloud;
        return q.X<315||q.X>Main.maxTilesX-315?Ocean:Forest;
    }
    // Habitat and depth are independent. A named site may be an underground
    // cabin, and a painted shaft may go all the way from grass to bedrock.
    const int Below=16;
    static bool Sheltered(Point q){
        if(q.Y>=Main.worldSurface+4)return true;
        if(q.Y<Main.worldSurface*.54)return false;
        // A tunnel in a hillside can already be enclosed above sea level.
        // Look past narrow shafts at the surrounding strata. Ignore thin eaves.
        int cover=0;
        for(int x=q.X-18;x<=q.X+18;x+=6){
            int solids=0;
            for(int y=q.Y-3;y>=q.Y-32;y--){
                if(!WorldGen.InWorld(x,y,1))continue;
                var t=Main.tile[x,y];
                if(t.HasUnactuatedTile&&Main.tileSolid[t.TileType]&&!Main.tileSolidTop[t.TileType]&&++solids==10)break;
            }
            if(solids>=10&&++cover>=4)return true;
        }
        return false;
    }
    internal static int SceneAt(int m,Point q){
        if(m is Ember or Fort or Temple or Shroom)return m;
        if(!Sheltered(q))return m==Rock?Forest:m;
        return m switch{
            Ocean=>Below+Dunes,Reflection.Cloud or Rock=>Rock,
            Forest when q.Y>Main.rockLayer=>Rock,
            _=>Below+m
        };
    }
    internal static bool Interior(int m)=>m>=Below||m is Rock or Shroom or Fort or Temple or Ember;
    static int currentScene,lastScene;
    static Vector2 previousEye;
    static ulong changedAt;
    static void Cutaway(SpriteBatch b,Matrix view){
        var eye=Main.LocalPlayer.Center;
        int region=SceneAt(RegionAt(eye),eye.ToTileCoordinates());
        ulong tick=Main.GameUpdateCount;
        bool jump=Vector2.DistanceSquared(previousEye,eye)>1080*1080;
        // When reversing a fade, start at the same blend instead of flashing
        // a full-strength scene on every step across a material seam.
        if(!jump&&region!=currentScene&&region==lastScene&&tick-changedAt<25){
            (currentScene,lastScene)=(lastScene,currentScene);
            changedAt=tick-(25-(tick-changedAt));
        }else if(currentScene!=region||jump){
            lastScene=jump?0:currentScene;currentScene=region;
            changedAt=tick;
        }
        previousEye=eye;
        float fade=lastScene==0?1:MathHelper.SmoothStep(0,1,Math.Min(1,(tick-changedAt)/25f));
        void World(bool lit){
            if(fade<1)Margins(b,lastScene,lit,1);
            Margins(b,region,lit,fade);
            Flora(b,lit,Interior(region));
        }
        bool masked=lights>0&&Prepare(b.GraphicsDevice,view);
        void Begin(Effect shader=null)=>b.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,
            DepthStencilState.None,RasterizerState.CullNone,shader,view);
        if(masked){
            Begin(lens);World(true);b.End();
            lens.Parameters["Outside"].SetValue(1f);
        }
        Begin(masked?lens:null);
        World(false);b.End();
        Begin();
        Moonfall.Moonrise(b,Interior(region));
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
    // Three independently illustrated skylines. Keep the native surface on the
    // living side, and use actual game daylight and weather on the ruined side.
    static int RuinSky(SpriteBatch b,int art,float alpha){
        var atlas=Ink.Art("Othersea/Withered");
        var src=art switch{0=>new Rectangle(2,2,1250,413),1=>new Rectangle(2,419,1250,411),_=>new Rectangle(2,835,1250,416)};
        var cam=Main.screenPosition;
        float scale=Max(W*1.075f/src.Width,H*.604f/src.Height);
        int sw=(int)Ceiling(src.Width*scale),sh=(int)Ceiling(src.Height*scale);
        float shift=.5f+.44f*Sin((cam.X+.5f*W)*.00111f);
        int x=-(int)((sw-W)*shift);
        int y=-(int)(sh*(.018f+.016f*Sin((cam.Y+H*.5f)*.004f)));
        var tone=SkyTint()*alpha;
        b.Draw(atlas,new Rectangle(x,y,sw,sh),src,tone);
        return y+sh;
    }
    // The top of this second, faster plane is transparent. The installed
    // background (including resource packs) remains visible between trees.
    static int LivingHills(SpriteBatch b,int art,float alpha){
        var atlas=Ink.Art("Othersea/Flourish");
        Rectangle src=art switch{0=>new(3,78,1248,340),1=>new(3,465,1248,338),_=>new(3,876,1248,376)};
        float scale=Max(W*1.10f/src.Width,H*.485f/src.Height);
        int sw=(int)Ceiling(src.Width*scale),sh=(int)Ceiling(src.Height*scale);
        float shift=.5f+.46f*Sin((Main.screenPosition.X+.5f*W)*.0022f);
        int x=-(int)((sw-W)*shift);
        int y=(int)(H*(art==1?.544f:.616f)-sh+10*Sin(Main.screenPosition.Y*.0047f));
        var tone=SkyTint()*alpha;
        b.Draw(atlas,new Rectangle(x,y,sw,sh),src,tone);
        return y+sh;
    }
    static Color SkyTint(){
        var light=Main.ColorOfTheSkies;
        if(light.A==0)light=Main.dayTime?Color.White:new Color(80,99,146);
        return new Color(Math.Max(63,(int)light.R),Math.Max(65,(int)light.G),Math.Max(87,(int)light.B));
    }
    // The two halves of each plate share their horizon, camera offsets and
    // crop, so the lamp peels away the ruins without sliding the landscape.
    internal static (string file,int row) Scenery(int m)=>m switch{
            Forest=>("Coasts",0),Ocean=>("Coasts",1),Rock=>("Grotto",0),Ember=>("Depths",1),
            Hallow=>("Twilight",0),Shroom=>("Grotto",1),Rot=>("Thorns",0),Blood=>("Thorns",1),
            Fort=>("Crypts",0),Temple=>("Crypts",1),Reflection.Cloud=>("Heights",0),Wood=>("Heights",1),
            Below+Forest=>("Hollows",0),Below+Wood=>("Hollows",1),
            Below+Jungle=>("Karst",0),Below+Dunes=>("Karst",1),
            Below+Ice=>("Geodes",0),Below+Hallow=>("Geodes",1),
            Below+Rot=>("Blight",0),Below+Blood=>("Blight",1),
            _=>throw new ArgumentOutOfRangeException(nameof(m))
        };
    static void Panorama(SpriteBatch b,int m,bool live,float alpha){
        var (file,row)=Scenery(m);
        var plate=Ink.Art("Othersea/"+file);
        int w=plate.Width/2,h=plate.Height/2;
        var cam=Main.screenPosition;
        bool inside=Interior(m);
        float u=.5f+.46f*Sin((cam.X+.5f*W)*.00092f);
        int span=(int)Ceiling(Max(W*1.055f,H*1.88f)),left=-(int)((span-W)*u);
        int x=(live?w:0)+5,y=row*h+5;
        if(inside){
            // Preserve stone scale on wider screens. Underground has no
            // weather tint and no artificial horizon through the wall.
            int width=(int)Ceiling(Max(W*1.10f,H*1.10f*(w-10)/(h-10)));
            int height=(int)Ceiling(width*(h-10)/(float)(w-10));
            float v=.5f+.45f*Sin((cam.Y+.5f*H)*.0019f);
            var dst=new Rectangle((int)((W-width)*u),(int)((H-height)*v),width,height);
            Color tone=m==Ember?new Color(205,195,195):new Color(224,228,238);
            b.Draw(plate,dst,new Rectangle(x,y,w-10,h-10),tone*alpha);
        }else{
            int top=-(int)(H*(.048f+.023f*Cos(cam.Y*.003f)));
            Color tint=SkyTint()*alpha;
            int split=(h-10)*7/10;
            int baseY=(int)(H*(m==Ocean?.515f:m==Wood?.562f:.648f));
            b.Draw(plate,new Rectangle(left,top,span,baseY-top),new Rectangle(x,y,w-10,split),tint);
            b.Draw(plate,new Rectangle(left,baseY,span,(int)H-baseY),new Rectangle(x,y+split,w-10,h-10-split),tint);
        }
        var pixel=Ink.Art("FX/Pixel");
        for(int i=0;i<32;i++){
            float t=Clock+i*5.14f;
            bool rising=inside;
            float speed=m==Ocean||m==Reflection.Cloud?26:rising?4:11;
            float a=Wrap(i*211.23f-cam.X*.71f+t*speed+14*Sin(.6f*t),W+20)-10;
            float z=Wrap(i*371.43f-cam.Y*.64f+t*(rising?-13:12)+8*Cos(1.17f*t),H+8)-4;
            var color=(m&15) switch{
                Shroom or Rock or Fort or Temple=>live?new Color(117,253,237):new Color(255,213,142),
                Ember or Blood=>new Color(255,155,60),Rot or Hallow=>new Color(255,181,249),
                _=>live?Color.White:Gold};
            if(m==Ocean){
                z=H*(.425f+.55f*(i%23)/23);
                b.Draw(pixel,new Rectangle((int)a,(int)z,3+i%9,2),color*((.45f+.44f*Sin(3*t))*alpha));
            }else{
                b.Draw(pixel,new Rectangle((int)a,(int)z,i%5==0?4:2,2),color*((.46f+.36f*Sin(t))*alpha*(inside?.56f:1f)));
            }
        }
    }
    static void Margins(SpriteBatch b,int m,bool live,float alpha){
        if(!Main.BackgroundEnabled||alpha<=0)return;
        var cam=Main.screenPosition;
        int art=m switch{Jungle=>0,Dunes=>1,Ice=>2,_=>-1};
        if(art<0){Panorama(b,m,live,alpha);return;}
        var pale=art==0?new Color(255,192,118):art==1?new Color(255,178,110):new Color(193,223,240);
        float day=Main.dayTime?1f:.53f;
        var paper=Ink.Art("FX/Pixel");
        int end=live?LivingHills(b,art,alpha):RuinSky(b,art,alpha);
        var hills=Ink.Art("Othersea/Foothills");
        int row=4*art+(live?2:0)+1;
        int width=768,height=230,baseY=end-139;
        int x0=(int)(-cam.X*.57f)%width;
        var tone=SkyTint()*alpha;
        for(int x=x0;x<W;x+=width){
            int left=1280*(row%2),top=384*(row/2);
            b.Draw(hills,new Rectangle(x,baseY,width,height),new Rectangle(left,top,1280,384),tone);
            if(baseY+height<H)b.Draw(hills,new Rectangle(x,baseY+height,width,(int)H-baseY-height),new Rectangle(left,top+382,2,2),tone);
        }
        for(int i=0;i<44;i++){
            float t=Clock,wind=art==1?43:13;
            float x=Wrap(i*211.27f-cam.X*.86f+t*wind,W+20)-10;
            float h=Wrap(i*371.43f-cam.Y*.7f+t*(art==2?26:5)+9*Cos(t*1.6f+i),H+8)-4;
            b.Draw(paper,new Rectangle((int)x,(int)h,art==1?6:2,2),(live?art==2?Color.White:Gold:pale)*(.44f*day*alpha));
        }
    }
    static void Flora(SpriteBatch b,bool live,bool cave){
        var cam=Main.screenPosition;
        int min=(int)Max(2,cam.X/16-12),max=(int)Min(Main.maxTilesX-2,(cam.X+W)/16+12);
        int top=(int)Max(4,cam.Y/16-5),bottom=(int)Min(Main.maxTilesY-5,(cam.Y+H)/16+18);
        int terrain=ModContent.TileType<MirrorStone>();
        int Read(int x,int y){
            Tile t=Main.tile[x,y];
            if(!t.HasTile||t.TileType!=terrain)return 0;
            return (live?t.TileFrameX:t.TileFrameY)&15;
        }
        for(int x=min;x<=max;x++)for(int y=top;y<=bottom;y++){
            int m=Read(x,y);
            if(m==0)continue;
            uint key=(uint)(x*1313178581+y*1003829659);
            if(cave&&m is not (Fort or Temple or Ember or Shroom)){
                bool organic=m is Forest or Jungle or Wood or Rot or Blood;
                bool ceiling=Read(x,y+1)==0;
                int step=ceiling?1:-1;
                if(key%100>=(ceiling?m==Jungle?32:17:9)||Read(x,y+step)!=0||
                    Read(x,y+2*step)!=0||Read(x,y+3*step)!=0)continue;
                var root=new Vector2(16*x+8,16*y+(ceiling?14:2))-cam;
                var cut=new Rectangle(48*(int)(key/521%6),((m-1)*2+(live?1:0))*64,48,64);
                float sway=organic&&live?.024f*Sin(Clock*1.56f+.81f*x):0;
                float size=(ceiling?.56f:.26f)+(key>>27)*.008f;
                b.Draw(Ink.Art("Othersea/Dripstone"),root,cut,new Color(206,209,219),
                    sway+(ceiling?0:PI),new Vector2(24,0),size,SpriteEffects.None,0);
                continue;
            }
            if(Read(x,y-1)!=0)continue;
            Vector2 pos=new Vector2(16*x+8,16*y+3)-cam;
            int f=(int)((uint)(x*1973377+y*877349)%12);
            if(!cave&&live&&m is Forest or Jungle or Ocean){
                b.Draw(Ink.Art("Othersea/Bloom"),pos,new Rectangle(28*f,m==Jungle?32:0,28,32),Color.White,.06f*Sin(Clock*2+x),
                    new Vector2(14,29),.6f+.025f*f,SpriteEffects.None,0);
            }
            if(m is not (Jungle or Ice or Dunes)){
                int chance=m is Wood or Fort or Temple?8:m is Forest or Ocean or Shroom or Hallow or Reflection.Cloud?5:4;
                if((key>>23)<512/chance&&Read(x,y-2)==0&&Read(x,y-3)==0){
                    int variety=(int)((uint)(x*728713+y*283979)%6);
                    var sprig=Ink.Art("Othersea/Understory");
                    b.Draw(sprig,pos,new Rectangle(variety*64,((m-1)*2+(live?1:0))*80,64,80),
                        Color.White,.021f*Sin(Clock*1.25f+x),new Vector2(32,76),.73f+.021f*f,
                        x%2==0?SpriteEffects.None:SpriteEffects.FlipHorizontally,0);
                }
                if(m!=Ocean)continue;
            }
            if(x%13!=(x/13*37%5)+2||y<15||y>Main.worldSurface+14)continue;
            int art=m switch {Ice=>2,Ocean or Dunes=>1,Jungle=>0,_=>-1};
            if(art<0)continue;
            int kind=m==Ocean?3*((x/13)%2):(x/13)%6;
            // Keep the seed landing and its interaction prompt readable.
            bool landing=false;
            foreach(var site in Sites)if(Abs(site.X-x)<=3&&Abs(site.Y-y)<10){landing=true;break;}
            if(landing)continue;
            bool clear=true;
            for(int h=2;h<12;h++)if(Read(x,y-h)!=0){clear=false;break;}
            if(!clear)continue;
            var tone=Main.dayTime?Color.White:new Color(142,161,200);
            b.Draw(Ink.Art("Othersea/Wayside"),pos,new Rectangle(192*kind,(art*2+(live?1:0))*240,192,240),
                tone,0,new Vector2(96,230),.89f+.022f*(x%9),x%3==0?SpriteEffects.None:SpriteEffects.FlipHorizontally,0);
        }
    }
}
