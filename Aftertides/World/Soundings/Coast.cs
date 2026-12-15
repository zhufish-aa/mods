using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.Generation;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.WorldBuilding;

namespace Aftertides;

public sealed partial class KarstWorld
{
    // A pass at the end sees finished cabins, loot, traps, temples, the dungeon,
    // the shimmer lake and both other Aftertides features. Never run this on load.
    public override void ModifyWorldGenTasks(List<GenPass> tasks, ref double totalWeight)
    {
        tasks.Add(new PassLegacy("Aftertides: Breathing Karst", (progress, config) =>
        {
            progress.Message = Atlas.L("在贝灰岩里听海……", "Listening for the sea inside the marl…");
            if (GenVars.structures != null && !Main.remixWorld && Main.maxTilesX >= 2800 &&
                Main.maxTilesY >= 840 && !Present)
            {
                bool firstRight = Main.dungeonX > 0 ? Main.dungeonX < Main.maxTilesX / 2 : WorldGen.genRand.Next(2) == 0;
                var sites = new[] { new Coast(firstRight), new Coast(!firstRight) };
                // Prefer a continuous coast-to-cavern rope on either shore. If a
                // surface cut would hit a tree, shrine or water, cap the wellhead
                // below it instead. The lead gives the exact buried mouth position.
                foreach (bool buried in new[] { false, true })
                {
                    foreach (var site in sites)
                    {
                        if (site.Find(buried)) break;
                        progress.Set((buried ? .50f : 0f) + (site == sites[0] ? .20f : .43f));
                    }
                    if (Present) break;
                }
                // Some shores have no safe dry landing (snow, jungle or a
                // coast-wide protected ruin). Do not delete one to make
                // room. Seek a buried inland well over pristine marl.
                if(!Present)foreach(var site in sites)if(site.FindBuriedBasin())break;
                if(!Present)foreach(var site in sites)if(site.FindLittoralPocket())break;
                foreach (var site in sites) Mod.Logger.Info(site.Stats());
                if (Present) Mod.Logger.Info($"Breathing Karst: roof {root}, mouth {Entrance}; reverse {flipped}, buried {Buried}.");
                else Mod.Logger.Info("Breathing Karst: no safe coast; no tiles changed. Work bench stations remain available.");
            }
            progress.Set(1);
        }));
    }

    // Positive list by design: no cabins, chests, track, traps, dungeons, living
    // wood, marble, granite, spider walls, ice, evil, jungle or unknown mod tiles.
    static bool[] Geology()
    {
        var allowed = new bool[TileLoader.TileCount];
        int[] list = {
            // Isolated mud lenses also occur in plain coastal rock. Jungle
            // grass, jungle walls, beehives, mushroom tiles and protected
            // structures remain excluded. Bare cobweb is not a spider cave.
            TileID.Dirt, TileID.Stone, TileID.Mud, TileID.Sand, TileID.Silt, TileID.HardenedSand,
            TileID.Cobweb, TileID.Seaweed, TileID.Coral, TileID.BeachPiles, TileID.DyePlants,
            TileID.ImmatureHerbs, TileID.MatureHerbs, TileID.BloomingHerbs,
            TileID.Sapphire, TileID.Ruby, TileID.Emerald, TileID.Topaz, TileID.Amethyst, TileID.Diamond,
            TileID.Sandstone, TileID.ClayBlock, TileID.Grass, TileID.Plants, TileID.Plants2,
            TileID.Copper, TileID.Tin, TileID.Iron, TileID.Lead, TileID.Silver, TileID.Tungsten,
            TileID.Gold, TileID.Platinum, TileID.BlueMoss, TileID.BrownMoss, TileID.RedMoss,
            TileID.PurpleMoss, TileID.GreenMoss, TileID.LongMoss, TileID.Stalactite,
            TileID.SmallPiles, TileID.LargePiles, TileID.LargePiles2, TileID.Vines,
            TileID.ShellPile, TileID.SeaOats, TileID.SandDrip, TileID.WaterDrip
        };
        foreach (int type in list) allowed[type] = true;
        return allowed;
    }

