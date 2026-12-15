using System;
using System.IO;
using System.Globalization;
using System.Linq;
using System.Collections.Generic;
using System.IO.Compression;
using System.Text;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Aftertides;
using T = Terraria.Main;

namespace SoundingLab;

public sealed partial class Probe
{
    // Name AND dimensions, in addition to the ordinary path, no-client and
    // zero-progress checks in BranchWalk. No unlisted world is accepted.
    static (int, int) ReefFixture(string name) => name switch
    {
        "DriftglassTrail" or "Driftglass19" or "Driftglass22" or "Driftglass25" or "Driftglass28" or
            "Driftglass31" or "Driftglass32" or "Driftglass33" or "Driftglass34" or "Driftglass35" or "Driftglass36" or
            "Driftglass37" or "Driftglass38" or "Driftglass41" or "Driftglass42" or
            "Driftglass45" or "Driftglass46" or "Driftglass47" or "Driftglass48" => (4200, 1200),
        "Driftglass20" or "Driftglass23" or "Driftglass26" or "Driftglass29" or "Driftglass39" or "Driftglass43" or "Driftglass49" => (6400, 1800),
        "Driftglass21" or "Driftglass24" or "Driftglass27" or "Driftglass30" or "Driftglass40" or "Driftglass44" or "Driftglass50" => (8400, 2400),
        _ => throw new InvalidOperationException("not an isolated reef fixture")
    };

    // R357+: same guard for read-only mapping, controls and the optional
    // private renderer. 25..27 keep the exact original 19..21 seed strings
    // but live under new names. 28..30 and 35..36 use SetSeedToRandom().
    // The next small worlds 31..34 replay 19, 22, 28 and 28 again.
    // 37..40 and 41..44 are two precisely paired comparison cohorts.
    // 45 and 46 retry the wet seam of 38/42. 47..50 are fresh numeric seeds.
    static bool ReefFixtureReady() => ReefFixtureIssue() == null;

    // Keep exactly the same exclusion boundaries for all reef entry points.
    // A rejection should identify the failing gate, not imply hardmode was
    // enabled when a missing survey or an unrelated POST fixture stopped us.
    // Return only fixed labels, never a file path, seed or environment value.
    static string ReefFixtureIssue()
    {
        const string root = "Driftglass";
        string name = T.worldName;
        if (string.IsNullOrEmpty(name) || !name.StartsWith(root, StringComparison.Ordinal) ||
            !int.TryParse(name.AsSpan(root.Length), NumberStyles.None, CultureInfo.InvariantCulture, out int id) ||
            id < 19 || id > 50 || name != root + id.ToString(CultureInfo.InvariantCulture))
            return "world whitelist";
        var current = T.ActiveWorldFileData;
        var (width, height) = ReefFixture(name);
        if (!T.dedServ || T.netMode != NetmodeID.Server) return "network mode";
        if (current == null || current.IsCloudSave) return "missing or cloud world";
        if (T.maxTilesX != width || T.maxTilesY != height) return "world dimensions";
        if (!File.Exists(Path.Combine(Lab, "qa-local.flag"))) return "lab marker";
        if (!Path.GetFullPath(T.SavePath).TrimEnd('\\').Equals(Lab, StringComparison.OrdinalIgnoreCase))
            return "save root";
        if (!Path.GetFullPath(current.Path).Equals(Path.GetFullPath(Path.Combine(Lab, "Worlds", name + ".wld")),
                StringComparison.OrdinalIgnoreCase)) return "world file";
        if (Netplay.Clients?.Any(c => c?.Socket?.IsConnected() == true) == true) return "connected client";
        if (Voyage.Progress != 0 || Landfall.Stamps != 0 || Crossing.Completed != 0) return "story progress";
        return ReefSeedMatches(id, current.Seed, current.SeedText) ? null : "seed contract";
    }

