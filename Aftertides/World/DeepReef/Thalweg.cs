using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace Aftertides;

// Computed entirely off-world. Each coarse cell is an eight-tile square whose
// halo has already passed the terrain and StructureMap filters. Nothing in this
// file has a handle to Main.tile, a player, or a world-generation RNG.
internal sealed partial class Thalweg
{
    internal const int Scale = 8;
    internal enum Rock : byte { Keep, Air, Bank, Climber, Pool }
    internal readonly int Columns, Rows, W, H;
    internal readonly Rock[,] Shape;
    internal readonly byte[,] Belt;
    internal readonly bool[,] Safe;
    internal readonly List<Point>[] Marks = { new(), new(), new() };
    internal readonly List<Rectangle> ColumnsOfWater = new();
    internal Point Mouth, Midpoint, Source, Heart;
    internal Point RootNode;
    internal bool Fissure { get; init; }
    internal Func<Rectangle,int> HorizonLoss { get; init; }
    readonly Func<int,int,int> testShaft;
    internal int Head = int.MinValue;
    internal Rectangle Bounds, Whale;
    internal int Area, Volume, Water, Ropes, Crossings;
    internal string Reject = "layout";
    readonly int salt;
    readonly byte[,] road, backbone;
    readonly bool[,] main;
    readonly List<Point> sites = new();
    readonly List<Point> glades = new();
    readonly List<Bowl> pools = new();
    readonly record struct Bowl(Point Lip, int Length, int Depth)
    {
        public Rectangle Body => new(Lip.X + 2,Lip.Y - 10,Length + 2,Depth + 13);
    }
    readonly record struct Route(Point[,] Prev, int[,] Dist);
    static readonly Point[] Dir = { new(-1,0), new(1,0), new(0,-1), new(0,1) };
    static readonly int[] Bits = { 1, 2, 4, 8 };
    const int L = 1, R = 2, U = 4, D = 8;
    static Point Cell(Point p) => new(p.X / Scale,p.Y / Scale);
    static Point C(int x,int y) => new(x * Scale + 3,y * Scale + 5);
    static Point C(Point p) => C(p.X,p.Y);
    static int Range(Point a,Point b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);
    internal Thalweg(bool[,] allowed, int seed, Func<int,int,int> findHead = null)
    {
        salt = seed; testShaft = findHead;
        Safe = allowed;
        Columns = Safe.GetLength(0); Rows = Safe.GetLength(1);
        W = Columns * Scale; H = Rows * Scale;
        Shape = new Rock[W,H]; Belt = new byte[W,H];
        road = new byte[Columns,Rows]; backbone = new byte[Columns,Rows]; main = new bool[Columns,Rows];
        for (int x = 0; x < Columns; x++)
            for (int y = 0; y < Rows; y++)
                if (Safe[x,y]) sites.Add(new Point(x,y));
    }

    int Hash(int x,int y,int phase = 0)
    {
        unchecked
        {
            uint a = (uint)(x * 374761393 + y * 668265263 + phase * 171976923 + salt);
            a = (a ^ a >> 13) * 1274126177;
            return (int)((a ^ a >> 16) & 0x7fffffff);
        }
    }
    bool Usable(int x,int y) => (uint)x < W && (uint)y < H && Safe[x / Scale,y / Scale];
    bool Room(Rectangle rect)
    {
        if (rect.Left < 2 || rect.Top < 2 || rect.Right + 2 >= W || rect.Bottom + 2 >= H) return false;
        for (int x = rect.Left / Scale; x <= (rect.Right-1) / Scale; x++)
            for (int y = rect.Top / Scale; y <= (rect.Bottom-1) / Scale; y++)
                if (!Safe[x,y]) return false;
        return true;
    }
    bool Sealed(int cx,int cy)
    {
        if ((uint)cx >= Columns || (uint)cy >= Rows || !Safe[cx,cy]) return true;
        Point p = C(cx,cy);
        foreach (Bowl b in pools)
        {
            if (p.X == b.Lip.X && p.Y > b.Lip.Y && p.Y <= b.Body.Bottom + 2) return true;
            var area = b.Body; area.Inflate(2,3);
            if (p.X >= b.Lip.X + 3 && area.Contains(p)) return true;
        }
        if (Whale.Width > 0 && p.Y != Whale.Bottom - 1)
        {
            var w = Whale; w.Inflate(1,5);
            if (w.Contains(p)) return true;
        }
        return false;
    }

