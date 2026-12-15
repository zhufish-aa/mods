using System;
using Aftertides;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using T = Terraria.Main;

namespace SoundingLab;

public sealed partial class Probe
{
    sealed partial class Trek
    {
        // BREEZE does not consume a gravity potion, pick a sky lane, teleport,
        // alter the terrain to remove hills, or assume abilities earned by a
        // different character. The same player keeps this pre-Hardmode kit
        // in the caves, too. Actual actor.Update controls every jump and boost.
        void SurfaceToMouth(DeepMap sea)
        {
            Check(sea.Cap.X == sea.Mouth.X && sea.Cap.Y < sea.Mouth.Y &&
                mode == "reefwalk" && !T.hardMode && tick == 0 && !actor.mount.Active,
                "a fresh traveller and an original surface well");
            actor.inventory[3] = new Item(ItemID.GoldPickaxe);
            actor.armor[3] = new Item(ItemID.HermesBoots);
            actor.armor[4] = new Item(ItemID.Flipper);
            actor.armor[5] = new Item(ItemID.LuckyHorseshoe);
            actor.armor[6] = new Item(ItemID.CloudinaBottle);
            actor.armor[7] = new Item(ItemID.RocketBoots);
            Write("TREK-REEF-FIXTURE surface alternative: explicit 100hp Atlas, Hermes, Flipper, Horseshoe, " +
                "Cloud in a Bottle, Rocket Boots, gold pick. No potion, wings, mount, enemy or loot simulation");
            Rest(18);
            Check(actor.statLife == 100 && actor.noFallDmg && actor.rocketBoots > 0 &&
                actor.rocketTimeMax > 0 && !actor.pulley && actor.velocity.Y == 0,
                "upright surface equipment active");
            int total = 0;
            for (int y = sea.Cap.Y + 1; y <= sea.Mouth.Y; y++)
                for (int x = sea.Cap.X - 1; x <= sea.Cap.X + 1; x++)
                {
                    Tile tile = T.tile[x, y];
                    Check(IsShaftRock(tile), $"unexpected block in well {x},{y}");
                    if (RockAt(tile)) total++;
                }
            Write($"TREK-REEF-ACCESS naturalCap={sea.Cap} blocks={total} goal={sea.Mouth} surface=true");
            CrossSurface(sea.Cap);
            Check(sea.Guide(actor, out var hint) && hint == ReefPin(sea.Mouth),
                "bearing from the actual surface points to the mouth");
            ReefFrame("crown");
            int slot = actor.selectedItem, x0 = T.mouseX, y0 = T.mouseY, tx = Player.tileTargetX, ty = Player.tileTargetY;
            try
            {
                ClearVertical(sea.Mouth, sea.Cap.Y + 1);
            }
            finally
            {
                actor.controlUseItem = false;
                actor.selectedItem = slot;
                T.mouseX = x0;
                T.mouseY = y0;
                Player.tileTargetX = tx;
                Player.tileTargetY = ty;
            }
            Check(dug == total && !LocalHands.Rig && !LocalHands.Sunk, "natural shaft cost");
        }

        static bool SurfaceStone(int x, int y)
        {
            Tile t = T.tile[x, y];
            return t.HasUnactuatedTile && T.tileSolid[t.TileType] && !T.tileSolidTop[t.TileType];
        }

        // Only inspect the next few visible tiles to time a takeoff. A drop
        // beyond that line is crossed under the normal collision and fall rules.
        bool JumpAhead(int side)
        {
            int front = (int)((actor.Center.X + side * 9) / 16);
            int foot = (int)((actor.Bottom.Y + .05f) / 16);
            int look = Math.Clamp(2 + (int)Math.Abs(actor.velocity.X * .7f), 2, 6);
            for (int d = 1; d <= look; d++)
            {
                int x = front + d * side;
                if (SurfaceStone(x, foot - 2) || SurfaceStone(x, foot - 3))
                    return true;
            }
            // Check for a chasm, not a one-tile step or an ordinary bench.
            if (actor.velocity.Y != 0) return false;
            int probe = front + side * Math.Min(look, 4);
            for (int y = foot - 1; y <= foot + 5; y++)
            {
                Tile t = T.tile[probe, y];
                if (RockAt(t) || t.LiquidAmount > 0) return false;
            }
            return true;
        }