    static bool ReefSeedMatches(int id, int seed, string seedText)
    {
        if (id is 33 or 34)
            return seed == 66300072 && seedText == "66300072";
        if (id is 38 or 42 or 45 or 46)
            return seed == 1904179194 && seedText == "1904179194";
        if (id is >= 28 and <= 30 or 35 or 36 or >= 47 and <= 50)
            return seed >= 0 && seedText == seed.ToString(CultureInfo.InvariantCulture);
        int original = id switch
        {
            >= 19 and <= 24 => id,
            >= 25 and <= 27 => id - 6,
            31 or 37 or 41 => 19,
            32 => 22,
            39 or 43 => 23,
            40 or 44 => 24,
            _ => -1
        };
        return original != -1 && seedText == "SeaGlass-Driftglass" + original.ToString(CultureInfo.InvariantCulture);
    }

    // The development biome can land separately from the walking harness.
    // Resolve its public read-only interface once; missing members are errors.
    sealed class DeepMap
    {
        public delegate bool GuideAt(Player player, out Vector2 goal);
        public delegate bool TrailAt(Vector2 from, int feature, out Vector2 goal);
        readonly Type map;
        public readonly Func<int, int, int> Tile;
        public readonly Func<Vector2, int> Zone;
        public readonly GuideAt Guide;
        public readonly TrailAt Trail;
        public readonly ModBiome Biome;
        public readonly ModSystem System;
        public DeepMap()
        {
            map = ProgramType("DeepReef") ?? throw new InvalidOperationException("DeepReef not in this build");
            Tile = map.GetMethod("AtTile", LocalStatic).CreateDelegate<Func<int, int, int>>();
            Zone = map.GetMethod("ZoneAt", LocalStatic).CreateDelegate<Func<Vector2, int>>();
            Guide = map.GetMethod("TryGuide", LocalStatic).CreateDelegate<GuideAt>();
            Trail = map.GetMethod("Trail", LocalStatic).CreateDelegate<TrailAt>();
            Biome = ModContent.GetContent<ModBiome>().Single(b => b.GetType() == ProgramType("DeepReefBiome"));
            System = ModContent.GetContent<ModSystem>().Single(m => m.GetType() == map);
        }

        A Read<A>(string name) => (A)(map.GetProperty(name, LocalStatic)?.GetValue(null) ??
            map.GetField(name, LocalStatic)?.GetValue(null) ?? throw new MissingMemberException(map.Name, name));
        public bool Present => Read<bool>("Present");
        public bool Up => Read<bool>("Upwelling");
        public bool Song => Read<bool>("Chorus");
        public Point Mouth => Read<Point>("Mouth");
        // Older implementations have no surface cap. Only then is the
        // underground mouth itself the first bearing.
        public Point Cap => map.GetProperty("Cap", LocalStatic)?.GetValue(null) is Point cap ? cap : Mouth;
        public Point Middle => Read<Point>("Midpoint");
        public Point Spring => Read<Point>("Source");
        public Point Heart => Read<Point>("Heart");
        public Point Vent => Read<Point>("Vent");
        public Point Rib(int i) => (Point)Call(map, "Rib", i);
        public Rectangle Bounds => Read<Rectangle>("Extent");
        public static Vector2 Feet(Point t) => new Vector2(t.X * 16 + 8, (t.Y + 1) * 16);
        public static Vector2 Stand(Point t) => Feet(t) - new Vector2(0, 21);
        public static bool InWorld(Vector2 p) => float.IsFinite(p.X) && float.IsFinite(p.Y) &&
            WorldGen.InWorld((int)(p.X / 16), (int)(p.Y / 16), 5);
    }

