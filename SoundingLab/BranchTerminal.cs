using System;
using System.Linq;
using System.IO;
using Microsoft.Xna.Framework;
using Aftertides;

namespace SoundingLab;

public sealed partial class Probe
{
    sealed partial class Trek
    {
        // #10 and #20 are not skiff escorts. Observe each scene before player
        // input, then verify its result using the passage and NPC callbacks.
        sealed partial class TerminalProof
        {
            readonly Trek trek;
            readonly int number;
            readonly string[] sequence;
            int stage, limit, baselineSpawn, baselineKill, baselineHit, defended, snapshots;
            bool entered;
            Vector2 spot;
            float radius;

            public TerminalProof(Trek trek, int index)
            {
                this.trek = trek;
                number = index + 1;
                sequence = number == 10
                    ? new[] { "Vane", "Guard", "Vane", "Guard", "Vane", "Guard" }
                    : new[] { "Post", "Post", "Post", "Seal", "Shadow", "Shadow", "Guard", "Register", "Letter" };
                Check(trek.witness != null && sequence.Length == ActiveStat("Goal"), "terminal must include actual defenses");
                if (number == 20)
                    StartMail();
            }

            void Enter(object cue, string kind)
            {
                Check(stage < sequence.Length && sequence[stage] == kind, $"#{number} stage {stage + 1}: unexpected {kind}");
                var card = Call(typeof(TideHud), "ReadDeck", cue, trek.actor);
                var goal = (string)ReadMark(card, "Goal");
                var action = (string)ReadMark(card, "Action");
                string line = goal + " / " + action + " / " + (string)ReadMark(cue, "Cue");
                var obsolete = new[] { "护送小船", "靠近小船", "贴紧小船", "泊船", "stay beside the skiff",
                    "catch the skiff", "stay by the hull", "fill the sail" };
                Check(!string.IsNullOrWhiteSpace(goal) && !string.IsNullOrWhiteSpace(action) &&
                    !obsolete.Any(phrase => line.Contains(phrase, StringComparison.OrdinalIgnoreCase)),
                    $"#{number} obsolete or empty instructions: {line}");
                limit = (int)ReadMark(cue, "Ticks");
                if (kind == "Letter")
                {
                    string reply = (string)ReadMark(cue, "Cue");
                    Check(reply == (string)C("ReadLetter", wax) && reply != (string)C("ReadLetter", 1 - wax),
                        "the chosen letter changes the final words");
                }
                if (kind == "Guard")
                {
                    var live = trek.witness;
                    baselineSpawn = live.Spawned;
                    baselineHit = live.Hits;
                    baselineKill = live.Killed;
                    int normal = number == 10 ? 2 + stage / 2 : 6;
                    Check(limit == normal + ((bool)GetPass("Storm") ? 1 : 0), "advertised guard strength");
                }
                Snapshot();
                entered = true;
                trek.Write($"TREK-CUE #{number} {stage + 1} {kind} {line}");
            }

            // Inspect an outgoing join-in-progress snapshot, including the
            // provisional seal. Never feed it back to the running authority.
            void Snapshot()
            {
                using var bytes = new MemoryStream();
                using var writer = new BinaryWriter(bytes);
                C("WriteWave", writer, true);
                writer.Flush();
                bytes.Position = 0;
                using var reader = new BinaryReader(bytes);
                Check(reader.ReadSByte() == number - 1 && reader.ReadUInt16() == ActiveStat("Session") &&
                    reader.ReadByte() == trek.actor.whoAmI && reader.ReadBoolean() == (bool)GetPass("Storm") &&
                    reader.ReadByte() == (ActiveStat("Seed") | 128), "real route in full wave packet");
                Check(reader.ReadUInt16() == ActiveStat("Age") && reader.ReadByte() == ActiveStat("Step") &&
                    reader.ReadInt16() == ActiveStat("Elapsed") && reader.ReadUInt16() == ActiveStat("Errors") &&
                    reader.ReadInt16() == ActiveStat("Stock") && reader.ReadInt16() == ActiveStat("Value") &&
                    reader.ReadInt16() == ActiveStat("Other") && reader.ReadInt16() == ActiveStat("Marker") &&
                    reader.ReadByte() == ActiveStat("Carrier"), "live controls in outgoing wave");
                if (number == 20)
                    Check(reader.ReadSByte() == Recipient, "uncommitted wax choice on the wire");
                Check(reader.ReadBoolean(), "full wave includes the physical quays");
                foreach (var quay in (Vector2[])GetPass("Quays"))
                    Check(reader.ReadSingle() == quay.X && reader.ReadSingle() == quay.Y, "physical quay in snapshot");
                Check(bytes.Position == bytes.Length, "no displaced wave fields");
                snapshots++;
            }

            public Vector2 Aim(object cue, int step, string kind, Vector2 goal, Vector2 guide, float range)
            {
                Check(step == stage, "no skipped or repeated terminal stage");
                if (!entered)
                    Enter(cue, kind);
                spot = goal;
                radius = range;
                if (number == 20)
                    return MailGoal(kind, guide);
                return kind == "Vane" ? WheelGoal() : spot;
            }

            public void Observe(int step)
            {
                int next = ActiveStat("Step");
                bool done = next != step;
                Check(step == stage && (!done || next == step + 1), "one terminal action at a time");
                string kind = sequence[step];
                if (number == 20)
                    ObserveMail(kind, done);
                else if (kind == "Vane")
                    ObserveWheel(done);
                if (!done)
                    return;
                if (kind == "Guard")
                {
                    var live = trek.witness;
                    int spawned = live.Spawned - baselineSpawn, killed = live.Killed - baselineKill;
                    int hits = live.Hits - baselineHit;
                    Check(spawned == limit && killed == limit && hits >= limit, "actual shade wave, no bypass");
                    defended += killed;
                    trek.Write($"TREK-WAVE #{number} {stage + 1} spawned={spawned} kills={killed} hits={hits}");
                }
                else if (kind is "Post" or "Shadow" or "Letter")
                {
                    // Sample was read just before the tick, hence the one pixel
                    // allowance for a shadow finishing its motion on this frame.
                    Check(Vector2.Distance(trek.actor.Center, spot) <= radius + 1, "physical contact with " + kind);
                }
                stage++;
                entered = false;
            }

            public void Confirm()
            {
                Check(stage == sequence.Length && trek.witness.Killed == defended && Landfall.Has(number - 1),
                    "all scenes and enemies accounted for before stamping");
                if (number == 10)
                    ConfirmWheels();
                else
                    ConfirmMail();
                trek.Write($"TREK-TERMINAL #{number} phases={stage} guards={defended} snapshots={snapshots} mask=0x{Landfall.Passport:X5}");
            }
        }
    }
}
