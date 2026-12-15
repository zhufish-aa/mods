using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace Aftertides;

// Each course records a real strike, not a click, a crit roll or a held item.
// The second / third note can come from an existing minion, a shot in flight,
// or a different weapon in the same school.
internal enum JewelStep { Wait, Turn, Open }
internal enum JewelGift {
    Wane, Rise, Thread, Bond, Guard, Post, Rill, Wind, Trail, Glass, Breach,
    Spill, Pool, Bell, Beat, Flight, Pier
}
internal readonly record struct JewelPlan(int Grace, JewelGift Gift, int Power, int Span, int Cycle,
    string Glyph, string Zh, string En);

public static partial class JewelBook
{
    public static string Hint(int boss, int school)
    {
        if ((uint)boss >= 20 || (uint)school >= 4) return "";
        var plan = Scores[boss * 4 + school];
        return Atlas.L(plan.Zh, plan.En);
    }

    static JewelStep Beat(bool pulse) => pulse ? JewelStep.Open : JewelStep.Wait;
    static JewelStep Turn(bool pulse) => pulse ? JewelStep.Turn : JewelStep.Wait;
}

public abstract class TideJewel : ModItem
{
    public abstract int Slot { get; }
    public override string Texture => "Aftertides/Assets/" + JewelBook.Scores[Slot].Glyph;
    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 1;

    public override void SetDefaults()
    {
        int boss = Slot / 4;
        Item.width = Item.height = 34;
        Item.maxStack = 1;
        Item.accessory = true;
        Item.value = Item.sellPrice(silver: 30 + boss * 25);
        Item.rare = boss switch {
            0 => ItemRarityID.Blue, 1 or 2 => ItemRarityID.Green, 3 => ItemRarityID.Orange,
            4 => ItemRarityID.LightRed, 5 => ItemRarityID.Pink, 6 or 7 => ItemRarityID.LightPurple,
            8 => ItemRarityID.Lime, 9 => ItemRarityID.Yellow, < 15 => ItemRarityID.Red,
            _ => ItemRarityID.Purple
        };
    }

    public override void AddRecipes()
    {
        int boss = Slot / 4, chapter = boss / 5;
        int station = chapter switch {
            0 => TileID.Anvils, 1 => TileID.MythrilAnvil, _ => TileID.LunarCraftingStation
        };
        CreateRecipe().AddIngredient(Heritage.Seal(boss)).AddIngredient(Atlas.Material(chapter), 2)
            .AddTile(station).AddCondition(Language.GetText("Mods.Aftertides.WakeConditions." + Atlas.Data[boss].Key),
                () => Voyage.Cleared(boss)).DisableDecraft().Register();
    }

    // Functional slots only. Old tokens, class charms, vanity and extra slots
    // do not share this family. An illegal loadout still has one resolver.
    public override bool CanAccessoryBeEquippedWith(Item equippedItem, Item incomingItem, Player player)
        => equippedItem.ModItem is not TideJewel || incomingItem.ModItem is not TideJewel;

    public override void UpdateAccessory(Player player, bool hideVisual)
        => player.GetModPlayer<JewelRelay>().Offer(Slot, hideVisual);
}

// Positions in the score are in tiles, positive Y down relative to gravity.
// Speeds are per simulation tick and never inferred from mouse input.
internal readonly struct JewelNote
{
    internal readonly Vector2 Origin, Spot;
    readonly NPC subject;
    readonly int kind;
    readonly bool living;
    internal readonly float Gravity, R, Vx, Vy;
    internal readonly bool Marked, Rich, Full, Closing, Leaving;

    internal JewelNote(Player p, NPC n)
    {
        Origin = p.Center;
        Spot = n.Center;
        subject = n;
        kind = n.type;
        living = n.life > 0;
        Gravity = p.gravDir;
        Vector2 to = Spot - Origin;
        R = to.Length() / 16f;
        Vx = p.velocity.X;
        Vy = p.velocity.Y * Gravity;
        Marked = p.HasMinionAttackTargetNPC && p.MinionAttackTargetNPC == n.whoAmI;
        Full = 2L * p.statMana >= p.statManaMax2;
        Rich = 2L * p.statMana > p.statManaMax2;
        float drift = Vector2.Dot(n.velocity, to);
        Closing = drift < -16f * R;
        Leaving = drift > 16f * R;
    }

    internal float Dx => (Spot.X - Origin.X) / 16f;
    internal float Dy => (Spot.Y - Origin.Y) * Gravity / 16f;
    internal float Px => Origin.X / 16f;
    internal float Py => Origin.Y * Gravity / 16f;
    internal float Ty => Spot.Y * Gravity / 16f;
    internal bool In => Vx * Dx > 0;
    internal bool Out => Vx * Dx < 0;
    internal bool Up => Vy < -.4f;
    internal bool Down => Vy > .4f;
    internal bool Level => MathF.Abs(Vy) <= .4f;
    internal bool Run => MathF.Abs(Vx) >= 3f;
    internal bool Still => MathF.Abs(Vx) <= .4f && Level;
    internal float Walk(in JewelNote b) => Vector2.Distance(Origin, b.Origin) / 16f;
    internal float Shift(in JewelNote b) => Vector2.Distance(Spot, b.Spot) / 16f;

    // A dead note can seed a relay to another enemy, never a single-target
    // seal on the next occupant of an NPC slot.
    internal NPC LiveTarget => living && subject != null && subject.active && subject.life > 0 &&
        subject.type == kind && !subject.friendly && !subject.dontTakeDamage ? subject : null;
    internal bool Same(NPC n) => living && ReferenceEquals(n, subject) && kind == n.type;
}