        bool SurfaceFooting()
        {
            if (actor.pulley || actor.wet || Math.Abs(actor.velocity.Y) >= .04f) return false;
            if (Collision.TileCollision(actor.position, Vector2.UnitY, actor.width, actor.height).Y < .01f)
                return true;
            // A native slope can report +0.0101 px/frame while at rest. Only
            // treat that as standing with actual sloped rock under a foot.
            for (int x = (int)actor.position.X / 16; x <= (int)(actor.Right.X - 1) / 16; x++)
                for (int y = (int)(actor.Bottom.Y - 8) / 16; y <= (int)(actor.Bottom.Y + 8) / 16; y++)
                    if (SurfaceStone(x, y) && (T.tile[x, y].IsHalfBlock ||
                        T.tile[x, y].Slope != Terraria.ID.SlopeType.Solid))
                        return true;
            return false;
        }

        bool RaisedCeiling(int side, out Point edge)
        {
            edge = default;
            int foot = (int)((actor.Bottom.Y + .05f) / 16);
            int origin = (int)(actor.Center.X / 16);
            // A two-tile stair before an overhang mustn't hide its projecting
            // nose, especially when we have already jumped over that stair.
            // Trace an exposed lower corner with space for a player below it;
            // never classify a column inside an unbroken roof as a new lip.
            for (int d = 1; d <= 18; d++)
            {
                int x = origin + d * side;
                // A projecting ledge may have a second shelf directly above
                // it. Entering the slot between the two would trap our jump.
                // For one leading column prefer its highest visible nose.
                for (int y = foot - 19; y <= foot; y++)
                {
                    if (!SurfaceStone(x, y) || SurfaceStone(x - side, y) || SurfaceStone(x - side, y - 1) ||
                        SurfaceStone(x, y + 1) || SurfaceStone(x, y + 2) ||
                        SurfaceStone(x, y + 3) || SurfaceStone(x, y + 4)) continue;
                    // Clear the first three columns of the rise, not just the
                    // first tile touching the toes; a slope can rise behind it.
                    int top = y;
                    for (int i = 0; i <= 2; i++)
                        while (top > foot - 22 && SurfaceStone(x + i * side, top - 1)) top--;
                    edge = new Point(x, top);
                    return true;
                }
            }
            return false;
        }

        bool SurfaceRope()
        {
            int x = (int)(actor.Center.X / 16), y = (int)((actor.position.Y - 8) / 16);
            for (int i = 0; i <= 7; i++)
            {
                Tile tile = T.tile[x, y - i];
                if (!tile.HasUnactuatedTile || !T.tileRope[tile.TileType]) return false;
            }
            return true;
        }

