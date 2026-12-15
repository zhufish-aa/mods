using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace Aftertides;

// An address is permanent; the berth at that address may be blocked, mined out
// or rebuilt. Keep the original address for any surviving mural fragments. Never
// "repair" a user's world on reload, not even if the entire court is missing.
public sealed partial class Strand : ModSystem
{
    const int Count = 5;
    static readonly Point[] berths = new Point[Count];
    static ushort lights;
    static byte open, lookouts;
    static int interval;
    internal static int RouteAt(int k) => Routes[k];
    internal static int Index(int route) => Array.IndexOf(Routes, route);
    public static string NameFor(int route)
    {
        int k = Index(route);
        return k >= 0 ? Atlas.L(Chinese[k], English[k]) : "";
    }
    internal static Point Position(int k) => berths[k];
    internal static Point Offset(int k, int mark) => mark == 0 ? West[k] : mark == 1 ? East[k] : Point.Zero;
    internal static int Marks(int k) => (lights >> (3 * k)) & 7;
    public static bool Restored(int route)
    {
        int k = Index(route);
        return k >= 0 && Marks(k) == 7;
    }
    internal static bool CanMake(int k) => Marks(k) == 7 || ((open & lookouts & (1 << k)) == 0 && Crossing.Stars(Routes[k]) > 0);

    public static bool Destination(int route, out Vector2 standing)
    {
        standing = default;
        int k = Index(route);
        if (k < 0 || (open & 1 << k) == 0 || !Inside(berths[k])) return false;
        // Distant sections do not exist yet on a joining client. The map uses
        // the server's survey. The authoritative launch must still check fresh tiles.
        if (Main.netMode != NetmodeID.MultiplayerClient && !ClearWay(k)) return false;
        standing = berths[k].ToVector2() * 16 + new Vector2(8, -21);
        return true;
    }
    static bool Inside(Point o) => o.X >= OX + 40 && o.X < Main.maxTilesX - OX - 40 &&
        o.Y >= OY + 40 && o.Y < Main.maxTilesY - Rows - 40;

    static bool Mason(int x, int y, int type)
    {
        var t = Main.tile[x, y];
        return t.HasUnactuatedTile && t.TileType == type && t.Slope == SlopeType.Solid && !t.IsHalfBlock;
    }
    static bool OpenCell(int x, int y)
    {
        var t = Main.tile[x, y];
        return (!t.HasUnactuatedTile || (!Main.tileSolid[t.TileType] && !Main.tileSolidTop[t.TileType]))
            && t.LiquidAmount == 0;
    }
    internal static int Deck(int k, int dx)
    {
        for (int y = -3; y < 4; y++) if (Plan[k][y + OY][dx + OX] == '#') return y;
        return 4;
    }
    static bool ClearWay(int k)
    {
        Point o = berths[k];
        if (!Inside(o)) return false;
        int type = Material(k);
        for (int dx = -20; dx <= 20; dx++)
        {
            int y = o.Y + Deck(k, dx);
            if (!Mason(o.X + dx, y, type)) return false;
            for (int rise = 1; rise <= 9; rise++) if (!OpenCell(o.X + dx, y - rise)) return false;
        }
        return true;
    }
    static bool ClearSeat(int k, int mark)
    {
        var o = berths[k];
        if (!Inside(o)) return false;
        var q = Offset(k, mark);
        int x = o.X + q.X, y = o.Y + q.Y;
        int type = Material(k);
        for (int u = -1; u <= 1; u++)
        {
            if (!Mason(x + u, y, type)) return false;
            for (int v = 1; v <= 3; v++) if (!OpenCell(x + u, y - v)) return false;
        }
        return true;
    }

