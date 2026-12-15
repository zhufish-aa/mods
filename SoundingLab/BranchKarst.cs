using System;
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
        void Karst(bool onFoot = false)
        {
            var mouth = KarstWorld.Entrance;
            var pier = Site(0);
            Check(!KarstWorld.Buried && mouth == new Point(3912, 236), "DriftglassTrail rope coast");
            if (!onFoot)
            {
                // Stay above terrain, below the last floating house.
                Above((mouth.X - 160) * 16);
                Drift((mouth.X - 160) * 16, 120 * 16);
                Drift(mouth.X * 16 + 8, 120 * 16);
                Drift(mouth.X * 16 + 8, (mouth.Y - 10) * 16);
                Check(tick - drank < duration, "finite consumable expedition");
                if (actor.gravDir < 0)
                {
                    Rest(3);
                    Pulse(0, false, true);
                }

                Owner(() => actor.ClearBuff(BuffID.Gravitation));
                Rest(3);
            }

            Check(actor.gravDir == 1, "downward gravity before descent");
            // Fall through (not edit) the intermediate wood platforms. Traverse
            // the actual dog-leg on foot, not via the diagonal compass line.
            Land(new Vector2(mouth.X * 16 + 8, 325 * 16 - 21), 10, true);
            Pulse(1, true);
            Rest(1);
            Land(new Vector2(3931 * 16 + 8, 325 * 16 - 21));
            Land(new Vector2(3931 * 16 + 8, 355 * 16 - 21), 11, true);
            for (int k = 0; k < 120; k++)
            {
                Pulse(Steer(pier.X), k < 12);
                if (Math.Abs(actor.Center.X - pier.X) < 16)
                    break;
            }

            Land(pier);
            Check(KarstWorld.Inside(actor.Center), "entered the natural nursery");
        }

        void Fry()
        {
            int pearl = ModContent.ItemType<GillPearl>();
            var fish = actor.GetModPlayer<KarstDiver>();
            var first = KarstWorld.Pump(0);
            var second = KarstWorld.Pump(1);
            var third = KarstWorld.Pump(2);
            Vector2 Feet(int x, int y) => new(x * 16 + 8, y * 16 - 21);
            bool Tap(Point at) => KarstWorld.Visit(actor, at.X, at.Y - 2);
            Check(T.dayTime && !KarstWorld.Crossed(false) && Count(pearl) == 0, "new day route");
            Rest(110);
            Land(Feet(first.X, first.Y));
            Check(Tap(first) && fish.Stage == 1 && fish.Natural, "collect live fry");
            Rest(12);
            Check(!Landfall.CanFerry(actor, 2) && !Crossing.StartFrom(actor, 0, false, false), "cannot abandon passenger via ferry or local voyage");
            Write($"TREK-FRY creel={actor.Center / 16} next={KarstWorld.Next(actor)}");
            // The closest marked brine is below an unmodified platform.
            for (int k = 0; k < 680 && fish.Stage == 1; k++)
            {
                float target = (second.X + 1) * 16 + 8;
                Pulse(Steer(target), false, false, Math.Abs(actor.Center.X - target) < 55);
            }

            Write($"TREK-FRY in water at={actor.Center / 16} stage={fish.Stage} soak={fish.Soak} breath={actor.breath}");
            Check(fish.Stage == 2 && fish.Soak >= KarstWorld.Bath, "wet the gills, no dry shortcut");
            for (int k = 0; k < 220 && actor.Bottom.Y > (first.Y + 4) * 16 - 16; k++)
                Pulse(0, k % 24 < 16);
            Check(actor.Center.Y < (first.Y + 4) * 16, "swim above brine");
            // Follow the far rope down the east wall, exit at the second floor.
            int eastShaft = second.X + 66;
            Land(Feet(eastShaft - 4, first.Y + 5));
            for (int k = 0; k < 170 && actor.Bottom.Y < (second.Y - 8) * 16; k++)
                Pulse(Steer(eastShaft * 16 + 8), false, false, true);
            Pulse(-1, actor.pulley);
            Land(Feet(eastShaft - 9, second.Y - 2));
            Land(Feet(second.X, second.Y));
            Check(Tap(second) && fish.Stage == 3, "turn the real gillwheel");
            Write($"TREK-FRY wheel reached at={actor.Center / 16}, soaked={fish.Soak}");
            int down = second.X + 9;
            Land(Feet(down - 2, second.Y));
            for (int k = 0; k < 210 && actor.Bottom.Y < (third.Y - 8) * 16; k++)
                Pulse(Steer(down * 16 + 8), false, false, true);
            Pulse(-1, actor.pulley);
            Land(Feet(down - 5, third.Y));
            Land(Feet(third.X, third.Y));
            Check(Tap(third) && fish.Stage == 0 && KarstWorld.Crossed(false), "release");
            Haul();
            Check(Count(pearl) == 2, "two real pearls");
            Write($"TREK-FRY released at={actor.Center / 16} pearls={Count(pearl)} day={KarstWorld.Crossed(false)} night={KarstWorld.Crossed(true)}");
        }

        void Mangrove()
        {
            Check(!Voyage.Cleared(6) && Voyage.Cleared(7) && !(bool)Ask("Alternate", 8) && Why(8) != "", "no #07, no shortcut yet");
            Pin(5);
            Unbottle();
            Above(Site(5).X - 24 * 16);
            Restore(5);
            Passage(5);
            Check(!(bool)Ask("Alternate", 8) && Why(8) != "" && Count(ItemID.GravitationPotion) == 1, "#06 alone insufficient");
            Write($"TREK-ROOT first dose {tick - drank}/{duration}t, remaining={Count(ItemID.GravitationPotion)}");
            Pin(7);
            Owner(() => actor.ClearBuff(BuffID.Gravitation));
            Rest(8);
            Unbottle();
            Karst();
            Check(!Landfall.Has(0) && !Landfall.CanFerry(actor, 0), "the nursery is a path, not an automatic port");
            Land(Site(7));
            Passage(7);
            Check((int)C("Stars", 7) >= 2 && (bool)Ask("Alternate", 8) && Why(8) != "" && !NPC.downedPlantBoss, "mangrove silver cannot bypass Plantera");
            NPC.downedPlantBoss = true;
            Check(Why(8) == "" && Why(6) == "" && !Voyage.Cleared(6) && (int)Ask("Next") == 8, "skip #07 without erasing its fight");
            DockTransit(7, 5);
            Check(Landfall.Stamps == 2 && Landfall.Has(5) && Landfall.Has(7) && Crossing.Completed == 2 &&
                  !Landfall.Has(6) && !Landfall.Has(0) && Count(ItemID.GravitationPotion) == 0, "earned #06 and #08 only");
            Write($"TREK-PASS mangrove #06 and #08 open #09 after Plantera, #07 still available. t={tick} distance={distance / 16:F1} flips={lifts} lastFlip={lastGravity}/{duration}t. Two doses, one sprint.");
        }
    }
}
