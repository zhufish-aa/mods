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
        void River()
        {
            // This trial descends onto the same actual mill where #07 runs.
            // Dismiss gravity there. After that, the four generated upflows
            // rather than a developer fly command connect the three decks.
            Check(Cloudbank.Natural == new Point(1537, 53) && !Cloudbank.Restored && !Cloudbank.Returned, "natural Driftglass river");
            var d = actor.GetModPlayer<RainJourney>();
            int rain = ModContent.ItemType<RainSpar>(), day = ModContent.ItemType<SunScale>(), night = ModContent.ItemType<MoonScale>();
            int liftsUsed = 0, markHits = 0, presses = 0;
            bool Visit(int k)
            {
                var q = Cloudbank.Berth(k);
                return Cloudbank.Visit(actor, q.X, q.Y - 2);
            }

            float X(int x) => x * 16 + 8;
            void Park(int x)
            {
                int n = 0;
                while (n++ < 430)
                {
                    Pulse(Steer(X(x)));
                    if (Math.Abs(actor.Center.X - X(x)) < 7 && Math.Abs(actor.velocity.X) < .4f && actor.velocity.Y == 0)
                        break;
                }

                Check(n <= 430, "reach lift at x=" + x + " actual=" + actor.Center / 16);
                Rest(5);
            }

            void Ride(int x, int y, bool climb)
            {
                Park(x);
                float sy = actor.Center.Y;
                int n = 0, water = 0;
                while (n++ < 310)
                {
                    var pt = (actor.Center / 16).ToPoint();
                    if (T.tile[pt.X, pt.Y].WallType == ModContent.WallType<UpflowWall>())
                        water++;
                    // Release Down between the last two platforms, not after landing.
                    Pulse(Steer(X(x)), false, climb, !climb && actor.Bottom.Y < (y - 7) * 16);
                    if (climb ? actor.Bottom.Y < y * 16 - 27 : actor.Bottom.Y >= y * 16 - 2)
                        break;
                }

                float travel = (sy - actor.Center.Y) / 16;
                Write($"TREK-RILL x={x} up={climb} to={y} ticks={n} inWall={water} travel={travel:F1} pos={actor.Center / 16}");
                Check(n <= 310 && water > 20 && Math.Abs(travel) > 18 && Math.Sign(travel) == (climb ? 1 : -1), "traverse intact upflow");
                if (climb)
                    liftsUsed++;
                Rest(6);
            }

            void Pedal(bool returning)
            {
                Check(d.Dock == 1 && d.Returning == returning, "mill order");
                var origin = Site(6);
                int old = -1;
                for (int k = 0; k < 1400 && d.Dock == 1; k++)
                {
                    int side = Math.Sign(d.Setpoint - d.Pressure);
                    // Stand just inside the pedal; the last ~9 points are
                    // gained during the walk back onto the central brake.
                    float tx = origin.X + (Math.Abs(d.Setpoint - d.Pressure) > 9 ? side * 64 : 0);
                    if (old != d.Part)
                    {
                        Write($"TREK-PRESS return={returning} part={d.Part} at={actor.Center / 16} initial={d.Pressure} target={d.Setpoint}");
                        old = d.Part;
                        presses++;
                    }

                    Pulse(Steer(tx));
                }

                Check(d.Dock == (returning ? 0 : 2), "pressure brake " + d.Pressure + "/" + d.Setpoint + " pos=" + actor.Center / 16);
            }

            void Follow(int k, bool home)
            {
                Check(d.Dock == k && d.Returning == home, "well/star order " + d.Dock);
                int last = -1;
                for (int n = 0; n < 1700 && d.Dock == k; n++)
                {
                    var q = Cloudbank.Mark(k, d.Part, home, d.Time);
                    if (last != d.Part)
                    {
                        Write($"TREK-TARGET dock={k} return={home} part={d.Part} actor={actor.Center / 16} target={q / 16}");
                        markHits++;
                        last = d.Part;
                    }

                    float gap = q.Y - actor.Center.Y;
                    bool jump = gap < -9 + actor.velocity.Y * 1.7f;
                    if (actor.velocity.Y == 0 && !actor.releaseJump)
                        jump = false;
                    Pulse(Steer(q.X, 7), jump);
                }

                Check(d.Dock == k + (home ? -1 : 1), "reached live markers " + k + " part=" + d.Part + " pos=" + actor.Center / 16);
            }

            Pin(6);
            Unbottle();
            Berth(6);
            Owner(() => actor.ClearBuff(BuffID.Gravitation));
            Rest(28);
            Check(actor.gravDir == 1 && !actor.HasBuff(BuffID.Gravitation), "gravity off");
            Passage(6);
            Rest(108);
            Land(Site(9));
            Check(Visit(0) && d.Dock == 1, "sign up at original quay");
            Ride(1605, 88, true);
            Land(Site(6));
            Check(!Crossing.StartFrom(actor, 6, false, true), "cannot leave river into another field trip");
            Pedal(false);
            Ride(1665, 141, false);
            Follow(2, false);
            Ride(1728, 83, true);
            Follow(3, false);
            Ride(1789, 115, false);
            Land(Site(18));
            Check(Visit(4) && d.Dock == -1 && Cloudbank.Restored && !Cloudbank.Returned, "east arrival");
            Haul();
            Check(Count(rain) == 8 && Count(day) == 1 && Count(night) == 0, "day cargo");
            Write($"TREK-OUTWARD rain={Count(rain)} sun={Count(day)} moon={Count(night)}");
            Check(Visit(4) && d.Dock == 3 && d.Returning, "take the reverse job");
            Ride(1789, 83, true);
            Follow(3, true);
            Ride(1728, 141, false);
            Follow(2, true);
            Ride(1665, 88, true);
            Land(Site(6));
            Pedal(true);
            Ride(1605, 115, false);
            Land(Site(9));
            Check(Visit(0) && d.Dock == -1 && Cloudbank.Returned, "return to start");
            Haul();
            Check(Count(rain) == 20 && Count(day) == 1 && Count(night) == 1 && liftsUsed == 4 && markHits == 14 && presses == 3, "two journeys, asymmetric trials");
            Write($"TREK-RETURNED rain={Count(rain)} sun={Count(day)} moon={Count(night)} lifts={liftsUsed} contacts={markHits} pressure={presses}");
            Check(Landfall.Stamps == 1 && Landfall.Has(6) && !Landfall.Has(9) && !Landfall.Has(10) && !Landfall.Has(16) && !Landfall.Has(18), "visits are not stamps");
            int oldX = Player.tileTargetX, oldY = Player.tileTargetY, oldMouseX = T.mouseX, oldMouseY = T.mouseY;
            try
            {
                Land(Site(9) + new Vector2(8 * 16, 0));
                ClickBlock(3, 1586, 114);
                actor.selectedItem = 0;
                Rest(50);
                int koi = ModContent.ItemType<ClimbingKoi>();
                Owner(() =>
                {
                    actor.AdjTiles();
                    Recipe.FindRecipes();
                    var r = T.recipe.Take(Recipe.numRecipes).Single(r => r.createItem.type == koi);
                    Check(actor.adjTile[TileID.Anvils] && T.availableRecipe.Take(T.numAvailableRecipes).Contains(r.RecipeIndex), "river hook at a real anvil");
                    CraftFromCursor(r);
                });
                Check(Count(koi) == 1 && Count(ItemID.Chain) == 0 && Count(rain) == 8 && Count(day) == 0 && Count(night) == 0, "hook cost and leftovers");
                Write($"TREK-PASS river #07 and two journeys: hook={Count(koi)}, 8 surplus spar. Used 1 fixture anvil & 8 ordinary chain. t={tick} travel={distance / 16:F1} peakNativeDelta={peakStep:F1}.");
            }
            finally
            {
                T.mouseX = oldMouseX;
                T.mouseY = oldMouseY;
                Player.tileTargetX = oldX;
                Player.tileTargetY = oldY;
            }
        }
    }
}
