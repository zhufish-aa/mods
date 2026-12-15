using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.Generation;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.WorldBuilding;

namespace Aftertides;

public sealed partial class Strand
{
    // One survey of the surface, independent of RNG. "Roof" includes grass,
    // branches, walls and props. Never infer a free cell just from elevation.
    readonly record struct Profile(int Roof, int Ground, int Terrain, bool Water, bool Structure);
    sealed class Report
    {
        internal int Margin, Bed, Structure, Wet, Void, Ropes, Height, Sky, Taken, Candidate, Reservation, Obstructed, Anchor, Chest, Built;
        public override string ToString() => $"spawn/dungeon={Margin}, terrain={Bed}, structure={Structure}, water={Wet}, void={Void}, ladder={Ropes}, relief={Height}, sky={Sky}, " +
            $"spacing={Taken}, candidates={Candidate}, reserved={Reservation}, not-empty={Obstructed}, shaft={Anchor}, chest={Chest}, built={Built}";
    }
    readonly record struct Lot(int X, int Y, int Score);
    const int Radius = OX + 2;
    static bool Ground(int t) => t is TileID.Dirt or TileID.Stone or TileID.Grass or
        TileID.Sand or TileID.Mud or TileID.JungleGrass or TileID.SnowBlock or TileID.IceBlock or TileID.ClayBlock or
        TileID.CorruptGrass or TileID.CrimsonGrass or TileID.Ebonstone or TileID.Crimstone or
        TileID.HardenedSand or TileID.Sandstone or TileID.Ebonsand or TileID.Crimsand or TileID.Silt or TileID.Slush;
    static bool Growth(int t) => t is TileID.Trees or TileID.PalmTree or TileID.Plants or TileID.Plants2 or
        TileID.JunglePlants or TileID.JunglePlants2 or TileID.Vines or TileID.JungleVines or TileID.Cactus or
        TileID.SmallPiles or TileID.LargePiles or TileID.LargePiles2 or TileID.Sunflower or
        TileID.ImmatureHerbs or TileID.MatureHerbs or TileID.BloomingHerbs or TileID.DyePlants;
    static bool Traced(Tile t) => t.RedWire || t.BlueWire || t.GreenWire || t.YellowWire ||
        t.HasActuator || t.IsActuated || t.TileColor != 0 || t.WallColor != 0 ||
        t.IsTileInvisible || t.IsWallInvisible || t.IsTileFullbright || t.IsWallFullbright;
    static bool Empty(Tile t) => !t.HasTile && t.WallType == 0 && t.LiquidAmount == 0 && !Traced(t);

    static Profile Read(int x, int y0, int y1)
    {
        int roof = -1; bool wet = false, building = false;
        for (int y = y0; y < y1; y++)
        {
            var t = Main.tile[x, y];
            if (Empty(t)) continue;
            if (roof == -1) roof = y;
            if (t.LiquidAmount != 0)
            {
                if (t.LiquidType != LiquidID.Water) building = true;
                wet = true;
            }
            if (Traced(t)) building = true;
            if (!t.HasTile) continue;
            int type = t.TileType;
            if (Ground(type)) return new Profile(roof, y, type, wet, building);
            // Sparse wild props or a single nonstandard plant cannot veto the
            // whole dry ridge. Actual buildings, mod tiles and chests still do.
            if (Growth(type)) continue;
            if (type >= TileID.Count || Main.tileDungeon[type] || Main.tileSolid[type] ||
                Main.tileSolidTop[type] || TileID.Sets.BasicChest[type]) building = true;
        }
        return new Profile(roof, 0, 0, wet, building);
    }
    static bool Fits(int x, Profile[] cols, int mode, Report stats,
        out int level, out int spread, out int sand, out int ice)
    {
        level = Main.maxTilesY; int low = 0; sand = ice = spread = 0;
        if (Math.Abs(Main.spawnTileX - x) < 275 || Math.Abs(Main.dungeonX - x) < 165)
        { stats.Margin++; return false; }
        int water = 0, missing = 0;
        for (int dx = -Radius; dx <= Radius; dx++)
        {
            var c = cols[x + dx];
            // Hold both rope ends within a short unassisted hop of dry land.
            // A support may end above a ravine; the climb may not.
            if (Math.Abs(dx) == 30 && (c.Water || c.Structure || c.Ground == 0 ||
                c.Ground - c.Roof > (mode == 0 ? 1 : mode == 1 ? 3 : 4)))
            { stats.Ropes++; return false; }
            if (c.Structure) { stats.Structure++; return false; }
            if (c.Ground == 0) missing++;
            if (c.Roof <= 0)
            {
                // Only the last-chance bridge may span a few open columns.
                // ClearLot still requires a real terminus for every shaft.
                if (mode < 3) { stats.Bed++; return false; }
                continue;
            }
            if (c.Water) water++;
            level = Math.Min(level, c.Roof);
            low = Math.Max(low, c.Ground);
            if (c.Terrain == TileID.Sand) sand++;
            if (c.Terrain == TileID.SnowBlock || c.Terrain == TileID.IceBlock) ice++;
        }
        // An inland stream can pass *under* a high bridge. Never span an
        // ocean, and never place even a decorative wall in a wet cell.
        int edge = Math.Min(x, Main.maxTilesX - 1 - x);
        if (missing > (mode >= 2 ? 12 : 0)) { stats.Void++; return false; }
        if (water > (mode == 0 || edge < 460 ? 0 : mode == 1 ? 14 : 30))
        { stats.Wet++; return false; }
        level -= Rows - OY + 4;
        spread = low - level;
        int reach = mode == 0 ? 29 : mode == 1 ? 55 : 80;
        if (!Inside(new Point(x, level)) || spread > reach + 12 ||
            cols[x - 30].Ground - level > reach || cols[x + 30].Ground - level > reach)
        { stats.Height++; return false; }
        for (int n = 0; n < 4; n++)
        {
            var p = IsletPost.Origin(n);
            if (p != default && Math.Abs(p.X + 4 - x) < 84 && Math.Abs(p.Y + 8 - level) < 60)
            { stats.Sky++; return false; }
        }
        foreach (var q in ReefWorld.Survey)
            if (Math.Abs(q.X - x) < 101 && Math.Abs(q.Y - level) < 65)
            { stats.Sky++; return false; }
        return true;
    }