    // New paths cost slightly more at a right-angle bend. Shared trunks grow
    // down naturally, then split horizontally; the reverse graph makes loops.
    Route Search(Point start,int phase)
    {
        var prev = new Point[Columns,Rows];
        var dist = new int[Columns,Rows];
        foreach (Point p in sites) dist[p.X,p.Y] = int.MaxValue;
        var q = new PriorityQueue<Point,int>();
        prev[start.X,start.Y] = start;
        dist[start.X,start.Y] = 0;
        q.Enqueue(start,0);
        while (q.TryDequeue(out Point p, out int cost))
        {
            if (cost != dist[p.X,p.Y]) continue;
            Point before = prev[p.X,p.Y];
            for (int k = 0; k < 4; k++)
            {
                int nx = p.X + Dir[k].X, ny = p.Y + Dir[k].Y;
                if (Sealed(nx,ny)) continue;
                bool turn = before != p && (before.X == p.X) != (nx == p.X);
                int next = cost + 9 + Hash(nx,ny,phase) % 11 + (turn ? 5 : 0);
                if (next >= dist[nx,ny]) continue;
                dist[nx,ny] = next;
                prev[nx,ny] = p;
                q.Enqueue(new Point(nx,ny),next);
            }
        }
        return new Route(prev,dist);
    }
    static bool Reached(Route route,Point p) => route.Dist[p.X,p.Y] != int.MaxValue;
    void Trace(Route route,Point cell,bool trunk = false, bool stopAtNetwork = false)
    {
        for (;;)
        {
            int x = cell.X, y = cell.Y;
            Point n = route.Prev[x,y];
            if (trunk) main[x,y] = true;
            if (n == cell) return;
            bool meets = road[n.X,n.Y] != 0;
            int k = n.X < x ? 0 : n.X > x ? 1 : n.Y < y ? 2 : 3;
            if (trunk)
            {
                backbone[x,y] |= (byte)Bits[k];
                backbone[n.X,n.Y] |= (byte)Bits[k^1];
            }
            road[x,y] |= (byte)Bits[k];
            road[n.X,n.Y] |= (byte)Bits[k ^ 1];
            if (stopAtNetwork && meets) { Crossings++; return; }
            cell = n;
        }
    }

    bool Lip(int preferred, int length, int depth, bool first, out Bowl choice)
    {
        choice = default;
        int best = int.MinValue;
        foreach (Point n in sites)
        {
            Point p = C(n);
            if (p.Y < H * .36f || p.Y > H * .62f || p.X < 16 || p.X + length >= W - 8) continue;
            Rectangle footprint = new(p.X-6,p.Y-16,length+10,depth+20);
            if (!Room(footprint)) continue;
            bool clash = false;
            foreach (Bowl other in pools)
                if (Math.Abs(p.X - other.Lip.X) < Math.Max(length,other.Length) + 50) { clash = true; break; }
            if (clash) continue;
            int score = Hash(n.X,n.Y,7) % 53 - Math.Abs(p.X - preferred) / 2 - Math.Abs(p.Y - H / 2) * 2;
            if (first && Math.Abs(Mouth.X - p.X) < W / 7) score -= 75;
            if (score > best) { best = score; choice = new Bowl(p,length,depth); }
        }
        return best != int.MinValue;
    }