    void ReefMap()
    {
        var sea = new DeepMap();
        bool old = T.worldName == "DriftglassTrail";
        string seed = T.ActiveWorldFileData.SeedText;
        Write($"TREK-REEF-MAP world={T.worldName} seed={seed} size={T.maxTilesX}x{T.maxTilesY} " +
            $"legacy={old} present={sea.Present} extent={sea.Bounds} cap={sea.Cap} mouth={sea.Mouth} mid={sea.Middle} " +
            $"spring={sea.Spring} heart={sea.Heart} spawn={T.spawnTileX},{T.spawnTileY}");
        Check(!T.hardMode && !NPC.downedMoonlord && actor.width == 20 && actor.height == 42, "normal pre-hardmode start");
        var before = JipBytes(sea.System.NetSend);
        var tag = new TagCompound();
        sea.System.SaveWorldData(tag);
        Write($"TREK-REEF-SNAPSHOT keys={string.Join(",", tag.Select(k => k.Key).OrderBy(k => k, StringComparer.Ordinal))} outgoingBytes={before.Length}");
        if (sea.Present)
        {
            Rectangle b = sea.Bounds;
            Check(b.Left >= 8 && b.Top >= 8 && b.Right <= T.maxTilesX - 8 && b.Bottom <= T.maxTilesY - 8 &&
                b.Width > 0 && b.Height > 0 && (long)b.Width * b.Height <= 3_000_000, "bounded reef extent");
            SaveReliefMap(b);
        }
        var defects = new List<string>();
        // Snapshot in memory only. The world file is never opened by the test.
        using (var stream = new MemoryStream())
        {
            TagIO.ToStream(tag, stream, true);
            stream.Position = 0;
            var decoded = TagIO.FromStream(stream, true);
            if (decoded.ContainsKey("downsea.v1") != sea.Present ||
                sea.Present && !decoded.GetByteArray("downsea.v1").SequenceEqual(before))
                defects.Add("unexpected reef persistence");
        }
        InspectDocks(sea, defects);
        if (old == sea.Present)
            defects.Add(old ? "generated terrain in a legacy world" : "new biome missing");
        if (!old && !ReefFixtureReady())
            defects.Add("unexpected generator seed: " + seed);

        bool hard = T.hardMode, moon = NPC.downedMoonlord;
        try
        {
            for (int step = 0; step < 3; step++)
            {
                // Stage flags for a read-only hint comparison, not boss kills.
                T.hardMode = step > 0;
                NPC.downedMoonlord = step > 1;
                bool guided = sea.Guide(actor, out var guide);
                Write($"TREK-REEF-GUIDE stage={step} upwelling={sea.Up} chorus={sea.Song} " +
                    $"guided={guided} goal={guide / 16}");
                if (guided != sea.Present || guided && !DeepMap.InWorld(guide))
                    defects.Add("wrong guidance availability " + step);
                if (sea.Up || sea.Song)
                    defects.Add("progress flag alone must not awaken the ecosystem");
                if (sea.Present)
                    ReefGuidance(sea, step, defects);
            }
        }
        finally
        {
            T.hardMode = hard;
            NPC.downedMoonlord = moon;
        }
        for (int j = 0; j < 3; j++)
        {
            bool found = sea.Trail(actor.Center, j, out var goal);
            Write($"TREK-REEF-PIN feature={j} found={found} at={goal / 16}");
            if (found != sea.Present || found && !DeepMap.InWorld(goal))
                defects.Add("missing or invented trail " + j);
            else if (found)
            {
                int x = (int)(goal.X / 16), y = (int)(goal.Y / 16);
                var tile = T.tile[x, y + 1];
                bool baseMatches = j == 1 ? tile.LiquidType == LiquidID.Water &&
                    tile.LiquidAmount >= 96 && T.tile[x, y].LiquidAmount < 64 :
                    tile.HasUnactuatedTile && TileLoader.GetTile(tile.TileType)?.Name == (j == 0 ? "RootReef" : "WhaleBone");
                if (!baseMatches || sea.Tile(x, y) != j || !sea.Bounds.Contains(x, y))
                    defects.Add("trail " + j + " points at the wrong terrain");
            }
        }
        if (sea.Present)
        {
            if (sea.Cap != sea.Mouth)
                InspectWell(sea, defects);
            new ReefGrid(this, sea).Inspect(defects);
        }
        else
        {
            if (sea.Zone(actor.Center) != -1 || sea.Biome.IsBiomeActive(actor) ||
                sea.Tile(T.spawnTileX, T.spawnTileY) != -1)
                defects.Add("old world invented a district");
        }
        Check(before.SequenceEqual(JipBytes(sea.System.NetSend)) && Voyage.Progress == 0 &&
            Landfall.Stamps == 0 && Crossing.Completed == 0, "mapping never changes the world's earned state");
        Check(defects.Count == 0, "reef survey: " + string.Join("; ", defects));
        Write($"TREK-REEF-MAP-PASS world={T.worldName} geometryOnly=true old={old} stages=3");
    }

