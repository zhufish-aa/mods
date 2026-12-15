using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.ObjectData;
using Aftertides;
using T = Terraria.Main;

namespace SoundingLab;

// Strictly an isolated Driftglass fixture. Never invoked by the shipping mod.
// Call KarstChecks() in Probe.Run after actor initialization. The home build
// tests actual placement on a checked air patch; it does not migrate a save.
public sealed partial class Probe
{
    // Read-only terrain export. Synthetic Driftglass only. Six bytes per cell:
    // tile id (65535 = air), wall id, liquid level, flags. No actors, containers,
    // save path, item data, NPCs, chat, passwords, user world or player names.
    void KarstSurvey()
    {
        Check(T.dedServ && T.netMode == NetmodeID.Server &&
            T.worldName.StartsWith("Driftglass", StringComparison.Ordinal) &&
            Path.GetFullPath(T.SavePath).TrimEnd('\\').Equals(Lab, StringComparison.OrdinalIgnoreCase) &&
            File.Exists(Lab + @"\qa-local.flag") && Netplay.Clients?.Any(c => c?.Socket?.IsConnected() == true) != true,
            "karst: export is restricted to the sealed test fixture");
        int start = 42, span = Math.Min(850, T.maxTilesX / 2 - 48);
        int min = Math.Max(41, (int)T.worldSurface - 255), max = Math.Min(T.maxTilesY - 165, (int)T.worldSurface + 585);
        using var file = File.Create(Log + "KarstTerrain-" + T.worldName + ".bin.gz");
        using var zip = new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionLevel.Fastest);
        using var w = new BinaryWriter(zip);
        foreach (int header in new[] { 1, T.maxTilesX, T.maxTilesY, (int)T.worldSurface, (int)T.rockLayer,
            T.dungeonX, T.dungeonY, start, span, min, max }) w.Write(header);
        for (int side = 0; side < 2; side++)
        {
            var tileCounts = new int[65536]; var wallCounts = new int[65536]; int flagsCount = 0;
            for (int y = min; y < max; y++)
            for (int d = start; d < start + span; d++)
            {
                int x = side == 0 ? d : T.maxTilesX - 1 - d;
                var t = T.tile[x, y];
                ushort tile = t.HasTile ? t.TileType : ushort.MaxValue;
                bool masked = t.RedWire || t.BlueWire || t.GreenWire || t.YellowWire || t.HasActuator || t.IsActuated ||
                    t.TileColor != 0 || t.WallColor != 0 || t.IsTileInvisible || t.IsWallInvisible ||
                    t.IsTileFullbright || t.IsWallFullbright;
                int flags = (t.LiquidType & 3) | (masked ? 4 : 0) | (t.HasTile && T.tileSolid[tile] ? 8 : 0) |
                    (t.HasTile && T.tileFrameImportant[tile] ? 16 : 0);
                w.Write(tile); w.Write(t.WallType); w.Write(t.LiquidAmount); w.Write((byte)flags);
                if (y >= T.worldSurface && y <= T.worldSurface + 340)
                {
                    tileCounts[tile]++; wallCounts[t.WallType]++;
                    if (masked) flagsCount++;
                }
            }
            string Top(int[] hits) => string.Join(" ", Enumerable.Range(0, hits.Length)
                .Where(k => hits[k] > 0).OrderByDescending(k => hits[k]).Take(35).Select(k => $"{k}:{hits[k]}"));
            Write($"Karst geology side={side} seaDist={start}..{start + span - 1}, y={min}..{max - 1}, " +
                $"surface={T.worldSurface} rock={T.rockLayer} dungeon={T.dungeonX} flags={flagsCount}; " +
                $"tiles {Top(tileCounts)}; walls {Top(wallCounts)}");
        }
    }

    void KarstChecks()
    {
        Check(T.dedServ && T.netMode == NetmodeID.Server &&
            T.worldName.StartsWith("Driftglass", StringComparison.Ordinal) &&
            Path.GetFullPath(T.SavePath).TrimEnd('\\').Equals(Lab, StringComparison.OrdinalIgnoreCase) &&
            File.Exists(Lab + @"\qa-local.flag") && Netplay.Clients?.Any(c => c?.Socket?.IsConnected() == true) != true &&
            actor != null && actor.active && !actor.dead && !actor.ghost, "karst: isolated server and synthetic actor only");
        var sys = ModContent.GetInstance<KarstWorld>();
        var initial = new TagCompound(); sys.SaveWorldData(initial);
        var mark = KarstWorld.Entrance;
        var p = actor;
        var d = p.GetModPlayer<KarstDiver>();
        var oldPos = p.position; var oldVelocity = p.velocity;
        bool day = T.dayTime, wet = p.wet, honey = p.honeyWet, lava = p.lavaWet;
        int breath = p.breath;
        var items = T.item.ToArray();
        int pearl = ModContent.ItemType<GillPearl>(), lens = ModContent.TileType<BreathingSeam>();
        int[] kits = { ModContent.ItemType<NurseryKit>(), ModContent.ItemType<GillwheelKit>(), ModContent.ItemType<HomingKit>() };
        int[] machines = kits.Select(id => new Item(id).createTile).ToArray();
        int[] routes = { 0, 4, 7, 13, 19 };
        var positions = new Vector2[5];
        int quantity() => T.item.Where(i => i.active && i.type == pearl).Sum(i => i.stack);
        void Step(int count = 10) { for (int n = 0; n < count; n++) d.PostUpdate(); }
        void Packet(int opcode, int who, params byte[] content)
        {
            using var r = new BinaryReader(new MemoryStream(content));
            Check(KarstWorld.ReadPacket(r, opcode, who), "karst handler");
        }
        bool Touch(Point at)
        {
            p.Center = new Vector2(at.X * 16 + 8, at.Y * 16 - 21); Step();
            return KarstWorld.Visit(p, at.X, at.Y - 2);
        }
        void Cycle(Point[] stations, Point pond, bool natural)
        {
            int prior = quantity();
            d.PlayerDisconnect();
            T.dayTime = true;
            p.wet = p.honeyWet = p.lavaWet = false;
            var start = stations[0];
            p.Center = start.ToVector2() * 16 + new Vector2(450, -22);
            Check(!KarstWorld.Visit(p, start.X, start.Y - 2), "karst rejects remote tap");
            Step(); Packet(91, p.whoAmI, 7); Packet(92, p.whoAmI, 3, 90, 1, 3);
            Packet(91, T.maxPlayers, 0, 0, 0, 0);
            Check(d.Stage == 0 && !Touch(stations[2]), "karst malformed packets and wrong start");
            Check(Touch(start) && d.Stage == 1 && d.Natural == natural, "karst daylight start");
            p.wet = true; Step(94);
            Check(d.Soak == 0 && !Touch(stations[1]), "a wet flag is not liquid");
            void Soak(int final)
            {
                p.Bottom = pond.ToVector2() * 16 + new Vector2(8, 13);
                Step(KarstWorld.Bath - 1);
                Check(d.Stage == 1 && d.Soak == KarstWorld.Bath - 1, "last drop pending");
                Step(1); Check(d.Stage == final, "live bath completed");
            }
            Soak(2);
            T.dayTime = false;
            Check(Touch(stations[1]) && d.Stage == 3 && !d.Night, "direction survives sundown");
            Check(Touch(stations[2]) && d.Stage == 0, "day delivery");
            Check(!KarstWorld.Visit(p, stations[2].X, stations[2].Y - 2), "double-tap lock");
            Check(quantity() == prior + 2 && KarstWorld.Crossed(false), "day pearl x2");
            Check(Touch(stations[2]) && d.Stage == 2 && d.Night, "night reverses order");
            Check(Touch(stations[1]) && d.Stage == 1, "upstream wheel");
            Soak(3);
            Check(Touch(stations[0]) && KarstWorld.Restored && quantity() == prior + 4, "night return, both marks");
            T.dayTime = true;
            Check(Touch(stations[0]), "repeat route");
            Soak(2); Check(Touch(stations[1]) && Touch(stations[2]), "second day delivery");
            Check(quantity() == prior + 5, "repeat pearl x1");
            Check(Touch(stations[0]), "new route");
            d.UpdateDead(); Check(d.Stage == 0 && d.Soak == 0, "death clears fry");
        }
        void RoundTrip()
        {
            var pos = KarstWorld.Entrance;
            bool restored = KarstWorld.Restored, buried = KarstWorld.Buried;
            var tag = new TagCompound(); sys.SaveWorldData(tag); sys.ClearWorld(); sys.LoadWorldData(tag);
            Check(KarstWorld.Entrance == pos && KarstWorld.Restored == restored, "karst save");
            using var stream = new MemoryStream();
            using (var w = new BinaryWriter(stream, System.Text.Encoding.UTF8, true)) sys.NetSend(w);
            Check(stream.Length == 12, "karst wire length");
            sys.ClearWorld(); stream.Position = 0;
            using (var r = new BinaryReader(stream, System.Text.Encoding.UTF8, true)) sys.NetReceive(r);
            Check(KarstWorld.Entrance == pos && KarstWorld.Restored == restored && KarstWorld.Buried == buried, "karst wire roundtrip");
        }
        Rectangle blank = default;
        bool Air(Rectangle region)
        {
            for (int x = region.Left - 3; x < region.Right + 3; x++)
            for (int y = region.Top - 3; y < region.Bottom + 3; y++)
            {
                var t = T.tile[x, y];
                if (t.HasTile || t.WallType != 0 || t.LiquidAmount != 0 || t.HasActuator || t.IsActuated ||
                    t.RedWire || t.GreenWire || t.YellowWire || t.BlueWire || t.TileColor != 0 || t.WallColor != 0 ||
                    t.IsTileInvisible || t.IsWallInvisible || t.IsTileFullbright || t.IsWallFullbright) return false;
            }
            return true;
        }
        try
        {
            for (int i = 0; i < T.item.Length; i++) T.item[i] = new Item();
            p.velocity = Vector2.Zero;
            int[] other = { ModContent.ItemType<ShellMarl>(), ModContent.ItemType<SoundingLead>(), ModContent.ItemType<MigrantGill>(),
                ModContent.ItemType<BreathingLens>(),ModContent.ItemType<FluteStone>(),ModContent.ItemType<KilnStone>(),ModContent.ItemType<Rustroot>() };
            foreach (int id in other.Concat(kits)) Check(T.recipe.Take(Recipe.numRecipes).Any(r => r.createItem.type == id), "karst recipe " + id);
            Check(machines.Distinct().Count() == 3, "three pump types");
            int[] sample = new int[TileLoader.TileCount];
            foreach (int machine in machines) sample[machine] = 12;
            sample[ModContent.TileType<MarlBed>()] = 24;
            sys.TileCountsAvailable(sample); Check(!KarstWorld.HomePond, "kit needs a breathing lens");
            sample[lens] = 1; sys.TileCountsAvailable(sample); Check(KarstWorld.HomePond, "personal karst biome");
            sample[lens] = 0; sys.TileCountsAvailable(sample);
            foreach (int t in machines)
            {
                var data = TileObjectData.GetTileData(t, 0);
                Check(data != null && data.Width == 3 && data.Height == 4 && data.Origin.X == 1 && data.Origin.Y == 3,
                    "karst 3x4 placement");
            }
            Check(!KarstWorld.Destination(-1, out _) && !KarstWorld.Destination(15, out _), "karst other routes untouched");
            if (mark != default)
            {
                int left = initial.GetInt("left"), roof = initial.GetInt("roof");
                int toX(int u) => left + (initial.GetBool("mirror") ? 178 - u : u);
                int water = 0, ore = 0, tiles = 0, walls = 0, rope = 0, bridge = 0, pumps = 0;
                Point underwater = default;
                int mural = ModContent.WallType<BrineLace>();
                for (int x = left; x < left + 179; x++)
                for (int y = roof; y < roof + 123; y++)
                {
                    var t = T.tile[x, y];
                    if (t.WallType != mural) continue;
                    walls++;
                    Check(!t.RedWire && !t.BlueWire && !t.GreenWire && !t.YellowWire && !t.HasActuator,
                        "karst wire-free casing");
                    if (t.LiquidAmount > 128 && t.LiquidType == LiquidID.Water) water++;
                    if (!t.HasTile) continue;
                    if (t.TileType == TileID.Rope) rope++;
                    if (t.TileType == TileID.Platforms) bridge++;
                    if (machines.Contains((int)t.TileType)) pumps++;
                    if (TileLoader.GetTile(t.TileType) is KarstRock) tiles++;
                    if (t.TileType == lens)
                    {
                        ore++;
                        if (T.tile[x, y - 1].LiquidAmount > 180) underwater = new Point(x, y - 1);
                    }
                }
                Write($"Breathing Karst {mark}, buried={KarstWorld.Buried}, roof=({left},{roof}), " +
                    $"wall={walls}, water={water}, rock={tiles}, lens={ore}, rope={rope}, bridge={bridge}, furniture={pumps}");
                Check(walls > 15500 && water > 925 && tiles > 3540 && ore > 290 && rope > 185 && bridge > 115 && pumps == 36,
                    "karst physical cave inventory");
                Check(underwater != default && T.tile[mark.X, mark.Y].TileType == TileID.Rope, "shaft and air stones");
                p.Bottom = underwater.ToVector2() * 16 + new Vector2(8, 12);
                p.wet = true; p.honeyWet = p.lavaWet = false; p.breath = 30;
                Check(!p.accFlipper, "air plume needs a fresh actor");
                d.PostUpdateMiscEffects(); Check(p.accFlipper && p.breath > 30, "air plume");
                for (int n = 0; n < routes.Length; n++)
                {
                    int route = routes[n];
                    Check(KarstWorld.Destination(route, out positions[n]) && KarstWorld.Inside(positions[n]),
                        "karst berth " + route);
                    for (int i = -2; i <= 2; i++)
                    {
                        var center = positions[n] + new Vector2((route < 5 ? 94 : route < 10 ? 124 : 152) * i, 0);
                        Check(!Collision.SolidCollision(center - new Vector2(12, 24), 24, 40) &&
                            !Collision.SolidCollision(center - new Vector2(10, 54), 20, 27) &&
                            Collision.TileCollision(center - new Vector2(10, 21), new Vector2(0, 16), 20, 42).Y < .01f,
                            $"karst coast {route} quay {i}");
                    }
                    if (device != null) KarstPlate(route, positions[n]);
                }
                if (initial.GetInt("returns") == 0)
                    Cycle(Enumerable.Range(0, 3).Select(KarstWorld.Pump).ToArray(), new Point(toX(82), roof + 72), true);
                RoundTrip();
                for (int j = 0; j < 5; j++) Check(KarstWorld.Destination(routes[j], out Vector2 at) &&
                    at == positions[j], "bearing stable");
                Write("Karst: five walkable halls / 25 grounded lanes, real-water cycle and world snapshots OK.");
            }
            else Write("Karst: no natural bearing in this fixture; only the legacy kit was exercised.");
            // Remove only the in-memory coordinates to simulate an untouched
            // old save. No generation code can run from LoadWorldData or NetReceive.
            sys.LoadWorldData(new TagCompound());
            Check(!KarstWorld.Present && !KarstWorld.Destination(0, out _), "old save stays empty");
            if (mark != default) Check(T.tile[mark.X, mark.Y].TileType == TileID.Rope, "load did not modify the well");
            for (int x = 115; x < T.maxTilesX - 140; x += 29)
            {
                var candidate = new Rectangle(x, 72, 36, 15);
                if (Air(candidate)) { blank = candidate; break; }
            }
            Check(blank.Width > 0, "synthetic air patch found");
            int y0 = blank.Y + 9;
            Point[] home = { new(blank.X + 4, y0), new(blank.X + 16, y0), new(blank.X + 30, y0) };
            for (int x = 1; x < blank.Width - 1; x++)
            {
                var t = T.tile[blank.X + x, y0]; t.ResetToType((ushort)ModContent.TileType<MarlBed>());
            }
            for (int n = 0; n < 3; n++)
                Check(WorldGen.PlaceObject(home[n].X, home[n].Y - 1, machines[n], true), "kit placement " + n);
            var pool = new Point(blank.X + 23, y0 - 1);
            for (int x = -3; x <= 3; x++)
            {
                var t = T.tile[pool.X + x, pool.Y];
                if (Math.Abs(x) == 3) t.ResetToType((ushort)ModContent.TileType<MarlBed>());
                else { t.LiquidType = LiquidID.Water; t.LiquidAmount = 255; }
            }
            Cycle(home, pool, false); RoundTrip();
            Check(!KarstWorld.Present && KarstWorld.Restored, "home progress without fictitious natural cave");
            Write("Karst: 3 hand-placed stations, day/night + repeat x1, spoofed flags, rejected remote/replay/short packets, blank save OK.");
        }
        finally
        {
            if (blank.Width > 0)
                for (int x = blank.Left; x < blank.Right; x++)
                for (int y = blank.Top; y < blank.Bottom; y++) T.tile[x, y].ClearEverything();
            d.PlayerDisconnect(); p.position = oldPos; p.velocity = oldVelocity; p.wet = wet;
            p.honeyWet = honey; p.lavaWet = lava; p.breath = breath;
            T.dayTime = day; Array.Copy(items, T.item, items.Length); sys.LoadWorldData(initial);
        }
    }

    // A pre-draw stress test using the private FNA device. The wall source
    // rectangles and foreground crops are real. Not a player capture; vanilla
    // water and ropes are deliberately omitted rather than copied into assets.
    void KarstPlate(int route, Vector2 center)
    {
        int me = T.myPlayer, sw = T.screenWidth, sh = T.screenHeight;
        var screen = T.screenPosition; bool direct = T.drawToScreen;
        if (route == 0)
        {
            Lighting.Initialize(); Lighting.Mode = Terraria.Graphics.Light.LightMode.Color;
            typeof(Lighting).GetField("_activeEngine", BindingFlags.Static | BindingFlags.NonPublic)!
                .SetValue(null, new StudyLight());
        }
        try
        {
            T.myPlayer = 0; T.drawToScreen = true; T.screenWidth = W; T.screenHeight = H;
            T.screenPosition = center - new Vector2(W / 2, H / 2 + 90);
            int x0 = (int)(center.X / 16), y0 = (int)(center.Y / 16);
            device.SetRenderTarget(target); device.Clear(new Color(9, 15, 26));
            batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null);
            var mural = ModContent.GetInstance<BrineLace>();
            int walls = 0, stone = 0;
            for (int pass = 0; pass <= 1; pass++)
            for (int x = x0 - W / 32 - 2; x <= x0 + W / 32 + 2; x++)
            for (int y = y0 - H / 32 - 9; y <= y0 + H / 32; y++)
            {
                var t = T.tile[x, y];
                if (pass == 0)
                {
                    if (t.WallType != mural.Type) continue;
                    mural.PreDraw(x, y, batch); mural.PostDraw(x, y, batch);
                    walls++; continue;
                }
                if (!t.HasTile) continue;
                var block = TileLoader.GetTile(t.TileType);
                if (block is not (KarstRock or GillFurniture)) continue;
                short a = t.TileFrameX, b = t.TileFrameY;
                int w = 16, h = 16, dy = 0;
                block.SetDrawPositions(x, y, ref w, ref dy, ref h, ref a, ref b);
                if (block is GillFurniture) b += (short)(72 * (route % 8));
                var tex = maps[block.Texture["Aftertides/Assets/".Length..]];
                var box = new Rectangle(a, b, w, h);
                Check(box.X >= 0 && box.Y >= 0 && box.Right <= tex.Width && box.Bottom <= tex.Height,
                    "karst tile bounds " + block.Name);
                batch.Draw(tex, new Vector2(x * 16, y * 16 + dy) - T.screenPosition, box, Color.White);
                block.PostDraw(x, y, batch);
                stone++;
            }
            Check(walls > 360 && stone > 45, "karst proof " + route);
            Save("Karst_" + route.ToString("00"));
        }
        finally
        {
            T.myPlayer = me; T.drawToScreen = direct; T.screenPosition = screen;
            T.screenWidth = sw; T.screenHeight = sh;
        }
    }
}
