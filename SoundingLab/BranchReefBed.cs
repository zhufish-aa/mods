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
        // Ordinary controlUseItem while looking at one tile. LocalHands only
        // scopes ownership to vanilla ItemCheck inside Player.Update. No calls
        // to WorldGen.KillTile, PickTile, or direct tile/stack edits.
        void ReefCut(Point target, int pickSlot)
        {
            var block = T.tile[target.X, target.Y];
            Check(block.HasTile && !LocalHands.Rig && !LocalHands.Sunk && PassageWitness.Live == null &&
                string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("AFTERTIDES_POST")), "exclusive reef mining");
            int previous = T.myPlayer, slot = actor.selectedItem, start = tick;
            int type = block.TileType;
            var above = T.tile[target.X, target.Y - 1];
            try
            {
                actor.selectedItem = pickSlot;
                Check(actor.HeldItem.pick > 0 && pickSlot < 10, "visible hotbar pick");
                LocalHands.Rig = true;
                while (block.HasTile && tick - start < 300)
                    Pulse(mine: target);
            }
            finally
            {
                actor.controlUseItem = false;
                LocalHands.Rig = false;
                T.myPlayer = previous;
                actor.selectedItem = slot;
            }
            Check(!block.HasTile && tick > start && !LocalHands.Sunk,
                $"pick could not remove {target} tile={type} above={(above.HasTile ? above.TileType : -1)} " +
                $"killable={WorldGen.CanKillTile(target.X, target.Y)} from {actor.Center / 16} life={actor.statLife}");
        }

        public void ReefBed()
        {
            var sea = new DeepMap();
            Check((BedIsRemote ? ReefFixtureReady() && sea.Present && !sea.Up && !sea.Song
                : !sea.Present && T.worldName == "DriftglassTrail") &&
                !T.hardMode && !NPC.downedMoonlord && BedGuide(sea) && !sea.Biome.IsBiomeActive(actor) &&
                !LocalHands.Rig && !LocalHands.Sunk &&
                string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("AFTERTIDES_POST")),
                "only the named unsaved workshop fixture");
            BeginMarks(sea);
            int mx = T.mouseX, my = T.mouseY, tx = Player.tileTargetX, ty = Player.tileTargetY;
            int selected = actor.selectedItem, owner = T.myPlayer;
            try
            {
                BuildBeds(sea);
                score?.End(true);
            }
            finally
            {
                actor.controlUseItem = false;
                actor.selectedItem = selected;
                T.mouseX = mx;
                T.mouseY = my;
                Player.tileTargetX = tx;
                Player.tileTargetY = ty;
                T.myPlayer = owner;
            }
        }

        bool BedIsRemote => mode == "reefmap" && MarkBeds && T.worldName == "Driftglass48";

        bool BedGuide(DeepMap sea)
        {
            bool remote = BedIsRemote;
            bool found = sea.Guide(actor, out var chart);
            return remote
                ? sea.Present && !sea.Bounds.Contains(actor.Center.ToTileCoordinates()) && found && chart == ReefPin(sea.Cap)
                : !sea.Present && !found && !sea.Trail(actor.Center, 0, out _);
        }

        void BedReading(DeepMap sea, int band, string stage)
        {
            if (score == null) return;
            // Deliberately wait with real empty inputs so even the longest
            // 30-tick departure threshold has elapsed on the same handmade bed.
            Rest(36);
            score.PointAt("bed-" + stage);
            Check(BedGuide(sea) && sea.Zone(actor.Center) == band &&
                sea.Biome.IsBiomeActive(actor) == (band >= 0) && score.Playing == band,
                "player-made habitat changes the theme, not navigation: " + stage);
        }

        partial void CraftVeils();

        void BuildBeds(DeepMap sea)
        {
            // Materials are an explicit inventory fixture. No bed, workbench,
            // platform, guide, advancement or station is supplied.
            actor.inventory[1] = new Item(ItemID.Rope, 64);
            actor.inventory[2] = new Item(ItemID.Wood, 64);
            actor.inventory[3] = new Item(ItemID.CopperPickaxe);
            actor.inventory[10] = new Item(ItemID.StoneBlock, 256);
            actor.inventory[11] = new Item(ItemID.Acorn, 4);
            actor.inventory[12] = new Item(ItemID.Coral, 2);
            actor.inventory[13] = new Item(ItemID.BottledWater, 3);
            actor.inventory[14] = new Item(ItemID.Bone, 8);
            actor.inventory[15] = new Item(ItemID.FallenStar);
            Rest(12);
            Write("TREK-REEF-LEGACY input=64 rope,64 wood,copper pick,256 stone,4 acorns,2 coral,3 waters,8 bones,1 star; no gear");
            int[] products = new[] { "RootReefBlock", "BreathstoneBlock", "WhaleBoneBlock" }
                .Select(name => ModContent.GetContent<ModItem>().Single(item => item.GetType() == ProgramType(name)).Type)
                .ToArray();
            Recipe[] patterns = products.Select(id => T.recipe.Take(Recipe.numRecipes).Single(r =>
                r.createItem.type == id && r.createItem.stack == 64 &&
                r.requiredTile.Contains(TileID.WorkBenches) && r.requiredItem.Any(it => it.type == ItemID.StoneBlock && it.stack == 64))).ToArray();
            int Slot(int id)
            {
                int found = Array.FindIndex(actor.inventory, it => it.type == id && it.stack > 0);
                Check(found >= 0 && found < 10, $"item {id} needs a hotbar slot, got {found}");
                return found;
            }
            void Craft(Recipe recipe) => Owner(() =>
            {
                actor.AdjTiles();
                Recipe.FindRecipes();
                CraftFromCursor(recipe);
            });
            bool Available(Recipe r) => T.availableRecipe.Take(T.numAvailableRecipes).Contains(r.RecipeIndex);
            Check(products.All(id => Count(id) == 0), "no prefab substrate");
            Check(CraftDeck(34) == 68, "deck budget");
            Craft(T.recipe.Take(Recipe.numRecipes).First(r => r.createItem.type == ItemID.WorkBench &&
                r.requiredItem.Any(it => it.type == ItemID.Wood && it.stack == 10) && r.requiredTile.Count == 0));
            Owner(() =>
            {
                actor.AdjTiles();
                Recipe.FindRecipes();
                Check(!actor.adjTile[TileID.WorkBenches] && !patterns.Any(Available), "no substrate before placing the bench");
            });

            // Choose only an empty strip above the actual spawn lawn. A
            // real rope raises the traveller to a deck built by hand.
            int mast = 0, level = 0;
            int floor = BedIsRemote ? T.spawnTileY : 254;
            int left = BedIsRemote ? T.spawnTileX + 5 : 2104;
            for (int y = floor - 14; y >= floor - 55 && mast == 0; y--)
                for (int x = left; x <= left + 9 && mast == 0; x++)
                {
                    if (!WorldGen.SolidTile(x, floor) || !Enumerable.Range(y - 4, floor - y + 4).All(v => Open(x, v, true)))
                        continue;
                    bool clear = true;
                    for (int dx = 1; dx <= 133 && clear; dx++)
                        for (int dy = -3; dy <= 3; dy++)
                            if (!Open(x + dx, y + dy, false) || T.tile[x + dx, y + dy].LiquidAmount != 0)
                                clear = false;
                    if (clear) { mast = x; level = y; }
                }
            Check(mast > 0, "no unoccupied strip above this laboratory spawn");
            Write($"TREK-REEF-DECK anchor={mast},{floor} level={level} end={mast + 133}");
            int placements = 0;
            void Place(int slot, int x, int y)
            {
                ClickBlock(slot, x, y);
                placements++;
            }
            Vector2 Stand(int x, int y) => new(x * 16 + 8, y * 16 - 21);
            void WalkTo(int x) => Land(Stand(x, level), 7, quiet: true);
            void Grip(int head)
            {
                for (int i = 0; i < 110; i++)
                {
                    Pulse(actor.pulley ? 0 : Steer(mast * 16 + 8, 2), false, true);
                    if (actor.pulley && actor.Center.Y <= head * 16 + 5)
                        break;
                }
                Check(actor.pulley && Math.Abs(actor.Center.X - (mast * 16 + 8)) < 10 && actor.Center.Y <= head * 16 + 5,
                    $"pulley at {actor.Center / 16}, target {mast},{head}");
            }
            Land(Stand(mast, floor));
            for (int y = floor - 1; y >= level - 4; y--)
            {
                if (actor.Center.Y - y * 16 > 48)
                    Grip(y + 3);
                Place(1, mast, y);
            }
            Grip(level - 2);
            int deck = Slot(ItemID.WoodPlatform), tip = mast;
            void Extend(int end)
            {
                while (tip < end)
                {
                    if (tip >= mast + 4 && tip + 1.5f - actor.Center.X / 16 > 3.6f)
                        WalkTo(tip - 1);
                    Place(deck, ++tip, level);
                    if (tip == mast + 4)
                    {
                        Pulse(1, true);
                        WalkTo(mast + 2);
                    }
                }
                WalkTo(end - 1);
            }
            Extend(mast + 13);
            WalkTo(mast + 8);
            Place(Slot(ItemID.WorkBench), mast + 10, level - 1);
            actor.selectedItem = 0;
            Rest(45);
            Owner(() =>
            {
                actor.AdjTiles();
                Recipe.FindRecipes();
                Check(actor.adjTile[TileID.WorkBenches] && patterns.All(Available), "all three recipes live at the placed bench");
            });
            foreach (Recipe r in patterns)
                Craft(r);
            bool Reserve() => products.All(id => Count(id) == 64) && Count(ItemID.WoodPlatform) == 55 &&
                Count(ItemID.StoneBlock) == 64 && Count(ItemID.Acorn) == 2 && Count(ItemID.Wood) == 10 &&
                new[] { ItemID.Coral, ItemID.BottledWater, ItemID.Bone, ItemID.FallenStar }.All(id => Count(id) == 0);
            Check(Reserve(), "the first three recipes left the exact fourth bed budget");
            Write($"TREK-REEF-WORKBENCH t={tick} available=0>3 output=64/64/64 platformBudget=68");
            CraftVeils();
            Check(Reserve(), "optional wall test preserved the bed budget");
            Craft(patterns[0]);
            Check(Count(products[0]) == 128 && Count(products[1]) == 64 && Count(products[2]) == 64 &&
                Count(ItemID.StoneBlock) == 0 && Count(ItemID.Acorn) == 0 && Count(ItemID.Wood) == 0,
                "the fourth bed was also made at the workbench");

            void Top(int x)
            {
                if (actor.Bottom.Y > (level - 1) * 16 + 4)
                    for (int n = 0; n < 7; n++)
                        Pulse(Steer(x * 16 + 8), true);
                Land(Stand(x, level - 1), 7, quiet: true);
            }
            void Confirm(int x, int zone, string stage, bool high = true)
            {
                if (high) Top(x);
                else WalkTo(x);
                int at = sea.Zone(actor.Center);
                bool active = sea.Biome.IsBiomeActive(actor);
                Check(at == zone && active == (zone >= 0) && sea.Tile((int)actor.Center.X / 16, (int)actor.Center.Y / 16) == at &&
                    BedGuide(sea),
                    $"local bed {stage} at {actor.Center / 16}: expected {zone}, got {at}, active={active}");
                BedReading(sea, zone, stage);
            }

            for (int kind = 0; kind < 3; kind++)
            {
                int first = mast + 14 + 38 * kind, id = products[kind];
                int Left() => Count(id) - (kind == 0 ? 64 : 0);
                Check(tip == first - 1 && Left() == 64, "initial edge and material count");
                // Crafting required standing by the bench; move past it
                // before trying to put a block off the far edge.
                WalkTo(tip);
                int slot = Slot(id), block = actor.inventory[slot].createTile;
                int Occupied()
                {
                    int count = 0;
                    for (int x = first; x < first + 16; x++)
                        for (int y = level - 1; y < level + 3; y++)
                        {
                            var t = T.tile[x, y];
                            if (t.HasUnactuatedTile && t.TileType == block)
                                count++;
                        }
                    return count;
                }
                for (int x = first; x < first + 16; x++)
                {
                    if (x > first && (x - first) % 3 == 0)
                        WalkTo(x - 1);
                    // Three rows can be reached below the feet. The fourth
                    // is an upper course, built while walking in front of it.
                    for (int y = 0; y < 3; y++)
                        Place(slot, x, level + y);
                }
                tip = first + 15;
                Check(Occupied() == 48 && Left() == 16, "three courses underfoot");
                Extend(kind == 2 ? mast + 112 : first + 37);
                for (int x = first; x < first + 15; x++)
                {
                    WalkTo(x + 2);
                    Place(slot, x, level - 1);
                }
                Check(Occupied() == 63 && Left() == 1, "one short");
                Confirm(first + 7, -1, "63");
                WalkTo(first + 18);
                Place(slot, first + 15, level - 1);
                Check(Occupied() == 64 && Left() == 0, "whole bed");
                Confirm(first + 7, kind, "64");
                Confirm(first + 19, -1, "outside", high: false);
                Confirm(first + 7, kind, "returned");
                Top(first + 12);
                Point last = new(first + 15, level - 1);
                Rest(24);
                ReefCut(last, 3);
                Check(Occupied() == 63, "one tile mined");
                Confirm(first + 7, -1, "mined");
                Top(first + 14);
                Haul();
                Check(Left() == 1, "exactly one recovered block");
                WalkTo(first + 18);
                Place(Slot(id), last.X, last.Y);
                Check(Occupied() == 64 && Left() == 0, "one recovered block reused");
                Confirm(first + 7, kind, "replanted");
                Write($"TREK-REEF-BED zone={kind} at={first},{level} count=63>64>63>64 outside=false pickup=1 t={tick}");
                WalkTo(tip - 1);
            }
            // The fourth bed is independent: only it lies inside this
            // 25 x 15 window. Leave the entire old 5 x 2 sample lattice
            // empty. A wooden platform under the player's centre is neutral.
            int mesh = tip + 1, focus = mesh + 8, root = products[0];
            int material = Slot(root), tile = actor.inventory[material].createTile;
            Check(Count(root) == 64 && Count(ItemID.WoodPlatform) == 4, "reserved mosaic materials");
            bool Hole(int x) => (x - focus) % 5 == 0;
            int meshPlaced = placements;
            WalkTo(tip);
            for (int x = mesh; x < mesh + 18; x++)
            {
                if (x > mesh && (x - mesh) % 3 == 0)
                    WalkTo(x - 1);
                Place(material, x, level);
                if (!Hole(x)) Place(material, x, level + 1);
                if (x > mesh && x < mesh + 17) Place(material, x, level + 2);
            }
            Check(Count(root) == 15, "49 blocks in the staggered lower courses");
            tip = mesh + 17;
            Extend(mesh + 20);
            for (int x = mesh; x < mesh + 17; x++)
            {
                if (Hole(x) && x != focus) continue;
                WalkTo(x + 2);
                Place(x == focus ? deck : material, x, level - 1);
            }

            void MeshCheck(int expected, string phase)
            {
                Top(focus);
                var p = actor.Center.ToTileCoordinates();
                Check(p.X == focus && p.Y == level - 3, "actual mosaic centre after travel");
                int actual = 0, samples = 0, foreign = 0;
                for (int i = -12; i <= 12; i++)
                    for (int j = -7; j <= 7; j++)
                    {
                        Tile t = T.tile[p.X + i, p.Y + j];
                        if (!t.HasUnactuatedTile) continue;
                        if (t.TileType != tile)
                        {
                            if (t.TileType == patterns[1].createItem.createTile ||
                                t.TileType == patterns[2].createItem.createTile)
                                foreign++;
                            continue;
                        }
                        actual++;
                        if (i % 5 == 0 && j % 2 == 0) samples++;
                    }
                int habitat = sea.Zone(actor.Center);
                bool active = sea.Biome.IsBiomeActive(actor);
                Write($"TREK-REEF-MOSAIC phase={phase} at={p} blocks={actual} samples={samples} foreign={foreign} " +
                    $"zone={habitat} active={active} loose={Count(root)} t={tick}");
                Check(actual == expected && samples == 0 && foreign == 0 && Count(root) + expected == 64 &&
                    habitat == (expected == 64 ? 0 : -1) && active == (expected == 64) &&
                    sea.Tile(p.X, p.Y) == habitat && BedGuide(sea),
                    "sparse 64 threshold without a lucky lattice hit: " + phase);
                BedReading(sea, habitat, "sparse-" + phase);
            }

            MeshCheck(63, "incomplete");
            Point corner = new(mesh + 17, level - 1);
            void FinishMosaic()
            {
                WalkTo(mesh + 19);
                Place(Slot(root), corner.X, corner.Y);
            }
            FinishMosaic();
            MeshCheck(64, "complete");
            Confirm(mesh + 19, -1, "mosaic-outside", false);
            MeshCheck(64, "return");
            Top(mesh + 14);
            Rest(24);
            ReefCut(corner, 3);
            Top(mesh + 16);
            Haul();
            MeshCheck(63, "removed");
            FinishMosaic();
            MeshCheck(64, "repaired");
            WalkTo(tip - 1);
            int rope = 64 - Count(ItemID.Rope);
            Check(Count(ItemID.WoodPlatform) == 0 && rope == floor - level + 4 &&
                products.All(id => Count(id) == 0) && placements - meshPlaced == 69 &&
                placements == rope + 68 + 1 + 4 * 65 && T.netMode == NetmodeID.Server &&
                !LocalHands.Rig && !LocalHands.Sunk && BedGuide(sea) &&
                Voyage.Progress == 0 && Landfall.Stamps == 0 && Crossing.Completed == 0,
                "only the four handmade beds and measured supplies");
            Write($"TREK-REEF-BED-PASS ticks={tick} distance={distance / 16:F1} tiles hp={actor.statLife} " +
                $"rope={rope} platform=68 beds=3 mosaic=1 nativePlacements={placements} worldSaved=false");
        }
    }
}
