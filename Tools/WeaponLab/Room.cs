using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Aftertides;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;

namespace WeaponLab;

public sealed class WeaponLab : Mod { }

public sealed partial class Room : ModSystem
{
    internal static Room Active { get; private set; }
    internal bool Open { get; private set; }
    internal bool Supplies { get; private set; } = true;
    internal bool Invincible { get; private set; }
    internal bool SuppressUse => Open || releasing;
    bool releasing, pending;
    Item issued;
    NPC target;
    readonly List<Entry> all = new(), matches = new();
    string query = "", status = "", equippedNotice = "";
    int noticeTicks;
    int page, filter;
    const int PerPage = 24;
    int Pages => Math.Max(1,(matches.Count+PerPage-1)/PerPage);

    sealed record Entry(Item Item,int Class,int Sort)
    {
        public int Number;
        public string Key => Item.ModItem.Name;
    }

    public override void PostWorldLoad()
    {
        var folder=Environment.GetEnvironmentVariable("AT_WEAPON_LAB");
        if(Main.dedServ || Main.netMode!=NetmodeID.SinglePlayer || string.IsNullOrEmpty(folder) ||
           !Path.GetFullPath(Main.SavePath).TrimEnd('\\','/').Equals(folder,StringComparison.OrdinalIgnoreCase)) return;
        all.Clear();
        // The studio groups four roles under each boss. New weapons outside the book follow it.
        foreach(var item in ContentSamples.ItemsByType.Values) {
            if(item.ModItem==null || item.damage<=0 || item.accessory || item.ammo!=0 || item.useStyle<=0)continue;
            int kind=item.CountsAsClass(DamageClass.Melee)?1:item.CountsAsClass(DamageClass.Ranged)?2:
                item.CountsAsClass(DamageClass.Magic)?3:item.CountsAsClass(DamageClass.Summon)?4:0;
            int order=item.ModItem switch {
                WakeArt art => art.Slot,
                Gift gift => gift.Index*4+kind-1,
                WhaleRefrainItem => 80+kind-1,
                _ => 1000+item.type
            };
            all.Add(new(item,kind,order));
        }
        all.Sort((a,b)=>a.Sort.CompareTo(b.Sort));
        for(int i=0;i<all.Count;i++)all[i].Number=i+1;
        Active=this;
        filter=page=0;query="";Supplies=true;Invincible=true;
        Refresh();
        SetupOpponents();
        pending=true;
        Mod.Logger.Info($"Weapon room ready. {all.Count} weapons in {Main.worldName}");
    }

    public override void OnWorldUnload()
    {
        if(Active==this) {
            Close();
            Active=null;
        }
        issued=null;target=null;releasing=pending=false;noticeTicks=0;
        Array.Clear(fitted);
        ResetMatch();
        all.Clear();matches.Clear();
    }
    public override void Unload()=>Active=null;

    void Refresh()
    {
        page=0;
        matches.Clear();
        string text=query.Trim();
        bool byNumber=int.TryParse(text.TrimStart('#'),out int number);
        foreach(var e in all) {
            if(filter!=0 && e.Class!=filter)continue;
            if(byNumber ? e.Number!=number :
                !e.Item.Name.Contains(text,StringComparison.OrdinalIgnoreCase) &&
                !e.Key.Contains(text,StringComparison.OrdinalIgnoreCase))continue;
            matches.Add(e);
        }
    }

    void Show()
    {
        Open=true;held=Main.mouseLeft;status="";showingBosses=false;
        Main.playerInventory=false;
        Main.LocalPlayer.mouseInterface=true;
    }

    void Close()
    {
        Focus(false);
        Open=false;
        showingBosses=false;
        requested=null;
        releasing=Main.mouseLeft || Main.mouseRight;
    }

    void Equip(Entry e,bool full=false)
    {
        Player p=Main.LocalPlayer;
        if(!Main.mouseItem.IsAir){status="请先放下鼠标上的物品";return;}
        if(p.itemAnimation>0 || p.itemTime>0){status="请等当前动作结束后再试";return;}
        int slot=issued==null?-1:Array.IndexOf(p.inventory,issued,0,10);
        if(slot<0)slot=Array.FindIndex(p.inventory,0,10,x=>x.IsAir);
        int spare=-1;
        if(slot<0){
            spare=Array.FindIndex(p.inventory,10,40,x=>x.IsAir);
            if(spare<0){status="背包已满，请先腾出一个空位";return;}
            slot=0;
        }
        string label="";
        if(full && !Fit(e,spare<0?slot:spare,out label))return;
        if(spare>=0)p.inventory[spare]=p.inventory[slot];
        var item=new Item(e.Item.type);
        p.inventory[slot]=issued=item;
        p.selectedItem=slot;
        p.changeItem=-1;
        if(item.useAmmo==AmmoID.Arrow && !p.inventory.Any(i=>i.ammo==AmmoID.Arrow && !i.IsAir)){
            int arrow=Array.FindIndex(p.inventory,54,4,x=>x.IsAir);
            if(arrow<0)arrow=Array.FindIndex(p.inventory,0,50,x=>x.IsAir);
            if(arrow>=0)p.inventory[arrow]=new Item(ItemID.WoodenArrow,999);
            else Main.NewText("请腾出弹药栏并放入箭矢",Gold);
        }
        Close();
        equippedNotice=full?$"{item.Name}   ·   {label}   ·   3 件防具 + 5 件饰品":
            $"已装备  {e.Number:D2}  {item.Name}    ·    快捷栏 {slot+1}";
        noticeTicks=full?180:100;
    }

