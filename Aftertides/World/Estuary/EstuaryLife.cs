using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.Creative;
using Terraria.ID;
using Terraria.ModLoader;
using static Aftertides.EstuaryMap;

namespace Aftertides;

// Native spawn rolls bring in roaming predators. In small sealed pools a roll
// outside the safe spawn rectangle may NEVER touch the current water body.
// There the first disturbance at a real site can wake one existing territory.
// It is an edge-trigger, not a timer that keeps creating enemies while AFK.
public sealed partial class EstuaryLife : ModSystem
{
    static partial void ForgetWhistle();
    static readonly Dictionary<Point,uint> Rest = new(),Watch = new();
    static readonly Point[] Entered = new Point[Main.maxPlayers];
    static readonly bool[] Startled = new bool[Main.maxPlayers];
    static readonly Dictionary<Point,uint> Search = new();
    static readonly List<Point> Stale = new();
    static void Prune(Dictionary<Point,uint> table)
    {
        Stale.Clear();
        foreach(var e in table)if(unchecked(Main.GameUpdateCount-e.Value)>4200)Stale.Add(e.Key);
        foreach(var p in Stale)table.Remove(p);
        Stale.Clear();
    }
    public override void ClearWorld()
    {
        Rest.Clear(); Watch.Clear(); Search.Clear(); Array.Clear(Entered); Array.Clear(Startled);
        EstuaryLight.Reset();ForgetWhistle();
    }
    internal static bool Host => Main.netMode!=NetmodeID.MultiplayerClient;
    internal static bool SafeTime => !Crossing.Running && !Atlas.Busy() && !Main.pumpkinMoon &&
         !Main.snowMoon && Main.invasionType<=0;
    static bool Before(Dictionary<Point,uint> clock,Point p,int ticks) =>
        clock.TryGetValue(p,out uint time) && unchecked(Main.GameUpdateCount-time)<ticks;
    internal static void RestHere(Point p) => Rest[p]=Main.GameUpdateCount;
    internal static bool Nearby(int type,Vector2 p,float radius)
    {
        foreach(var n in Main.ActiveNPCs)
            if(n.type==type && Vector2.DistanceSquared(p,n.Center)<=radius*radius)return true;
        return false;
    }
    internal static bool Protected(Vector2 p,int band)
    {
        foreach(var n in Main.ActiveNPCs)
            if(n.ModNPC is EstuaryGuest g && g.Band==band && g.Keeps(p))return true;
        return false;
    }
    internal static bool JourneyQuiet(Player p) => Main.GameModeInfo.IsJourneyMode &&
        CreativePowerManager.Instance.GetPower<CreativePowers.SpawnRateSliderPerPlayerPower>().GetShouldDisableSpawnsFor(p.whoAmI);
    static void Sync(NPC n)
    {
        n.netUpdate=true;
        if(Main.netMode==NetmodeID.Server)NetMessage.SendData(MessageID.SyncNPC,-1,-1,null,n.whoAmI);
    }
    static bool Fill(Point site,int band,int player)
    {
        if(Before(Rest,site,2100)||Before(Search,site,120))return false;
        if(!DeepReef.Extent.Contains(site))
        {
            foreach(var prior in Rest)
            {
                int dx=prior.Key.X-site.X,dy=prior.Key.Y-site.Y;
                if(dx*dx+dy*dy<22*22&&unchecked(Main.GameUpdateCount-prior.Value)<2100)return false;
            }
        }
        var v=DeepReef.World(site);
        int count=0;
        foreach(var n in Main.ActiveNPCs)
        {
            if(n.ModNPC is not EstuaryGuest g)continue;
            if(g.Site==site || g.Band==band && Vector2.DistanceSquared(v,g.Home)<16*16*22*22)return false;
            count++;
        }
        if(count>=10)return false;
        Search[site]=Main.GameUpdateCount;
        if(!Route(site,band,out var roadmap))return false;
        var first=band==2?roadmap[0]:roadmap[^1];
        int id=NPC.NewNPC(new EntitySource_WorldEvent(),(int)first.X,(int)first.Y+11,
            Resident(band),1,0,0,site.X,site.Y,player);
        if((uint)id>=Main.maxNPCs)return false;
        var animal=Main.npc[id];
        if(animal.ModNPC is not EstuaryGuest guest)return false;
        guest.Settle(roadmap);
        Sync(animal);return true;
    }
    static bool Noise(Player p,int band) => band switch {
        0 => Math.Abs(p.velocity.X)>2.35f || p.velocity.Y>4.6f,
        1 => Wet(p.Center) && HushDart.Hears(p),
        _ => p.itemAnimation>0 || Math.Abs(p.velocity.X)>3.65f
    };
    static bool Rouse(Player p,Point site,int band)
    {
        if(p.townNPCs>1f || p.nearbyActiveNPCs>=5 || JourneyQuiet(p) || p.invis ||
            p.HasBuff(BuffID.Calm) || Before(Watch,site,3600) || Nearby(Hunter(band),p.Center,780))return false;
        // Reserve a visible but safe stretch beyond close melee. The first
        // deliberate motion is always preceded by its full warning.
        int type=Hunter(band);
        int direction=(site.X^site.Y)%2==0?1:-1;
        Point origin=p.Center.ToTileCoordinates();
        for(int range=19;range>=10;range-=3)
        for(int side=1;side>=-1;side-=2)
        for(int j=0;j<=12;j++)
        {
            int x=origin.X+range*direction*side, y=origin.Y+(j%2==0?j/2:-j/2-1);
            Vector2 spot=DeepReef.World(new Point(x,y));
            if(!Clear(spot,40,32,band==1)||DeepReef.AtTile(x,y)!=band||!See(spot,p.Center))continue;
            if(band==0&&!HookMantis.Ceiling(spot,out _))continue;
            if(band==1 && !Pass(spot,p.Center,4,4,true))continue;
            bool occupied=false;
            foreach(var other in Main.ActivePlayers)
                if(Awake(other)&&Vector2.DistanceSquared(other.Center,spot)<150*150){occupied=true;break;}
            if(occupied)continue;
            int index=NPC.NewNPC(new EntitySource_WorldEvent(),(int)spot.X,(int)spot.Y+14,type,1,0,0,0,0,p.whoAmI);
            if((uint)index>=Main.maxNPCs)return false;
            var n=Main.npc[index];n.Center=spot;
            Sync(n);Watch[site]=Main.GameUpdateCount;return true;
        }
        return false;
    }

