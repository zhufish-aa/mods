using System;
using Microsoft.Xna.Framework;

namespace SoundingLab;

public sealed partial class Probe
{
    sealed partial class Trek
    {
        sealed partial class TerminalProof
        {
            int wheels, raised, lit, wanted, selected = -1, hold, touches, maskDrops;
            int backspin, original, escape, previousLock, settling, jumpsAtWheel;
            Vector2 wheel;

            // Work only from the current illuminated lamps; no route seed,
            // future Sample or production switch-answer function is queried.
            // In round three each outside lamp is controlled only by its own
            // wheel. Set both first, then correct the shared middle if needed.
            static int ChooseWheel(int count, int dark)
            {
                if ((dark & 1) != 0)
                    return 0;
                if (count == 3 && (dark & 4) != 0)
                    return 2;
                Check((dark & 2) != 0, "there is still an unlit vane");
                return 1;
            }

            Vector2 WheelGoal()
            {
                wheels = stage / 2 + 1;
                lit = ActiveStat("Stock");
                previousLock = ActiveStat("Value");
                wanted = (1 << wheels) - 1;
                Check((lit & ~wanted) == 0, "no lit lamps outside the displayed row");
                // The previous wave's landing and each new board's animation
                // must finish before jumping under a fresh wheel.
                if (ActiveStat("Elapsed") < 0 || lit == wanted)
                    return trek.actor.Center;
                Check(ActiveStat("Other") == wanted, "all vanes on the displayed row must light");
                if (selected < 0)
                {
                    if (trek.mode == "backspin" && wheels == 2 && backspin < 2)
                    {
                        // Make a visible, reversible mistake. The first press
                        // must not solve this row; press it again to undo it.
                        if (backspin == 0)
                        {
                            original = lit;
                            escape = (lit ^ 1) == wanted ? 1 : 0;
                        }
                        selected = escape;
                    }
                    else
                        selected = ChooseWheel(wheels, wanted ^ lit);
                }
                wheel = (Vector2)C("VaneAt", selected);
                if (trek.mode != "backspin")
                    Check(Vector2.DistanceSquared(wheel, spot) < .01f, "the visible hint selects a useful vane");
                return wheel;
            }

            public bool JumpToWheel()
            {
                var p = trek.actor;
                if (selected < 0 || lit == wanted)
                    return false;
                if (hold == 0 && p.releaseJump && p.velocity.Y == 0 &&
                    Math.Abs(p.Center.X - wheel.X) < 10 && Math.Abs(p.velocity.X) < .5f)
                {
                    Check(++jumpsAtWheel <= 3,
                        $"repeated rising contacts ignored at wheel {selected}: marker={ActiveStat("Marker")} timer={previousLock}");
                    hold = 16;
                }
                if (hold == 0)
                    return false;
                hold--;
                return true;
            }

            void ObserveWheel(bool done)
            {
                if (done)
                {
                    Check(lit == wanted && settling == 17 && previousLock == 17 && selected < 0,
                        "fully lit row remains visible for eighteen frames");
                    raised++;
                    settling = 0;
                    return;
                }
                int now = ActiveStat("Stock"), timer = ActiveStat("Value");
                if (lit == wanted)
                {
                    settling++;
                    Check(now == lit && timer == settling && settling < 18, "lit row never flickers before rising");
                    return;
                }
                if (now == lit)
                {
                    if (previousLock > 0)
                        Check(timer == previousLock - 1, "vane contact lock drains one frame at a time");
                    return;
                }
                var p = trek.actor;
                Check(selected >= 0 && p.velocity.Y <= -.1f && p.Center.Y >= wheel.Y - 5 &&
                    Vector2.DistanceSquared(wheel, p.Center) <= radius * radius,
                    "toggled the selected vane from below on a real upward jump");
                int delta = 1 << selected;
                if (wheels == 3 && selected != 1)
                    delta |= 2;
                int expected = lit ^ delta;
                Check(now == expected && ActiveStat("Marker") == selected && previousLock == 0 &&
                    timer == (now == wanted ? 0 : 11), "only the wired vanes toggle, then latch");
                Snapshot();
                if (trek.mode == "backspin" && wheels == 2 && backspin < 2)
                {
                    backspin++;
                    Check(backspin == 1 ? now != original : now == original,
                        "the same wheel reverses its own action");
                    if (backspin == 2)
                        trek.Write($"TREK-UNDO #10 wheel={selected} restored={now}");
                }
                touches++;
                if (now < lit)
                    maskDrops++;
                trek.Write($"TREK-VANE row={wheels} wheel={selected} lit={lit}->{now}/{wanted} at={p.Center / 16} ySpeed={p.velocity.Y:F2}");
                hold = 0;
                jumpsAtWheel = 0;
                selected = -1;
            }

            void ConfirmWheels()
            {
                Check(raised == 3 && touches == (trek.mode == "backspin" ? 8 : 6) && (trek.mode != "backspin" || backspin == 2),
                    "one, two and three vane rounds all raised");
                trek.Write($"TREK-RISE #10 rows={raised} jumps={touches} reversals={backspin / 2} maskDrops={maskDrops}");
            }
        }
    }
}
