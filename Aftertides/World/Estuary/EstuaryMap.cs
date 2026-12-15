using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static System.MathF;

namespace Aftertides;

// Graph nodes are *walkable centres*, not an abstract distance meter. The
// animal retraces the exact four-connected path found in the native map.
internal static class EstuaryMap
{
    const int Radius = 17, Side = 2 * Radius + 1, Centre = Side * Radius + Radius;
    internal const int MaxNodes = 26;
    internal static int Material(int band) => band switch {
        0 => ModContent.ItemType<Windstitch>(),
        1 => ModContent.ItemType<BreathVesicle>(),
        _ => ModContent.ItemType<ColdfireWax>()
    };
    internal static int Hunter(int band) => band switch {
        0 => ModContent.NPCType<HookMantis>(), 1 => ModContent.NPCType<HushDart>(),
        _ => ModContent.NPCType<RibCantor>()
    };
    internal static int Resident(int band) => band switch {
        0 => ModContent.NPCType<SpindleGlider>(), 1 => ModContent.NPCType<Airlung>(),
        _ => ModContent.NPCType<LamplitPolyp>()
    };
    internal static bool Still(Player p) => Abs(p.velocity.X)<.85f && Abs(p.velocity.Y)<1.05f &&
        p.itemAnimation<=0 && !p.controlLeft && !p.controlRight && !p.controlJump;
    internal static bool Awake(Player p) => p != null && p.active && !p.dead && !p.ghost;
    internal static bool AliveHere(Player p, int band) => Awake(p) && DeepReef.ZoneAt(p.Center)==band;
    internal static bool Wet(Vector2 where)
    {
        var point = where.ToTileCoordinates();
        if (!WorldGen.InWorld(point.X,point.Y,10)) return false;
        var tile = Main.tile[point.X,point.Y];
        return tile.LiquidType == LiquidID.Water && tile.LiquidAmount >= 96;
    }
    internal static bool HeadWet(Player p) => Wet(p.Center-new Vector2(0,(p.height*.5f-6)*p.gravDir));
    internal static bool See(Vector2 a, Vector2 b) =>
        Collision.CanHitLine(a-new Vector2(2),4,4,b-new Vector2(2),4,4);
    internal static bool Clear(Vector2 spot,int w,int h,bool water=false)
    {
        Point t=spot.ToTileCoordinates();
        if (!WorldGen.InWorld(t.X,t.Y,12) || water && !Wet(spot)) return false;
        var corner = spot-new Vector2(w*.5f,h*.5f);
        return !Collision.SolidCollision(corner,w,h) && !Collision.LavaCollision(corner,w,h);
    }
    internal static bool Pass(Vector2 start,Vector2 end,int w,int h,bool water=false)
    {
        int steps=Math.Max(1,(int)Ceiling(Vector2.Distance(start,end)/7));
        if(steps>128) return false;
        for (int i=1;i<=steps;i++)
            if(!Clear(Vector2.Lerp(start,end,i/(float)steps),w,h,water))return false;
        return true;
    }
    internal static Vector2 Toward(Vector2 start,Vector2 end,float speed)
    {
        Vector2 d=end-start;
        return d.LengthSquared()<=speed*speed?d:d.SafeNormalize(Vector2.Zero)*speed;
    }
    internal static Vector2 PointOf(Point land,int band) =>
        DeepReef.World(land)+Vector2.UnitY*(band==1?16:-16);

    // Re-evaluate at each stop and on world edits. Surface and support marks
    // use different Y conventions. Test the space occupied by the participant,
    // including the extra head cell in air, not just the luminous site tile.
    static bool Cell(Point cell,int band)
    {
        Vector2 c=DeepReef.World(cell);
        if (!Clear(c,24,42,band==1) || DeepReef.AtTile(cell.X,cell.Y)!=band) return false;
        return band==1 || !Wet(c);
    }
    internal static bool Safe(Vector2 v,int band) => Cell(v.ToTileCoordinates(),band);

