using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Aftertides;
using T = Terraria.Main;

namespace SoundingLab;

// Isolated Driftglass world only. Run immediately after IsletChecks(), with
// the same artificial test actor. No production code calls this assembly.
public sealed partial class Probe
{
    void RelayChecks()
    {
        Check(T.netMode == NetmodeID.Server && Voyage.Progress == 20, "relay probe insertion point");
        LandfallChecks();
        int[] offers = Enumerable.Range(0, 4).Where(k => IsletPost.Origin(k) != default).ToArray();
        if (offers.Length == 0)
        {
            Write("Relay: no registered post in this fixture; exercise with a station kit or a generated fixture.");
            return;
        }
        var world = ModContent.GetInstance<SkyRelay>();
        var voyage = ModContent.GetInstance<Voyage>();
        var remember = new TagCompound(); world.SaveWorldData(remember);
        var progress = new TagCompound(); voyage.SaveWorldData(progress);
        var p = actor;
        var h = p.GetModPlayer<SkyCrew>();
        var profile = new TagCompound(); h.SaveData(profile);
        int letters = IsletPost.Stamps, originalFacing = p.direction;
        Vector2 old = p.Center, oldVelocity = p.velocity;
        bool immune = p.immune;
        int shore = offers[0]; Point o = IsletPost.Origin(shore);
        Vector2 Centre() => o.ToVector2() * 16 + new Vector2(72, 106);
        void Tick(int count = 6) { for (int i = 0; i < count; i++) h.PostUpdate(); }
        void Hit(int action)
        {
            Check(SkyRelay.Input(p, action), $"relay input route={h.Mission} step={h.Step} action={action}");
            Tick();
        }
        uint Seq() => (uint)typeof(SkyCrew).GetField("Serial", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(h);
        void Packet(int opcode, int who, Action<BinaryWriter> body)
        {
            using var buf = new MemoryStream();
            using (var w = new BinaryWriter(buf, System.Text.Encoding.UTF8, true)) body(w);
            buf.Position = 0;
            using var r = new BinaryReader(buf);
            Check(IsletPost.ReadPacket(r, opcode, who), "relay packet recognised");
        }
        void Launch(BinaryWriter w)
        {
            w.Write((byte)0); w.Write((ushort)o.X); w.Write((ushort)o.Y); w.Write((byte)shore); w.Write((byte)1);
        }
        try
        {
            p.velocity = Vector2.Zero; p.direction = 1; p.immune = false;
            h.PlayerDisconnect(); world.ClearWorld();
            p.Center = Centre();
            voyage.ClearWorld();
            Check(!SkyRelay.Begin(p, o, shore, 0), "relay cannot bypass chapter");
            voyage.LoadWorldData(progress);
            Check(!SkyRelay.Begin(p, o, shore, 4) && !SkyRelay.Equip(p, o, shore, 7), "relay cannot skip the story or wear an unearned guide");
            Tick(); p.Center += new Vector2(400, 0);
            Check(!SkyRelay.Begin(p, o, shore, 0), "relay rejects remote start");
            Tick(); p.Center = Centre();
            Check(!SkyRelay.Begin(p, new Point(o.X + 1, o.Y), shore, 0), "relay rejects wrong origin");
            Tick();
            Packet(83, T.maxPlayers, Launch);
            Packet(83, p.whoAmI, w => w.Write((byte)0));
            Packet(85, p.whoAmI, w => w.Write(Enumerable.Repeat((byte)255, 20).ToArray()));
            Packet(86, p.whoAmI, w => w.Write(new byte[32]));
            Check(h.Mission == -1 && h.Style == -1 && h.Flight == 0 && SkyRelay.Choice(0) < 0, "relay forged snapshot or out-of-range sender");
            Packet(83, p.whoAmI, Launch);
            Check(h.Mission == 0, "valid relay packet");
            Tick(); uint id = Seq();
            void Stroke(BinaryWriter w) { w.Write(id); w.Write((byte)0); }
            Packet(84, p.whoAmI, Stroke); Tick();
            Check(h.Step == 1 && h.Mission == 0, "server position steers ship");
            Packet(84, p.whoAmI, Stroke); Tick();
            Check(h.Step == 1, "duplicate action ignored after cooldown");
            Hit(255); Check(h.Step == 0, "relay rewind");
            p.Center += new Vector2(0, 320); Tick();
            Check(h.Mission < 0 && !SkyRelay.Solved(0), "abandon on departure");
            p.Center = Centre();
            Write("Relay authority: locks, range, wrong tile, server-only snapshot, short packet, sender bounds, replay, rewind and departure PASS.");

            int total = 0;
            for (int choice = 0; choice < 2; choice++)
            {
                world.ClearWorld(); h.PlayerDisconnect();
                for (int k = 0; k < 4; k++)
                {
                    // The second pass deliberately plays all four chapters at
                    // one counter, the same path available to kit-built posts.
                    int home = choice == 0 ? offers[k % offers.Length] : offers[0];
                    for (int alternate = 0; alternate < 2; alternate++)
                    {
                        int route = k * 2 + (choice ^ alternate);
                        shore = alternate == 0 ? home : offers[(k + 1) % offers.Length];
                        o = IsletPost.Origin(shore); p.Center = Centre();
                        if (choice == 0 && alternate == 0) RelayPlate("Desk_" + k, o, shore, k, true);
                        Check(SkyRelay.Begin(p, o, shore, route), "relay start " + route);
                        Check(!SkyRelay.Input(p, 0), "relay opening debounce");
                        Tick();
                        Check(!SkyRelay.Input(p, 99) && h.Step == 0, "unrecognised move cannot earn progress");
                        Tick();
                        if (choice == 0) RelayPlate("Board_" + route, o, shore, k, true);
                        if (route < 2)
                        {
                            string path = route == 0 ? choice == 0 ? "LRCCRLC" : "CCRRLLC" : "CCCRCCL";
                            foreach (char side in path)
                            {
                                p.Center = Centre() + new Vector2(side == 'L' ? -46 : side == 'R' ? 46 : 0, 0);
                                Hit(0);
                                if (route == 0 && h.Step == 5 && choice == 1)
                                {
                                    var board = typeof(SkyCrew).GetField("Board", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(h);
                                    int cargo = (int)board.GetType().GetField("C", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(board);
                                    Check(cargo >= 0 && cargo <= 4, "no phantom basket below the five-row wire field");
                                }
                            }
                        }
                        else if (route < 4)
                        {
                            for (int mirror = 0; mirror < 6; mirror++)
                            {
                                if (mirror == (SkyRelay.Choice(0) == 0 ? 0 : 5) || route == 3 && mirror == 4) continue;
                                Hit(mirror);
                            }
                        }
                        else if (route < 6)
                        {
                            string valves = SkyRelay.Choice(1) == 2 ?
                                (route == 4 ? "34303" : "343034") : (route == 4 ? "0434303" : "5152515");
                            foreach (char valve in valves) Hit(valve - '0');
                            Check(!SkyRelay.Input(p, 6) && !SkyRelay.Solved(route), "must walk to the whale");
                            Tick();
                            p.Center = Centre() + new Vector2(route == 4 ? -46 : 46, 0);
                            Hit(6);
                        }
                        else
                        {
                            string line = SkyRelay.Choice(2) == 4 ?
                                (route == 6 ? "320764356" : "32071283") : (route == 6 ? "310764356" : "31071283");
                            foreach (char star in line) Hit(star - '0');
                        }
                        Check(h.Mission == -1 && h.Style == route && SkyRelay.Solved(route), "relay ending " + route);
                        Check(SkyRelay.Choice(k) == 2 * k + choice && SkyRelay.Home(k) == home,
                            "retelling must not overwrite the first home");
                        if (alternate == 0) RelayPlate("Nest_" + choice + "_" + k, o, shore, k, false);
                        if(choice==0&&alternate==0)
                            RelayPlate("Letter_"+route,o,shore,k,true,route);
                        if(choice==0&&alternate==1)
                            RelayPlate("Pair_"+k,o,shore,k,true);
                        total++;
                    }
                }
                var tag = new TagCompound(); world.SaveWorldData(tag);
                world.ClearWorld(); Check(SkyRelay.Choice(0) < 0, "empty sky");
                world.LoadWorldData(tag);
                Check(Enumerable.Range(0, 8).All(SkyRelay.Solved), "eight routes saved");
                using var stream = new MemoryStream();
                using (var w = new BinaryWriter(stream, System.Text.Encoding.UTF8, true)) world.NetSend(w);
                Check(stream.Length == 3, "three-byte relay ledger");
                world.ClearWorld(); stream.Position = 0;
                using (var r = new BinaryReader(stream)) world.NetReceive(r);
                Check(Enumerable.Range(0, 8).All(SkyRelay.Solved), "eight routes synced");
                for (int k = 0; k < 4; k++)
                    Check(SkyRelay.Choice(k) == 2 * k + choice &&
                        SkyRelay.Home(k) == (choice == 0 ? offers[k % offers.Length] : offers[0]), "relay first home saved " + k);
                Check(IsletPost.Stamps == letters && Voyage.Progress == 20, "letters and bosses independent");
                HomeflightChecks(choice, offers[0]);
                Check(IsletPost.Stamps == letters && Voyage.Progress == 20, "homecoming cannot overwrite letters or bosses");
            }
            Write($"Relay: {total}/16 crossings, both sets of first choices, one-post and multi-post routes, late return, save and 3-byte wire roundtrip PASS.");
            shore = offers[0]; o = IsletPost.Origin(shore);
            RelayCounterChecks(p, h, o, shore);
        }
        finally
        {
            if (h.Mission >= 0) SkyRelay.Input(p, 254);
            h.PlayerDisconnect(); h.LoadData(profile);
            p.Center = old; p.direction = originalFacing; p.velocity = oldVelocity; p.immune = immune;
            world.ClearWorld(); world.LoadWorldData(remember); voyage.LoadWorldData(progress);
        }
    }

    void RelayCounterChecks(Player p, SkyCrew h, Point o, int shore, bool rising = false)
    {
        Vector2 origin = o.ToVector2() * 16 + new Vector2(72, 106);
        var nav = p.GetModPlayer<Navigator>();
        var answer = typeof(Navigator).GetMethod("Answer", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var read = typeof(Navigator).GetField("Charge", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var tests = new[] { new Vector2(300,0), new Vector2(84,0), new Vector2(144,24), new Vector2(70,0),
            new Vector2(0,-86), new Vector2(0,-150), new Vector2(220,0), new Vector2(65,65) };
        for (int route = 0; route < 8; route++)
        {
            p.Center = origin; p.velocity = Vector2.Zero; p.direction = 1;
            for (int t = 0; t < 6; t++) h.PostUpdate();
            Check(SkyRelay.Equip(p, o, shore, rising ? route ^ 1 : route), "equip guide " + route);
            foreach (var z in T.ActiveProjectiles) z.active = false;
            Check((bool)Ask("TryCall", p, 0), "relay sparring boss");
            var n = T.npc.First(z => z.active && z.ModNPC is TideLord);
            Projectile Make(EchoMode kind, Vector2 target, float speed = -1)
            {
                int j = Projectile.NewProjectile(n.GetSource_FromAI(), target, new Vector2(speed, 0),
                    ModContent.ProjectileType<Echo>(), 17, 0, T.myPlayer, n.whoAmI, (int)kind, kind == EchoMode.Tell ? 90 : 0);
                var s = T.projectile[j];
                int age = kind is EchoMode.Beam or EchoMode.Bud ? 48 : 7;
                for (int f = 0; f < age; f++) s.ModProjectile.AI();
                s.Center = target;
                return s;
            }
            try
            {
                nav.UpdateDead(); nav.PostUpdate();
                for (int g = 0; g < 5; g++)
                {
                    Make(EchoMode.Bolt, origin + new Vector2(48, 0), 1);
                    nav.PostUpdate();
                    Check((int)read.GetValue(nav) == g + 1, "relay charge " + g);
                    for (int t = 0; t < 26; t++) nav.PostUpdate();
                }
                var first = Make(EchoMode.Bolt, origin + new Vector2(51, 0));
                var distant = Make(EchoMode.Bolt, origin + new Vector2(450, 200));
                if (rising) p.velocity = new Vector2(0, -4);
                Check(SkyRelay.CounterRoute(p) == route, "correct guide when casting " + route);
                Check((bool)answer.Invoke(nav, null) && h.Flight > 0 && !first.active && distant.active,
                    "base V still gates and clears normally " + route);
                var target = origin + tests[route];
                var note = Make(EchoMode.Bolt, target);
                var beam = Make(EchoMode.Beam, target);
                var seed = Make(EchoMode.Bud, target);
                var warning = Make(EchoMode.Tell, target);
                void Walk(int x, int y, int vy = 0)
                {
                    p.Center = origin + new Vector2(x, y); p.velocity = new Vector2(0, vy);
                    h.PostUpdate();
                }
                if (route != 2)
                {
                    Walk(0,0);
                    Check(note.active, "no automatic pulse while waiting " + route);
                }
                switch (route)
                {
                    case 0: for (int f = 0; f < 39; f++) h.PostUpdate(); break;
                    case 1: Walk(126,0); Walk(0,0); break;
                    case 2: Walk(0,0); break;
                    case 3: Walk(160,0); break;
                    case 4: Walk(0,-48,-4); break;
                    case 5: Walk(0,96,4); Walk(0,96); break;
                    case 6: Walk(-116,0); Walk(116,0); break;
                    case 7: Walk(130,0); Walk(130,130); break;
                }
                Check(!note.active && h.Cuts == 1 && beam.active && seed.active && warning.active && distant.active,
                    "relay only catches live notes " + route);
                if (!rising) RelayPlate("Counter_" + route, o, shore, route / 2, false);
                n.ai[1]++;
                h.PostUpdate();
                Check(h.Flight == 0, "relay expires on phase " + route);
            }
            finally
            {
                foreach (var z in T.ActiveProjectiles) z.active = false;
                n.active = false;
                nav.UpdateDead();
            }
        }
        Write((rising ? "Twin pennant" : "Relay counter") + ": 8/8 real five-graze Answer() calls, movement triggers, ordinary notes only, beam/seed/warning protected and change-of-phase cancellation PASS.");
    }

    void RelayPlate(string key, Point o, int shore, int chapter, bool ui, int ending=-1)
    {
        if (device == null || font == null) return;
        int oldPlayer = T.myPlayer, width = T.screenWidth, height = T.screenHeight;
        Vector2 camera = T.screenPosition;
        bool screen = T.drawToScreen;
        try
        {
            T.myPlayer = actor.whoAmI; T.screenWidth = W; T.screenHeight = H; T.drawToScreen = true;
            T.screenPosition = o.ToVector2() * 16 + new Vector2(72, 106) - new Vector2(W / 2f, ui ? 555f : 405f);
            device.SetRenderTarget(target); device.Clear(new Color(21, 38, 58));
            batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null);
            TideWindow.Passage(batch, W, H, T.screenPosition, chapter * 5 + 1, chapter * 4.3f + shore, 1);
            for (int y = o.Y - 16; y <= o.Y + 23; y++)
            for (int x = o.X - 32; x <= o.X + 40; x++)
            {
                if (!WorldGen.InWorld(x, y, 1)) continue;
                var t = T.tile[x, y];
                if (!t.HasTile) continue;
                var item = TileLoader.GetTile(t.TileType);
                if (item is not (PostalStation or PostalBlock)) continue;
                int wide = 16, high = 16, dy = 0, fx = 0, fy = 0;
                short u = t.TileFrameX, v = t.TileFrameY;
                item.SetDrawPositions(x, y, ref wide, ref dy, ref high, ref u, ref v);
                if (item is PostalStation) item.AnimateIndividualTile(t.TileType, x, y, ref fx, ref fy);
                var map = maps[item.Texture["Aftertides/Assets/".Length..]];
                batch.Draw(map, new Vector2(16*x, 16*y+dy) - T.screenPosition,
                    new Rectangle(u + fx, v + fy, wide, high), Color.White);
                item.PostDraw(x, y, batch);
            }
            var h = actor.GetModPlayer<SkyCrew>();
            Call(typeof(SkyRelay), "DrawCommunity", batch, o, shore, actor);
            var g = actor.GetModPlayer<HomeGuide>();
            if (g.Leg >= 0) Call(typeof(SkyRelay), "DrawWalk", batch, g, T.screenPosition);
            if (g.Leg >= 0 || key.StartsWith("Reunion_")) Call(typeof(SkyRelay), "DrawCaption", g, false);
            if (ui) Call(typeof(SkyRelay), "DrawLedger", h, shore, chapter, ending, false);
            if (h.Flight > 0) Call(typeof(SkyRelay), "DrawTail", batch, h, T.screenPosition);
            Save("Relay_" + key);
        }
        finally
        {
            T.myPlayer = oldPlayer; T.screenWidth = width; T.screenHeight = height;
            T.screenPosition = camera; T.drawToScreen = screen;
        }
    }
}