    // A thin fissure can border an old lake. An intact mining band may
    // hide exposure that would occur only AFTER the player removes it.
    // Player.Update is not a full-world liquid solver, so report the actual
    // adjoining faces and never certify an unmodelled wet edge as a dry cut.
    static int ReefExposure(DeepMap sea, Action<string> report)
    {
        if (sea.Cap == sea.Mouth) return 0;
        int[] tally = new int[4];
        int covered = 0;
        var spans = new List<string>();
        for (int side = -1; side <= 1; side += 2)
        {
            int x = sea.Cap.X + 2 * side;
            int first = -1, lastKind = -1;
            for (int y = sea.Cap.Y + 1; y <= sea.Mouth.Y + 1; y++)
            {
                int kind = -1;
                if (y <= sea.Mouth.Y)
                {
                    var tile = T.tile[x, y];
                    if (tile.LiquidAmount > 0)
                    {
                        if (tile.HasUnactuatedTile && T.tileSolid[tile.TileType] && !T.tileSolidTop[tile.TileType])
                            covered++;
                        else
                        {
                            kind = tile.LiquidType;
                            Check((uint)kind < tally.Length, "known adjacent liquid kind");
                            tally[kind]++;
                        }
                    }
                }
                if (lastKind == kind) continue;
                if (lastKind >= 0) spans.Add($"{x}:{first}..{y - 1}/{lastKind}");
                first = y;
                lastKind = kind;
            }
        }
        report($"TREK-REEF-RIM exposed={tally.Sum()} water={tally[LiquidID.Water]} lava={tally[LiquidID.Lava]} " +
            $"honey={tally[LiquidID.Honey]} shimmer={tally[LiquidID.Shimmer]} enclosed={covered} " +
            $"spans={(spans.Count == 0 ? "none" : string.Join(";", spans))}");
        return tally.Sum();
    }