    // Never accept arbitrary dry ground as a new natural well. Outside the
    // survey only a full hand-built bed can host a visitor; the site has to
    // be supported by that specific rock or a genuine water/air interface.
    internal static bool Lives(Point p,int band)
    {
        if(DeepReef.Extent.Contains(p))return DeepReef.Survives(p,band);
        if(!WorldGen.InWorld(p.X,p.Y,17)||!DeepReef.Open(p.X,p.Y))return false;
        Tile floor=Main.tile[p.X,p.Y+1];
        if(band==1)
        {
            if(floor.LiquidType!=LiquidID.Water||floor.LiquidAmount<96||
                Main.tile[p.X,p.Y].LiquidAmount>=64||!DeepReef.Open(p.X,p.Y-1))return false;
        }
        else if(!floor.HasUnactuatedTile||floor.TileType!=DeepReef.Stone(band))return false;
        return DeepReef.AtTile(p.X,p.Y)==band;
    }
    internal static bool GardenSite(Point center,int band,out Point site)
    {
        site=default;int best=int.MaxValue;
        for(int j=-6;j<=5;j++)
            for(int i=-8;i<=8;i++)
            {
                var test=new Point(center.X+i,center.Y+j);
                int priority=i*i+(j-1)*(j-1);
                if(priority>=best||DeepReef.Extent.Contains(test)||!Lives(test,band))continue;
                if(!Cell(PointOf(test,band).ToTileCoordinates(),band))continue;
                best=priority;site=test;
            }
        return best!=int.MaxValue;
    }
    // A single edge pixel of a neighbouring block can satisfy an 18px
    // collision probe while the centre is over a shaft. A bank needs a real
    // footing and an extra tile to brake after the catch. A short ledge can
    // still offer a high toss and a lower return on the same footing.
    internal static bool WindBank(Vector2 home,Vector2 point)
    {
        static bool Pad(Vector2 p)=>Collision.SolidCollision(p+new Vector2(-3,22),6,6) &&
            !Collision.LavaCollision(p+new Vector2(-8,14),16,12);
        if(!Pad(point))return false;
        int side=Math.Sign(point.X-home.X);
        return side==0 || Pad(point-Vector2.UnitX*(16*side))&&Pad(point+Vector2.UnitX*(16*side));
    }
    internal static bool Route(Point landmark,int band,out Vector2[] route)
    {
        route=Array.Empty<Vector2>();
        if((uint)band>2 || !Lives(landmark,band))return false;
        Point stop=PointOf(landmark,band).ToTileCoordinates();
        if(!Cell(stop,band))return false;
        if(band==0)
        {
            // An overhead catch, not a trip to a second GPS marker. Pick
            // a landing by downward support AND the actual jump canyon.
            int facing=((landmark.X^landmark.Y)&1)*2-1;
            Vector2 place=DeepReef.World(stop);
            if(!WindBank(place,place)||!Pass(place,place-Vector2.UnitY*50,22,42))return false;
            int bestSide=0;
            for(int sign=1;sign>=-1;sign-=2)
            {
                int side=sign*facing;
                for(int i=1;i<=3;i++)
                {
                    Point p=new(stop.X+i*side,stop.Y);
                    Vector2 foot=DeepReef.World(p);
                    if(!Cell(p,0)||!Pass(foot,foot-Vector2.UnitY*50,22,42))break;
                    if(!WindBank(place,foot))continue;
                    if(i>Math.Abs(bestSide))bestSide=i*side;
                }
            }
            // A nearly vertical well may leave only the original footing.
            // Banking high and catching low still works without a build.
            route=new Vector2[Math.Abs(bestSide)+1];
            for(int k=0;k<route.Length;k++)route[k]=place+Vector2.UnitX*(16*k*Math.Sign(bestSide));
            return true;
        }
        Span<int> previous=stackalloc int[Side*Side],depth=stackalloc int[Side*Side],fifo=stackalloc int[Side*Side];
        previous.Fill(-1); previous[Centre]=Centre;depth[Centre]=0;
        fifo[0]=Centre;
        int best=-1,score=int.MinValue;
        Point Decode(int n)=>new(stop.X+n%Side-Radius,stop.Y+n/Side-Radius);
        ReadOnlySpan<int> deltas=stackalloc int[]{-Side,1,Side,-1};
        int wind=((landmark.X^landmark.Y)&1)*2-1;
        for(int read=0,write=1;read<write;read++)
        {
            int node=fifo[read],distance=depth[node];
            int dx=node%Side-Radius, dy=node/Side-Radius;
            int sx=Math.Abs(dx), sy=Math.Abs(dy);
            if(distance>=6 && sx*sx+sy*sy>=36)
            {
                // Favour deep water with a swim-up column, or an alcove
                // on either side of a whale's ribs.
                int quality=band switch {
                    1 when dy>=3 && Pass(DeepReef.World(Decode(node)),DeepReef.World(Decode(node))-Vector2.UnitY*38,22,42,true) => -Math.Abs(dy-6)*8-Math.Abs(dx-wind*6)*3,
                    2 => -Math.Abs(dy+3)*4-Math.Abs(sx-10)*6+(Math.Sign(dx)==wind?3:0),
                    _ => -10000
                };
                quality-=Math.Max(0,distance-sx-sy)*4;
                if (quality>score && quality>-200){score=quality;best=node;}
            }
            if(distance>=18 || sx>=Radius || sy>=Radius)continue;
            foreach(int step in deltas)
            {
                int next=node+step;
                if(previous[next]!=-1)continue;
                previous[next]=-2;
                Point dest=Decode(next);
                if(!Cell(dest,band))continue;
                previous[next]=node;depth[next]=distance+1;fifo[write++]=next;
            }
        }
        if(best<0)return false;
        route=new Vector2[depth[best]+1];
        for(int i=route.Length-1;i>=0;i--,best=previous[best])route[i]=DeepReef.World(Decode(best));
        return true;
    }
}
