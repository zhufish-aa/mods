using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace Aftertides;

public sealed partial class SkyRelay
{
    // Called after Navigator's existing five-note answer, never instead of it.
    // We can't initiate an answer, alter charge/cooldown or erase vanilla shots.
    public static void OnCounter(Player p, TideLord conductor)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || !Alive(p) || conductor?.NPC == null ||
            !conductor.NPC.active || conductor.NPC.ModNPC != conductor) return;
        var h = p.GetModPlayer<SkyCrew>();
        BreakOff(p.GetModPlayer<HomeGuide>());
        int r = CounterRoute(p);
        if (r < 0 || h.Flight > 0) return;
        End(h);
        h.Pilot = conductor;
        h.Verse = (int)conductor.NPC.ai[1];
        h.Song = r;
        h.Flight = SkyCrew.Limit(r);
        h.Stage = h.Cuts = 0;
        h.Pin = h.Nail = h.Knot = p.Center;
        h.Face = p.direction < 0 ? -1 : 1;
        h.Gravity = p.gravDir < 0 ? -1 : 1;
        SendTail(h);
    }

    const int TailSize = 32;
    internal static void SendTail(SkyCrew h)
    {
        if (Main.netMode != NetmodeID.Server || !Wired(h.Player) || h.Pilot == null) return;
        var m = Wire(Tail);
        m.Write((byte)h.Song); m.Write((byte)h.Flight); m.Write((byte)h.Cuts); m.Write((byte)h.Stage);
        m.Write((byte)h.Pilot.NPC.whoAmI); m.Write((byte)h.Verse);
        m.Write((sbyte)h.Face); m.Write((sbyte)h.Gravity);
        m.Write(h.Pin.X); m.Write(h.Pin.Y);
        m.Write(h.Nail.X); m.Write(h.Nail.Y);
        m.Write(h.Knot.X); m.Write(h.Knot.Y);
        m.Send(h.Player.whoAmI);
    }

    static void ReceiveTail(BinaryReader r, SkyCrew h)
    {
        int song = r.ReadByte(), ticks = r.ReadByte(), cuts = r.ReadByte(), stage = r.ReadByte();
        int slot = r.ReadByte(), verse = r.ReadByte(), face = r.ReadSByte(), gravity = r.ReadSByte();
        var pin = new Vector2(r.ReadSingle(), r.ReadSingle());
        var nail = new Vector2(r.ReadSingle(), r.ReadSingle());
        var knot = new Vector2(r.ReadSingle(), r.ReadSingle());
        if (slot >= Main.maxNPCs || song > 7 || ticks > SkyCrew.Limit(song) || cuts > SkyCrew.Cap(song) ||
            stage > 2 || Math.Abs(face) != 1 || Math.Abs(gravity) != 1 ||
            !float.IsFinite(pin.X + pin.Y + nail.X + nail.Y + knot.X + knot.Y)) return;
        if (ticks == 0) { h.Flight = 0; h.Pilot = null; return; }
        if (Main.npc[slot].ModNPC is not TideLord pilot) return;
        h.Pilot = pilot; h.Verse = verse;
        h.Song = song; h.Flight = ticks; h.Cuts = cuts; h.Stage = stage;
        h.Pin = pin; h.Nail = nail; h.Knot = knot;
        h.Face = face; h.Gravity = gravity;
    }
}

// The drawing code consumes the same segments that test hit distance; a
// dotted guide and an active ribbon are never interchangeable.
internal readonly struct SkyArc
{
    internal readonly Vector2 A, B, C;
    internal readonly float Reach;
    internal readonly bool Triangle;
    internal SkyArc(Vector2 a, Vector2 b, float r, Vector2? c = null)
    {
        A = a; B = b; C = c ?? b; Reach = r; Triangle = c.HasValue;
    }
    internal static float Distance2(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 span = b - a;
        float t = MathHelper.Clamp(Vector2.Dot(p - a, span) / Math.Max(.001f, span.LengthSquared()), 0f, 1f);
        return Vector2.DistanceSquared(p, a + t * span);
    }
    internal bool Catches(Vector2 p)
    {
        float rr = Reach * Reach;
        return Reach > 0 && (Distance2(p, A, B) <= rr ||
            Triangle && (Distance2(p, B, C) <= rr || Distance2(p, C, A) <= rr));
    }
}

public sealed partial class SkyCrew
{
    public int Flight { get; internal set; }
    public int Stage { get; internal set; }
    public int Cuts { get; internal set; }
    internal TideLord Pilot;
    internal int Verse, Song, Face, Gravity;
    internal Vector2 Pin, Nail, Knot;
    internal static int Limit(int r) => r switch
    {
        0 => 60, 1 => 168, 2 => 96, 3 => 144, 4 => 132, 5 => 162, 6 => 198, _ => 204
    };
    internal static int Cap(int r) => r switch { 0 or 2 => 4, 4 => 3, 6 => 7, 7 => 8, _ => 5 };
    internal Vector2 FarStar => Pin - new Vector2(112 * Face, 0);
    internal Vector2 NearStar => Pin + new Vector2(112 * Face, 0);
    internal Vector2 Bird => Pin + new Vector2(Face * (35 + 7 * (Limit(0) - Flight)), 0);

