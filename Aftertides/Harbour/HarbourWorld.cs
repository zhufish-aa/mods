using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using static Terraria.ModLoader.ModContent;

namespace Aftertides;

internal enum Watch : byte { Calm, Fog, Rain, Lights }
internal enum KeeperKind : byte { Pincer, Spiral, Clock, Moray, Salvager, Cruiser, Captain }
internal enum Dispatch : byte { Crate, Chest, Sign, Fog, Rain, Lights, Wreck, Salt, Clock, Moray, Bounty, Gift, Trade, Reroll, Tune, Shine, Impact }
internal enum ChartPoint : byte { Cabin, Salt, Sky, StarWest, StarEast, StarHarbour, GoldOne, GoldTwo, GoldThree, GoldFour, Ruins, Count }

public sealed partial class HarbourWorld
{
    // Persist *addresses*, never repaired terrain. Every coordinate is a tile,
    // at the centre of the water or the top left of a piece of furniture.
    static readonly Point[] sites = new Point[(int)ChartPoint.Count];
    static int opened, defeated, days;
    static bool charted, day, wasRaining, grown;
    static readonly HashSet<string> receipts = new(StringComparer.Ordinal);
    static readonly int[] askDelay = new int[Main.maxPlayers];
    internal static Point Wreck => Site(ChartPoint.Cabin);
    internal static Point SaltRoom => Site(ChartPoint.Salt);
    internal static Point Site(ChartPoint k) => (uint)k < sites.Length ? sites[(int)k] : default;
    internal static bool Claimed(ChartPoint k) => (opened & (1 << (int)k)) != 0;
    internal static bool Defeated(KeeperKind k) => (defeated & (1 << (int)k)) != 0;
    internal static bool CanMoveIn => charted;
    internal static int Day => days;
    internal static bool Home => !Othersea.Active && !Reflection.Here &&
        (Othersea.Library == null || Othersea.Library.Call("Current") is not string);
    internal static bool Live(Player p) => p != null && p.active && !p.dead && !p.ghost &&
        (uint)p.whoAmI < Main.maxPlayers && float.IsFinite(p.Center.X + p.Center.Y);
    internal static bool Authority => Main.netMode != NetmodeID.MultiplayerClient;
    internal static void Sync()
    {
        if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.WorldData);
    }

    public override void ClearWorld()
    {
        Array.Clear(sites);
        Array.Clear(askDelay);
        receipts.Clear();
        opened = defeated = days = 0;
        grown = charted = day = wasRaining = false;
        ResetFleet();
        ResetMail();
        RestGuardians();
        ForgetGrowth();
    }

    public override void SaveWorldData(TagCompound tag)
    {
        var list = new List<TagCompound>();
        for (int i = 0; i < sites.Length; i++) {
            Point q = sites[i];
            if (q != default) list.Add(new TagCompound { ["at"] = (int)i, ["x"] = q.X, ["y"] = q.Y });
        }
        tag["sites"] = list;
        tag["seen"] = opened;
        tag["guardians"] = defeated;
        tag["harbour"] = charted;
        tag["upwelling"] = grown;
        if (!grown && growthX > 0) {
            tag["columns"] = growthX;
            tag["harvest"] = newCoral;
        }
        tag["day"] = days;
        tag["paid"] = new List<string>(receipts);
        SaveFleet(tag);
        SaveMail(tag);
    }

    static Point Safe(int x, int y) => WorldGen.InWorld(x, y, 15) ? new Point(x, y) : default;

    public override void LoadWorldData(TagCompound tag)
    {
        ClearWorld();
        foreach (var t in tag.GetList<TagCompound>("sites")) {
            int k = t.GetInt("at");
            if ((uint)k < sites.Length) sites[k] = Safe(t.GetInt("x"), t.GetInt("y"));
        }
        opened = tag.GetInt("seen") & ((1 << sites.Length) - 1);
        defeated = tag.GetInt("guardians") & 127;
        charted = tag.GetBool("harbour");
        grown = tag.GetBool("upwelling");
        growthX = Math.Clamp(tag.GetInt("columns"),0,Main.maxTilesX);
        newCoral = Math.Clamp(tag.GetInt("harvest"),0,Main.maxTilesX);
        days = Math.Max(0, tag.GetInt("day"));
        foreach (var id in tag.GetList<string>("paid")) if (id.Length is > 0 and <= 40) receipts.Add(id);
        LoadFleet(tag);
        LoadMail(tag);
    }

    public override void PostWorldLoad()
    {
        // Loading an old save at 04:31 is not a dawn or a new roll.
        day = Main.dayTime;
        wasRaining = Main.raining;
    }

    public override void NetSend(BinaryWriter w)
    {
        foreach (var site in sites) { w.Write((ushort)site.X); w.Write((ushort)site.Y); }
        w.Write((ushort)opened);
        w.Write((byte)defeated);
        w.Write(charted);
        w.Write(grown);
        w.Write(days);
        WriteFleet(w);
        WriteMail(w);
    }

    public override void NetReceive(BinaryReader r)
    {
        if (Main.netMode == NetmodeID.Server) return;
        for (int i = 0; i < sites.Length; i++) sites[i] = Safe(r.ReadUInt16(), r.ReadUInt16());
        opened = r.ReadUInt16();
        defeated = r.ReadByte() & 127;
        charted = r.ReadBoolean();
        grown = r.ReadBoolean();
        days = Math.Max(0, r.ReadInt32());
        ReadFleet(r);
        ReadMail(r);
    }

    internal static void Discover()
    {
        if (!Authority || charted || Othersea.Active) return;
        charted = true;
        Sync();
    }
    internal static void ReadChart(Player p)
    {
        if (Othersea.Active || charted || !Live(p)) return;
        if (Authority) Discover();
        else Request(p, Dispatch.Crate);
    }

    // One fixed-size request for interactions. No submitted player id, price,
    // position, amount, reward, timer or progress is ever accepted.
    const byte Ask = 156, Reply = 157, WeatherReport = 158;
    internal static void Request(Player p, Dispatch action, int index = -1, int option = -1)
    {
        if (!Live(p)) return;
        if (Authority) { Do(p, action, index, option); return; }
        if (p.whoAmI != Main.myPlayer) return;
        var m = GetInstance<Aftertides>().GetPacket();
        m.Write(Ask);
        m.Write((byte)action);
        m.Write((short)index);
        m.Write((short)option);
        m.Send();
    }

    internal static bool Receive(BinaryReader r, int opcode, int sender)
    {
        if (opcode is < Ask or > WeatherReport) return false;
        long left = r.BaseStream.Length - r.BaseStream.Position;
        if (opcode == WeatherReport) {
            if (Main.netMode == NetmodeID.MultiplayerClient && left == FleetBytes) ReadFleet(r);
            return true;
        }
        if (opcode == Reply) {
            if (Main.netMode == NetmodeID.MultiplayerClient && left == 5 && Main.myPlayer < Main.maxPlayers)
                Feedback(Main.LocalPlayer, r.ReadByte(), r.ReadInt32());
            return true;
        }
        if (Main.netMode != NetmodeID.Server || left != 5 || (uint)sender >= Main.maxPlayers ||
            !Live(Main.player[sender])) return true;
        var action = (Dispatch)r.ReadByte();
        // A shot hitting the player during an interaction must not eat a
        // purchase or vice versa. Each shot has its own single-use serial.
        if (action == Dispatch.Impact) {
            HarbourShot.Confirm(Main.player[sender],r.ReadInt16(),r.ReadInt16());
            return true;
        }
        if (askDelay[sender] > 0) return true;
        askDelay[sender] = 7;
        Do(Main.player[sender], action, r.ReadInt16(), r.ReadInt16());
        return true;
    }

    static void Do(Player p, Dispatch action, int index, int option)
    {
        if (!Authority || !Live(p)) return;
        if (action == Dispatch.Chest) { if ((uint)index < sites.Length) Open(p, (ChartPoint)index); return; }
        if (!Home) return;
        switch (action) {
            case Dispatch.Crate:
                // Standard RightClick executes before the held stack is decremented.
                for (int i = 0; i < 58; ++i)
                    if (p.inventory[i].ModItem is TideCrate) { Discover(); break; }
                break;
            case Dispatch.Sign: Pry(p, index, option); break;
            case >= Dispatch.Fog and <= Dispatch.Lights:
                Watch kind = (Watch)((int)action - (int)Dispatch.Fog + 1);
                if (p.HeldItem.type == Signal(kind) && !StartFleet(kind, p)) Tell(p, 1);
                break;
            case >= Dispatch.Wreck and <= Dispatch.Moray:
                if (p.HeldItem.type == ItemType<WatchConch>())
                    RecallWarden(p, (KeeperKind)((int)action - (int)Dispatch.Wreck));
                break;
            case >= Dispatch.Bounty and <= Dispatch.Shine:
                Serve(p, action, index, option);
                break;
        }
    }

    static void Tell(Player p, byte key, int data = 0)
    {
        if (Main.netMode == NetmodeID.SinglePlayer) { Feedback(p, key, data); return; }
        if (Main.netMode != NetmodeID.Server || Netplay.Clients?[p.whoAmI]?.Socket?.IsConnected() != true) return;
        var packet = GetInstance<Aftertides>().GetPacket();
        packet.Write(Reply);
        packet.Write(key);
        packet.Write(data);
        packet.Send(p.whoAmI);
    }

    // PostUpdateWorld does not run on multiplayer clients. The server sends
    // every state change and periodic corrections between countdown ticks.
    public override void PostUpdateEverything()
    {
        if (!Authority && !Main.gameMenu && !Othersea.Active) PredictFleet();
    }

    public override void PostUpdateWorld()
    {
        if (Main.gameMenu || !Authority) return;
        foreach (var p in Main.ActivePlayers)
            if (askDelay[p.whoAmI] > 0) --askDelay[p.whoAmI];
        if (Othersea.Active) return;
        bool dawn = !day && Main.dayTime, dusk = day && !Main.dayTime, rain = !wasRaining && Main.raining;
        day = Main.dayTime;
        wasRaining = Main.raining;
        if (!Home) return;
        if (dawn) { ++days; receipts.Clear(); Sync(); }
        if (Main.GameUpdateCount % 30 == 0) {
            foreach (var p in Main.ActivePlayers) {
                if (!Live(p)) continue;
                if (!charted && (KarstWorld.Inside(p.Center) || Fisheries.Near(p.Center.ToTileCoordinates(), SaltRoom, 40, 22))) Discover();
                InspectJob(p);
            }
        }
        GrowCoral();
        UpdateMail(dawn, dusk);
        UpdateFleet(dawn, dusk, rain);
        UpdateGuardians();
    }
}
