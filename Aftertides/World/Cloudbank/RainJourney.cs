using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static Aftertides.Atlas;

namespace Aftertides;

// One run per player, not a lock on a whole server. It is intentionally not
// saved. The only durable state is the city's restored/returned lamps.
public sealed class RainJourney : ModPlayer
{
    public int Dock { get; internal set; } = -1;
    public bool Returning { get; internal set; }
    public int Part { get; internal set; }
    public int Pressure { get; internal set; }
    public int Hold { get; internal set; }
    public int Time { get; internal set; }
    public int Goal => Dock switch {
        1 => Returning ? 2 : 1, 2 => Returning ? 4 : 3, 3 => Returning ? 4 : 3, _ => 0
    };
    public int Setpoint => Returning && Part == 0 ? 23 : 73;
    internal Point Book;
    internal bool Welcomed;
    internal int Page, Cool, Outside, Sequence, Outbound;
    internal ushort Revision;
    internal void Select(int k)
    {
        Dock = k; Part = Hold = Time = Outside = 0;
        Pressure = Returning ? 92 : 12;
    }
    internal void Clear()
    {
        Returning = false; Select(-1);
    }
    void Reset()
    {
        Clear(); Book = default; Page = Cool = Sequence = Outbound = Revision = 0;
    }
    public override void PlayerDisconnect() => Reset();
    public override void OnEnterWorld() { Reset(); Welcomed = false; }
    public override void UpdateDead() => Reset();
    public override void PostUpdate()
    {
        if (Cool > 0) Cool--;
        if (Outbound > 0) Outbound--;
        if (Dock < 0) return;
        if (Main.netMode == NetmodeID.MultiplayerClient) {
            if (Player.whoAmI == Main.myPlayer && Dock == 2 && Time > 0)
                Time = Time % 168 + 1;
            return;
        }
        Cloudbank.Advance(Player);
    }
    public override void PreUpdateMovement()
    {
        if (Player.dead || Player.ghost || Player.pulley || Player.grappling[0] >= 0) return;
        int i = (int)(Player.Center.X / 16), j = (int)(Player.Center.Y / 16);
        if (!WorldGen.InWorld(i,j,2) || Main.tile[i,j].WallType != ModContent.WallType<UpflowWall>()) return;
        // Not a forced conveyor. Hold up to ride the current, release to fall,
        // or hold down to pass the ordinary wooden landings.
        Player.noFallDmg = true;
        Player.fallStart = (int)(Player.position.Y / 16);
        if (Player.controlUp && !Player.controlDown && !Player.frozen && !Player.stoned)
            Player.velocity.Y = MathHelper.Lerp(Player.velocity.Y, -6.3f, .33f);
    }
}