    static int Prefer(int k, int x, int span, int sand, int ice, bool west)
    {
        int width = Main.maxTilesX;
        int coast = Math.Min(x, width - 1 - x);
        int westDist = west ? x : width - 1 - x;
        int eastDist = width - 1 - westDist;
        // A dry strand on *opposite* shores if possible. Frost and shadow
        // favour real snow and inland desert. The theatre has room to range.
        return k switch
        {
            4 => westDist * 3 + span * 8 - sand * 3,
            0 => eastDist * 3 + span * 6 - sand * 3,
            1 => (68 - ice) * 78 + Math.Abs(width / 4 - coast) / 4 + span * 7,
            2 => (68 - sand) * 65 + (coast < 480 ? 1450 : 0) + span * 7,
            _ => Math.Abs(width * 3 / 8 - coast) / 2 + span * 12 + (sand + ice) * 8
        };
    }
    static Rectangle Bounds(int x, int y) => new(x - Radius, y - OY - 2, Radius * 2 + 1, Rows + 4);
    static bool Shaft(int k, int dx)
    {
        if (Math.Abs(dx) == 30) return true;
        foreach (int foot in Piers[k]) if (dx == foot || dx == foot + 1) return true;
        return false;
    }
    static Rectangle Support(int x, int level, Profile c) =>
        new(x, level + Rows - OY, 1, c.Roof - (level + Rows - OY));
    static bool ClearLot(int k, Lot lot, Profile[] cols, Report stats, bool lower)
    {
        var rect = Bounds(lot.X, lot.Y);
        if (!WorldGen.InWorld(rect.Left, rect.Top, 35) || !WorldGen.InWorld(rect.Right, rect.Bottom, 35) ||
            GenVars.structures == null || !GenVars.structures.CanPlace(rect))
        { stats.Reservation++; return false; }
        // Check both the protected air volume and EACH of the narrow shafts.
        // Require extra sky above a lower survey, even though it is never written.
        int sky = rect.Top - (lower ? 14 : 0), valuables = lot.Y + 54;
        for (int x = rect.Left; x < rect.Right; x++)
        {
            var c = cols[x];
            for (int y = sky; y < rect.Bottom; y++) if (!Empty(Main.tile[x, y])) { stats.Obstructed++; return false; }
            if (!Shaft(k, x - lot.X)) continue;
            valuables = Math.Max(valuables, c.Roof + 8);
            var shaft = Support(x, lot.Y, c);
            if (shaft.Height < 1 || !GenVars.structures.CanPlace(shaft)) { stats.Anchor++; return false; }
            for (int y = shaft.Top; y < shaft.Bottom; y++) if (!Empty(Main.tile[x, y])) { stats.Obstructed++; return false; }
        }
        // Nearby valuables are an extra veto, even if no structure registered them.
        for (int i = 0; i < Main.maxChests; i++)
        {
            var chest = Main.chest[i];
            if (chest != null && Math.Abs(chest.x - lot.X) < 48 &&
                chest.y >= rect.Top - 10 && chest.y < valuables) { stats.Chest++; return false; }
        }
        return true;
    }
    static void Raise(int k, Lot site, Profile[] cols)
    {
        int x = site.X, y = site.Y;
        var rect = Bounds(x, y);
        GenVars.structures.AddProtectedStructure(rect);
        ushort course = (ushort)Material(k), fresco = (ushort)ModContent.WallType<StrandFresco>();
        // Direct, single-cell writes, no terrain cutter, fluid runner, slopes
        // or forced object placement. We only frame new cells in the prescanned
        // core. The supports end before the FIRST existing tile, plant or wall.
        for (int dx = -OX; dx <= OX; dx++)
        {
            int xx = x + dx;
            for (int row = 0; row < Rows; row++)
            {
                char key = Plan[k][row][dx + OX];
                if (key == '.') continue;
                Tile t = Main.tile[xx, y + row - OY];
                if (key == '#') t.ResetToType(course);
                else if (key == '|') t.ResetToType(TileID.Rope);
                else t.WallType = fresco;
            }
            if (!Shaft(k, dx)) continue;
            var shaft = Support(xx, y, cols[xx]);
            GenVars.structures.AddProtectedStructure(shaft);
            for (int yy = shaft.Top; yy < shaft.Bottom; yy++)
            {
                var t = Main.tile[xx, yy];
                if (Math.Abs(dx) == 30) t.ResetToType(TileID.Rope);
                else t.WallType = fresco;
            }
        }
        for (int xx = x - OX; xx <= x + OX; xx++)
        {
            int end = Shaft(k, xx - x) ? cols[xx].Roof : y - OY + Rows;
            for (int yy = y - OY; yy < end; yy++)
            {
                Tile t = Main.tile[xx, yy];
                if (t.HasTile) WorldGen.TileFrame(xx, yy, true, true);
                if (yy < y - OY + Rows && t.WallType == fresco) WorldGen.SquareWallFrame(xx, yy);
            }
        }
        berths[k] = new Point(x, y);
    }

