using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using static System.MathF;

namespace Aftertides;

// Measured on demand. A player doesn't pay for a 2-D scan every update merely
// because there is a book in their pack. Most pages don't need a tile scan at all.
internal static partial class ShoreGround
{
    enum Thing { Water, Candle, Bench, Kiln, Snow, Trunk, Soil, Hearth, Green }

    internal static bool InRange(Vector2 p) => float.IsFinite(p.X+p.Y) &&
        WorldGen.InWorld((int)(p.X/16),(int)(p.Y/16),6);
    // Tile centres identify the agreed site. Only the artwork rides the
    // actual liquid top, including a nearly drained surface tile.
    internal static Vector2 Swash(Vector2 centre)
    {
        if(!InRange(centre))return centre;
        int x=(int)(centre.X/16),y=(int)(centre.Y/16);
        Tile tile=Main.tile[x,y];
        if(tile.LiquidType!=LiquidID.Water||tile.LiquidAmount<65)return centre;
        return new Vector2(centre.X,(y+1)*16-(tile.LiquidAmount+15)/16);
    }
    static bool Fresh(int x,int y) {
        Tile t=Main.tile[x,y];
        return t.LiquidType==LiquidID.Water && t.LiquidAmount>=65;
    }
    internal static bool Herbs(int t) => t is TileID.ImmatureHerbs or TileID.MatureHerbs or TileID.BloomingHerbs or TileID.DyePlants;
    static bool Trunk(int t) => t is TileID.Trees or TileID.PalmTree or TileID.Saplings or TileID.VanityTreeSakura or TileID.VanityTreeYellowWillow;
    static bool Soil(int t) => t is TileID.Grass or TileID.JungleGrass or TileID.Mud or TileID.Dirt or TileID.Sand or
        TileID.HallowedGrass or TileID.CrimsonGrass or TileID.CorruptGrass;
    static bool Has(Thing what,int x,int y) {
        if(!WorldGen.InWorld(x,y,3))return false;
        if(what==Thing.Water)return Fresh(x,y) && !Fresh(x,y-1) && !WorldGen.SolidTile(x,y-1);
        Tile t=Main.tile[x,y];
        if(!t.HasUnactuatedTile || t.IsTileInvisible)return false;
        int type=t.TileType;
        return what switch {
            Thing.Candle => type==TileID.Torches && t.TileFrameX<66,
            Thing.Bench => type==TileID.WorkBenches,
            Thing.Kiln => type is TileID.Furnaces or TileID.Hellforge or TileID.AdamantiteForge ||
                type==Terraria.ModLoader.ModContent.TileType<MirrorForgeTile>(),
            Thing.Snow => type is TileID.SnowBlock or TileID.IceBlock or TileID.CorruptIce or TileID.FleshIce or TileID.HallowedIce or TileID.BreakableIce,
            Thing.Trunk => Trunk(type),
            Thing.Soil => Soil(type) && !WorldGen.SolidTile(x,y-1),
            Thing.Hearth => type==TileID.Campfire && t.TileFrameY<36,
            Thing.Green => Trunk(type) || Herbs(type) || type is TileID.Plants or TileID.Plants2 or TileID.JunglePlants or TileID.JunglePlants2 or TileID.Sunflower,
            _=>false
        };
    }
    static Vector2 Find(Thing kind, Vector2 p,Vector2 exclude=default,Vector2 second=default) {
        int x=(int)(p.X/16),y=(int)(p.Y/16);
        Vector2 found=default;float d=76*76;
        for(int a=x-5;a<=x+5;a++)
        for(int b=y-5;b<=y+5;b++){
            var at=new Vector2(16*a+8,16*b+8);
            float q=Vector2.DistanceSquared(at,p);
            if(q>=d || at==exclude || at==second || !Has(kind,a,b))continue;
            // For solid ground and opaque furniture, aim just in front of the surface.
            Vector2 near=Vector2.Lerp(at,p,Min(1,14f/Max(1,Sqrt(q))));
            if(q>26*26&&!Collision.CanHitLine(p,1,1,near,1,1))continue;
            found=at;d=q;
        }
        return found;
    }
    static Vector2 Person(Player p,int prior,out int id)
    {
        id=0;
        Vector2 near=default;float best=98*98;
        foreach(var n in Main.ActiveNPCs){
            if(!n.townNPC || !n.friendly || n.life<=0 || n.whoAmI+1==prior)continue;
            float d=Vector2.DistanceSquared(p.Center,n.Center);
            if(d>=best || !Collision.CanHitLine(p.position,p.width,p.height,n.position,n.width,n.height))continue;
            id=n.whoAmI+1;near=n.Center;best=d;
        }
        foreach(var q in Main.ActivePlayers){
            int candidate=1+Main.maxNPCs+q.whoAmI;
            if(q.dead||q.ghost||q.hostile||q.whoAmI==p.whoAmI||candidate==prior)continue;
            float d=Vector2.DistanceSquared(p.Center,q.Center);
            if(d>=best || !Collision.CanHitLine(p.position,p.width,p.height,q.position,q.width,q.height))continue;
            id=candidate;near=q.Center;best=d;
        }
        return near;
    }

