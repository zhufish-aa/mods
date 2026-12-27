using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using static Terraria.ModLoader.ModContent;

namespace Aftertides;

// A cast belongs to the water under the float. The player's camera and SceneMetrics
// can be a whole biome away, especially around a narrow or artificial fishing pond.
internal enum Fishery : byte { None, Sky, Karst, Strand, Reef, Reflection, Reach }

internal static class Fisheries
{
    internal static bool Near(Point p, Point centre, int dx, int dy) =>
        centre != default && Math.Abs(p.X - centre.X) <= dx && Math.Abs(p.Y - centre.Y) <= dy;

    internal static bool Shore(Point p)
    {
        if (p.Y < Main.worldSurface * .55 || p.Y > Main.worldSurface + 60) return false;
        if (p.X < 382 || p.X >= Main.maxTilesX - 382 || Near(p, HarbourWorld.Wreck, 65, 42)) return true;
        for (int i = 0; i < 5; ++i) if (Near(p, Strand.Position(i), 56, 38)) return true;
        return false;
    }

    internal static bool Sky(Point p)
    {
        if (Near(p, HarbourWorld.Site(ChartPoint.Sky), 29, 18)) return true;
        foreach (var park in ReefWorld.Survey) if (Near(p, park, 59, 39)) return true;
        for (int i = 0; i < 4; i++) if (Near(p, IsletPost.Origin(i), 48, 32)) return true;
        return false;
    }

    internal static Fishery At(int x, int y)
    {
        if (!WorldGen.InWorld(x, y, 12)) return Fishery.None;
        if (Reflection.Here) return Fishery.Reflection;
        if (Othersea.Active) return y is >= 460 and <= 955 ? Fishery.Reach : Fishery.None;
        Point p = new(x, y);
        if (Near(p, HarbourWorld.SaltRoom, 43, 24) || KarstWorld.Inside(p.ToWorldCoordinates())) return Fishery.Karst;
        if (DeepReef.AtTile(x, y) >= 0) return Fishery.Reef;
        if (Sky(p)) return Fishery.Sky;
        if (Shore(p)) return Fishery.Strand;

        // Rebuilt karst and reef, including worlds created before their generators.
        int marl = TileType<MarlBed>(), salt = TileType<BreathingSeam>(), count = 0;
        bool seam = false;
        for (int i = x - 11; i <= x + 11; i++)
        for (int j = y - 8; j <= y + 10; j++) {
            var t = Main.tile[i,j];
            if (!t.HasUnactuatedTile) continue;
            if (t.TileType == marl) count++;
            if (t.TileType == salt) seam = true;
        }
        if (seam && count >= 24) return Fishery.Karst;
        return ReefWorld.InRange(p.ToWorldCoordinates()) ? Fishery.Sky : Fishery.None;
    }

    internal static int Volume => Voyage.Cleared(14) ? 3 : NPC.downedMoonlord || Othersea.Active ? 2 : Main.hardMode ? 1 : 0;
    internal static int Crate(int chapter) => chapter switch {
        0 => ItemType<InletCrate>(), 1 => ItemType<LockCrate>(), 2 => ItemType<MirrorCrate>(), _ => ItemType<NorthCrate>()
    };
    internal static int Fish(Fishery v) => v switch {
        Fishery.Sky => ItemType<CloudCarp>(), Fishery.Karst => ItemType<SaltBlindfish>(),
        Fishery.Strand => ItemType<TideCockle>(), Fishery.Reef => ItemType<GillEel>(),
        Fishery.Reflection => ItemType<MirrorKoi>(), Fishery.Reach => ItemType<StarTang>(), _ => 0
    };

    // Crates never mint a first warrant. A return to an earlier fishing ground
    // remains valuable even when the current volume has no cleared tides yet.
    internal static int Mark(int chapter, int except = -1)
    {
        int mask = 0, count = 0;
        for (int n = chapter * 5; n < chapter * 5 + 5; n++)
            if (n != except && Voyage.Cleared(n)) { mask |= 1 << n; ++count; }
        if (count == 0) return -1;
        int pick = Main.rand.Next(count);
        for (int n = chapter * 5; n < chapter * 5 + 5; n++)
            if ((mask & 1 << n) != 0 && pick-- == 0) return n;
        return -1;
    }