    static bool Rock(Tile t, bool[] types)
    {
        if (t.HasTile && (t.TileType >= types.Length || !types[t.TileType])) return false;
        if (t.RedWire || t.BlueWire || t.GreenWire || t.YellowWire || t.HasActuator || t.IsActuated ||
            t.TileColor != 0 || t.WallColor != 0 || t.IsTileInvisible || t.IsWallInvisible ||
            t.IsTileFullbright || t.IsWallFullbright ||
            t.LiquidAmount > 0 && t.LiquidType != LiquidID.Water) return false;
        return t.WallType is 0 or WallID.DirtUnsafe or WallID.DirtUnsafe1 or WallID.DirtUnsafe2 or
            WallID.DirtUnsafe3 or WallID.DirtUnsafe4 or WallID.GrassUnsafe or WallID.FlowerUnsafe or
            WallID.CaveUnsafe or WallID.Cave2Unsafe or WallID.Cave3Unsafe or WallID.Cave4Unsafe or
            WallID.Cave5Unsafe or WallID.Cave6Unsafe or WallID.Cave7Unsafe or WallID.Cave8Unsafe or
            WallID.RocksUnsafe1 or WallID.RocksUnsafe2 or WallID.RocksUnsafe3 or WallID.RocksUnsafe4 or
            WallID.CaveWall or WallID.CaveWall2 or WallID.HardenedSand or WallID.Sandstone;
    }

    sealed class Coast
    {
        const int Shore = 940, Margin = 44;
        readonly int Range;
        readonly bool right;
        readonly int low, high, start;
        readonly bool[] types = Geology();
        readonly int[,] blocked;
        readonly List<Point> beaches = new();
        int tried, dungeon, blockedRock, protectedLot, noLand, dogleg, throatBlock, wetStart, viable, rich, relocated;
        public string Stats() =>
            $"Karst survey {(right ? "east" : "west")}: y={low}..{high}, dry={beaches.Count}, tested={tried}, " +
            $"dungeon={dungeon}, geology={blockedRock}, protected={protectedLot}, suitable={viable}, " +
            $"outOfReach={noLand}, elbow={dogleg}, shaft={throatBlock}, wetRoof={wetStart}, noOreRoom={rich}, oresKept={relocated}";
        // A summed-area table of prohibited cells keeps rejected candidates O(1).
        // For live candidates we also ask the vanilla protected structure map.
        public Coast(bool reverse)
        {
            right = reverse;
            // Compact worlds can have an entire coast locked by a dungeon, jungle or
            // continuous track. Inspect the inland half as well, never cut an exception
            // into the allow-list. Do not search directly below the spawn plateau.
            Range=Main.maxTilesX<=4600?Math.Max(Shore,Main.maxTilesX/2-154):Shore;
            start = right ? Main.maxTilesX - Range : 0;
            low = Math.Max(40, (int)Main.worldSurface / 2 - 60);
            high = Math.Min(Main.maxTilesY - 210, (int)Main.worldSurface + 395);
            if (GenVars.lavaLine > Main.worldSurface + KarstPlan.H + 42)
                high = Math.Min(high, GenVars.lavaLine - 9);
            high = Math.Max(high, low + 1);
            blocked = new int[Range + 1, high - low + 1];
            for (int i = 0; i < Range; i++)
            {
                int count = 0;
                for (int j = low; j < high; j++)
                {
                    if (!Rock(Main.tile[start + i, j], types)) count++;
                    blocked[i + 1, j + 1 - low] = count + blocked[i, j + 1 - low];
                }
            }
            for (int edge = 95; edge < 595; edge++)
            {
                int x = right ? Main.maxTilesX - edge - 1 : edge;
                if (Math.Abs(x - Main.dungeonX) < 52) continue;
                for (int y = Math.Max(low + 10, (int)(Main.worldSurface * .59)); y < Math.Min(high - 28, (int)Main.worldSurface + 17); y++)
                {
                    var t = Main.tile[x, y];
                    if (t.LiquidAmount > 0) break;
                    if (!t.HasUnactuatedTile || !Main.tileSolid[t.TileType]) continue;
                    if (t.TileType is TileID.Sand or TileID.HardenedSand or TileID.Dirt or TileID.Grass or TileID.Stone)
                        if (Dry(x, y)) beaches.Add(new Point(x, y));
                    break;
                }
            }
        }

