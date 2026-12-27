using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Localization;
using Aftertides;
using static Terraria.ModLoader.ModContent;
using T=Terraria.Main;

namespace HarbourCheck;
public sealed partial class Studio
{
    static void CrateDrops()
    {
        ClearActors();
        foreach (var i in T.item) if (i!=null) i.active=false;
        for(int stage=0;stage<4;stage++) {
            int key=(int)Call("Fisheries","Crate",stage);
            var item=new Item(key);
            int ore=(int)Call("Atlas","Material",stage),spool=(int)Call("Soundings","Spool",stage);
            int before=Count(ore), thread=Count(spool), extra=Loot<UpwellingCoral>();
            T.hardMode=stage>0;
            NPC.downedPlantBoss=stage>=2;
            NPC.downedMoonlord=stage>=2;
            Mark(0);
            int Warrants()=>T.item.Where(i=>i.active&&i.ModItem is Warrant).Sum(i=>i.stack);
            int oldSeals=Warrants();
            sailor.OpenFishingCrate(key);
            item.ModItem.RightClick(sailor);
            Check(Count(ore)-before is >=5 and <=10 && Count(spool)-thread is 1 or 2,"crate solver "+stage);
            Check(Warrants()==oldSeals,"no first warrant from crates "+stage);
            if(stage==1) Check(Loot<UpwellingCoral>()==extra,"early hardmode coral locked");
            Mark(1u<<(5*stage));
            if(stage==1)NPC.downedPlantBoss=true;
            item.ModItem.RightClick(sailor);
            Check(Count(Heritage.Seal(stage*5)) is 1 or 2,"cleared seal "+stage);
            if(stage==1)Check(Loot<UpwellingCoral>()>extra,"reef crate after Plantera");
        }
        T.hardMode=NPC.downedPlantBoss=NPC.downedMoonlord=false;
        Mark(0);
        Check((bool)Value("CanMoveIn"),"cartographer via crate");
        var newRecipes=Enumerable.Range(0,Recipe.numRecipes).Select(i=>T.recipe[i])
            .Where(a=>a.createItem.ModItem is SeaDraught or SalvagedBlock).ToArray();
        Check(newRecipes.Where(r=>r.createItem.ModItem is SeaDraught).Select(r=>r.createItem.type).Distinct().Count()==6,
            "recipes for all draughts");
        Check(newRecipes.Count(r=>r.createItem.ModItem is SalvagedBlock)==4,"renewable building materials");
        Log("Real item drop resolver, four grades of crates, all potions, renewable blocks passed.");
        foreach(var i in T.item)if(i!=null)i.active=false;
    }

    static void Visit()
    {
        T.dayTime=true;
        T.time=28000;
        ClearActors();
        Set("arrived",false); Set("missed",2);
        while(T.GameUpdateCount%60!=0)Tick();
        Invoke("UpdateMail",true,false);
        int visitor=NPC.FindFirstNPC(NPCType<PostSkipper>());
        Check(visitor>=0,"third-day delivery guarantee");
        var at=(Point)Value("MailAt");
        Check(at!=default&&(int)Value("Lot")<4,"delivery route and early stock");
        string route="Mods.Aftertides.Harbour."+Invoke("Berth",at);
        Check(Language.Exists(route) && Language.GetTextValue(route)!=route,"localised berth "+route);
        Log("Arrival: "+Language.GetTextValue(route));
        var n=T.npc[visitor];
        n.ModNPC.AI();
        Check(n.active && Vector2.Distance(n.Bottom,at.ToWorldCoordinates(8,0))<40,"skipper at port");
        RoundTrip();
        Invoke("UpdateMail",false,false);
        Check(T.npc.Count(f=>f.active&&f.ModNPC is PostSkipper)==1,"no second boat after load");
        T.dayTime=false; Invoke("UpdateMail",false,true);
        n.ModNPC.AI();
        Check(!n.active && (Point)Value("MailAt")==default,"departs at dusk");
        T.dayTime=true;
        Log("Missed calls, safe arrival at "+at+", stock, restart and departure passed.");
    }
}
