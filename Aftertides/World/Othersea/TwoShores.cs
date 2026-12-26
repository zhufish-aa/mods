using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static Aftertides.Othersea;

namespace Aftertides;

// Both collision grids are baked into the subworld. A square may belong to
// neither (air), both (ordinary stone), the wreck, or the living town. Never
// erase or replace a player tile when the lantern moves. Only these authored
// tiles use the engine's actuator bit, so hooks, shots and NPCs see it too.
internal static class TwoShores
{
    static HashSet<int> last=new(), now=new();
    static int wreck,loam,walk,mirror;
    static bool reset=true;
    static int Key(int x,int y)=>(x<<16)|y;
    internal static bool Living(int x,int y)=>last.Contains(Key(x,y));
    internal static void Forget(){
        last.Clear();now.Clear();reset=true;
    }
    static void Types(){
        mirror=ModContent.TileType<MirrorStone>();wreck=ModContent.TileType<FallenMasonry>();loam=ModContent.TileType<LivingLoam>();
        walk=ModContent.TileType<LostStair>();
    }
    static void Place(int x,int y,int type,bool replace=false){
        if(!WorldGen.InWorld(x,y,43))return;
        Tile t=Main.tile[x,y];if(!replace&&t.HasTile)return;
        t.ResetToType((ushort)type);
        t.IsActuated=type!=wreck;
        t.TileFrameX=t.TileFrameY=0;
    }
    // Grow a different coast on top of the shelter caves. The broken world
    // has a rocky roof and stone plugs; old light opens walkable galleries.
    internal static void Island(int x,int y,int radius,int depth,int flat,ushort basalt){
        Types();
        int sign=(x&1)==0?-1:1;
        for(int u=-flat;u<=flat;u++){
            if(u*sign<0){
                int rise=1+Math.Abs(u)*4/flat;
                for(int j=1;j<=rise;j++)Place(x+u,y-j,loam);
            }
            if(depth>=20&&Math.Abs(u)<=3)
                for(int j=2;j<depth-2;j++){
                    var tile=Main.tile[x+u,y+j];
                    if(tile.HasTile&&tile.TileType==basalt)Place(x+u,y+j,wreck,true);
                }
        }
        for(int k=0;k<3;k++)for(int u=0;u<6;u++)
            Place(x+sign*(radius-2+k*5+u),y-2-k*3,walk);
    }
    internal static void Write(){
        Types();
        for(int index=0;index<Ports.Length;index++){
            var a=Ports[index];
            void Put(int u,int v,int type,bool replace=false)=>Place(a.X+u*a.Side,a.Y+v,type,replace);
            // Quay: the gap and the town gate occupy the SAME coordinates as
            // the fallen pier. Only the core of each landing exists in both.
            for(int u=13;u<=23;u++)Put(u,0,walk,true);
            for(int u=6;u<=10;u++){
                int h=u==7?8:u==8?6:u==9?3:2;
                for(int y=1;y<=h;y++)Put(u,-y,wreck);
            }
            // A ragged chimney on the west face. Inside the light its stones
            // give way to the first terraces of an orchard and a stair to the
            // high landing. Steps have an honest one-way top, not a Y snap.
            int upper=-a.Offset(1).Y;
            int reach=Math.Abs(a.Offset(1).X);
            for(int u=4;u<reach-5;u++){
                int h=(u-3)*upper/(reach-7);
                h=Math.Min(upper,h);
                if(u<=12){
                    for(int j=1;j<=h;j++)Put(-u,-j,loam);
                }else{
                    Put(-u,-h,walk);
                    if(u==15||u==16)for(int j=0;j<upper/2;j++)Put(-u,j,wreck);
                }
            }
            // Restore a terraced hanging garden beneath a broken headland.
            for(int u=-18;u<=20;u++){
                int r=Math.Abs(u);
                int bottom=14-r/2+(int)(2*Math.Sin(u*.54+index));
                for(int j=1+Math.Max(0,r-10)/2;j<=bottom;j++)Put(u,j,loam);
            }
            // A separate route spirals towards the undercroft.
            for(int n=0;n<7;n++){
                int u=22+(int)(Math.Sin(n*.89+index)*9);
                for(int d=-5;d<=5;d++)Put(u+d,16+n*5,walk);
            }
            // A collapsed arch plugs the vault in the ruined state. At least
            // five blocks of headroom return when a lamp reaches the breach.
            for(int u=-6;u<=-3;u++)for(int y=54;y<62;y++)Put(u,y,wreck,true);
            int shaft=24+4*a.Leading;
            for(int u=shaft-3;u<=shaft+3;u++)for(int y=50;y<=51;y++)Put(u,y,wreck,true);
        }
        for(int k=0;k<Islets.Length;k++){
            var q=Islets[k];
            for(int u=-17;u<=17;u++){
                int h=5-Math.Abs(u-(k%2==0?11:-11))/2;
                for(int j=1;j<=h;j++)Place(q.X+u,q.Y-j,loam);
            }
            for(int u=0;u<4;u++)for(int j=0;j<3+u;j++)
                Place(q.X+(k%2==0?-1:1)*(u+6),q.Y-j-1,wreck);
        }
    }
    static bool Occupied(int x,int y){
        var r=new Rectangle(x*16,y*16,16,16);
        foreach(var p in Main.ActivePlayers)if(!p.dead&&p.Hitbox.Intersects(r))return true;
        return false;
    }
    static void Apply(int x,int y,bool lit){
        var t=Main.tile[x,y];
        if(!t.HasTile)return;
        int type=t.TileType;
        if(type!=loam&&type!=wreck&&type!=walk&&type!=mirror)return;
        bool hide=type==mirror?((lit?t.TileFrameX:t.TileFrameY)&15)==0:type==wreck?lit:!lit;
        // Don't entomb a player if another player collects a post or leaves.
        if(!hide&&type!=walk&&t.IsActuated&&Occupied(x,y)){
            if(!lit)now.Add(Key(x,y));
            return;
        }
        if(t.IsActuated!=hide)t.IsActuated=hide;
    }
    static void Circle(Vector2 c,int radius){
        int x0=Math.Max(3,(int)(c.X-radius)/16),x1=Math.Min(Main.maxTilesX-4,(int)(c.X+radius)/16);
        int y0=Math.Max(3,(int)(c.Y-radius)/16),y1=Math.Min(Main.maxTilesY-4,(int)(c.Y+radius)/16);
        for(int x=x0;x<=x1;x++)for(int y=y0;y<=y1;y++){
            if(Vector2.DistanceSquared(c,new Vector2(x*16+8,y*16+8))>=radius*radius)continue;
            if(now.Add(Key(x,y)))Apply(x,y,true);
        }
    }
    internal static void Refresh(){
        if(!Active)return;
        if(reset){
            Types();reset=false;
            // A save may have happened with the lantern on. Normalize only
            // our own authored cells once on entry, then visit the light pools.
            for(int x=42;x<Main.maxTilesX-42;x++)for(int y=42;y<Main.maxTilesY-42;y++)
                if(Main.tile[x,y].HasTile)Apply(x,y,false);
        }
        now.Clear();
        foreach(var p in Main.ActivePlayers)if(Shining(p))Circle(Flame(p),Range(p));
        if(Reflection.Here)for(int k=1;k<=Reflection.Bands;k++)
            if(Reflection.Lit(k)&&Reflection.Sites[k]!=default)Circle(Reflection.Centre(k),281);
        foreach(var post in Posts)if(post!=default)Circle(post,174);
        for(int i=0;i<Ports.Length;i++)if(IsLit(i))Circle(Ports[i].At,155);
        foreach(int key in last)if(!now.Contains(key))Apply(key>>16,key&65535,false);
        (last,now)=(now,last);
    }
}

