using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.Map;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Aftertides;
using T=Terraria.Main;

namespace SoundingLab;

public sealed partial class Probe
{
    // Test invocation only inside the existing locked Run() fixture.
    // No saves, no sockets, no Steam client. Each named stop is an explicit
    // positioning fixture, not a claim of walking from spawn to the shore.
    void FieldGear(string block)
    {
        Check(block is "coast" or "craft" or "deep" or "all" or "maps" or "inventory" or "wade","unknown field gear fixture");
        Check(T.dedServ && T.netMode==NetmodeID.Server && ReefFixtureReady() && DeepReef.Present &&
            !DeepReef.Upwelling && !DeepReef.Chorus && !T.hardMode && !NPC.downedMoonlord &&
            actor==T.player[0] && actor.active && actor.whoAmI==0 && actor.HeldItem.ModItem is TideAtlas &&
            !LocalHands.Rig && PassageWitness.Live==null && !T.gameMenu && device!=null && font!=null,
            "pristine named isolated reef fixture, real starter, qa-image and qa-font only");
        var sys=ModContent.GetInstance<DeepReef>();
        var before=JipBytes(sys.NetSend);
        int owner=T.myPlayer,mx=T.mouseX,my=T.mouseY,tx=Player.tileTargetX,ty=Player.tileTargetY;
        int ww=T.screenWidth,hh=T.screenHeight;
        bool day=T.dayTime,hard=T.hardMode,moon=NPC.downedMoonlord;
        double clock=T.time;
        var inv=T.item;
        var start=actor;
        var cam=T.screenPosition;
        var view=T.GameViewMatrix;
        var loose=T.mouseItem;
        var priorClock=T.GameUpdateCount;
        try
        {
            T.GameViewMatrix=new Terraria.Graphics.SpriteViewMatrix(device);T.screenWidth=W;T.screenHeight=H;
            T.myPlayer=255;
            for(int i=0;i<T.combatText.Length;i++)T.combatText[i]??=new CombatText();
            Terraria.GameContent.FontAssets.CombatText=new[]{Supply(font),Supply(font)};
            T.item=Enumerable.Range(0,inv.Length).Select(i=>new Item{whoAmI=i}).ToArray();
            T.mouseItem=new Item();
            actor=T.player[0]=new Player{whoAmI=0,name="Tern",active=true,dead=false,ghost=false,direction=1};
            actor.statLife=actor.statLifeMax=actor.statLifeMax2=100;
            actor.inventory[0]=actor.GetModPlayer<Navigator>().AddStartingItems(false).Single();
            Check(actor.inventory[0].ModItem is TideAtlas,"new player Atlas for beach");
            actor.Bottom=new Vector2(T.spawnTileX*16+8,T.spawnTileY*16);
            Write($"KIT-START {T.worldName} block={block} pristine=true surface={T.worldSurface} hand={actor.inventory[0].Name} " +
                "positionFixtures=true playerUpdates=server pickup=GrabItems noSockets=true noSave=true");
            new Trek(this,"gear").ExerciseGear(block);
        }
        finally
        {
            T.hardMode=hard;NPC.downedMoonlord=moon;T.dayTime=day;T.time=clock;T.item=inv;
            actor=T.player[0]=start;T.mouseItem=loose;
            T.dedServ=true;T.netMode=NetmodeID.Server;T.myPlayer=owner;T.screenPosition=cam;
            T.mouseX=mx;T.mouseY=my;Player.tileTargetX=tx;Player.tileTargetY=ty;
            T.GameViewMatrix=view;T.screenWidth=ww;T.screenHeight=hh;
            ModContent.GetInstance<StrandLedger>().ClearWorld();
            if(!before.SequenceEqual(JipBytes(sys.NetSend)))JipRead(before,sys.NetReceive,"restore survey");
            AdvanceClock((int)priorClock);
        }
        Check(ReefFixtureReady() && !DeepReef.Chorus && !DeepReef.Upwelling &&
           before.SequenceEqual(JipBytes(sys.NetSend)),"original survey restored");
        Write($"KIT-RESTORED {block} world={T.worldName} survey=identical save=none");
    }

