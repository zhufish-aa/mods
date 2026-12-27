using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.WorldBuilding;
using Terraria.GameContent.Generation;
using static Aftertides.Atlas;

namespace Aftertides;

// Positions mark the TOP EDGE OF THE SUPPORT, never a player or furniture
// coordinate. Moving the mechanisms does not move the original gallery.
public sealed partial class Cloudbank : ModSystem
{
    internal const int Columns = 9, Rows = 10;
    static readonly Point[] berths = new Point[5];
    internal static readonly int[] Routes = { 9, 6, 10, 16, 18 };
    public static Point Anchor => berths[0];
    public static Point Natural { get; private set; }
    public static Point Berth(int k) => (uint)k < 5 ? berths[k] : default;
    public static bool Returned { get; private set; }
    public static bool Restored { get; private set; }
    internal static Vector2 Pier(Point d) => new Vector2(d.X * 16 + 8, d.Y * 16);
    internal static bool Inside(Point p) => p != default && WorldGen.InWorld(p.X, p.Y, 25);
    static bool ValidSite(Point p) => p != default && WorldGen.InWorld(p.X, p.Y, 38)
        && WorldGen.InWorld(p.X + CloudbankPlan.Width, p.Y + CloudbankPlan.Height, 38);
    public static string Title(int k) => k switch {
        0 => L("西帆渡", "Sail Quay"), 1 => L("翻水楼", "The Reversing Mill"),
        2 => L("下镜井", "Under-Mirror Well"), 3 => L("问星台", "Star Terrace"),
        4 => L("东衡坊", "East Weighhouse"), _ => L("悬河埠", "Hanging River")
    };
    internal static int Machine(int k) => k switch {
        0 => ModContent.TileType<SailLanding>(), 1 => ModContent.TileType<CrownMill>(),
        2 => ModContent.TileType<MirrorCistern>(), 3 => ModContent.TileType<StarGlass>(),
        4 => ModContent.TileType<BalanceCrane>(), _ => -1
    };
    public static bool Intact(Point d, int k, bool active)
    {
        if (!Inside(d) || (uint)k >= 5) return false;
        int type = Machine(k);
        for (int y = 0; y < Rows; y++) for (int x = 0; x < Columns; x++)
        {
            Tile t = Main.tile[d.X - 4 + x, d.Y - Rows + y];
            if (!t.HasTile || t.TileType != type || (active && t.IsActuated)
                || t.TileFrameX != x * 18 || t.TileFrameY != y * 18) return false;
        }
        return true;
    }

