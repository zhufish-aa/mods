using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Aftertides;
using T = Terraria.Main;

namespace SoundingLab;

public sealed partial class Probe
{
    // A bounded mechanics fixture AFTER the ordinary field voyage. Nothing in
    // this fixture writes Grove, rank, charge, cooldown, boss state or rewards.
    void OrchardTrial(string mode)
    {
        int expected = mode == "orchardbare" ? -1 : mode[^1] - '0';
        Check(T.dedServ && T.netMode == NetmodeID.Server && T.myPlayer == 255 &&
            T.player.Take(T.maxPlayers).Count(p => p?.active == true) == 1 && T.player[0] == actor && !T.player[1].active &&
            !NPC.downedPlantBoss && !Voyage.Cleared(8) && ActiveStat("Grove") == expected &&
            !(bool)GetPass("Running"), "post-passage orchard fixture, one real pilot");
        if (expected == -1)
        {
            Check(!Landfall.Has(7) && Landfall.Has(6) && Why(7) == "", "no unstamped orchard loan");
            Voyage.Record(7); // Story checkpoint only: #08 boss cleared, no garden.
        }
        Check(Voyage.Completed == 0xffu && Why(8) != "", "Plantera gate before #09");
        Write($"TREK-ORCHARD-FIXTURE warm={expected}; story through #08. Next: Plantera flag, " +
            "one injured field pilot plus one independent test slot, controlled Echo trajectories and distances. " +
            "Server packet handler, not sockets. Boss movement paused except actual retreat. No victory fixture.");
        uint original = Landfall.Passport;
        var old = T.player[1];
        int life = actor.statLife;
        var start = actor.Center;
        var motion = actor.velocity;
        bool dead = actor.dead;
        int me = T.myPlayer, net = T.netMode;
        try
        {
            actor.statLife = actor.statLifeMax2 - 96;
            var guest = T.player[1] = new Player
            {
                whoAmI = 1, active = true, dead = false, ghost = false, name = "Second listener",
                Center = start - new Vector2(1200, 440),
                statLife = 396, statLifeMax = 400, statLifeMax2 = 400
            };
            var meter = new SpringCheck(this, actor, guest, expected);
            meter.Run();
            Check(Voyage.Completed == 0xffu && !Voyage.Cleared(8) && Landfall.Passport == original &&
                ActiveStat("Grove") == expected && !T.npc.Any(n => n.active && n.ModNPC is TideLord) &&
                !T.projectile.Any(h => h.active && h.ModProjectile is Echo),
                "no leaked trial objects, no undocumented progress");
        }
        finally
        {
            T.myPlayer = me;
            T.netMode = net;
            actor.statLife = life;
            actor.Center = start;
            actor.velocity = motion;
            actor.dead = dead;
            T.player[1] = old;
        }
        Write($"TREK-ORCHARD-PASS warm={expected} independentSlots=2 firstOnly=true reentry=true death=true freshBoss=true controlBoss=true");
    }

    sealed class SpringCheck
    {
        readonly Probe host;
        readonly Player pilot, guest;
        readonly int warm;
        readonly global::Aftertides.Aftertides mod = ModContent.GetInstance<global::Aftertides.Aftertides>();
        NPC leader;

        public SpringCheck(Probe host, Player pilot, Player guest, int warm)
        {
            this.host = host;
            this.pilot = pilot;
            this.guest = guest;
            this.warm = warm;
        }

        static int Read(Player p, string key) =>
            (int)typeof(Navigator).GetField(key, BindingFlags.NonPublic | BindingFlags.Instance)
            .GetValue(p.GetModPlayer<Navigator>());
        static int Notes(Player p) => Read(p, "Charge");
        static int Wait(Player p) => Read(p, "Rest");

        // Normal CallBoss and Tune opcodes emitted by the production client.
        void Send(Player p, params byte[] payload)
        {
            using var packet = new BinaryReader(new MemoryStream(payload, writable: false));
            mod.HandlePacket(packet, p.whoAmI);
        }

        void Tick(int n = 1)
        {
            for (int t = 0; t < n; t++)
            {
                foreach (var p in new[] { pilot, guest })
                {
                    var bar = p.GetModPlayer<Navigator>();
                    bar.PreUpdate();
                    bar.PostUpdate();
                }
            }
        }

        void Summon(byte index)
        {
            Tick(36);
            Send(pilot, 1, index);
            leader = T.npc.Single(n => n.active && n.ModNPC is TideLord);
            Check(((TideLord)leader.ModNPC).Index == index, "actual summoned conductor");
            Tick();
            Check(Notes(pilot) == 0 && Notes(guest) == 0 &&
                Read(pilot, "Solo") == leader.whoAmI && Read(guest, "Solo") == leader.whoAmI,
                "two listeners entered an empty encounter meter");
        }

        // Use the normal boss retreat path, never deactivate or kill it by hand.
        void Retreat()
        {
            var a = pilot.Center;
            var b = guest.Center;
            try
            {
                pilot.Center = a - new Vector2(5200, 0);
                guest.Center = b - new Vector2(5200, 0);
                Tick();
                for (int j = 0; j < 112 && leader.active; j++)
                    leader.ModNPC.AI();
                Check(!leader.active && Read(pilot, "Solo") == -1 && Read(guest, "Solo") == -1,
                    "encounter really ended in retreat");
            }
            finally
            {
                pilot.Center = a;
                guest.Center = b;
            }
        }

