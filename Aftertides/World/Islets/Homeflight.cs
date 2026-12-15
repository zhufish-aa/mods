using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace Aftertides;

// A short playable epilogue on the post itself. All targets fit inside the
// nine-by-eight station, including a station in a low-ceilinged old house.
// There is no target-id or completion message a client can send.
public sealed partial class Homeflight : ModSystem
{
    public static bool Knotted { get; private set; }
    internal static void Arrived()
    {
        if (Knotted || Main.netMode == NetmodeID.MultiplayerClient) return;
        Knotted = true;
        if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.WorldData);
    }
    public override void ClearWorld() => Knotted = false;
    public override void SaveWorldData(TagCompound tag) { if (Knotted) tag["joined"] = true; }
    public override void LoadWorldData(TagCompound tag) => Knotted = tag.GetBool("joined");
    public override void NetSend(BinaryWriter w) => w.Write(Knotted);
    public override void NetReceive(BinaryReader r) => Knotted = r.ReadBoolean();
}

public sealed class HomeGuide : ModPlayer
{
    public int Leg { get; internal set; } = -1;
    public int Part { get; internal set; }
    public int Score { get; internal set; }
    public bool Paired { get; internal set; }
    internal bool RememberPair;
    internal int Shore, Cooldown, Join = 300, Ticks, Side, Applause, Restore;
    internal Point At;
    internal int Branch => SkyRelay.Choice(Leg);
    internal int Flame => (int)MathF.Round(43 * MathF.Sin(Ticks * .042f));

    public override void SaveData(TagCompound t)
    {
        if (RememberPair) t["returning"] = true;
    }
    public override void LoadData(TagCompound t) => RememberPair = t.GetBool("returning");
    void Reset()
    {
        Leg = -1; Part = Score = Ticks = Cooldown = Applause = Restore = 0;
        Join = 300; Paired = false; At = default;
    }
    public override void PlayerDisconnect() => Reset();
    public override void OnEnterWorld()
    {
        Reset();
        if (RememberPair && Homeflight.Knotted) Restore = 120;
    }
    public override void UpdateDead()
    {
        if (Leg >= 0 && Main.netMode != NetmodeID.MultiplayerClient) SkyRelay.BreakOff(this);
        Leg = -1; Applause = Cooldown = 0;
    }

    // Only the host looks at the actor's movement to advance a chapter.
    // Near the lantern its hands are visibly filling; a missed jump or
    // missed light merely invites another attempt rather than a forced reset.
    internal bool MoveHome()
    {
        var delta = Player.Center - SkyRelay.Apron(At);
        float x = delta.X, y = delta.Y;
        bool deck = MathF.Abs(y) <= 20;
        bool still = MathF.Abs(Player.velocity.X) < .9f;
        switch (Branch)
        {
            case 0: // Pull the loose end along the deck, west to east.
                if (Part == 0 && deck && x is >= -72 and <= -33) Part = 1;
                if (Part == 1 && deck) Score = Math.Clamp((int)(x + 44), 0, 88);
                return Part == 1 && deck && x is >= 41 and <= 72;
            case 1: // Let the chicks approach. Running scatters them.
                Score = deck && still && x is >= 27 and <= 67 ? Score + 1 : Math.Max(0, Score - 2);
                return Score >= 30;
            case 2: // Follow the pool to both shores. Idling in the centre
                    // can catch a glimmer but can never light the lamp.
                int beam = Flame;
                if (deck && MathF.Abs(x - beam) <= 19)
                {
                    if (Part == 0 && x >= 22 && beam >= 22) Part = 1;
                    if (Part == 1 && x <= -22 && beam <= -22) Part = 2;
                    Score = Math.Min(Part == 0 ? 8 : Part == 1 ? 28 : 42, Score + 1);
                }
                return Part == 2 && Score >= 42;
            case 3: // Either lantern can lead. Cross through the central beam.
                if (!deck) return false;
                if (Part == 0 && MathF.Abs(x) is >= 32 and <= 68)
                {
                    Side = Math.Sign(x); Part = 1;
                }
                if (Part == 1 && MathF.Abs(x) <= 19) Part = 2;
                return Part == 2 && x * Side is >= -68 and <= -32;
            case 4: // Lift a breath from the left bowl on the way up.
                if (Part == 0 && deck && x is >= -68 and <= -17) Part = 1;
                return Part == 1 && x is >= -68 and <= -17 && y < -37 && Player.velocity.Y < -.45f;
            case 5: // Catch a descending bubble over the other bowl.
                if (Part == 0 && y < -40) Part = 1;
                return Part == 1 && x is >= 17 and <= 68 && y is >= -34 and <= 15 && Player.velocity.Y >= 0;
            case 6: // The single line runs west, through the high star, east.
                if (Part == 0 && deck && x is >= -68 and <= -29) Part = 1;
                if (Part == 1 && MathF.Abs(x) < 25 && y < -36) Part = 2;
                return Part == 2 && deck && x is >= 29 and <= 68;
            case 7: // Mirror flight ends together, quietly, on the middle plank.
                if (Part == 0 && deck && MathF.Abs(x) is >= 32 and <= 68) Part = 1;
                if (Part == 1 && MathF.Abs(x) < 24 && y < -36) Part = 2;
                if (Part == 2) Score = deck && MathF.Abs(x) <= 19 && still ? Score + 1 : 0;
                return Score >= 24;
            default:
                return false;
        }
    }

