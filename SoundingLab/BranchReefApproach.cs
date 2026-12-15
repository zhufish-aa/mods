using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using T = Terraria.Main;

namespace SoundingLab;

public sealed partial class Probe
{
    // Prefix counts only inform where to steer. Every leg still has to
    // succeed with the actual traveller and one finite dose of gravitation.
    sealed class ReefAir
    {
        readonly int[,] prefix;
        readonly int left, right, bottom;
        readonly Point spawn;
        public ReefAir(Point mouth)
        {
            spawn = new Point(T.spawnTileX, T.spawnTileY);
            left = Math.Max(15, Math.Min(mouth.X, spawn.X) - 208);
            right = Math.Min(T.maxTilesX - 16, Math.Max(mouth.X, spawn.X) + 208);
            bottom = Math.Max(mouth.Y, spawn.Y) + 8;
            prefix = new int[right - left + 2, bottom + 2];
            for (int x = left; x <= right; x++)
            {
                int column = x - left, total = 0;
                for (int y = 0; y <= bottom; y++)
                {
                    var t = T.tile[x, y];
                    if (t.LiquidAmount > 0 || t.HasUnactuatedTile &&
                        (T.tileSolid[t.TileType] || T.tileSolidTop[t.TileType] || T.tileRope[t.TileType]))
                        total++;
                    prefix[column + 1, y + 1] = prefix[column, y + 1] + total;
                }
            }
        }
        bool Free(int x0, int top, int x1, int b)
        {
            if (x0 < left || x1 > right || top < 19 || b > bottom || top > b)
                return false;
            int a = x0 - left, z = x1 - left + 1;
            return prefix[z, b + 1] - prefix[a, b + 1] == prefix[z, top] - prefix[a, top];
        }

        bool Row(int a, int b, int y) => Free(Math.Min(a, b) - 4, y - 6, Math.Max(a, b) + 4, y + 6);
        public bool Room(int x, int surface) => Free(x - 3, surface - 22, x + 3, surface - 5) &&
            Free(x - 1, surface - 4, x + 1, surface - 1);

        // Prefer a single lane under the sky islands. When the reef is under
        // an island or spawn sits near a cloud, look for one clear dog-leg.
        public List<Point> Path(int tx, int surface) => Path(tx, surface, out _);

        public List<Point> Path(int tx, int surface, out bool narrow)
        {
            var wide = Plan(tx, surface, 3);
            narrow = wide == null;
            // Final approach only: a centred 20 px body has 14 px clearance
            // on each side of a three-tile throat. Keep the original wider
            // turn, takeoff, and horizontal travel envelopes.
            return wide ?? Plan(tx, surface, 1);
        }

        List<Point> Plan(int tx, int surface, int margin)
        {
            int sx = spawn.X, sy = spawn.Y, target = surface - 12;
            var up = new List<int>();
            var down = new List<int>();
            for (int y = Math.Max(sy, surface) - 13; y >= 38; y -= 6)
            {
                bool a = y < sy - 9 && Free(sx - 2, y - 6, sx + 2, sy - 5);
                bool b = y <= target && Free(tx - margin, y - 6, tx + margin,
                    margin == 1 ? surface - 1 : surface - 5);
                if (a && b && Row(sx, tx, y))
                    return new() { new(sx, y), new(tx, y), new(tx, target) };
                if (a) up.Add(y);
                if (b) down.Add(y);
            }
            int best = int.MaxValue;
            List<Point> road = null;
            for (int x = left + 10; x <= right - 10; x += 8)
                foreach (int y in up)
                {
                    if (!Row(sx, x, y)) continue;
                    foreach (int h in down)
                    {
                        int cost = Math.Abs(sx - x) + Math.Abs(tx - x) + (sy - y) + (surface - h) + Math.Abs(h - y);
                        if (cost >= best || !Row(x, tx, h) ||
                            !Free(x - 4, Math.Min(y, h) - 6, x + 4, Math.Max(y, h) + 6))
                            continue;
                        best = cost;
                        road = new() { new(sx, y), new(x, y), new(x, h), new(tx, h), new(tx, target) };
                    }
                }
            return road;
        }
    }

