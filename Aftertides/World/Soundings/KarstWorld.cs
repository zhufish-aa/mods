using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace Aftertides;

// The bearing, not the camera or a loaded tile section, identifies a karst.
// In a legacy world all three pieces of furniture work without a bearing.
public sealed partial class KarstWorld : ModSystem
{
    static Point root;
    static bool flipped;
    static byte crossings, harvested;
    static bool wasDay;

    public static Point Entrance { get; private set; }
    public static bool Buried { get; private set; }
    public static bool Present => root != default && Entrance != default;
    public static bool Restored => crossings == 3;
    // Scene metrics are local only, never a source of permission, rewards,
    // spawn positions, map addresses or multiplayer truth.
    public static bool HomePond { get; private set; }
    public override void TileCountsAvailable(ReadOnlySpan<int> counts)
    {
        HomePond = counts[ModContent.TileType<MarlBed>()] >= 24 &&
            counts[ModContent.TileType<BreathingSeam>()] > 0 && counts[StationType(0)] >= 12 &&
            counts[StationType(1)] >= 12 && counts[StationType(2)] >= 12;
    }
    public static bool Crossed(bool night) => (crossings & (night ? 2 : 1)) != 0;
    internal static bool Mirror => flipped;
    internal static Point TileAt(Point p) =>
        new(root.X + (flipped ? KarstPlan.W - 1 - p.X : p.X), root.Y + p.Y);
    internal static Point Local(int x, int y) =>
        new(flipped ? KarstPlan.W - 1 - x + root.X : x - root.X, y - root.Y);
    public static Point Pump(int index) => Present && (uint)index < 3 ? TileAt(KarstPlan.Wells[index]) : default;

    // The mine head and the salt-drying drift have their own wall panels.
    // Arrows point toward the cave even when the stair doubles back on itself.
    internal static bool Approach(int x, int y, out Rectangle src, out bool mirror)
    {
        src = default; mirror = false;
        if (!Present || y >= root.Y || y < Math.Min(Entrance.Y, root.Y - 10)) return false;
        if (y < root.Y - 10)
        {
            if (Math.Abs(x - Entrance.X) > 3) return false;
            src = new Rectangle((x - Entrance.X + 3) * 8, (y - Entrance.Y) % 44 * 8, 8, 8);
            return true;
        }
        int inlet = TileAt(new Point(KarstPlan.Mouth, 0)).X;
        if (x < Math.Min(inlet, Entrance.X) - 3 || x > Math.Max(inlet, Entrance.X) + 3) return false;
        mirror = inlet < Entrance.X;
        int col = (x - Entrance.X) * (mirror ? -1 : 1);
        // A straight drop has no side tunnel; never paint a misleading arrow.
        if (Math.Abs(inlet - Entrance.X) < 8) col = x - Entrance.X + 3;
        src = new Rectangle(((col + 48) % 48) * 8, 352 + (y - root.Y + 10) * 8, 8, 8);
        return true;
    }

    public static bool Inside(Vector2 center)
    {
        if (!Present) return false;
        var u = Local((int)(center.X / 16f), (int)(center.Y / 16f));
        return KarstPlan.At(u.X, u.Y) != ' ' || u.Y < 0 && Approach((int)(center.X / 16f), (int)(center.Y / 16f), out _, out _);
    }

    // Standing is a normal 20x42 player's centre, on top of a solid floor.
    // Unloaded multiplayer sections do not exist client-side; the server checks
    // actual support and headroom again before directing anybody to this spot.
    public static bool Destination(int route, out Vector2 standing)
    {
        standing = default;
        if (!Present) return false;
        int index = Array.IndexOf(KarstPlan.Routes, route);
        if (index < 0) return false;
        var p = TileAt(KarstPlan.Berths[index]);
        if (!WorldGen.InWorld(p.X, p.Y, 26)) return false;
        if (Main.netMode != NetmodeID.MultiplayerClient)
        {
            for (int i = p.X - 20; i <= p.X + 20; i++)
            {
                var floor = Main.tile[i, p.Y];
                if (!floor.HasUnactuatedTile || !Main.tileSolid[floor.TileType] ||
                    Main.tileSolidTop[floor.TileType] || floor.IsHalfBlock || (int)floor.Slope != 0) return false;
                for (int j = p.Y - 9; j < p.Y; j++)
                {
                    var t = Main.tile[i, j];
                    if (t.LiquidAmount > 32 || t.HasUnactuatedTile && Main.tileSolid[t.TileType]) return false;
                }
            }
        }
        standing = new Vector2(p.X * 16 + 8, p.Y * 16 - 21);
        return true;
    }

