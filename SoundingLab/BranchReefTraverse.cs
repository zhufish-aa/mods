using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Aftertides;
using T = Terraria.Main;

namespace SoundingLab;

public sealed partial class Probe
{
    sealed partial class Trek
    {
        DeepMap travellingReef;
        readonly HashSet<string> seenReef = new();
        readonly int[] inReef = new int[3];
        ReefPath reefPath;
        int grips, ledges, waterTicks, submergedTicks, peakSubmerge, underRun, privateAir = 1200, leastAir = 1200;
        float upVine, downVine;
        bool enteredRoot;
        readonly bool motionRequested = Environment.GetEnvironmentVariable("AFTERTIDES_SURF") == "1" &&
            Environment.GetEnvironmentVariable("AFTERTIDES_FIELD") == "1";

        void ReefFrame(string moment)
        {
            if (!seenReef.Add(moment))
                return;
            var position = actor.position;
            var velocity = actor.velocity;
            int owner = T.myPlayer, role = T.netMode;
            score?.PointAt(moment);
            host.CaptureReef(tick, moment, actor);
            Check(actor.position == position && actor.velocity == velocity && T.myPlayer == owner && T.netMode == role,
                "field observer leaves the traveller untouched");
        }

        void WatchReef(Vector2 previous)
        {
            if (mode == "reefhike") HikeTick();
            if (actor.pulley)
            {
                float dy = actor.Center.Y - previous.Y;
                if (dy > 0) downVine += dy;
                if (dy < 0) upVine -= dy;
            }
            int zone = travellingReef.Zone(actor.Center);
            if ((uint)zone < 3)
                inReef[zone]++;
            if (!enteredRoot && Vector2.DistanceSquared(actor.Center, DeepMap.Stand(travellingReef.Cap)) < 600 * 600)
                ReefFrame("approach");
            if (enteredRoot && zone == 0 && actor.pulley && downVine > 75)
                ReefFrame("root");
            if (actor.wet) waterTicks++;
            // Player.Update on a remote server slot is not an owner-side
            // drowning simulation. Also charge a conservative independent
            // 6 ticks/bubble (vanilla starts at 7); never write Player.breath.
            if (Collision.DrownCollision(actor.position, actor.width, actor.height, actor.gravDir, false))
            {
                submergedTicks++;
                peakSubmerge = Math.Max(peakSubmerge, ++underRun);
                leastAir = Math.Min(leastAir, --privateAir);
            }
            else
            {
                underRun = 0;
                privateAir = Math.Min(1200, privateAir + 6);
            }
            Check(privateAir > 0 && !actor.lavaWet && !actor.shimmerWet && !LocalHands.Sunk &&
                actor.wings == 0 && !actor.mount.Active, "reef air or movement constraint " + actor.Center / 16);

            // After Player.Update, before any input for the next simulation
            // step. A renderer may sample this state; it must never advance it.
            if (motionRequested)
            {
                var position = actor.position;
                var velocity = actor.velocity;
                int owner = T.myPlayer;
                Check(T.dedServ && T.netMode == NetmodeID.Server && T.GameUpdateCount == (uint)tick,
                    "motion requires the actual isolated movement clock");
                host.CaptureReefMotion(tick, actor);
                Check(T.GameUpdateCount == (uint)tick && actor.position == position && actor.velocity == velocity &&
                    T.myPlayer == owner && T.netMode == NetmodeID.Server, "motion observer changed the traveller");
            }
        }

        public void ReefWalk()
        {
            var sea = new DeepMap();
            string fixtureIssue = ReefFixtureIssue();
            Check(fixtureIssue == null, "isolated reef journey: " + fixtureIssue);
            Check(sea.Present, "isolated reef journey: survey missing or rejected");
            Check(!T.hardMode, "isolated reef journey: hardmode already active");
            Check(!NPC.downedMoonlord, "isolated reef journey: Moon Lord flag");
            Check(!sea.Up && !sea.Song, "isolated reef journey: upwelling or song already active");
            Check(!LocalHands.Rig && !LocalHands.Sunk, "isolated reef journey: active fixture controls");
            Check(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("AFTERTIDES_POST")),
                "isolated reef journey: AFTERTIDES_POST must be unset");
            Check(sea.Guide(actor, out var guide) && guide == ReefPin(sea.Cap) && sea.Zone(actor.Center) == -1,
                "first chart bearing names the current entrance");
            Check(ReefExposure(sea, Write) == 0, "adjacent liquid would need a full liquid simulation after mining");
            var prior = JipBytes(sea.System.NetSend);
            if (mode == "reefrise")
                ReefRise(sea, prior);
            else
                WalkDownsea(sea, prior);
        }