    sealed partial class Trek
    {
        readonly record struct Access(Point At, int Surface, int Blocks, List<Point> Waypoints, Point Turn, bool Narrow = false);
        int dug;
        static bool Rail(Tile t) => t.HasUnactuatedTile && t.TileType == TileID.MinecartTrack;
        static bool RockAt(Tile t) => t.HasUnactuatedTile && !Rail(t) &&
            (T.tileSolid[t.TileType] || T.tileSolidTop[t.TileType]);
        static bool IsShaftRock(Tile t)
        {
            // Never dig through a platform, building, chest, trap, active
            // liquid, hive, dungeon, seal, or protected ore. Falling sand is
            // permitted only in a vertical, surface-first excavation.
            if (t.LiquidAmount > 0 || t.RedWire || t.GreenWire || t.BlueWire || t.YellowWire ||
                t.HasActuator || t.IsActuated)
                return false;
            if (!t.HasTile || Rail(t))
                return true;
            int type = t.TileType;
            if ((T.tileCut[type] || type is TileID.Cobweb or TileID.Stalactite or TileID.SmallPiles or
                TileID.LargePiles or TileID.LargePiles2 or TileID.LongMoss or TileID.Vines) && !RockAt(t))
                return true;
            return T.tileMoss[type] || type is TileID.Dirt or TileID.Grass or TileID.Stone or TileID.ClayBlock or TileID.Mud or
                TileID.JungleGrass or TileID.MushroomGrass or TileID.CorruptGrass or TileID.CrimsonGrass or
                TileID.IceBlock or TileID.SnowBlock or TileID.Iron or TileID.Lead or TileID.Gold or
                TileID.Platinum or TileID.Silver or TileID.Tungsten or TileID.Tin or TileID.Copper or
                TileID.Sand or TileID.Silt or TileID.Slush or TileID.Sandstone or TileID.HardenedSand or
                TileID.Marble or TileID.Granite or TileID.Sapphire or TileID.Ruby or TileID.Emerald or
                TileID.Topaz or TileID.Amethyst or TileID.Diamond ||
                TileLoader.GetTile(type)?.GetType() == ProgramType("RootReef");
        }

        Access PickApproach(DeepMap sea)
        {
            var sky = new ReefAir(sea.Mouth);
            var options = new List<(Point Goal, int Floor, int Count, Point Turn)>();
            var reasons = new Dictionary<string, int>();
            void Rejected(Tile t)
            {
                string reason = t.LiquidAmount > 0 ? "liquid-" + t.LiquidType :
                    t.HasTile ? "tile-" + t.TileType : "mechanism";
                reasons.TryGetValue(reason, out int v);
                reasons[reason] = v + 1;
            }
            bool Column(int x, int row, ref int cut)
            {
                for (int col = x - 1; col <= x + 1; col++)
                {
                    var t = T.tile[col, row];
                    if (!IsShaftRock(t)) { Rejected(t); return false; }
                    if (RockAt(t)) cut++;
                }
                return true;
            }
            bool ClearCap(int x, int row)
            {
                for (int col = x - 1; col <= x + 1; col++)
                {
                    var surface = T.tile[col, row];
                    var above = T.tile[col, row - 1];
                    if (!IsShaftRock(above) || RockAt(surface) && !WorldGen.CanKillTile(col, row))
                    {
                        Rejected(above.HasTile ? above : surface);
                        return false;
                    }
                }
                return true;
            }
            void FromSky(Point goal, Point bend, int begin, int cut)
            {
                int x = bend == default ? goal.X : bend.X;
                for (int row = begin; row > 56; row--)
                {
                    int before = cut;
                    if (!Column(x, row, ref cut)) break;
                    if (cut != before && sky.Room(x, row) && ClearCap(x, row))
                        options.Add((goal, row, cut, bend));
                }
            }
            int mx = sea.Mouth.X, my = sea.Mouth.Y;
            // A generated access shaft is the entrance being tested; never
            // bypass its obstruction by selecting a second bore.
            if (sea.Cap != sea.Mouth)
            {
                Point cap = sea.Cap;
                int count = 0;
                Check(cap.X == mx && cap.Y < my, "well must be over the mouth");
                for (int row = cap.Y + 1; row <= my; row++)
                    Check(Column(mx, row, ref count), "non-minable band in the access shaft at " + row);
                var air = sky.Path(mx, cap.Y + 1, out bool narrow);
                Check(air != null, "no safe aerial line to measured well cap " + cap);
                Write($"TREK-REEF-ACCESS naturalCap={cap} blocks={count} goal={sea.Mouth} narrow={narrow} flight={string.Join("/", air)}");
                return new Access(sea.Mouth, cap.Y + 1, count, air, default, narrow);
            }
            for (int x = mx - 24; x <= mx + 24; x++)
            {
                if ((ReefGrid.Posture(x * 2 + 1, my) & ReefPath.Ground) != 0 && sea.Tile(x, my - 1) == 0)
                    FromSky(new Point(x, my), default, my, 0);
            }

            // A natural lake can sit directly over an unmodified older well.
            // Find a dry three-high traverse UNDER it, not through the liquid.
            // The whole walking surface must already exist and be stable.
            int direct = options.Count;
            int walkIn = 0, lower = 0;
            for (int row = my - 1; row >= my - 52; row--)
            {
                if (!Column(mx, row + 1, ref lower)) break;
                if (row > my - 5) continue;
                foreach (int sign in new[] { -1, 1 })
                {
                    int around = 0;
                    for (int dx = -1; dx <= 70; dx++)
                    {
                        int u = mx + dx * sign;
                        var roof = T.tile[u, row - 3];
                        if (!WorldGen.SolidTile(u, row + 1) || !IsShaftRock(T.tile[u, row + 1]) ||
                            roof.LiquidAmount != 0 || roof.HasUnactuatedTile && TileID.Sets.Falling[roof.TileType])
                            break;
                        bool clean = true;
                        for (int v = row - 2; v <= row; v++)
                        {
                            var tile = T.tile[u, v];
                            if (!IsShaftRock(tile) || tile.HasUnactuatedTile && TileID.Sets.Falling[tile.TileType])
                            {
                                clean = false;
                                break;
                            }
                            if (RockAt(tile)) around++;
                        }
                        if (!clean) break;
                        if (dx < 6) continue;
                        walkIn++;
                        var bend = new Point(u - sign, row);
                        FromSky(sea.Mouth, bend, row - 3, lower + around);
                    }
                }
            }
            Write($"TREK-REEF-SCAN direct={direct} bendsSurveyed={walkIn} fromSky={options.Count} " +
                $"vetoes={string.Join("/", reasons.OrderByDescending(p => p.Value).Take(12).Select(p => p.Key + ":" + p.Value))}");
            var planner = new ReefPath(sea.Bounds, ReefGrid.Posture);
            int tried = 0;
            foreach (var entry in options.OrderBy(o => o.Count + 12 * Math.Abs(o.Goal.X - mx) +
                (o.Turn == default ? 0 : 35 + Math.Abs(o.Turn.X - mx))))
            {
                tried++;
                if (planner.Plan(entry.Goal, sea.Mouth) == null) continue;
                int x = entry.Turn == default ? entry.Goal.X : entry.Turn.X;
                var waypoints = sky.Path(x, entry.Floor);
                if (waypoints == null) continue;
                Write($"TREK-REEF-ACCESS plans={options.Count} tried={tried} excavation={entry.Count} floor={entry.Floor} " +
                    $"target={entry.Goal} turn={entry.Turn} flight={string.Join("/", waypoints)}");
                return new Access(entry.Goal, entry.Floor, entry.Count, waypoints, entry.Turn);
            }
            throw new InvalidOperationException($"No safe three-wide pick approach near {sea.Mouth}. " +
                $"Candidates={options.Count}; inspect the measured map for an alternate shaft.");
        }

