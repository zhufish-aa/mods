using System;
using System.Linq;
using Aftertides;
using Terraria;
using Terraria.ID;

namespace WeaponLab;

public sealed partial class Room
{
    // Only replace gear that this session actually issued and which remains in its original slot.
    readonly Item[] fitted=new Item[8];

    bool Fit(Entry e,int reservedSlot,out string label)
    {
        label="";
        var p=Main.LocalPlayer;
        if(e==null || e.Sort<0 || e.Sort>=84){
            status="先选择回潮纪武器，或按住 Shift 点击武器卡片";
            return false;
        }
        int boss=e.Sort/4, school=e.Sort%4;
        bool whale=e.Item.ModItem is WhaleRefrainItem;
        int piece(int i)=>whale ? RavelDress.Piece(school,i) : Wardrobe.Piece(boss,school,i);
        var items=ContentSamples.ItemsByType.Values;
        int charm=items.Single(x=>x.ModItem is WakeCharm a && a.School==school).type;
        int relic=whale ? ItemID.AnkhShield : items.Single(x=>x.ModItem is Token t && t.Index==boss).type;
        int[] kit={piece(0),piece(1),piece(2),whale?RavelDress.Charm(school):JewelBook.For(boss,school),
                   charm,relic,ItemID.TerrasparkBoots,ItemID.WingsSolar};
        // Check space before moving anything. Never consume the inventory slot reserved for the weapon.
        var free=Enumerable.Range(0,50).Where(i=>i!=reservedSlot && p.inventory[i].IsAir)
            .OrderBy(i=>i<10).ToArray();
        bool Keep(int i)=>!p.armor[i].IsAir && p.armor[i].type!=kit[i] &&
            (p.armor[i]!=fitted[i] || p.armor[i].favorited);
        int needed=Enumerable.Range(0,kit.Length).Count(Keep);
        if(free.Length<needed){
            status=$"背包还需 {needed-free.Length} 个空位存放原装备";
            return false;
        }
        int at=0;
        for(int i=0;i<kit.Length;i++){
            if(p.armor[i].type==kit[i])continue;
            if(Keep(i))p.inventory[free[at++]]=p.armor[i];
            p.armor[i]=fitted[i]=new Item(kit[i]);
        }
        label=whale?p.armor[0].Name+"套装":Wardrobe.Name(boss,school);
        return true;
    }

    void FitHeld()
    {
        if(!Main.mouseItem.IsAir){status="请先放下鼠标上的物品";return;}
        var p=Main.LocalPlayer;
        if(!Fit(all.Find(e=>e.Item.type==p.HeldItem.type),-1,out string label))return;
        equippedNotice=$"{p.HeldItem.Name}   ·   {label}   ·   3 件防具 + 5 件饰品";
        noticeTicks=180;
        Close();
    }
}