    void InspectWell(DeepMap sea, List<string> defects)
    {
        Point cap = sea.Cap, foot = sea.Mouth;
        if (cap.X != foot.X || cap.Y >= foot.Y || !sea.Bounds.Contains(cap))
        {
            defects.Add("wind-well outside the saved survey");
            return;
        }
        // TileCollision regards even a 2 px overlap as a valid landing.
        // Record the actual margin separately: a visit to the nominal point
        // does not attest that an ordinary player has a stable landing.
        int supported = 0;
        for (int dx = -1; dx <= 1; dx++)
            if (WorldGen.SolidTile(foot.X + dx, foot.Y + 1))
                supported += dx == 0 ? 16 : 2;
        Write($"TREK-REEF-FOOTHOLD mouth={foot} solidPixels={supported}/20 edgeOnly={supported < 16}");
        var witness = new Player { active = true, whoAmI = 1, Center = DeepMap.Stand(cap) };
        if ((ReefGrid.Posture(cap.X * 2 + 1, cap.Y) & ReefPath.Ground) == 0 ||
            !sea.Guide(witness, out var aimed) || aimed != ReefPin(foot))
            defects.Add("missing physical cap or down-shaft bearing");
        // Eight empty cells are not enough: a covered cave is not a
        // surface well. Check the actual column for a substantial natural
        // roof. Also test whether there is an open line to a safe approach.
        int roof = 0, thickest = 0;
        for (int y = cap.Y - 1; y >= 24; y--)
        {
            var t = T.tile[cap.X, y];
            if (t.HasUnactuatedTile && T.tileSolid[t.TileType] && !T.tileSolidTop[t.TileType])
                thickest = Math.Max(thickest, ++roof);
            else roof = 0;
        }
        var sky = new ReefAir(foot);
        bool approach = sky.Path(cap.X, cap.Y + 1, out bool narrow) != null;
        Write($"TREK-REEF-CROWN cap={cap} longestRoof={thickest} flightLane={approach} narrow={approach && narrow}");
        if (thickest >= 24 || !approach)
            defects.Add("surface route to the cap is obstructed");
        if (ReefExposure(sea, Write) > 0)
            defects.Add("exposed liquid beside the planned cut: dry shaft not established");
        int bands = 0, last = cap.Y + 1, longest = 0, ores = 0, bad = 0;
        for (int y = cap.Y + 1; y <= foot.Y; y++)
        {
            int occupied = 0;
            for (int x = cap.X - 1; x <= cap.X + 1; x++)
            {
                var tile = T.tile[x, y];
                if (tile.LiquidAmount > 0 || tile.IsActuated || tile.HasActuator ||
                    tile.RedWire || tile.GreenWire || tile.BlueWire || tile.YellowWire)
                    bad++;
                if (!tile.HasUnactuatedTile) continue;
                occupied++;
                if (TileLoader.GetTile(tile.TileType)?.Name == "RootReef") continue;
                if ((bool)Call(typeof(KarstWorld), "Valuable", tile.TileType)) ores++;
                else bad++;
            }
            if (occupied == 0) continue;
            if (occupied != 3) bad++;
            longest = Math.Max(longest, y - last);
            last = y;
            bands++;
        }
        longest = Math.Max(longest, foot.Y + 1 - last);
        Write($"TREK-REEF-WELL depth={foot.Y - cap.Y} bands={bands} " +
            $"minerals={ores} peakDrop={longest} unexpected={bad}");
        if (bad != 0 || bands == 0 || longest > 25)
            defects.Add("shaft gap or contents not safe for a normal pick");
    }

    static Vector2 ReefPin(Point tile) => new(tile.X * 16 + 8, tile.Y * 16 + 8);

    void ReefGuidance(DeepMap sea, int stage, List<string> defects)
    {
        // Independent location queries. This player is not in Main.player and
        // never moves the traveller, acquires resources or issues controls.
        var witness = new Player { active = true, whoAmI = 1 };
        var rows = new List<string>();
        foreach (Point p in new[] { sea.Mouth, sea.Middle, sea.Spring, sea.Heart })
        {
            witness.Center = DeepMap.Stand(p);
            int zone = sea.Zone(witness.Center);
            bool guided = sea.Guide(witness, out Vector2 goal);
            Point expected = zone switch
            {
                -1 => sea.Mouth, 0 => sea.Middle,
                1 => stage == 0 ? sea.Heart : sea.Spring,
                2 => stage == 0 ? sea.Mouth : sea.Spring,
                _ => default
            };
            if (!guided || expected == default || goal != ReefPin(expected))
                defects.Add($"hint from {p} stage={stage} zone={zone} expected {expected}");
            rows.Add($"{zone}>{goal.X / 16f},{goal.Y / 16f}");
        }
        witness.dead = true;
        if (sea.Guide(witness, out _))
            defects.Add("dead traveller received a guide");
        Write($"TREK-REEF-HINT stage={stage} start=mouth/mid/spring/heart zones={string.Join(";", rows)}");
    }

