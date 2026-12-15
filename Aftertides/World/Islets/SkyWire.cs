using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Aftertides;

public sealed partial class SkyRelay
{
    const byte Desk = 83, Move = 84, Ledger = 85, Tail = 86;
    static bool Wired(Player p) => Netplay.Clients?[p.whoAmI]?.Socket?.IsConnected() == true;
    static ModPacket Wire(byte code)
    {
        var m = ModContent.GetInstance<Aftertides>().GetPacket();
        m.Write(code);
        return m;
    }
    static void SendDesk(int mode, Point o, int shore, int route)
    {
        var m = Wire(Desk);
        m.Write((byte)mode); m.Write((ushort)o.X); m.Write((ushort)o.Y);
        m.Write((byte)shore); m.Write((byte)(route + 1));
        m.Send();
    }

    internal static void RequestBookmark(int route) => SendDesk(2, default, 0, route);
    static void Mark(Point o, int shore)
    {
        if (IsletPost.Origin(shore) != default) return;
        if (Main.netMode == NetmodeID.SinglePlayer) OpenTo(Main.LocalPlayer, o, shore);
        else if (Main.netMode == NetmodeID.MultiplayerClient) SendDesk(3, o, shore, -1);
    }

    static void Order(bool wear, int route)
    {
        var p = Main.LocalPlayer;
        if (Main.netMode == NetmodeID.SinglePlayer)
        {
            bool ok = wear ? Equip(p, deskAt, deskShore, route) : Begin(p, deskAt, deskShore, route);
            if (!ok) Notice(p.GetModPlayer<SkyCrew>(), SkyMove.Denied);
            return;
        }
        awaiting = 48;
        SendDesk(wear ? 1 : 0, deskAt, deskShore, route);
    }
    static void ClickMove(int action)
    {
        var p = Main.LocalPlayer;
        if (Main.netMode == NetmodeID.SinglePlayer) { Input(p, action); return; }
        if (Main.netMode != NetmodeID.MultiplayerClient) return;
        var m = Wire(Move);
        m.Write(p.GetModPlayer<SkyCrew>().Serial); m.Write((byte)action);
        m.Send();
        awaiting = 48;
    }

    static void Respond(SkyCrew h, SkyMove answer)
    {
        h.Serial++;
        if (Main.netMode == NetmodeID.SinglePlayer)
        {
            if (!Main.dedServ && h.Player.whoAmI == Main.myPlayer) Notice(h, answer);
            return;
        }
        if (Main.netMode != NetmodeID.Server || !Wired(h.Player)) return;
        var m = Wire(Ledger);
        m.Write(h.Serial);
        m.Write((ushort)h.Place.X); m.Write((ushort)h.Place.Y);
        m.Write((byte)h.Quay); m.Write((byte)(h.Mission + 1)); m.Write((byte)(h.Worn + 1));
        m.Write((byte)h.Step); m.Write((byte)h.Aid);
        m.Write((short)h.Board.A); m.Write((short)h.Board.B); m.Write((short)h.Board.C);
        m.Write((byte)answer);
        m.Send(h.Player.whoAmI);
    }

    static void ReceiveLedger(BinaryReader r, SkyCrew h)
    {
        uint serial = r.ReadUInt32();
        var place = new Point(r.ReadUInt16(), r.ReadUInt16());
        int shore = r.ReadByte(), mission = r.ReadByte() - 1, worn = r.ReadByte() - 1;
        int step = r.ReadByte(), aid = r.ReadByte();
        var state = new SkySlate(r.ReadInt16(), r.ReadInt16(), r.ReadInt16());
        var result = (SkyMove)r.ReadByte();
        if (shore > 3 || mission > 7 || worn > 7 || aid > 1 || step > 64 ||
            (byte)result > (byte)SkyMove.Fresh ||
            mission >= 0 && !WorldGen.InWorld(place.X, place.Y, 5)) return;
        if (mission is 0 or 1 && ((uint)state.A >= 7 || (uint)state.B > (mission == 1 ? 3u : 4u) || (uint)state.C > 4) ||
            mission is 2 or 3 && (uint)state.A >= 64 ||
            mission is 4 or 5 && (state.A < -1 || state.A > 8 || (uint)state.B > 5 || (uint)state.C > 3) ||
            mission is 6 or 7 && ((uint)state.A > (mission == 6 ? 7u : 8u) || (uint)state.B > (mission == 6 ? 1023u : 511u))) return;
        h.Serial = serial; h.Place = place; h.Quay = shore; h.Mission = mission;
        h.Worn = worn;
        if (result is SkyMove.Won or SkyMove.Wear or SkyMove.Fresh) h.Bookmark = worn;
        h.Aid = aid; h.Step = step; h.Board = state;
        h.Cool = 4;
        if (result != SkyMove.None) Notice(h, result);
    }

    // Command channel has no player index, claimed progress, puzzle state,
    // incoming projectile data, choice-of-home result or reward flag.
    internal static bool ReadPacket(BinaryReader r, int opcode, int who)
    {
        if (ReadHome(r, opcode, who)) return true;
        if (opcode is < Desk or > Tail) return false;
        long bytes = r.BaseStream.Length - r.BaseStream.Position;
        if (opcode == Ledger || opcode == Tail)
        {
            if (Main.netMode != NetmodeID.MultiplayerClient || Main.myPlayer >= Main.maxPlayers) return true;
            var h = Main.LocalPlayer.GetModPlayer<SkyCrew>();
            if (opcode == Ledger && bytes >= 20) ReceiveLedger(r, h);
            if (opcode == Tail && bytes >= TailSize) ReceiveTail(r, h);
            return true;
        }
        if (Main.netMode != NetmodeID.Server || (uint)who >= Main.maxPlayers) return true;
        var player = Main.player[who];
        if (!Alive(player)) return true;
        var crew = player.GetModPlayer<SkyCrew>();
        if (opcode == Move)
        {
            if (bytes < 5) return true;
            uint serial = r.ReadUInt32();
            int hit = r.ReadByte();
            // Closing is idempotent. A close sent while the previous animation
            // was still in flight must not trap this player behind a stale UI.
            if (serial == crew.Serial || hit == Stop && serial == unchecked(crew.Serial - 1))
                Input(player, hit);
            return true;
        }
        if (bytes < 7) return true;
        int mode = r.ReadByte();
        var o = new Point(r.ReadUInt16(), r.ReadUInt16());
        int shore = r.ReadByte(), route = r.ReadByte() - 1;
        if (mode > 3 || shore > 3 || route > 7) return true;
        if (mode == 2)
        {
            // A saved personal preference is not a world unlock. Accept once,
            // on join, and only after verifying the host's own chapter flags.
            if (crew.JoinWindow <= 0 || crew.Worn >= 0 || crew.Mission >= 0) return true;
            crew.JoinWindow = 0;
            if (Solved(route) && Ready(route / 2) && !Atlas.Busy())
            {
                crew.Worn = route;
                Respond(crew, SkyMove.None);
            }
            return true;
        }
        if (mode == 3)
        {
            if (crew.MarkWait == 0 && IsletPost.Origin(shore) == default)
            {
                crew.MarkWait = 45;
                OpenTo(player, o, shore);
            }
            return true;
        }
        if (crew.Cool > 0) return true;
        bool ok = mode == 0 ? Begin(player, o, shore, route) : Equip(player, o, shore, route);
        if (!ok)
        {
            crew.Cool = 5;
            Respond(crew, SkyMove.Denied);
        }
        return true;
    }
}
