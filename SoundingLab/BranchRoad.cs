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
        // Direct first-chapter route: no Eye flag, no upper branch, nothing
        // reducing fall damage. Cross the surface in short wood-and-rope
        // sections. Walk between them, even in the old night-watch court.
        void CoastRoad()
        {
            Vector2 Feet(int x, int y) => new(x * 16 + 8, y * 16 - 21);
            int oldX = Player.tileTargetX, oldY = Player.tileTargetY, oldMouseX = T.mouseX, oldMouseY = T.mouseY;
            const int wood = 400, supply = 520;
            int built = CraftDeck(wood);
            int slot = Array.FindIndex(actor.inventory, it => it.type == ItemID.WoodPlatform);
            int deck = 0, line = 0, stage = 0;
            void Foot(int x)
            {
                float tx = x * 16 + 8;
                int hold = 0, stuck = 0;
                for (int n = 0; n < 2300; n++)
                {
                    if (Math.Abs(tx - actor.Center.X) < 7 && actor.velocity.Y == 0 && Math.Abs(actor.velocity.X) < .25f)
                        break;
                    if (Math.Abs(actor.velocity.X) < .12f && actor.velocity.Y == 0 && Math.Abs(tx - actor.Center.X) > 12)
                        stuck++;
                    else
                        stuck = 0;
                    bool lip = actor.Center.X > 2308 * 16 && actor.Center.X < 2316 * 16;
                    if ((stuck >= 3 || lip) && actor.velocity.Y == 0 && actor.releaseJump)
                        hold = 15;
                    Pulse(Steer(tx), hold > 0);
                    if (hold > 0)
                        hold--;
                }

                Write($"TREK-WALK #{stage} land={x} actual={actor.Center / 16} hp={actor.statLife}");
                Check(actor.velocity.Y == 0 && Math.Abs(tx - actor.Center.X) < 9, "surface obstruction before " + x);
            }

            void Grip(int x, int head)
            {
                for (int k = 0; k < 90; k++)
                {
                    Pulse(actor.pulley ? 0 : Steer(x * 16 + 8, 2), false, true);
                    if (actor.pulley && actor.Center.Y <= head * 16 + 5)
                        break;
                }

                Check(actor.pulley && Math.Abs(actor.Center.X - (x * 16 + 8)) < 10 && actor.Center.Y <= head * 16 + 5,
                      "grip " + x + " target=" + head + " at=" + actor.Center / 16);
            }

            void Mast(int x, int baseY, int level)
            {
                for (int y = baseY - 1; y >= level - 4; y--)
                {
                    if (actor.Center.Y - y * 16 > 48)
                        Grip(x, y + 3);
                    ClickBlock(1, x, y);
                    line++;
                }

                Grip(x, level - 2);
            }

            void Path(int x, int level, int end)
            {
                for (int j = x + 1; j <= end; j++)
                {
                    ClickBlock(slot, j, level);
                    deck++;
                    if (j == x + 4)
                    {
                        Pulse(1, true);
                        Land(Feet(x + 2, level), quiet: true);
                    }
                    else if (j > x + 4 && j % 3 == 0)
                        Land(Feet(j - 1, level), quiet: true);
                }

                Land(Feet(end, level));
                actor.selectedItem = 0;
            }

            bool Across(int left, int right, int y)
            {
                for (int x = left; x <= right; x++)
                {
                    if (!Open(x, y, false))
                        return false;
                    for (int dy = 1; dy <= 4; dy++)
                        if (WorldGen.SolidTile(x, y - dy))
                            return false;
                }

                return true;
            }

            void Bridge(int lo, int hi, int end, int ceiling, int minY, int maxY)
            {
                int x = -1, floor = 0, row = 0;
                for (int pass = 0; pass < 2 && x < 0; pass++)
                    for (int m = hi; m >= lo && x < 0; m--)
                    {
                        int y = ceiling - 28;
                        while (y <= maxY && Open(m, y, pass == 1))
                            y++;
                        if (y < minY || y > maxY || !WorldGen.SolidTile(m, y) ||
                        WorldGen.SolidTile(m - 1, y - 1) || WorldGen.SolidTile(m + 1, y - 1))
                            continue;
                        for (int deckY = ceiling; deckY >= ceiling - 22; deckY--)
                        {
                            if (!Across(m + 1, end, deckY))
                                continue;
                            x = m;
                            floor = y;
                            row = deckY;
                            break;
                        }
                    }

                stage++;
                Write($"TREK-ROAD #{stage} x={x} foot={floor} bridge y={row} to x={end} built={deck}/{line}");
                Check(x >= lo && end > x + 6, "no open road #" + stage);
                Foot(x);
                Check(Math.Abs(actor.Bottom.Y - floor * 16) <= 12, "road foot " + actor.Center / 16 + " expected " + floor);
                Mast(x, floor, row);
                Path(x, row, end);
            }

            void Watch()
            {
                stage++;
                int k = 4;
                int marks() => (int)Call(typeof(Strand), "Marks", k);
                Check(Site(17) == Feet(3542, 238) && marks() == 0 && !Landfall.Has(17), "new lamp before #18");
                Land(Feet(3517, 223));
                Check(marks() == 1, "west nightwatch lookout");
                Land(Site(17));
                Land(Feet(3570, 239));
                Grip(3572, 233);
                for (int n = 0; n < 10; n++)
                    Pulse(-1, true);
                Land(Feet(3566, 233));
                Check(marks() == 3, "east nightwatch lookout");
                Land(Site(17));
                bool beacon = T.recipe.Take(Recipe.numRecipes).Single(r => r.createItem.type ==
                    ModContent.ItemType<NightwatchLantern>()).Conditions.All(c => c.IsMet());
                Check(Strand.Restored(17) && beacon && !Voyage.Cleared(17) && Why(17) != "" &&
                    !Landfall.Has(17) && !Crossing.StartFrom(actor, 17, false, true), "light, not voyage");
                Write("TREK-WATCH both ledges + centre restored a lantern recipe; visit does not unlock, mark or start #18.");
                Land(Feet(3570, 239));
                Grip(3572, 233);
                // An island sits directly over the dungeon: stay clear of the
                // gated rooms, climb over its roof, then belay down the far face.
                int level = 124;
                while (level >= 109 && !Across(3573, 3689, level))
                    level--;
                int landing = -1, ground = 0;
                for (int x = 3657; x < 3690 && landing < 0; x++)
                {
                    int y = level;
                    while (y <= 232 && Open(x, y, false))
                        y++;
                    if (y < 210 || y > 232 || !WorldGen.SolidTile(x, y) || T.tile[x, y - 1].LiquidAmount > 0)
                        continue;
                    bool safe = true;
                    for (int n = y - 1; n >= level; n--)
                        if (WorldGen.SolidTile(x + 1, n) || WorldGen.SolidTile(x - 1, n))
                        {
                            safe = false;
                            break;
                        }

                    if (safe)
                    {
                        landing = x;
                        ground = y;
                    }
                }

                Write($"TREK-OVERLOOK overhead y={level} down x={landing} -> {ground}");
                Check(level >= 109 && landing > 0, "clear belay pole");
                Mast(3572, 231, level);
                Path(3572, level, landing - 1);
                for (int y = level; y < ground - 3; y++)
                {
                    if (y > level + 2)
                    {
                        // A descending rope ending at deck height is below
                        // the player's hands. Add the handhold above it too.
                        if (y == level + 3)
                            for (int j = 1; j <= 4; j++)
                            {
                                ClickBlock(1, landing, level - j);
                                line++;
                            }

                        if (!actor.pulley)
                            Grip(landing, level + 5);
                        for (int n = 0; n < 40 && actor.Center.Y < y * 16 - 40; n++)
                            Pulse(0, false, false, true);
                        Check(actor.pulley && actor.Center.Y >= y * 16 - 50, "belay " + y + " at=" + actor.Center / 16);
                    }

                    ClickBlock(1, landing, y);
                    line++;
                }

                actor.selectedItem = 0;
                Land(Feet(landing, ground), 11, true);
                if (actor.pulley)
                {
                    Pulse(1, true);
                    Rest(3);
                }
            }

            try
            {
                Check(!NPC.downedBoss1 && Voyage.Completed == 1u && Why(1) != "" && Why(2) != "" &&
                    actor.statLife == 100 && !actor.noFallDmg, "before Eye or both sky branches");
                Bridge(2324, 2344, 2378, 203, 246, 255);
                Bridge(2480, 2514, 2553, 218, 226, 234);
                Bridge(2600, 2636, 2745, 168, 228, 248);
                // Sprinting off the broken slope measured a 27-tile fall
                // near x=2800. Brake on three natural ledges instead.
                Foot(2785);
                Foot(2789);
                Foot(2792);
                Check(actor.Bottom.Y >= 228 * 16 && actor.Bottom.Y <= 240 * 16,
                    "step down the cliff before leaving the shelf");
                Bridge(2890, 2930, 3055, 235, 251, 266);
                Bridge(3080, 3124, 3246, 216, 237, 247);
                Bridge(3273, 3305, 3349, 218, 220, 239);
                Bridge(3370, 3400, 3516, 214, 232, 247);
                Watch();
                // The last sandstone shelf is hollow: use the lower beach
                // floor just beyond its edge, not the roof above the walker.
                Bridge(3775, 3794, 3817, 206, 230, 236);
                Foot(3906);
                Check(Count(ItemID.Rope) == supply - line && built - deck == Count(ItemID.WoodPlatform) &&
                    Count(ItemID.Wood) == 0, "road ledger");
                Write($"TREK-COASTROAD platforms={deck} wood={wood} spare={built - deck} rope={line} hp={actor.statLife} t={tick}");
                var mouth = KarstWorld.Entrance;
                Check(mouth == new Point(3912, 236), "unburied well");
                for (int n = 0; n < 90; n++)
                {
                    Pulse(Steer(mouth.X * 16 + 8, 3), false, true);
                    if (actor.pulley && Math.Abs(actor.Center.X / 16 - mouth.X - .5f) < 1)
                        break;
                }

                Check(actor.pulley, "take hold of the original access rope");
                Karst(true);
                Passage(0);
                Check(Landfall.Stamps == 1 && Landfall.Has(0) && Voyage.Completed == 1u &&
                    (int)C("Stars", 0) == 2 && actor.wings == 0 && lifts == 0, "first natural silver independently");
                FootfallReport();
                Write($"TREK-PASS coastroad #01 no potion, wings, gear, fall buff or ferry. t={tick} tiles={distance / 16:F1} peak={peakStep:F1} health={actor.statLife}.");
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
