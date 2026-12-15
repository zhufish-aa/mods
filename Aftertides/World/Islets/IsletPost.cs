using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace Aftertides;

// A postmark belongs to the world, not a specific piece of furniture or a player.
// There are exactly eight bits, even if someone brings a hundred spare stations.
// A second mask lets early explorers collect their chapter parcel on a later visit.
public sealed partial class IsletPost : ModSystem
{
    internal const int W = 9, H = 8;
    const byte Request = 81, Response = 82;
    const byte Listen = 1, Right = 2, Miss = 3, Sent = 4;
    const byte First = 8, Parcel = 16, Perfect = 32, Last = 64;
    const int Timeout = 60 * 60;
    static readonly Point[] addresses = new Point[4];
    static byte stamps, parcels;
    public static int Stamps => System.Numerics.BitOperations.PopCount((uint)stamps);
    public static Point Origin(int shore) => (uint)shore < 4 ? addresses[shore] : default;
    public static bool Has(int tune) => (uint)tune < 8 && (stamps & (1 << tune)) != 0;
    internal static bool MissingParcel(int tune) =>
        (uint)tune < 8 && Voyage.Cleared(tune / 2 * 5) && (parcels & (1 << tune)) == 0;

    public override void ClearWorld()
    {
        Array.Clear(addresses);
        stamps = parcels = 0;
    }

    public override void SaveWorldData(TagCompound tag)
    {
        tag["letters"] = (int)stamps;
        tag["parcels"] = (int)parcels;
        var points = new List<int>(8);
        foreach (var p in addresses) { points.Add(p.X); points.Add(p.Y); }
        tag["postmarks"] = points;
    }

    public override void LoadWorldData(TagCompound tag)
    {
        ClearWorld();
        stamps = (byte)(tag.GetInt("letters") & 255);
        parcels = (byte)(tag.GetInt("parcels") & stamps);
        var points = tag.GetList<int>("postmarks");
        for (int i = 0; i < 4 && i * 2 + 1 < points.Count; i++)
        {
            var p = new Point(points[i * 2], points[i * 2 + 1]);
            if (Intact(p, i, false)) addresses[i] = p;
        }
        // Deliberately no terrain writes, rescans or migration passes in old saves.
    }

    public override void NetSend(BinaryWriter w)
    {
        w.Write(stamps); w.Write(parcels);
        foreach (var p in addresses) { w.Write((ushort)p.X); w.Write((ushort)p.Y); }
    }

    public override void NetReceive(BinaryReader r)
    {
        stamps = r.ReadByte();
        parcels = (byte)(r.ReadByte() & stamps);
        for (int i = 0; i < 4; i++)
        {
            var p = new Point(r.ReadUInt16(), r.ReadUInt16());
            // Do not inspect tiles here. That section may not have streamed in yet.
            addresses[i] = Inside(p) ? p : default;
        }
    }

    static bool Inside(Point o) => WorldGen.InWorld(o.X, o.Y, 5) &&
        WorldGen.InWorld(o.X + W - 1, o.Y + H - 1, 5);

    static bool Intact(Point o, int shore, bool requireActive)
    {
        if (!Inside(o)) return false;
        int type = Station(shore);
        for (int dy = 0; dy < H; dy++)
            for (int dx = 0; dx < W; dx++)
            {
                var cell = Main.tile[o.X + dx, o.Y + dy];
                if (!cell.HasTile || cell.TileType != type || (requireActive && cell.IsActuated) ||
                    cell.TileFrameX != dx * 18 || cell.TileFrameY != dy * 18) return false;
            }
        return true;
    }