        bool Dry(int x, int y)
        {
            // No liquid inlet, overhanging sand or hidden spring at the lip.
            for (int i = x - 5; i <= x + 5; i++)
            {
                bool support = false;
                for (int j = y - 5; j <= y + 5; j++)
                {
                    var t = Main.tile[i, j];
                    if (t.LiquidAmount > 0 || !Rock(t, types)) return false;
                    if (t.HasUnactuatedTile && Main.tileSolid[t.TileType])
                    {
                        if (j < y - 1) return false;
                        if (j <= y + 1) support = true;
                    }
                }
                if (!support) return false;
            }
            return true;
        }

        bool Clear(Rectangle r, int pad)
        {
            int l = r.Left - pad - start, e = r.Right + pad - start;
            int t = r.Top - pad - low, b = r.Bottom + pad - low;
            if (l < 0 || e >= Range || t < 0 || b >= high - low ||
                !WorldGen.InWorld(r.Left, r.Top, Margin) || !WorldGen.InWorld(r.Right, r.Bottom, Margin)) return false;
            return blocked[e, b] + blocked[l, t] == blocked[e, t] + blocked[l, b];
        }

        bool Free(Rectangle r, int pad = 3) =>
            Clear(r, pad) && GenVars.structures.CanPlace(r, types, pad);

        // Test only areas actually written (plus halos). A cabin in one corner of
        // the bounding box does not have to be removed to fit a scalloped crown.
        static readonly Rectangle[] strips = Strips();
        static Rectangle[] Strips()
        {
            var result = new List<Rectangle>();
            for (int y = 0; y < KarstPlan.H; y += 5)
            {
                int h = Math.Min(5, KarstPlan.H - y);
                bool Used(int x)
                {
                    if (x >= KarstPlan.W) return false;
                    for (int k = 0; k < h; k++)
                        if (KarstPlan.At(x, y + k) != ' ') return true;
                    return false;
                }
                for (int x = 0; x < KarstPlan.W;)
                {
                    if (!Used(x)) { x++; continue; }
                    int left = x;
                    while (Used(x)) x++;
                    result.Add(new Rectangle(left, y, x - left, h));
                }
            }
            return result.ToArray();
        }

        bool Suitable(Rectangle lot)
        {
            tried++;
            if (Math.Abs(lot.Center.X - Main.dungeonX) < KarstPlan.W / 2 + 48) { dungeon++; return false; }
            if (Free(lot, 4)) return true;
            Rectangle Strip(Rectangle s) => new(lot.X + (right ? KarstPlan.W - s.Right : s.Left),
                lot.Y + s.Top, s.Width, s.Height);
            foreach (var s in strips) if (!Clear(Strip(s), 3)) { blockedRock++; return false; }
            foreach (var s in strips) if (!GenVars.structures.CanPlace(Strip(s), types, 3)) { protectedLot++; return false; }
            return true;
        }

        public bool FindBuriedBasin()
        {
            // The full-width entrance still has a platform and a rope.
            // Require a clean approach including five blocks above the cap,
            // not just a rectangle that fits inside the world.
            int last=high-KarstPlan.H-7;
            for(int band=0;band<(Range>Shore?3:2);band++)
            for(int top=(int)Main.worldSurface+21;top<=last;top+=(band==2?2:3))
            for(int edge=band switch {0=>54,1=>409,_=>Shore-KarstPlan.W-6};
                edge<(band switch {0=>409,1=>Shore-KarstPlan.W-6,_=>Range-KarstPlan.W-6});edge+=(band==2?2:3))
            {
                int left=right?Main.maxTilesX-edge-KarstPlan.W:edge;
                int inlet=left+(right?KarstPlan.W-1-KarstPlan.Mouth:KarstPlan.Mouth);
                if(band==2&&Math.Abs(left+KarstPlan.W/2-Main.spawnTileX)<KarstPlan.W/2+156)continue;
                var crown=new Rectangle(inlet-3,top-18,7,18);
                if(!Free(crown))continue;
                bool wet=false;
                for(int x=inlet-2;x<=inlet+2&&!wet;x++)
                for(int y=top-18;y<=top-10;y++){
                    var tile=Main.tile[x,y];
                    if(tile.LiquidAmount>0||tile.HasTile&&(tile.TileType is TileID.Sand or TileID.Silt)){
                        wet=true;break;
                    }
                }
                if(wet)continue;
                var lot=new Rectangle(left,top,KarstPlan.W,KarstPlan.H);
                if(!Suitable(lot))continue;
                viable++;
                if(!Build(new Point(left,top),new Point(inlet,top-10),right,true,out relocated)){
                    rich++;continue;
                }
                GenVars.structures.AddProtectedStructure(lot,3);
                GenVars.structures.AddProtectedStructure(crown,3);
                return true;
            }
            return false;
        }