    void CatchTurn()
    {
        Vector2 here = Player.Center, drift = here - Pin;
        float dist = drift.LengthSquared();
        switch (Song)
        {
            case 1: // Return to the nest after vacating it.
                if (Stage == 0 && dist >= 112 * 112) Stage = 1;
                else if (Stage == 1 && dist <= 54 * 54) FinishLine(14);
                break;
            case 3: // Cast the second lamp in any direction.
                if (Stage == 0 && dist >= 152 * 152)
                {
                    Nail = Pin + drift.SafeNormalize(Vector2.UnitX) * 152;
                    FinishLine(72);
                }
                break;
            case 5: // Dive, then brake, rather than simply reversing the updraft.
                if (Stage == 0 && drift.Y * Gravity >= 76) Stage = 1;
                if (Stage == 1 && Player.velocity.Y * Gravity <= .65f)
                {
                    Nail = here;
                    FinishLine(24);
                }
                break;
            case 6: // Visit either of two fixed stars, then the other.
                if (Stage == 0)
                {
                    if (Vector2.DistanceSquared(here, FarStar) <= 42 * 42)
                    {
                        Face = -Face;
                        Stage = 1;
                    }
                    else if (Vector2.DistanceSquared(here, NearStar) <= 42 * 42) Stage = 1;
                }
                else if (Stage == 1 && Vector2.DistanceSquared(here, FarStar) <= 42 * 42) FinishLine(20);
                break;
            case 7: // A genuine corner. Backtracking along the same line won't tie the knot.
                if (Stage == 0 && dist >= 114 * 114)
                {
                    Nail = here;
                    Stage = 1;
                }
                else if (Stage == 1)
                {
                    var u = Nail - Pin;
                    var v = here - Nail;
                    float cross = u.X * v.Y - u.Y * v.X;
                    if (v.LengthSquared() >= 114 * 114 &&
                        cross * cross >= .2025f * u.LengthSquared() * v.LengthSquared())
                    {
                        Knot = here;
                        FinishLine(38);
                    }
                }
                break;
        }
    }

    void FinishLine(int duration)
    {
        Stage = 2;
        Flight = Math.Min(duration, Flight);
    }

    internal SkyArc Shape()
    {
        Vector2 here = Player.Center;
        var x = Vector2.UnitX;
        var y = Vector2.UnitY;
        switch (Song)
        {
            case 0:
                return new(Bird - x * (42 * Face), Bird, 22);
            case 1 when Stage == 2:
                return new(Pin, Pin, 125);
            case 2 when (here.X - Pin.X) * Face <= 144 && Vector2.DistanceSquared(here, Pin) <= 296 * 296:
                var wall = Pin + x * (144 * Face);
                return new(wall - y * 114, wall + y * 114, 12);
            case 3 when Stage == 2:
                return new(Pin, Nail, 18);
            case 4 when Player.velocity.Y * Gravity < -.6f && (here.Y - Pin.Y) * Gravity < -28:
                var brow = here - y * (38 * Gravity);
                return new(brow - x * 61, brow + x * 61, 22);
            case 5 when Stage == 2:
                return new(Nail, new Vector2(Nail.X, Pin.Y - Gravity * 220), 27);
            case 6 when Stage == 2:
                return new(Pin - x * 275, Pin + x * 275, 26);
            case 7 when Stage == 2:
                return new(Pin, Nail, 22, Knot);
            default:
                return default;
        }
    }

    internal void Fly()
    {
        bool client = Main.netMode == NetmodeID.MultiplayerClient;
        var npc = Pilot?.NPC;
        if (!SkyRelay.Alive(Player) || npc == null || !npc.active || npc.ModNPC != Pilot ||
            (int)npc.ai[1] != Verse || Vector2.DistanceSquared(Player.Center, npc.Center) > 2450 * 2450 ||
            Vector2.DistanceSquared(Player.Center, Pin) > 810 * 810 && Stage < 2 ||
            !client && !SkyRelay.StillBound(Player, Style, Song))
        {
            Flight = 0; SkyRelay.SendTail(this); Pilot = null;
            return;
        }
        if (client) { Flight--; return; }
        int prior = Stage, prev = Cuts;
        CatchTurn();
        var arc = Shape();
        if (arc.Reach > 0)
        {
            foreach (var shot in Main.ActiveProjectiles)
            {
                if (shot.ModProjectile is StormHazard energy) {
                    if (!energy.Answerable(npc.whoAmI)) continue;
                } else if (shot.ModProjectile is not Echo note || !note.Answerable(npc.whoAmI)) continue;
                if (Song == 2 && shot.velocity.X * Face >= 0) continue;
                if (!arc.Catches(shot.Center)) continue;
                Pilot.InDuet = true;
                if (!Main.dedServ) Flourish.Bloom(shot.Center, IsletPost.Tint(Song / 2), 1.05f);
                shot.Kill();
                if (++Cuts >= Cap(Song)) { Flight = 1; break; }
            }
        }
        if (--Flight == 0 || prior != Stage || Cuts != prev || Flight % 30 == 0) SkyRelay.SendTail(this);
        if (Flight == 0) Pilot = null;
    }
}