    static void Sync()
    {
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.WorldData);
    }

    internal static void Forget(Point o, int shore)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || addresses[shore] != o) return;
        addresses[shore] = default;
        Sync();
    }

    internal static void Tap(int i, int j)
    {
        if (Main.netMode == NetmodeID.Server || !WorldGen.InWorld(i, j, 5)) return;
        var p = Main.LocalPlayer;
        if (!p.active || p.dead || p.ghost) return;
        if (Main.netMode == NetmodeID.SinglePlayer) { Visit(p, i, j); return; }
        var hand = p.GetModPlayer<PostHand>();
        if (hand.Outbound > 0) return;
        hand.Outbound = 6;
        var msg = ModContent.GetInstance<Aftertides>().GetPacket();
        msg.Write(Request); msg.Write((ushort)i); msg.Write((ushort)j);
        msg.Send();
    }

    public static bool ReadPacket(BinaryReader r, int opcode, int who)
    {
        if (SkyRelay.ReadPacket(r, opcode, who)) return true;
        if (opcode != Request && opcode != Response) return false;
        long left = r.BaseStream.Length - r.BaseStream.Position;
        // tML can pass a reader over a shared receive buffer; Length is not
        // necessarily this message's end. Consume exactly the declared fields.
        if (opcode == Request)
        {
            // The only client inputs are two world coordinates. In particular, there
            // is no client-provided player id, correct answer, phase or item number.
            if (left < 4) return true;
            int i = r.ReadUInt16(), j = r.ReadUInt16();
            if (Main.netMode == NetmodeID.Server && (uint)who < Main.maxPlayers)
                Visit(Main.player[who], i, j);
            return true;
        }
        if (left < 7) return true;
        var o = new Point(r.ReadUInt16(), r.ReadUInt16());
        int tune = r.ReadByte(), step = r.ReadByte(), flags = r.ReadByte();
        if (Main.netMode == NetmodeID.MultiplayerClient && Main.myPlayer < Main.maxPlayers &&
            Inside(o) && (uint)tune < 8 && step < Phrase(tune).Length && (flags & 7) is >= Listen and <= Sent)
            Show(Main.LocalPlayer, o, tune, step, flags);
        return true;
    }

    static void Reply(Player p, Point o, int tune, int step, int flags)
    {
        if (Main.netMode == NetmodeID.SinglePlayer) { Show(p, o, tune, step, flags); return; }
        if (Netplay.Clients?[p.whoAmI]?.Socket?.IsConnected() != true) return;
        var msg = ModContent.GetInstance<Aftertides>().GetPacket();
        msg.Write(Response); msg.Write((ushort)o.X); msg.Write((ushort)o.Y);
        msg.Write((byte)tune); msg.Write((byte)step); msg.Write((byte)flags);
        msg.Send(p.whoAmI);
    }

    // This is also the single-player path. Playback and all artwork are on the
    // receiving client. A dedicated server needs no textures, audio or local player.
    public static bool Visit(Player p, int i, int j)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || p == null || (uint)p.whoAmI >= Main.maxPlayers ||
            !p.active || p.dead || p.ghost || !WorldGen.InWorld(i, j, 5)) return false;
        var hand = p.GetModPlayer<PostHand>();
        if (hand.Wait > 0 || p.GetModPlayer<SkyCrew>().Mission >= 0 || p.GetModPlayer<HomeGuide>().Leg >= 0) return false;
        hand.Wait = 6;
        Vector2 target = new Vector2(i * 16 + 8, j * 16 + 8);
        if (Vector2.DistanceSquared(p.Center, target) > 112 * 112 ||
            !Collision.CanHitLine(p.position, p.width, p.height, target - Vector2.One * 4, 8, 8)) return false;
        var tile = Main.tile[i, j];
        if (!tile.HasUnactuatedTile || TileLoader.GetTile(tile.TileType) is not PostalStation site)
            return false;
        int shore = site.Shore;
        var origin = new Point(i - tile.TileFrameX / 18, j - tile.TileFrameY / 18);
        if (!Intact(origin, shore, true)) return false;

        if (hand.Address != origin || hand.Route < 0 || hand.Route / 2 != shore || hand.Time <= 0)
        {
            // Freeze the phase for just this performance. A dawn or dusk in the
            // middle of the reply never invalidates the line someone just heard.
            hand.Address = origin; hand.Route = shore * 2 + (Main.dayTime ? 0 : 1);
            hand.Time = Timeout; hand.Step = 0; hand.Clean = true;
            hand.Teach = PreviewTicks(hand.Route);
            if (addresses[shore] != origin && !Intact(addresses[shore], shore, false))
            {
                addresses[shore] = origin;
                Sync();
            }
            Reply(p, origin, hand.Route, 0, Listen);
            return true;
        }

        if (hand.Teach > 0) return false;
        int tune = hand.Route;
        // The wax-sealed envelope on the counter is a player-controlled
        // replay. No reset, no penalty, and no second reward.
        if (i == origin.X + 4 && j == origin.Y + 7)
        {
            hand.Time = Timeout;
            hand.Teach = PreviewTicks(tune);
            Reply(p, origin, tune, hand.Step, Listen);
            return true;
        }
        string phrase = Phrase(tune);
        int bell = (i - origin.X) / 3;
        hand.Time = Timeout;
        if (bell != phrase[hand.Step] - '0')
        {
            hand.Clean = false;
            Reply(p, origin, tune, hand.Step, Miss);
            return true;
        }
        if (++hand.Step < phrase.Length)
        {
            Reply(p, origin, tune, hand.Step, Right);
            return true;
        }

        int receipt = Sent | (hand.Clean ? Perfect : 0);
        hand.ClearPhrase();
        int bit = 1 << tune;
        bool fresh = (stamps & bit) == 0, parcel = MissingParcel(tune);
        // Commit before spawning drops; repeated clicks, replacement tiles and
        // another player finishing on the same tick all see the committed masks.
        stamps |= (byte)bit;
        if (parcel) parcels |= (byte)bit;
        bool final = fresh && stamps == 255;
        if (fresh || parcel) Sync();
        var source = p.GetSource_Misc("Aftertides:SkyPost");
        if (fresh)
        {
            receipt |= First;
            Item.NewItem(source, p.Hitbox, Miniature(shore));
        }
        if (parcel)
        {
            receipt |= Parcel;
            Item.NewItem(source, p.Hitbox, Cargo(shore));
        }
        if (final)
        {
            receipt |= Last;
            Item.NewItem(source, p.Hitbox, ModContent.ItemType<Letterwhistle>());
        }
        p.AddBuff(ModContent.BuffType<Letterwind>(), (receipt & Perfect) != 0 ? 21600 : 10800, false);
        Reply(p, origin, tune, 0, receipt);
        return true;
    }
}
