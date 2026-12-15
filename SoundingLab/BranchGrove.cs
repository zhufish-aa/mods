using System;
using Microsoft.Xna.Framework;
using Aftertides;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using T = Terraria.Main;

namespace SoundingLab;

public sealed partial class Probe
{
    sealed partial class Trek
    {
        // #08's two roots are physical world sides, not ordinal "first" and
        // "second" or the random direction of this crossing. Use five fixtures
        // so that every final fruit balance can be checked independently.
        sealed class GroveProof
        {
            readonly Trek trek;
            readonly string choices;
            readonly float centre;
            int valves, planted, warm, consecutive, previousValue, previousMarker;
            int gateTicks, switchPhase;
            readonly bool field, interrupt;
            readonly int previous;
            Vector2 target;
            float radius;

            public GroveProof(Trek trek, float centre)
            {
                this.trek = trek;
                this.centre = centre;
                field = (bool)GetPass("Offshore");
                previous = ActiveStat("Grove");
                interrupt = trek.mode == "rehearsal08" && field;
                choices = trek.mode switch
                {
                    "grovecool" or "orchard0" => "RRRR",
                    "grovewarm" or "orchard4" or "relief" => "LLLL",
                    "mangrove" or "orchard2" => "LRLR",
                    "port08" or "orchard3" => "RLLL",
                    "rehearsal08" => field ? "LRLR" : previous < 0 ? "LLLL" : "RRRR",
                    _ => "RRLR"
                };
                Check(ActiveStat("Stock") == 0 && ActiveStat("Other") == 0, "fresh beds");
                trek.Write($"TREK-BEDS world order={choices} L=warm R=cool; direction={ActiveStat("Direction")}");
            }

            public Vector2 Aim(object cue, int step, string kind, Vector2 spot, Vector2 guide, float range)
            {
                Check(step >= 0 && step < 8 && step == valves + planted, "one valve before each bed");
                radius = range;
                if (kind == "Seed")
                {
                    Check(valves == planted && step % 2 == 0, "valve first");
                    target = spot;
                }
                else
                {
                    Check(kind == "Plant" && valves == planted + 1 && step % 2 == 1, "bed after valve");
                    var left = spot.X < guide.X ? spot : guide;
                    var right = spot.X < guide.X ? guide : spot;
                    Check(left.X + radius < centre && right.X - radius > centre, "two distinct beds");
                    target = choices[planted] == 'L' ? left : right;
                    gateTicks = (int)ReadMark(cue, "Ticks");
                    previousValue = ActiveStat("Value");
                    previousMarker = ActiveStat("Marker");
                    if (interrupt && planted == 0)
                    {
                        // Approach the other root; move away after six good
                        // frames. The accepted hold must begin from zero again.
                        if (switchPhase == 0 && previousMarker == 1 && previousValue >= 6)
                            switchPhase = 1;
                        if (switchPhase == 0)
                            target = right;
                        if (switchPhase == 1 && previousMarker == -1 && previousValue == 0)
                        {
                            Check(ActiveStat("Stock") == 0 && ActiveStat("Other") == 0, "no premature fruit");
                            switchPhase = 2;
                            trek.Write("TREK-REPLANT uncommitted right root released; new left charge starts from zero.");
                        }
                    }
                }
                return target;
            }

            // Only observe the production counters AFTER choosing movement.
            // Receipt requires both a physical visit and server recognition.
            public void Observe(int step)
            {
                var player = trek.actor;
                int next = ActiveStat("Step");
                bool pod = (step & 1) == 0;
                bool near = Vector2.DistanceSquared(player.Center, target) <= radius * radius;
                bool plantedFeet = Math.Abs(player.velocity.Y) < .1f && Math.Abs(player.velocity.X) < .6f;
                if (!pod)
                {
                    consecutive = near && plantedFeet ? consecutive + 1 : 0;
                    if (next == step && !plantedFeet)
                        Check(ActiveStat("Value") == 0, "a moving visitor cannot plant the nearest bed");
                }
                if (step == next)
                    return;
                Check(next == step + 1 && near, $"advance within the chosen cue {step} at {player.Center / 16} expected {target / 16}");
                if ((step & 1) == 0)
                {
                    valves++;
                    Check(player.velocity.Y != 0, "reach elevated valve in the air");
                    trek.Write($"TREK-VALVE {valves} at={player.Center / 16} target={target / 16}");
                    return;
                }

                bool left = choices[planted] == 'L';
                Check(gateTicks == 24 && consecutive >= gateTicks && previousValue == gateTicks - 1 &&
                    previousMarker == (left ? 0 : 1), "finish a continuous 24 tick hold at the intended root");
                planted++;
                if (left)
                    warm++;
                int cool = planted - warm;
                trek.Write($"TREK-ROOT {planted} side={(left ? "warm" : "cool")} near={consecutive} " +
                    $"at={player.Center / 16} charges={ActiveStat("Stock")}/{ActiveStat("Other")}");
                Check(ActiveStat("Stock") == warm && ActiveStat("Other") == cool, "preserve chosen roots");
                consecutive = 0;
            }

            public void Confirm()
            {
                int result = Convert.ToInt32(GetPass("Grove"));
                Check(valves == 4 && planted == 4 && result == (field ? warm : previous) && (!interrupt || switchPhase == 2),
                    "physical planting updates the grove, practice does not");
                trek.Write($"TREK-GROVE {choices} valves={valves} warm={warm} cool={planted - warm} world={result} field={field}");
            }
        }
        // Same physical berth, same navigator. Only the chart's local/field
        // selector changes. The first and last rehearsals choose opposite roots.
        public void GardenRehearsal()
        {
            int me = T.myPlayer, net = T.netMode;
            try
            {
                PrepareField(7);
                Rest(50);
                Pin(7);
                Unbottle();
                FindPort(7);
                int glass = (int)Call(ProgramType("Soundings"), "Spool", 1);
                int seal = Heritage.Seal(7);
                Check(Count(glass) == 0 && Count(seal) == 0 && ActiveStat("Grove") == -1, "no grove or supplies");
                for (int visit = 1; visit <= 3; visit++)
                {
                    if (visit != 1)
                        Rest(110);
                    Passage(7);
                    int stamps = visit == 1 ? 0 : 1;
                    int result = visit == 1 ? -1 : 2;
                    var memory = new TagCompound();
                    ModContent.GetInstance<Crossing>().SaveWorldData(memory);
                    Check((int)C("Stars", 7) == 2 && (int)C("Total", 7) == visit && Crossing.Completed == 1 &&
                        Landfall.Stamps == stamps && Landfall.Has(7) == (stamps == 1) && Count(seal) == stamps &&
                        Count(glass) == 5 * visit && ActiveStat("Grove") == result &&
                        (stamps == 0 ? !memory.ContainsKey("orchard") : memory.GetInt("orchard") == result),
                        "only the real field result can set or replace an orchard");
                }
                Write($"TREK-REHEARSAL-PASS same pilot LLLL-local LRLR-field RRRR-local; " +
                    $"warm=2 trips=3 stamp=1 seal=1 glass=15 interrupted=1 ticks={tick}");
            }
            finally
            {
                T.myPlayer = me;
                T.netMode = net;
            }
        }
    }
}