    public override void PostUpdate()
    {
        bool client = Main.netMode == NetmodeID.MultiplayerClient;
        if (client && Player.whoAmI != Main.myPlayer) return;
        if (Applause > 0) Applause--;
        if (Cooldown > 0) Cooldown--;
        if (Join > 0) Join--;
        if (Restore > 0 && Main.netMode != NetmodeID.Server)
        {
            Restore--;
            if (SkyRelay.MayPair(Player) && !Atlas.Busy())
            {
                Restore = 0;
                if (client) SkyRelay.AskThread(4, default, 0);
                else Paired = true;
            }
        }
        if (Leg < 0) return;
        Ticks++;
        if (!client) SkyRelay.GuideHome(this);
    }
}

public sealed partial class SkyRelay
{
    const byte ReturnOrder = 87, ReturnState = 88;
    const byte Depart = 1, Catch = 2, Reunion = 3, Ashore = 4, Tie = 5, Reject = 6;

    internal static bool MayPair(Player p)
    {
        if (!Homeflight.Knotted) return false;
        int primary = p.GetModPlayer<SkyCrew>().Style;
        return primary >= 0 && Solved(primary ^ 1);
    }

    public static int CounterRoute(Player p)
    {
        int primary = p.GetModPlayer<SkyCrew>().Style;
        return p.velocity.Y * p.gravDir < -.6f && p.GetModPlayer<HomeGuide>().Paired && MayPair(p)
            ? primary ^ 1 : primary;
    }
    internal static bool StillBound(Player p, int current, int original) =>
        current == original || current >= 0 && (current ^ 1) == original && p.GetModPlayer<HomeGuide>().Paired && MayPair(p);

