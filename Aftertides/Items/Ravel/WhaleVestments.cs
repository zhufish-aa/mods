using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Localization;
using Microsoft.Xna.Framework;

namespace Aftertides;

// The fourth act of the Fugue unlocks a side voyage; this is not a new
// sequential flag. Three old wardrobes and their high end dyes still work.
public static class RavelDress
{
    public static int Piece(int school,int part)=>(uint)school>=4?0:part switch{
        0=>school switch{0=>ModContent.ItemType<WhaleClaspHelm>(),
        1=>ModContent.ItemType<WhaleWakeVisor>(),
        2=>ModContent.ItemType<WhaleListeningHood>(),
        3=>ModContent.ItemType<WhaleChoirCirclet>(),_=>0},
        1=>ModContent.ItemType<WhaleMantle>(),
        2=>ModContent.ItemType<WhaleSoles>(),_=>0
    };
    public static int Charm(int school)=>school switch{
        0=>ModContent.ItemType<WhaleFang>(),
        1=>ModContent.ItemType<WhaleQuiver>(),
        2=>ModContent.ItemType<WhaleFolio>(),
        3=>ModContent.ItemType<WhaleReed>(),_=>0
    };
    internal static int Instrument(int school)=>school switch{
        0=>ModContent.ItemType<WhalebinderBlade>(),
        1=>ModContent.ItemType<WhalebinderBow>(),
        2=>ModContent.ItemType<WhalebinderBook>(),
        3=>ModContent.ItemType<WhalebinderHarp>(),_=>0
    };
    internal static string Label(int school)=>Language.GetTextValue("Mods.Aftertides.Items."+
        (school switch{0=>"WhaleClaspHelm",1=>"WhaleWakeVisor",2=>"WhaleListeningHood",3=>"WhaleChoirCirclet",_=>""})+".SetBonus");
    internal const string Path="Aftertides/Assets/Ravel/";
}
public abstract class WhaleHabits : ModItem
{
    public abstract int Pattern {get;}
    public override string Texture=>RavelDress.Path+Name;
    public override void SetStaticDefaults(){
        Item.ResearchUnlockCount=1;
        if(Pattern<4)_=this.GetLocalization("SetBonus");
        if(Pattern==4&&Item.bodySlot>0)ArmorIDs.Body.Sets.HidesTopSkin[Item.bodySlot]=true;
        if(Pattern==5&&Item.legSlot>0)ArmorIDs.Legs.Sets.HidesBottomSkin[Item.legSlot]=true;
    }
    public override void SetDefaults(){
        Item.width=Item.height=32;
        Item.maxStack=1; Item.value=Item.sellPrice(gold:1,silver:36);Item.rare=ItemRarityID.Red;
        Item.defense=Pattern switch{0=>24,1=>18,2=>12,3=>6,4=>24,5=>20,_=>0};
        Item.accessory=Pattern>=6;
    }
    public override void AddRecipes()=>WhaleStudio.Recipe(CreateRecipe(),2);
    public override void UpdateEquip(Player p){
        switch(Pattern){
            case 0:p.GetAttackSpeed(DamageClass.Melee)+=.16f;break;
            case 1:p.GetCritChance(DamageClass.Ranged)+=15;break;
            case 2:p.statManaMax2+=100;break;
            case 3:p.maxMinions+=6;break;
            case 4:p.GetDamage(DamageClass.Generic)+=.26f;break;
            case 5:p.moveSpeed+=.16f;break;
        }
    }
    public override bool IsArmorSet(Item head, Item body, Item legs)=>
        Pattern<4&&head.type==Type&&body.ModItem is WhaleMantle&&legs.ModItem is WhaleSoles;
    public override void UpdateArmorSet(Player player){
        player.setBonus=RavelDress.Label(Pattern);
        player.GetModPlayer<SaltKnots>().Worn=Pattern;
        int edge=Pattern switch{0=>22,1=>8,_=>0};
        player.statDefense+=edge;
        player.GetDamage(Wardrobe.Kind(Pattern))+=.01f*(Pattern switch{0=>28,1=>30,2=>32,_=>34});
    }
    public override void UpdateAccessory(Player player,bool hideVisual){
        if(Pattern>=6)player.GetModPlayer<SaltKnots>().String(Pattern-6,hideVisual);
    }
}
[AutoloadEquip(EquipType.Head)]
public sealed class WhaleClaspHelm:WhaleHabits{public override int Pattern=>0;}
[AutoloadEquip(EquipType.Head)]
public sealed class WhaleWakeVisor:WhaleHabits{public override int Pattern=>1;}
[AutoloadEquip(EquipType.Head)]
public sealed class WhaleListeningHood:WhaleHabits{public override int Pattern=>2;}
[AutoloadEquip(EquipType.Head)]
public sealed class WhaleChoirCirclet:WhaleHabits{public override int Pattern=>3;}
[AutoloadEquip(EquipType.Body)]
public sealed class WhaleMantle:WhaleHabits{public override int Pattern=>4;}
[AutoloadEquip(EquipType.Legs)]
public sealed class WhaleSoles:WhaleHabits{public override int Pattern=>5;}
public sealed class WhaleFang:WhaleHabits{public override int Pattern=>6;}
public sealed class WhaleQuiver:WhaleHabits{public override int Pattern=>7;}
public sealed class WhaleFolio:WhaleHabits{public override int Pattern=>8;}
public sealed class WhaleReed:WhaleHabits{public override int Pattern=>9;}