public sealed partial class Cloudbank
{
    const byte Knock = 101, State = 102, Note = 103;
    const int Window = 168;
    const byte Silent = 0, SetSail = 1, Continue = 2, Contact = 3, Depart = 4,
        Dawn = 5, Dusk = 6, Early = 7, Closed = 8, Chart = 9, Added = 10,
        Missing = 11, Occupied = 12, Spacing = 13, Unready = 14, Tip = 15, Scene = 16;
    static ushort revision;
    static bool Ready(Player p) => p != null && (uint)p.whoAmI < Main.maxPlayers && p.active && !p.dead && !p.ghost;
    static bool OtherVoyage(Player p) => Crossing.Running || p.GetModPlayer<SkyCrew>().Mission >= 0
        || p.GetModPlayer<HomeGuide>().Leg >= 0 || p.GetModPlayer<PostHand>().Route >= 0
        || p.GetModPlayer<KarstDiver>().Stage != 0;
    internal static void Tap(int i, int j)
    {
        if (Main.netMode == NetmodeID.Server || !WorldGen.InWorld(i,j,5)) return;
        Player p = Main.LocalPlayer;
        if (!Ready(p)) return;
        if (Main.netMode == NetmodeID.SinglePlayer) { Visit(p,i,j); return; }
        var h = p.GetModPlayer<RainJourney>();
        if (h.Outbound > 0) return;
        h.Outbound = 8;
        var m = ModContent.GetInstance<Aftertides>().GetPacket();
        m.Write(Knock); m.Write((ushort)i); m.Write((ushort)j); m.Send();
    }
    // No player id, completion, pressure, reward, elapsed time or answer can be
    // supplied in a client request. State and Note are host-to-owner only.
    public static bool ReadPacket(BinaryReader r, int opcode, int who)
    {
        if (opcode < Knock || opcode > Note) return false;
        long left = r.BaseStream.Length - r.BaseStream.Position;
        if (opcode == Knock) {
            if (left < 4) return true;
            int i = r.ReadUInt16(), j = r.ReadUInt16();
            if (Main.netMode == NetmodeID.Server && (uint)who < Main.maxPlayers) Visit(Main.player[who], i, j);
            return true;
        }
        if (Main.netMode != NetmodeID.MultiplayerClient || Main.myPlayer >= Main.maxPlayers || left < 2) return true;
        byte note = r.ReadByte(), k = r.ReadByte();
        if (note > Scene || k >= 5) return true;
        Player p = Main.LocalPlayer;
        var h = p.GetModPlayer<RainJourney>();
        if (opcode == State) {
            if (left < 8) return true;
            int dock = r.ReadByte() - 1, returning = r.ReadByte(), part = r.ReadByte(),
                pressure = r.ReadByte(), hold = r.ReadByte(), time = r.ReadByte();
            if (dock > 4 || returning > 1 || part > 3 || pressure > 100 || hold > 28 || time > Window) return true;
            h.Dock = dock; h.Returning = returning == 1; h.Part = part; h.Pressure = pressure;
            h.Hold = hold; h.Time = time;
        }
        if (note != Silent) Show(h, note, k);
        return true;
    }
    static void Publish(RainJourney h, byte note, int k, bool full = true)
    {
        if (Main.netMode == NetmodeID.SinglePlayer) { if (note != Silent) Show(h, note, k); return; }
        if (Main.netMode != NetmodeID.Server || Netplay.Clients?[h.Player.whoAmI]?.Socket?.IsConnected() != true) return;
        var m = ModContent.GetInstance<Aftertides>().GetPacket();
        m.Write(full ? State : Note); m.Write(note); m.Write((byte)k);
        if (full) {
            m.Write((byte)(h.Dock + 1)); m.Write((byte)(h.Returning ? 1 : 0));
            m.Write((byte)h.Part); m.Write((byte)h.Pressure); m.Write((byte)h.Hold); m.Write((byte)h.Time);
        }
        m.Send(h.Player.whoAmI);
    }
    static int Broken()
    {
        for (int k = 0; k < 5; k++) if (!Intact(berths[k], k, true)) return k;
        return -1;
    }
    static bool Spaced(Point point, int k)
    {
        for (int n = 0; n < 5; n++) {
            Point q = berths[n];
            if (n == k || q == default) continue;
            float d = Vector2.DistanceSquared(q.ToVector2(), point.ToVector2());
            if (d < 44*44 || d > 350*350) return false;
        }
        return true;
    }
    public static bool Visit(Player p, int i, int j)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || !Ready(p) || !WorldGen.InWorld(i,j,5)) return false;
        var h = p.GetModPlayer<RainJourney>();
        if (h.Cool > 0) return false;
        h.Cool = 8;
        Vector2 aim = new Vector2(i*16+8, j*16+8);
        if (Vector2.DistanceSquared(p.Center,aim) > 112*112 ||
            !Collision.CanHitLine(p.position,p.width,p.height,aim-Vector2.One*4,8,8)) return false;
        var t = Main.tile[i,j];
        if (!t.HasUnactuatedTile || TileLoader.GetTile(t.TileType) is not RiverMachine site) return false;
        int k = site.Dock;
        Point d = RiverMachine.Support(i,j);
        if (!Intact(d,k,true)) return false;
        if (d != berths[k]) {
            if (Intact(berths[k],k,false)) { Publish(h, Occupied, k, false); return false; }
            if (!Spaced(d,k)) { Publish(h, Spacing, k, false); return false; }
            berths[k] = d; revision++; Sync(); Publish(h, Added, k, false); return true;
        }
        if (h.Dock >= 0 && k == (h.Returning ? 4 : 0)) {
            h.Clear(); Publish(h, Depart, k); return true;
        }
        if (!Main.hardMode) { Publish(h, Early, k, false); return false; }
        if (OtherVoyage(p) || Busy()) { Publish(h, Closed, k, false); return false; }
        int broken = Broken();
        if (broken >= 0) { Publish(h, Missing, broken, false); return false; }
        if (h.Dock < 0) {
            if (k != 0 && k != 4) { Publish(h, Scene, k, false); return true; }
            if (k == 4 && !Restored) { Publish(h, Unready, k, false); return false; }
            h.Returning = k == 4; h.Revision = revision; h.Select(h.Returning ? 3 : 1);
            Publish(h, SetSail, k); return true;
        }
        if (h.Revision != revision) { h.Clear(); Publish(h, Depart, k); return false; }
        if (h.Dock != k) { Publish(h, Chart, h.Dock, false); return false; }
        if (k != 0 && k != 4) { Publish(h, Tip, k, false); return true; }
        // Arriving here requires all three in-world trials, in order.
        bool home = h.Returning;
        if ((home && k != 0) || (!home && k != 4)) return false;
        h.Clear();
        var source = p.GetSource_Misc("HangingRiver");
        Item.NewItem(source, p.Hitbox, ModContent.ItemType<RainSpar>(), home ? 12 : 8);
        Item.NewItem(source, p.Hitbox, home ? ModContent.ItemType<MoonScale>() : ModContent.ItemType<SunScale>());
        if ((!home && !Restored) || (home && !Returned)) {
            Restored = true; if (home) Returned = true; Sync();
        }
        Publish(h, home ? Dusk : Dawn, k); return true;
    }

    // These are used by both the host's collision test and the local drawing.
    // The well loops; missing one never spends a life or restarts a trip.
    public static Vector2 Mark(int dock, int part, bool home, int time)
    {
        if ((uint)dock >= 5) return Vector2.Zero;
        Vector2 baseAt = Pier(berths[dock]);
        if (dock == 2) {
            float t = Math.Clamp(time / (float)Window, 0f, 1f);
            float progress = home ? 1f - t : t;
            float off = part switch { 0 => -130, 1 => 110, 2 => -24, _ => -168 };
            float wave = MathF.Sin(MathHelper.TwoPi*t + part*1.8f);
            return baseAt + new Vector2(off + wave*(home ? 43 : 29), -19 - progress * 170);
        }
        if (dock == 3) {
            Vector2 offset = (home,part) switch {
                (false,0) => new(-158,-30), (false,1) => new(0,-100), (false,_) => new(158,-30),
                (true,0) => new(165,-32), (true,1) => new(58,-122),
                (true,2) => new(-138,-95), _ => new(0,-27)
            };
            return baseAt + offset;
        }
        return baseAt - new Vector2(0, 26);
    }
    public static void Advance(Player p)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || !Ready(p)) return;
        var h = p.GetModPlayer<RainJourney>();
        int k = h.Dock;
        if ((uint)k >= 5) return;
        int tick = ++h.Sequence;
        if (tick % 30 == 1) {
            h.Outside = InCity(p.Center) ? 0 : h.Outside + 1;
            if (h.Outside >= 26 || h.Revision != revision || !Main.hardMode || Broken() >= 0 ||
                OtherVoyage(p) || Busy()) {
                h.Clear(); Publish(h, Depart, k); return;
            }
        }
        if (k == 0 || k == 4 || berths[k] == default) return;
        var pos = p.Center - Pier(berths[k]);
        bool onSite = MathF.Abs(pos.X) <= 322 && pos.Y < 0 && pos.Y >= -265;
        if (!onSite) {
            if (h.Time != 0 || h.Hold != 0) { h.Time = h.Hold = 0; Publish(h, Silent, k); }
            return;
        }
        h.Time = h.Time % Window + 1;
        bool success = false;
        if (k == 1) {
            // Two pedals and a brake. Walk onto the middle brake at the right
            // pressure instead of waiting on a single glowing spot.
            bool floor = pos.Y >= -43 && pos.Y <= -8 && !p.mount.Active;
            if (floor && MathF.Abs(pos.X) >= 48 && MathF.Abs(pos.X) <= 160 && tick % 2 == 0)
                h.Pressure = Math.Clamp(h.Pressure + Math.Sign(pos.X), 0, 100);
            bool good = Math.Abs(h.Pressure - h.Setpoint) <= 10;
            h.Hold = floor && MathF.Abs(pos.X) < 43 && good ? h.Hold + 1 : 0;
            success = h.Hold >= 28;
        }
        else {
            float radius = k == 2 ? 40f : 35f;
            var target = Mark(k,h.Part,h.Returning,h.Time);
            if (Vector2.DistanceSquared(p.Center, target) <= radius*radius &&
                Collision.CanHitLine(p.position,p.width,p.height,target-Vector2.One*4,8,8))
                success = true;
        }
        if (success) {
            h.Part++; h.Hold = h.Time = 0;
            if (h.Part == h.Goal) {
                h.Select(k + (h.Returning ? -1 : 1));
                Publish(h, Continue, k);
            }
            else Publish(h, Contact, k);
        }
        else if (h.Time == 1 || (k == 1 && tick % 8 == 0) || (k == 2 && tick % 42 == 0))
            Publish(h, Silent, k);
    }
}
