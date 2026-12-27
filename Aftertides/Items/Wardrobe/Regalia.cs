using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace Aftertides;

// Matching by *appearance* would accidentally count a vanity outfit or an item
// redirecting its equip texture. Only the functional helmet awards the set bonus.
public static partial class Wardrobe
{
    internal static readonly Dictionary<int, int> CoatSlots = new();

    public static int Piece(int boss, int school, int part) =>
        (uint)boss >= 20 || (uint)school >= 4 || (uint)part >= 3
            ? 0 : PieceType((boss * 4 + school) * 3 + part);

    public static string Name(int boss, int school) => Descr(boss, school, "SetName");
    public static string Perk(int boss, int school) => Descr(boss, school, "SetBonus");

    static string Descr(int boss, int school, string field)
    {
        if ((uint)boss >= 20 || (uint)school >= 4) return "";
        return Language.GetTextValue("Mods.Aftertides.Items." + Patterns[boss * 4 + school].Head + "." + field);
    }

    internal static DamageClass Kind(int s) => s switch {
        0 => DamageClass.Melee, 1 => DamageClass.Ranged,
        2 => DamageClass.Magic, _ => DamageClass.Summon
    };

    internal static int Station(int boss) => (boss / 5) switch {
        0 => TileID.Anvils, 1 => TileID.MythrilAnvil, _ => TileID.LunarCraftingStation
    };

    internal static int Tier(int boss) => boss switch {
        <= 2 => 1, <= 4 => 2, <= 7 => 3, <= 9 => 4,
        <= 12 => 5, <= 14 => 6, <= 17 => 7, _ => 8
    };

    internal static string TierLabel(int boss) => Tier(boss) switch {
        1 => Atlas.L("T1 · 初潮档", "T1 · First Tide"),
        2 => Atlas.L("T2 · 肉前顶档", "T2 · Late Pre-HM"),
        3 => Atlas.L("T3 · 肉后初档", "T3 · Early HM"),
        4 => Atlas.L("T4 · 肉后顶档", "T4 · Late HM"),
        5 => Atlas.L("T5 · 月后初档", "T5 · Post-Moon I"),
        6 => Atlas.L("T6 · 月后中档", "T6 · Post-Moon II"),
        7 => Atlas.L("T7 · 终章前档", "T7 · Endgame I"),
        _ => Atlas.L("T8 · 归海终档", "T8 · Capstone")
    };

    internal readonly record struct Cut(string Head, int Helm, int Chest, int Shoes,
        int Focus, int Power, int Pace);
}

public abstract class TidalRaiment : ModItem
{
    // Keep this integer independent of the order in which tML discovers types.
    public abstract int Serial { get; }
    int Set => Serial / 3;
    public int Boss => Set / 4;
    public int School => Set % 4;
    public int Part => Serial % 3;
    Wardrobe.Cut Cut => Wardrobe.Patterns[Set];
    public override string Texture => "Aftertides/Assets/Wardrobe/" + Name;

    public override void SetStaticDefaults()
    {
        Item.ResearchUnlockCount = 1;
        if (Part == 0) {
            _ = this.GetLocalization("SetName");
            _ = this.GetLocalization("SetBonus");
        }
        if (Part == 1 && Item.bodySlot > 0) {
            Wardrobe.CoatSlots[Item.bodySlot] = Set;
            ArmorIDs.Body.Sets.HidesTopSkin[Item.bodySlot] = true;
            ArmorIDs.Body.Sets.showsShouldersWhileJumping[Item.bodySlot] = School is 0 or 3;
        }
        if (Part == 2 && Item.legSlot > 0)
            ArmorIDs.Legs.Sets.HidesBottomSkin[Item.legSlot] = true;
    }

    public override void SetDefaults()
    {
        Item.width = Item.height = 32;
        Item.maxStack = 1;
        Item.rare = Boss switch {
            0 => ItemRarityID.Blue, 1 or 2 => ItemRarityID.Green,
            3 => ItemRarityID.Orange, 4 => ItemRarityID.LightRed, 5 => ItemRarityID.Pink,
            6 or 7 => ItemRarityID.LightPurple, 8 => ItemRarityID.Lime,
            9 => ItemRarityID.Yellow, < 15 => ItemRarityID.Red, _ => ItemRarityID.Purple
        };
        Item.defense = Part switch { 0 => Cut.Helm, 1 => Cut.Chest, _ => Cut.Shoes };
        Item.value = Item.sellPrice(silver: 8 + Boss * 8);
    }

    public override void AddRecipes()
    {
        int i = Boss;
        CreateRecipe()
            .AddIngredient(Heritage.Seal(i), 1)
            .AddIngredient(Atlas.Material(i / 5), Part == 1 ? 2 : 1)
            .AddTile(Wardrobe.Station(i))
            .AddCondition(Language.GetText("Mods.Aftertides.WardrobeConditions." + Atlas.Data[i].Key),
                          () => Voyage.Cleared(i))
            .DisableDecraft().Register();
    }

    public override void UpdateEquip(Player p)
    {
        if (Part == 2) { p.moveSpeed += Cut.Pace * .01f; return; }
        if (Part == 1) { p.GetDamage(Wardrobe.Kind(School)) += Cut.Power * .01f; return; }
        switch (School) {
            case 0: p.GetAttackSpeed(DamageClass.Melee) += Cut.Focus * .01f; break;
            case 1: p.GetCritChance(DamageClass.Ranged) += Cut.Focus; break;
            case 2: p.statManaMax2 += Cut.Focus; break;
            case 3: p.maxMinions += Cut.Focus; break;
        }
    }

    public override bool IsArmorSet(Item head, Item body, Item legs) =>
        Part == 0 && head.type == Type &&
        body.ModItem is TidalRaiment coat && coat.Serial == Serial + 1 &&
        legs.ModItem is TidalRaiment boots && boots.Serial == Serial + 2;

    public override void UpdateArmorSet(Player player)
    {
        player.setBonus = Wardrobe.Perk(Boss, School);
        player.GetModPlayer<UndertideStitch>().Worn = Set;
    }
}
