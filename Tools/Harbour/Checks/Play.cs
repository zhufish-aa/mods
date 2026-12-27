// Exercise the packaged mod in a throwaway dedicated server. Never referenced
// from the shipping assembly. No debug commands or special loot are installed.
using System;
using System.Reflection;
using System.Linq;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.DataStructures;
using Terraria.Localization;
using Aftertides;
using static Terraria.ModLoader.ModContent;
using T=Terraria.Main;

namespace HarbourCheck;
public sealed partial class Studio
{
    static Player sailor;
    static HarbourWorld Sys => GetInstance<HarbourWorld>();
    static HarbourPlayer Hands => sailor.GetModPlayer<HarbourPlayer>();
    static FieldInfo clock=typeof(T).GetField("_gameUpdateCount",All);
    static void Tick() => clock.SetValue(null,T.GameUpdateCount+1u);
    static void Mark(uint mask) => typeof(Voyage).GetProperty("Completed",All).SetValue(null,mask);
    static void Active()
    {
        T.gameMenu=false;
        T.invasionType=0; T.eclipse=T.snowMoon=T.pumpkinMoon=T.bloodMoon=false;
        T.dayTime=true; T.time=5500;
        sailor=T.player[0]=new Player();
        sailor.active=true; sailor.name="West Wind"; sailor.ghost=sailor.dead=false;
        sailor.direction=1; sailor.whoAmI=0;
        sailor.statLife=sailor.statLifeMax2=500;
        sailor.grappling[0]=-1;
        sailor.Center=new Point(T.spawnTileX,T.spawnTileY-6).ToWorldCoordinates();
        foreach(var n in T.ActiveNPCs) n.active=false;
        Mark(0);
        Check((bool)Value("Home"),"home world");
    }
    static int Count(int id)=>T.item.Where(a=>a!=null && a.active && a.type==id).Sum(a=>a.stack);
    static int Loot<I>() where I:ModItem => Count(ItemType<I>());
    static NPC Spawn<N>(Vector2 at) where N:ModNPC
    {
        int id = NPC.NewNPC(new EntitySource_Misc("HarbourCheck"),(int)at.X,(int)at.Y,NPCType<N>(),Target:0);
        Check((uint)id<T.maxNPCs,"NPC slot");
        var n=T.npc[id];
        n.Center=at;
        return n;
    }
    static void ClearActors()
    {
        foreach (var n in T.ActiveNPCs)n.active=false;
        foreach (var proj in T.ActiveProjectiles)proj.active=false;
    }
    static void Issue(string op,int value=-1,int option=-1) => Invoke("Do",sailor,Key("Dispatch",op),value,option);
    static void RoundTrip()
    {
        var tag=new TagCompound();
        Sys.SaveWorldData(tag);
        using var data=new MemoryStream();
        using var writer=new BinaryWriter(data,System.Text.Encoding.UTF8,true);
        Sys.NetSend(writer);
        byte[] expected=data.ToArray();
        using var save=new MemoryStream();
        TagIO.ToStream(tag,save);
        Sys.ClearWorld();
        using var disk=new MemoryStream(save.ToArray());
        Sys.LoadWorldData(TagIO.FromStream(disk));
        data.SetLength(0);
        Sys.NetSend(writer);
        Check(expected.SequenceEqual(data.ToArray()),"tmod save and load");
        using var read=new BinaryReader(new MemoryStream(expected));
        Sys.ClearWorld();
        int mode=T.netMode;
        try {
            T.netMode=NetmodeID.MultiplayerClient;
            Sys.NetReceive(read);
        } finally { T.netMode=mode; }
        Check(read.BaseStream.Position==expected.Length,"world wire framing");
        data.SetLength(0); Sys.NetSend(writer);
        Check(expected.SequenceEqual(data.ToArray()),"world wire state");
        // Mail receipts and roll timers are deliberately server-only.
        using var authority=new MemoryStream(save.ToArray());
        Sys.LoadWorldData(TagIO.FromStream(authority));
    }