        Projectile Note(Player p, Vector2 offset, Vector2 velocity, EchoMode kind = EchoMode.Bolt, int age = 7)
        {
            int k = Projectile.NewProjectile(leader.GetSource_FromAI(), p.Center + offset, velocity,
                ModContent.ProjectileType<Echo>(), 17, 0, T.myPlayer, leader.whoAmI, (int)kind, kind == EchoMode.Tell ? 90 : 0);
            Check((uint)k < T.maxProjectiles, "room for a metering probe");
            var h = T.projectile[k];
            for (int i = 0; i < age; i++)
                h.ModProjectile.AI();
            Check(h.active, "live native Echo");
            return h;
        }

        // One moving bolt passes above the listener from the left. Repeated
        // reads of that one note must not count as five different grazes.
        void Charge(Player p)
        {
            Check(Wait(p) == 0 && Notes(p) is 0 or 1, "meter ready to hear notes");
            int hp = p.statLife;
            for (int before = Notes(p); before < 5; before++)
            {
                var h = Note(p, new Vector2(-16, -44), new Vector2(4, 0));
                Tick();
                Check(Notes(p) == before + 1 && h.active, "one audible outgoing note");
                if (before < 4)
                {
                    Send(p, 2);
                    Tick(24);
                    Check(Notes(p) == before + 1 && Wait(p) == 0 && h.active && p.statLife == hp,
                        "partial gauge and duplicate note do not spend the first reply");
                }
                h.Kill(); // Discard only this diagnostic sample after checking it.
            }
            Check(Notes(p) == 5, "five earned notes");
        }

        void Reply(Player p, string label, bool first)
        {
            bool garden = first && warm >= 0;
            int reach = garden ? 228 + (4 - warm) * 22 : 228;
            int hp = p.statLife;
            int heal = garden ? Math.Min(warm * 6, p.statLifeMax2 - hp) : 0;
            int leave = garden && warm == 0 ? 1 : 0;
            Charge(p);
            Projectile Boundary(int x)
            {
                var shot = Note(p, new Vector2(x - 7, 0), Vector2.UnitX);
                Check(Math.Abs(Vector2.Distance(shot.Center, p.Center) - x) < .01f, "precise radial sample " + x);
                return shot;
            }
            var inside = Boundary(reach - 1);
            var edge = Boundary(reach);
            var outside = Boundary(reach + 1);
            var beam = Note(p, new Vector2(76, 0), Vector2.UnitX, EchoMode.Beam, 48);
            var pod = Note(p, new Vector2(65, 0), Vector2.UnitX, EchoMode.Bud, 48);
            var warning = Note(p, new Vector2(62, 0), Vector2.UnitX, EchoMode.Tell);
            Send(p, 2);
            host.Write($"TREK-SPRING {label} slot={p.whoAmI} boss={((TideLord)leader.ModNPC).Index + 1:00} " +
                $"hp={hp}->{p.statLife} radius={reach} clear={(!inside.active ? 1 : 0)}{(!edge.active ? 1 : 0)}{(!outside.active ? 1 : 0)} " +
                $"kept={Notes(p)} cooldown={Wait(p)}");
            Check(!inside.active && !edge.active && outside.active && beam.active && pod.active && warning.active,
                "exact inclusive pulse radius, never a beam, seed or warning");
            Check(p.statLife - hp == heal && p.statLife <= p.statLifeMax2 && Notes(p) == leave && Wait(p) == 270,
                "expected healing, carried note and cooldown " + label);
            Send(p, 2);
            Check(p.statLife - hp == heal && Notes(p) == leave && Wait(p) == 270 && outside.active,
                "immediate repeated key has no effect");
            foreach (var sample in new[] { outside, beam, pod, warning })
                sample.Kill();
        }

        public void Run()
        {
            Tick(45);
            Send(pilot, 1, 8);
            Check(!T.npc.Any(n => n.active && n.ModNPC is TideLord), "real call rejected before Plantera");
            NPC.downedPlantBoss = true;
            Check(host.Why(8) == "", "checkpoint now unlocks #09");
            Summon(8);
            Reply(pilot, "first", true);
            int firstHealth = pilot.statLife;
            Check(guest.statLife == 396 && Notes(guest) == 0 && Wait(guest) == 0, "no shared health or charge");
            Reply(guest, "second-pilot-cap", true);
            Check(pilot.statLife == firstHealth && Wait(pilot) is > 1 and < 270, "independent player timer");
            Tick(Wait(pilot) - 1);
            Check(Wait(pilot) == 1, "final locked frame");
            Tick();
            Reply(pilot, "same-boss", false);
            var berth = pilot.Center;
            pilot.Center = berth - new Vector2(3300, 0);
            Tick();
            Check(Read(pilot, "Solo") == -1 && Wait(pilot) == 0 && Notes(pilot) == 0, "meter resets outside the fight");
            pilot.Center = berth;
            Tick();
            Reply(pilot, "return-to-same-boss", false);
            pilot.dead = true;
            pilot.GetModPlayer<Navigator>().UpdateDead();
            pilot.dead = false;
            Tick();
            Reply(pilot, "same-boss-after-death", false);
            var previous = leader.ModNPC;
            Retreat();
            Summon(8);
            Check(!ReferenceEquals(previous, leader.ModNPC), "fresh boss instance");
            Reply(pilot, "fresh-boss", true);
            Retreat();
            Summon(7);
            Reply(pilot, "unrelated-boss", false);
            Retreat();
        }
    }
}