        void FlyToShaft(Access way)
        {
            Unbottle();
            int supplied = Count(ItemID.GravitationPotion) + 1;
            foreach (Point point in way.Waypoints)
            {
                float x = point.X * 16 + 8, y = point.Y * 16;
                int pieces = Math.Max(1, (int)Math.Ceiling(Math.Abs(actor.Center.X - x) / (1800 * 16)));
                float origin = actor.Center.X;
                for (int piece = 1; piece <= pieces; piece++)
                {
                    float tx = MathHelper.Lerp(origin, x, piece / (float)pieces);
                    float budget = Math.Abs(tx - actor.Center.X) / 3.6f + Math.Abs(y - actor.Center.Y) / 4 + 300;
                    if (tick - drank + budget >= duration)
                    {
                        Check(Count(ItemID.GravitationPotion) > 0 && tick - drank < duration, "finite extra gravitation dose");
                        Write($"TREK-REEF-REFRESH usedTicks={tick - drank}/{duration} remainingDoses={Count(ItemID.GravitationPotion)}");
                        Owner(() => actor.ClearBuff(BuffID.Gravitation));
                        Unbottle();
                    }
                    Drift(tx, y);
                }
                if (way.Narrow && point == way.Waypoints[^2])
                {
                    for (int j = 0; j < 150 && (Math.Abs(actor.Center.X - x) > 4 ||
                        Math.Abs(actor.velocity.X) > .3f); j++)
                        FloatTo(x, y);
                    Check(Math.Abs(actor.Center.X - x) <= 4 && Math.Abs(actor.velocity.X) <= .3f,
                        "centred above the narrow descent before entering");
                    Write($"TREK-REEF-TRIM at={actor.Center / 16} dx={actor.Center.X - x:F1}px vx={actor.velocity.X:F2}");
                }
            }
            for (int j = 0; j < 18 && actor.gravDir < 0; j++)
                Pulse(up: actor.releaseUp);
            Check(actor.gravDir == 1 && tick - drank < duration, "upright before digging");
            Write($"TREK-REEF-FLIGHT t={tick} doses={supplied - Count(ItemID.GravitationPotion)}/{supplied} flips={lifts}");
            Owner(() =>
            {
                actor.ClearBuff(BuffID.Gravitation);
                actor.ClearBuff(BuffID.Swiftness);
            });
        }

