using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
namespace Aftertides;

// "First landfall -> one fork -> both forks", not a numerical boss count.
// Keeping the three stations distinct lets the Guide explain each recipe.
internal enum Needlework : byte { None, Shorebell, Rimepost, Glasshour, LastLetter }
internal enum PatternPiece : byte { Hat, Coat, Boots }

public abstract class VoyagerWear : ModItem
{
    internal abstract Needlework Style { get; }
    internal abstract PatternPiece Piece { get; }
    int Volume => (int)Style - 1;
    public override string Texture => "Aftertides/Assets/Outfits/" + Name;

    public override void SetStaticDefaults()
    {
        Item.ResearchUnlockCount = 1;
        // These jackets have actual gloves, including the shortened extended arms.
        if (Piece == PatternPiece.Coat && Item.bodySlot > 0) {
            ArmorIDs.Body.Sets.HidesTopSkin[Item.bodySlot] = true;
            ArmorIDs.Body.Sets.showsShouldersWhileJumping[Item.bodySlot] = Style == Needlework.Rimepost;
        }
        if (Piece == PatternPiece.Boots && Item.legSlot > 0)
            ArmorIDs.Legs.Sets.HidesBottomSkin[Item.legSlot] = true;
        if (Piece == PatternPiece.Hat && Item.headSlot > 0 && (Style == Needlework.Shorebell || Style == Needlework.LastLetter))
            ArmorIDs.Head.Sets.DrawHatHair[Item.headSlot] = true;
    }

    public override void SetDefaults()
    {
        Item.width = 32;
        Item.height = 32;
        Item.maxStack = 1;
        Item.value = Item.sellPrice(silver: 30 + Volume * 85);
        Item.rare = Volume switch {
            0 => ItemRarityID.Green, 1 => ItemRarityID.LightPurple, 2 => ItemRarityID.Red, _ => ItemRarityID.Purple
        };
        var defense = Style switch {
            Needlework.Shorebell => (hat: 5, coat: 8, boots: 5),
            Needlework.Rimepost  => (hat: 12, coat: 20, boots: 14),
            Needlework.Glasshour => (hat: 20, coat: 32, boots: 22),
            _ => (hat: 25, coat: 40, boots: 27)
        };
        Item.defense = Piece switch {
            PatternPiece.Hat => defense.hat, PatternPiece.Coat => defense.coat, _ => defense.boots
        };
    }

    internal static bool Unlocked(int volume, PatternPiece piece)
    {
        int first = volume * 5;
        if (!Voyage.Cleared(first)) return false;
        bool port = Voyage.Cleared(first + 1);
        bool starboard = Voyage.Cleared(first + 2);
        return piece switch {
            PatternPiece.Boots => true,
            PatternPiece.Hat => port || starboard,
            _ => port && starboard
        };
    }

    // The inventory hint and real recipe share these amounts.
    internal int Spools => Piece switch { PatternPiece.Boots => 1, PatternPiece.Hat => 2, _ => 3 };
    internal int Ores => Spools == 3 ? 6 : Spools + 2;

    public override void AddRecipes()
    {
        // At minimum normal drops, three first kills + their three bronze
        // crossings pay for a suit AND one of the new workshop arms per stop.
        int volume = Volume;
        var part = Piece;
        int station = volume switch {
            0 => TileID.Anvils, 1 => TileID.MythrilAnvil, _ => TileID.LunarCraftingStation
        };
        CreateRecipe()
            .AddIngredient(Soundings.Spool(volume), Spools)
            .AddIngredient(Atlas.Material(volume), Ores)
            .AddTile(station)
            .AddCondition(Language.GetText("Mods.Aftertides.OutfitConditions." + Name), () => Unlocked(volume, part))
            .DisableDecraft().Register();
    }
}

// The set bonus is granted exactly once, by the functional helmet. Vanity
// slots, a similar-looking costume, or two pieces from other volumes don't count.
public abstract class VoyagerHat : VoyagerWear
{
    internal override PatternPiece Piece => PatternPiece.Hat;
    LocalizedText SetBonus => this.GetLocalization("SetBonus");

    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        _ = SetBonus;
    }

    public override bool IsArmorSet(Item head, Item body, Item legs) =>
        head.type == Type &&
        body.ModItem is VoyagerCoat coat && coat.Style == Style &&
        legs.ModItem is VoyagerBoots boots && boots.Style == Style;

    public override void UpdateArmorSet(Player player)
    {
        player.setBonus = SetBonus.Value;
        player.GetModPlayer<PassageTailor>().Worn = Style;
        if (Style == Needlework.Rimepost) player.GetJumpState<PostwindJump>().Enable();
    }
}

