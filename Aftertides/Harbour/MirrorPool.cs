using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace Aftertides;

public sealed partial class HarbourWorld
{
    // The first crossing is the only time we survey this water. A return
    // trip must not refill a drained fishing pool or displace a building.
    static void MirrorPool()
    {
        int w = Main.maxTilesX, h = Main.maxTilesY;
        bool Open(int x,int y) => !Main.tile[x,y].HasTile;
        bool Water(int x,int y) => Open(x,y) && Main.tile[x,y].LiquidAmount > 0 &&
            Main.tile[x,y].LiquidType == LiquidID.Water;
        bool Clear(int x,int y)
        {
            for (int i=x-3;i<=x+3;i++)
            for (int j=y-5;j<y;j++)
                if (!Open(i,j) || Main.tile[i,j].LiquidAmount>0) return false;
            return true;
        }

        int bottom = Math.Min(h-96,(int)Main.rockLayer+94);
        // Measure the same horizontal run and vertical depth as a float.
        // Prefer an exposed inland surface. Avoid the outer edge of the map.
        for (int y=62;y<bottom;y++)
        for (int x=50;x<w-50;x++) {
            if (!Water(x,y) || Water(x,y-1)) continue;
            int start = x, count = 0;
            while (x<w-50 && Water(x,y) && !Water(x,y-1)) {
                for (int v=0;v<60 && y+v<h-48 && Water(x,y+v);v++) count += Main.tile[x,y+v].LiquidAmount;
                x++;
            }
            int centre = (start+x)/2;
            if (count < 310*255 || x-start<14 || !Clear(centre,y)) continue;
            sites[(int)ChartPoint.Ruins] = new Point(centre,y);
            return;
        }

        // When the source has been drained, look for an existing watertight
        // depression. Reject leaking caverns, residential walls, landing
        // places and mine shafts. This changes no terrain on either side.
        var connected = new HashSet<Point>();
        var pending = new Queue<Point>();
        bool Contained(int x,int y)
        {
            connected.Clear();
            pending.Clear();
            pending.Enqueue(new Point(x,y));
            while (pending.TryDequeue(out Point q)) {
                if (q.Y<y || !Open(q.X,q.Y) || !connected.Add(q)) continue;
                if (q.X<48 || q.X>=w-48 || Math.Abs(q.X-x)>78 || q.Y>y+54 || connected.Count>2900 ||
                    Main.tile[q.X,q.Y].WallType!=0) return false;
                foreach (var a in Reflection.Sites)
                    if (a!=default && Math.Abs(a.X-q.X)<7 && Math.Abs(a.Y-q.Y)<7) return false;
                pending.Enqueue(new Point(q.X-1,q.Y));
                pending.Enqueue(new Point(q.X+1,q.Y));
                pending.Enqueue(new Point(q.X,q.Y-1));
                pending.Enqueue(new Point(q.X,q.Y+1));
            }
            return true;
        }
        for (int y=62;y<h-150;y++)
        for (int x=52;x<w-52;x++) {
            if (!Open(x,y) || Open(x-1,y)) continue;
            int start=x;
            while (x<w-52 && Open(x,y)) x++;
            if (x-start is < 19 or > 82 || x>=w-52) continue;
            int centre=(start+x)/2;
            if (!Clear(centre,y)) continue;
            int volume=0;
            for (int i=start;i<x;i++) {
                int v=0;
                while (v<55 && Open(i,y+v)) v++;
                if (v==55) { volume=0; break; }
                volume+=v;
            }
            if (volume<320 || volume>2000 || !Contained(centre,y)) continue;
            foreach (Point q in connected) {
                Tile t=Main.tile[q.X,q.Y];
                t.LiquidType=LiquidID.Water;
                t.LiquidAmount=255;
            }
            sites[(int)ChartPoint.Ruins]=new Point(centre,y);
            return;
        }
    }
}