    void InspectDocks(DeepMap sea, List<string> defects)
    {
        var anchor = new Dictionary<Vector2, int>();
        int[] regions = new int[4];
        int near = 0;
        for (int i = 0; i < 20; i++)
        {
            int region = (int)Call(typeof(Landfall), "Region", i);
            bool exists = Landfall.Site(i, out Vector2 here);
            if (!exists || !Landfall.SafeLanding(actor, here))
            {
                string why = exists ? "unsafe" : "absent";
                Write($"TREK-REEF-DOCK #{i + 1:00} region={region} {why} at={here / 16}");
                defects.Add($"#{i + 1:00} {why}");
                continue;
            }
            if (!anchor.TryAdd(here, i) && !(i == 15 && anchor[here] == 1))
                defects.Add($"#{i + 1:00} unplanned shared station");
            regions[region]++;
            // These are functional station-specific queries, not minimap dots.
            if (region == 0 && !KarstWorld.Inside(here))
                defects.Add($"#{i + 1:00} outside Karst");
            if (region == 1 && IsletPost.Origin(RelayLandfall.Shore(i)) == default)
                defects.Add($"#{i + 1:00} missing relay");
            if (region == 2 && !(bool)Call(typeof(Cloudbank), "InCity", here))
                defects.Add($"#{i + 1:00} outside city");
            int x = (int)(here.X / 16), y = (int)((here.Y + 21) / 16);
            int overlap = 0;
            for (int u = x - 20; u <= x + 20; u++)
                for (int v = y - 12; v <= y; v++)
                    if (sea.Tile(u, v) >= 0)
                        overlap++;
            if (overlap > 0)
                near++;
            if (sea.Zone(here) >= 0)
                defects.Add($"#{i + 1:00} new biome at old landing");
            Write($"TREK-REEF-DOCK #{i + 1:00} x={x} floor={y} region={region} overlap={overlap} safe=true");
        }
        int intact = Enumerable.Range(0, 5).Count(k => Cloudbank.Intact(Cloudbank.Berth(k), k, true));
        var islands = (List<Point>)typeof(ReefWorld).GetField("Survey", LocalStatic).GetValue(null);
        Write($"TREK-REEF-COEXIST logical={regions.Sum()} unique={anchor.Count} groups={string.Join("/", regions)} " +
            $"intactRiver={intact} relayPosts={Enumerable.Range(0, 4).Count(j => IsletPost.Origin(j) != default)} " +
            $"sky={string.Join(";", islands)} nearbyLandingBounds={near} karst={KarstWorld.Present} " +
            $"entrance={KarstWorld.Entrance} buried={KarstWorld.Buried}");
        if (anchor.Count != 19 || !regions.All(k => k == 5) || intact != 5 ||
            !KarstWorld.Present || islands.Count == 0)
            defects.Add("not all functional stations and sky reef retained");
    }

    // A map of only the isolated QA fixture. No shop, chest, character,
    // inventory, saved world or world metadata is emitted.
    void SaveReliefMap(Rectangle extent)
    {
        int x0 = Math.Max(8, Math.Min(extent.Left, T.spawnTileX) - 56);
        int x1 = Math.Min(T.maxTilesX - 8, Math.Max(extent.Right, T.spawnTileX) + 56);
        int top = 16, bottom = Math.Min(T.maxTilesY - 8, Math.Max(extent.Bottom, T.spawnTileY) + 40);
        string name = $"{T.worldName}-deep-{DateTime.UtcNow:yyyyMMdd-HHmmss-ffff}.txt.gz";
        using var file = new FileStream(Path.Combine(Log, name), FileMode.CreateNew, FileAccess.Write);
        using var gz = new GZipStream(file, CompressionLevel.Fastest);
        using var data = new StreamWriter(gz, new UTF8Encoding(false));
        data.WriteLine($"{x0} {top} {x1 - x0} {bottom - top}");
        var line = new char[x1 - x0];
        for (int y = top; y < bottom; y++)
        {
            for (int x = x0; x < x1; x++)
            {
                Tile tile = T.tile[x, y];
                int type = tile.TileType;
                line[x - x0] = tile.HasUnactuatedTile && T.tileRope[type] ? '|' :
                    tile.HasUnactuatedTile && T.tileSolidTop[type] ? '=' :
                    tile.HasUnactuatedTile && T.tileSolid[type] ? '#' :
                    tile.LiquidAmount == 0 ? '.' : tile.LiquidType switch
                    {
                        LiquidID.Lava => '!', LiquidID.Shimmer => '%', LiquidID.Honey => '+', _ => '~'
                    };
            }
            data.WriteLine(line);
        }
        Write($"TREK-REEF-MASK file={name} x={x0}..{x1 - 1} y={top}..{bottom - 1}");
    }
}