        void WalkDownsea(DeepMap sea, byte[] prior)
        {
            bool gated = mode == "reefrise";
            var stations = Enumerable.Range(0, 20).Select(i => Landfall.Site(i, out var at) ? at : Vector2.Zero).ToArray();
            travellingReef = sea;
            BeginMarks(sea);
            string surface = Environment.GetEnvironmentVariable("AFTERTIDES_BREEZE");
            Check(string.IsNullOrEmpty(surface) || surface == "0" || (surface == "1" && mode == "reefwalk"),
                "BREEZE=1 is a dedicated reefwalk alternative, not a silent fallback");
            if (mode == "reefhike")
                HikeToMouth(sea);
            else if (surface == "1")
                SurfaceToMouth(sea);
            else
                FlyToMouth(sea, gated);
            enteredRoot = true;
            ReefStop("mouth", sea.Mouth, 0, sea.Middle);
            if (gated) Windseed(sea);
            FollowReef(sea.Mouth, sea.Middle, "mouth-mid");
            ReefStop("mid", sea.Middle, 1, sea.Heart);
            FollowReef(sea.Middle, sea.Spring, "mid-spring");
            ReefStop("spring", sea.Spring, 1, sea.Heart);
            SwimSpring(sea);
            if (gated) WakeSpring(sea, prior);
            FollowReef(sea.Spring, sea.Heart, "spring-heart");
            Check(sea.Rib(0) == sea.Heart, "first whale bone");
            ReefStop("heart", sea.Heart, 2, sea.Mouth);
            if (gated) HearHeart(sea);
            for (int j = 1; j < 3; j++)
            {
                FollowReef(sea.Rib(j - 1), sea.Rib(j), "rib-" + j);
                Check(sea.Trail(actor.Center, 2, out var rib) && rib == ReefPin(sea.Rib(j)),
                    "bone bearing " + j);
                score?.PointAt("rib-" + j);
                if (gated) AttendRib(sea, j);
            }
            if (gated) DisconnectedSail(sea, prior);
            FollowReef(sea.Rib(2), sea.Mouth, "return");
            ReefStop("back", sea.Mouth, 0, sea.Middle);
            if (gated)
                Check(freeRise > 0, "no uninterrupted 21-tile ascent demonstrated the earned current");
            CheckReefState(sea, prior, gated, gated);
            Check(Voyage.Progress == 0 && Landfall.Stamps == 0 && Crossing.Completed == 0,
                "ecology must not unlock the voyage story or ports");
            for (int i = 0; i < stations.Length; i++)
            {
                bool exists = Landfall.Site(i, out var at);
                Check(stations[i] == (exists ? at : Vector2.Zero), "station unchanged #" + (i + 1));
            }
            Check(inReef.All(n => n >= 30) && waterTicks > 0 && submergedTicks > 0 &&
                upVine > 16 * 8 && downVine > 16 * 8 && grips > 1 && actor.statLife > 0 && peakStep <= 33,
                "measured visits, immersion and both vine directions");
            Write($"TREK-REEF-WALK-PASS world={T.worldName} ticks={tick} path={distance / 16:F1} peak={peakStep:F1} hp={actor.statLife} " +
                $"mined={dug} zoneTicks={string.Join("/", inReef)} grips={grips} exits={ledges} " +
                $"climb={upVine/16:F1} descent={downVine/16:F1} immersed={submergedTicks} peakWet={peakSubmerge} " +
                $"minAirModelTicks={leastAir} activeDocks={stations.Count(a => a != Vector2.Zero)} return=mouth");
            if (mode == "reefhike")
            {
                ClimbHome(sea, prior);
                score?.PointAt("home");
            }
            score?.End(false);
        }

        void FlyToMouth(DeepMap sea, bool gated)
        {
            // Explicit surface-travel inventory, not claimed as newly earned.
            int doses = Math.Abs(sea.Mouth.X - T.spawnTileX) >= 1710 ? 2 : 1;
            actor.inventory[1] = new Item(ItemID.GravitationPotion, doses);
            actor.inventory[2] = new Item(ItemID.SwiftnessPotion);
            actor.inventory[3] = new Item(ItemID.GoldPickaxe);
            actor.armor[3] = new Item(ItemID.HermesBoots);
            actor.armor[4] = new Item(ItemID.Flipper);
            actor.armor[5] = new Item(ItemID.LuckyHorseshoe);
            duration = actor.inventory[1].buffTime;
            Write($"TREK-REEF-FIXTURE fresh 100hp, Atlas, Hermes, Flipper, Horseshoe, gold pick, {doses} Gravitation + 1 Swiftness; " +
                (gated ? "two explicit vanilla gate flags" : "no world progression") +
                ", no wing, no teleport, server physics, no enemy simulation");
            Rest(18);
            Check(actor.statLife == 100 && actor.noFallDmg && duration > 0, "pre-hardmode loadout");
            ReachMouth(sea);
        }

