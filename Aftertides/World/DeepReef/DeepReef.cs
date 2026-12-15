using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace Aftertides;

// Tile addresses name the empty cell containing the player's boots. The support
// starts a cell below. Air pockets name the *first dry cell* above real water.
public sealed partial class DeepReef : ModSystem
{
    public static Rectangle Extent { get; private set; }
    public static bool Present => Extent.Width > 0 && Extent.Height > 0;
    public static Point Mouth { get; private set; }
    public static Point Midpoint { get; private set; }
    public static Point Source { get; private set; }
    public static Point Heart { get; private set; }
    public static Point Vent => Present ? new Point(Source.X + 11,Source.Y + 8) : default;
    public static Point Rib(int index) => (uint)index < 3 && index < Tracks[2].Count ? Tracks[2][index] : default;
    public static bool Upwelling { get; private set; }
    public static bool Chorus { get; private set; }

    static readonly List<Point>[] Tracks = { new(), new(), new() };
    static readonly List<Rectangle> Wells = new();
    internal static Rectangle Whale { get; private set; }
    internal static IReadOnlyList<Point> Signs(int band) => Tracks[band];
    internal static Vector2 World(Point p) => new(p.X * 16 + 8, p.Y * 16 + 8);
    internal static int Stone(int band) => band switch {
        0 => ModContent.TileType<RootReef>(), 1 => ModContent.TileType<Breathstone>(), _ => ModContent.TileType<WhaleBone>()
    };
    internal static int Veil(int band) => band switch {
        0 => ModContent.WallType<RootVeil>(), 1 => ModContent.WallType<LagoonVeil>(), _ => ModContent.WallType<OssuaryVeil>()
    };

    static int StoneBand(Tile t)
    {
        if (!t.HasUnactuatedTile || t.TileType < TileID.Count) return -1;
        int type = t.TileType;
        return type == Stone(0) ? 0 : type == Stone(1) ? 1 : type == Stone(2) ? 2 : -1;
    }
    static int WallBand(int x, int y)
    {
        int type = Main.tile[x,y].WallType;
        if (type < WallID.Count) return -1;
        return type == Veil(0) ? 0 : type == Veil(1) ? 1 : type == Veil(2) ? 2 : -1;
    }

    // The survey rectangle encloses holes and protected ruins. It is never the
    // biome predicate. Walls and actual beds remain the source of truth.
    public static int ZoneAt(Vector2 worldPosition) =>
        AtTile((int)(worldPosition.X / 16), (int)(worldPosition.Y / 16));

    static int SurveyBand(int x,int y)
    {
        if (!Extent.Contains(x,y) || !WorldGen.InWorld(x,y,5)) return -1;
        int native = WallBand(x,y);
        if (native >= 0) return native;
        for (int d = 1; d <= 4; d++)
            foreach (Point dir in Cardinal)
            {
                native = WallBand(x + dir.X * d, y + dir.Y * d);
                if (native >= 0) return native;
            }
        return -1;
    }

    public static int AtTile(int x, int y)
    {
        if (!WorldGen.InWorld(x,y,15)) return -1;
        int native=SurveyBand(x,y);
        if (native>=0) return native;

        // Count the actual 25 x 15 neighbourhood. A sparse player-built bed
        // can avoid every point of a lattice used for early rejection. Stop
        // only when even filling all the remaining slots cannot reach 64.
        Span<int> count = stackalloc int[3]; count.Clear();
        int roots=Stone(0), breath=Stone(1), bone=Stone(2), high=0;
        for (int i = -12; i <= 12; i++)
        {
            if(high+(13-i)*15<64) return -1;
            for (int j = -7; j <= 7; j++)
            {
                var block=Main.tile[x+i,y+j];
                if(!block.HasUnactuatedTile) continue;
                int type=block.TileType;
                int b=type==roots?0:type==breath?1:type==bone?2:-1;
                if (b>=0) high=Math.Max(high,++count[b]);
            }
        }
        int best = count[0] >= count[1] ? 0 : 1;
        if (count[2] > count[best]) best = 2;
        return count[best] >= 64 ? best : -1;
    }

    static readonly Point[] Cardinal = { new(0,-1), new(-1,0), new(1,0), new(0,1) };
    internal static bool Open(int x,int y)
    {
        Tile t = Main.tile[x,y];
        return !t.HasUnactuatedTile || !Main.tileSolid[t.TileType] || Main.tileSolidTop[t.TileType];
    }

