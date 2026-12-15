using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.ID;
using Microsoft.Xna.Framework;
using T = Terraria.Main;

namespace SoundingLab;

public sealed partial class Probe
{
    // This is a conservative raster measurement of free body space, NOT a
    // movement test. A connected shaft can still be lethal or impossible to
    // climb. The independent native walk must demonstrate traversability.
    sealed class ReefGrid
    {
        readonly Probe host;
        readonly DeepMap sea;
        readonly Rectangle bounds;
        readonly int stride;
        readonly byte[] clearance;
        readonly sbyte[] zones;
        const byte Clear = 1, Submerged = 2, Rope = 4, Floor = 8;
        const int Width = 20, Height = 42;
        static readonly Vector2 Body = new(Width * .5f, Height);

        public ReefGrid(Probe host, DeepMap sea)
        {
            this.host = host;
            this.sea = sea;
            bounds = sea.Bounds;
            stride = checked(bounds.Width * 2);
            clearance = new byte[checked(stride * bounds.Height)];
            zones = new sbyte[clearance.Length];
        }

        // 8 px horizontal resolution includes both the centre of each tile
        // and the middle of a two-wide opening. Feet sit on tile boundaries.
        int Index(Point t) => (t.Y - bounds.Top) * stride + (t.X - bounds.Left) * 2;
        Vector2 Feet(int node) => new(bounds.Left * 16 + 8 + node % stride * 8,
            (bounds.Top + 1 + node / stride) * 16);

        static byte BodyFlags(Vector2 feet)
        {
            Vector2 top = feet - Body;
            if (Collision.SolidCollision(top, Width, Height))
                return 0;
            bool rope = false;
            int x1 = (int)(feet.X + Width / 2 - 1) / 16, y1 = (int)(feet.Y - 1) / 16;
            for (int x = (int)top.X / 16; x <= x1; x++)
                for (int y = (int)top.Y / 16; y <= y1; y++)
                {
                    var tile = T.tile[x, y];
                    if (tile.LiquidAmount != 0 && tile.LiquidType is LiquidID.Lava or LiquidID.Shimmer)
                        return 0;
                    if (!tile.HasUnactuatedTile)
                        continue;
                    var type = tile.TileType;
                    if (TileID.Sets.TouchDamageImmediate[type] != 0 ||
                        type is TileID.Spikes or TileID.WoodenSpikes or TileID.LandMine)
                        return 0;
                    rope |= T.tileRope[type];
                }
            bool floor = Collision.TileCollision(top, Vector2.UnitY, Width, Height).Y < .01f;
            bool submerged = Collision.DrownCollision(top, Width, Height, 1f, false);
            return (byte)(Clear | (rope ? Rope : 0) | (floor ? Floor : 0) | (submerged ? Submerged : 0));
        }

        // Same real collision test as the raster above. A grip requires
        // the actual vine to cross the body's centre, not an adjacent branch.
        public static byte Posture(int u, int y)
        {
            int x = u / 2;
            byte f = BodyFlags(new Vector2(u * 8, (y + 1) * 16));
            if ((f & (Clear | Submerged)) != Clear)
                return 0;
            var tile = T.tile[x, y - 1];
            bool hold = (u & 1) != 0 && tile.HasUnactuatedTile && T.tileRope[tile.TileType];
            return (byte)(ReefPath.Pass | ((f & Floor) != 0 ? ReefPath.Ground : 0) | (hold ? ReefPath.Vine : 0));
        }

        sealed class Coverage
        {
            public int Left = int.MaxValue, Right = int.MinValue, Top = int.MaxValue, Bottom = int.MinValue;
            public int Tiles, BodySamples, Wet, Held, Walkable;
            public void Observe(int x, int y)
            {
                Tiles++;
                Left = Math.Min(Left, x);
                Right = Math.Max(Right, x);
                Top = Math.Min(Top, y);
                Bottom = Math.Max(Bottom, y);
            }
            public void Open(byte sample)
            {
                BodySamples++;
                if ((sample & Submerged) != 0)
                    Wet++;
                if ((sample & Rope) != 0)
                    Held++;
                if ((sample & (Floor | Submerged)) == Floor)
                    Walkable++;
            }
        }

