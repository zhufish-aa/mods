using System;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using T = Terraria.Main;

namespace SoundingLab;

public sealed partial class Probe
{
    sealed partial class Trek
    {
        // A dedicated server does not apply Player.Update's owner-only fall
        // damage. Before wings, use a stricter independent bound instead:
        // measure from the highest point (not just from release of Jump) to
        // every unprotected landing. Never write fallStart or player health.
        int? previousHigh;
        int longestDrop, landings;

        void MeasureFootfall(Vector2 before, float precedingGravity)
        {
            if (mid || nightfall || mode == "bookload")
                return;

            // A gravity flip restarts fallStart at the old top in Player.Update.
            // Document the unassisted geometry as well as both potion directions.
            if (mode is "coastroad" or "balcony" or "trestle" or "booksave" or "reefhike")
                Check(actor.gravDir == 1 && actor.wings == 0 && !actor.mount.Active, "ordinary upright traveller");
            int sign = actor.gravDir > 0 ? 1 : -1;
            int y = sign * (int)(actor.position.Y / 16);
            if (!previousHigh.HasValue || precedingGravity != actor.gravDir)
                previousHigh = sign * (int)((before.Y - actor.height / 2f) / 16);
            if (actor.pulley || actor.wet || actor.noFallDmg)
            {
                previousHigh = y;
                return;
            }

            previousHigh = Math.Min(previousHigh.Value, y);
            if (actor.velocity.Y != 0)
                return;
            int tiles = y - previousHigh.Value;
            previousHigh = y;
            if (tiles <= 0)
                return;
            longestDrop = Math.Max(longestDrop, tiles);
            landings++;
            if (tiles >= 20)
                Write($"TREK-DROP {tiles}/25 tiles at {actor.Center / 16} gravity={sign} t={tick}");
            Check(tiles <= 25, $"unprotected drop of {tiles} tiles at {actor.Center / 16}; route needs a belay");
        }

        void FootfallReport()
        {
            Check(landings > 0 && longestDrop <= 25, "measured unaided landings");
            Write($"TREK-FOOTFALL {mode} landings={landings} longestDryDrop={longestDrop}/25 tiles. Conservative geometry check, not a client damage simulation.");
        }

        // Terraria's own owner-side pickup includes reservation, delay, space,
        // CanPickup, OnPickup, real item movement and clearing the world slot.
        // The server's Player.Update alone cannot perform that last step.
        Action<Player, int> pickup;
        void EnsurePickup()
        {
            if (pickup == null)
            {
                var method = typeof(Player).GetMethod("GrabItems", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public,
                    null, new[] { typeof(int) }, null);
                Check(method != null && method.ReturnType == typeof(void), "engine pickup callback not found");
                pickup = method.CreateDelegate<Action<Player, int>>();
            }
        }

        void Haul()
        {
            EnsurePickup();
            int Ground(int id) => T.item.Where(d => d != null && d.active && d.type == id).Sum(d => d.stack);
            bool Near(Item d) => d != null && d.active && d.ModItem != null &&
                Vector2.DistanceSquared(d.Center, actor.Center) < 130 * 130;
            for (int j = 0; j < 210; j++)
            {
                var nearby = T.item.Where(Near).OrderBy(d => Vector2.DistanceSquared(d.Center, actor.Center)).ToArray();
                if (nearby.Length == 0)
                    break;
                var ledger = nearby.Select(d => d.type).Distinct()
                    .Select(id => (Id: id, Bag: Count(id), World: Ground(id))).ToArray();
                Pulse(Steer(nearby[0].Center.X, 7));
                foreach (var d in nearby)
                {
                    if (!d.active)
                        continue;
                    int slot = Array.IndexOf(T.item, d);
                    Check(slot >= 0 && slot < T.maxItems && d.stack > 0, "real item slot");
                    d.UpdateItem(slot);
                    if (d.active && d.playerIndexTheItemIsReservedFor == 255)
                        d.FindOwner(slot);
                }

                // Only request pickup on physical overlap. GrabItems performs
                // all inventory changes; the probe observes both ledgers.
                if (nearby.Any(d => d.active && d.noGrabDelay == 0 && d.Hitbox.Intersects(actor.Hitbox)))
                    Owner(() => pickup(actor, actor.whoAmI));
                foreach (var row in ledger)
                {
                    int gain = Count(row.Id) - row.Bag;
                    Check(gain >= 0 && gain == row.World - Ground(row.Id), "world and inventory transfer must balance");
                    if (gain > 0)
                        Write($"TREK-LOOT +{gain} {Lang.GetItemNameValue(row.Id)} -> {Count(row.Id)} in bag via GrabItems");
                }

                if (j == 209 && T.item.Any(Near))
                    throw new InvalidOperationException(
                        $"unclaimed drop at {actor.Center / 16}: " + string.Join(", ", T.item.Where(Near).Select(d =>
                        $"{d.type} x{d.stack} reserve={d.playerIndexTheItemIsReservedFor} wait={d.noGrabDelay} at {d.Center / 16}")));
            }

            Rest(12);
        }

        // Owner + FindRecipes are set at the bench (or by hand). Use the
        // actual crafting-button endpoint, including RecipeLoader.OnCraft,
        // and put the output on the cursor into the same actor's inventory.
        void CraftFromCursor(Recipe recipe)
        {
            Check(T.myPlayer == actor.whoAmI && T.availableRecipe.Take(T.numAvailableRecipes)
                .Contains(recipe.RecipeIndex), "available owner recipe " + recipe.createItem.Name);
            var mouse = T.mouseItem;
            Check(mouse == null || mouse.IsAir, "crafting needs an empty cursor");
            int id = recipe.createItem.type, before = Count(id), amount = recipe.createItem.stack;
            try
            {
                T.mouseItem = new Item();
                T.CraftItem(recipe);
                Check(T.mouseItem.type == id && T.mouseItem.stack == amount, "actual crafted item on cursor");
                T.mouseItem = actor.GetItem(actor.whoAmI, T.mouseItem, GetItemSettings.InventoryUIToInventorySettingsShowAsNew);
                Check(T.mouseItem.IsAir && Count(id) == before + amount, "crafted item entered inventory");
            }
            finally
            {
                T.mouseItem = mouse;
            }
        }
    }
}