    internal static bool Survives(Point p, int band)
    {
        if (!Extent.Contains(p) || WallBand(p.X,p.Y) != band || !Open(p.X,p.Y)) return false;
        if (band != 1) return StoneBand(Main.tile[p.X,p.Y+1]) == band;
        Tile wet = Main.tile[p.X,p.Y+1];
        return wet.LiquidType == LiquidID.Water && wet.LiquidAmount >= 96 &&
            Main.tile[p.X,p.Y].LiquidAmount < 64 && Open(p.X,p.Y-1);
    }

    public static bool Trail(Vector2 origin, int feature, out Vector2 point)
    {
        point = default;
        if ((uint)feature > 2 || !Present) return false;
        float nearest = float.MaxValue;
        foreach (var p in Tracks[feature])
        {
            Vector2 spot = World(p);
            float d = Vector2.DistanceSquared(spot, origin);
            if (d >= nearest || !Survives(p,feature)) continue;
            // A nearby vertical air pocket is cheaper to reach than an air
            // pocket behind a closed divide in a neighbouring pool.
            if (feature == 1 && d < 64 * 64 * 256 && !Collision.CanHitLine(origin,2,2,spot,2,2))
                d += 24 * 24 * 256;
            if (d < nearest) { nearest = d; point = spot; }
        }
        return nearest < float.MaxValue;
    }

    static bool InCut(Player player) => Math.Abs(player.Center.X-World(Cap).X)<74 &&
        player.Center.Y>=World(Cap).Y-80 && player.Center.Y<World(Mouth).Y-64;

    public static bool TryGuide(Player player, out Vector2 worldPosition)
    {
        worldPosition = default;
        if (!Present || player == null || !player.active || player.dead) return false;
        // A hand-built bed can sustain a biome and its sound, not advance
        // the route through a mountain. Outside the surveyed walls the
        // first destination remains the open-air cap, even on a 64-tile bed.
        Point cell=player.Center.ToTileCoordinates();
        int zone=SurveyBand(cell.X,cell.Y);
        Point p = InCut(player) ? Mouth : zone switch {
            < 0 => Cap,
            0 => Midpoint,
            1 when Main.hardMode && !Upwelling => Source,
            2 when Main.hardMode && !Upwelling => Source,
            2 when !NPC.downedMoonlord || Chorus => Mouth,
            _ => Heart
        };
        worldPosition = World(p);
        return true;
    }

    // Empty local worlds may have no ModSystem tag at all. In multiplayer
    // an untouched static field is NOT an answer from the host. Commit the
    // UI's source only together with a validated survey (including false).
    enum Evidence : byte { None, Local, Reply, Unreadable }
    static Evidence coastEvidence;

    static void ClearReef()
    {
        coastEvidence=Evidence.None;
        ForgetGarden();
        Mouth = Midpoint = Source = Heart = default;
        Whale = Extent = default;
        Upwelling = Chorus = false;
        Wells.Clear();
        foreach (var t in Tracks) t.Clear();
    }
    public override void ClearWorld() => ClearReef();
    public override void OnWorldUnload() => ClearReef();
    public override void PostWorldLoad()
    {
        if (Main.netMode!=NetmodeID.MultiplayerClient && coastEvidence==Evidence.None)
            coastEvidence=Evidence.Local;
    }

