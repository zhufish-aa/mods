using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.WorldBuilding;
using Rock = Aftertides.Thalweg.Rock;

namespace Aftertides;

// Reuse the project's restrictive positive list, not a second drifting copy.
// In particular no traps, paint, foreign walls, non-water liquids or wires.
public sealed partial class KarstWorld
{
    internal static bool[] BankGeology() => Geology();
    internal static bool BankAccepts(Tile tile,bool[] types) => Rock(tile, types);
    internal static bool Valuable(ushort type) => Deposit(type);
}

public sealed partial class DeepReef
{
    public override void PostWorldGen()
    {
        if (Present || Main.netMode == NetmodeID.MultiplayerClient || GenVars.structures == null ||
            Main.remixWorld || Main.maxTilesX < 2800 || Main.maxTilesY < 840) return;

        var allowed = KarstWorld.BankGeology();
        int size = Main.maxTilesX >= 8000 ? 2 : Main.maxTilesX >= 5800 ? 1 : 0;
        int top = (int)Math.Ceiling(Main.worldSurface) + 14;
        int bottom = Main.maxTilesY-242;
        if (GenVars.lavaLine > top + 175) bottom = Math.Min(bottom,GenVars.lavaLine-15);
        int rows = Math.Min((bottom-top)/8,32+size*12);
        if (rows < 22) { Mod.Logger.Info("Downsea: no safe vertical span; no changes."); return; }
        // Read-only sight-line estimate. Prefer a skull with space for an
        // eroded apron on the near side. A trap's surveyed lot and the rails
        // below it are not a licence to trim or paint their rock.
        var sight=new Dictionary<Point,bool>();
        int Sight(Rectangle room)
        {
            int penalty=0;
            for(int i=(room.Left-29)&~3;i<room.Right+20;i+=4)
            for(int j=(room.Top-5)&~3;j<room.Bottom+23;j+=4)
            {
                if(room.Contains(i,j))continue;
                var cell=new Point(i,j);
                if(!sight.TryGetValue(cell,out bool blocked))
                {
                    var t=Main.tile[i,j];
                    blocked=t.HasTile && (t.TileType==TileID.MinecartTrack ||
                        Main.tileSolid[t.TileType] && KarstWorld.BankAccepts(t,allowed) &&
                        !GenVars.structures.CanPlace(new Rectangle(i,j,1,1),allowed,0));
                    sight[cell]=blocked;
                }
                if(!blocked)continue;
                int loss=(i<room.X+room.Width*2/3?6:3)*(j>=room.Bottom&&j<room.Bottom+15?3:1);
                penalty+=loss;
            }
            return Math.Min(720,penalty);
        }
        var aim = new List<int>();
        foreach (Point p in ReefWorld.Survey) aim.Add(p.X);
        int count = 0, bare = 0, small = 0, shaftsTried=0, clearShafts=0;
        var skip = new Dictionary<string,int>();
        void Skip(string key) { skip.TryGetValue(key,out int n); skip[key] = n+1; }
        // Small worlds may give one shore to the snow biome and the other to
        // the jungle. A protected void is not a reason to expand into either.
        // Try side lobes of the same longitude first, then plain rock elsewhere.
        for (int x = 568; x < Main.maxTilesX-420; x += 305)
            aim.Add(x);
        for (int cycle=0;cycle<21;cycle++)
        {
            // Keep the original full-bore design wherever it worked. Only
            // rerun the set of sites for fissures after all broad wells fail.
            int round=cycle%7;
            bool slim=cycle>=7;
            var used = new List<Point>();
            int columns = round switch { 0 => 80+size*28, 1 => 74+size*26, 2 => 86+size*30, 3 => 67+size*24, 4 => 89+size*27, 5 => 75+size*26, _ => 62+size*22 };
            int lift = Math.Min(round switch {0 => 0, 1 => 19, 2 => 4, 3 => 68, 4 => 37, 5 => 15, _ => 84},Math.Max(0,bottom-top-rows*8));
            foreach (int target in aim)
            {
                int shift = round switch { 0 => 0, 1 => 139, 2 => -81, 3 => 31, 4 => 94, 5 => -132, _ => 12 };
                // A last pass moves the sampling lattice, not the rules:
                // a single protected ore or rail at a cell junction need
                // not veto four otherwise useful cells on every attempt.
                if(cycle>=14)shift+=1+round;
                int left = Math.Clamp(target - columns*4 + shift,326,Main.maxTilesX-326-columns*8);
                if (used.Exists(q => Math.Abs(q.X-left) < 125)) continue;
                int y = top + lift - (cycle>=14 ? 2+round%5 : 0);
                used.Add(new Point(left,y));
                var mask = Survey(left,y,columns,rows,allowed,round>=2,out int clear,out int component,out var crop);
                count++;
                bare = Math.Max(bare,clear); small = Math.Max(small,component);
                if (mask == null) { Skip("thin"); continue; }
                if (round>=2) Mod.Logger.Info($"Downsea candidate pass={round} origin={left+crop.X*8},{y+crop.Y*8} lot={crop.Width*8}x{crop.Height*8} eligible={clear} connected={component}");
                left+=crop.X*8; y+=crop.Y*8;
                var shafts = new SkyCut(allowed,left,y,slim);
                for (int attempt = 0; attempt < 2; attempt++)
                {
                    int seed = unchecked((Main.ActiveWorldFileData?.Seed ?? Main.worldID) ^ (left*27493639 + y*376129) ^ ((attempt+(slim?2:0))*561311));
                    var plan = new Thalweg(mask,seed,shafts.Head) { Fissure=slim, HorizonLoss=r=>Sight(Offset(r,new Point(left,y))) };
                    if (!plan.Design(Math.Clamp(target-left,8,crop.Width*8-8))) { Skip(plan.Reject); continue; }
                    
                    if (!SetBanks(plan,new Point(left,y),allowed,out int ore,out int reclaimed,out var front))
                        { Skip("ore room"); continue; }
                    Mod.Logger.Info($"Downsea: extent={Extent} cap={Cap} mouth={Mouth} dry={Midpoint} bank={Source} " +
                        $"vent={Vent} heart={Heart} skeleton={Whale} cells={plan.Area} passable={plan.Volume} " +
                        $"water={plan.Water} vine={plan.Ropes} wells={Wells.Count} root/air/rib=" +
                        $"{Tracks[0].Count}/{Tracks[1].Count}/{Tracks[2].Count} component={component}/{clear} " +
                        $"mineral={ore} relocated={reclaimed} layouts={count} candidate={target} " +
                        $"cut={(slim?3:5)} offset={Math.Abs(plan.RootNode.X-plan.Mouth.X)} " +
                        $"lamina={string.Join("/",front.Beds)} lined={front.Cavities} " +
                        $"depositsKept={front.Veins} protectedEdge={front.Protected}.");
                    return;
                }
                shaftsTried+=shafts.Tested; clearShafts+=shafts.ClearColumns;
            }
        }
        Mod.Logger.Info($"Downsea: no safe site. Tried {count}, max clear={bare}, max connected={small}, " +
            $"sky={clearShafts}/{shaftsTried} vetoes={string.Join(" ",skip)}. No terrain changed. Hand-built beds remain available.");
    }