    bool Landmarks(int inlet)
    {
        int best = int.MinValue;
        Point roof = default;
        foreach (Point a in sites)
        {
            Point p = C(a);
            if (p.Y > H * .27f || !Room(Fissure?new Rectangle(p.X-4,p.Y-9,9,13):
                new Rectangle(p.X-9,p.Y-9,16,14))) continue;
            // The primary canopy looks for a broad well at the first root.
            // In rail- or ruin-heavy strata a three-tile surface fissure can
            // enter through a side branch. Prove the full branch fits the same
            // safe geology; no "bridge" through a rejected cell is permitted.
            int reach=Fissure ? 48 : 7;
            for (int x = p.X-reach; x <= p.X+(Fissure ? reach : 4); x++)
            {
                int gap = Math.Abs(x-p.X);
                if (gap < 3 || x < 4 || x >= W-4) continue;
                // Vine axes are 3 mod 8. A slim well sited seven cells
                // from this landing can shear the *next* vine. Reserve the
                // three-wide playable interior even at a neighbouring stop.
                int axis=Math.Abs((x+1)%Scale-4);
                if(Fissure && axis<=1)continue;
                int cap = testShaft?.Invoke(x,p.Y) ?? p.Y-8;
                if (cap==int.MinValue) continue;
                if(Fissure && !Room(new Rectangle(Math.Min(p.X,x)-3,p.Y-10,gap+7,14))) continue;
                int score = Hash(x,a.Y,1) % 17 - p.Y*3 - Math.Abs(p.X-inlet) / 5 -
                    gap - (p.Y-cap)/4;
                if (score > best) { best=score; roof=p; Mouth=new Point(x,p.Y); Head=cap; }
            }
        }
        if (roof == default) { Reject = "entrance"; return false; }
        RootNode=roof;

        Bowl spring = default;
        int preferred = Mouth.X <= W/2 ? W * 2/3 : W/3;
        foreach (int w in new[] { 58, 48, 38, 30 })
            if (Lip(preferred,w,13,true,out spring)) break;
        if (spring.Length == 0) { Reject = "water"; return false; }
        Source = spring.Lip; pools.Add(spring);
        for (int i = 0; i < W / 145; i++)
        {
            int target = i * 145 + Hash(i,0,37) % 76;
            int width = 28 + Hash(i,2,37) % 23;
            if (Lip(target,width,9 + i % 4,false,out Bowl b)) pools.Add(b);
        }

        // The complete whale must fit one uninterrupted chamber. Never cut it
        // around a chest, or flatten a temple to satisfy an area quota.
        foreach (int w in new[]{ 96,82,70,58,48,40 })
        {
            int h = (w + 2) / 3;
            best = int.MinValue;
            foreach (Point a in sites)
            {
                Point p = C(a);
                if (p.Y < H * .692f || p.Y < Source.Y+28 || p.Y > H-5) continue;
                var rect = new Rectangle(p.X,p.Y - h + 1,w,h);
                // The skull can sit above a descending band of rock. The
                // entire cutout and a two-cell halo must still be in-world.
                var footprint=rect; footprint.Inflate(2,2);
                if (footprint.Top < H*.55f || !Room(footprint)) continue;
                bool overlap = false;
                foreach (var b in pools)
                {
                    var chamber=b.Body; chamber.Inflate(4,5);
                    if (footprint.Intersects(chamber)) { overlap = true; break; }
                }
                if (overlap) continue;
                int score = Hash(a.X,a.Y,13) % 22 - (H - p.Y) * 2 + Math.Abs(Source.X-p.X-w/2)/5
                    - (HorizonLoss?.Invoke(rect) ?? 0);
                if (score > best) { best = score; Whale = rect; }
            }
            if (best != int.MinValue) break;
        }
        if (Whale.Width == 0) { Reject = "ossuary"; return false; }
        Heart = new Point(Whale.X + Whale.Width * 14 / 100,Whale.Bottom-1);

        // Remote pools are optional: if two protected sites form a narrow
        // choke, discard only the optional bowl blocking that choke.
        Route fromRoot;
        for (;;)
        {
            fromRoot = Search(Cell(roof),0);
            if (Reached(fromRoot,Cell(Source)) && Reached(fromRoot, Cell(Heart)) &&
                pools.TrueForAll(p => Reached(fromRoot, Cell(p.Lip)))) break;
            if (pools.Count == 1) { Reject = "bottleneck"; return false; }
            pools.RemoveAt(pools.Count - 1);
        }
        best = int.MinValue;
        Point mid = default;
        foreach (Point a in sites)
        {
            Point p = C(a);
            if (!Reached(fromRoot,a) || p.Y < H*.36f || p.Y > H*.57f || Range(Source,p) < 32) continue;
            var rect = new Rectangle(p.X-9,p.Y-7,14,11);
            if(rect.Intersects(Whale))continue;
            if (!Room(rect)) continue;
            bool clash = false;
            foreach (var b in pools) if (rect.Intersects(b.Body)) { clash = true; break; }
            if (clash) continue;
            int score = Hash(a.X,a.Y,11) % 32 - Math.Abs(p.X - (Source.X + roof.X) / 2)
                - Math.Abs(p.Y - H * 43 / 100) * 2;
            if (score > best) { best = score; mid = p; }
        }
        if (best == int.MinValue) { Reject = "dry crossing"; return false; }
        Midpoint = new Point(mid.X - 3,mid.Y);
        var fromSpring = Search(Cell(Source),23);
        var fromWhale = Search(Cell(Heart),54);
        Trace(fromRoot,Cell(mid),true);
        Trace(fromSpring,Cell(mid),true);
        Trace(fromWhale,Cell(Source),true);
        foreach (Bowl b in pools) if (b.Lip != Source) Trace(fromRoot,Cell(b.Lip),false,true);
        Trace(fromRoot,Cell(Heart));
        Trace(fromWhale,Cell(mid));

        // Stratified sample of clearings. Two traces grown from opposite ends
        // rejoin the network at different junctions instead of making a maze of
        // identical dead ends. Wall-to-wall distance is deliberately uneven.
        int count = 0;
        for (int i = 0; i < Columns; i += 9)
            for (int j = 0; j < Rows; j += 7)
            {
                Point selected = default;
                int points = -1;
                for (int x = i; x < Math.Min(i+9,Columns); x++)
                    for (int y = j; y < Math.Min(j+7,Rows); y++)
                    {
                        var a = new Point(x,y);
                        if (!Safe[x,y] || !Reached(fromRoot,a)) continue;
                        int gain = Hash(x,y,34) % 37 + (road[x,y] == 0 ? 31 : 0);
                        if (gain > points) { selected = a; points = gain; }
                    }
                if (points < 0) continue;
                count++; glades.Add(selected);
                Trace(count % 2 == 0 ? fromWhale : fromRoot,selected,false,true);
                if (Hash(i,j,54) % 5 < 2)
                    Trace(count % 2 == 0 ? fromRoot : fromSpring,selected,false,true);
            }
        if (count < 9) { Reject = "few branches"; return false; }
        return true;
    }
}