public abstract class VoyagerCoat : VoyagerWear
{
    internal override PatternPiece Piece => PatternPiece.Coat;
}
public abstract class VoyagerBoots : VoyagerWear
{
    internal override PatternPiece Piece => PatternPiece.Boots;
}

[AutoloadEquip(EquipType.Head)]
public sealed class ShorebellHat : VoyagerHat
{
    internal override Needlework Style => Needlework.Shorebell;
    public override void UpdateEquip(Player p)
    {
        p.fishingSkill += 5;
        p.GetDamage(DamageClass.Generic) += .04f;
        p.maxMinions += 1;
    }
}

[AutoloadEquip(EquipType.Body)]
public sealed class ShorebellCoat : VoyagerCoat
{
    internal override Needlework Style => Needlework.Shorebell;
    public override void UpdateEquip(Player p) => p.GetDamage(DamageClass.Generic) += .06f;
}

[AutoloadEquip(EquipType.Legs)]
public sealed class ShorebellWaders : VoyagerBoots
{
    internal override Needlework Style => Needlework.Shorebell;
    public override void UpdateEquip(Player p) => p.moveSpeed += .06f;
}

[AutoloadEquip(EquipType.Head)]
public sealed class RimepostHelm : VoyagerHat
{
    internal override Needlework Style => Needlework.Rimepost;
    public override void UpdateEquip(Player p)
    {
        p.statManaMax2 += 40;
        p.GetDamage(DamageClass.Generic) += .08f;
    }
}

[AutoloadEquip(EquipType.Body)]
public sealed class RimepostJacket : VoyagerCoat
{
    internal override Needlework Style => Needlework.Rimepost;
    public override void UpdateEquip(Player p)
    {
        p.maxMinions += 2;
        p.GetDamage(DamageClass.Generic) += .10f;
    }
}

[AutoloadEquip(EquipType.Legs)]
public sealed class RimepostSpurs : VoyagerBoots
{
    internal override Needlework Style => Needlework.Rimepost;
    public override void UpdateEquip(Player p)
    {
        p.moveSpeed += .10f;
        p.iceSkate = true;
    }
}

[AutoloadEquip(EquipType.Head)]
public sealed class GlasshourVeil : VoyagerHat
{
    internal override Needlework Style => Needlework.Glasshour;
    public override void UpdateEquip(Player p)
    {
        p.statManaMax2 += 60;
        p.GetDamage(DamageClass.Generic) += .14f;
    }
}

[AutoloadEquip(EquipType.Body)]
public sealed class GlasshourHabit : VoyagerCoat
{
    internal override Needlework Style => Needlework.Glasshour;
    public override void UpdateEquip(Player p)
    {
        p.maxMinions += 3;
        p.GetDamage(DamageClass.Generic) += .16f;
    }
}

[AutoloadEquip(EquipType.Legs)]
public sealed class GlasshourSlippers : VoyagerBoots
{
    internal override Needlework Style => Needlework.Glasshour;
    public override void UpdateEquip(Player p)
    {
        p.moveSpeed += .14f;
        p.lavaMax += 180;
    }
}

[AutoloadEquip(EquipType.Head)]
public sealed class LastLetterCrown : VoyagerHat
{
    internal override Needlework Style => Needlework.LastLetter;
    public override void UpdateEquip(Player p)
    {
        p.statManaMax2 += 80;
        p.GetDamage(DamageClass.Generic) += .20f;
    }
}

[AutoloadEquip(EquipType.Body)]
public sealed class LastLetterMantle : VoyagerCoat
{
    internal override Needlework Style => Needlework.LastLetter;
    public override void UpdateEquip(Player p)
    {
        p.maxMinions += 4;
        p.GetDamage(DamageClass.Generic) += .24f;
    }
}

[AutoloadEquip(EquipType.Legs)]
public sealed class LastLetterSabatons : VoyagerBoots
{
    internal override Needlework Style => Needlework.LastLetter;
    public override void UpdateEquip(Player p)
    {
        p.moveSpeed += .18f;
        p.noFallDmg = true;
    }
}
