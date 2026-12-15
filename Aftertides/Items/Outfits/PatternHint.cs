using System.Collections.Generic;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;

namespace Aftertides;

// A new crew gets a lead the first time it finds ore, even in a pre-existing
// world with no post offices. Only the eight native materials get this line.
public sealed class PatternHint : GlobalItem
{
    public override bool AppliesToEntity(Item entity, bool lateInstantiation) =>
        entity.ModItem is ReefOre or Spindrift;

    static bool Has(Player player, int type)
    {
        if (player.HasItem(type) || Main.mouseItem?.type == type) return true;
        foreach (Item worn in player.armor) if (worn?.type == type) return true;
        return false;
    }

    static VoyagerWear Missing<TBoots, THat, TCoat>(Player p)
        where TBoots : VoyagerBoots where THat : VoyagerHat where TCoat : VoyagerCoat
    {
        if (!Has(p, ModContent.ItemType<TBoots>())) return ModContent.GetInstance<TBoots>();
        if (!Has(p, ModContent.ItemType<THat>())) return ModContent.GetInstance<THat>();
        if (!Has(p, ModContent.ItemType<TCoat>())) return ModContent.GetInstance<TCoat>();
        return null;
    }

    static string NextStep(VoyagerWear piece, int volume)
    {
        int first = volume * 5;
        string Defeat(int i) => Atlas.L("先击败", "Defeat ") + Atlas.Data[i].Name;
        if (!Voyage.Cleared(first)) return Defeat(first);
        if (!VoyagerWear.Unlocked(volume, piece.Piece)) {
            bool port = Voyage.Cleared(first + 1), starboard = Voyage.Cleared(first + 2);
            if (port != starboard) return Defeat(first + (port ? 2 : 1));
            return Language.GetTextValue("Mods.Aftertides.OutfitConditions." + piece.Name);
        }

        string bench = volume switch {
            0 => Atlas.L("铁砧或铅砧", "anvil"),
            1 => Atlas.L("秘银砧或山铜砧", "Hardmode anvil"),
            _ => Atlas.L("远古操纵机", "Ancient Manipulator")
        };
        string spool = Soundings.SpoolName(volume);
        string ore = Lang.GetItemNameValue(Atlas.Material(volume));
        return $"{spool} ×{piece.Spools} + {ore} ×{piece.Ores} · {bench}";
    }

    public override void ModifyTooltips(Item item, List<TooltipLine> tooltips)
    {
        if (Main.gameMenu || Main.dedServ || Main.myPlayer >= Main.maxPlayers) return;
        int volume = item.ModItem switch {
            Spindrift thread => thread.Chapter, ReefOre ore => ore.Volume, _ => -1
        };
        if ((uint)volume >= 4u) return;
        Player p = Main.LocalPlayer;
        if (p == null || !p.active) return;
        VoyagerWear pending = volume switch {
            0 => Missing<ShorebellWaders, ShorebellHat, ShorebellCoat>(p),
            1 => Missing<RimepostSpurs, RimepostHelm, RimepostJacket>(p),
            2 => Missing<GlasshourSlippers, GlasshourVeil, GlasshourHabit>(p),
            _ => Missing<LastLetterSabatons, LastLetterCrown, LastLetterMantle>(p)
        };
        if (pending == null) return;
        string line = pending.DisplayName.Value + " · " + NextStep(pending, volume);
        tooltips.Add(new TooltipLine(Mod, "TravelPattern", line) { OverrideColor = Atlas.Data[volume * 5].Pearl });
    }
}