    internal static int Roll(Fishery site, bool crate, bool rare, bool kit, int chapter, bool plant)
    {
        if (site == Fishery.None) return 0;
        // Keep vanilla biome crates in the pool. Crate Potion still works by
        // increasing the number of crate rolls. Ship's tackle helps ordinary casts.
        if (crate && !Main.rand.NextBool(3) || !crate && !rare && Main.rand.NextBool(kit ? 16 : 26)) {
            if (site == Fishery.Reef && plant && (chapter == 1 || Main.rand.NextBool(2))) return Crate(1);
            if (chapter > 0 && site is Fishery.Karst or Fishery.Strand or Fishery.Sky && Main.rand.NextBool(4))
                return Crate(0);
            return Crate(chapter);
        }
        return !crate && !rare && Main.rand.NextBool(kit ? 3 : 4) ? Fish(site) : 0;
    }
}

public sealed partial class HarbourPlayer : ModPlayer
{
    public override void CatchFish(FishingAttempt attempt, ref int itemDrop, ref int npcSpawn,
        ref AdvancedPopupRequest sonar, ref Vector2 sonarPosition)
    {
        if (itemDrop <= ItemID.None || npcSpawn > 0 || attempt.inLava || attempt.inHoney ||
            itemDrop == attempt.questFish || ContentSamples.ItemsByType[itemDrop].questItem ||
            attempt.waterTilesCount < 75 || attempt.legendary) return;
        int chosen = Fisheries.Roll(Fisheries.At(attempt.X, attempt.Y), attempt.crate, attempt.rare || attempt.veryrare,
            Tackle, Fisheries.Volume, NPC.downedPlantBoss);
        if (chosen > 0) itemDrop = chosen;
    }

    public override void GetFishingLevel(Item rod, Item bait, ref float fishingLevel)
    {
        if (Tackle) fishingLevel += 10;
    }
}

public abstract class HarbourItem : ModItem
{
    public override string Texture => "Aftertides/Assets/Harbour/" + Name;

    protected void Stack(int rarity, int value)
    {
        Item.width = 28;
        Item.height = 24;
        Item.maxStack = Item.CommonMaxStack;
        Item.rare = rarity;
        Item.value = value;
    }

    protected void Gear(int rarity, int gold)
    {
        Item.width = Item.height = 30;
        Item.rare = rarity;
        Item.value = Item.sellPrice(gold: gold);
        Item.accessory = true;
    }
}

public abstract class InletMaterial : HarbourItem
{
    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 25;
    protected virtual int Rarity => ItemRarityID.Blue;
    public override void SetDefaults() => Stack(Rarity, Item.sellPrice(silver: Rarity + 1));
}

public sealed class BrineShell : InletMaterial { }
public sealed class CloudDown : InletMaterial { }
public sealed class HangingDew : InletMaterial { protected override int Rarity => ItemRarityID.Pink; }
public sealed class GhostTimber : InletMaterial { protected override int Rarity => ItemRarityID.Lime; }
public sealed class UpwellingCoral : InletMaterial { protected override int Rarity => ItemRarityID.Lime; }
public sealed class PearlBlank : InletMaterial { protected override int Rarity => ItemRarityID.LightPurple; }
public sealed class CloudCarp : InletMaterial { }
public sealed class SaltBlindfish : InletMaterial { }
public sealed class TideCockle : InletMaterial { }
public sealed class GillEel : InletMaterial { protected override int Rarity => ItemRarityID.Green; }
public sealed class MirrorKoi : InletMaterial { protected override int Rarity => ItemRarityID.Red; }
public sealed class StarTang : InletMaterial { protected override int Rarity => ItemRarityID.Red; }