        // Vanilla's worldSurface is a global depth cut rather than local
        // ground level. Some coasts already have 80 solid tiles above it.
        // A dry, locally buried roof is eligible; a cleared sky/ocean is not.
        public bool FindLittoralPocket()
        {
            int bottom=Math.Min(high-KarstPlan.H-7,(int)Main.worldSurface+20);
            int limit=Math.Max(low+25,(int)(Main.worldSurface*.62));
            for(int top=bottom;top>=limit;top-=2)
            for(int edge=54;edge<610;edge+=2){
                int left=right?Main.maxTilesX-edge-KarstPlan.W:edge;
                int inlet=left+(right?KarstPlan.W-1-KarstPlan.Mouth:KarstPlan.Mouth);
                var crown=new Rectangle(inlet-3,top-18,7,18);
                if(!Free(crown))continue;
                var lot=new Rectangle(left,top,KarstPlan.W,KarstPlan.H);
                if(!Suitable(lot))continue;
                int good=0,wet=0,rock=0,cells=0;
                for(int col=0;col<KarstPlan.W;col+=4){
                    bool solid=false;
                    for(int row=0;row<KarstPlan.H;row+=3){
                        if(KarstPlan.At(col,row)==' ')continue;
                        cells++;
                        var tile=Main.tile[right?lot.Right-1-col:left+col,top+row];
                        if(tile.HasUnactuatedTile&&Main.tileSolid[tile.TileType]){solid=true;rock++;}
                        if(tile.LiquidAmount>0)wet++;
                    }
                    if(solid)good++;
                }
                if(good<38||rock*100<cells*59||wet*100>cells*12)continue;
                bool safe=true;
                for(int x=inlet-2;x<=inlet+2&&safe;x++)
                for(int y=top-18;y<=top-10;y++){
                    var tile=Main.tile[x,y];
                    if(tile.LiquidAmount>0||tile.HasTile&&(tile.TileType is TileID.Sand or TileID.Silt)){
                        safe=false;break;
                    }
                }
                if(!safe)continue;
                // No direct path out into an ocean or floating roof.
                int seals=0;
                for(int depth=top-12;depth>=Math.Max(top-46,low+2);depth--){
                    var tile=Main.tile[inlet,depth];
                    if(tile.LiquidAmount>0)break;
                    if(tile.HasUnactuatedTile&&Main.tileSolid[tile.TileType])seals++;
                }
                if(seals<4)continue;
                viable++;
                if(!Build(new Point(left,top),new Point(inlet,top-10),right,true,out relocated)){
                    rich++;continue;
                }
                GenVars.structures.AddProtectedStructure(lot,3);
                GenVars.structures.AddProtectedStructure(crown,3);
                return true;
            }
            return false;
        }

