using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Aftertides;

// Both ways of obtaining a material produce this exact item. World changes
// affect quantity, not identity, so earlier finds keep their crafting value.
public abstract class ReefTissue : ModItem
{
    protected abstract int Rarity { get; }
    protected abstract int Copper { get; }
    public sealed override string Texture => "Aftertides/Assets/Estuary/" + Name;
    public sealed override void SetStaticDefaults() => Item.ResearchUnlockCount = 25;
    public sealed override void SetDefaults()
    {
        Item.width = Item.height = 24;
        Item.maxStack = Item.CommonMaxStack;
        Item.rare = Rarity;
        Item.value = Item.sellPrice(copper: Copper);
    }
}

public sealed class Windstitch : ReefTissue
{
    protected override int Rarity => ItemRarityID.Blue;
    protected override int Copper => 35;
}

public sealed class BreathVesicle : ReefTissue
{
    protected override int Rarity => ItemRarityID.Green;
    protected override int Copper => 55;
}

public sealed class ColdfireWax : ReefTissue
{
    protected override int Rarity => ItemRarityID.Orange;
    protected override int Copper => 80;
}