    public override void ModifyWorldGenTasks(List<GenPass> tasks, ref double totalWeight)
    {
        tasks.Add(new PassLegacy("Aftertides: Returning Strand", (progress, config) =>
        {
            progress.Message = Atlas.L("潮退了，旧路还在……", "Uncovering the old shore roads…");
            Array.Clear(berths); lights = 0; lookouts = open = 0;
            int width = Main.maxTilesX;
            int high = Math.Max(50, (int)(Main.worldSurface * .34));
            int low = Math.Min(Main.maxTilesY - 85, (int)Main.worldSurface + 49);
            if (Main.remixWorld || width < 900 || high + 40 >= low || GenVars.structures == null)
            {
                progress.Set(1); return;
            }
            var cols = new Profile[width];
            for (int x = 70; x < width - 70; x++) cols[x] = Read(x, high, low);
            int built = 0, step = 0;
            var reports = new Report[] { new(), new(), new(), new() };
            Profile[] below = null;
            bool west = Main.dungeonX > width / 2;
            foreach (int k in new[] { 4, 0, 1, 2, 3 })
            {
                progress.Set(step++ * .20f);
                bool TryRange(Profile[] profile, int start, int stop)
                {
                    var choices = new List<(Lot Point, int Mode)>();
                    for (int x = 112; x < width - 112; x++)
                    {
                        int space = int.MaxValue;
                        foreach (var p in berths) if (p != default) space = Math.Min(space, Math.Abs(p.X - x));
                        for (int mode = start; mode < stop; mode++)
                        {
                            var stats = reports[mode];
                            if (space < 106) { stats.Taken++; break; }
                            if (!Fits(x, profile, mode, stats, out int y, out int span, out int sand, out int ice)) continue;
                            int score = Prefer(k, x, span, sand, ice, west) + Math.Max(0, 245 - space) * 20 + mode * 370;
                            stats.Candidate++;
                            choices.Add((new Lot(x, y, score), mode));
                            break;
                        }
                    }
                    choices.Sort((a, b) => a.Point.Score != b.Point.Score ? a.Point.Score.CompareTo(b.Point.Score) : a.Point.X.CompareTo(b.Point.X));
                    foreach (var entry in choices)
                    {
                        var stats = reports[entry.Mode];
                        if (!ClearLot(k, entry.Point, profile, stats, start == 3)) continue;
                        Raise(k, entry.Point, profile); built++; stats.Built++;
                        return true;
                    }
                    return false;
                }
                if (TryRange(cols, 0, 3)) continue;
                // A cloud or floating building may hide an entirely separate
                // unoccupied strip of air above the mainland. Try that strip
                // only when the full-height survey found no legal site.
                if (below == null)
                {
                    below = new Profile[width];
                    int top = Math.Clamp((int)(Main.worldSurface * .62), high + 1, low - 22);
                    for (int x = 70; x < width - 70; x++) below[x] = Read(x, top, low);
                }
                TryRange(below, 3, 4);
            }
            for (int m = 0; m < reports.Length; m++) Mod.Logger.Info($"Strand survey layer {m}: {reports[m]}");
            Survey();
            Mod.Logger.Info($"Aftertides: {built}/{Count} Returning Strand sites in dry, unoccupied surface air. Missing sites use local passages.");
            progress.Set(1);
        }));
    }
}
