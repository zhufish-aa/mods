using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.DataStructures;
using Aftertides;
using static Terraria.ModLoader.ModContent;
using T=Terraria.Main;

namespace HarbourCheck;
public sealed partial class Studio
{
    static NPC Guard() => T.npc.FirstOrDefault(n=>n.active && n.ModNPC is SeaWarden);
    static Vector2 AtSurface => new Point(T.spawnTileX,T.spawnTileY-17).ToWorldCoordinates();
    static int CrewCount => T.npc.Count(n=>n.active && n.ModNPC is FleetFoe);
    static void Defeat(NPC n,params int[] goods)
    {
        var initial=goods.Select(Count).ToArray();
        n.lastInteraction=0;
        n.playerInteraction[0]=true;
        n.life=0;
        n.checkDead();
        Check(!n.active,"death "+n.TypeName);
        for(int i=0;i<goods.Length;i++)
            Check(Count(goods[i])>initial[i],"missing "+new Item(goods[i]).Name+" from "+n.TypeName);
    }
    static void Exercise(NPC n,int beats)
    {
        Check(n.active&&n.ModNPC is SeaWarden,"expected guardian");
        int touch=0,slot=0,frames=0;
        bool diagnose=Environment.GetEnvironmentVariable("HARBOUR_DIAGNOSE")==n.ModNPC.Name;
        while(n.ai[0]<beats && frames<1100) {
            float prev=n.ai[1];
            Tick();
            n.ModNPC.AI();
            n.position+=n.velocity;
            if(diagnose && (frames%20==0 || n.ai[1]<prev))
                Log($"Pos {frames,4} {n.ai[0]}/{n.ai[1]} d={n.Center-sailor.Center} lane={new Vector2(n.localAI[0],n.localAI[1])-sailor.Center} solid={Collision.SolidCollision(n.position,n.width,n.height)} sight={Collision.CanHitLine(n.Center,1,1,sailor.Center,1,1)}");
            if(n.ModNPC.CanHitPlayer(sailor,ref slot))touch++;
            Check(n.active && float.IsFinite(n.Center.LengthSquared()),"active "+n.TypeName);
            frames++;
        }
        int shots=T.projectile.Count(q=>q.active && q.ModProjectile is HarbourShot or StrikeLane);
        Check(frames<1100 && (shots>0||touch>0),"attack cycle "+n.TypeName);
        Log(n.TypeName+"  "+beats+" beats, "+frames+" ticks, "+touch+" armed, "+shots+" shots.");
        foreach(var shot in T.ActiveProjectiles)if(shot.ModProjectile is HarbourShot or StrikeLane)shot.active=false;
    }
    partial void Keepers(bool old)
    {
        sailor.inventory[0]=new Item(ItemType<WatchConch>()); sailor.selectedItem=0;
        if(old) {
            sailor.Center = new Point(198,(int)T.worldSurface-46).ToWorldCoordinates();
            Issue("Wreck");Check(Guard()?.ModNPC is VaultClaw,"old coast access");ClearActors();
            sailor.Center=new Point(T.spawnTileX,(int)T.worldSurface+67).ToWorldCoordinates();
            Check(Invoke("Waterway",sailor)?.ToString()=="Spiral","old salt access");
            Log("Legacy keeper access passed.");
        } else {
            var q=Site("Cabin");
            Check(q!=default,"wreck missing");
            var chest=SiteKey("Cabin");
            Invoke("Open",sailor,chest);
            Check(Guard()==null && !(bool)Invoke("Claimed",chest),"distant opening");
            sailor.Center=q.ToWorldCoordinates(67,10);
            int n=Loot<InletCrate>();
            Invoke("Open",sailor,chest);
            Check(Guard()?.ModNPC is VaultClaw && Loot<InletCrate>()==n+1,"captain's lock");
            Invoke("Open",sailor,chest);
            Check(Loot<InletCrate>()==n+1,"duplicate chest request");
            Exercise(Guard(),3); Defeat(Guard(),ItemType<CrabSaddle>(),ItemType<BeachPack>());
            RoundTrip();Invoke("Open",sailor,chest);
            Check(Guard()==null&&Loot<InletCrate>()==n+1,"chest after reload");
            var v=Site("Salt");
            Check(v!=default,"salt cluster missing");
            sailor.Center=v.ToWorldCoordinates(-26,20);
            Check(!WorldGen.gen,"spawn time");
            WorldGen.KillTile(v.X+2,v.Y+1);
            Check((bool)Invoke("Claimed",SiteKey("Salt")),"mining registered");
            Check(Guard()?.ModNPC is CrystalWhelk,"snail awake");
            Exercise(Guard(),2);
            Defeat(Guard(),ItemType<CrystalPick>(),ItemType<SaltPurse>());
            Log("Distant and duplicate chest, reload, actual KillTile and two pre-Hardmode vaults passed.");
        }
        T.hardMode=true;
        sailor.Center=AtSurface;
        bool SpawnGuardian(string kind) => (bool)Invoke("Summon",Key("KeeperKind",kind),sailor,sailor.Center+new Vector2(272,-56));
        void Listen() {
            while(T.GameUpdateCount%90!=0)Tick();
            Invoke("UpdateGuardians");
        }
        if(Cloudbank.Anchor!=default) {
            sailor.Center=Cloudbank.Anchor.ToWorldCoordinates(8,-89);
            T.hardMode=false;
            Listen();Check(Guard()==null,"no pre-hardmode patrol");
            T.hardMode=true;
            Listen();
            Check(Guard()?.ModNPC is BelfrySkiff,"automatic belfry patrol");
            Log("Belfry patrol at "+Cloudbank.Anchor);
        } else Check(SpawnGuardian("Clock"),"fallback belfry spawn");
        Check(!SpawnGuardian("Moray"),"no double boss");
        Exercise(Guard(),3);Defeat(Guard(),ItemType<KiteClasp>(),ItemType<UpwellingCoral>());
        if(DeepReef.Present) {
            var bounds=DeepReef.Extent;
            Point lane=default;
            for(int x=bounds.Left+8;x<bounds.Right-18 && lane==default;x+=2)
            for(int y=bounds.Top+6;y<bounds.Bottom-7;y+=2){
                if(T.tile[x,y].LiquidAmount<180 || DeepReef.ZoneAt(new Point(x,y).ToWorldCoordinates())!=1)continue;
                if(Collision.SolidCollision(new Vector2(x*16-16,y*16-32),19*16,88))continue;
                lane=new Point(x,y);break;
            }
            Check(lane!=default,"natural middle stratum swim lane");
            sailor.Center=lane.ToWorldCoordinates();
            typeof(DeepReef).GetProperty("Upwelling",All).SetValue(null,false);
            sailor.wet=true;
            Listen();Check(Guard()==null,"no moray in dormant reef");
            typeof(DeepReef).GetProperty("Upwelling",All).SetValue(null,true);
            sailor.wet=false;
            Listen();Check(Guard()==null,"skip dry visits");
            sailor.wet=true;
            Listen();
            Check(Guard()?.ModNPC is EstuaryMoray,"moray in upwelling");
            Log("Upwelling encounter at "+lane);
        } else {
            sailor.Center=AtSurface;
            Check(SpawnGuardian("Moray"),"fallback moray spawn");
        }
        Exercise(Guard(),3);Defeat(Guard(),ItemType<QuietMask>(),ItemType<PearlBlank>());
        sailor.wet=false;sailor.Center=AtSurface;
        RoundTrip();ClearActors();
    }