    sealed partial class Trek
    {
        const BindingFlags GearInstance=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
        FieldJournal Gear=>actor.GetModPlayer<FieldJournal>();
        int Meter(string n)=>(int)typeof(FieldJournal).GetField(n,GearInstance)!.GetValue(Gear)!;
        bool Switch(string n)=>(bool)typeof(FieldJournal).GetField(n,GearInstance)!.GetValue(Gear)!;
        int[] tide;
        int[] tools;
        int gearPictures,gearDrops;
        int HeldAt(int id)=>Array.FindIndex(actor.inventory.Take(50).ToArray(),d=>d.type==id && d.stack>0);
        void Select(int id)
        {
            int i=HeldAt(id);
            Check(i>=0,$"no selectable item {Lang.GetItemNameValue(id)}");
            if(i>=10){(actor.inventory[8],actor.inventory[i])=(actor.inventory[i],actor.inventory[8]);i=8;}
            actor.selectedItem=i;
        }
        void Don(int id,int place)
        {
            int from=HeldAt(id);
            Check(from>=0,$"cannot wear {id}");
            (actor.armor[place],actor.inventory[from])=(actor.inventory[from],actor.armor[place]);
        }
        void Store(int place)
        {
            int free=Array.FindIndex(actor.inventory,10,40,it=>it.IsAir);
            Check(free>=10,"room to take accessory off");
            (actor.armor[place],actor.inventory[free])=(actor.inventory[free],actor.armor[place]);
        }
        void Provision(int id,int amount)
        {
            int from=Array.FindIndex(actor.inventory,10,40,it=>it.IsAir);
            Check(from>=10,"space for explicit station supplies");actor.inventory[from]=new Item(id,amount);
        }
        void Pose(Vector2 spot,string name)
        {
            Check(WorldGen.InWorld((int)(spot.X/16),(int)(spot.Y/16),30) &&
                !Collision.SolidCollision(spot-new Vector2(10,21),20,42),$"invalid kit fixture {name} {spot/16}");
            previousHigh=null; // each fixture starts a fresh fall ledger; starts are not gameplay ticks
            actor.pulley=false;actor.velocity=Vector2.Zero;actor.Center=spot;
            actor.fallStart=actor.fallStart2=(int)(actor.position.Y/16);
            actor.controlLeft=actor.controlRight=actor.controlUp=actor.controlDown=actor.controlJump=actor.controlUseItem=false;
            actor.jump=0;actor.releaseJump=true;
            T.screenPosition=spot-new Vector2(W/2,H/2);
            Write($"KIT-STOP t={tick} {name} centre={spot/16} genuineTerrain=true controlledStart=true");
        }
        void KitShot(string title)
        {
            if(Environment.GetEnvironmentVariable("AFTERTIDES_GEAR_SHOTS")!="1")return;
            host.FieldFrame($"Kit_{T.worldName}_{title}_{tick:000000}",-1,-4,actor.Center,actor);
            gearPictures++;
        }
        // Motion samples never advance the clock or ask the item to play a
        // canned clip. Each is captured exactly once, from a completed update.
        readonly bool motion=Environment.GetEnvironmentVariable("AFTERTIDES_GEAR_SHOTS")=="2";
        readonly Dictionary<string,int> shotLast=new();
        void ObserveKit(string action,int limit)
        {
            if(!motion || gearPictures>=210)return;
            shotLast.TryGetValue(action,out var count);
            if(count>=limit)return;
            Check(T.GameUpdateCount==(ulong)tick,"animation shares the physics clock");
            shotLast[action]=count+1;
            Vector2 V(string part)=>(Vector2)typeof(FieldJournal).GetField(part,GearInstance)!.GetValue(Gear)!;
            Write($"KIT-MOTION action={action} sample={count} tick={tick} at={actor.Center} " +
                $"hand={actor.itemLocation} lamp={V("Eye")} nose={V("Fish")} lit={Switch("Lit")} " +
                $"beat={Meter("Beat")} wall={Meter("Grip")} kick={Meter("KickAge")} " +
                $"breath={actor.breath} gas={Meter("Air")} puff={Meter("BubbleAge")} crest={Meter("SurfAge")} " +
                $"ember={Meter("Ember")} note={Meter("SealAge")} mark={Meter("Witnessed")}");
            host.FieldFrame($"Kit_{T.worldName}_flow{action}_{tick:000000}",-1,-4,actor.Center,actor);
            gearPictures++;
        }
        void Fetch()
        {
            bool meet=false;
            int ground=0;
            for(int n=0;n<T.maxItems;n++)
            {
                var i=T.item[n];
                if(!i.active || !tide.Contains(i.type))continue;
                i.UpdateItem(n);if(!i.active)continue;
                if(i.playerIndexTheItemIsReservedFor==255)i.FindOwner(n);
                if(i.noGrabDelay==0 && i.Hitbox.Intersects(actor.Hitbox))meet=true;
                ground+=i.stack;
            }
            if(!meet)return;
            int pack=tide.Sum(Count);
            Owner(()=>pickup(actor,actor.whoAmI));
            int gain=tide.Sum(Count)-pack;
            int left=T.item.Where(it=>it.active&&tide.Contains(it.type)).Sum(it=>it.stack);
            Check(gain>=0 && gain==ground-left,"pickup ledger");
            if(gain>0){gearDrops+=gain;Write($"KIT-LOOT t={tick} bag={string.Join('/',tide.Select(Count))} method=GrabItems");}
        }
        static bool Sea(int x,int y)=>T.tile[x,y].LiquidAmount>=96 && T.tile[x,y].LiquidType==0 &&
            !WorldGen.SolidTile(x,y);
        static Vector2 Footing(int x,int y)=>new(x*16+8,y*16-21);
        (Point start,int face,int pool) Spot()
        {
            // Find an actual beach with a dry lip, open leap, and at least
            // seven tiles of undisturbed seawater beyond it.
            foreach(int face in new[]{-1,1})
            for(int d=65;d<390;d++)
            for(int y=90;y<T.worldSurface+8;y++)
            {
                int x=face<0?d:T.maxTilesX-d;
                if(!WorldGen.oceanDepths(x,y)||!WorldGen.SolidTile(x,y)||T.tile[x,y-1].LiquidAmount>0)continue;
                if(Collision.SolidCollision(Footing(x,y)-new Vector2(10,21),20,42))continue;
                bool edge=false,open=true;
                for(int i=1;i<=3;i++)
                for(int j=-1;j<=2;j++)
                    if(Sea(x+face*i,y+j) && !Sea(x+face*i,y+j-1) && (Sea(x+face*i,y+j+1)||Sea(x+face*(i+1),y+j)||Sea(x+face*(i-1),y+j)))edge=true;
                if(!edge)continue;
                for(int i=0;i<=7 && open;i++)
                for(int j=1;j<=12;j++)
                    if(WorldGen.SolidTile(x+face*i,y-j))open=false;
                if(!open)continue;
                for(int i=10;i<=93;i++)
                {
                    int xx=x+i*face;
                    if(xx<54 || xx>=T.maxTilesX-54)break;
                    if(Sea(xx,y+3) && Sea(xx,y+8) && Sea(xx,y+10) &&
                        !Collision.SolidCollision(new Vector2(xx*16-5,(y-2)*16),26,12*16))return(new Point(x,y),face,xx);
                }
            }
            throw new InvalidOperationException("no suitable real shoreline");
        }
        void SurfaceKit(bool unassisted)
        {
            EnsurePickup();
            Check(tide.Sum(Count)==0,"no material supplied before visiting the sea");
            var (a,face,ocean)=Spot();
            var lip=Footing(a.X,a.Y);
            Write($"KIT-OCEAN dry={a} face={face} pool={ocean} minDepth=7 noTerrainWrites=true flipperFixture={!unassisted}");
            if(!unassisted)actor.armor[3]=new Item(ItemID.Flipper);
            T.dayTime=true;T.time=12000;
            Pose(lip,"beach");
            Rest(100);
            Check(tide.Sum(Count)==0 && !actor.wet,"daylight or idle cannot yield a sample");
            T.dayTime=false;T.time=900;
            Write($"KIT-LIP wet={actor.wet} support={Call(typeof(FieldJournal),"Ground",actor)} " +
                $"visible={Call(typeof(FieldJournal),"Strand",actor)} idle={Call(typeof(FieldJournal),"Still",actor)} " +
                $"quiet={Call(typeof(FieldJournal),"OnFoot",actor)} selected={actor.HeldItem.type} motion={actor.velocity}");
            for(int n=0;n<125;n++)
            {
                Pulse();Fetch();
                if(Meter("Ember")>=84||Meter("SurfAge")<16)ObserveKit("ember",22);
                if(Meter("Ember")==83)KitShot("wick83");
                if(Meter("SurfAge")==1)KitShot("wax");
            }
            Write($"KIT-SHORE night bag={string.Join('/',tide.Select(Count))} ember={Meter("Ember")} foot={actor.Bottom/16} wet={actor.wet}");
            Check(Count(tide[2])==1,"night wick at dry sea edge");
            Rest(110);Fetch();Check(Count(tide[2])==1,"no second wax in one tide");
            float deepest=actor.Top.Y,first=0;
            bool wind=false;
            for(int n=0;n<600;n++)
            {
                int direction=Steer(ocean*16+8,6);
                Pulse(direction,n<12);Fetch();
                if(Meter("Airborne")>0 && actor.velocity.Y>6 || Meter("SurfAge")<15)ObserveKit("leap",35);
                if(unassisted)Owner(()=>actor.CheckDrowning());
                if(n==13)KitShot("launch");
                if(actor.wet && !wind)
                {
                    wind=true;
                    Write($"KIT-LANDING t={tick} travel={(actor.Center.X-lip.X)/16:F2} wet={actor.wet} surf={Meter("SurfKind")} bag={string.Join('/',tide.Select(Count))}");
                    KitShot("landing");
                }
                if(Meter("Plunge")>0){if(first==0)first=actor.Top.Y;deepest=Math.Max(deepest,actor.Top.Y);}
                if(Meter("depth")>=5 && Meter("Plunge")>=15)break;
            }
            Check(wind&&Count(tide[0])==1&&Count(tide[1])==0&&Meter("depth")>=4,
                $"leap and dive, no reward before air: {string.Join('/',tide.Select(Count))} at={actor.Center/16} depth={Meter("depth")}");
            KitShot("diving");
            for(int n=0;n<(unassisted?480:260) && Count(tide[1])==0;n++)
            {
                if(unassisted)
                {
                    Pulse(-face,n%32<22);
                    Owner(()=>actor.CheckDrowning());
                }
                else Pulse(jump:true);
                Fetch();
                if(Meter("Plunge")>0)ObserveKit("dive",16);
                if(Meter("SurfKind")==1 && Meter("SurfAge")==0)ObserveKit("pearl",16);
            }
            if(motion)for(int k=1;k<16;k++){Pulse();ObserveKit("pearl",16);}
            if(unassisted)Write($"KIT-WADE flipper={actor.accFlipper} life={actor.statLife} oxygen={actor.breath} at={actor.Center/16}");
            Write($"KIT-SURFACE t={tick} depth={(deepest-first)/16:F2} samples={gearDrops} bag={string.Join('/',tide.Select(Count))}");
            Check(gearDrops==3 && tide.All(v=>Count(v)==1),"one of each by real movement and pickup");
            KitShot("returnAir");
            if(!unassisted)Store(3);
        }

