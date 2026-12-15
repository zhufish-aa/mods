using System;
using System.Collections.Generic;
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
        public readonly List<string> ContractFailures = new();

        // A server and a receiver share one CLR in this isolated fixture. Never
        // decode a packet on the authority. Snapshot static state, switch roles,
        // clear the receiver's route, then restore and compare the author again.
        sealed partial class WireWatch
        {
            readonly Trek trek;
            readonly int index, stages;
            readonly byte[] opening, openingDelta;
            readonly Crossing system = ModContent.GetInstance<Crossing>();
            readonly HashSet<int> visited = new();
            readonly HashSet<string> readings = new();
            int joins, rejected, cases;
            bool tested;

            public WireWatch(Trek trek, int i)
            {
                this.trek = trek;
                index = i;
                stages = ActiveStat("Goal");
                opening = JipWave(true);
                openingDelta = JipWave(false);
                Check(T.dedServ && T.netMode == NetmodeID.Server && ActiveStat("Age") == 0 &&
                    T.player[0] == trek.actor && !T.player[1].active &&
                    Netplay.Clients?.Any(c => c?.Socket?.IsConnected() == true) != true, "purely local receive fixture");
            }

            byte[] World() => JipBytes(system.NetSend);
            static void Report(byte[] fields) => JipSend(255, (byte)GetPass("Report"), fields);

            void ClearReceiver()
            {
                Check(T.netMode == NetmodeID.MultiplayerClient, "receiver role only");
                system.ClearWorld();
                Array.Clear((Vector2[])GetPass("Quays"));
            }

            void Receiver(byte[] original, Action action)
            {
                int owner = T.myPlayer, net = T.netMode;
                var prior = T.player[1];
                var crew = ((bool[])GetPass("crew")).ToArray();
                var restore = JipSaveState();
                try
                {
                    T.netMode = NetmodeID.MultiplayerClient;
                    T.myPlayer = 1;
                    JipPlayer(1, "Late reader", trek.actor.Center);
                    ClearReceiver();
                    action();
                }
                finally
                {
                    T.netMode = net;
                    T.myPlayer = owner;
                    T.player[1] = prior;
                    restore();
                }
                Check(original.SequenceEqual(World()) && crew.SequenceEqual((bool[])GetPass("crew")),
                    "receiver must leave the authority and contributors unchanged");
            }

            public void Observe(object cue, int step, string kind)
            {
                // First view of every stage, plus its harder-to-serialize state.
                bool first = visited.Add(step);
                int value = ActiveStat("Value"), stock = ActiveStat("Stock");
                int mark = ActiveStat("Marker"), elapsed = ActiveStat("Elapsed");
                float wave = (float)ReadMark(cue, "Fraction");
                bool interesting = kind switch
                {
                    "Dock" => mark >= 2 && wave >= .63f,
                    "Plant" => value >= 6 && mark is 0 or 1,
                    "Vane" => stock != 0 && mark >= 0,
                    "Register" => value >= 6 && ActiveStat("Recipient") >= 0,
                    "Seal" => elapsed >= 15,
                    "Guard" => stock > 0,
                    "Petals" => stock > 0 && value > 0,
                    "Scale" => value > 0 && ActiveStat("Other") > 0,
                    _ => value >= 4 || wave is >= .45f and <= .95f
                };
                bool extra = interesting && readings.Add($"{step + 1}:{kind}");
                if (!first && !extra)
                    return;

                var full = JipWave(true);
                var delta = JipWave(false);
                var current = World();
                string label = $"#{index + 1:00}/{step + 1}:{kind}";
                if (extra)
                    trek.Write($"TREK-LATE {label} age={ActiveStat("Age")} value={value} stock={stock} " +
                        $"other={ActiveStat("Other")} marker={mark} wax={ActiveStat("Recipient")}");
                bool challenge = trek.mode == "wirecheck" && !tested && extra &&
                    (kind is "Dock" or "Plant" or "Register" || kind == "Vane" && step == 2);
                // A client report is not a client command. Verify that even
                // the correct bytes cannot start or end a server-owned voyage.
                if (challenge)
                {
                    JipSend(0, (byte)GetPass("Report"), opening);
                    JipSend(0, (byte)GetPass("Report"), 255);
                    Check(current.SequenceEqual(World()), "authority ignores reports from a local player");
                }
                Receiver(current, () =>
                {
                    bool Matches() => JipWave(true).SequenceEqual(full) && Equals(cue, C("Sample"));
                    Report(delta);
                    Check(!(bool)GetPass("Running"), "delta cannot establish a session " + label);
                    Report(opening);
                    Report(delta);
                    Check(Matches(), "opening plus delta must reconstruct " + label);
                    Report(delta);
                    C("Advance");
                    Check(Matches(), "repeated delta and passive client " + label);
                    ClearReceiver();
                    JipRead(current, system.NetReceive, label);
                    Check(current.SequenceEqual(World()) && Matches(), "cold client world includes all wave fields " + label);
                    if (challenge)
                    {
                        RejectDamaged(current, full, delta);
                        tested = true;
                    }
                });
                joins++;
            }

            public void Confirm()
            {
                Check(visited.Count == stages && Enumerable.Range(0, stages).All(visited.Contains) && !(bool)GetPass("Running"),
                    "one or more actual receive checkpoints at every stage");
                string key = index switch { 0 => "Dock", 7 => "Plant", 9 => "Vane", 19 => "Register", _ => null };
                if (key != null)
                    Check(readings.Any(x => x.EndsWith(":" + key, StringComparison.Ordinal)), "live mid-action join: " + key);
                if (trek.mode == "wirecheck")
                    Check(tested && cases > 0, "damaged packet suite exercised");
                var closed = World();
                Receiver(closed, () =>
                {
                    Report(opening);
                    Check((bool)GetPass("Running"), "late receiver had an open display");
                    JipRead(closed, system.NetReceive, "closed");
                    Check(!(bool)GetPass("Running") && ActiveStat("Recipient") == -1 && closed.SequenceEqual(World()),
                        "completion clears temporary controls and retains only earned results");
                });
                trek.Write($"TREK-INGRESS #{index + 1:00} stages={visited.Count} samples={joins} " +
                    $"midAction={readings.Count} closed=1 rejected={rejected}/{cases} failures={trek.ContractFailures.Count}");
            }
        }
    }
}
