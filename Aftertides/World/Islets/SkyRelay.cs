using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace Aftertides;

public sealed partial class IsletPost
{
    // Do not register a dismantled, actuated, spoofed or unstreamed post.
    // Existing natural posts keep their place on the map. A home-built one
    // inherits the route if the last mapped post was taken down.
    internal static bool RegisterSky(Point o, int shore)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || (uint)shore > 3 || !Intact(o, shore, true)) return false;
        if (addresses[shore] != o && !Intact(addresses[shore], shore, false))
        {
            addresses[shore] = o;
            Sync();
        }
        return true;
    }
}

// The chapter the post remembers is not the tactic a particular player wears.
// Charted: eight endings. First: one branch per chapter. Quays: four two-bit
// home ports. These three bytes are separate from old letters and parcels.
public sealed partial class SkyRelay : ModSystem
{
    static byte charted, first, quays;
    internal const int Undo = 255, Stop = 254, Restart = 253;
    public static bool Solved(int route) => (uint)route < 8 && (charted & 1 << route) != 0;
    public static int Choice(int chapter)
    {
        if ((uint)chapter > 3 || (charted & 3 << (chapter * 2)) == 0) return -1;
        return chapter * 2 + ((first >> chapter) & 1);
    }
    public static int Home(int chapter) => Choice(chapter) < 0 ? -1 : (quays >> (chapter * 2)) & 3;
    public static bool Ready(int chapter) => (uint)chapter < 4 && Voyage.Cleared(chapter * 5)
        && (chapter == 0 || Choice(chapter - 1) >= 0);

    internal static int Next()
    {
        for (int k = 0; k < 4; k++) if (Choice(k) == -1) return k;
        return 4;
    }

    public override void ClearWorld()
    {
        charted = first = quays = 0;
        HideDesk();
    }
    public override void SaveWorldData(TagCompound tag)
    {
        if (charted == 0) return;
        tag["flight"] = (int)charted;
        tag["nest"] = (int)first;
        tag["quay"] = (int)quays;
    }
    public override void LoadWorldData(TagCompound tag) =>
        Remember(tag.GetInt("flight"), tag.GetInt("nest"), tag.GetInt("quay"));

    static void Remember(int marks, int choices, int ports)
    {
        charted = (byte)(marks & 255); first = (byte)(choices & 15); quays = (byte)(ports & 255);
        for (int chapter = 0; chapter < 4; chapter++)
        {
            int r = Choice(chapter);
            if (r < 0)
            {
                first &= (byte)~(1 << chapter);
                quays &= (byte)~(3 << (chapter * 2));
            }
            else if (!Solved(r)) first ^= (byte)(1 << chapter);
        }
    }

    public override void NetSend(BinaryWriter w)
    {
        w.Write(charted); w.Write(first); w.Write(quays);
    }
    public override void NetReceive(BinaryReader r) => Remember(r.ReadByte(), r.ReadByte(), r.ReadByte());

    internal static bool Alive(Player p) => p != null && (uint)p.whoAmI < Main.maxPlayers &&
        p.active && !p.dead && !p.ghost && float.IsFinite(p.Center.X + p.Center.Y);
    internal static Vector2 Apron(Point o) => o.ToVector2() * 16 + new Vector2(72, 106);
    internal static int Lane(Player p, Point o) => SkyPlay.Lane(p.Center.X - Apron(o).X);

    internal static bool Nearby(Player p, Point o) =>
        WorldGen.InWorld(o.X, o.Y, 5) && WorldGen.InWorld(o.X + 8, o.Y + 7, 5) &&
        Vector2.DistanceSquared(p.Center, Apron(o)) <= 144 * 144;

    static bool OpenTo(Player p, Point o, int shore)
    {
        if ((uint)shore > 3 || !Nearby(p, o) || Crossing.Running || Atlas.Busy()) return false;
        var mark = Apron(o);
        mark.X += MathHelper.Clamp(p.Center.X - mark.X, -59, 59);
        return Collision.CanHitLine(p.position, p.width, p.height, mark - new Vector2(4), 8, 8) &&
            IsletPost.RegisterSky(o, shore);
    }

    static bool CanStart(Player p, Point o, int shore, out SkyCrew h)
    {
        h = null;
        if (Main.netMode == NetmodeID.MultiplayerClient || !Alive(p)) return false;
        h = p.GetModPlayer<SkyCrew>();
        if (h.Cool > 0 || h.Mission >= 0 || h.Flight > 0 || p.GetModPlayer<HomeGuide>().Leg >= 0) return false;
        h.Cool = 5;
        return p.GetModPlayer<PostHand>().Route < 0 && OpenTo(p, o, shore);
    }

    public static bool Begin(Player p, Point o, int shore, int route)
    {
        if ((uint)route >= 8 || !Ready(route / 2) || !CanStart(p, o, shore, out var h)) return false;
        h.Mission = route; h.Quay = shore; h.Place = o;
        h.Aid = route < 2 ? 0 : Choice(route / 2 - 1) & 1;
        h.Board = SkyPlay.Initial(route, h.Aid);
        h.Step = 0; h.Idle = 0;
        Respond(h, SkyMove.Start);
        return true;
    }