        public void Inspect(List<string> defects)
        {
            Coverage[] rows = { new(), new(), new() };
            int disagreement = 0, outside = 0;
            for (int n = 0; n < clearance.Length; n++)
            {
                Vector2 feet = Feet(n);
                if ((n & 1) == 0)
                {
                    int x = (int)feet.X / 16, y = (int)feet.Y / 16 - 1;
                    int tile = sea.Tile(x, y);
                    int pixel = sea.Zone(feet - new Vector2(0, 8));
                    if (tile != pixel || tile < -1 || tile > 2)
                        disagreement++;
                    if ((uint)tile < 3)
                        rows[tile].Observe(x, y);
                }
                byte flags = clearance[n] = BodyFlags(feet);
                if ((flags & Clear) == 0)
                    continue;
                int z = sea.Zone(feet - new Vector2(0, Height * .5f));
                zones[n] = (sbyte)z;
                if ((uint)z < 3)
                    rows[z].Open(flags);
                else
                    outside++;
            }
            host.Write($"TREK-REEF-GRID samples={clearance.Length} outsideClear={outside} zoneErrors={disagreement}");
            if (disagreement != 0)
                defects.Add("pixel/tile zone disagreement");
            for (int k = 0; k < rows.Length; k++)
            {
                var row = rows[k];
                host.Write($"TREK-REEF-ZONE z={k} tiles={row.Tiles} x={row.Left}..{row.Right} y={row.Top}..{row.Bottom} " +
                    $"clear={row.BodySamples} underwater={row.Wet} rope={row.Held} standingDry={row.Walkable}");
                if (row.Tiles == 0 || row.Walkable == 0)
                    defects.Add($"district {k} has no dry floor");
            }
            if (rows[1].Wet == 0)
                defects.Add("no submerged player space in the inverted sea");
            Point[] sites = { sea.Mouth, sea.Middle, sea.Spring, sea.Heart };
            string[] names = { "mouth", "mid", "spring", "heart" };
            if (sites.Distinct().Count() != sites.Length)
                defects.Add("coincident destinations");
            // This is not the travelling actor. Only ask the production
            // ModBiome classification at each point on the static grid.
            var sample = new Player { active = true, whoAmI = 0 };
            for (int j = 0; j < sites.Length; j++)
            {
                Point t = sites[j];
                if (!bounds.Contains(t))
                {
                    defects.Add(names[j] + " outside mapped extent: " + t);
                    continue;
                }
                int node = Index(t);
                sample.Center = DeepMap.Stand(t);
                int z = sea.Zone(sample.Center);
                bool inside = sea.Biome.IsBiomeActive(sample);
                byte f = clearance[node];
                host.Write($"TREK-REEF-STOP name={names[j]} tile={t} zone={z} active={inside} " +
                    $"clear={(f & Clear) != 0} floor={(f & Floor) != 0} wet={(f & Submerged) != 0} rope={(f & Rope) != 0}");
                if ((f & (Clear | Floor | Submerged)) != (Clear | Floor))
                    defects.Add(names[j] + " cannot stand and breathe");
                if (z >= 0 != inside)
                    defects.Add(names[j] + " biome mismatch");
            }

            for (int j = 1; j < sites.Length; j++)
            {
                string leg = names[j - 1] + ">" + names[j];
                if (!Trace(sites[j - 1], sites[j], leg, false))
                    defects.Add(leg + " no body clearance route");
                Trace(sites[j - 1], sites[j], leg, true);
            }
            Trace(sea.Middle, sea.Heart, "mid>heart", true);

            var chart = new ReefPath(bounds, Posture);
            int planned = 0;
            for (int j = 0; j < sites.Length; j++)
            {
                int n = (j + 1) % sites.Length;
                var steps = chart.Plan(sites[j], sites[n]) ?? chart.Plan(sites[j], sites[n], true);
                if (steps != null) planned++;
                string result = steps == null ? $"noPlan closest={chart.Closest}" :
                    $"goals={steps.Count} ropes={steps.Count(s => s.Input == ReefPath.Action.Take)} " +
                    $"hops={steps.Count(s => s.Input == ReefPath.Action.Hop)}";
                host.Write($"TREK-REEF-PLAN {names[j]}>{names[n]} visited={chart.Visited} {result} geometryOnly=true");
            }
            host.Write($"TREK-REEF-TRAVEL planned={planned}/4 nativeWalk=false");
            if (planned < 4)
                defects.Add($"ordinary dry vine route not demonstrated: {planned}/4 legs planned");
        }

        bool Trace(Point from, Point to, string leg, bool dry)
        {
            if (!bounds.Contains(from) || !bounds.Contains(to))
                return false;
            int start = Index(from), finish = Index(to);
            bool Usable(int node) => (clearance[node] & Clear) != 0 && (!dry || (clearance[node] & Submerged) == 0);
            if (!Usable(start) || !Usable(finish))
                return false;
            var prev = new int[clearance.Length];
            Array.Fill(prev, -1);
            var todo = new Queue<int>();
            todo.Enqueue(start);
            prev[start] = start;
            int closest = start;
            float best = float.MaxValue;
            Vector2 goal = Feet(finish);
            while (todo.Count > 0 && prev[finish] < 0)
            {
                int p = todo.Dequeue();
                float distance = Vector2.DistanceSquared(Feet(p), goal);
                if (distance < best)
                {
                    closest = p;
                    best = distance;
                }
                if (p >= stride)
                    Add(p - stride);
                if (p + stride < prev.Length)
                    Add(p + stride);
                if (p % stride != 0)
                    Add(p - 1);
                if ((p + 1) % stride != 0)
                    Add(p + 1);
                void Add(int q)
                {
                    if (prev[q] != -1 || !Usable(q))
                        return;
                    prev[q] = p;
                    todo.Enqueue(q);
                }
            }
            if (prev[finish] < 0)
            {
                host.Write($"TREK-REEF-CLEAR leg={leg} dry={dry} found=false nearestFeet={Feet(closest) / 16}");
                return false;
            }
            int length = 0, water = 0, wetRun = 0, longest = 0, ropes = 0, outside = 0, changes = 0, last = 0;
            for (int p = finish; p != start; p = prev[p])
            {
                int edge = p - prev[p];
                int pixels = Math.Abs(edge) == 1 ? 8 : 16;
                if (last != 0 && edge != last)
                    changes++;
                last = edge;
                length += pixels;
                if (zones[p] < 0)
                    outside += pixels;
                if ((clearance[p] & Rope) != 0)
                    ropes += pixels;
                if ((clearance[p] & Submerged) == 0)
                    wetRun = 0;
                else
                {
                    water += pixels;
                    wetRun += pixels;
                    longest = Math.Max(longest, wetRun);
                }
            }
            host.Write($"TREK-REEF-CLEAR leg={leg} dry={dry} found=true tiles={length / 16f} turns={changes} " +
                $"wet={water / 16f} longestWet={longest / 16f} ropeContact={ropes / 16f} outside={outside / 16f}");
            return true;
        }
    }
}
