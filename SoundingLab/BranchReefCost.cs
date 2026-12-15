using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Terraria;
using T = Terraria.Main;

namespace SoundingLab;

public sealed partial class Probe
{
    sealed partial class Trek
    {
        sealed partial class ReefScore
        {
            // Real server-side managed methods only. Measurement excludes our
            // oracle, reflection, distance scans, string formatting and I/O.
            // Keep eight initial observations separate, including first JIT.
            sealed class Cost
            {
                const int First = 8;
                readonly List<long> laps = new();
                int calls;
                long bytes, cold, coldBytes;
                public (long stamp, long memory) Start()
                {
                    long memory = GC.GetAllocatedBytesForCurrentThread();
                    return (Stopwatch.GetTimestamp(), memory);
                }
                public void Stop((long stamp, long memory) start)
                {
                    long delta = Stopwatch.GetTimestamp() - start.stamp;
                    long alloc = GC.GetAllocatedBytesForCurrentThread() - start.memory;
                    if (++calls <= First)
                    {
                        cold = Math.Max(cold, delta);
                        coldBytes += alloc;
                    }
                    else
                    {
                        laps.Add(delta);
                        bytes += alloc;
                    }
                }
                public void Finish(Trek run, string name, int total)
                {
                    Check(total == calls && laps.Count == calls - First && laps.Count > 0 &&
                        coldBytes >= 0 && bytes >= 0, "incomplete decision cost sample");
                    laps.Sort();
                    double Us(long delta) => delta * 1000000.0 / Stopwatch.Frequency;
                    double P(int percentile) => Us(laps[(laps.Count * percentile + 99) / 100 - 1]);
                    run.Write($"TREK-REEF-COST method={name} calls={calls} initial={First} " +
                        $"coldPeakUs={Us(cold):F3} coldBytes={coldBytes} samples={laps.Count} " +
                        $"p50Us={P(50):F3} p95Us={P(95):F3} p99Us={P(99):F3} peakUs={P(100):F3} " +
                        $"warmBytes={bytes} over500us={laps.FindAll(d => Us(d) > 500).Count} serverOnly=true");
                }
            }
            readonly Cost themeCost = new();
            readonly Cost lampCost = new();

            readonly bool workshop = MarkBeds;
            int priorTheme = -1, sideStart, sideWet, sideHead, sideNear;
            float distanceSq;
            Vector2 closest;
            int targetWater;
            void SideEntry(int band, int tick)
            {
                if (band != lastBand)
                {
                    FlushSide();
                    priorTheme = expected;
                    sideStart = tick;
                    sideWet = sideHead = sideNear = 0;
                    distanceSq = float.MaxValue;
                    closest = default;
                    targetWater = -1;
                }
                if (lamp == null || workshop || band < 0 || expected < 0 || expected == band) return;
                if (player.wet) sideWet++;
                if (Collision.DrownCollision(player.position, player.width, player.height, player.gravDir, false))
                    sideHead++;
                // Distance to a surviving, hands-on landmark in the brief
                // candidate layer, not to an arbitrary square of background.
                float current = float.MaxValue;
                foreach (Point feature in features[band])
                {
                    Vector2 mark = ReefPin(feature) - (band == 0 ? new Vector2(0, 66) : Vector2.Zero);
                    float sq = Vector2.DistanceSquared(player.Center, mark);
                    if (sq >= current || !(band == 0 ? pod(feature) : intact(feature, band))) continue;
                    current = sq;
                    if (sq >= distanceSq) continue;
                    distanceSq = sq;
                    closest = mark;
                    targetWater = T.tile[(int)mark.X/16,(int)mark.Y/16].LiquidAmount;
                }
                if (current <= 6 * 6 * 256) sideNear++;
            }
            void FlushSide()
            {
                if (lamp == null || workshop || lastBand < 0 || priorTheme < 0 ||
                    priorTheme == lastBand || expected != priorTheme) return;
                float nearest = closest == default ? -1 : MathF.Sqrt(distanceSq) / 16;
                run.Write($"TREK-REEF-SIDE start={sideStart} band={lastBand} kept={priorTheme} " +
                    $"samples={streak} nearestTiles={nearest:F2} feature={closest/16} " +
                    $"featureLiquid={targetWater} near6={sideNear} wet={sideWet} submerged={sideHead}");
            }
        }
    }
}
