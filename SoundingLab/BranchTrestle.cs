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
        bool Open(int x, int y, bool lawn) => !T.tile[x, y].HasTile || lawn && T.tileCut[T.tile[x, y].TileType];
        void ClickBlock(int slot, int x, int y)
        {
            Check(Open(x, y, true), $"occupied {x},{y} type={T.tile[x, y].TileType}");
            actor.selectedItem = slot;
            var item = actor.HeldItem;
            int expected = item.createTile, id = item.type, before = Count(id);
            Check(item.stack > 0 && expected >= 0, "materials not depleted");
            for (int k = 0; k < 20 && (actor.itemAnimation > 0 || actor.itemTime > 0 || !actor.releaseUseItem); k++)
                Pulse();
            // Owner click: target the centre of the visible tile. ItemCheck
            // performs actual range, adjacency, occupancy and stack handling.
            T.mouseX = (int)(x * 16 + 8 - T.screenPosition.X);
            T.mouseY = (int)(y * 16 + 8 - T.screenPosition.Y);
            Player.tileTargetX = x;
            Player.tileTargetY = y;
            actor.controlUseItem = true;
            Owner(() => actor.ItemCheck());
            actor.controlUseItem = false;
            int cost = before - Count(id);
            Check(T.tile[x, y].HasTile && T.tile[x, y].TileType == expected && cost == 1,
                $"native build {x},{y} tile={expected} actual={(T.tile[x, y].HasTile ? T.tile[x, y].TileType : -1)} cost={cost} at={actor.Center / 16} range={Player.tileRangeX}/{Player.tileRangeY} anim={actor.itemAnimation} cooldown={actor.itemTime} pulley={actor.pulley}");
            Pulse();
        }

        int CraftDeck(int planks)
        {
            int wood = Count(ItemID.Wood);
            Owner(() =>
            {
                actor.AdjTiles();
                Recipe.FindRecipes();
                var r = T.recipe.Take(Recipe.numRecipes).First(t => t.createItem.type == ItemID.WoodPlatform && t.createItem.stack == 2 &&
                    t.requiredItem.Count == 1 && t.requiredItem[0].type == ItemID.Wood && t.requiredTile.Count == 0);
                for (int m = 0; m < planks; m++)
                {
                    CraftFromCursor(r);
                }
            });
            int built = Count(ItemID.WoodPlatform);
            Check(wood - Count(ItemID.Wood) == planks && built == planks * 2, "wood conservation");
            Write($"TREK-CRAFT wood={planks} -> platforms={built}");
            return built;
        }

        // Early #02 without a potion, grappling hook, wings or mount.
        // Break the crossing at the Rose Terrace, use its actual ropes, and
        // never let an early visit auto-complete its much later voyage.
        void WestTrestle()
        {
            Vector2 Feet(int x, int y) => new(x * 16 + 8, y * 16 - 21);
            int marks() => (int)Call(typeof(Strand), "Marks", 3);
            bool lamp() => T.recipe.Take(Recipe.numRecipes).Single(r => r.createItem.type ==
                ModContent.ItemType<RosebalconyLantern>()).Conditions.All(c => c.IsMet());
            int pole = -1, ground = -1, span = -1;
            const int lip = 1826, turn = 1525, last = 1517;
            for (int pass = 0; pass < 2 && pole < 0; pass++)
                for (int x = 1895; x <= 1925; x++)
                {
                    int y = 196;
                    while (y < 255 && Open(x, y, pass == 1))
                        y++;
                    if (y < 245 || y >= 255 || !WorldGen.SolidTile(x, y) || WorldGen.SolidTile(x - 1, y - 1) || WorldGen.SolidTile(x + 1, y - 1))
                        continue;
                    pole = x;
                    ground = y;
                    break;
                }

            // Stay south of the large overhang and north of the tallest tree.
            for (int y = 174; y <= 183; y++)
            {
                bool ok = true;
                for (int x = turn; x < 1764 && ok; x++)
                {
                    ok = Open(x, y, false);
                    for (int dy = 1; dy <= 4 && ok; dy++)
                        ok = !WorldGen.SolidTile(x, y - dy);
                }

                if (ok)
                {
                    span = y;
                    break;
                }
            }

            // The existing Trail fixture already owns this decoration from
            // the older Walk / save run. Never clear the actual light state.
            int lights = marks();
            Write($"TREK-WEST hill={pole},{ground} span={span} priorRose={lights} recipe={lamp()}");
            Check(pole > 0 && span > 0 && lights is 0 or 7 && lamp() == (lights == 7) && Site(14) == Feet(1794, 211), "west fixtures");
            int need = pole - lip + 1764 - turn - 1 + turn - last;
            int wood = (need + 1) / 2;
            int got = CraftDeck(wood);
            int slot = Array.FindIndex(actor.inventory, it => it.type == ItemID.WoodPlatform);
            int ropes = 0, deck = 0;
            void Grip(int x, int y)
            {
                for (int n = 0; n < 85; n++)
                {
                    Pulse(actor.pulley ? 0 : Steer(x * 16 + 8, 2), false, true);
                    if (actor.pulley && actor.Center.Y <= y * 16 + 5)
                        break;
                }

                if (y % 10 == 0 || y == 202)
                    Write($"TREK-GRIP x={x} centre={y} at={actor.Center / 16} pulley={actor.pulley}");
                Check(actor.pulley && Math.Abs(actor.Center.X - (x * 16 + 8)) < 10 && actor.Center.Y <= y * 16 + 5, "grip " + x + " target=" + y + " at=" + actor.Center / 16);
            }

            void Tower(int x, int low, int top)
            {
                for (int y = low; y >= top - 4; y--)
                {
                    if (actor.Center.Y - y * 16 > 48)
                        Grip(x, y + 3);
                    ClickBlock(1, x, y);
                    ropes++;
                }

                Grip(x, top - 2);
            }

            void Span(int poleX, int row, int left)
            {
                Write($"TREK-BRIDGE {poleX} -> {left}, y={row} at={actor.Center / 16}");
                for (int x = poleX - 1; x >= left; x--)
                {
                    ClickBlock(slot, x, row);
                    deck++;
                    if (x == poleX - 4)
                    {
                        Pulse(-1, true);
                        Land(Feet(poleX - 2, row));
                    }
                    else if (x < poleX - 4 && x % 3 == 0)
                        Land(Feet(x + 1, row));
                }

                Land(Feet(left, row));
                actor.selectedItem = 0;
            }

            void Gallery()
            {
                Land(Feet(1819, 202));
                Check(marks() == (lights | 2) && lamp() == (lights == 7), "first vista by foot");
                Land(Site(14));
                Check(marks() == (lights | 2) && lamp() == (lights == 7) && !Crossing.StartFrom(actor, 14, false, true), "centre needs both overlooks; late passage still locked");
                Land(Feet(1766, 210));
                Grip(1764, 202);
                for (int k = 0; k < 10; k++)
                    Pulse(1, true);
                Land(Feet(1769, 202));
                Check(marks() == (lights | 3) && lamp() == (lights == 7), "both overlooks");
                Land(Site(14));
                Check(marks() == 7 && lamp() && !Landfall.Has(14) && !Voyage.Cleared(14) && Why(14) != "", "decor but not late-game progress");
                Write(lights == 0 ? "TREK-ROSE E 2 / centre 2 / W 3 / centre 7, decorative lamp recipe open; #15 voyage gated, no free stamp." :
                      "TREK-ROSE revisited both lookouts and centre of an already lit terrace, #15 voyage gated, no free stamp.");
                Land(Feet(1766, 210));
                Grip(1764, 202);
            }

            int oldX = Player.tileTargetX, oldY = Player.tileTargetY, oldMouseX = T.mouseX, oldMouseY = T.mouseY;
            try
            {
                float tx = pole * 16 + 8;
                int stuck = 0, hold = 0;
                for (int n = 0; n < 1800; n++)
                {
                    if (Math.Abs(tx - actor.Center.X) < 6 && actor.velocity.Y == 0 && Math.Abs(actor.velocity.X) < .20f)
                        break;
                    if (actor.velocity.X == 0 && actor.velocity.Y == 0 && Math.Abs(tx - actor.Center.X) > 16)
                        stuck++;
                    else
                        stuck = 0;
                    if (stuck >= 4 && actor.releaseJump)
                        hold = 15;
                    Pulse(Steer(tx), hold > 0);
                    if (hold > 0)
                        hold--;
                }

                Write($"TREK-FOOT west at={actor.Center / 16}");
                Check(actor.velocity.Y == 0 && Math.Abs(actor.Center.X - tx) < 8 && Math.Abs(actor.Bottom.Y - ground * 16) <= 12, "west foot " + actor.Center / 16);
                Tower(pole, ground - 1, 200);
                Span(pole, 200, lip);
                Gallery();
                Tower(1764, 199, span);
                Span(1764, span, turn + 1);
                Tower(turn, span, 152);
                Span(turn, 152, last);
                Land(Site(1));
                Check(Count(ItemID.Rope) == 120 - ropes && got - deck == Count(ItemID.WoodPlatform) &&
                    Count(ItemID.Wood) == 180 - wood && need == deck, "west ledger");
                Write($"TREK-WEST rose crossing, used rope={ropes} wood={wood} platforms={deck} spare={got - deck}.");
            }
            finally
            {
                T.mouseX = oldMouseX;
                T.mouseY = oldMouseY;
                Player.tileTargetX = oldX;
                Player.tileTargetY = oldY;
            }
        }

        void Trestle()
        {
            const int Deck = 144, Edge = 2417;
            int pole = -1, ground = -1;
            // Prefer empty space. Ordinary surface grass is allowed only when
            // the normal item use can cut it. No clearing or forced placement.
            for (int pass = 0; pass < 2 && pole < 0; pass++)
                for (int tx = 2344; tx >= 2318 && pole < 0; tx--)
                {
                    int y = Deck - 5;
                    while (y < 256 && Open(tx, y, pass == 1))
                        y++;
                    if (pass == 1)
                        Write($"TREK-GROUND x={tx} y={y} type={T.tile[tx, y].TileType} under={T.tile[tx, y - 1].TileType} slope={T.tile[tx, y].Slope} solid={WorldGen.SolidTile(tx, y)}");
                    if (y < 246 || y >= 255 || !WorldGen.SolidTile(tx, y))
                        continue;
                    if (WorldGen.SolidTile(tx - 1, y - 1) || WorldGen.SolidTile(tx + 1, y - 1))
                        continue;
                    pole = tx;
                    ground = y;
                }

            Check(pole >= 0, "no clear trestle anchor on fixture hill");
            Write($"TREK-BUILD target pole={pole},{ground} to y={Deck} lip={Edge}");
            int built = CraftDeck((Edge - pole) / 2);
            float txr = pole * 16 + 8;
            for (int k = 0; k < 1750 && Math.Abs(actor.Center.X - txr) > 10; k++)
            {
                bool jump = actor.Center.X > 2308 * 16 && actor.Center.X < 2316 * 16 && actor.velocity.Y == 0;
                Pulse(Steer(txr), jump || actor.jump > 0 && actor.Center.X < 2317 * 16);
                if (k % 350 == 349)
                    Write($"TREK-WALK t={k} at={actor.Center / 16}");
            }

            // A neighbouring half block may lift one foot by eight pixels.
            for (int n = 0; n < 110 && (Math.Abs(actor.velocity.X) > .1f || actor.velocity.Y != 0 || Math.Abs(actor.Center.X - txr) > 5); n++)
                Pulse(Steer(txr));
            Check(actor.velocity.Y == 0 && Math.Abs(actor.Center.X - txr) < 8 && Math.Abs(actor.Bottom.Y - ground * 16) <= 12, "hill foot " + actor.Center / 16);
            int oldX = Player.tileTargetX, oldY = Player.tileTargetY, oldMouseX = T.mouseX, oldMouseY = T.mouseY;
            try
            {
                for (int y = ground - 1; y >= Deck - 4; y--)
                {
                    if (actor.Center.Y - y * 16 > 48)
                    {
                        for (int k = 0; k < 30 && actor.Center.Y - y * 16 > 26; k++)
                            Pulse(0, false, true);
                        Check(actor.pulley, "grip rope " + actor.Center / 16);
                    }

                    ClickBlock(1, pole, y);
                    if (y % 20 == 0)
                        Write($"TREK-ROPE y={y} at={actor.Center / 16} left={Count(ItemID.Rope)}");
                }

                for (int k = 0; k < 60 && actor.Bottom.Y > Deck * 16 - 12; k++)
                    Pulse(0, false, true);
                Check(actor.pulley && Math.Abs(actor.Bottom.Y - Deck * 16) < 60, "perched " + actor.Center / 16);
                int slot = Array.FindIndex(actor.inventory, item => item.type == ItemID.WoodPlatform);
                for (int x = pole + 1; x < Edge; x++)
                {
                    ClickBlock(slot, x, Deck);
                    if (x == pole + 4)
                    {
                        Pulse(1, true);
                        Land(new Vector2((pole + 2) * 16 + 8, Deck * 16 - 21));
                    }
                    else if (x > pole + 4 && x % 3 == 0)
                        Land(new Vector2((x - 1) * 16 + 8, Deck * 16 - 21));
                }

                int placed = ground - (Deck - 4);
                Check(Count(ItemID.Rope) == 120 - placed && Count(ItemID.WoodPlatform) == built - (Edge - pole - 1), "finite material ledger");
                Write($"TREK-SCAFFOLD rope={placed} bridge={Edge - pole - 1} timings={tick} t");
                actor.selectedItem = 0;
                Land(Site(2));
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