    public static bool Equip(Player p, Point o, int shore, int route)
    {
        if (route != -1 && (!Solved(route) || !Ready(route / 2))) return false;
        if (!CanStart(p, o, shore, out var h)) return false;
        h.Quay = shore; h.Place = o;
        h.Worn = h.Bookmark = route;
        h.JoinWindow = 0;
        Respond(h, SkyMove.Wear);
        return true;
    }

    static void End(SkyCrew h)
    {
        if (h.Mission < 0) return;
        h.Mission = -1;
        Respond(h, SkyMove.Cancel);
    }

    internal static void Watch(SkyCrew h)
    {
        if (h.Mission < 0) return;
        if (!Alive(h.Player) || !Nearby(h.Player, h.Place) || ++h.Idle >= 3600 * 3 ||
            h.Idle % 30 == 0 && !OpenTo(h.Player, h.Place, h.Quay)) End(h);
    }

    public static bool Input(Player p, int action)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || !Alive(p) || (uint)action > byte.MaxValue) return false;
        var h = p.GetModPlayer<SkyCrew>();
        int r = h.Mission;
        if ((uint)r >= 8) return false;
        if (action == Stop) { End(h); return true; }
        if (h.Cool > 0) return false;
        h.Cool = 5;
        if (!Ready(r / 2) || !OpenTo(p, h.Place, h.Quay) || p.GetModPlayer<PostHand>().Route >= 0)
        {
            End(h);
            return false;
        }
        h.Idle = 0;
        if (action == Restart)
        {
            h.Board = SkyPlay.Initial(r, h.Aid); h.Step = 0;
            Respond(h, SkyMove.Reset);
            return true;
        }
        if (action == Undo)
        {
            if (h.Step == 0) { Respond(h, SkyMove.Denied); return false; }
            h.Board = h.History[--h.Step];
            Respond(h, SkyMove.Back);
            return true;
        }

        var next = h.Board;
        var answer = SkyPlay.Run(r, h.Aid, action, Lane(p, h.Place), ref next);
        if (answer is not (SkyMove.Advance or SkyMove.Won or SkyMove.Tangled))
        {
            Respond(h, answer == SkyMove.None ? SkyMove.Denied : answer);
            return false;
        }
        // A learner can experiment indefinitely; retain only the last 64
        // reversible moves rather than letting network activity grow memory.
        if (h.Step == h.History.Length)
        {
            Array.Copy(h.History, 1, h.History, 0, h.History.Length - 1);
            h.Step--;
        }
        h.History[h.Step++] = h.Board;
        h.Board = next;
        if (answer == SkyMove.Won) Land(h);
        else Respond(h, answer);
        return true;
    }

    static void Land(SkyCrew h)
    {
        int route = h.Mission, chapter = route / 2;
        bool newHome = Choice(chapter) == -1;
        if (newHome)
        {
            first = (byte)((first & ~(1 << chapter)) | (route & 1) << chapter);
            quays = (byte)((quays & ~(3 << (chapter * 2))) | h.Quay << (chapter * 2));
        }
        bool newSkill = !Solved(route);
        charted |= (byte)(1 << route);
        h.Worn = h.Bookmark = route;
        h.Mission = -1; h.JoinWindow = 0;
        if (newSkill && Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.WorldData);
        Respond(h, newHome ? SkyMove.Fresh : SkyMove.Won);
    }
}

public sealed partial class SkyCrew : ModPlayer
{
    public int Mission { get; internal set; } = -1;
    public int Step { get; internal set; }
    public int Style => SkyRelay.Solved(Worn) && SkyRelay.Ready(Worn / 2) ? Worn : -1;
    internal int Cool, Idle, Quay, Aid, Worn = -1, Bookmark = -1, JoinWindow = 300, MarkWait;
    internal uint Serial;
    internal Point Place;
    internal SkySlate Board;
    internal SkySlate[] History;

    public override void Initialize() => History = new SkySlate[64];
    public override void SaveData(TagCompound tag)
    {
        if ((uint)Bookmark < 8) tag["pennant"] = Bookmark + 1;
    }
    public override void LoadData(TagCompound tag)
    {
        int desired = tag.GetInt("pennant") - 1;
        Bookmark = (uint)desired < 8 ? desired : -1;
    }

    void Reset()
    {
        Mission = Worn = -1;
        Step = Cool = Idle = MarkWait = Flight = Cuts = 0;
        JoinWindow = 300;
        Serial = 0;
        Pilot = null;
    }
    public override void PlayerDisconnect() => Reset();
    public override void OnEnterWorld()
    {
        Reset();
        if (!SkyRelay.Solved(Bookmark)) return;
        if (Main.netMode == NetmodeID.SinglePlayer) Worn = Bookmark;
        else if (Main.netMode == NetmodeID.MultiplayerClient) SkyRelay.RequestBookmark(Bookmark);
    }
    public override void UpdateDead()
    {
        if (Main.netMode != NetmodeID.MultiplayerClient) SkyRelay.Watch(this);
        Mission = -1;
        Cool = Flight = 0; Pilot = null;
    }
    public override void PostUpdate()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient && Player.whoAmI != Main.myPlayer) return;
        if (Cool > 0) Cool--;
        if (JoinWindow > 0) JoinWindow--;
        if (MarkWait > 0) MarkWait--;
        if (Main.netMode != NetmodeID.MultiplayerClient) SkyRelay.Watch(this);
        if (Flight > 0) Fly();
    }
}
