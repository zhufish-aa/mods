using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Aftertides;
using T = Terraria.Main;

namespace SoundingLab;

public sealed partial class Probe
{
    sealed partial class Trek
    {
        byte[] previousSession;

        // A separate, explicitly staged retry AFTER a real field passage.
        // Controlled slot positions isolate membership transitions and are
        // never used for the island arrival, the clear, or a second award.
        public void Handover(int i)
        {
            Rest(110);
            Check(T.dedServ && T.netMode == NetmodeID.Server && T.myPlayer == 255 &&
                T.player[0] == actor && !T.player[1].active && !T.player[2].active &&
                Netplay.Clients?.Any(c => c?.Socket?.IsConnected() == true) != true &&
                previousSession != null && Landfall.At(i, actor.Center) && Landfall.Has(i) &&
                !(bool)GetPass("Running") && PassageWitness.Live == null, "isolated second attempt only");
            int me = T.myPlayer, net = T.netMode;
            var original = T.player.Take(3).ToArray();
            var prior = JipBytes(route.NetSend);
            int material = (int)Call(ProgramType("Soundings"), "Spool", i / 5);
            int seal = Heritage.Seal(i), shard = ModContent.ItemType<HarmonicShard>();
            var cargo = new[] { material, seal, shard }.Select(id => JipAmount(id)).ToArray();
            uint passport = Landfall.Passport, story = Voyage.Completed;
            Write($"TREK-RELIEF-SETUP #{i + 1:00} controlled players and positions; " +
                "one already-earned voyage. Session retry must cancel or time out without extra credit.");
            try
            {
                new ReliefCrew(this, i).Run();
                Check(!(bool)GetPass("Running") && ActiveStat("Recipient") == -1 &&
                    prior.SequenceEqual(JipBytes(route.NetSend)) && passport == Landfall.Passport && story == Voyage.Completed &&
                    new[] { material, seal, shard }.Select(id => JipAmount(id)).SequenceEqual(cargo) &&
                    !T.npc.Any(n => n.active && n.ModNPC is UndertowShade),
                    "no abandoned retry changes a rank, world choice, or grant");
            }
            finally
            {
                T.myPlayer = me;
                T.netMode = net;
                Array.Copy(original, T.player, original.Length);
            }
            Write($"TREK-RELIEF #{i + 1:00} restored=3 unchanged=true issues=[{string.Join(",", ContractFailures)}]");
        }

        sealed class ReliefCrew
        {
            readonly Trek trek;
            readonly int index;
            readonly Vector2 pier, bench;
            readonly byte leave = (byte)GetPass("Leave");
            Player a, b, back;
            byte[] opening;
            int epoch;

            public ReliefCrew(Trek trek, int index)
            {
                this.trek = trek;
                this.index = index;
                pier = trek.Site(index);
                bench = pier + new Vector2(-420, -130);
            }

            static int S(string field) => ActiveStat(field);
            static bool Member(Player p) => ((bool[])GetPass("crew"))[p.whoAmI];
            static bool Live => (bool)GetPass("Running");
            static Vector2 Spot(string key = "Spot") => (Vector2)ReadMark(C("Sample"), key);
            void Leave(Player p, int session) => JipSend(p.whoAmI, leave, (byte)session, (byte)(session >> 8));
            void Tick(int count = 1)
            {
                for (int t = 0; t < count; t++)
                {
                    foreach (var p in T.ActivePlayers)
                        p.GetModPlayer<Navigator>().PreUpdate();
                    trek.route.PostUpdateEverything();
                }
            }
            void Until(Func<bool> condition, int max, string what)
            {
                for (int k = 0; Live && !condition() && k < max; k++)
                    Tick();
                Check(Live && condition(), $"#{index + 1} {what}");
            }
            void Join(string phase)
            {
                var before = JipWave(true);
                trek.host.JipSnapshot($"relief-{index + 1:00}-{phase}", opening, trek.previousSession);
                Check(before.SequenceEqual(JipWave(true)) && S("Session") == epoch, "handoff survives client reconstruction");
            }

            public void Run()
            {
                a = JipPlayer(0, "Departing", pier);
                b = JipPlayer(1, "Standby", bench);
                b.active = false;
                JipPlayer(2, "Observer", bench, false);
                JipSend(0, (byte)GetPass("Start"), (byte)(128 | index), 0);
                Check(Live && S("Route") == index && S("Captain") == 0 && (bool)GetPass("Offshore") &&
                    !(bool)GetPass("Storm"), "real field retry via command handler");
                epoch = S("Session");
                opening = JipWave(true);
                a.Center = bench;
                Tick(65);
                Check(S("Elapsed") == -1 && S("Step") == 0, "late player misses launch but not first cue");
                b.active = true;
                Check(!Member(b), "mere arrival is not a contribution");
                Join("fresh");
                if (index == 0)
                    HeldPlate();
                else if (index == 9)
                    LostHelm();
                else
                    Choice();
            }

