using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
namespace Aftertides;

internal static class StormMath
{
    // Euclidean swept disk vs AABB, including the rounded end caps.
    // A rectangular inflation alone would hit players outside the corners.
    internal static bool Test(Vector2 p, Vector2 half, Vector2 a, Vector2 b, float radius)
    {
        if (p.X+half.X+radius < Min(a.X,b.X) || p.X-half.X-radius > Max(a.X,b.X) ||
            p.Y+half.Y+radius < Min(a.Y,b.Y) || p.Y-half.Y-radius > Max(a.Y,b.Y)) return false;
        Vector2 lo=p-half, hi=p+half, v=b-a;
        float rr=radius*radius, len=v.LengthSquared();
        if (Vector2.DistanceSquared(a,Vector2.Clamp(a,lo,hi))<=rr || Vector2.DistanceSquared(b,Vector2.Clamp(b,lo,hi))<=rr) return true;
        if (len<.0001f) return false;
        if (Slab(lo.X-radius,hi.X+radius,lo.Y,hi.Y,a,v) || Slab(lo.X,hi.X,lo.Y-radius,hi.Y+radius,a,v)) return true;
        bool Corner(Vector2 d) {
            float along=Vector2.Dot(d,v)/len;
            return along>0 && along<1 && (d-v*along).LengthSquared()<=rr;
        }
        return Corner(lo-a)||Corner(hi-a)||Corner(new Vector2(lo.X,hi.Y)-a)||Corner(new Vector2(hi.X,lo.Y)-a);
    }
    static bool Slab(float x0,float x1,float y0,float y1,Vector2 a,Vector2 d)
    {
        float start=0, end=1;
        if (Abs(d.X)<.0001f) { if (a.X<x0 || a.X>x1) return false; }
        else {
            float s=(x0-a.X)/d.X,t=(x1-a.X)/d.X;
            start=Max(0,Min(s,t)); end=Min(1,Max(s,t));
        }
        if (Abs(d.Y)<.0001f) return a.Y>=y0 && a.Y<=y1 && start<=end;
        float l=(y0-a.Y)/d.Y,r=(y1-a.Y)/d.Y;
        return Max(start,Min(l,r))<=Min(end,Max(l,r));
    }

    // Surface from the same direction as an upright player's feet. Never
    // change tiles or liquid to make room for an arena. Include platforms,
    // half blocks and the real slope height at the sample point.
    internal static float FloorAt(float x, float y, float up=48, float down=448)
    {
        int i=(int)Floor(x/16);
        if (i<2 || i>=Main.maxTilesX-2 || !float.IsFinite(y)) return float.NaN;
        int j0=Math.Max(2,(int)Floor((y-up)/16)), j1=Math.Min(Main.maxTilesY-3,(int)Ceiling((y+down)/16));
        for (int j=j0;j<=j1;++j) {
            var tile=Main.tile[i,j];
            if (!tile.HasUnactuatedTile) continue;
            bool top=Main.tileSolidTop[tile.TileType];
            if (top ? tile.TileFrameY!=0 : !Main.tileSolid[tile.TileType]) continue;
            float z=16*j;
            if (!top) {
                float f=x-i*16;
                if (tile.IsHalfBlock) z+=8;
                else if (tile.LeftSlope && tile.TopSlope) z+=16-f;
                else if (tile.RightSlope && tile.TopSlope) z+=f;
            }
            if (z>=y-up && z<=y+down) return z;
        }
        return float.NaN;
    }
    // Sample every two pixels, then bisect to a subpixel stop. A platform
    // intercepts a descending jet from above. The same ray can leave it
    // from below. A slope only blocks the solid half of its own tile.
    internal static float ClipLength(Vector2 from,Vector2 direction,float limit)
    {
        bool Closed(float d)
        {
            var pos=from+direction*d;
            int i=(int)Floor(pos.X/16),j=(int)Floor(pos.Y/16);
            if(!WorldGen.InWorld(i,j,2))return true;
            var tile=Main.tile[i,j];
            if(!tile.HasUnactuatedTile)return false;
            float x=pos.X-16*i,y=pos.Y-16*j;
            if(Main.tileSolidTop[tile.TileType])
                return tile.TileFrameY==0 && direction.Y>0 && from.Y<=16*j && y<=2.1f;
            if(!Main.tileSolid[tile.TileType])return false;
            if(tile.IsHalfBlock)return y>=8;
            if(tile.TopSlope)return y>=(tile.LeftSlope?16-x:x);
            if(tile.BottomSlope)return y<=(tile.LeftSlope?x:16-x);
            return true;
        }
        if(Closed(0))return 0;
        for(float d=2; d<limit+2; d+=2) {
            float hi=Min(limit,d);
            if(!Closed(hi))continue;
            float lo=d-2;
            for(int i=0;i<5;i++) {
                float mid=(hi+lo)*.5f;
                if(Closed(mid)) hi=mid; else lo=mid;
            }
            return lo;
        }
        return limit;
    }
    internal static Vector2 Foot(Vector2 at, float up=36, float down=448)
    {
        float y=FloorAt(at.X,at.Y,up,down);
        return float.IsFinite(y)?new(at.X,y):at+new Vector2(0,21);
    }
    internal static Vector2 At(Vector2 a,Vector2 b,float t) => a+(b-a)*t;

    internal static Vector2 Elbow(Vector2 shoulder, Vector2 wrist, float near, float far, int bend)
    {
        var d=wrist-shoulder;
        float len=Max(.02f,d.Length());
        float t=Math.Clamp((near*near-far*far+len*len)/(2*len),0,len);
        float lift=Sqrt(Max(0,near*near-t*t));
        return shoulder+d*(t/len)+new Vector2(-d.Y,d.X)*(bend*lift/len);
    }
}