    // Server verifies the machines; joining clients need only the synchronized
    // coordinates, even if the destination section has not streamed in yet.
    public static bool Destination(int route, out Vector2 standing)
    {
        standing = default;
        int k = Array.IndexOf(Routes, route);
        Point d = Berth(k);
        if (!Inside(d) || (Main.netMode != NetmodeID.MultiplayerClient && !Intact(d, k, true))) return false;
        standing = Pier(d) - new Vector2(0, 21);
        return true;
    }
    internal static string Bearing(int k, Player player)
    {
        Point d = Berth(k);
        if (d == default) return Title(k) + L(" · 未接通", " · disconnected");
        int x = d.X - (int)(player.Center.X / 16), y = d.Y - (int)(player.Bottom.Y / 16);
        string h = x == 0 ? "" : (x > 0 ? L("东", "E ") : L("西", "W ")) + Math.Abs(x);
        string v = y == 0 ? "" : (y > 0 ? L("下", "Down ") : L("上", "Up ")) + Math.Abs(y);
        if (Math.Abs(x) + Math.Abs(y) < 6) return Title(k) + L(" · 已抵达", " · here");
        return Title(k) + " · " + h + (h != "" && v != "" ? "  " : "") + v;
    }
    public static string Hint(int route, Player player)
    {
        int k = Array.IndexOf(Routes, route);
        if (k < 0) return "";
        if (Berth(k) == default)
            return Title(-1) + " · " + Title(k) + L("未接通，工作台可重建。", " offline; rebuild at a work bench.");
        return Title(-1) + " · " + Bearing(k, player);
    }
    public override void ClearWorld()
    {
        Array.Clear(berths);
        Natural = default; Restored = Returned = false;
        visitorClock = revision = 0;
    }
    public override void SaveWorldData(TagCompound tag)
    {
        var data = new List<int>(12) { Natural.X, Natural.Y };
        foreach (Point p in berths) { data.Add(p.X); data.Add(p.Y); }
        tag["river.1"] = data;
        tag["run"] = Restored ? (Returned ? 2 : 1) : 0;
    }
    public override void LoadWorldData(TagCompound tag)
    {
        ClearWorld();
        int legacy = tag.GetInt("run");
        Restored = legacy > 0; Returned = legacy > 1;
        var data = tag.GetList<int>("river.1");
        if (data.Count != 12) return;
        var site = new Point(data[0], data[1]);
        if (ValidSite(site)) Natural = site;
        for (int k = 0; k < 5; k++)
        {
            var d = new Point(data[2 + 2*k], data[3 + 2*k]);
            if (Intact(d, k, false)) berths[k] = d;
        }
    }
    public override void NetSend(BinaryWriter w)
    {
        w.Write((byte)(Restored ? (Returned ? 2 : 1) : 0));
        w.Write((ushort)Natural.X); w.Write((ushort)Natural.Y);
        foreach (var d in berths) { w.Write((ushort)d.X); w.Write((ushort)d.Y); }
    }
    public override void NetReceive(BinaryReader r)
    {
        int run = r.ReadByte();
        Restored = run > 0; Returned = run > 1;
        var site = new Point(r.ReadUInt16(), r.ReadUInt16());
        Natural = ValidSite(site) ? site : default;
        for (int k = 0; k < 5; k++)
        {
            var d = new Point(r.ReadUInt16(), r.ReadUInt16());
            berths[k] = Inside(d) ? d : default;
        }
    }
    static void Sync()
    {
        if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.WorldData);
    }
    internal static void Unlink(Point d, int k)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || d != Berth(k)) return;
        berths[k] = default; revision++;
        Sync();
    }
    internal static bool InCity(Vector2 center)
    {
        int x = (int)(center.X / 16), y = (int)(center.Y / 16);
        if (Natural != default && x >= Natural.X - 10 && x < Natural.X + CloudbankPlan.Width + 10 &&
            y >= Natural.Y - 10 && y < Natural.Y + CloudbankPlan.Height + 10) return true;
        foreach (Point p in berths)
            if (p != default && Math.Abs(p.X - x) <= 46 && Math.Abs(p.Y - y) <= 35) return true;
        return false;
    }
    internal static bool Visiting(Player p) => p != null && InCity(p.Center);
    
    // New worlds only. If all sites are occupied, a crafted set provides the
    // exact same two journeys. Never squeeze a structure into a smaller gap.
    public override void ModifyWorldGenTasks(List<GenPass> tasks,ref double totalWeight)
    {
        // The river uses the widest uninterrupted sky span. Place it before
        // the four posts and small drift reefs, not through their empty margins.
        var river=new PassLegacy("Aftertides: Hanging River",(progress,config)=>{
            progress.Message=L("让河流记起星空……","Carrying the river up to the stars…");
            ReserveRiver();progress.Set(1);
        });
        int first=tasks.FindIndex(pass=>pass.Name=="Aftertides: Sky Post"||pass.Name=="Aftertides: Drift Reefs");
        if(first<0)tasks.Add(river);else tasks.Insert(first,river);
    }
    void ReserveRiver()
    {
        const int w = CloudbankPlan.Width, h = CloudbankPlan.Height;
        int low = 53, high = Math.Min((int)(Main.worldSurface * .9) - h, Main.maxTilesY - h - 65);
        int left = 225, right = Main.maxTilesX - w - 225;
        if (GenVars.structures == null || high < low || right < left || Natural != default) return;
        // Keep the vanilla terrain, Karst and Downsea streams independent of
        // how many empty-sky samples the river happened to need.
        var random = new Terraria.Utilities.UnifiedRandom(Main.maxTilesX*17 + Main.dungeonX*13 + Main.spawnTileY);
        int count = 0;
        for (int attempt = 0; attempt < 100; attempt++)
            if (Try(random.Next(left, right + 1), random.Next(low, high + 1))) return;
        for (int y = low; y <= high; y += 9)
            for (int x = left + (y % 13); x <= right; x += 19)
                if (Try(x, y)) return;
        for (int y = low; y <= high; y += 4)
            for (int x = 80; x <= Main.maxTilesX - 80 - w; x += 4)
                if (Try(x, y)) return;
        Mod.Logger.Info($"Hanging River: no untouched {w}x{h} sky lot in {count} trials; workbench route available.");
        bool Try(int x, int y)
        {
            var lot = new Rectangle(x - 10, y - 10, w + 20, h + 20);
            if (Math.Abs(x + w / 2 - Main.spawnTileX) < 300) return false;
            count++;
            foreach (var reef in ReefWorld.Survey)
                if (Math.Abs(reef.X - (x + w / 2)) <= w / 2 + 64 && Math.Abs(reef.Y - (y + h / 2)) <= h / 2 + 55) return false;
            for (int k = 0; k < 4; k++)
            {
                var post = IsletPost.Origin(k);
                if (post != default && Math.Abs(post.X + 4 - (x + w / 2)) <= w / 2 + 48
                    && Math.Abs(post.Y + 4 - (y + h / 2)) <= h / 2 + 39) return false;
            }
            if (!Empty(lot)) return false;
            GenVars.structures.AddProtectedStructure(lot);
            Build(new Point(x,y));
            Mod.Logger.Info($"Hanging River: unoccupied {w}x{h} lot ({x}, {y}); candidate {count}.");
            return true;
        }
    }
    static bool Empty(Rectangle r)
    {
        if (!WorldGen.InWorld(r.Left, r.Top, 40) || !WorldGen.InWorld(r.Right, r.Bottom, 40)
            || !GenVars.structures.CanPlace(r)) return false;
        for (int x = r.Left; x < r.Right; x++) for (int y = r.Top; y < r.Bottom; y++)
        {
            Tile t = Main.tile[x,y];
            if (t.HasTile || t.WallType != 0 || t.LiquidAmount != 0 || t.HasActuator || t.IsActuated ||
                t.RedWire || t.BlueWire || t.GreenWire || t.YellowWire || t.TileColor != 0 || t.WallColor != 0 ||
                t.IsTileInvisible || t.IsWallInvisible || t.IsTileFullbright || t.IsWallFullbright) return false;
        }
        return true;
    }
    static void Build(Point start)
    {
        Natural = start;
        ushort basalt = (ushort)ModContent.TileType<RainBasalt>(), sill = (ushort)ModContent.TileType<CopperSill>();
        ushort roof = (ushort)ModContent.TileType<VermilionTile>(), spar = (ushort)ModContent.TileType<RainSparVein>();
        ushort panel = (ushort)ModContent.WallType<GalleryWall>(), rapid = (ushort)ModContent.WallType<UpflowWall>();
        const int w = CloudbankPlan.Width, h = CloudbankPlan.Height;
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
        {
            Tile t = Main.tile[start.X + x, start.Y + y];
            char cell = CloudbankPlan.Ground[y][x], back = CloudbankPlan.Behind[y][x];
            if (cell == '~') { t.LiquidType = LiquidID.Water; t.LiquidAmount = 255; }
            else if (cell != '.')
                t.ResetToType(cell switch {
                    'B' => basalt, 'M' => sill, 'R' => roof, '*' => spar, _ => (ushort)TileID.Platforms
                });
            if (back != '.') t.WallType = back == 'W' ? rapid : panel;
        }
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
        {
            int a = start.X + x, b = start.Y + y;
            Tile t = Main.tile[a,b];
            if (t.HasTile) WorldGen.SquareTileFrame(a,b,true);
            if (t.WallType != 0) WorldGen.SquareWallFrame(a,b,true);
        }
        for (int k = 0; k < 5; k++)
        {
            Point d = CloudbankPlan.Docks[k];
            d.X += start.X; d.Y += start.Y;
            WorldGen.PlaceObject(d.X, d.Y - 1, Machine(k), true);
            if (Intact(d, k, true)) berths[k] = d;
        }
        foreach (Point q in CloudbankPlan.Plaques)
            WorldGen.PlaceObject(q.X + start.X, q.Y + start.Y, ModContent.TileType<RainLedger>(), true);
    }
}