    partial void Harvest()
    {
        if(!DeepReef.Present){Log("No estuary on this seed.");return;}
        NPC.downedPlantBoss=false;
        typeof(DeepReef).GetProperty("Upwelling",All).SetValue(null,true);
        int coral=TileType<CoralSprig>();
        var extent=DeepReef.Extent;
        int stone=(int)Call("DeepReef","Stone",1);
        int veil=(int)Call("DeepReef","Veil",1);
        var empty=new Dictionary<Point,byte>();
        int sites=0;
        for(int x=extent.Left;x<extent.Right;x++)
        for(int y=extent.Top+2;y<extent.Bottom-1;y++) {
            Tile bed=T.tile[x,y+1];
            if(!bed.HasUnactuatedTile||bed.TileType!=stone)continue;
            for(int n=0;n<3;n++) {
                Tile cell=T.tile[x,y-n];
                if(cell.HasTile||cell.WallType!=veil)break;
                if(n==0)sites++;
                empty[new Point(x,y-n)]=cell.LiquidAmount;
            }
        }
        IEnumerable<Point> Stems(){
            for(int x=extent.Left;x<extent.Right;x++)
            for(int y=extent.Top;y<extent.Bottom;y++) {
                var tile=T.tile[x,y];
                if(tile.HasTile&&tile.TileType==coral)yield return new Point(x,y);
            }
        }
        Invoke("GrowCoral");Check(!Stems().Any(),"early coral");
        NPC.downedPlantBoss=true;
        for(int i=0;i<extent.Width/4+2;i++){
            Invoke("GrowCoral");
            if(i!=extent.Width/8)continue;
            var progress=(int)Value("growthX");
            int partialCount=Stems().Count();
            Check(progress>0&&progress<extent.Width,"partial growth");
            RoundTrip();
            Check(progress==(int)Value("growthX")&&partialCount==(int)Value("newCoral"),"resuming harvest");
        }
        var cells=Stems().ToHashSet();
        Point tall=default;
        int beds=0;
        foreach(var point in cells){
            var cell=T.tile[point.X,point.Y];
            Check(empty.TryGetValue(point,out byte water)&&cell.LiquidAmount==water&&cell.WallType==veil,
                "coral displaced water or a building");
            if(cells.Contains(point+new Point(0,-1)))continue;
            beds++;
            int height=1;
            while(cells.Contains(point+new Point(0,height)))height++;
            if(height==3)tall=point;
            Check(height<=3 && T.tile[point.X,point.Y+height].TileType==stone,"anchored stem");
        }
        Log($"Coral crystals in upwelling = {cells.Count}, occupied {beds}/{sites} natural ledges.");
        // A large world's estuary has several times as many ledges. Test
        // ecological density and protected cells, not a fixed small-world cap.
        Check(beds>=8&&beds<sites*.18f&&((bool)Value("grown")),"crystal growth");
        RoundTrip();Invoke("GrowCoral");
        Check(cells.SetEquals(Stems()),"crop replay");
        Check(tall!=default,"tall crop");
        var sprig=GetInstance<CoralSprig>();
        Check(sprig.MinPick==200&&!sprig.CanExplode(tall.X,tall.Y),"harvest restrictions");
        void Frame(int row,int expectedHeight,int offset){
            int x=tall.X,y=tall.Y+row;
            Tile cell=T.tile[x,y];
            int w=16,h=16,dy=0;
            short u=cell.TileFrameX,v=cell.TileFrameY;
            sprig.SetDrawPositions(x,y,ref w,ref dy,ref h,ref u,ref v);
            Check(cell.HasTile&&cell.TileType==coral&&u/54==expectedHeight-1&&v==offset*18,"connected crown");
        }
        Frame(0,3,0);Frame(1,3,1);Frame(2,3,2);
        int before=Loot<UpwellingCoral>();
        WorldGen.KillTile(tall.X,tall.Y);
        Check(Loot<UpwellingCoral>()==before+1,"one crystal per cell");
        Frame(1,2,0);Frame(2,2,1);
        RoundTrip();Invoke("GrowCoral");
        Check(Stems().Count()==cells.Count-1,"no re-harvest after save");
        Log("Conserved liquid, mid-growth restart, pick tier, real harvest and recut crown passed.");
    }