            // The departing captain reconnects on a different slot. Neither
            // the new occupant nor a recycled display name confers authority.
            void Promote()
            {
                Check(Member(b) && !Member(T.player[2]), "only the helper contributed");
                JipDrop(a);
                var replacement = JipPlayer(0, "New occupant", bench);
                JipDrop(T.player[2]);
                back = JipPlayer(2, a.name, bench);
                Leave(replacement, epoch);
                Leave(back, epoch);
                Leave(b, epoch - 1);
                Check(Live && S("Captain") == 1 && Member(b) && !Member(back) && !Member(replacement),
                    "only the contributing helper can cancel");
                Join("handoff");
            }

            void HeldPlate()
            {
                var shell = Spot();
                b.Center = shell;
                Until(() => S("Step") == 1, 30, "assistant opens shell");
                Until(() => (float)ReadMark(C("Sample"), "Fraction") >= .68f, 140, "preloaded surf");
                Check(S("Marker") == 3 && S("Carrier") == 1, "the helper held the plate");
                Join("held");
                JipDrop(b);
                var newcomer = JipPlayer(1, "Never stood", shell - new Vector2(0, 65));
                Check(S("Captain") == 0 && S("Carrier") == 0 && !Member(newcomer),
                    "the actual captain inherits cargo, not the occupant of the old slot");
                Leave(newcomer, epoch);
                Until(() => S("Step") != 1 || S("Errors") != 0, 55, "resolve one surf crest");
                bool inherited = S("Step") != 1 || S("Errors") != 1 || Member(newcomer);
                if (inherited)
                    trek.ContractFailures.Add("crab-preload-crossed-slot");
                trek.Write($"TREK-SURF-DROP inherited={inherited} next={S("Step")} miss={S("Errors")} " +
                    $"creditedReplacement={Member(newcomer)}");
                Leave(a, epoch);
            }

            void LostHelm()
            {
                b.Center = Spot() + new Vector2(0, 21);
                b.velocity = new Vector2(0, -3);
                Tick();
                Check(S("Stock") == 1 && S("Other") == 1 && S("Marker") == 0, "first lever from below");
                Promote();
                b.Center = bench;
                Tick(5);
                Check(S("Stock") == 1 && S("Value") == 5, "handoff retains the moving lift");
                JipDrop(b);
                var replacement = JipPlayer(1, "Spectator", bench);
                Leave(replacement, epoch);
                Tick(130);
                Check(Live && S("Step") == 0 && S("Value") == 5 && !Member(replacement),
                    "all contributors gone: grace counts, lift does not advance");
                Tick();
                Check(!Live, "orphaned lift expires on the 131st tick");
                trek.Write("TREK-HELM-DROP preserved=5 grace=130 expired=131");
            }

            void Choice()
            {
                bool mail = index == 19;
                int before = S(mail ? "Letter" : "Grove");
                int targets = mail ? 3 : 1;
                for (int i = 0; i < targets; i++)
                {
                    b.Center = Spot();
                    Until(() => S("Step") == i + 1, 40, "helper reaches each mark");
                }
                var left = Spot();
                b.Center = Spot("Guide");
                Until(() => S("Marker") == 1 && S("Value") == 8, 80, "right side takes the first hold");
                Promote();
                back.Center = left;
                Tick(2);
                Check(S("Marker") == 1 && S("Value") == 10 && !Member(back), "later arrival cannot displace occupied side");
                b.Center = bench;
                Tick();
                Check(S("Marker") == 0 && S("Value") == 1, "changing sides starts a new hold");
                // Planting enrols the gardener on contact. A seal only names
                // its sender after the vote is confirmed by the final frame.
                if (mail)
                {
                    Tick(22);
                    Check(S("Value") == 23 && S("Recipient") == -1 && !Member(back),
                        "an uncommitted seal grants neither address nor helm");
                    Join("pending-vote");
                    Tick();
                }
                Check(Member(back), "the new action earns membership");
                JipDrop(b);
                var observer = JipPlayer(1, "Same chair", bench);
                Leave(observer, epoch);
                Check(Live && S("Captain") == 2, "returnee earns the helm through new actions");
                Join("returnee");
                if (!mail)
                    Tick(23);
                Check(S("Step") == targets + 1 && S(mail ? "Letter" : "Grove") == before &&
                    (mail ? S("Recipient") == 0 : S("Stock") == 1 && S("Other") == 0),
                    "chosen result remains provisional");
                if (!mail)
                    Join("provisional");
                Leave(back, epoch);
                Check(!Live && S(mail ? "Letter" : "Grove") == before,
                    "the authorized cancellation preserves the previous field result");
                trek.Write($"TREK-CHOICE-DROP #{index + 1:00} captain=0>1>2 hold=8>10>1>24 admittedAt={(mail ? 24 : 1)} world={before}");
            }
        }
    }
}
