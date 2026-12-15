using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace Aftertides;

// 1: wet the gills, 2: turn the wheel, 3: release. At ebb the larva needs
// water before air. The older night fish takes the opposite route and order.
public sealed class KarstDiver : ModPlayer
{
    public int Stage { get; internal set; }
    public int Soak { get; internal set; }
    public bool Night { get; internal set; }
    public bool Natural { get; internal set; }
    internal int Cool, Outbound;
    internal int Target => Stage switch { 1 => -1, 2 => 1, 3 => Night ? 0 : 2, _ => Main.dayTime ? 0 : 2 };

    void Clear()
    {
        Stage = Soak = Cool = Outbound = 0;
        Night = Natural = false;
    }

    public override void UpdateDead() => Clear();
    public override void PlayerDisconnect() => Clear();
    public override void OnEnterWorld() => Clear();

    public override void PostUpdate()
    {
        if (Cool > 0) Cool--;
        if (Outbound > 0) Outbound--;
        if (Main.netMode == NetmodeID.MultiplayerClient || Stage != 1 ||
            !Player.active || Player.dead || Player.ghost) return;
        // Validate against actual terrain in both single player and on the server.
        // A forged wet flag, lava, shimmer, honey or an actuated bucket is not a bath.
        int x = (int)(Player.Center.X / 16), y = (int)((Player.Bottom.Y - 6) / 16);
        if (!KarstWorld.Water(x, y)) return;
        if (++Soak >= KarstWorld.Bath)
        {
            Stage = Night ? 3 : 2;
            KarstWorld.Report(Player, 1);
        }
        else if (Soak % 15 == 0) KarstWorld.Report(Player, 0);
    }

    // The air plume only works above a live, submerged lens. Players can recover
    // the seam and create the same air pocket in an aquarium in an older save.
    public override void PostUpdateMiscEffects()
    {
        if (Player.dead || Player.ghost || !Player.wet || Player.lavaWet || Player.honeyWet) return;
        int x = (int)(Player.Center.X / 16), y = (int)((Player.Bottom.Y - 5) / 16);
        if (!WorldGen.InWorld(x, y, 12) || !KarstWorld.Water(x, y)) return;
        int lens = ModContent.TileType<BreathingSeam>();
        for (int dx = -1; dx <= 1; dx++)
        for (int v = y; v <= y + 8; v++)
        {
            var t = Main.tile[x + dx, v];
            if (t.HasUnactuatedTile && t.TileType == lens && KarstWorld.Water(x + dx, v - 1))
            {
                Player.accFlipper = true;
                // No automatic motion. A jump the player chooses to make on the
                // outward breath gets a little extra lift out of the water.
                if (Player.controlJump) Player.jumpSpeedBoost += .78f * KarstWorld.Breath(x + dx, v);
                if (Player.breath < Player.breathMax)
                    Player.breath = Math.Min(Player.breathMax, Player.breath + 2);
                return;
            }
            if (!KarstWorld.Water(x + dx, v)) break;
        }
    }
}

public sealed partial class KarstWorld
{
    const byte TapCode = 91, ReportCode = 92;
    public const int Bath = 90;
    internal static float Breath(int x, int y)
    {
        // One four-bar breath every eight seconds. The lift is a local movement
        // aid only; reward, soak duration and interactions never depend on it.
        float phase = Main.GlobalTimeWrappedHourly * .78539816f - (x % 180) * .0349066f + (y % 40) * .065f;
        return .5f + .5f * MathF.Sin(phase);
    }

    internal static bool Water(int x, int y)
    {
        if (!WorldGen.InWorld(x, y, 6)) return false;
        var t = Main.tile[x, y];
        return t.LiquidAmount >= 128 && t.LiquidType == LiquidID.Water &&
            (!t.HasUnactuatedTile || !Main.tileSolid[t.TileType] || Main.tileSolidTop[t.TileType]);
    }

    internal static int StationType(int id) => id switch
    {
        0 => ModContent.TileType<BroodBasket>(),
        1 => ModContent.TileType<AerationWheel>(),
        _ => ModContent.TileType<WakeLamp>()
    };
    internal static string StationName(int id) => id switch
    {
        0 => Atlas.L("抱卵鱼篓", "Nursery Creel"),
        1 => Atlas.L("换息风轮", "Gillwheel"),
        _ => Atlas.L("洄游灯盏", "Homing Lantern")
    };
    internal static Color Tone(int id) => id switch
    {
        0 => new Color(255, 193, 107), 1 => new Color(125, 228, 200), _ => new Color(149, 196, 255)
    };

