using System;
using Terraria;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using Terraria.ID;
using Terraria.Localization;

namespace Aftertides;

// One commission pays for a full suit and its matching jewel. An on-location
// crossing is an alternate source of seals, never a prerequisite for a boss.
public static class Heritage
{
    public static int Seal(int i)=>i switch {
        0=>ModContent.ItemType<BellbackWarrant>(),
        1=>ModContent.ItemType<ReedlightWarrant>(),
        2=>ModContent.ItemType<GaleKiteWarrant>(),
        3=>ModContent.ItemType<KilnMothWarrant>(),
        4=>ModContent.ItemType<CalderaWarrant>(),
        5=>ModContent.ItemType<RimehartWarrant>(),
        6=>ModContent.ItemType<NautarchWarrant>(),
        7=>ModContent.ItemType<RootOracleWarrant>(),
        8=>ModContent.ItemType<SunScarabWarrant>(),
        9=>ModContent.ItemType<SkywhaleWarrant>(),
        10=>ModContent.ItemType<WellIrisWarrant>(),
        11=>ModContent.ItemType<LanternSaintWarrant>(),
        12=>ModContent.ItemType<ChronorayWarrant>(),
        13=>ModContent.ItemType<FugueWarrant>(),
        14=>ModContent.ItemType<RubyCourtWarrant>(),
        15=>ModContent.ItemType<NoctilucaWarrant>(),
        16=>ModContent.ItemType<MeridianWarrant>(),
        17=>ModContent.ItemType<OssuaryWarrant>(),
        18=>ModContent.ItemType<SyzygyWarrant>(),
        19=>ModContent.ItemType<LastTideWarrant>(),
        _=>0
    };

    // The first run always has normal crafting available. Once a coast is known,
    // an alternate recipe lets returning pilots swap to another school cheaply.
    internal static void Refit(Recipe recipe,int i)
    {
        int forge=i<5?TileID.Anvils:i<10?TileID.MythrilAnvil:TileID.LunarCraftingStation;
        recipe.AddIngredient(Seal(i)).AddIngredient(Atlas.Material(i/5),2).AddTile(forge)
            .AddCondition(Language.GetText("Mods.Aftertides.Heritage.Pattern"),
                ()=>Voyage.Cleared(i)&&Landfall.Has(i)).DisableDecraft().Register();
    }
}

public abstract class Warrant:CargoItem
{
    public override string Texture=>"Aftertides/Assets/Heritage/"+Atlas.Data[Index].Key;
    public override void SetStaticDefaults()=>Item.ResearchUnlockCount=4;
    public override void SetDefaults(){
        Item.width=32;Item.height=36;Item.maxStack=Item.CommonMaxStack;
        Item.value=Item.sellPrice(silver:2+Index*2);Item.rare=Rarity;
    }
    public override void PostUpdate(){
        if(!Main.dedServ&&!Item.beingGrabbed)
            Lighting.AddLight(Item.Center,Atlas.Data[Index].Pearl.ToVector3()*.26f);
    }
}

public sealed class BellbackWarrant:Warrant {public override int Index=>0;}
public sealed class ReedlightWarrant:Warrant {public override int Index=>1;}
public sealed class GaleKiteWarrant:Warrant {public override int Index=>2;}
public sealed class KilnMothWarrant:Warrant {public override int Index=>3;}
public sealed class CalderaWarrant:Warrant {public override int Index=>4;}
public sealed class RimehartWarrant:Warrant {public override int Index=>5;}
public sealed class NautarchWarrant:Warrant {public override int Index=>6;}
public sealed class RootOracleWarrant:Warrant {public override int Index=>7;}
public sealed class SunScarabWarrant:Warrant {public override int Index=>8;}
public sealed class SkywhaleWarrant:Warrant {public override int Index=>9;}
public sealed class WellIrisWarrant:Warrant {public override int Index=>10;}
public sealed class LanternSaintWarrant:Warrant {public override int Index=>11;}
public sealed class ChronorayWarrant:Warrant {public override int Index=>12;}
public sealed class FugueWarrant:Warrant {public override int Index=>13;}
public sealed class RubyCourtWarrant:Warrant {public override int Index=>14;}
public sealed class NoctilucaWarrant:Warrant {public override int Index=>15;}
public sealed class MeridianWarrant:Warrant {public override int Index=>16;}
public sealed class OssuaryWarrant:Warrant {public override int Index=>17;}
public sealed class SyzygyWarrant:Warrant {public override int Index=>18;}
public sealed class LastTideWarrant:Warrant {public override int Index=>19;}