        void PlaceBench(int id,Action test)
        {
            Point c=default;
            for(int x=440;x<T.maxTilesX-440 && c==default;x++)
            for(int y=107;y<T.worldSurface+56;y++)
            {
                if(!WorldGen.SolidTile(x,y))continue;
                bool room=true;
                for(int k=-1;k<=5 && room;k++)
                {
                    if(!WorldGen.SolidTile(x+k,y)){room=false;break;}
                    for(int j=1;j<=5;j++)
                        if(T.tile[x+k,y-j].HasTile||T.tile[x+k,y-j].LiquidAmount!=0)room=false;
                }
                if(room){c=new Point(x,y);break;}
            }
            Check(c!=default,"clear natural footing for crafting stations");
            var save=new List<SavedPatch>();
            for(int i=c.X-8;i<=c.X+11;i++)
            for(int j=c.Y-8;j<=c.Y+7;j++)save.Add(SavedPatch.Get(new Point(i,j)));
            var bounds=new Rectangle(c.X-8,c.Y-8,20,16);
            var initial=SiteFingerprint(bounds);
            if(!actor.inventory[9].IsAir){int bag=Array.FindIndex(actor.inventory,10,40,a=>a.IsAir);
                Check(bag>=10,"free spare slot"); (actor.inventory[9],actor.inventory[bag])=(actor.inventory[bag],actor.inventory[9]);}
            actor.inventory[9]=new Item(id);
            try
            {
                Pose(Footing(c.X,c.Y),"bench-"+Lang.GetItemNameValue(id));
                Rest(24);
                ClickBlock(9,c.X+3,c.Y-1);Rest(24);
                Owner(()=>{actor.AdjTiles();Recipe.FindRecipes();});
                Check(actor.adjTile[new Item(id).createTile],"crafted through actual station adjacency");
                test();
            }
            finally
            {
                foreach(var tile in save)tile.Restore();
            }
            Check(initial==SiteFingerprint(bounds)&&save.All(t=>t==SavedPatch.Get(t.At)),"station restored");
        }
        Recipe Formula(int id,int station)=>T.recipe.Take(Recipe.numRecipes).Single(r=>r.createItem.type==id &&
            r.requiredTile.Contains(station));
        void Assemble(int id,int station,bool possible=true)
        {
            var recipe=Formula(id,station);
            var ingredients=recipe.requiredItem.Select(i=>$"{i.Name}:{Count(i.type)}").ToArray();
            Owner(()=>
            {
                actor.AdjTiles();Recipe.FindRecipes();
                bool open=T.availableRecipe.Take(T.numAvailableRecipes).Contains(recipe.RecipeIndex);
                Write($"KIT-RECIPE {recipe.createItem.Name} id={recipe.RecipeIndex} tile={station} hard={T.hardMode} moon={NPC.downedMoonlord} " +
                      $"song={DeepReef.Chorus} show={open} expected={possible} materials=[{string.Join(',',ingredients)}]");
                Check(open==possible,"gate mismatch at real crafting station");
                if(possible)CraftFromCursor(recipe);
            });
        }
        void BenchTools()
        {
            Provision(ItemID.Rope,30);Provision(ItemID.IronBar,2);
            Provision(ItemID.Bottle,3);Provision(ItemID.Coral,1);
            Provision(ItemID.Chain,1);Provision(ItemID.Torch,5);
            PlaceBench(ItemID.WorkBench,()=>
            {
                for(int i=0;i<3;i++)Assemble(tools[i],TileID.WorkBenches);
                Check(tide.Sum(Count)==0 && tools.Take(3).All(tool=>Count(tool)==1),"spent only actual coast samples");
            });
            Write($"KIT-BENCH t={tick} starter=Atlas harvest={gearDrops} tools=3 crafted=Main.CraftItem");
        }
        void CheckLamp()
        {
            Select(tools[2]);Pose(DeepMap.Stand(DeepReef.Mouth),"lamp");
            void Hold(int n)
            {
                for(int i=0;i<n;i++)
                {
                    Pulse();ObserveKit("lamp",26);
                }
            }
            Hold(4);KitShot("lamp04");
            Write($"KIT-HOLD item={actor.itemLocation-actor.Center} dir={actor.direction} scale={actor.HeldItem.scale} holdStyle={actor.HeldItem.holdStyle}");
            var eye=(Vector2)typeof(FieldJournal).GetField("Eye",GearInstance)!.GetValue(Gear)!;
            var lens=(Vector2)Call(typeof(VotiveLamp),"WickAt",actor);
            Check(Vector2.DistanceSquared(actor.itemLocation,actor.Center)<30*30 && Vector2.DistanceSquared(eye,lens)<1 &&
                (actor.itemLocation.X-actor.Center.X)*actor.direction>8 && lens.Y>actor.itemLocation.Y+9,
                $"drawn grip, lens and light must align: {actor.itemLocation-actor.Center} vs {eye-lens}");
            int kind=Meter("Beam");
            Vector2 goal=(Vector2)typeof(FieldJournal).GetField("Goal",GearInstance)!.GetValue(Gear)!;
            Check(Switch("Lit") && FieldTales.Bearing(actor,out var truePoint,out int signal) &&
                  signal==kind && goal==truePoint,$"held lamp must match a real mark: {kind} {goal}");
            Hold(3);KitShot("lamp07");Hold(5);KitShot("lamp12");Hold(6);KitShot("lamp18");Hold(7);KitShot("lamp25");
            Write($"KIT-LAMP kind={kind} goal={goal/16} beat={Meter("Beat")} held={actor.HeldItem.type}");
            actor.selectedItem=0;Rest(1);Check(!Switch("Lit"),"putting away the lamp");
        }

