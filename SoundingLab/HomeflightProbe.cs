using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Aftertides;
using T = Terraria.Main;

namespace SoundingLab;

// Run only from RelayChecks in the disposable test world. No result setter,
// teleport packet or completion command exists in the shipped mod.
public sealed partial class Probe
{
    void LandfallChecks()
    {
        int tagged = 0;
        for (int i = -1; i <= 20; i++)
        {
            int shore = i switch { 1 or 15 => 1, 2 => 0, 11 => 2, 12 => 3, _ => -1 };
            var port = IsletPost.Origin(shore);
            bool okay = RelayLandfall.Destination(i, out var at);
            Check(shore == RelayLandfall.Shore(i) && okay == (port != default), "chart port " + i);
            if (!okay) { Check(at == default, "unregistered port"); continue; }
            Check(at == new Vector2(port.X * 16 + 72, port.Y * 16 + 107), "stable centre " + i);
            tagged++;
        }
        Write($"Landfall: {tagged}/5 fixed destinations registered in fixture. Other routes leave no false pin.");
    }

    void HomeflightChecks(int choice, int shore)
    {
        var world = ModContent.GetInstance<Homeflight>();
        var save = new TagCompound(); world.SaveWorldData(save);
        var h = actor.GetModPlayer<SkyCrew>();
        var g = actor.GetModPlayer<HomeGuide>();
        var profile = new TagCompound(); g.SaveData(profile);
        var o = IsletPost.Origin(shore);
        var basePoint = o.ToVector2() * 16 + new Vector2(72, 106);
        var old = actor.Center; var oldVelocity = actor.velocity;
        var oldGravity = actor.gravDir;
        void Walk(int x = 0, int y = 0, int vy = 0, int frames = 1)
        {
            actor.Center = basePoint + new Vector2(x, y);
            actor.velocity = new Vector2(0, vy);
            for (int i = 0; i < frames; i++) { h.PostUpdate(); g.PostUpdate(); }
        }
        void Request(int sender, byte command, bool truncate = false)
        {
            using var buf = new MemoryStream();
            using (var w = new BinaryWriter(buf, System.Text.Encoding.UTF8, true))
            {
                w.Write(command);
                if (!truncate)
                {
                    w.Write((ushort)o.X); w.Write((ushort)o.Y); w.Write((byte)shore);
                }
            }
            buf.Position = 0;
            using var r = new BinaryReader(buf);
            Check(IsletPost.ReadPacket(r, 87, sender), "home request routing");
        }
        try
        {
            world.ClearWorld(); g.PlayerDisconnect(); actor.gravDir = 1;
            Walk(frames: 9);
            Check(!SkyRelay.BindPair(actor, o, shore, true) && !g.Paired, "return first, then tie");
            Request(T.maxPlayers, 0);
            Request(actor.whoAmI, 0, true);
            Request(actor.whoAmI, 4);
            using (var r = new BinaryReader(new MemoryStream(new byte[] {3,1,0,1,0,0,0,0,0,0,0,1,1})))
                Check(IsletPost.ReadPacket(r, 88, actor.whoAmI), "recognise but reject a false homecoming");
            Check(g.Leg < 0 && !g.Paired && !Homeflight.Knotted, "client cannot report an ending");
            Walk(290, frames: 10);
            Check(!SkyRelay.FlyHome(actor, o, shore), "home rejects remote start");
            Walk(frames: 10);
            Request(actor.whoAmI, 0);
            Check(g.Leg == 0, "walk start via request");
            Walk(frames: 10);
            Check(!SkyRelay.Begin(actor, o, shore, 0) && !IsletPost.Visit(actor, o.X + 4, o.Y + 7),
                "no simultaneous ledger or bells");
            Request(actor.whoAmI, 1);
            Check(g.Leg < 0 && !Homeflight.Knotted, "walk cancellation");
            Walk(frames: 10);
            Check(SkyRelay.FlyHome(actor, o, shore), "begin second walk");
            Walk(-280);
            Check(g.Leg < 0 && !Homeflight.Knotted, "walk abandons on departure");
            Walk(frames: 10);
            Check(SkyRelay.FlyHome(actor, o, shore), "begin final walk");
            for (int k = 0; k < 4; k++)
            {
                Check(g.Leg == k && SkyRelay.Choice(k) == 2 * k + choice, "branch selected by settled family");
                RelayPlate("Return_" + choice + "_" + k, o, shore, k, false);
                switch (2 * k + choice)
                {
                    case 0:
                        Walk(46); Check(g.Part == 0, "collect rope first");
                        Walk(-46); Walk(46);
                        break;
                    case 1:
                        Walk(-46, frames: 30); Check(g.Score == 0, "wait under the nest");
                        Walk(46, frames: 30);
                        break;
                    case 2:
                        Walk(frames: 160);
                        Check(g.Part == 0 && g.Leg == 1 && g.Score <= 8, "idling cannot light the banks");
                        for (int f = 161; f <= 400 && g.Leg == 1; f++)
                            Walk((int)MathF.Round(43 * MathF.Sin(f * .042f)));
                        break;
                    case 3:
                        Walk(46); Walk(-46); Check(g.Part == 1, "connect the middle plank");
                        Walk(0); Walk(-46);
                        break;
                    case 4:
                        Walk(-40); Walk(-40, -48, 4);
                        Check(g.Leg == k, "bowl only on ascent");
                        Walk(-40, -48, -5);
                        break;
                    case 5:
                        Walk(35, -48, -5); Walk(35, -12, -3);
                        Check(g.Leg == k, "breath only on return");
                        Walk(35, -12, 3);
                        break;
                    case 6:
                        Walk(-46); Walk(46); Check(g.Part == 1, "do not skip the high star");
                        Walk(0, -48, -4); Walk(46);
                        break;
                    case 7:
                        Walk(-46); Walk(0, -48, -4); Walk(frames: 23);
                        Check(g.Leg == k && g.Score == 23, "both birds land together");
                        Walk();
                        break;
                }
            }
            Check(g.Leg < 0 && Homeflight.Knotted && !g.Paired, "homecoming unlocks, never auto-equips");
            RelayPlate("Reunion_" + choice, o, shore, 3, false);
            var tag = new TagCompound(); world.SaveWorldData(tag);
            world.ClearWorld(); Check(!Homeflight.Knotted, "new world has no homecoming");
            world.LoadWorldData(tag); Check(Homeflight.Knotted, "homecoming save");
            using var stream = new MemoryStream();
            using (var w = new BinaryWriter(stream, System.Text.Encoding.UTF8, true)) world.NetSend(w);
            Check(stream.Length == 1, "one-byte return flag");
            world.ClearWorld(); stream.Position = 0;
            using (var rd = new BinaryReader(stream)) world.NetReceive(rd);
            Check(Homeflight.Knotted, "homecoming wire roundtrip");
            Walk(frames: 10);
            Request(actor.whoAmI, 2);
            Check(g.Paired && SkyRelay.CounterRoute(actor) == h.Style, "on foot keeps selected guide");
            Walk(vy: -4); Check(SkyRelay.CounterRoute(actor) == (h.Style ^ 1), "rise selects sister guide");
            actor.gravDir = -1;
            Check(SkyRelay.CounterRoute(actor) == h.Style, "inverted gravity falling");
            Walk(vy: 4); Check(SkyRelay.CounterRoute(actor) == (h.Style ^ 1), "inverted gravity rising");
            actor.gravDir = 1; Walk(frames: 10);
            RelayPlate("Double_" + choice, o, shore, 3, true);
            if (choice == 1) RelayCounterChecks(actor, h, o, shore, true);
            Walk(frames: 10);
            Request(actor.whoAmI, 3);
            Walk(vy: -5);
            Check(!g.Paired && SkyRelay.CounterRoute(actor) == h.Style, "untie restores normal controls");
            Write($"Homecoming {choice}: four route-specific movement checks, spoof, overlap, departure, cancel, optional pair, normal/inverted gravity and world roundtrip PASS.");
        }
        finally
        {
            g.PlayerDisconnect(); g.LoadData(profile);
            world.ClearWorld(); world.LoadWorldData(save);
            actor.Center = old; actor.velocity = oldVelocity; actor.gravDir = oldGravity;
        }
    }
}