        partial void ObserveMend(string stop);

        void ReefStop(string label, Point at, int expected, Point next)
        {
            Rest(12);
            var sea = travellingReef;
            bool found = sea.Guide(actor, out var hint);
            int zone = sea.Zone(actor.Center);
            var diff = actor.Center - DeepMap.Stand(at);
            Write($"TREK-REEF-VISIT {label} t={tick} target={at} at={actor.Center / 16} zone={zone} " +
                $"active={sea.Biome.IsBiomeActive(actor)} guide={hint / 16} standing={actor.velocity.Y == 0 && !actor.pulley}");
            Check(Math.Abs(diff.X) <= 9 && Math.Abs(diff.Y) <= 3 && !actor.pulley && !actor.wet && actor.velocity.Y == 0 &&
                zone == expected && sea.Biome.IsBiomeActive(actor) && found && hint == ReefPin(next),
                "live navigation and biome " + label);
            ReefFrame(label);
            if (label is "mouth" or "spring" or "heart" &&
                Environment.GetEnvironmentVariable("AFTERTIDES_VEILS") == "2")
            {
                var oldPosition = actor.position;
                var oldVelocity = actor.velocity;
                var clock = T.GameUpdateCount;
                int life = actor.statLife, before = tick, owner = T.myPlayer;
                ObserveMend(label);
                Check(oldPosition == actor.position && oldVelocity == actor.velocity &&
                    actor.statLife == life && tick == before && clock == T.GameUpdateCount &&
                    T.netMode == NetmodeID.Server && T.myPlayer == owner &&
                    sea.Zone(actor.Center) == expected && sea.Biome.IsBiomeActive(actor) &&
                    sea.Guide(actor, out var restored) && restored == hint,
                    "wall observer restored traveller, habitat and clock: " + label);
            }
        }

        void FollowReef(Point from, Point to, string label)
        {
            reefPath ??= new ReefPath(travellingReef.Bounds, ReefGrid.Posture);
            var order = reefPath.Plan(from, to) ?? reefPath.Plan(from, to, true);
            Check(order != null, $"dry controls not planned on {label}: {from}>{to} nearest={reefPath.Closest}");
            Write($"TREK-REEF-MOVE {label} from={from} to={to} count={order.Count} " +
                $"hops={order.Count(step => step.Input == ReefPath.Action.Hop)} ropes={order.Count(step => step.Input == ReefPath.Action.Take)}");
            for (int i = 0; i < order.Count; i++)
            {
                var goal = order[i];
                var started = actor.Bottom;
                int start = tick;
                try
                {
                    switch (goal.Input)
                    {
                        case ReefPath.Action.Take: GrabVine(goal); break;
                        case ReefPath.Action.Climb:
                            if (mode == "reefrise" && label == "return") RideCurrent(goal);
                            RideVine(goal);
                            break;
                        case ReefPath.Action.Leave:
                            WalkShelf(goal, true, true, highBank: actor.Bottom.Y - goal.Bottom.Y > 40);
                            ledges++;
                            break;
                        case ReefPath.Action.Hop: WalkShelf(goal, true, false); break;
                        default:
                            bool runway = i + 1 < order.Count && order[i + 1].Input == ReefPath.Action.Hop &&
                                (order[i + 1].Bottom.X - goal.Bottom.X) * (goal.Bottom.X - started.X) > 0;
                            WalkShelf(goal, false, false, runway);
                            break;
                    }
                }
                catch
                {
                    Write($"TREK-REEF-BLOCKED {label} order={i + 1}/{order.Count} startFeet={started / 16} " +
                        $"goal={goal} actualFeet={actor.Bottom / 16} v={actor.velocity} pulley={actor.pulley} wet={actor.wet} " +
                        $"dt={tick - start} next={string.Join("/", order.Skip(i + 1).Take(3))}");
                    throw;
                }
                Write($"TREK-REEF-STEP {label} n={i + 1} goal={goal} feet={actor.Bottom / 16} dt={tick - start} rope={actor.pulley}");
            }
        }