        void CaseRecipes()
        {
            Provision(ItemID.SoulofLight,4);Provision(ItemID.SoulofNight,4);Provision(ItemID.Silk,5);
            PlaceBench(ItemID.TinkerersWorkshop,()=>
            {
                Assemble(tools[3],TileID.TinkerersWorkbench,false);
                T.hardMode=true;
                Assemble(tools[3],TileID.TinkerersWorkbench);
                Check(tools.Take(4).All(t=>Count(t)==1)&&Count(ItemID.Silk)+Count(ItemID.SoulofLight)+Count(ItemID.SoulofNight)==0,
                    "all original gear preserved; only new materials spent");
            });
            // Stow those originals outside recipe range. The second case
            // must be craftable without owning one of them, even in a chest.
            var originals=tools.Take(4).Select(t=>actor.inventory[HeldAt(t)]).ToArray();
            foreach(int id in tools.Take(4))actor.inventory[HeldAt(id)]=new Item();
            foreach(int id in tide)Provision(id,2);
            Provision(ItemID.SoulofFlight,6);
            PlaceBench(ItemID.MythrilAnvil,()=>
            {
                Assemble(tools[3],TileID.MythrilAnvil);
                Check(tide.Sum(Count)==0 && tools.Take(3).All(t=>Count(t)==0) && Count(tools[3])==1 &&
                    Count(ItemID.SoulofFlight)==0,"raw materials accepted without tools");
            });
            foreach(var item in originals)
            {
                int i=Array.FindIndex(actor.inventory,10,40,a=>a.IsAir);
                Check(i>=10,"unpack originals");actor.inventory[i]=item;
            }
            Write("KIT-CASE native craft=2 alternative inputs supplied. Hardmode gate, templates retained and no originals route verified");
        }