        void ClearVertical(Point destination, int top)
        {
            int col = destination.X, end = destination.Y + 1;
            float tx = col * 16 + 8;
            int start = tick, last = tick;
            var rails = new List<Point>();
            for (int y = top; y < end; y++)
                for (int x = col - 1; x <= col + 1; x++)
                    if (Rail(T.tile[x, y]))
                        rails.Add(new Point(x, y));
            while (tick - start < 60000 && tick - last < 550)
            {
                bool overRail = rails.Any(p => Math.Abs(actor.Bottom.Y - p.Y * 16) < 19);
                Pulse(Steer(tx, 1.5f), down: overRail);
                Check(Math.Abs(actor.Center.X - tx) < 20 && actor.Bottom.Y <= end * 16 + 3,
                    $"shaft alignment {destination} from {actor.Bottom / 16}");
                if (actor.velocity.Y != 0 || Math.Abs(actor.velocity.X) > .1f || Math.Abs(actor.Center.X - tx) > 4)
                    continue;
                int row = (int)MathF.Floor((actor.Bottom.Y + .05f) / 16);
                if (row == end) break;
                score?.BeforeCut(col, row);
                if (row < top - 1) break;
                Point target = default;
                for (int y = row - 1; y <= row && target == default; y++)
                    foreach (int dx in new[] { -1, 1, 0 })
                    {
                        Tile t = T.tile[col + dx, y];
                        if (!RockAt(t)) continue;
                        Check(IsShaftRock(t), $"unexpected tile in shaft {col + dx},{y}");
                        target = new Point(col + dx, y);
                        break;
                    }
                if (target == default)
                    break;
                var above = T.tile[target.X, target.Y - 1];
                Check(!above.HasUnactuatedTile || !TileID.Sets.Falling[above.TileType],
                    "do not undercut a falling material");
                ReefCut(target, 3);
                dug++;
                if (dug % 80 == 0)
                    Write($"TREK-REEF-MINING cut={dug} last={target} at={actor.Center / 16} t={tick}");
                last = tick;
            }
            Check(rails.All(t => Rail(T.tile[t.X, t.Y])), "every intersected minecart rail is preserved");
            Write($"TREK-REEF-SHAFT target={destination} actual={actor.Bottom / 16} minedTotal={dug} railsKept={rails.Count} " +
                $"ticks={tick - start} health={actor.statLife} horseshoe={actor.noFallDmg}");
            Check(Math.Abs(actor.Bottom.Y - end * 16) <= 2 && !LocalHands.Sunk &&
                !actor.HasBuff(BuffID.Gravitation) && !actor.HasBuff(BuffID.Swiftness), "native landing at the well");
            Rest(20);
        }

        void ClearBend(Access way)
        {
            int sign = Math.Sign(way.At.X - way.Turn.X), y = way.Turn.Y;
            int start = tick, before = dug;
            for (int x = way.Turn.X + 2 * sign; (way.At.X + sign - x) * sign >= 0; x += sign)
            {
                if (Math.Abs(actor.Center.X - (x * 16 + 8)) > 54)
                    Land(DeepMap.Stand(new Point(x - 2 * sign, y)), 5, quiet: true);
                for (int v = y - 2; v <= y; v++)
                {
                    var block = T.tile[x, v];
                    if (!RockAt(block)) continue;
                    Check(IsShaftRock(block) && !TileID.Sets.Falling[block.TileType], "safe horizontal dig");
                    ReefCut(new Point(x, v), 3);
                    dug++;
                }
            }
            Land(DeepMap.Stand(new Point(way.At.X, y)), 5);
            Write($"TREK-REEF-BEND from={way.Turn} endX={way.At.X} steps={Math.Abs(way.At.X - way.Turn.X)} " +
                $"mined={dug - before} t={tick - start}");
        }

        void ReachMouth(DeepMap sea)
        {
            Access way = PickApproach(sea);
            FlyToShaft(way);
            int oldX = T.mouseX, oldY = T.mouseY, oldTX = Player.tileTargetX, oldTY = Player.tileTargetY;
            try
            {
                if (way.Turn == default)
                    ClearVertical(way.At, way.Surface);
                else
                {
                    ClearVertical(way.Turn, way.Surface);
                    ClearBend(way);
                    ClearVertical(way.At, way.Turn.Y + 1);
                }
            }
            finally
            {
                T.mouseX = oldX; T.mouseY = oldY;
                Player.tileTargetX = oldTX; Player.tileTargetY = oldTY;
            }
            Check(dug <= way.Blocks && !LocalHands.Sunk, "actual excavation within measured bounds");
            if (way.At != sea.Mouth)
                FollowReef(way.At, sea.Mouth, "entrance");
        }
    }
}
