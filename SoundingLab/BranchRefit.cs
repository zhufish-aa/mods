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
        // Test the cheap conversion separately from recipe-flag checks. The
        // first school received at #03 is ranged, this route chooses magic.
        // Neither the mineral nor the warrant is supplied by the fixture.
        void Refit03()
        {
            int ore = ModContent.ItemType<SaltAzurite>();
            int silk = ModContent.ItemType<SoundingSilk>();
            int seal = Heritage.Seal(2), art = ModContent.ItemType<StormVane>();
            Check(Voyage.Completed == 5u && !T.hardMode && !NPC.downedBoss2 &&
                !Voyage.Cleared(1) && Count(ore) + Count(silk) + Count(seal) + Count(art) == 0,
                "early branch with empty resources");

            Berth(2);
            Bell(2);
            Passage(2);
            int reward = Count(silk);
            Check(reward == 6 && Count(seal) == 1 && Count(ore) == 0, "one real warrant and the post's bonus");
            host.BranchPanel(2, false, reef: true);
            Point reef = (Point)Call(typeof(ReefWorld), "Nearest", actor.Center);
            bool InReef() => (bool)Call(typeof(ReefWorld), "InRange", actor.Center);
            Write($"TREK-REEF chart={reef} via #03 start={actor.Center / 16} inBiome={InReef()}");
            Check(!InReef() && reef == new Point(3032, 82), "compass for this isolated reef");

            // Flat basalt-blue shoulder west of the existing waylight. The
            // approach and the ore targets are offsets from the real bearing.
            int x = reef.X - 16, y = reef.Y;
            Vector2 landing = new(x * 16 + 8, y * 16 - 21);
            Above(landing.X);
            Drift(landing.X, landing.Y - 13 * 16);
            Land(landing);
            Check(InReef() && actor.HasBuff(BuffID.Gravitation) &&
                tick - drank < duration && Count(ItemID.GravitationPotion) == 0, "same dose to the reef");
            Owner(() => actor.ClearBuff(BuffID.Gravitation));
            Rest(12);

            var recipes = T.recipe.Take(Recipe.numRecipes).Where(r => r.createItem.type == art).ToArray();
            var pattern = recipes.Single(r => r.requiredItem.Any(it => it.type == seal));
            var ordinary = recipes.Single(r => r.requiredItem.Any(it => it.type == silk));
            Check(pattern.requiredItem.Count == 2 && pattern.requiredItem.Any(it => it.type == ore && it.stack == 2) &&
                pattern.requiredItem.Any(it => it.type == seal && it.stack == 1), "documented refit cost");
            void Recipes(bool atStation, bool ready)
            {
                Owner(() =>
                {
                    actor.AdjTiles();
                    Recipe.FindRecipes();
                    bool Available(Recipe candidate) => T.availableRecipe.Take(T.numAvailableRecipes)
                        .Contains(candidate.RecipeIndex);
                    Check(actor.adjTile[TileID.Anvils] == atStation && !Available(ordinary) &&
                        Available(pattern) == ready, "only the earned and affordable pattern at a real anvil");
                });
            }

            int tx = Player.tileTargetX, ty = Player.tileTargetY, mx = T.mouseX, my = T.mouseY;
            int oldSlot = actor.selectedItem;
            try
            {
                Recipes(false, false);
                TakeOre(new Point(x - 3, y), ore);
                TakeOre(new Point(x - 2, y), ore);
                Check(Count(ore) == 2 && Count(seal) == 1, "two ore picked up");
                Land(landing);
                Recipes(false, false);
                ClickBlock(4, x + 3, y - 1);
                actor.selectedItem = 0;
                Rest(40);
                Check(Count(ItemID.IronAnvil) == 0, "spent the carried anvil");
                Recipes(true, true);
                Owner(() => CraftFromCursor(pattern));
                Recipes(true, false);
                var product = actor.inventory.Single(it => it.type == art && !it.IsAir);
                Check(product.ModItem is WakeArt school && school.Slot == 10 &&
                    product.DamageType == DamageClass.Magic && product.mana > 0 &&
                    Count(art) == 1 && Count(ore) == 0 && Count(seal) == 0 && Count(silk) == reward,
                    "ranged branch to magic, exact bill of materials");
                Check(Landfall.Passport == 4u && Voyage.Completed == 5u &&
                    (int)C("Total", 2) == 1 && !Voyage.Cleared(1), "refit neither erases a stamp nor starts a new route");
                FootfallReport();
                Write($"TREK-PASS refit03 {product.ModItem.Name} mana={product.mana} at={actor.Center / 16} " +
                    $"seal=1->0 ore=2->0 silk={reward}->{Count(silk)} port=0x{Landfall.Passport:X5} " +
                    $"t={tick} distance={distance / 16:F1} flips={lifts} lastFlip={lastGravity}/{duration}t.");
            }
            finally
            {
                actor.selectedItem = oldSlot;
                Player.tileTargetX = tx;
                Player.tileTargetY = ty;
                T.mouseX = mx;
                T.mouseY = my;
            }
        }

        void TakeOre(Point target, int type)
        {
            Tile block = T.tile[target.X, target.Y];
            Check(block.HasUnactuatedTile && block.TileType == ModContent.TileType<SaltAzuriteVein>() &&
                !T.tile[target.X, target.Y - 1].HasTile, "exposed natural salt ore");
            Check(!LocalHands.Rig && !LocalHands.Sunk && PassageWitness.Live == null &&
                string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("AFTERTIDES_POST")),
                "exclusive pick controls");
            int owner = T.myPlayer, before = Count(type), start = tick;
            try
            {
                actor.selectedItem = 3;
                Check(actor.HeldItem.type == ItemID.CopperPickaxe, "starter pick only");
                LocalHands.Rig = true;
                // ItemCheck is invoked inside Player.Update once per tick.
                // Do not call PickTile, WorldGen.KillTile or spawn an item.
                while (block.HasTile && tick - start < 300)
                    Pulse(mine: target);
            }
            finally
            {
                actor.controlUseItem = false;
                LocalHands.Rig = false;
                T.myPlayer = owner;
            }
            Write($"TREK-DIG target={target} t={tick-start} active={block.HasTile} tool={actor.HeldItem.Name} " +
                $"at={actor.Center / 16} animation={actor.itemAnimation} cooldown={actor.itemTime}");
            Check(!block.HasTile && tick > start, "natural block removed by the pick");
            Haul();
            Check(Count(type) == before + 1, "one mined unit reached inventory");
        }
    }
}