        void CheckKick()
        {
            Don(tools[0],3);actor.selectedItem=0;
            Point wall=default;
            int sign=0;
            var range=DeepReef.Extent;
            for(int x=range.Left+4;x<range.Right-4 && wall==default;x++)
            for(int y=range.Top+7;y<range.Bottom-15 && wall==default;y++)
            {
                if(!WorldGen.SolidTile(x,y))continue;
                foreach(int s in new[]{1,-1})
                {
                    bool flat=true;
                    for(int i=-2;i<=8 && flat;i++)
                    {
                        if(!WorldGen.SolidTile(x,y+i))flat=false;
                        for(int j=1;j<=3&&flat;j++)
                            if(T.tile[x-j*s,y+i].HasTile||T.tile[x-j*s,y+i].LiquidAmount>0)flat=false;
                    }
                    if(!flat)continue;
                    wall=new Point(x,y);sign=s;break;
                }
            }
            Check(sign!=0,"actual dry vertical reef face");
            Vector2 at=new(wall.X*16+8-sign*18,wall.Y*16+8);
            Pose(at,"slide");
            for(int n=0;n<21&&Meter("Grip")<12;n++){Pulse(sign);if(Meter("Grip")>0)ObserveKit("grip",12);}
            Write($"KIT-GRIP wall={wall} side={sign} held={Meter("Grip")} v={actor.velocity} at={actor.Center/16}");
            Check(Meter("Grip")==12 && actor.velocity.Y>0 && actor.velocity.Y<2.3f,"sustained contact slowed fall");
            KitShot("grip");Pulse(sign,true);
            Check(Meter("KickAge")==0 && actor.velocity.Y<0 && actor.velocity.X*sign<0,"new jump kicks away");
            KitShot("kick00");ObserveKit("kick",8);
            for(int i=1;i<=7;i++)
            {
                Pulse();ObserveKit("kick",8);
                if(i is 1 or 3 or 7)KitShot($"kick0{i}");
            }
            float vx=actor.velocity.X;
            Pulse(sign,true);
            Check(Meter("KickAge")==8 && Switch("kicked"),"one kick before landing");
            Store(3);Rest(2);Don(tools[0],3);Rest(1);
            Check(Switch("kicked"),"midair accessory swap cannot restore kick");
            Write($"KIT-SHUTTLE at={actor.Center/16} kickAge={Meter("KickAge")} vx={vx} swapBlocked=true");
            Store(3);
        }
        void CheckBell()
        {
            // A dedicated server omits its client's oxygen tick. Run that
            // actual CheckDrowning owner callback once on each submerged tick.
            Don(tools[1],3);actor.selectedItem=0;Pose(DeepMap.Stand(DeepReef.Mouth),"dry fill");
            Rest(59);Check(Meter("Air")==0,"no partial charge at 59 ticks");
            Pulse();Check(Meter("Air")==20,"first charge at 60 ticks");
            Rest(60);Check(Meter("Air")==40,"second charge");
            Rest(60);Check(Meter("Air")==60,"third charge");
            var water=DeepMap.Feet(DeepReef.Vent)-new Vector2(0,13);
            Pose(water,"real spring before rise");
            int spend=0,drain=0,duration=0,high=0;
            bool stop=false;
            for(int n=0;n<700;n++)
            {
                int old=actor.breath,left=Meter("Air");
                int direction=stop?0:Meter("Pouring") is >0 and <20?1:0;
                Pulse(direction);
                int pay=left-Meter("Air");
                if(direction!=0){stop=true;Check(pay==0 && Meter("Pouring")==0,"one motion cuts off air");}
                Check(pay>=0 && actor.breath==old+pay && actor.breath<=actor.breathMax,"tube conservation");
                int ready=actor.breath;
                Owner(()=>actor.CheckDrowning());
                spend+=pay;drain+=ready-actor.breath;duration++;
                if(Meter("BubbleAge")<19)ObserveKit("breath",19);
                if(pay>0 && high==0){KitShot("air00");high=1;}
                else if(high==1&&Meter("BubbleAge")==3){KitShot("air03");high=2;}
                else if(high==2&&Meter("BubbleAge")==9){KitShot("air09");high=3;}
                if(Meter("Air")==0 && actor.breath<=actor.breathMax-8)break;
            }
            Write($"KIT-BREATH actual owner ticks={duration} wet={actor.wet} pay={spend} loss={drain} reserve={Meter("Air")} breath={actor.breath} moved={stop} at={actor.Center/16}");
            Check(actor.wet&&stop&&spend==60&&Meter("Air")==0&&actor.breath==actor.breathMax+spend-drain&&
                actor.breath<actor.breathMax,"only 60 bonus air, still drowning when empty");
            Store(3);
            Pose(DeepMap.Stand(DeepReef.Mouth),"normal recovery");
            for(int k=0;k<75;k++){Pulse();Owner(()=>actor.CheckDrowning());}
            Check(actor.breath==actor.breathMax,"dry air recovers normally");
        }