    const string SaveKey = "downsea.v1";
    public override void SaveWorldData(TagCompound tag)
    {
        if (!Present) return;
        using var data = new MemoryStream();
        using var w = new BinaryWriter(data);
        WriteSurvey(w);
        tag[SaveKey] = data.ToArray();
    }
    public override void LoadWorldData(TagCompound tag)
    {
        ClearReef();
        if (!tag.ContainsKey(SaveKey)) { coastEvidence=Evidence.Local; return; }
        coastEvidence=Evidence.Unreadable;
        if (tag[SaveKey] is not byte[] raw || raw.Length<1) return;
        using var r = new BinaryReader(new MemoryStream(raw,false));
        ReadSurvey(r, true);
    }
    public override void NetSend(BinaryWriter writer) => WriteSurvey(writer);
    public override void NetReceive(BinaryReader reader) => ReadSurvey(reader);
    static void WriteSurvey(BinaryWriter w)
    {
        w.Write(Present);
        if (!Present) return;
        void Put(Point p) { w.Write((short)p.X); w.Write((short)p.Y); }
        void Rect(Rectangle rect) { Put(new Point(rect.X,rect.Y)); Put(new Point(rect.Width,rect.Height)); }
        Rect(Extent); Rect(Whale);
        Put(Mouth); Put(Midpoint); Put(Source); Put(Heart);
        w.Write(Upwelling); w.Write(Chorus);
        foreach (var t in Tracks)
        {
            w.Write(checked((byte)t.Count));
            foreach (var p in t) Put(p);
        }
        w.Write(checked((byte)Wells.Count));
        foreach (var rect in Wells) Rect(rect);
    }
    static void ReadSurvey(BinaryReader r, bool standalone = false)
    {
        // A damaged incoming snapshot must not partially replace a good one.
        bool flag() { int value = r.ReadByte(); if (value > 1) throw new InvalidDataException(); return value != 0; }
        Point Get() => new(r.ReadInt16(),r.ReadInt16());
        Rectangle Rect() { Point a = Get(), b = Get(); return new(a.X,a.Y,b.X,b.Y); }
        try
        {
            Evidence sourceKind=standalone ? Evidence.Local : Evidence.Reply;
            if (!flag())
            {
                if (standalone && r.BaseStream.Position!=r.BaseStream.Length) return;
                ClearReef();
                coastEvidence=sourceKind;
                return;
            }
            Rectangle extent = Rect(), whale = Rect();
            Point mouth = Get(), mid = Get(), source = Get(), heart = Get();
            bool flowing = flag(), singing = flag();
            bool valid = extent.Width > 0 && extent.Height > 0 && extent.Left > 20 && extent.Top > 20
                && extent.Right < Main.maxTilesX - 20 && extent.Bottom < Main.maxTilesY - 20
                && extent.Contains(mouth) && extent.Contains(mid) && extent.Contains(source)
                && extent.Contains(new Point(source.X + 11,source.Y + 8))
                && extent.Contains(heart) && extent.Contains(whale) && whale.Width > 0 && whale.Height > 0
                && (!singing || flowing);
            var groups = new Point[3][];
            for (int i = 0; i < 3; i++)
            {
                int n = r.ReadByte();
                groups[i] = new Point[n];
                valid &= n >= (i == 2 ? 3 : 1);
                for (int j = 0; j < n; j++) { var p = Get(); valid &= extent.Contains(p); groups[i][j] = p; }
            }
            var shafts = new Rectangle[r.ReadByte()];
            var columns = new HashSet<Rectangle>();
            for (int i = 0; i < shafts.Length; i++)
            {
                var a = Rect();
                shafts[i] = a;
                valid &= extent.Contains(a) && a.Height>0;
                // Historical v1 stores only three-wide climbing columns.
                // Crown-bearing v1 adds one five-wide registration envelope
                // at index zero. A shifted cap must not fall back to Mouth.
                if(a.Width==5)
                    valid &= i==0 && a.X+2==mouth.X && a.Bottom==mouth.Y+1 && a.Y<mouth.Y;
                else
                    valid &= a.Width==3 && a.Height>=19 && (a.Height-3)%8==0 && columns.Add(a);
            }
            valid &= columns.Count is >=1 and <=48;
            if (!valid || groups[0][0]!=mouth || groups[1][0]!=new Point(source.X+11,source.Y) ||
                groups[2].Length!=3 || groups[2][0]!=heart || standalone && r.BaseStream.Position!=r.BaseStream.Length) return;
            int previous=whale.Left-1;
            foreach(Point rib in groups[2])
            {
                if(!whale.Contains(rib) || rib.Y!=whale.Bottom-1 || rib.X<=previous)return;
                previous=rib.X;
            }
            ForgetGarden();
            Extent = extent; Whale = whale;
            Mouth = mouth; Midpoint = mid; Source = source; Heart = heart;
            Upwelling = flowing; Chorus = singing;
            for (int i = 0; i < 3; i++) { Tracks[i].Clear(); Tracks[i].AddRange(groups[i]); }
            Wells.Clear(); Wells.AddRange(shafts);
            coastEvidence=sourceKind;
        }
        catch (EndOfStreamException) { }
        catch (InvalidDataException) { }
    }
}

public sealed class DeepReefBiome : ModBiome
{
    public override string BestiaryIcon => "Aftertides/Assets/DeepReef/Block1";
    public override string BackgroundPath => "Aftertides/Assets/ReefSky";
    public override SceneEffectPriority Priority => SceneEffectPriority.BiomeMedium;
    public override bool IsBiomeActive(Player player) => DeepReef.ZoneAt(player.Center) >= 0;
}
