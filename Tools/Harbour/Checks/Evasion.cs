// Resolve real hostile contacts while controlling a remote player with
// ordinary jump, left and right inputs. No position writes once a run starts.
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Aftertides;
using T=Terraria.Main;

namespace HarbourCheck;

public sealed partial class Studio
{
    // One platform in the same world as the arena recordings. Reserve
    // enough run-up for Terraria to reach its normal unbuffed top speed.
    void Flat()
    {
        Active();
        T.myPlayer=0;
        var at=AtSurface.ToTileCoordinates();
        for(int i=at.X-85;i<=at.X+85;i++)
            for(int j=at.Y-50;j<=at.Y+30;j++)T.tile[i,j].ClearEverything();
        SetPier();
    }

    Point? pool;
    void NaturalPool()
    {
        T.hardMode=NPC.downedPlantBoss=true;
        typeof(DeepReef).GetProperty("Upwelling",All).SetValue(null,true);
        var zone=DeepReef.Extent;
        // A clear centre and navigable water above and below the initial
        // position. The camera stays put. No blocks or liquids are added.
        int best=0;
        for(int x=zone.Left+23;x<zone.Right-23;x+=2)
        for(int y=zone.Top+12;y<zone.Bottom-12;y+=2) {
            var p=new Point(x,y);
            if(T.tile[x,y].LiquidAmount<196 || DeepReef.ZoneAt(p.ToWorldCoordinates())!=1)continue;
            if(Collision.SolidCollision(p.ToWorldCoordinates()-new Vector2(145,48),392,96))continue;
            int count=0;
            for(int dx=-22;dx<=22;dx++)
            for(int dy=-11;dy<=11;dy++) {
                var tile=T.tile[x+dx,y+dy];
                if(tile.LiquidAmount>=184&&!tile.HasTile)
                    count+=Math.Abs(dx)<9&&Math.Abs(dy)<8?4:1;
            }
            if(count>best){pool=p;best=count;}
        }
        Check(pool.HasValue,"natural diving route");
        Log($"Swimming channel {pool}, score {best}");
    }

    NPC Duel(int id,bool half)
    {
        ClearActors();
        bool rain=id==13,night=id==14;
        Set("Season",Key("Watch",rain?"Rain":night?"Lights":"Calm"));
        Set("Wave",night?3:1);
        Set("Points",(int)Value("Goal"));
        Set("Remaining",13680);
        Set("Paused",false);
        T.dayTime=!night;
        // Reset run acceleration, grapple, immunity, cooldowns and buffs.
        sailor=T.player[0]=new Player{whoAmI=0,active=true,dead=false,gravDir=1,
            direction=1,name="Tack",ConsumedLifeCrystals=15,ConsumedLifeFruit=20,statLife=500,statLifeMax=500,statLifeMax2=500};
        sailor.grappling[0]=-1;
        sailor.Bottom=new Vector2(anchor*16+8,pier*16);
        displayPlatform=false;
        T.screenPosition=new Vector2(anchor*16-470,pier*16-(id is 14 or 15?457:393));
        if(id==17 && pool is Point water) {
            sailor.Center=water.ToWorldCoordinates();
            sailor.wet=true;
            sailor.armor[3]=new Item(ItemID.Flipper);
            T.screenPosition=water.ToWorldCoordinates(0,0)-new Vector2(W/2,H/2);
        }
        var p=sailor.Center;
        NPC n=id switch {
            13=>Spawn<Sailbreak>(p+new Vector2(386,-168)),
            14=>Spawn<ShorelessCaptain>(p+new Vector2(385,-119)),
            15=>Spawn<BelfrySkiff>(p+new Vector2(370,-168)),
            17=>Spawn<EstuaryMoray>(p+(pool.HasValue?new Vector2(181,0):new Vector2(372,-73))),
            _=>throw new ArgumentException()
        };
        if(half)n.life=n.lifeMax*2/5;
        return n;
    }

    static void Keys(int move,bool jump)
    {
        sailor.controlLeft=move<0;
        sailor.controlRight=move>0;
        sailor.controlJump=jump;
    }
    static readonly int[] order={13,14,15,17};
    static int Duration(int id)=>id switch {13=>480,14=>451,15=>362,_=>388};

    // Alternate between port and starboard, with the specified jump
    // cadence. Inputs are fixed at the beginning of the take. No steering
    // off hidden attack state, scripted hits, teleportation or invincibility.
    readonly record struct Route(int Step,int Turn,int Phase,int Start,int Span) {
        internal void Input(int tick) {
            int pos=(tick+Phase)%Turn;
            Keys(pos<Turn/2?-1:1, (tick+Start)%Step<Span);
        }
    }