    public static string Next(Player player)
    {
        var d = player.GetModPlayer<KarstDiver>();
        if (d.Stage == 1)
        {
            var name = Atlas.L("让幼鱼沾水，双脚浸入水池", "Stand in water to wet the gills") +
                $" · {d.Soak * 100 / Bath}%";
            if (!d.Natural || !Present) return name;
            Point next = default;
            float best = float.MaxValue;
            foreach (var pocket in KarstPlan.Brine)
            {
                Point pt = TileAt(pocket);
                if (Main.netMode != NetmodeID.MultiplayerClient && !Water(pt.X, pt.Y)) continue;
                float ds = Vector2.DistanceSquared(player.Center, pt.ToVector2() * 16);
                if (ds < best) { next = pt; best = ds; }
            }
            return next == default ? name : Bearing(player, next, name);
        }
        int target = d.Target;
        string instruction = d.Stage == 0
            ? (Main.dayTime ? Atlas.L("白昼 · 去鱼篓接幼鱼", "Day · collect fry at the creel") :
                Atlas.L("夜里 · 去灯盏接归鱼", "Night · meet the fish at the lantern"))
            : d.Stage == 2 ? Atlas.L("右键换息风轮", "Turn the Gillwheel") :
                Atlas.L("右键放鱼 · ", "Release at ") + StationName(target);
        return !Present || !d.Natural && d.Stage != 0 ? instruction :
            Bearing(player, Pump(target), instruction);
    }

    internal static void Tap(int x, int y)
    {
        if (Main.netMode == NetmodeID.Server || !WorldGen.InWorld(x, y, 6)) return;
        var p = Main.LocalPlayer;
        if (!p.active || p.dead || p.ghost) return;
        if (Main.netMode == NetmodeID.SinglePlayer) { Visit(p, x, y); return; }
        var d = p.GetModPlayer<KarstDiver>();
        if (d.Outbound > 0) return;
        d.Outbound = 8;
        var w = ModContent.GetInstance<Aftertides>().GetPacket();
        w.Write(TapCode); w.Write((ushort)x); w.Write((ushort)y); w.Send();
    }

    public static bool ReadPacket(BinaryReader reader, int opcode, int who)
    {
        if (opcode != TapCode && opcode != ReportCode) return false;
        long left = reader.BaseStream.Length - reader.BaseStream.Position;
        if (left < 4) return true;
        if (opcode == TapCode)
        {
            int x = reader.ReadUInt16(), y = reader.ReadUInt16();
            if (Main.netMode == NetmodeID.Server && (uint)who < Main.maxPlayers)
                Visit(Main.player[who], x, y);
            return true;
        }
        int stage = reader.ReadByte(), soaked = reader.ReadByte(), flags = reader.ReadByte(), note = reader.ReadByte();
        if (Main.netMode == NetmodeID.MultiplayerClient && Main.myPlayer < Main.maxPlayers &&
            stage <= 3 && soaked <= Bath && flags <= 3 && note <= 3)
        {
            var p = Main.LocalPlayer;
            var state = p.GetModPlayer<KarstDiver>();
            state.Stage = stage; state.Soak = soaked;
            state.Night = (flags & 1) != 0; state.Natural = (flags & 2) != 0;
            Announce(p, note);
        }
        return true;
    }

    internal static void Report(Player p, byte note)
    {
        if (Main.netMode == NetmodeID.SinglePlayer) { Announce(p, note); return; }
        if (Main.netMode != NetmodeID.Server || Netplay.Clients?[p.whoAmI]?.Socket?.IsConnected() != true) return;
        var d = p.GetModPlayer<KarstDiver>();
        var w = ModContent.GetInstance<Aftertides>().GetPacket();
        w.Write(ReportCode); w.Write((byte)d.Stage); w.Write((byte)d.Soak);
        w.Write((byte)((d.Night ? 1 : 0) | (d.Natural ? 2 : 0))); w.Write(note); w.Send(p.whoAmI);
    }