    public static bool FlyHome(Player p, Point o, int shore)
    {
        if (Next() != 4 || !Ready(3) || !CanStart(p, o, shore, out _)) return false;
        var g = p.GetModPlayer<HomeGuide>();
        g.Leg = g.Part = g.Score = g.Ticks = g.Applause = 0;
        g.Shore = shore; g.At = o; g.Side = 1;
        HomeState(g, Depart);
        return true;
    }
    public static bool BindPair(Player p, Point o, int shore, bool enable)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || !Alive(p) ||
            enable && !MayPair(p) || !CanStart(p, o, shore, out _)) return false;
        var g = p.GetModPlayer<HomeGuide>();
        g.Paired = g.RememberPair = enable;
        g.Join = g.Restore = 0;
        HomeState(g, Tie);
        return true;
    }

    internal static void BreakOff(HomeGuide g)
    {
        if (g.Leg < 0) return;
        g.Leg = -1;
        HomeState(g, Ashore);
    }
    internal static void GuideHome(HomeGuide g)
    {
        Player p = g.Player;
        if (!Alive(p) || !Nearby(p, g.At) || g.Ticks >= 7200 ||
            p.GetModPlayer<PostHand>().Route >= 0 || p.GetModPlayer<SkyCrew>().Mission >= 0 ||
            g.Branch < 0 || !Ready(3) || g.Ticks % 12 == 0 && !OpenTo(p, g.At, g.Shore))
        {
            BreakOff(g);
            return;
        }
        int oldPart = g.Part;
        if (g.MoveHome())
        {
            if (!OpenTo(p, g.At, g.Shore)) { BreakOff(g); return; }
            g.Part = g.Ticks = g.Score = 0;
            if (++g.Leg == 4)
            {
                g.Leg = -1;
                Homeflight.Arrived();
                HomeState(g, Reunion);
            }
            else HomeState(g, Catch);
        }
        else if (Main.netMode == NetmodeID.Server && (oldPart != g.Part || g.Ticks % 12 == 0))
            HomeState(g, 0);
    }

    static void ReceivedHome(HomeGuide g, int kind)
    {
        if (Main.dedServ) return;
        if (kind > 0) awaiting = 0;
        if (kind == Depart) HideDesk();
        if (kind == Reject) { message = SkyMove.Denied; noteTime = 100; }
        if (kind is Depart or Catch or Reunion)
        {
            Soundboard.Chime(Apron(g.At), kind == Reunion ? 5 : g.Leg + 1);
            if (kind == Reunion) g.Applause = 330;
        }
    }
    static void HomeState(HomeGuide g, byte kind)
    {
        if (Main.netMode == NetmodeID.SinglePlayer)
        {
            if (Main.myPlayer == g.Player.whoAmI) ReceivedHome(g, kind);
            return;
        }
        if (Main.netMode != NetmodeID.Server || !Wired(g.Player)) return;
        var m = Wire(ReturnState);
        m.Write(kind); m.Write((ushort)g.At.X); m.Write((ushort)g.At.Y);
        m.Write((byte)g.Shore); m.Write((byte)(g.Leg + 1)); m.Write((byte)g.Part); m.Write((byte)g.Score);
        m.Write((ushort)g.Ticks); m.Write((sbyte)g.Side); m.Write(g.Paired);
        m.Send(g.Player.whoAmI);
    }

    internal static void AskThread(int mode, Point o, int shore)
    {
        if (Main.netMode == NetmodeID.SinglePlayer)
        {
            Player p = Main.LocalPlayer;
            if (mode == 1) { BreakOff(p.GetModPlayer<HomeGuide>()); return; }
            bool ok = mode == 0 ? FlyHome(p, o, shore) : BindPair(p, o, shore, mode == 2);
            if (!ok) ReceivedHome(p.GetModPlayer<HomeGuide>(), Reject);
            return;
        }
        if (Main.netMode != NetmodeID.MultiplayerClient) return;
        var m = Wire(ReturnOrder);
        m.Write((byte)mode); m.Write((ushort)o.X); m.Write((ushort)o.Y); m.Write((byte)shore);
        m.Send();
        if (mode != 4) awaiting = 48;
    }
    internal static bool ReadHome(BinaryReader r, int op, int who)
    {
        if (op != ReturnOrder && op != ReturnState) return false;
        long left = r.BaseStream.Length - r.BaseStream.Position;
        if (op == ReturnState)
        {
            if (Main.netMode != NetmodeID.MultiplayerClient || left < 13 || Main.myPlayer >= Main.maxPlayers) return true;
            int kind = r.ReadByte();
            var at = new Point(r.ReadUInt16(), r.ReadUInt16());
            int shore = r.ReadByte(), leg = r.ReadByte() - 1, part = r.ReadByte(), score = r.ReadByte();
            int time = r.ReadUInt16(), side = r.ReadSByte();
            bool paired = r.ReadBoolean();
            if (kind > Reject || leg > 3 || part > 2 || shore > 3 || score > 88 || time > 7200 ||
                Math.Abs(side) > 1 || leg >= 0 && !WorldGen.InWorld(at.X, at.Y, 5)) return true;
            var g = Main.LocalPlayer.GetModPlayer<HomeGuide>();
            g.At = at; g.Shore = shore; g.Leg = leg; g.Part = part; g.Score = score;
            g.Ticks = time; g.Side = side; g.Paired = paired;
            if (kind == Tie) g.RememberPair = paired;
            ReceivedHome(g, kind);
            return true;
        }
        if (Main.netMode != NetmodeID.Server || left < 6 || (uint)who >= Main.maxPlayers) return true;
        var p = Main.player[who];
        if (!Alive(p)) return true;
        int mode = r.ReadByte();
        var o = new Point(r.ReadUInt16(), r.ReadUInt16());
        int port = r.ReadByte();
        if (mode > 4 || port > 3) return true;
        var guide = p.GetModPlayer<HomeGuide>();
        if (mode == 1) { BreakOff(guide); return true; }
        if (guide.Cooldown > 0 || guide.Leg >= 0) return true;
        guide.Cooldown = 8;
        if (mode == 4)
        {
            if (guide.Join > 0 && MayPair(p) && !Atlas.Busy())
            {
                guide.Paired = true;
                HomeState(guide, Tie);
            }
            guide.Join = 0;
            return true;
        }
        if (!(mode == 0 ? FlyHome(p, o, port) : BindPair(p, o, port, mode == 2)))
            HomeState(guide, Reject);
        return true;
    }
}