        Point ChartEye(int leg)
        {
            object[] args={actor.Center,leg,default(Point)};
            Check((bool)Call(typeof(DeepReef),"Oxbow",args),$"no intact secondary location for phase {leg} at {actor.Center/16}");
            return (Point)args[2];
        }
        void NativeSong()
        {
            Check(!DeepReef.Upwelling && !DeepReef.Chorus && T.hardMode && !NPC.downedMoonlord,"natural gate state");
            Pose(DeepMap.Feet(DeepReef.Vent)-new Vector2(0,17),"dive");
            int at=tick;
            while(tick-at<170 && !DeepReef.Upwelling)Pulse();
            Check(DeepReef.Upwelling && !DeepReef.Chorus,"actual rise with no injected flags");
            Write($"KIT-UPWELL t={tick-at} at={actor.Center/16}");
            Pose(DeepMap.Stand(DeepReef.Rib(0)),"first rib before Moon");
            Rest(48);Check(!DeepReef.Chorus,"no early song");
            NPC.downedMoonlord=true;
            for(int i=0;i<3;i++)
            {
                Pose(DeepMap.Stand(DeepReef.Rib(i)),"rib"+i);
                Rest(23+i*8);
                Check(!DeepReef.Chorus,"not before final note");
                Pulse();
                var notes=(int)typeof(WhaleRider).GetField("Notes",GearInstance)!.GetValue(actor.GetModPlayer<WhaleRider>())!;
                Check(notes==i+1 && DeepReef.Chorus==(i==2),$"rib {i} actual heard {notes} pos={actor.Center/16}");
                Write($"KIT-NOTE {i+1} quiet={24+8*i} song={DeepReef.Chorus}");
            }
        }
        void ReadChart(bool deep,Vector2? bend=null)
        {
            var data=ModContent.GetInstance<DeepReef>();
            var before=JipBytes(data.NetSend);
            var state=(T.dedServ,T.myPlayer,T.netMode,T.mapFullscreen,T.mapEnabled,T.mouseX,T.mouseY);
            var original=host.device.GetRenderTargets();
            using var sheet=new RenderTarget2D(host.device,480,320);
            int readings=0;
            void Look(ModMapLayer layer,Vector2 eye,bool full,bool hit,string caption,bool clip=false,bool focus=true)
            {
                T.mapFullscreen=full;T.mouseX=focus?240:18;T.mouseY=160;
                var map=new MapOverlayDrawContext(eye/16,new Vector2(240,160),
                    clip?new Rectangle(0,0,40,40):new Rectangle(0,0,480,320),6f,1f);
                string text=string.Empty;
                host.device.SetRenderTarget(sheet);host.device.Clear(Color.Transparent);
                host.batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
                try{layer.Draw(ref map,ref text);}
                finally{host.batch.End();host.device.SetRenderTarget(null);}
                var pix=new Color[480*320];sheet.GetData(pix);
                int ink=pix.Count(c=>c.A>=128);
                Write($"KIT-MAP {caption} full={full} net={T.netMode} target={eye/16} ink={ink} text={text.Replace('\n','/')}");
                Check((!string.IsNullOrWhiteSpace(text))==hit && (!hit||ink>12) && (!clip||ink==0),
                    $"unexpected map hit {caption}");
                readings++;
            }
            try
            {
                T.dedServ=false;T.myPlayer=0;T.netMode=NetmodeID.SinglePlayer;T.mapEnabled=true;
                var compass=new RootSigns();
                var outline=new SkiffChart();
                Check(DeepReef.TryGuide(actor,out var pin),"survey visible");
                if(bend.HasValue)
                {
                    Look(outline,bend.Value,true,true,"last turn");
                    Look(outline,bend.Value,true,false,"turn cropped",clip:true);
                    Write("KIT-MAP-PASS 2 live retracing turn, cropped negative");
                    return;
                }
                Look(compass,pin,true,true,"carrier");
                Look(compass,pin,true,false,"outside",focus:false);
                Look(compass,pin,true,false,"cropped",clip:true);
                Look(compass,pin,false,Vector2.DistanceSquared(actor.Center,pin)<=1152*1152,"small map");
                if(!deep)
                {
                    Look(outline,pin,true,false,"no chart");
                    T.netMode=NetmodeID.MultiplayerClient;
                    Look(compass,pin,true,false,"local only");
                    JipRead(new byte[]{0},data.NetReceive,"empty");
                    Look(compass,pin,true,false,"legacy");
                    JipRead(before,data.NetReceive,"server reply");
                    Look(compass,pin,true,true,"replied");
                }
                else
                {
                    for(int leg=0;leg<3;leg++)
                    {
                        Point mark=ChartEye(leg);
                        Vector2 aim=(Vector2)Call(typeof(DeepReef),"Aim",mark,leg);
                        Look(outline,aim,true,true,"branch"+leg);
                    }
                    Look(outline,pin,true,false,"no viewport",clip:true);
                }
            }
            finally
            {
                (T.dedServ,T.myPlayer,T.netMode,T.mapFullscreen,T.mapEnabled,T.mouseX,T.mouseY)=state;
                if(!before.SequenceEqual(JipBytes(data.NetSend)))JipRead(before,data.NetReceive,"recover before next case");
                if(original.Length>0)host.device.SetRenderTargets(original);else host.device.SetRenderTarget(null);
            }
            Write($"KIT-MAP-PASS {readings} native MapOverlayDrawContext isolated no client");
        }