    // Reproduce fixed input, not a replay of positions. This also catches
    // a change that makes the old safe gap miss by even one tile or tick.
    static Route Controls(int id) => id switch {
        13=>new(60,154,38,16,19),
        14=>new(59,136,102,35,17),
        15=>new(81,148,111,63,13),
        17=>new(62,156,39,40,23),
        _=>throw new ArgumentException()
    };
    bool onFoot;
    void Footwork()
    {
        T.autoSave=false;
        SetPier();
        onFoot=true;
        int index=0;
        foreach(int id in order){
            string key="w"+(23+index++);
            if(!Take(key))continue;
            if(id==17)NaturalPool();
            var n=Duel(id,true);
            var route=Controls(id);
            var here=sailor.Center;
            float distance=0;
            int wet=0;
            int setting=id is 13 or 15?1:id==14?2:0;
            var steps=new HashSet<int>();
            Clip(key,Duration(id),tick=>{
                route.Input(tick);
                AdvanceCast(true);
                Check(n.active && sailor.statLife==500 && !sailor.immune,"unexpected hit "+key+" at "+tick);
                steps.Add(sailor.legFrame.Y);
                distance+=Vector2.Distance(here,sailor.Center);
                here=sailor.Center;
                if(sailor.wet)wet++;
                if(id==17)View(tick,0,()=>Room(pool.Value,false,tick),false);
                else View(tick,setting,()=>{DrawPier(setting);Avatar();DrawActors(tick);});
            });
            Check(steps.Count>1 && distance>434 && n.ai[0]>=2.5f,"motion coverage "+key);
            Check(id!=17 || wet==Duration(id),"underwater route");
            Log($"Dodged {key} {n.ai[0]} phases, {distance:F1}px, {steps.Count} player poses. Submerged={wet}.");
        }
        ClearActors();
        onFoot=false;
    }

    void FindRoute(int id)
    {
        int best=-1,success=0;
        int count=0;
        var random=new Random(617+id);
        for(int attempt=0;attempt<(id==14 ? 1024 : 224);attempt++) {
            var n=Duel(id,true);
            PrepareTarget();
            int step=random.Next(52,92),turn=random.Next(101,190)/2*2;
            var route=new Route(step,turn,turn/4+(random.Next(2)*turn/2),random.Next(step),random.Next(13,30));
            int tick=0,waterTicks=0;
            float path=0;
            var here=sailor.Center;
            for(;tick<Duration(id);tick++) {
                route.Input(tick);
                AdvanceCast(true);
                Bounds();
                count++;
                if(sailor.wet)waterTicks++;
                path+=Vector2.Distance(here,sailor.Center);
                here=sailor.Center;
                Check(sailor.statLifeMax2==500&&!sailor.dead,"standard life");
                if(hurt.Count>0 || Math.Abs(sailor.Center.X-T.screenPosition.X-478)>232 ||
                    Math.Abs(sailor.Center.Y-T.screenPosition.Y-270)>221)break;
            }
            if(tick==Duration(id) && (n.ai[0]<2.5f || pool.HasValue && (waterTicks<220 || path<424)))tick--;
            if(tick>best || tick==Duration(id)){
                best=tick;
                Log($"Route {id} t={tick} {route} beats={n.ai[0]} attempt={attempt} total={count} submerged={waterTicks} travelled={path:F0}");
            }
            marks.Clear();hurt.Clear();
            if(tick==Duration(id)&&++success>=2)break;
        }
        ClearActors();
    }

    void Evasion()
    {
        T.autoSave=false;
        Flat();
        if(Environment.GetEnvironmentVariable("HARBOUR_DRILL")=="1") {
            if(Environment.GetEnvironmentVariable("HARBOUR_SWIM")=="1"){
                NaturalPool();FindRoute(17);
            }else foreach(int id in order)FindRoute(id);
            return;
        }
        foreach(int id in order)foreach(bool half in new[]{false,true}) {
            for(int run=0;run<3;run++){
                var n=Duel(id,half);
                PrepareTarget();
                float start=sailor.Center.X,foot=sailor.Bottom.Y,high=0,away=0;
                var lanes=new HashSet<string>();
                int window=0;
                for(int t=0;t<Duration(id);t++) {
                    int stride=t%156;
                    int sign=stride<39||stride>=117?-1:1;
                    bool jump=run>0 && ((t+run*23)%69<23);
                    Keys(run!=2?0:sign,jump);
                    if(sailor.statLife<144)sailor.statLife=500; // protect subsequent measurements from lethal damage
                    Check(sailor.statLifeMax2==500,"life crystals and fruit");
                    float before=n.ai[1];
                    AdvanceCast(true);
                    if(run==0&&n.ai[1]>0&&n.ai[1]<before&&t<190)
                        Log($"Delay {t} {n.ai[0]}/{n.ai[1]} at={n.Center} to={new Vector2(n.ai[2],n.ai[3])} delta={n.Center-new Vector2(n.ai[2],n.ai[3])} solid={Collision.SolidCollision(n.position,n.width,n.height)} sight={Collision.CanHitLine(n.Center,1,1,sailor.Center,1,1)}");
                    Bounds();
                    if (sailor.immune)window++;
                    away=Math.Max(away,Math.Abs(start-sailor.Center.X));
                    high=Math.Max(high,foot-sailor.Bottom.Y);
                    foreach(var q in T.ActiveProjectiles)
                        if(q.ModProjectile is StrikeLane h)lanes.Add(q.ai[0].ToString());
                    Check(n.active && !sailor.dead && !sailor.ghost,"actor left duel "+id);
                }
                string strikes=string.Join(",",hurt.Select(r=>r[0]+"-"+r[2]));
                Log($"Arena w{id} half={half} run={run} beats={n.ai[0]} apex={high:F0} away={away:F0} lanes={string.Join(",",lanes)} immune={window} hits={strikes}");
                Check(n.ai[0]>=2,"attack loop stuck");
                if(run==2)Check(away>=51,"unassisted change of direction");
                if(run>0)Check(high>=86,"ordinary jump arc");
                marks.Clear();hurt.Clear();
            }
        }
        ClearActors();
    }
}