        // A cut-off vine has no grip at head level until the body has
        // dropped into the shaft. Keep the centre inside one column while
        // falling, instead of running past it with the normal cruise input.
        // This is only an input policy; Player.Update decides attachment.
        int EaseToColumn(float x)
        {
            float dx = x - actor.Center.X, speed = actor.velocity.X;
            if (Math.Abs(dx) < 1)
                return 0;
            int side = Math.Sign(dx);
            if (dx * speed > 0 && speed * speed * 2.8f >= Math.Abs(dx))
                return -side;
            return speed * side > 1.2f ? 0 : side;
        }

        void GrabVine(ReefPath.Goal go)
        {
            float x = go.Bottom.X;
            bool across = Math.Abs(actor.Center.X - x) > 3.1f * 16;
            bool lowered = !across && actor.velocity.Y == 0 && go.Bottom.Y - actor.Bottom.Y > 24;
            int press = tick;
            var start = actor.Bottom;
            for (int k = 0; k < 95 && !actor.pulley; k++)
            {
                bool airborne = across && k < 14;
                Pulse(lowered ? EaseToColumn(x) : Steer(x, 2), jump: airborne, up: !airborne);
                if (actor.Bottom.Y - go.Bottom.Y > 80) break;
            }
            if (lowered)
                Write($"TREK-REEF-CATCH dt={tick - press} from={start / 16} goal={go} at={actor.Bottom / 16} " +
                    $"held={actor.pulley} v={actor.velocity}");
            Check(actor.pulley && Math.Abs(actor.Center.X - x) <= 12 &&
                Math.Abs(actor.Bottom.Y - go.Bottom.Y) <= 80, "failed to take the actual vine");
            grips++;
        }

        void RideVine(ReefPath.Goal go)
        {
            float y = go.Bottom.Y - 12;
            int limit = 95 + (int)(Math.Abs(actor.Bottom.Y - y) / 2f);
            for (int k = 0; k < limit; k++)
            {
                float dy = y - actor.Bottom.Y, v = actor.velocity.Y;
                if (Math.Abs(dy) <= 7 && Math.Abs(v) < 1.4f && actor.pulley)
                    return;
                if (!actor.pulley) break;
                float predicted = dy - v * 2.3f;
                Pulse(up: predicted < -3, down: predicted > 3);
            }
            Check(Math.Abs(actor.Bottom.Y - go.Bottom.Y) < 19 && actor.velocity.Y == 0,
                "vertical grip exhausted before a landing");
        }

        void WalkShelf(ReefPath.Goal go, bool jump, bool leave, bool runway = false, bool highBank = false)
        {
            Vector2 end = go.Bottom;
            // A marker over the edge of an old shelf can have just two
            // pixels of contact on one side. Aim slightly toward the rock;
            // the original marker and final distance checks are unchanged.
            int offset = 0;
            if (!jump && !runway && (go.U & 1) != 0 && !WorldGen.SolidTile(go.U / 2, go.Y + 1))
            {
                bool left = WorldGen.SolidTile(go.U / 2 - 1, go.Y + 1);
                bool right = WorldGen.SolidTile(go.U / 2 + 1, go.Y + 1);
                if (left != right)
                {
                    offset = left ? -4 : 4;
                    Write($"TREK-REEF-EDGE goal={go} steerPx={offset} tolerancePx=6");
                }
            }
            // Under a four-block ceiling the head hits rock almost
            // immediately. Lean around the vine before releasing it so the
            // leading foot can reach the lip even on that short arc.
            bool shortVine = leave && actor.Bottom.Y > end.Y + 4;
            if (leave && actor.pulley && Math.Abs(end.X - actor.Center.X) >= 15 &&
                (shortVine || (ReefGrid.Posture(go.U, go.Y - 2) & ReefPath.Pass) == 0))
            {
                int lean = Math.Sign(end.X - actor.Center.X);
                float before = actor.Center.X;
                for (int j = 0; j < 3 && actor.pulley && (actor.pulleyDir != 2 || actor.direction != lean); j++)
                {
                    Pulse();
                    Pulse(lean);
                }
                Write($"TREK-REEF-LEAN at={actor.Bottom / 16} shift={actor.Center.X - before:F1} dir={lean} held={actor.pulley}");
            }
            int targetTicks = 100 + (int)MathF.Abs(end.X - actor.Center.X);
            bool shortExit = leave && Math.Abs(end.X - actor.Center.X) < 3 * 16;
            int hold = jump ? (highBank ? 14 : shortVine ? 10 : shortExit ? 3 : 14) : 0, stuck = 0;
            for (int k = 0; k < targetTicks; k++)
            {
                float dx = end.X - actor.Center.X, dy = end.Y - actor.Bottom.Y;
                if (!actor.pulley && actor.velocity.Y == 0 && Math.Abs(dy) < 3 &&
                    Math.Abs(dx) < (runway ? 3 : 6) && (Math.Abs(actor.velocity.X) <= .35f ||
                        runway && Math.Abs(actor.velocity.X) <= 2.7f && actor.releaseJump))
                    return;
                if (Math.Abs(dy) > 110 && (leave || actor.velocity.Y > 0)) break;
                int side = offset != 0 ? EaseToColumn(end.X + offset) : Steer(end.X, 2.8f);
                // Long flat shelves let Hermes reach a running speed that
                // cannot stop on the last two tiles beside a shaft. Release
                // the run input periodically before the sprint starts.
                if (actor.velocity.Y == 0 && !actor.pulley && hold == 0 &&
                    side * actor.velocity.X > 2.45f)
                    side = 0;
                if (actor.velocity.Y == 0 && Math.Abs(dx) > 8 && Math.Abs(actor.velocity.X) < .05f)
                    stuck++;
                else
                    stuck = 0;
                if (stuck >= 6 && actor.releaseJump)
                {
                    hold = 9;
                    stuck = 0;
                }
                Pulse(side, hold > 0 || actor.pulley);
                if (hold > 0) hold--;
            }
            throw new InvalidOperationException("no stable footing after " + go.Input);
        }