    public static string Direction(Player player)
    {
        if (!Present)
            return Atlas.L("无天然汐肺窟：在工作台用石块和沙块做贝灰岩，再制鱼篓、风轮、灯盏，围一池水。",
                "No natural karst. Craft Shell Marl from stone and sand at a work bench, then build the three stations by water.");
        return Bearing(player, Entrance, Buried ? Atlas.L("汐肺窟 · 浅埋井口", "Karst · buried wellhead") :
            Atlas.L("汐肺窟 · 海岸吊索", "Karst · coastal rope"));
    }

    internal static string Bearing(Player player, Point target, string name)
    {
        int dx = target.X - (int)(player.Center.X / 16f);
        int dy = target.Y - (int)(player.Center.Y / 16f);
        if (Math.Abs(dx) < 4 && Math.Abs(dy) < 4) return name + Atlas.L(" · 已到达", " · here");
        string x = dx < 0 ? Atlas.L("左", "left ") : Atlas.L("右", "right ");
        string y = dy < 0 ? Atlas.L("上", "up ") : Atlas.L("下", "down ");
        return $"{name} · {x}{Math.Abs(dx)} · {y}{Math.Abs(dy)}" + Atlas.L(" 格", " tiles");
    }

    public override void ClearWorld()
    {
        root = Entrance = default;
        Buried = flipped = false;
        crossings = harvested = 0;
        wasDay = Main.dayTime;
        wildlifeTick = 0;
        HomePond = false;
    }

    // This is the only state that survives logout. Never repair, carve, place
    // tiles or search for missing grottoes on world load.
    public override void SaveWorldData(TagCompound tag)
    {
        if (Present)
        {
            tag["section"] = 1;
            tag["left"] = root.X; tag["roof"] = root.Y;
            tag["mouthX"] = Entrance.X; tag["mouthY"] = Entrance.Y;
            tag["mirror"] = flipped; tag["buried"] = Buried;
        }
        if (crossings != 0)
        {
            tag["returns"] = (int)crossings;
            tag["harvest"] = (int)harvested;
        }
    }

    static void LoadBearing(int x, int y, int mx, int my, bool reverse, bool underground)
    {
        root = Entrance = default;
        flipped = Buried = false;
        if (x <= 0 || y <= 0 || my > y || Math.Abs((long)x - mx) > KarstPlan.W + 180 ||
            !WorldGen.InWorld(x, y, 32) || !WorldGen.InWorld(mx, my, 32) ||
            !WorldGen.InWorld(x + KarstPlan.W, y + KarstPlan.H, 32)) return;
        root = new Point(x, y); Entrance = new Point(mx, my);
        flipped = reverse; Buried = underground;
    }

    public override void LoadWorldData(TagCompound tag)
    {
        ClearWorld();
        if (tag.GetInt("section") == 1)
            LoadBearing(tag.GetInt("left"), tag.GetInt("roof"), tag.GetInt("mouthX"),
                tag.GetInt("mouthY"), tag.GetBool("mirror"), tag.GetBool("buried"));
        crossings = (byte)(tag.GetInt("returns") & 3);
        harvested = (byte)(tag.GetInt("harvest") & crossings);
    }

    public override void NetSend(BinaryWriter w)
    {
        w.Write((short)root.X); w.Write((short)root.Y);
        w.Write((short)Entrance.X); w.Write((short)Entrance.Y);
        w.Write(flipped); w.Write(Buried); w.Write(crossings); w.Write(harvested);
    }

    public override void NetReceive(BinaryReader r)
    {
        LoadBearing(r.ReadInt16(), r.ReadInt16(), r.ReadInt16(), r.ReadInt16(), r.ReadBoolean(), r.ReadBoolean());
        crossings = (byte)(r.ReadByte() & 3); harvested = (byte)(r.ReadByte() & crossings);
    }

    internal static int FinishReturn(bool night)
    {
        byte bit = (byte)(night ? 2 : 1);
        bool fresh = (harvested & bit) == 0;
        crossings |= bit;
        harvested |= bit;
        if (fresh && Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.WorldData);
        return fresh ? 2 : 1;
    }

    public override void PostUpdateWorld()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient) return;
        if (!wasDay && Main.dayTime) harvested = 0;
        wasDay = Main.dayTime;
        if (Present) TendWildlife();
    }
}