        void DeepRecipes()
        {
            actor.selectedItem=0;
            Provision(ModContent.ItemType<WhaleBoneBlock>(),8);Provision(tide[2],1);Provision(ItemID.Silk,2);
            Provision(ItemID.FragmentNebula,1);Provision(ItemID.FragmentSolar,2);Provision(ItemID.LunarBar,2);
            PlaceBench(ItemID.LunarCraftingStation,()=>
            {
                Assemble(tools[4],TileID.LunarCraftingStation,false);
                NPC.downedMoonlord=true;
                Assemble(tools[4],TileID.LunarCraftingStation,false);
                NPC.downedMoonlord=false;
            });
            NativeSong();
            PlaceBench(ItemID.LunarCraftingStation,()=>
            {
                Assemble(tools[4],TileID.LunarCraftingStation);
                Assemble(tools[5],TileID.LunarCraftingStation);
                Check(Count(tools[3])==2&&Count(tools[4])==1&&Count(tools[5])==1&&
                    Count(ItemID.LunarBar)==0&&Count(ItemID.FragmentSolar)==0,"chart and case retained at lunar station");
            });
            ReadChart(true);
        }
        void KitPage()
        {
            Select(tools[5]);Rest(25);
            Check(actor.HeldItem.ModItem is DayWhale && ItemLoader.CanUseItem(actor.HeldItem,actor),
                "ordinary whale control available");
            Owner(()=>
            {
                T.mouseX=W/2;T.mouseY=H/2;
                actor.controlUseItem=true;
                try{actor.ItemCheck();}
                finally{actor.controlUseItem=false;}
            });
            Check(actor.itemAnimation>0,"owner ItemCheck starts a real use animation");
            Write($"KIT-PAGE t={tick} state={Meter("mode")} animation={actor.itemAnimation} anchor={actor.Center/16}");
        }
        void VisitPlots()
        {
            actor.selectedItem=0;Don(tools[3],3);Select(tools[5]);
            Pose(DeepMap.Stand(DeepReef.Mouth),"holding song");
            Rest(4);
            Check(Switch("Kit")&&Switch("Shuttle")&&Switch("Bell")&&Switch("Wick")&&Meter("Witnessed")==0,
                "case functions present but no note for ownership");
            KitShot("whale");
            var seed=ChartEye(0);
            Pose(DeepMap.Stand(seed),"real side shoot");Rest(9);
            for(int i=0;i<16&&Meter("Witnessed")==0;i++)Pulse(jump:true);
            Check(Meter("Witnessed")==1,"jump through the previously charted seed");
            Write($"KIT-SEED place={seed} signed={Meter("Witnessed")} at={actor.Center/16}");
            KitShot("seed");ObserveKit("seed",14);
            for(int k=0;k<58;k++){Pulse();if(k<13)ObserveKit("seed",14);}
            var bell=ChartEye(1);
            // Start three cells beneath the real surface. The Flipper is an
            // explicit fixture, not an ability given by the case.
            actor.armor[4]=new Item(ItemID.Flipper);
            Pose(DeepMap.Feet(bell)+new Vector2(0,24),"alternative air bell");
            Rest(11);Check(Meter("Witnessed")==1,"no air stamp for immersion alone");
            for(int i=0;i<120 && Meter("Witnessed")==1;i++)Pulse(jump:true);
            Write($"KIT-BELL place={bell} signed={Meter("Witnessed")} at={actor.Center/16}");
            Check(Meter("Witnessed")==3,"breathe at side pocket");KitShot("surface");ObserveKit("surface",14);
            for(int k=1;k<14;k++){Pulse();ObserveKit("surface",14);}
            Store(4);
            var mid=new TagCompound();Gear.SaveData(mid);
            var reader=new Player().GetModPlayer<FieldJournal>();
            reader.LoadData(mid);reader.OnEnterWorld();
            int Read(FieldJournal journal)=>(int)typeof(FieldJournal).GetField("Witnessed",GearInstance)!.GetValue(journal)!;
            Check(Read(reader)==3,"same-world partial notes restore");
            mid["daywhale.coast"]=Guid.Empty.ToString("N");
            reader.LoadData(mid);reader.OnEnterWorld();
            Check(Read(reader)==0,"distinct world cannot inherit partial notes");
            var shaft=ChartEye(2);
            Pose(new Vector2(shaft.X*16+8,shaft.Y*16+8),"lit vine");
            int start=tick;
            for(int i=0;i<100 && !actor.pulley;i++)Pulse(up:true);
            Check(actor.pulley,"actual vine grabs");
            Rest(3);
            var from=actor.Center;
            for(int i=0;i<44&&Meter("Witnessed")==3;i++)Pulse(jump:true);
            Write($"KIT-LIFT place={shaft} signed={Meter("Witnessed")} travelled={from.Y-actor.Center.Y:F1}px dt={tick-start}");
            Check(Meter("Witnessed")==7&&from.Y-actor.Center.Y>=64,"four tiles of genuine current");
            KitShot("lift");ObserveKit("lift",14);
            for(int k=1;k<14;k++){Pulse(jump:k<8);ObserveKit("lift",14);}
            var finish=new TagCompound();Gear.SaveData(finish);
            using var binary=new MemoryStream();
            TagIO.ToStream(finish,binary,true);binary.Position=0;
            reader.LoadData(TagIO.FromStream(binary,true));reader.OnEnterWorld();Check(Read(reader)==7,"personal song save");
            var corrupt=new TagCompound{{"daywhale.v1",(byte)255}};
            reader.LoadData(corrupt);Check(Read(reader)==0,"bad notes cannot unlock a trail");
            Write("KIT-LOG 3/3 learned on physical sites; TagIO same-world pass, partial-world rejection and invalid byte rejection");
        }
        void Backtrack()
        {
            // A real bend of the whale chamber, not an injected coordinate list.
            Pose(DeepMap.Stand(DeepReef.Rib(0)),"visible whale floor");
            KitPage();
            Check(Meter("mode")==1,"anchored");
            Vector2 start=actor.Center;
            int walked=0;
            for(int n=0;n<180 && actor.Center.X-start.X<182;n++)
            {
                Pulse(1,n is >=21 and <31);
                walked++;
            }
            Rest(30);Check(actor.Center.X-start.X>90,"path progressed");
            KitPage();
            Check(Meter("mode")==2,"reverse read");
            int marked=0,seen=0;
            for(int n=0;n<240 && Meter("mode")==2;n++)
            {
                int j=Steer(start.X);
                Pulse(n<36?0:j,n is >=56 and <66);
                if(Meter("Beam")==9 && Meter("Beat")>6)
                {
                    ObserveKit("reverse",18);
                    if(marked==0||marked==8)KitShot($"reverse{marked}");
                    marked++;
                }
                if(Meter("mode")==2)seen++;
            }
            Write($"KIT-HOME outward={walked} return={seen} cue={marked} mode={Meter("mode")} delta={actor.Center-start}");
            Check(Meter("mode")==0 && marked>=1 && Vector2.Distance(actor.Center,start)<23,"came back to actual anchor");
            // Go past the last bend instead of following the fish. The
            // reverse map should remember a footfall, not redraw a shortcut.
            Rest(24);KitPage();Check(Meter("mode")==1,"set second anchor");
            var home=actor.Center;
            for(int i=0;i<160&&actor.Center.X-home.X<180;i++)Pulse(1);
            Rest(24);KitPage();Check(Meter("mode")==2,"read second route");
            var turn=actor.Center;
            for(int i=0;i<160&&actor.Center.X-turn.X<154;i++)Pulse(1);
            Rest(20);Check(Meter("mode")==2 && actor.Center.X-turn.X>110,"off the marked path");
            var read=typeof(FieldJournal).GetMethod("LostTurn",GearInstance)!;
            object[] args={default(Vector2)};
            Check((bool)read.Invoke(Gear,args)! && Meter("Beam")!=9,"no false fish outside the last turn");
            var bend=(Vector2)args[0];
            Check(Vector2.Distance(bend,turn)<63,"recovery points to the last actual bend");
            Write($"KIT-DETOUR anchor={home/16} turn={turn/16} at={actor.Center/16} recovered={bend/16}");
            KitShot("detour");ReadChart(true,bend);
            int again=0;
            for(int n=0;n<340 && Meter("mode")==2;n++)
            {
                Pulse(Steer(home.X));
                if(Meter("Beam")==9 && Meter("Beat")>6)again++;
            }
            Check(Meter("mode")==0 && again>=3 && Vector2.Distance(actor.Center,home)<23,
                "recover sight of the guide and reach original anchor");
            Write($"KIT-REJOIN cue={again} delta={actor.Center-home}");
            Rest(24);KitPage();Check(Meter("mode")==1,"new route");
            Pose(DeepMap.Stand(DeepReef.Rib(2)),"discontinuity control");Pulse();
            Check(Meter("mode")==0,"warp breaks the route rather than drawing through terrain");
        }