    static void Fish()
    {
        string Book(int x,int y)=>Call("Fisheries","At",x,y).ToString();
        foreach(var key in new[]{"Sky","Karst","Strand","Reef","Reflection","Reach"}) {
            int local=0,crate=0;
            int id=(int)Call("Fisheries","Fish",Key("Fishery",key));
            var table=TypeOf("Fisheries").GetMethod("Roll",All);
            for(int j=0;j<240;j++) {
                int got=(int)table.Invoke(null,new object[]{Key("Fishery",key),false,false,true,2,true});
                if(got==id)++local;
                if(got>0 && got!=id)++crate;
            }
            Check(local>25 && crate>0,"fish pool "+key);
        }
        Point q = Site("Sky");
        if(q!=default) {
            Check(Book(q.X,q.Y)=="Sky","sky catch");
            int trials=0;
            for (int j=0;j<50;j++) {
                var attempt=new FishingAttempt{X=q.X,Y=q.Y,waterTilesCount=350,crate=true};
                int item=ItemID.WoodenCrate,npc=0;
                AdvancedPopupRequest popup=default;
                Vector2 at=Vector2.Zero;
                Hands.CatchFish(attempt,ref item,ref npc,ref popup,ref at);
                if(item==ItemType<InletCrate>())trials++;
                item=ItemID.WoodenCrate;
                attempt.inHoney=true;
                Hands.CatchFish(attempt,ref item,ref npc,ref popup,ref at);
                Check(item==ItemID.WoodenCrate,"unrelated liquid");
                attempt.inHoney=false;attempt.questFish=item;
                Hands.CatchFish(attempt,ref item,ref npc,ref popup,ref at);
                Check(item==ItemID.WoodenCrate,"quest catch");
            }
            Check(trials>5&&trials<50,"crate mixture");
        }
        if(Site("Cabin")!=default)Check(Book(Site("Cabin").X,Site("Cabin").Y)=="Strand","strand catch");
        Check((int)TypeOf("Fisheries").GetProperty("Volume",All).GetValue(null)==0,"volume 1");
        foreach(int c in new[]{1,2,3}) {
            T.hardMode=true;NPC.downedMoonlord=c>1;Mark(c==3?1u<<14:0);
            int id=(int)Call("Fisheries","Crate",c);
            Check(new Item(id).ModItem.CanRightClick() && ItemID.Sets.IsFishingCrate[id],"fishing crate "+c);
            Check((int)TypeOf("Fisheries").GetProperty("Volume",All).GetValue(null)==c,"stage "+c);
        }
        Mark(0);NPC.downedMoonlord=T.hardMode=false;
        Log("Six fisheries, four volume gates, ordinary/quest/honey crate checks passed.");
    }

