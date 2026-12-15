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
        int approachSite = -1;
        Vector2 approachGoal;

        Vector2 Site(int i)
        {
            Check(Landfall.Site(i, out Vector2 dest) && Landfall.SafeLanding(actor, dest), "mapped port " + (i + 1));
            return dest;
        }

        int Count(int type) => actor.CountItem(type, 9999);
        // Dedicated QA simulates client ownership only for the same inventory
        // operations used by Quick Buff and native ground-loot collection.
        void Owner(Action act)
        {
            int old = T.myPlayer;
            try
            {
                T.myPlayer = actor.whoAmI;
                act();
            }
            finally
            {
                T.myPlayer = old;
            }
        }

        void Pulse(int side = 0, bool jump = false, bool up = false, bool down = false, Point? mine = null)
        {
            var previous = actor.Center;
            float grav = actor.gravDir;
            AdvanceClock(++tick);
            if (drank > 0 && tick - drank >= duration && actor.HasBuff(BuffID.Gravitation))
                Owner(() => actor.ClearBuff(BuffID.Gravitation));
            actor.controlLeft = side < 0;
            actor.controlRight = side > 0;
            actor.controlJump = jump;
            actor.controlUp = up;
            actor.controlDown = down;
            actor.controlUseItem = false;
            T.screenPosition = actor.Center - new Vector2(W / 2, H / 2);
            if (mine is Point target)
            {
                Check(LocalHands.Rig && actor.HeldItem.pick > 0 && PassageWitness.Live == null,
                    "exclusive manual pick input");
                T.mouseX = (int)(target.X * 16 + 8 - T.screenPosition.X);
                T.mouseY = (int)(target.Y * 16 + 8 - T.screenPosition.Y);
                Check(T.mouseX >= 0 && T.mouseX < W && T.mouseY >= 0 && T.mouseY < H, "visible ore");
                Player.tileTargetX = target.X;
                Player.tileTargetY = target.Y;
                actor.controlUseItem = true;
            }
            if (PassageWitness.Live != null)
                Aim();
            T.myPlayer = 255;
            actor.Update(0);
            score?.Hear(tick);
            MeasureFootfall(previous, grav);
            if (travellingReef != null)
                WatchReef(previous);
            if (PassageWitness.Live != null)
                UseCombatEngine();
            if (mode == "chorus")
                TickSingers();
            strand.PostUpdateWorld();
            route.PostUpdateEverything();
            float delta = Vector2.Distance(actor.Center, previous);
            if (grav != actor.gravDir)
            {
                changed = tick;
                lifts++;
                lastGravity = tick - drank;
            }

            peakStep = Math.Max(peakStep, delta);
            distance += delta;
            Check(actor.active && !actor.dead && actor.statLife > 0 && delta <= 33 && (mid || actor.wings == 0), "alive and no warp: " + actor.Center / 16 + " at " + tick + " d=" + delta);
            if (approachSite >= 0 && Vector2.DistanceSquared(actor.Center, approachGoal) <= 1600f * 1600f)
                host.CaptureField(approachSite, tick, "approach", actor);
            if (tick % 900 == 0)
                Write($"TREK-LOG t={tick} at={actor.Center / 16} v={actor.velocity} grav={actor.gravDir}, flips={lifts} buffs={actor.HasBuff(BuffID.Gravitation)}");
        }

        void Rest(int n)
        {
            for (int j = 0; j < n; j++)
                Pulse();
        }

        int Steer(float tx, float tolerance = 4f)
        {
            float dx = tx - actor.Center.X, v = actor.velocity.X;
            int sign = Math.Sign(dx);
            if (Math.Abs(dx) < tolerance)
                return 0;
            if (v * dx > 0 && v * v * 1.29f > Math.Abs(dx) + 4)
                sign = -sign;
            return sign;
        }

        void FloatTo(float tx, float ty)
        {
            Check(actor.HasBuff(BuffID.Gravitation) && tick - drank < duration, "out of gravity potion at " + actor.Center / 16);
            float gap = ty - actor.Center.Y, v = actor.velocity.Y;
            float brake = v * Math.Abs(v) / (2 * Math.Max(.035f, Math.Abs(actor.gravity)));
            float residual = gap - brake;
            bool up = actor.releaseUp && tick - changed >= 11 && actor.gravDir * residual < -9;
            Pulse(Steer(tx), false, up);
        }

        // Gravitation/Sprint potion explorer, a finite vanilla loadout before
        // Hardmode. Stop on our own stopwatch as well as the engine buff: server
        // ghost characters don't necessarily expire local status effects.
        void Drift(float tx, float ty, int timeout = 9300)
        {
            int limit = tick + timeout;
            while (tick < limit)
            {
                FloatTo(tx, ty);
                if (Math.Abs(actor.Center.X - tx) < 10 && Math.Abs(actor.Center.Y - ty) < 23 && Math.Abs(actor.velocity.Y) < 2.6f && Math.Abs(actor.velocity.X) < 1.1f)
                    break;
            }

            Write($"TREK-GLIDE t={tick} target={new Vector2(tx, ty) / 16} at={actor.Center / 16} v={actor.velocity} grav={actor.gravDir} flips={lifts}");
            Check(tick < limit, "blocked sky leg, up=" + actor.releaseUp + " gravity=" + actor.gravity + " pulley=" + actor.pulley);
        }

        void Above(float x)
        {
            Drift(actor.Center.X, 46 * 16);
            Drift(x, 46 * 16);
        }

        void Land(Vector2 q, int tolerance = 10, bool drop = false, bool quiet = false)
        {
            int n = 0;
            while (n++ < 560)
            {
                bool flip = actor.gravDir < 0 && actor.releaseUp;
                Pulse(Steer(q.X), actor.pulley && !drop, flip, drop);
                if (Math.Abs(actor.Center.X - q.X) < tolerance && Math.Abs(actor.Center.Y - q.Y) <= 4 &&
                    actor.gravDir == 1 && Math.Abs(actor.velocity.X) < .42f && actor.velocity.Y == 0)
                    break;
            }

            if (!quiet || n > 560)
                Write($"TREK-LAND t={tick} target={q / 16} at={actor.Center / 16} v={actor.velocity} pulley={actor.pulley}");
            Check(n <= 560, "missed landing at " + q / 16);
            Rest(7);
        }

        void Pin(int i)
        {
            Check(!Landfall.Has(i) && !Landfall.CanFerry(actor, i) && !Landfall.At(i, actor.Center), "uncertified route " + (i + 1));
            BranchPanel(i, false);
            approachSite = i;
            approachGoal = Site(i);
            Write($"TREK-PIN #{i + 1:00} origin={actor.Center / 16} target={Site(i) / 16} before travel");
        }

        void Unbottle()
        {
            int doses = Count(ItemID.GravitationPotion);
            Check(doses > 0, "carry next potion");
            Owner(() => actor.QuickBuff());
            Check(Count(ItemID.GravitationPotion) == doses - 1 && Count(ItemID.SwiftnessPotion) == 0 &&
                actor.HasBuff(BuffID.Gravitation) && actor.HasBuff(BuffID.Swiftness), "Quick Buff consumed the dose");
            drank = tick;
            Rest(8);
        }

        void Restore(int i)
        {
            Vector2 q = Site(i);
            int k = (int)Call(typeof(Strand), "Index", i);
            int mark() => (int)Call(typeof(Strand), "Marks", k);
            bool lamp() => T.recipe.Take(Recipe.numRecipes).Single(r => r.createItem.type ==
                (i == 3 ? ModContent.ItemType<KintsugiLantern>() : ModContent.ItemType<HartshoreLantern>())).Conditions.All(c => c.IsMet());
            Check(!lamp() && mark() == 0, "locked lighthouse");
            foreach (int side in new[] { 0, 1, 2 }

            )
            {
                var offset = (Point)Call(typeof(Strand), "Offset", k, side);
                Vector2 goal = q + offset.ToVector2() * 16;
                Drift(actor.Center.X, q.Y - 24 * 16);
                Drift(goal.X, q.Y - 24 * 16);
                Land(goal);
                Write($"TREK-GLASS #{i + 1:00} side={side} progress={mark()} lamp={lamp()}");
                Check(mark() == (1 << (side + 1)) - 1 && lamp() == (side == 2) && !Landfall.Has(i), "walk to light " + side);
            }
        }

        void Berth(int i)
        {
            Vector2 q = Site(i);
            Above(q.X);
            Drift(q.X, q.Y - 13 * 16);
            Land(q);
        }

        void SailTo(int dest)
        {
            var start = actor.Center;
            Check(Landfall.CanFerry(actor, dest) && !Landfall.At(dest, start), "departure");
            // No connected test client here: real single-player FERRY button,
            // without bypassing CanFerry, SafeLanding or the teleport itself.
            int old = T.netMode;
            try
            {
                T.netMode = NetmodeID.SinglePlayer;
                BranchPanel(dest, true);
            }
            finally
            {
                T.netMode = old;
            }

            previousHigh = null; // Arrival by a verified in-game ferry, not a fall.
            Write($"TREK-FERRY #{dest + 1:00} from={start / 16} to={actor.Center / 16} hp={actor.statLife}");
            Check(Vector2.Distance(actor.Center, Site(dest)) < 1 && !Landfall.CanFerry(actor, dest) && actor.velocity == Vector2.Zero, "actual ferry arrival");
            Rest(12);
            host.CaptureField(dest, tick, "revisit", actor);
        }

        void DockTransit(int i, int other)
        {
            Check(Landfall.At(i, actor.Center) && Landfall.Berth(actor) && Landfall.CanFerry(actor, other), "board from second stamped port");
            for (int n = 0; n < 2; n++)
            {
                int dest = n == 0 ? other : i;
                SailTo(dest);
                if (other == 1 && n == 0 && !mid)
                    Check(!(bool)Call(typeof(IsletPost), "MissingParcel", 2) && Count(ModContent.ItemType<LanternGlass>()) == 0, "glass not available on early return");
                if (other == 1 && n == 0 && mid)
                {
                    Check((bool)Call(typeof(IsletPost), "MissingParcel", 2), "deferred chapter two cargo");
                    Bell(1, true);
                    Check(Count(ModContent.ItemType<LanternGlass>()) >= 9 && !(bool)Call(typeof(IsletPost), "MissingParcel", 2), "cargo released after story");
                    Write("TREK-DEFERRED chapter two: actual #02 revisit after #06, glass earned once; no duplicate miniature.");
                }
            }
        }
    }
}