    partial void Battle()
    {
        void Step(){
            Tick(); Invoke("UpdateFleet",false,false,false);
        }
        T.hardMode=NPC.downedBoss1=NPC.downedPlantBoss=false;
        T.dayTime=true;sailor.Center=AtSurface;
        bool Start(string kind)=>(bool)Invoke("StartFleet",Key("Watch",kind),sailor);
        Check(!Start("Fog")&&!Start("Rain")&&!Start("Lights"),"premature events");
        NPC.downedBoss1=true;
        foreach(var season in new[]{"Fog","Rain","Lights"}) {
            if(season=="Rain")T.hardMode=true;
            if(season=="Lights"){
                NPC.downedPlantBoss=true;
                Check(!Start("Lights"),"daytime fleet");
                T.dayTime=false;
            }
            Check(Start(season) && !Start(season),"once "+season);
            for(int t=0;t<175;t++)Step();
            Check(CrewCount>0,"spawn "+season);
            if(season=="Fog"){
                var box=Spawn<DriftParcel>(sailor.Center);box.ai[0]=519;
                Issue("Sign",box.whoAmI,518);Check(box.active,"wrong parcel seal");
                Issue("Sign",box.whoAmI,519);
                Check(!box.active&&(int)Value("Points")==6,"parcel");
                Issue("Sign",box.whoAmI,519);Check((int)Value("Points")==6,"replayed parcel");
            }
            T.invasionType=1;
            for(int i=0;i<30;i++)Step();
            int time=(int)Value("Remaining");
            for(int i=0;i<90;i++)Step();
            Check((bool)Value("Paused") && (int)Value("Remaining")==time,"interruption");
            T.invasionType=0;
            for(int i=0;i<32;i++)Step();
            Check(!(bool)Value("Paused"),"resume");
            if(season=="Rain"){
                float normal=sailor.gravity=.4f;
                sailor.maxFallSpeed=10;sailor.controlDown=sailor.wet=false;
                Hands.PostUpdateEquips();
                Check(sailor.gravity<normal && sailor.maxFallSpeed<10,"air buoyancy");
                sailor.gravity=normal;sailor.controlDown=true;Hands.PostUpdateEquips();
                Check(sailor.gravity==normal,"dive override");
                sailor.controlDown=false;
            }
            int kills=0;
            var types=new HashSet<string>();
            int timeout=0;
            while(!(bool)Value("Final") && timeout++<11000) {
                Step();
                foreach(var n in T.ActiveNPCs) {
                    if(n.ModNPC is not FleetFoe)continue;
                    types.Add(n.ModNPC.Name);
                    n.ModNPC.AI();
                    if(!n.active)continue;
                    Defeat(n);kills++;
                }
            }
            Check((bool)Value("Final") && (int)Value("Wave")== (season=="Lights" ? 3:1),"waves "+season);
            RoundTrip();
            for(int t=0;t<205;t++) Step();
            var guard=Guard();
            Check(guard!=null,"commander "+season);
            Log($"Watch {season}, {kills} defeated, {timeout} ticks. "+string.Join("/",types));
            int injury=guard.life-=guard.lifeMax/2;
            // Two players stand on opposite sides of the depth boundary.
            var second=T.player[1]=new Player{whoAmI=1,active=true,dead=false,name="Below"};
            second.Center=guard.Center;
            second.position.Y=(float)(T.worldSurface+30)*16;
            Check((bool)Invoke("Target",guard,true) && guard.target==0,"subterranean target");
            second.active=false;
            T.invasionType=1;
            for(int t=0;t<30;t++)Step();
            guard.ModNPC.AI();
            Check(!guard.active,"commander moves aside");
            RoundTrip();
            T.invasionType=0;
            for(int t=0;t<115;t++)Step();
            guard=Guard();
            Check(guard!=null && guard.life==injury,"half-health restore");
            Exercise(guard,3);
            int[] rewards=season switch{
                "Fog"=>new[]{ItemType<TideLine>(),ItemType<GlowJar>(),ItemType<ReefRod>(),ItemType<TideFloat>()},
                "Rain"=>new[]{ItemType<SailingWing>(),ItemType<RainHarpoon>()},
                _=>new[]{ItemType<LegionCannon>(),ItemType<GhostDinghy>()}
            };
            Defeat(guard,rewards);
            Check(Value("Season").ToString()=="Calm","resolved "+season);
            ClearActors();
        }
        Check(Start("Lights"),"manual replay");
        T.dayTime=true;Step();Check(Value("Season").ToString()=="Calm","dawn retreat");
        Log("Three event controllers with interruptions, real NPC drops, boss reload, dawn and buoyancy passed.");
    }
}