    // Old worlds can host neutral guides too. A built bed never triggers a
    // forced predator ambush or a terrain write, including in a town.
    public override void PostUpdateNPCs()
    {
        if(!Host||Main.gameMenu||Main.GameUpdateCount%23!=0 || !SafeTime)return;
        if(Main.GameUpdateCount%(23*139)==0){Prune(Rest);Prune(Search);Prune(Watch);}
        foreach(var p in Main.ActivePlayers)
        {
            int i=p.whoAmI;
            if((uint)i>=Main.maxPlayers)continue;
            int band=Awake(p)?DeepReef.ZoneAt(p.Center):-1;
            if(band<0 || !DeepReef.Trail(p.Center,band,out Vector2 center) ||
                Vector2.DistanceSquared(p.Center,center)>16*16*35*35)
            {
                Entered[i]=default;Startled[i]=false;
                if(band>=0 && !DeepReef.Extent.Contains(p.Center.ToTileCoordinates()) &&
                    !Nearby(Resident(band),p.Center,350) && GardenSite(p.Center.ToTileCoordinates(),band,out var built))
                    Fill(built,band,i);
                continue;
            }
            var site=center.ToTileCoordinates();
            if(Entered[i]!=site) { Entered[i]=site;Startled[i]=false; }
            Fill(site,band,i);
            if(!Startled[i] && Noise(p,band))
            {
                Startled[i]=true;
                Rouse(p,site,band);
            }
        }
    }
}
