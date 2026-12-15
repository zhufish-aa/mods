using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.ID;
using Terraria.GameContent.Generation;
using Terraria.WorldBuilding;

namespace Aftertides;

public sealed partial class IsletPost
{
    // Top to bottom: a clinker hull, terraced reed beds, the rib cage of a
    // whale, a ring of small observatories. # is recoverable decorative tile,
    // o is a cloud inlay. Row 4 supports the station. A flat 43-tile central
    // walk lets a traveller reach all five expedition stops on foot. All
    // ledges, masts and gardens are outboard. No higher-tier ore.
    static readonly string[][] Plots =
    {
        new[] {
            "...####..............................................................",
            "..######.......................................................###...",
            "...######....................................................######..",
            "....#######...............................................########...",
            ".....############################################################....",
            "......##########################################################.....",
            ".......########################################################......",
            "........########.######.#######.######.######.#######.########.......",
            "..........#######.######.#####.########.######.#####.#######.........",
            "............##############################################...........",
            "...............########################################..............",
            "...................######.##################.######..................",
            "........................######################.......................",
            "............................#############............................",
            "................................#####................................",
        },
        new[] {
            ".....####........................................................###.",
            "...######.......................................................#####",
            "....######....................................................######.",
            "......######..............................................########...",
            "......###########################################################....",
            ".ooooo.###..##############################################ooo####....",
            "oooooo.##...#####..########..############...#######..#####ooo##......",
            ".oooo...#....###....#####oooo###########ooooo#####....###....oooooo..",
            ".............##.ooooo####ooooo####..###..ooo.##.......#....ooooooooo.",
            "..............#..ooo..##...ooo##.....##oo....#...............oooooo..",
            "......................#........#ooooo.#....................oo........",
            ".............................oooooooo.......oo.......................",
            "...............................ooo...................................",
        },
        new[] {
            "...###...........................................................###.",
            "..#####.........................................................#####",
            "...######.....................................................######.",
            ".....#####..................................................######...",
            "......###########################################################....",
            ".......#########################################################.....",
            "........#####...####...####...#########...####...####...#######......",
            "........###....###....###....###.....###....###....###....####.......",
            ".........###...###....###....###.....###....###....###...###.........",
            "...........###..###....###....###...###....###....###..###...........",
            ".............########...###....#######....###...########.............",
            ".................############...#####...############.................",
            ".......................#######################.......................",
            "...........................###############...........................",
            "...............................#######...............................",
            ".................................###.................................",
        },
        new[] {
            "..###...........................................................###..",
            ".#####.........................................................#####.",
            "..###...........................................................###..",
            ".........###.............................................###.........",
            ".........###################################################.........",
            "..........#####..#####..####.###########.####..#####..#####..........",
            "...###.....###....###...###..###########..###...###....###.....###...",
            "..#####.....#......#.....#....#########....#.....#......#.....#####..",
            "...###............###..........#######..........###............###...",
            "....#..............#............#####............#..............#....",
            ".......................###.......###.......###.......................",
            "......................#####.......#.......#####......................",
            ".......................###.................###.......................",
            "........................#........###........#........................",
            "................................#####................................",
            ".................................###.................................",
            "..................................#..................................",
        },
    };

    public override void ModifyWorldGenTasks(List<GenPass> tasks, ref double totalWeight)
    {
        // This pass is only installed during generation. The workbench recipes
        // are also available if all four plots fail (including special seeds).
        tasks.Add(new PassLegacy("Aftertides: Sky Post", (progress, config) =>
        {
            progress.Message = Atlas.L("把信交给燕子……", "Entrusting the letters to the swallows…");
            int span = Main.maxTilesX - 500, built = 0;
            int low = Math.Max(82, (int)(Main.worldSurface * .42));
            int high = Math.Min(Main.maxTilesY - 70, (int)(Main.worldSurface * .80));
            if (span < 720 || high <= low || GenVars.structures == null)
            {
                progress.Set(1);
                return;
            }
            var rand = WorldGen.genRand;
            var order = new[] { 0, 1, 2, 3 };
            for (int i = 3; i > 0; i--)
            {
                int k = rand.Next(i + 1);
                (order[i], order[k]) = (order[k], order[i]);
            }
            for (int band = 0; band < 4; band++)
            {
                progress.Set(band * .25f);
                int shore = order[band];
                for (int attempt = 0; attempt < 104; attempt++)
                {
                    int start = 250 + band * span / 4 + 35, end = 250 + (band + 1) * span / 4 - 35;
                    int cx = attempt < 72 ? rand.Next(start, end) : rand.Next(250, Main.maxTilesX - 250);
                    int baseY = rand.Next(low, high);
                    if (Math.Abs(cx - Main.spawnTileX) < 240) continue;
                    bool crowded = false;
                    foreach (var p in addresses)
                        if (p != default && Math.Abs(p.X + 4 - cx) < 170) { crowded = true; break; }
                    if (crowded) continue;

                    var lot = new Rectangle(cx - 40, baseY - 24, 81, 47);
                    if (!Empty(lot)) continue;
                    GenVars.structures.AddProtectedStructure(lot);
                    if (Build(cx, baseY, shore)) built++;
                    else Mod.Logger.Warn("Sky Post: station could not be placed. Its workbench recipe is still available.");
                    break;
                }
            }
            Mod.Logger.Info($"Aftertides: {built}/4 Sky Post stations in verified empty sky.");
            progress.Set(1);
        }));
    }

    static bool Empty(Rectangle lot)
    {
        if (!WorldGen.InWorld(lot.Left, lot.Top, 40) ||
            !WorldGen.InWorld(lot.Right, lot.Bottom, 40) || !GenVars.structures.CanPlace(lot)) return false;
        for (int i = lot.Left; i < lot.Right; i++)
            for (int j = lot.Top; j < lot.Bottom; j++)
            {
                var t = Main.tile[i, j];
                if (t.HasTile || t.WallType != 0 || t.LiquidAmount != 0 || t.HasActuator || t.IsActuated ||
                    t.RedWire || t.BlueWire || t.GreenWire || t.YellowWire ||
                    t.TileColor != 0 || t.WallColor != 0 || t.IsTileInvisible || t.IsWallInvisible ||
                    t.IsTileFullbright || t.IsWallFullbright) return false;
            }
        return true;
    }

    static bool Build(int cx, int baseY, int shore)
    {
        string[] plot = Plots[shore];
        int block = Masonry(shore);
        for (int row = 0; row < plot.Length; row++)
        {
            string line = plot[row];
            for (int x = 0; x < line.Length; x++)
            {
                if (line[x] == '.') continue;
                int xx = cx + x - line.Length / 2;
                var cell = Main.tile[xx, baseY - 4 + row];
                if (cell.HasTile) return false;
                cell.ResetToType((ushort)(line[x] == '#' ? block : TileID.Cloud));
            }
        }
        // Frame only our laid blocks. Empty() already checked a six-tile halo.
        int half = plot[0].Length / 2;
        for (int x = cx - half; x <= cx + half; x++)
            for (int y = baseY - 4; y < baseY - 4 + plot.Length; y++)
                if (Main.tile[x, y].HasTile) WorldGen.SquareTileFrame(x, y, true);

        var o = new Point(cx - W / 2, baseY - H);
        WorldGen.PlaceObject(cx, baseY - 1, Station(shore), true);
        if (!Intact(o, shore, true)) return false;
        addresses[shore] = o;
        return true;
    }
}