    static void Announce(Player p, int note)
    {
        if (note == 0 || Main.dedServ || p.whoAmI != Main.myPlayer) return;
        var d = p.GetModPlayer<KarstDiver>();
        string message = note == 1 ? Next(p) :
            (d.Night ? Atlas.L("归鱼入篓。", "The returning fish is home.") :
                Atlas.L("幼鱼在灯下安顿了。", "The fry has settled beneath the lantern.")) +
            Atlas.L("  获得息珠 ×", "  Gill Pearl ×") + (note - 1);
        Main.NewText(message, Tone(d.Night ? 2 : 0));
        SoundEngine.PlaySound(note > 1 ? SoundID.Item29 : SoundID.Item4, p.Center);
    }

    static bool Whole(Point foot, int which)
    {
        if (!WorldGen.InWorld(foot.X, foot.Y, 7)) return false;
        int type = StationType(which);
        for (int x = 0; x < 3; x++)
        for (int y = 0; y < 4; y++)
        {
            var cell = Main.tile[foot.X - 1 + x, foot.Y - 4 + y];
            if (!cell.HasUnactuatedTile || cell.TileType != type ||
                cell.TileFrameX != x * 18 || cell.TileFrameY != y * 18) return false;
        }
        return true;
    }

    public static bool Visit(Player p, int i, int j)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || p == null || !p.active || p.dead || p.ghost ||
            (uint)p.whoAmI >= Main.maxPlayers || !WorldGen.InWorld(i, j, 7)) return false;
        var d = p.GetModPlayer<KarstDiver>();
        if (d.Cool > 0) return false;
        d.Cool = 8;
        Vector2 aim = new(i * 16 + 8, j * 16 + 8);
        if (Vector2.DistanceSquared(p.Center, aim) > 112 * 112 ||
            !Collision.CanHitLine(p.position, p.width, p.height, aim - Vector2.One * 4, 8, 8)) return false;
        var t = Main.tile[i, j];
        if (!t.HasUnactuatedTile || TileLoader.GetTile(t.TileType) is not GillFurniture device) return false;
        int n = device.Part;
        Point foot = new(i - t.TileFrameX / 18 + 1, j - t.TileFrameY / 18 + 4);
        if (!Whole(foot, n)) return false;
        if (n != d.Target) { Report(p, 1); return false; }
        if (d.Stage == 0)
        {
            d.Night = n == 2;
            d.Natural = Present && Pump(n) == foot;
            d.Soak = 0;
            d.Stage = d.Night ? 2 : 1;
            Report(p, 1);
            return true;
        }
        if (d.Stage == 2)
        {
            d.Stage = d.Night ? 1 : 3;
            Report(p, 1);
            return true;
        }
        if (d.Stage != 3 || d.Soak < Bath) return false;
        d.Stage = d.Soak = 0;
        int count = FinishReturn(d.Night);
        Item.NewItem(p.GetSource_Misc("Aftertides:GillRun"), p.Hitbox, ModContent.ItemType<GillPearl>(), count);
        Report(p, (byte)(count + 1));
        return true;
    }

    public override void PostDrawTiles()
    {
        if (Main.dedServ || Main.gameMenu || Main.myPlayer >= Main.maxPlayers) return;
        var p = Main.LocalPlayer;
        var d = p.GetModPlayer<KarstDiver>();
        if (p.dead || p.ghost || d.Stage == 0 || Crossing.Running || Atlas.Busy()) return;
        var batch = Main.spriteBatch;
        batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp,
            null, null, null, Main.GameViewMatrix.TransformationMatrix);
        float t = Main.GlobalTimeWrappedHourly;
        bool left = p.direction < 0;
        var pivot = p.Center - Main.screenPosition +
            new Vector2((left ? 1 : -1) * (29 + 5 * MathF.Cos(2.7f * t)), -19 + 4 * MathF.Sin(3.5f * t));
        int frame = (int)(t * (Glass.Quiet ? 4f : 9f)) % 8;
        var src = new Rectangle(d.Night ? 36 : 0, frame * 22, 36, 22);
        batch.Draw(Ink.Art("Soundings/Fry"), pivot, src, Color.White, .10f * MathF.Sin(3 * t),
            new Vector2(18, 11), 1, left ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
        if (d.Stage == 1)
        {
            var icons = Ink.Art("Soundings/Bubbles");
            for (int k = 0; k < 6; k++)
                batch.Draw(icons, pivot + new Vector2(-18 + k * 6, 13),
                    new Rectangle(d.Soak >= 15 * (k + 1) ? 6 : 0, 0, 6, 6), Color.White);
        }
        batch.End();
    }
}
