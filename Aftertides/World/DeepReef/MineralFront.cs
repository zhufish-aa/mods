using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.WorldBuilding;

namespace Aftertides;

public sealed partial class DeepReef
{
    // A fault is not a box of new blocks around a room. Interstitial stone
    // recrystallizes in place. The hard shell is still two cells deep; this
    // separate, read-only planning pass follows the original rock behind it.
    readonly record struct Lamina(Point At, byte Layer, bool Solid, bool Veil);
    sealed class MineralFront
    {
        internal readonly List<Lamina> Cells = new();
        internal readonly int[] Beds = new int[3];
        internal int Cavities, Veins, Protected;
        internal Rectangle Limits;
        internal MineralFront(Thalweg map,Point corner,bool[] allowed)
        {
            const int horizon = 44;
            Rectangle heart=Offset(map.Whale,corner);
            var core=Offset(map.Bounds,corner);
            Limits=core;
            var field=core;
            field.Inflate(horizon,horizon);
            field=Rectangle.Intersect(field, new Rectangle(80,(int)Main.worldSurface+8,
                Main.maxTilesX-160,Main.maxTilesY-218-(int)Main.worldSurface));
            int Base(int x,int y)
            {
                int a=x-corner.X,b=y-corner.Y;
                return (uint)a<map.W&&(uint)b<map.H&&map.Shape[a,b]!=Thalweg.Rock.Keep?map.Belt[a,b]:-1;
            }
            int Matter(int x,int y)
            {
                var original=Main.tile[x,y];
                if(!KarstWorld.BankAccepts(original,allowed))return -1;
                int a=x-corner.X,b=y-corner.Y;
                bool surveyed=(uint)a<map.W && (uint)b<map.H && map.Safe[a/8,b/8];
                if(!surveyed && !GenVars.structures.CanPlace(new Rectangle(x,y,1,1),allowed,0))
                { Protected++; return -2; }
                // A deposit can transmit the front but will never be
                // exchanged, moved or counted as new rock.
                if(!original.HasTile)return 2;
                if(KarstWorld.Valuable(original.TileType)) { Veins++; return 0; }
                return original.TileType is TileID.Stone or TileID.Dirt or TileID.ClayBlock or TileID.Mud ? 1:0;
            }
            var proposal=TraceFront(field,heart,Base,Matter);
            int l=core.Left,r=core.Right-1,t=core.Top,b=core.Bottom-1;
            for(int u=0;u<field.Width;u++)
            for(int v=0;v<field.Height;v++)
            {
                int val=proposal[u,v];
                if(val==0)continue;
                bool solid=(val&3)>0;
                byte k=(byte)((solid?val&3:val>>4)-1);
                int x=field.X+u,y=field.Y+v;
                Cells.Add(new Lamina(new Point(x,y),k,solid,val>=16));
                if(solid)Beds[k]++; else Cavities++;
                l=Math.Min(x,l);r=Math.Max(x,r);t=Math.Min(y,t);b=Math.Max(y,b);
            }
            Limits=new Rectangle(l,t,r-l+1,b-t+1);
        }
        internal void Apply()
        {
            int[] rock={Stone(0),Stone(1),Stone(2)},back={Veil(0),Veil(1),Veil(2)};
            foreach(var seam in Cells)
            {
                var t=Main.tile[seam.At.X,seam.At.Y];
                // No ClearEverything, ResetToType, Fill, liquid or slope
                // writes: real caves, half-blocks and pools keep their shape.
                if(seam.Solid)t.TileType=(ushort)rock[seam.Layer];
                if(seam.Veil)t.WallType=(ushort)back[seam.Layer];
            }
            foreach(var seam in Cells)
            {
                int i=seam.At.X,j=seam.At.Y;
                if(seam.Solid)WorldGen.TileFrame(i,j,true,true);
                if(seam.Veil && (i&1)==0 && (j&1)==0)WorldGen.SquareWallFrame(i,j);
            }
        }
    }
    // Pure planner. Absolute input coordinates; relative output offsets.
    // Existing = original active layer, or -1. Matter: -2 protected land,
    // -1 excluded material, 0 keep, 1 rock, 2 air/water. In the result the
    // low nibble is a new stone and the high nibble a wall, both 1-based.
    internal static byte[,] TraceFront(Rectangle bounds,Rectangle whale,
        Func<int,int,int> existing,Func<int,int,int> matter)
    {
        const int horizon=44;
        int w=bounds.Width,h=bounds.Height;
        var result=new byte[w,h];
        var step=new byte[w,h];
        var layer=new byte[w,h];
        var q=new Queue<Point>();
        var border=new Queue<Point>();
        var protectedDistance=new byte[w,h];
        int l=w,r=0,t=h,b=0;
        for(int x=0;x<w;x++)
        for(int y=0;y<h;y++)
        {
            int k=existing(x+bounds.X,y+bounds.Y);
            if((uint)k>2)continue;
            step[x,y]=1;layer[x,y]=(byte)k;
            l=Math.Min(x,l);r=Math.Max(x,r);t=Math.Min(y,t);b=Math.Max(y,b);
        }
        for(int x=l;x<=r;x++)
        for(int y=t;y<=b;y++)
        {
            if(step[x,y]==0)continue;
            if(x<=0||y<=0||x>=w-1||y>=h-1||step[x-1,y]==0||step[x+1,y]==0||
                step[x,y+1]==0||step[x,y-1]==0)
                q.Enqueue(new Point(x,y));
        }
        while(q.TryDequeue(out var p))
        {
            byte distance=step[p.X,p.Y];
            if(distance>=horizon)continue;
            foreach(var move in Cardinal)
            {
                int u=p.X+move.X,v=p.Y+move.Y;
                if((uint)u>=w || (uint)v>=h || step[u,v]!=0)continue;
                int x=bounds.X+u,y=bounds.Y+v;
                step[u,v]=255;
                int kind=matter(x,y);
                if(kind==-2) {protectedDistance[u,v]=1; border.Enqueue(new Point(u,v));}
                if(kind<0)continue;
                int k=layer[p.X,p.Y];
                step[u,v]=(byte)(distance+1);layer[u,v]=(byte)k;
                q.Enqueue(new Point(u,v));
                if(kind is not (1 or 2))continue;
                int nearX=Math.Max(0,Math.Max(whale.Left-x,x-whale.Right));
                int nearY=Math.Max(0,Math.Max(whale.Top-y,y-whale.Bottom));
                int close=Math.Max(0,16-(nearX+nearY)/2);
                double length=(k==0?17:k==1?21:24) + (k==2 ? close : 0)
                    + 3.4*Math.Sin(.108*x+.073*y) + 2.1*Math.Cos(.206*y-.053*x)
                    + 1.3*Math.Sin(.41*x+.33*y);
                if(distance>length+(Mix(x,y)%7-3)*.67) continue;
                bool back=distance<=11 && u>=l && u<=r && v>=t && v<=b;
                result[u,v]=(byte)((kind==1?k+1:0)|(back?(k+1)<<4:0));
            }
        }

        // Approach a rectangle that must be left alone from *our* side:
        // layer out the new stone along a fractured contact. Never extend
        // the growth past the accepted boundary to disguise a protected lot.
        while(border.TryDequeue(out var p))
        {
            int d=protectedDistance[p.X,p.Y];
            if(d>=7)continue;
            foreach(var move in Cardinal)
            {
                int u=p.X+move.X,v=p.Y+move.Y;
                if((uint)u>=w || (uint)v>=h || protectedDistance[u,v]>0)continue;
                protectedDistance[u,v]=(byte)(d+1);
                border.Enqueue(new Point(u,v));
                if(result[u,v]==0 || step[u,v]<=4)continue;
                int x=bounds.X+u,y=bounds.Y+v;
                double ridge=2+.83*Math.Cos(.44*y-.1*x)+1.32*Math.Sin(x*.39+y*.29)
                    +.71*Math.Sin(x*.22-y*.47)+.25*(Mix(x,y)%5);
                if(d<ridge && step[u,v]>6-d/2)result[u,v]=0;
            }
        }
        return result;
    }
}