        Vector2 ReturnToBank(DeepMap sea)
        {
            var landing = DeepMap.Stand(sea.Spring);
            for (int n = 0; n < 400; n++)
            {
                if (!actor.wet && actor.velocity.Y == 0 && !actor.pulley && actor.Center.X < landing.X + 23 &&
                    Math.Abs(actor.Center.Y - landing.Y) < 18)
                    break;
                if (n > 0 && n % 90 == 0)
                    Write($"TREK-REEF-SURFACE n={n} at={actor.Center / 16} v={actor.velocity} wet={actor.wet} pulley={actor.pulley}");
                Pulse(Steer(landing.X, 2), (actor.wet && n % 13 != 12) || actor.pulley);
            }
            Write($"TREK-REEF-BANK target={landing / 16} actual={actor.Center / 16} wet={actor.wet} v={actor.velocity}");
            Land(landing, 6);
            Check(!actor.wet && !actor.pulley && Vector2.Distance(actor.Center, landing) < 9,
                $"regained the bank: {actor.Center / 16} != {landing / 16} submerged={actor.wet}");
            return landing;
        }

        void SwimSpring(DeepMap sea)
        {
            Point vent = sea.Vent;
            float x = ReefPin(vent).X;
            int wetStart = submergedTicks, start = tick;
            bool deep = false;
            for (int n = 0; n < 380; n++)
            {
                Pulse(Steer(x, 4));
                if (Math.Abs(actor.Center.X - x) <= 16 && Math.Abs(actor.Center.Y - ReefPin(vent).Y) <= 24 &&
                    Collision.DrownCollision(actor.position, actor.width, actor.height, 1f, false))
                {
                    deep = true;
                    break;
                }
            }
            bool guided = sea.Trail(actor.Center, 1, out var pocket);
            Write($"TREK-REEF-DIVE target={vent} at={actor.Center / 16} found={deep} air={pocket / 16} wet={actor.wet}");
            Check(deep && guided && actor.wet && sea.Zone(actor.Center) == 1 && sea.Biome.IsBiomeActive(actor) &&
                Math.Abs(pocket.X - x) < 24 && Math.Abs(pocket.Y - ReefPin(sea.Spring).Y) < 24,
                "a usable air chamber directly above the swimmer");
            ReefFrame("swim");
            if (mode == "reefrise") ObserveDormantSpring(sea);
            for (int n = 0; n < 240 && underRun > 0; n++)
                Pulse(Steer(pocket.X), n % 13 != 12);
            Check(underRun == 0 && submergedTicks > wetStart && actor.Center.Y < pocket.Y + 24,
                "resurfaced through the measured vent");
            Vector2 landing = ReturnToBank(sea);
            score?.PointAt("air");
            Write($"TREK-REEF-AIR duration={tick - start} submerged={submergedTicks - wetStart} " +
                $"leastAirModelTicks={leastAir} serverBreath={actor.breath} landing={actor.Center/16}");
        }
    }
}