    static void Market()
    {
        var pos=sailor.Center;
        var light=Spawn<OldWick>(pos);
        var map=Spawn<WreckSurveyor>(pos);
        var tune=Spawn<PitchKeeper>(pos);
        var mail=Spawn<PostSkipper>(pos);
        Check(!light.ModNPC.CanTownNPCSpawn(0) && !map.ModNPC.CanTownNPCSpawn(0) &&
            !tune.ModNPC.CanTownNPCSpawn(0) && !mail.ModNPC.CanTownNPCSpawn(0),"town gates");
        Mark(3);
        sailor.inventory[2]=new Item(ItemType<InletCrate>());
        Issue("Crate");
        TypeOf("ReefWorld").GetProperty("Voices",All).SetValue(null,1);
        Check(light.ModNPC.CanTownNPCSpawn(0) && map.ModNPC.CanTownNPCSpawn(0) && tune.ModNPC.CanTownNPCSpawn(0),"arrival");
        foreach(var n in new[]{light,map,tune,mail}) {
            Check(NPCShopDatabase.TryGetNPCShop(NPCShopDatabase.GetShopName(n.type,"Pier"),out var shop),"registered shop");
            Log(n.TypeName+" shop "+((NPCShop)shop).Entries.Count);
            if(n==tune)Check(((NPCShop)shop).Entries.Count>=23,"20 music boxes and instruments");
        }
        Issue("Bounty",light.whoAmI);
        var q=(Point)Value("destination");
        Check(q!=default,"bounty site");
        int salt=Loot<SaltAzurite>();
        RoundTrip();
        Hands.OnEnterWorld();
        var previousName=sailor.name;
        sailor.name="Unrelated";
        sailor.Center=q.ToWorldCoordinates();
        Invoke("InspectJob",sailor);
        Check(Loot<SaltAzurite>()==salt,"bounty scoped to the original sailor");
        sailor.name=previousName;
        Invoke("InspectJob",sailor);
        Check(Loot<SaltAzurite>()==salt+8,"bounty paid");
        RoundTrip();
        sailor.Center=pos;
        Issue("Bounty",light.whoAmI);
        sailor.Center=q.ToWorldCoordinates();Invoke("InspectJob",sailor);
        Check(Loot<SaltAzurite>()==salt+8,"no duplicate bounty after reload");
        sailor.Center=pos;
        sailor.inventory[0]=new Item(Heritage.Seal(0),3);
        int before=Count(Heritage.Seal(1));
        Issue("Trade",map.whoAmI,10);
        Check(sailor.inventory[0].stack==3,"blocked uncleared seal");
        Issue("Trade",map.whoAmI,5);
        Check(sailor.inventory[0].stack==1 && Count(Heritage.Seal(1))==before+1,"2-for-1 trade");
        sailor.inventory[0]=new Item(JewelBook.For(0,0));
        sailor.inventory[0].favorited=true;
        sailor.inventory[50]=new Item(ItemID.GoldCoin,15);
        Issue("Reroll",map.whoAmI,5);
        Check(sailor.inventory[50].stack==15 && sailor.inventory[0].type==JewelBook.For(0,0),"favorite protection");
        sailor.inventory[0].favorited=false;
        int change=Count(ItemID.SilverCoin);
        Issue("Reroll",map.whoAmI,5);
        Check(sailor.inventory[0].type==JewelBook.For(0,1)&&Count(ItemID.SilverCoin)==change+50,"reforge change");
        Issue("Tune",tune.whoAmI);
        Issue("Shine",tune.whoAmI);
        Check(sailor.HasBuff<TuningFork>() && sailor.HasBuff<ClearSong>(),"blessings");
        Set("MailAt",pos.ToTileCoordinates()); Set("Lot",2);
        Issue("Gift",mail.whoAmI,2);
        Issue("Gift",mail.whoAmI,2);
        Check(Loot<LetterPistol>()==1&&sailor.inventory[50].stack==7,"visitor consignment limit and balance");
        Deliveries(mail);
        sailor.position.X+=351;
        Issue("Tune",tune.whoAmI);
        Check(sailor.inventory[50].stack==7,"no remote purchases");
        sailor.Center=pos;
        Set("MailAt",default(Point));
        ClearActors();
        Log("Arrival, shops, survey, receipts, protected reroll, trade, change, two blessings and visitor stock passed.");
    }

    partial void Test(bool old)
    {
        DeliveryContent();
        Active(); RoundTrip();
        Check(Language.Exists("Mods.Aftertides.Items.RainHarpoon.DisplayName"),"item localizations");
        Log("Pack "+new Item(ItemType<RainHarpoon>()).Name+" • "+Language.GetTextValue("Mods.Aftertides.Harbour.FogStart"));
        Fish(); Market(); CrateDrops(); Visit();
        Keepers(old); Harvest(); Battle(); UseGear();
        RainJump();
        TestContact();
    }
    partial void Keepers(bool old);
    partial void Harvest();
    partial void Battle();
    partial void UseGear();
}