    static bool[,] Survey(int left,int top,int width,int height,bool[] allowed,bool adaptive,
        out int approved,out int largest,out Rectangle crop)
    {
        crop = new Rectangle(0,0,width,height);
        var available = new bool[width,height];
        const int size = Thalweg.Scale, halo = 2;
        approved = largest = 0;
        for (int x = 0; x < width; x++)
        for (int y = 0; y < height; y++)
        {
            var c = new Rectangle(left+x*size,top+y*size,size,size);
            bool natural = true;
            for (int i = c.Left-halo; i < c.Right+halo && natural; i++)
                for (int j = c.Top-halo; j < c.Bottom+halo; j++)
                    if (!KarstWorld.BankAccepts(Main.tile[i,j],allowed))
                        { natural = false; break; }
            if (!natural || !GenVars.structures.CanPlace(c,allowed,halo)) continue;
            available[x,y] = true; approved++;
        }
        if (adaptive ? approved<420 : approved * 10 < width*height*3) return null;

        var q = new Queue<Point>();
        var lot = new List<Point>();
        List<Point> chosen = null;
        for (int x = 0; x < width; x++)
        for (int y = 0; y < height; y++)
        {
            if (!available[x,y]) continue;
            int l = x, r = x, begin = y, end = y;
            available[x,y] = false;
            q.Enqueue(new Point(x,y)); lot.Clear();
            while (q.TryDequeue(out var p))
            {
                lot.Add(p);
                l = Math.Min(l,p.X); r = Math.Max(r,p.X);
                begin = Math.Min(begin,p.Y); end = Math.Max(end,p.Y);
                foreach (Point d in Cardinal)
                {
                    int i = p.X+d.X, j = p.Y+d.Y;
                    if ((uint)i >= width || (uint)j >= height || !available[i,j]) continue;
                    available[i,j] = false; q.Enqueue(new Point(i,j));
                }
            }
            largest = Math.Max(largest,lot.Count);
            if (chosen != null && lot.Count <= chosen.Count) continue;
            if (adaptive)
            {
                // Move/resize the survey window around the connected rock
                // itself. No change to the original per-cell whitelist, halo
                // or protected-structure tests, even on the narrowest seed.
                if (r-l+1<34 || end-begin+1<22 || lot.Count<420 ||
                    lot.Count < (r-l+1)*(end-begin+1)*.29) continue;
                crop=new Rectangle(l,begin,r-l+1,end-begin+1);
            }
            else if (r-l < width*.57 || begin > height*.24 || end < height*.78 ||
                lot.Count < width*height*.28) continue;
            chosen = new List<Point>(lot);
        }
        if (chosen == null) return null;
        var accepted=new bool[crop.Width,crop.Height];
        foreach (Point p in chosen) accepted[p.X-crop.X,p.Y-crop.Y] = true;
        return accepted;
    }