        void SlotArt()
        {
            var h=host;
            var oldTargets=h.device.GetRenderTargets();
            var old=(T.dedServ,T.netMode,T.myPlayer,T.playerInventory,T.mapFullscreen,T.screenWidth,T.screenHeight);
            try
            {
                var items=tools.Select(id=>new Item(id)).ToArray();
                foreach(var item in items)
                {
                    h.ItemFrame(item);
                    var icon=Terraria.GameContent.TextureAssets.Item[item.type].Value;
                    Check(icon.Width==item.width&&icon.Height==item.height,"approved icon packaging: "+item.Name);
                }
                var backing=h.Native("Inventory_Back").Value;
                T.myPlayer=0;T.netMode=NetmodeID.SinglePlayer;T.dedServ=false;T.playerInventory=true;T.mapFullscreen=false;
                using var pane=new RenderTarget2D(h.device,584,239);
                h.device.SetRenderTarget(pane);h.device.Clear(Color.Transparent);
                for(int line=0;line<3;line++)
                {
                    float scale=line==1?1.25f:1f;
                    h.batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null,null,Matrix.CreateScale(scale));
                    try
                    {
                        for(int n=0;n<items.Length;n++)
                        {
                            var centre=new Vector2(44+97*n,40+line*79)/scale;
                            h.batch.Draw(backing,centre-backing.Size()*.5f,Color.White);
                            var iconScale=Terraria.UI.ItemSlot.DrawItemIcon(items[n],line==2?10:0,h.batch,centre,1f,line==2?24:32,Color.White);
                            Check(float.IsFinite(iconScale)&&iconScale>0,"native icon scale");
                        }
                    }
                    finally{h.batch.End();}
                }
                h.device.SetRenderTarget(null);
                using(var file=File.Create(Path.Combine(Log,"FNA","Kit_"+T.worldName+"_slots.png")))pane.SaveAsPng(file,pane.Width,pane.Height);
                Write("KIT-INVENTORY 6 original icons x 3 native DrawItemIcon calls at 100%, 125% and 24px with installed slots");
                foreach(var item in items)
                {
                    int n=1,marker=-1,study=-1;string[] lines=new string[60],keys=new string[60];
                    bool[] prefix=new bool[60],bad=new bool[60];lines[0]=item.HoverName;keys[0]="ItemName";
                    T.MouseText_DrawItemTooltip_GetLinesInfo(item,ref marker,ref study,item.knockBack,ref n,lines,prefix,bad,keys,out int order);
                    var all=ItemLoader.ModifyTooltips(item,ref n,keys,ref lines,ref prefix,ref bad,ref marker,out var colors,order);
                    int width=(int)Math.Ceiling(all.Max(l=>h.font.MeasureString(l.Text).X));
                    Write($"KIT-TOOLTIP {item.ModItem.Name} name={item.Name} lines={n} longest={width}");
                    Check(n>=4 && n<=8 && width<701 && !item.Name.Contains("Mods.Aftertides.") && all.All(l=>!l.Text.Contains("Mods.Aftertides.")),
                        $"usable tooltip width/translation {item.ModItem.Name}");
                    h.RenderMargin(item,"Kit_"+item.ModItem.Name);
                }
            }
            finally
            {
                (T.dedServ,T.netMode,T.myPlayer,T.playerInventory,T.mapFullscreen,T.screenWidth,T.screenHeight)=old;
                if(oldTargets.Length==0)h.device.SetRenderTarget(null);else h.device.SetRenderTargets(oldTargets);
            }
        }

        public void ExerciseGear(string block)
        {
            tide=new[]{ModContent.ItemType<Windstitch>(),ModContent.ItemType<BreathVesicle>(),ModContent.ItemType<ColdfireWax>()};
            tools=new[]{ModContent.ItemType<GustShuttle>(),ModContent.ItemType<Bathybell>(),ModContent.ItemType<VotiveLamp>(),
                ModContent.ItemType<SeamCase>(),ModContent.ItemType<RibChart>(),ModContent.ItemType<DayWhale>()};
            Check(tide.Sum(Count)==0&&tools.Sum(Count)==0&&!T.hardMode&&!NPC.downedMoonlord,"no field gear or material");
            if(block=="inventory"){ SlotArt();return; }
            if(block is "maps" or "all"){ReadChart(false);if(block=="maps")return;}
            if(block is "coast" or "all" or "wade")SurfaceKit(block=="wade");
            else
            {
                foreach(int id in tide)Provision(id,1);
                Write("KIT-SUPPLIED one of each raw material. This block does not test beach collection.");
            }
            BenchTools();
            if(block!="coast"&&block!="wade")
            {
                if(block!="deep"){CheckLamp();CheckBell();CheckKick();}
                CaseRecipes();
                if(block is "deep" or "all"){ DeepRecipes();VisitPlots();Backtrack(); }
            }
            Write($"KIT-END {block} actualTicks={tick} pictures={gearPictures} realDrops={gearDrops} ownerClicks=yes");
        }

    }
}
