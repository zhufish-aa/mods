using System;
using Microsoft.Xna.Framework;
using Aftertides;

namespace SoundingLab;

public sealed partial class Probe
{
    sealed partial class Trek
    {
        void Passage(int i, bool gale = false)
        {
            Rest(12);
            approachSite = -1;
            host.CaptureField(i, tick, "arrival", actor);
            var ledger = new VoyageReceipt(this, i, gale);
            ledger.Launch();
            if (mode == "relief")
                previousSession = JipWave(false);
            int k = 0, hold = 0, prior = -1, jumps = 0;
            float poolX = actor.Center.X, centre = Site(i).X;
            int retry = -1, pan = 0;
            GroveProof grove = i == 7 ? new GroveProof(this, centre) : null;
            TerminalProof terminal = i is 9 or 19 ? new TerminalProof(this, i) : null;
            WireWatch wire = mode is "joins" or "joinall" or "wirecheck" ? new WireWatch(this, i) : null;
            while ((bool)GetPass("Running") && k++ < 8500)
            {
                object mark = C("Sample");
                string kind = ReadMark(mark, "Kind").ToString();
                var goal = (Vector2)ReadMark(mark, "Spot");
                var guide = (Vector2)ReadMark(mark, "Guide");
                float radius = (float)ReadMark(mark, "Radius");
                int step = ActiveStat("Step");
                float fraction = (float)ReadMark(mark, "Fraction");
                wire?.Observe(mark, step, kind);
                host.CaptureField(i, tick, "live", actor);
                if (grove != null)
                    goal = grove.Aim(mark, step, kind, goal, guide, radius);
                if (terminal != null)
                    goal = terminal.Aim(mark, step, kind, goal, guide, radius);
                if (step != prior)
                {
                    Write($"TREK-STEP #{i + 1:00} {step + 1} {kind} t={k} at={actor.Center / 16} target={goal / 16}");
                    prior = step;
                    pan = 0;
                    hold = 0;
                }

                // Approach the on-screen cue, not the answer/score variables.
                if (kind is "Crab" or "Dock")
                {
                    // Locate a shell once; stay over its mouth rather than
                    // following the moving foam or the crab in midair.
                    if (kind == "Crab")
                    {
                        poolX = goal.X;
                        hold = 0;
                    }

                    int dir = Steer(poolX, 6);
                    // Leave out the last jump once. Only the visible wave
                    // wrapping round unlocks the next input; counters are
                    // read solely to verify that earlier waves were retained.
                    if (mode == "surfretry" && step == 5 && jumps == 5 && retry < 2)
                    {
                        if (retry < 0 && fraction < .15f)
                            retry = 0;
                        if (retry == 0 && fraction >= .74f)
                            retry = 1;
                        if (retry == 1 && fraction < .15f)
                        {
                            retry = 2;
                            Check(ActiveStat("Errors") == 1 && ActiveStat("Stock") == 2, "one missed crest preserves two rescues");
                            Write("TREK-RETRY omitted final jump, two successful rescues retained; try the last wave again.");
                        }

                        if (retry == 1)
                        {
                            Pulse(dir);
                            continue;
                        }
                    }

                    if (kind == "Dock" && fraction >= (gale ? .69f : .74f) && Math.Abs(actor.Center.X - poolX) < 14 &&
                       actor.velocity.Y == 0 && Math.Abs(actor.velocity.X) < .50f && actor.releaseJump && hold <= 0)
                    {
                        hold = 15;
                        jumps++;
                        Write($"TREK-CREST pool={step / 2 + 1} jump={jumps} fraction={fraction:F2} foot={actor.Bottom / 16}");
                    }

                    Pulse(dir, hold > 0);
                    if (hold > 0)
                        hold--;
                    continue;
                }

                if (kind == "Guard")
                {
                    Check(witness != null, "a guarded route requires real combat");
                    goal.X = centre + 128 * MathF.Sin(k * .027f);
                }

                if (kind == "Bellows" && Math.Abs(actor.Center.X - guide.X) < 77)
                    goal.Y -= 98;
                if (kind == "Light" && fraction > .58f && fraction < .965f)
                    goal.X += goal.X > centre ? -113 : 113;
                if (kind == "Scale")
                {
                    // Use the two visible pans and fill gauges. Neither side
                    // can be completed by waiting at the high-water mark.
                    if (ActiveStat(pan == 0 ? "Value" : "Other") >= 144)
                        pan = 1 - pan;
                    if ((ActiveStat("Value") < ActiveStat("Other") ? 0 : 1) != pan)
                        goal = guide;
                }

                if (kind == "Step" && fraction < .57f)
                    goal.X += goal.X > guide.X ? 74 : -74;
                // Keep to the inner lip of each visible key on the beat.
                // No look-ahead or assumption about the next key's direction.
                if (kind == "Key")
                    goal.X -= Math.Clamp(goal.X - centre, -41, 41);
                if (kind == "Compass" && fraction > .60f && fraction < .97f)
                    goal.X += goal.X > centre ? -121 : 121;
                // Horizontal escape leaves the red seam empty through the
                // whole warning, rather than landing early on a long pulse.
                if (kind == "Seam" && fraction > .48f && fraction < .965f)
                    goal.X += goal.X > centre ? -83 : 83;
                int side = kind == "Lantern" && fraction > .47f ? 0 : Steer(goal.X, 10);
                float dy = actor.Center.Y - goal.Y;
                if (actor.velocity.Y == 0 && dy > Math.Max(30, radius * .75f) && hold <= 0 && actor.releaseJump)
                    hold = dy > 91 ? 17 : dy > 54 ? 10 : 4;
                bool jump = hold > 0 || mid && actor.velocity.Y > -.1f && dy > 13;
                if (mid && (actor.velocity.Y > 2 && dy < -36 || actor.velocity.Y == 0 && !actor.releaseJump))
                    jump = false;
                if (kind == "Guard")
                    jump = k % 82 < 17;
                if (kind == "Vane")
                    jump = terminal.JumpToWheel();
                if (kind == "Seal")
                    jump = terminal.ClearOtherSeal();
                if (kind is "Plant" or "Register")
                    jump = false;
                if ((kind is "Wick" or "Petals" or "Heart" or "Compass") && mid)
                    jump = dy > 9 - actor.velocity.Y * 1.7f && (actor.velocity.Y != 0 || actor.releaseJump);
                if (hold > 0)
                    hold--;
                Pulse(side, jump);
                grove?.Observe(step);
                terminal?.Observe(step);
            }

            Haul();
            grove?.Confirm();
            terminal?.Confirm();
            int star = ledger.Settle(k);
            wire?.Confirm();
            if (i == 0)
            {
                Check(jumps >= 6, "three pools, at least six self-propelled rescues");
                if (mode == "surfretry")
                    Check(retry == 2 && jumps == 6 && ActiveStat("Errors") == 1 && star == 2, "one miss, six jumps, still silver");
            }

            Land(Site(i));
            Check(!Landfall.CanFerry(actor, i), "cannot sail to current port");
            host.CaptureField(i, tick, "complete", actor);
        }
    }
}