    static Point Offset(Point p,Point corner) => new(p.X+corner.X,p.Y+corner.Y);
    static Rectangle Offset(Rectangle r,Point corner) => new(r.X+corner.X,r.Y+corner.Y,r.Width,r.Height);

    static bool SetBanks(Thalweg map, Point corner, bool[] allowed, out int count, out int displaced, out MineralFront front)
    {
        front=null;
        count = displaced = 0;
        int w = map.W, h = map.H;
        var keep = new ushort[w,h];
        var ore = new List<(Point p,ushort id)>();
        var sockets = new List<Point>[map.Columns,map.Rows];
        var frames = new List<Point>(map.Area);
        var touched = new bool[map.Columns,map.Rows];
        // If a mineral faced a cave it may still face a cave. Match each
        // displaced unit to one distinct real block on the same approved
        // bank, preferring the in-rock stratum away from walkable surfaces.
        // A two-cell wall has no 3x3 core of *new* rock. Count surrounding
        // untouched natural stone as cover too; don't replace that stone.
        bool Covered(int i,int j)
        {
            if ((uint)i >= w || (uint)j >= h) return false;
            var form = map.Shape[i,j];
            if (form == Rock.Bank) return true;
            if (form != Rock.Keep) return false;
            var t = Main.tile[i+corner.X,j+corner.Y];
            return t.HasUnactuatedTile && Main.tileSolid[t.TileType] && !Main.tileSolidTop[t.TileType];
        }
        var rims = new List<Point>[map.Columns,map.Rows];
        var fixedStone = new HashSet<Point>();
        void Foot(Point p) {
            for (int x = p.X-1; x <= p.X+1; x++) fixedStone.Add(new Point(x,p.Y+1));
        }
        Foot(map.Source); Foot(map.Midpoint); Foot(map.Heart); Foot(map.Mouth);
        foreach (var marks in map.Marks)
        foreach (Point p in marks)
        {
            Foot(p);
            for (int j = p.Y-1; j >= Math.Max(0,p.Y-24); j--)
                if (map.Shape[p.X,j] == Rock.Bank) { fixedStone.Add(new Point(p.X,j)); break; }
            for (int j = p.Y+1; j < Math.Min(h,p.Y+19); j++)
                if (map.Shape[p.X,j] == Rock.Bank) { fixedStone.Add(new Point(p.X,j)); break; }
        }
        for (int x = 0; x < w; x++)
        for (int y = 0; y < h; y++)
        {
            Rock k = map.Shape[x,y];
            if (k == Rock.Keep) continue;
            touched[x/8,y/8] = true;
            bool canKeep = k == Rock.Bank && !fixedStone.Contains(new Point(x,y));
            bool solid = canKeep && Covered(x-1,y) && Covered(x+1,y) && Covered(x,y-1) && Covered(x,y+1);
            var before = Main.tile[corner.X+x,corner.Y+y];
            if (before.HasTile && KarstWorld.Valuable(before.TileType))
            {
                count++;
                if (canKeep) keep[x,y] = before.TileType;
                else { ore.Add((new Point(x,y),before.TileType)); displaced++; }
            }
            else if (canKeep)
            {
                var bucket = solid ? sockets : rims;
                (bucket[x/8,y/8] ??= new List<Point>()).Add(new Point(x,y));
            }
        }
        foreach (var (p,id) in ore)
        {
            List<Point> group = null;
            int slot = -1, min = int.MaxValue;
            for (int d = 0; d < Math.Max(map.Columns,map.Rows); d++)
            {
                int x0 = p.X/8, y0 = p.Y/8;
                for (int x = Math.Max(0,x0-d); x <= Math.Min(map.Columns-1,x0+d); x++)
                    for (int y = Math.Max(0,y0-d); y <= Math.Min(map.Rows-1,y0+d); y++)
                    {
                        if (Math.Max(Math.Abs(x-x0),Math.Abs(y-y0)) != d) continue;
                        for (int layer = 0; layer < 2; layer++)
                        {
                            var list = (layer == 0 ? sockets : rims)[x,y];
                            if (list == null || layer != 0 && min <= 100) continue;
                            for (int n = 0; n < list.Count; n++)
                            {
                                int a = p.X-list[n].X, b = p.Y-list[n].Y;
                                int dist = a*a + b*b + layer*100;
                                if (dist < min) { slot = n; min = dist; group = list; }
                            }
                        }
                    }
                if (slot >= 0 && (d*8+1)*(d*8+1) >= min) break;
                // Don't transfer ore from one side of the world to the other.
                if (d >= 12 && slot < 0) return false;
            }
            if (slot < 0) return false;
            Point target = group[slot];
            keep[target.X,target.Y] = id;
            group[slot] = group[^1]; group.RemoveAt(group.Count-1);
        }

        front=new MineralFront(map,corner,allowed);
        // Commit only after ALL safety, connectivity, water and deposit checks.
        front.Apply();
        for (int x = 0; x < w; x++)
        for (int y = 0; y < h; y++)
        {
            Rock k = map.Shape[x,y];
            if (k == Rock.Keep) continue;
            int band = map.Belt[x,y];
            Point p = new(x+corner.X,y+corner.Y);
            var t = Main.tile[p.X,p.Y];
            t.ClearEverything();
            if (k == Rock.Pool) { t.LiquidType = LiquidID.Water; t.LiquidAmount = 255; }
            if (k == Rock.Bank || k == Rock.Climber)
            {
                ushort type = k == Rock.Climber ? (ushort)TileID.VineRope :
                    keep[x,y] == 0 ? (ushort)Stone(band) : keep[x,y];
                t.ResetToType(type);
            }
            t.WallType = (ushort)Veil(band);
            frames.Add(p);
        }
        foreach (Point p in frames)
        {
            if (Main.tile[p.X,p.Y].HasTile) WorldGen.TileFrame(p.X,p.Y,true,true);
            if ((p.X&1) == 0 && (p.Y&1) == 0) WorldGen.SquareWallFrame(p.X,p.Y);
        }
        for (int y = 0; y < map.Rows; y++)
        for (int x = 0; x < map.Columns;)
        {
            if (!touched[x,y]) { x++; continue; }
            int a = x++;
            while (x < map.Columns && touched[x,y]) x++;
            GenVars.structures.AddProtectedStructure(new Rectangle(corner.X+8*a,corner.Y+8*y,(x-a)*8,8),1);
        }

        Extent = front.Limits;
        Mouth = Offset(map.Mouth,corner); Midpoint = Offset(map.Midpoint,corner);
        Source = Offset(map.Source,corner); Heart = Offset(map.Heart,corner);
        Whale = Offset(map.Whale,corner);
        for (int i = 0; i < 3; i++)
            foreach (Point p in map.Marks[i]) Tracks[i].Add(Offset(p,corner));
        foreach (Rectangle r in map.ColumnsOfWater) Wells.Add(Offset(r,corner));
        OpenCrown(corner,map);
        return true;
    }
}