        void CrossSurface(Point cap)
        {
            Vector2 end = DeepMap.Stand(cap), start = actor.Center;
            int direction = Math.Sign(end.X - start.X), began = tick;
            int limit = 1800 + (int)(Math.Abs(end.X - start.X) * .7f);
            float furthest = 0, travel = distance, high = start.Y, low = high;
            int step = tick, pulse = 0, coast = 0, leaps = 0, requests = 0;
            int touches = 0, grounded = 0, swimming = 0, onRope = 0, used = 0, charged = 0;
            int lastCord = -200, wall = 0, nextReport = 0, airborne = 0, longest = 0;
            bool onLand = true;
            Point ridge = default;
            int launch = -1;
            Check(direction != 0, "surface trial starts away from the cap");
            Write($"TREK-REEF-BREEZE start={start / 16} target={cap} maxCharge={actor.rocketTimeMax} potions=0");
            while (tick - began < limit && tick - step < 330)
            {
                float dx = end.X - actor.Center.X, dy = end.Y - actor.Center.Y;
                bool floor = SurfaceFooting();
                if (floor && Math.Abs(dx) < 4 && Math.Abs(dy) < 3 && Math.Abs(actor.velocity.X) < .25f)
                {
                    // A landing can finish the route before another input.
                    if (!onLand) touches++;
                    break;
                }
                int side = Math.Abs(dx) > 105 ? Math.Sign(dx) : Steer(end.X, 1.6f);
                int heading = Math.Sign(dx);
                bool drive = Math.Abs(dx) > 10 || dy < -8;
                bool ahead = drive && heading != 0 && JumpAhead(heading);
                if (ridge == default && heading == direction && Math.Abs(dx) > 17 * 16 &&
                    RaisedCeiling(direction, out var lip))
                {
                    ridge = lip;
                    launch = tick;
                    Write($"TREK-REEF-OVERHANG t={tick} at={actor.Bottom/16} lip={ridge} speed={actor.velocity.X:F2}");
                }
                if (ridge != default)
                {
                    float edge = ridge.X * 16 + 8;
                    if ((actor.Center.X - edge) * direction >= 20 || tick - launch >= 185)
                        ridge = default;
                    else if (actor.Bottom.Y > ridge.Y * 16 - 4)
                    {
                        ahead = true;
                        float stop = edge - direction * 31;
                        float gap = stop - actor.Center.X, speed = actor.velocity.X;
                        side = gap * speed > 0 && speed * speed * 3.5f >= Math.Abs(gap)
                            ? -Math.Sign(gap) : Steer(stop, 1.5f);
                    }
                }
                if (Math.Abs(actor.velocity.X) < .18f && drive) wall++;
                else wall = 0;
                if (floor || actor.wet || actor.pulley)
                {
                    if (!onLand) touches++;
                    coast = 0;
                    pulse = 0;
                    airborne = 0;
                }
                else longest = Math.Max(longest, ++airborne);
                onLand = floor || actor.wet || actor.pulley;
                if (floor) grounded++;
                if (actor.pulley) onRope++;
                if (actor.wet) swimming++;
                bool up = false, jump = false;
                if (actor.pulley)
                {
                    if (actor.velocity.Y != 0 || tick - lastCord <= 4)
                    {
                        side = 0;
                        up = true;
                    }
                    else
                    {
                        jump = true;
                        pulse = 12;
                    }
                }
                else if (drive && tick - lastCord > 100 && SurfaceRope())
                {
                    side = 0;
                    up = true;
                    lastCord = tick;
                }
                else if (actor.wet)
                    jump = drive && (tick - began) % 13 != 0;
                else if (pulse > 0)
                {
                    jump = true;
                    pulse--;
                }
                else if (actor.releaseJump && drive)
                {
                    if (floor && (ahead || wall >= 4))
                    {
                        jump = true;
                        pulse = 13;
                        leaps++;
                    }
                    else if (!floor && (ahead || wall >= 3) && actor.velocity.Y >= -1.7f &&
                        coast < 2)
                    {
                        jump = true;
                        pulse = coast++ == 0 ? 10 : 52;
                        requests++;
                    }
                }
                if (ridge != default && (tick - launch) % 24 == 0)
                    Write($"TREK-REEF-CRUISE t={tick} at={actor.Bottom/16} v={actor.velocity} roof={ridge} " +
                        $"rockets={actor.rocketTime} hold={pulse} coast={coast} release={actor.releaseJump} steer={side}");
                int charge = actor.rocketTime;
                Pulse(side, jump:jump, up:up);
                if (charge > actor.rocketTime) used += charge - actor.rocketTime;
                if (actor.rocketDelay > 0) charged++;
                Check(actor.gravDir == 1 && !actor.mount.Active && actor.wings == 0 &&
                    actor.noFallDmg && actor.rocketBoots > 0 && !actor.HasBuff(BuffID.Gravitation) &&
                    !actor.HasBuff(BuffID.Swiftness) && Count(ItemID.GravitationPotion) == 0 &&
                    actor.statLife == 100, "only the declared surface loadout");
                high = Math.Min(high, actor.Center.Y);
                low = Math.Max(low, actor.Center.Y);
                float along = direction * (actor.Center.X - start.X);
                if (along > furthest + 10)
                {
                    furthest = along;
                    step = tick;
                }
                if (tick - step > 80 && (tick - step) % 50 == 0)
                    Write($"TREK-REEF-SURFACE-STALL t={tick} stalled={tick-step} at={actor.Bottom/16} v={actor.velocity} " +
                        $"rockets={actor.rocketTime} hold={pulse} release={actor.releaseJump} roof={ridge} footing={floor}");
                if (along >= nextReport * 16 || tick - step == 165)
                {
                    Write($"TREK-REEF-HORIZON t={tick} progress={along / 16:F1} at={actor.Center / 16} " +
                        $"v={actor.velocity} floor={floor} wet={actor.wet} rope={actor.pulley} charge={actor.rocketTime} " +
                        $"wall={wall} coast={coast} stalled={tick - step}");
                    if (along >= nextReport * 16) nextReport += 240;
                }
            }
            Write($"TREK-REEF-LANDFALL t={tick} elapsed={tick - began} start={start/16} cap={cap} " +
                $"end={actor.Center / 16} path={(distance - travel)/16:F1} high={high/16:F2} low={low/16:F2} " +
                $"ground={grounded} wet={swimming} rope={onRope} contacts={touches} jumps={leaps} " +
                $"extraPresses={requests} rocketSpent={used} poweredTicks={charged} longestAir={longest} flips={lifts} " +
                $"hp={actor.statLife} dug={dug} drinks={drank}");
            Check(tick - began < limit && tick - step < 330 && !actor.pulley && !actor.wet && actor.velocity.Y == 0 &&
                Vector2.Distance(actor.Center, end) < 6 && lifts == 0 && dug == 0 && drank == 0 &&
                grounded > 0 && Voyage.Progress == 0 && Crossing.Completed == 0 && Landfall.Stamps == 0,
                $"surface route blocked at {actor.Center/16}, v={actor.velocity}, wet={actor.wet}, rope={actor.pulley}");
        }
    }
}