    public override void ClearWorld()
    {
        Array.Clear(berths); open = lookouts = 0; lights = 0; interval = 0;
        ForgetVisit();
    }
    public override void SaveWorldData(TagCompound t)
    {
        var a = new List<TagCompound>();
        for (int k = 0; k < Count; k++)
        {
            var o = berths[k];
            if (o == default) continue;
            a.Add(new TagCompound { ["route"] = Routes[k], ["x"] = o.X, ["y"] = o.Y, ["marks"] = Marks(k) });
        }
        if (a.Count > 0) t["strand.v1"] = a;
    }
    static void Set(int k, Point o, int progress)
    {
        if (!Inside(o)) return;
        for (int other = 0; other < Count; other++)
            if (berths[other] != default && Math.Abs(berths[other].X - o.X) <= Span) return;
        berths[k] = o;
        // A lit centre without both landings is not an attainable state.
        if (progress is 1 or 2 or 3 or 7) lights |= (ushort)(progress << (k * 3));
    }
    public override void LoadWorldData(TagCompound t)
    {
        ClearWorld();
        foreach (var row in t.GetList<TagCompound>("strand.v1"))
        {
            int k = Index(row.GetInt("route"));
            if (k < 0 || berths[k] != default) continue;
            Set(k, new Point(row.GetInt("x"), row.GetInt("y")), row.GetInt("marks"));
        }
        Survey();
    }
    public override void NetSend(BinaryWriter w)
    {
        w.Write(lights); w.Write(open); w.Write(lookouts);
        foreach (var o in berths) { w.Write(o.X); w.Write(o.Y); }
    }
    public override void NetReceive(BinaryReader r)
    {
        ushort flags = r.ReadUInt16(); int docks = r.ReadByte(), towers = r.ReadByte();
        var received = new Point[Count];
        for (int k = 0; k < Count; k++) received[k] = new Point(r.ReadInt32(), r.ReadInt32());
        // No client submission path exists. Also refuse a direct read on server.
        if (Main.netMode == NetmodeID.Server) return;
        ReadMap(flags, docks, towers, received);
    }
    static void ReadMap(ushort flags, int docks, int towers, Point[] received)
    {
        Array.Clear(berths); lights = 0; open = lookouts = 0;
        for (int k = 0; k < Count; k++)
        {
            Set(k, received[k], flags >> (k * 3) & 7);
            if (berths[k] == default) continue;
            open |= (byte)(docks & (1 << k));
            lookouts |= (byte)(towers & (1 << k));
        }
    }
    static void Survey()
    {
        open = lookouts = 0;
        for (int k = 0; k < Count; k++)
        {
            if (!Inside(berths[k])) continue;
            if (ClearWay(k)) open |= (byte)(1 << k);
            if (ClearSeat(k, 0) && ClearSeat(k, 1)) lookouts |= (byte)(1 << k);
        }
    }
    // Only a real player at rest on a real ledge counts. The two shore lights can
    // be found in either order, even by two different members of the same crew.
    static bool Footfall(Player p, int k, int mark)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || (uint)k >= Count || (uint)mark > 2 ||
            p == null || (uint)p.whoAmI >= Main.maxPlayers || !p.active || p.ghost || p.dead ||
            p.gravDir < 0 || p.pulley || !float.IsFinite(p.velocity.Y) || Math.Abs(p.velocity.Y) > .1f ||
            !float.IsFinite(p.Bottom.X + p.Bottom.Y) || !Inside(berths[k])) return false;
        int known = Marks(k);
        if ((known & (1 << mark)) != 0 || (mark == 2 && known != 3)) return false;
        var o = berths[k]; var q = Offset(k, mark);
        float dx = p.Bottom.X - (16 * (o.X + q.X) + 8), dy = p.Bottom.Y - 16 * (o.Y + q.Y);
        if (Math.Abs(dx) > 22 || Math.Abs(dy) > 3 || !ClearSeat(k, mark) ||
            Collision.SolidCollision(p.position, p.width, p.height)) return false;
        lights |= (ushort)(1 << (3 * k + mark));
        return true;
    }
    public override void PostUpdateWorld()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || Main.gameMenu) return;
        if (++interval % 5 != 0) return;
        ushort old = lights; byte a = open, b = lookouts;
        if (interval >= 90) { interval = 0; Survey(); }
        if (!Crossing.Running && lights != 0x7fff)
        {
            foreach (var p in Main.ActivePlayers)
            {
                if (p.dead || p.ghost) continue;
                for (int k = 0; k < Count; k++)
                {
                    if (berths[k] == default || Marks(k) == 7 || Math.Abs(p.Center.X - 16 * berths[k].X) > 560) continue;
                    for (int j = 0; j < 3; j++) if (Footfall(p, k, j)) break;
                }
            }
        }
        if (Main.netMode == NetmodeID.Server && (old != lights || open != a || lookouts != b))
            NetMessage.SendData(MessageID.WorldData);
    }
}