public sealed partial class Othersea
{
    public override void PreUpdatePlayers()=>TwoShores.Refresh();
}

public abstract class ShoreLayer : ModTile
{
    public override string Texture=>"Aftertides/Assets/Othersea/Cliff";
    public override void SetStaticDefaults(){
        Main.tileSolid[Type]=true;Main.tileNoAttach[Type]=true;
        Main.tileBlockLight[Type]=this is not LostStair;
        if(this is LostStair){
            Main.tileSolidTop[Type]=true;Main.tileFrameImportant[Type]=true;
            TileID.Sets.Platforms[Type]=true;
        }
        Main.tileLighted[Type]=true;
        AddMapEntry(this is FallenMasonry?new Color(39,51,89):new Color(136,172,108),CreateMapEntryName());
    }
    public override bool PreDraw(int i,int j,SpriteBatch b)=>Main.tile[i,j].HasUnactuatedTile;
    public override bool TileFrame(int i,int j,ref bool resetFrame,ref bool noBreak){
        var t=Main.tile[i,j];t.TileFrameX=t.TileFrameY=0;return false;
    }
    public override void SetDrawPositions(int i,int j,ref int width,ref int offsetY,ref int height,ref short x,ref short y){
        if(!WorldGen.InWorld(i,j,2))return;
        var f=Thalassite.Face(i,j);
        x=(short)f.X;y=(short)f.Y;
        if(this is LostStair)y=(short)(1152+384*(j<480?2:j>920?1:0)+368);
    }
    public override void DrawEffects(int i,int j,SpriteBatch spriteBatch,ref Terraria.DataStructures.TileDrawInfo drawData){
        drawData.tileLight=Color.Lerp(drawData.tileLight,Color.White,this is FallenMasonry?.65f:.92f);
    }
    public override bool CanKillTile(int i,int j,ref bool blockDamaged)=>false;
    public override bool CanExplode(int i,int j)=>false;
    public override bool CanReplace(int i,int j,int type)=>false;
    public override bool CanDrop(int i,int j)=>false;
    public override bool Slope(int i,int j)=>false;
}
public sealed class FallenMasonry : ShoreLayer { }
public sealed class LivingLoam : ShoreLayer { }
public sealed class LostStair : ShoreLayer { }