    // The light preview uses exactly the same samples as the print itself.
    internal static Vector2 Ray(Vector2 p,int dir,out bool blocked)
    {
        var origin=p-new Vector2(0,12);
        for(int j=1;j<=24;j++){
            var q=origin+new Vector2(dir*j*6,-j*8);
            int x=(int)(q.X/16),y=(int)(q.Y/16);
            if(!WorldGen.InWorld(x,y,3))break;
            if(!WorldGen.SolidTile(x,y)||Main.tile[x,y].IsTileInvisible)continue;
            blocked=true;return q;
        }
        blocked=false;return origin+new Vector2(dir*144,-192);
    }
    // Pick a reachable pocket of air, never reveal ore, a chest or an
    // unexplored room. No persistent objects or random world edits are made.
    static Vector2 Star(Vector2 p,int seed)
    {
        // Both sides of a level baseline are genuinely possible. Offset by
        // half an aperture so level stations never force a trivial tangent.
        // Thirteen visits every cell of the 2 x 16 wheel before repeating.
        for(int k=0;k<32;k++){
            int n=(seed+k*13)&31;
            float angle=((n&15)+.5f)*(Tau/16);
            float r=n<16?235:155;
            var q=p+new Vector2(Cos(angle),-Sin(angle))*r;
            if(!InRange(q)||Collision.SolidCollision(q-new Vector2(11,23),22,46)||
               Collision.LavaCollision(q-new Vector2(11,23),22,46))continue;
            if(Collision.CanHitLine(p,1,1,q,1,1))return q;
        }
        return default;
    }
    static bool Column(Vector2 p,Vector2 surface)
    {
        if(!ShoreWalk.Found(surface) || !ShoreWalk.Close(p,surface,440))return false;
        int n=(int)Ceiling(Vector2.Distance(p,surface)/8f);
        for(int j=0;j<n;j++){
            var q=Vector2.Lerp(p,surface,j/(float)n);
            int x=(int)(q.X/16),y=(int)(q.Y/16);
            if(!WorldGen.InWorld(x,y,3) || !Fresh(x,y) || WorldGen.SolidTile(x,y))return false;
        }
        return true;
    }
    internal static bool Backing(Vector2 p) {
        if(!InRange(p))return false;
        var tile=Main.tile[(int)(p.X/16),(int)(p.Y/16)];
        return tile.WallType!=0&&!tile.IsWallInvisible;
    }
    static bool Passage(Vector2 lamp,Vector2 flower)=>InRange(lamp)&&InRange(flower)&&
        Collision.CanHitLine(lamp,1,1,flower,1,1);
    internal static bool Room(Vector2 lamp,Vector2 flower)=>Backing(flower)&&
        Has(Thing.Candle,(int)(lamp.X/16),(int)(lamp.Y/16))&&Passage(lamp,flower);
    internal static ShoreView Motion(Player p,ShoreWalk w=null)
    {
        var v=new ShoreView { P=p.Center,V=p.velocity,Face=p.direction,Wet=p.wet,Cart=p.mount.Active&&p.mount.Cart,
            Half=new Vector2(p.width*.5f,p.height*.5f) };
        // Mid-exposure only, on the server. The full room is rechecked
        // unconditionally on signature, even between those short samples.
        if(w?.Page==15&&w.Step==3&&w.Age%6==0)v.Missing=!Room(w.C,w.B);
        v.Ground=Abs(v.V.Y)<.2f && !p.pulley &&
            Collision.TileCollision(p.position,new Vector2(0,3),p.width,p.height).Y<2;
        return v;
    }
    internal static ShoreView Read(Player p, ShoreWalk w,bool preview=false)
    {
        var v=Motion(p);
        Vector2 at=p.Center;
        int x=(int)(at.X/16),y=(int)(at.Y/16),step=w.Step;
        if(!InRange(at))return v;
        bool Lost(Thing t,Vector2 pos) => !preview && ShoreWalk.Found(pos) &&
            !Has(t,(int)(pos.X/16),(int)(pos.Y/16));
        switch(w.Page) {
            case 0:
                v.Water=Find(Thing.Water,at);v.Missing=Lost(Thing.Water,w.A);
                break;
            case 1:
                v.Near=Find(Thing.Candle,at,w.A,w.B);
                v.Missing=Lost(Thing.Candle,w.A) || Lost(Thing.Candle,w.B);
                break;
            case 3:
                v.Near=Find(step==0?Thing.Bench:Thing.Kiln,at);
                v.Missing=Lost(Thing.Kiln,w.B);break;
            case 4:
                v.Near=Find(Thing.Kiln,at);v.Water=Find(Thing.Water,at);break;
            case 5:
                v.Near=Find(Thing.Snow,at);v.Missing=Lost(Thing.Snow,w.C);break;
            case 7:
                v.Near=Find(step<2?Thing.Trunk:Thing.Soil,at,w.A,w.B);
                v.Missing=Lost(Thing.Trunk,w.A)||Lost(Thing.Trunk,w.B);break;
            case 8:
                Ray(at,-1,out bool left);Ray(at,1,out bool right);
                v.Glare=(left?1:0)|(right?2:0);
                break;
            case 10:
                if(step==0)v.Water=Find(Thing.Water,at);
                if(step is >=1 and <=3){
                    v.Submerged=Column(at,w.A);
                    if(step>=2)v.Submerged&=Column(at,w.B);
                }
                // A nearby dry tunnel, a drained pocket or a freshly built
                // dam cannot serve as one of the four strokes.
                v.Missing=Lost(Thing.Water,w.A)||!preview&&(
                    step>=2&&!Column(w.B,w.A)||
                    step>=3&&(!Column(w.C,w.A)||!Column(w.C,w.B))||
                    step>=4&&(!Column(w.LastWing,w.A)||!Column(w.LastWing,w.B)));
                break;
            case 11:
                v.Near=step is 0 or 3?Find(Thing.Hearth,at):Person(p,w.Count,out v.Person);
                v.Missing=Lost(Thing.Hearth,w.A);
                break;
            case 15:
                if(step==0)v.Near=Find(Thing.Green,at);
                else if(step==1)v.Extra=Find(Thing.Candle,at);
                else{
                    v.Near=new Vector2(x*16+8,y*16+8);
                    v.Backed=Backing(v.Near);
                    v.Glare=w.LampSpan(v.Near)&&Passage(w.C,v.Near)?0:1;
                    v.Missing=!preview&&(step==2?Lost(Thing.Candle,w.C):!Room(w.C,w.B));
                }
                break;
            case 16:
                if(step==0&&!preview)v.Extra=Star(at,w.Seed);
                break;
            case 17:
                v.Near=Find(Thing.Candle,at);v.Missing=Lost(Thing.Candle,w.A);break;
            case 19:
                if(step is 0 or 3)v.Near=Find(Thing.Bench,at);
                if(step is 1 or 2){
                    if(ShoreWalk.Found(Find(Thing.Water,at)))v.Marks|=1;
                    if(ShoreWalk.Found(Find(Thing.Trunk,at)))v.Marks|=2;
                    if(at.Y<=w.A.Y-24*16)v.Marks|=4;
                    if(at.Y>=w.A.Y+24*16)v.Marks|=8;
                    // Real landings are alternate sources, never prerequisites.
                    for(int i=0;i<Atlas.Count;i++)if(Landfall.At(i,at)){
                        int r=Landfall.Region(i);
                        v.Marks|=r switch {0=>8,1=>4,2=>1,_=>2};
                    }
                }
                v.Missing=Lost(Thing.Bench,w.A);break;
        }
        return v;
    }
}