        public bool Find(bool buried)
        {
            if (beaches.Count == 0) return false;
            int topMin = (int)Main.worldSurface + 4;
            int topMax = high - KarstPlan.H - 7;
            // First below the dry tideline, then in the next seam towards land.
            int phase = WorldGen.genRand.Next(3);
            for (int band = 0; band < 2; band++)
            for (int top = topMin + phase; top <= topMax; top += 4)
            for (int edge = (band == 0 ? 54 : 234) + phase; edge < (band == 0 ? 234 : 410); edge += 4)
            {
                int left = right ? Main.maxTilesX - edge - KarstPlan.W : edge;
                int inlet = left + (right ? KarstPlan.W - 1 - KarstPlan.Mouth : KarstPlan.Mouth);
                var lot = new Rectangle(left, top, KarstPlan.W, KarstPlan.H);
                if (!Suitable(lot)) continue;
                viable++;
                beaches.Sort((p, q) => Math.Abs(p.X - inlet).CompareTo(Math.Abs(q.X - inlet)));
                foreach (var beach in beaches)
                {
                    if (Math.Abs(beach.X - inlet) > 155) { noLand++; break; }
                    int floor = buried ? top - 10 : beach.Y;
                    if (top - floor < 10 || top - floor > 310) continue;
                    int width = Math.Abs(beach.X - inlet) + 7;
                    var elbow = new Rectangle(Math.Min(beach.X, inlet) - 3, top - 10, width, 10);
                    var throat = new Rectangle(beach.X - 3, floor - 4, 7, top - floor - 3);
                    if (!Free(elbow)) { dogleg++; continue; }
                    if (!Free(throat)) { throatBlock++; continue; }
                    if (buried)
                    {
                        // Don't ask the player to dig straight through a building,
                        // trap, special biome or body of water for the final yards.
                        var trace = new Rectangle(beach.X - 1, beach.Y - 3, 3, floor - beach.Y + 3);
                        if (trace.Height <= 0 || !Free(trace, 1)) continue;
                        bool wet = false;
                        for (int y = beach.Y; y < floor; y++)
                            if (Main.tile[beach.X, y].LiquidAmount > 0) { wet = true; break; }
                        if (wet) { wetStart++; continue; }
                    }
                    if (!Build(new Point(lot.X, lot.Y), new Point(beach.X, floor), right, buried, out relocated))
                    { rich++; continue; }
                    GenVars.structures.AddProtectedStructure(lot, 3);
                    GenVars.structures.AddProtectedStructure(elbow, 3);
                    GenVars.structures.AddProtectedStructure(throat, 3);
                    return true;
                }
            }
            return false;
        }
    }

    static bool Deposit(ushort id) => id is TileID.Sapphire or TileID.Ruby or TileID.Emerald or
        TileID.Topaz or TileID.Amethyst or TileID.Diamond or TileID.Copper or TileID.Tin or TileID.Iron or
        TileID.Lead or TileID.Silver or TileID.Tungsten or TileID.Gold or TileID.Platinum;