public abstract class TideCrate : HarbourItem
{
    protected abstract int Volume { get; }
    public override void SetStaticDefaults()
    {
        ItemID.Sets.IsFishingCrate[Type] = true;
        if (Volume > 0) {
            ItemID.Sets.IsFishingCrateHardmode[Type] = true;
            ItemID.Sets.ShimmerTransformToItem[Type] = Fisheries.Crate(Volume-1);
        }
        Item.ResearchUnlockCount = 10;
    }
    public override void SetDefaults()
    {
        Stack(Volume switch { 0 => 2, 1 => 5, 2 => 10, _ => 11 }, Item.sellPrice(silver: 38 + 12 * Volume));
        Item.consumable = true;
    }
    public override bool CanRightClick() => true;
    public override void ModifyItemLoot(ItemLoot loot)
    {
        loot.Add(ItemDropRule.Common(Atlas.Material(Volume), 1, 5, 10));
        loot.Add(ItemDropRule.Common(Soundings.Spool(Volume), 1, 1, 2));
        loot.Add(ItemDropRule.Common(ItemID.GoldCoin, 3, 1, Volume + 1));
        loot.Add(ItemDropRule.Common(ItemType<BrineShell>(), 1, 2, 5));
        loot.Add(ItemDropRule.Common(ItemType<CloudDown>(), 2, 2, 4));
        if (Volume >= 1) loot.Add(ItemDropRule.Common(ItemType<HangingDew>(), 1, 2, 4));
        if (Volume >= 2) loot.Add(ItemDropRule.Common(ItemType<WindowGlass>(), 1, 3, 6));
        loot.Add(ItemDropRule.Common(Volume switch {
            0 => ItemType<TideFloat>(), 1 => ItemType<QuietMask>(), 2 => ItemType<GlassSextant>(), _ => ItemType<WindPennon>()
        }, 8));
    }
    public override void RightClick(Player player)
    {
        var source = player.GetSource_OpenItem(Type);
        int boss = Fisheries.Mark(Volume);
        if (boss >= 0) player.QuickSpawnItem(source, Heritage.Seal(boss), Main.rand.Next(1, 3));
        if (Volume >= 1 && (NPC.downedPlantBoss || Othersea.Active)) {
            player.QuickSpawnItem(source, ItemType<GhostTimber>(), Main.rand.Next(1, 4));
            if (Volume == 1 || Main.rand.NextBool(2)) player.QuickSpawnItem(source, ItemType<UpwellingCoral>(), Main.rand.Next(3, 7));
        }
        // The server sees only item use or inventory changes. A cast or a
        // trader's sealed crate may be brought home from another world.
        HarbourWorld.ReadChart(player);
    }
}
public sealed class InletCrate : TideCrate { protected override int Volume => 0; }
public sealed class LockCrate : TideCrate { protected override int Volume => 1; }
public sealed class MirrorCrate : TideCrate { protected override int Volume => 2; }
public sealed class NorthCrate : TideCrate { protected override int Volume => 3; }

public sealed class TideFloat : HarbourItem
{
    public override void SetDefaults() => Gear(ItemRarityID.Green, 1);
    public override void UpdateAccessory(Player player, bool hideVisual)
    {
        player.GetModPlayer<HarbourPlayer>().Tackle = true;
        player.accFishingLine = true;
    }
    public override void AddRecipes() => CreateRecipe().AddIngredient<BrineShell>(6)
        .AddIngredient<CloudDown>(3).AddIngredient(ItemID.Silk, 2).AddTile(TileID.Anvils).Register();
}

public sealed class HarbourCatch : GlobalNPC
{
    public override void OnKill(NPC npc)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || Othersea.Active || npc.friendly || npc.boss ||
            npc.lifeMax < 10 || npc.value == 0 || npc.SpawnedFromStatue || npc.realLife >= 0 ||
            npc.ModNPC is FleetFoe or SeaWarden) return;
        var v = npc.Center;
        Point p = v.ToTileCoordinates();
        int type = 0;
        if (npc.ModNPC is KarstResident || KarstWorld.Inside(v) || Fisheries.Near(p, HarbourWorld.SaltRoom, 43, 24))
            type = ModContent.ItemType<BrineShell>();
        else if (Main.hardMode && Cloudbank.InCity(v))
            type = ModContent.ItemType<HangingDew>();
        else if (Fisheries.Sky(p) || p.Y < Main.worldSurface * .5 && ReefWorld.InRange(v))
            type = ModContent.ItemType<CloudDown>();
        else if (NPC.downedPlantBoss && DeepReef.ZoneAt(v) == 0)
            type = ModContent.ItemType<GhostTimber>();
        else if (Fisheries.Shore(p)) type = ModContent.ItemType<BrineShell>();
        if (type != 0 && Main.rand.NextBool(2))
            Item.NewItem(npc.GetSource_Loot(), npc.Hitbox, type, Main.rand.Next(1, 4));
    }
}