    public override void PostUpdatePlayers()
    {
        if(Active!=this || Main.gameMenu)return;
        if(noticeTicks>0)noticeTicks--;
        var p=Main.LocalPlayer;
        UpdateMatch(p);
        if(!p.active || p.dead)return;
        if(pending && !Main.mouseRight && !Main.mouseLeft) {
            pending=false;
            Main.mapStyle=0;
            Show();
        }
        if(target==null)Place(p.Center+new Vector2(260,-20));
    }

    bool TargetOn => target is {active:true,ModNPC: PracticeBuoy};
    void Place(Vector2 pos)
    {
        if(!TargetOn){
            int n=NPC.NewNPC(Main.LocalPlayer.GetSource_Misc("WeaponLab"),(int)pos.X,(int)pos.Y,ModContent.NPCType<PracticeBuoy>());
            if((uint)n>=Main.maxNPCs){Main.NewText("无法放置试验靶，附近 NPC 过多",Gold);return;}
            target=Main.npc[n];
        }
        target.Center=pos;
        target.velocity=Vector2.Zero;
    }
    void ToggleTarget()
    {
        if(TargetOn)target.active=false;
        else Place(Main.LocalPlayer.Center+new Vector2(Main.LocalPlayer.direction*260,-20));
    }
}

public sealed class Tester : ModPlayer
{
    bool Local => Room.Active!=null && Player.whoAmI==Main.myPlayer;
    bool Protected => Local && Room.Active.Invincible;

    public override bool ImmuneTo(PlayerDeathReason damageSource,int cooldownCounter,bool dodgeable)=>Protected;

    public override void UpdateBadLifeRegen()
    {
        if(!Protected)return;
        Player.lifeRegen=Math.Max(0,Player.lifeRegen);
        Player.lifeRegenCount=Math.Max(0,Player.lifeRegenCount);
    }

    // Direct kills and some environmental damage bypass the standard hit path.
    public override bool PreKill(double damage,int hitDirection,bool pvp,ref bool playSound,
        ref bool genDust,ref PlayerDeathReason damageSource)
    {
        if(!Protected)return true;
        playSound=genDust=false;
        Player.statLife=Player.statLifeMax2;
        return false;
    }
    public override void SetControls()
    {
        if(!Local || !Room.Active.SuppressUse)return;
        Player.mouseInterface=true;
        Player.controlUseItem=Player.controlUseTile=Player.controlThrow=Player.controlInv=false;
    }
    public override void PostUpdateMiscEffects()
    {
        if(!Local)return;
        if(Room.Active.Invincible && !Player.dead){
            Player.statLife=Player.statLifeMax2;
            Player.breath=Player.breathMax;
        }
        if(!Room.Active.Supplies)return;
        Player.statManaMax2=Math.Max(Player.statManaMax2,200);
        Player.statMana=Player.statManaMax2;
    }
    public override bool CanConsumeAmmo(Item weapon,Item ammo)=>!Local || !Room.Active.Supplies;
}

// A normal chaseable NPC allows minions, homing, melee and hit effects to run through the game.
public sealed class PracticeBuoy : ModNPC
{
    public override string Texture=>"Aftertides/Assets/Jewels/JewelBellBuoy";
    public override void SetDefaults()
    {
        NPC.width=40;NPC.height=44;
        NPC.lifeMax=1000000;NPC.damage=0;NPC.defense=0;
        NPC.aiStyle=-1;NPC.noGravity=true;NPC.noTileCollide=true;
        NPC.knockBackResist=0;NPC.npcSlots=0;NPC.dontCountMe=true;
    }
    public override bool CheckActive()=>false;
    public override void AI()
    {
        NPC.life=NPC.lifeMax;
        NPC.velocity=Vector2.Zero;
    }
    public override bool CheckDead(){NPC.life=NPC.lifeMax;return false;}
    public override bool? DrawHealthBar(byte hbPosition,ref float scale,ref Vector2 position)=>false;
}