    // Compute the entire write-set and a one-for-one home for every displaced
    // vein before changing a single cell. Crystal hearts, chests and pots are
    // never part of the allow-list, even on the fallback path.
    static bool Build(Point corner, Point shore, bool reverse, bool underground, out int ores)
    {
        int MapX(int x) => corner.X + (reverse ? KarstPlan.W - 1 - x : x);
        int top = corner.Y, inlet = MapX(KarstPlan.Mouth);
        int wall = ModContent.WallType<BrineLace>();
        int shell = ModContent.TileType<MarlBed>(), rootstone = ModContent.TileType<RootBed>();
        int fossil = ModContent.TileType<FluteBed>(), fired = ModContent.TileType<ClinkerBed>();
        int gem = ModContent.TileType<BreathingSeam>();
        var jobs = new List<(Point at, char kind, bool backing)>(19500);
        var deposits = new List<(Point at, ushort id)>();
        var sockets = new List<Point>(1100);
        void Write(int x, int y, char c, bool backing = true)
        {
            var at = new Point(x, y);
            var existing = Main.tile[x, y];
            if (existing.HasTile && Deposit(existing.TileType)) deposits.Add((at, existing.TileType));
            jobs.Add((at, c, backing));
        }
        void Place(int x, int y, char c, bool backing)
        {
            var t = Main.tile[x, y];
            t.ClearEverything();
            if (c == '~') { t.LiquidType = LiquidID.Water; t.LiquidAmount = 255; }
            else if (c != '.')
            {
                int type = c switch
                {
                    '=' => TileID.Platforms, ':' => TileID.Rope, 'r' => rootstone,
                    'k' => fired, 'p' => fossil, 'o' => gem, _ => shell
                };
                t.ResetToType((ushort)type);
                if (c == '=') t.TileFrameX = t.TileFrameY = 0;
            }
            if (backing) t.WallType = (ushort)wall;

        }

        for (int y = 0; y < KarstPlan.H; y++)
        for (int x = 0; x < KarstPlan.W; x++)
        {
            char c = KarstPlan.At(x, y);
            if (c == ' ') continue;
            var p = new Point(MapX(x), top + y);
            Write(p.X, p.Y, c);
            if (c is not ('#' or 'r' or 'k' or 'p')) continue;
            bool inside = true;
            for (int di = -1; di <= 1; di++)
            for (int dj = -1; dj <= 1; dj++)
                if (KarstPlan.At(x + di, y + dj) is not ('#' or 'r' or 'k' or 'p' or 'o'))
                    inside = false;
            if (inside) sockets.Add(p);
        }
        // A covered drift turns under the beach if the landfall is offset.
        int l = Math.Min(inlet, shore.X) - 3, r = Math.Max(inlet, shore.X) + 3;
        for (int y = top - 10; y < top; y++)
        for (int x = l; x <= r; x++)
        {
            bool up = Math.Abs(x - shore.X) <= 2 && !underground;
            bool down = Math.Abs(x - inlet) <= 2;
            bool block = x == l || x == r || (y == top - 10 && !up) || (y >= top - 2 && !down);
            char c = block ? ((x + y) % 13 == 0 ? 'o' : '#') : '.';
            if (!block && (x == inlet || x == shore.X)) c = ':';
            if (!block && y == top - 2 && down && x != inlet) c = '=';
            Write(x, y, c);
        }
        if (!underground)
        {
            for (int y = shore.Y - 1; y < top - 10; y++)
            for (int x = shore.X - 3; x <= shore.X + 3; x++)
            {
                int d = Math.Abs(x - shore.X), h = y - shore.Y;
                char c = d == 3 ? (h % 11 == 0 ? 'o' : '#') :
                    d == 0 ? ':' : h > 0 && h % 11 == 0 ? '=' : '.';
                if (h < 0 && d == 3) continue;
                Write(x, y, c, h >= 1);
            }
        }
        ores = deposits.Count;
        if (ores > sockets.Count) return false;
        root = corner; flipped = reverse; Buried = underground;
        Entrance = new Point(shore.X, underground ? top - 8 : shore.Y - 1);
        foreach (var task in jobs)
            Place(task.at.X, task.at.Y, task.kind, task.backing);
        foreach (var vein in deposits)
        {
            int best = 0, dist = int.MaxValue;
            for (int k = 0; k < sockets.Count; k++)
            {
                int dx = sockets[k].X - vein.at.X, dy = sockets[k].Y - vein.at.Y;
                int cost = dx * dx + dy * dy;
                if (cost < dist) { dist = cost; best = k; }
            }
            var pocket = sockets[best];
            sockets[best] = sockets[^1]; sockets.RemoveAt(sockets.Count - 1);
            var t = Main.tile[pocket.X, pocket.Y];
            t.ResetToType(vein.id); t.WallType = (ushort)wall;
        }
        foreach (var task in jobs)
        {
            var p = task.at;
            if (Main.tile[p.X, p.Y].HasTile) WorldGen.TileFrame(p.X, p.Y, true, true);
            if ((p.X & 1) == 0 && (p.Y & 1) == 0) WorldGen.SquareWallFrame(p.X, p.Y);
        }
        // All thirty-six furniture cells are written only after both the
        // structure scan and the compiled plan's 3x4 support tests have passed.
        for (int index = 0; index < 3; index++)
        {
            var foot = Pump(index);
            for (int row = 0; row < 4; row++)
            for (int col = 0; col < 3; col++)
            {
                var t = Main.tile[foot.X - 1 + col, foot.Y - 4 + row];
                t.ResetToType((ushort)StationType(index));
                t.WallType = (ushort)wall;
                t.TileFrameX = (short)(18 * col);
                t.TileFrameY = (short)(18 * row);
            }
        }
        return true;
    }
}
