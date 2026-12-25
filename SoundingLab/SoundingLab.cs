using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.GameContent.ItemDropRules;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.DataStructures;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using Aftertides;
using static System.MathF;
using static Terraria.Main;
using T = Terraria.Main;
namespace SoundingLab;
public sealed class SoundingLab : Mod {}
public sealed partial class Probe : ModSystem {
    const string Lab=@"D:\Aftertides-Passage-040\Lab",Log=@"D:\Aftertides-Passage-040\Build\";
    StreamWriter record;
    HashSet<string> all = new();
    Player actor;
    Type book;
    object Ask(string field,params object[] args)=>book.GetMethod(field, BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static).Invoke(null,args);
    int Id(string field,int i)=>(int)Ask(field,i);
    string Why(int i)=>(string)Ask("Gate",i);
    void Write(string s){record.WriteLine(s);record.Flush();Console.WriteLine("SOUNDING "+s);}
    static void Check(bool a,string context){if(!a)throw new Exception("CHECK FAILED "+context);}
    public override void PostWorldLoad()
    {
        if(!T.dedServ || !Path.GetFullPath(T.SavePath).TrimEnd('\\').Equals(Lab,StringComparison.OrdinalIgnoreCase)
            ||!File.Exists(Lab+@"\qa-local.flag") || !T.worldName.StartsWith("Driftglass",StringComparison.Ordinal))return;
        using (record=new StreamWriter(Log+T.worldName+"-qa.log",false)){
            try {
                CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
                if(T.worldName is "Driftglass02" or "Driftglass05" or "Driftglass08" or "Driftglass11" or "Driftglass14" or "Driftglass17"){T.GameMode=1;Check(T.expertMode,"expert mode active");}
                if(T.worldName is "Driftglass03" or "Driftglass06" or "Driftglass09" or "Driftglass12" or "Driftglass15" or "Driftglass18"){T.GameMode=2;Check(T.masterMode,"master mode active");}
                Write($"Loaded {T.worldName} {T.maxTilesX}x{T.maxTilesY} difficulty={T.GameMode} net={T.netMode}.");
                Check(T.netMode==NetmodeID.Server,"not a server");
                T.gameMenu=false;
                book=typeof(TideLord).Assembly.GetType("Aftertides.Atlas");
                Prepare();ReadFont();if(Environment.GetEnvironmentVariable("AFTERTIDES_SURVEY")=="solo_vfx"){SoloVfxShowcase();}else if(GrottoRequested)GrottoCombat();else if((T.worldName is "DriftglassTrail" or "DriftglassStairs" or "Driftglass19" or "Driftglass20" or "Driftglass21" or "Driftglass22" or "Driftglass23" or "Driftglass24" or "Driftglass25" or "Driftglass26" or "Driftglass27" or "Driftglass28" or "Driftglass29" or "Driftglass30" or "Driftglass31" or "Driftglass32" or "Driftglass33" or "Driftglass34" or "Driftglass35" or "Driftglass36" or "Driftglass37" or "Driftglass38" or "Driftglass39" or "Driftglass40" or "Driftglass41" or "Driftglass42" or "Driftglass43" or "Driftglass44" or "Driftglass45" or "Driftglass46" or "Driftglass47" or "Driftglass48" or "Driftglass49" or "Driftglass50") && Environment.GetEnvironmentVariable("AFTERTIDES_TREK") is string trek && trek.Length>0) {
                    Check((trek is "booksave" or "bookload")==(T.worldName=="DriftglassStairs"),"trek / QA world mismatch");
                    if(trek is "trim" or "trimshot"){
                        Check(ReefFixtureReady(),"isolated, pristine QA profile");TrenchAudit();
                        if(trek=="trimshot")TrenchPortrait();
                    } else BranchWalk(trek);
                    if(trek=="booksave"&&T.worldName=="DriftglassStairs"){
                        actor.active=false; Terraria.IO.WorldFile.SaveWorld(false,false);Write("Saved isolated stairwell witness");
                    }
                }else if(!string.IsNullOrEmpty(Environment.GetEnvironmentVariable("AFTERTIDES_TREK")))throw new System.Exception("unregistered QA world for traversal");
                else if(T.worldName=="DriftglassTrail")Walk();else if(T.worldName=="DriftglassPace")HumanPace();else Run();Write("QA PASS");
            } catch(Exception e) {Write("QA FAIL "+e);}
            finally {Teardown();if(actor!=null)actor.active=false;Console.WriteLine("QA-DONE");}
        }
    }
    void Run(){
        var step=ModContent.GetInstance<Voyage>();
        step.ClearWorld();
        int[] tiles=new int[4];
        var ids=Enumerable.Range(0,4).Select(j=>Id("Seam",j)).ToArray();
        int maxY=0,maxX=0;
        for(int x=0;x<T.maxTilesX;x++)for(int y=0;y<T.maxTilesY;y++){
            var tt=T.tile[x,y];if(!tt.HasTile)continue;
            int index=Array.IndexOf(ids,(int)tt.TileType); if(index<0)continue;
            tiles[index]++; maxX=Math.Max(maxX,tt.TileFrameX);maxY=Math.Max(maxY,tt.TileFrameY);
        }
        Write("Island mineral tiles: "+string.Join(",",tiles)+$" largest frame=({maxX},{maxY})");
        Check(tiles.All(n=>n>0),"ore generation");
        Check(maxX<=308&&maxY<=308,"ore texture bounds");
        actor=T.player[0]=new Player();
        actor.whoAmI=0;actor.active=true;actor.dead=actor.ghost=false;actor.statLife=actor.statLifeMax=actor.statLifeMax2=500;
        actor.name="Bottle";actor.direction=1;actor.position=new Vector2(T.spawnTileX*16,16*102);
        actor.inventory[0]=new Item(ModContent.ItemType<TideAtlas>());
        var seed=actor.GetModPlayer<Navigator>().AddStartingItems(false).ToList();
        Check(seed.Count==1&&seed[0].type==actor.inventory[0].type,"new player grant");
        Check(T.recipe.Take(Recipe.numRecipes).Any(r=>r.createItem.type==seed[0].type),"old character recipe");
        string reach=Environment.GetEnvironmentVariable("AFTERTIDES_SURVEY");
        if(Environment.GetEnvironmentVariable("AFTERTIDES_GEAR") is string task&&task.Length>0){FieldGear(task);return;}
        if(reach=="coves"||reach=="passage"){
            T.hardMode=NPC.downedBoss1=NPC.downedBoss2=NPC.downedBoss3=NPC.downedMechBossAny=NPC.downedPlantBoss=NPC.downedGolemBoss=NPC.downedMoonlord=true;
            for(int b=0;b<20;b++)Voyage.Record(b);
            if(reach=="coves"){IsletChecks();RelayChecks();CheckCloudbank();KarstChecks();StrandChecks();}
            else Crossings();
            return;
        }
        if(reach=="solo_vfx"){SoloVfxShowcase();return;}
        if(reach=="encounter"){ BreakwaterChecks();return; }
        if(reach=="whalebinder"){WhalebinderChecks();return;}
        if(reach=="shore"){ShoreChecks();return;}
        if(reach=="estuary"){EstuaryChecks();return;}
        if(reach=="optical"){Optical();return;}
        if(reach=="deck"){DeckChecks();return;}
        if(reach=="phonograph"){PhonographProbe();return;}
        if(reach=="guide"){HandbookProbe();return;}
        if(reach=="gear"){InventoryMatrix();WardrobeChecks();JewelChecks();ChartTraffic(true);return;}
        if(reach=="topography"){Topography();return;}
        if(reach=="coast"||reach=="yes"){
            KarstSurvey();
            if(reach=="coast")return;
            T.hardMode=NPC.downedBoss1=NPC.downedBoss2=NPC.downedBoss3=NPC.downedMechBossAny=NPC.downedPlantBoss=NPC.downedGolemBoss=NPC.downedMoonlord=true;
            for(int b=0;b<20;b++)Voyage.Record(b);
            IsletChecks();RelayChecks();CheckCloudbank();KarstChecks();StrandChecks();Crossings();return;
        }
        if(Environment.GetEnvironmentVariable("AFTERTIDES_LEDGER")=="yes"){
            T.hardMode=NPC.downedBoss1=NPC.downedBoss2=NPC.downedBoss3=NPC.downedMechBossAny=NPC.downedPlantBoss=NPC.downedGolemBoss=NPC.downedMoonlord=true;
            for(int b=0;b<20;b++)Voyage.Record(b);
            var path=ModContent.GetInstance<Crossing>();
            var ac=(Array)book.GetField("Data",LocalStatic)!.GetValue(null);
            var archive=new List<TagCompound>();
            for(int b=0;b<20;b++){
                object d=ac.GetValue(b)!;
                archive.Add(new TagCompound{["key"]=(string)d.GetType().GetProperty("Key")!.GetValue(d),["medal"]=3,["count"]=2,["fastest"]=900});
            }
            path.LoadWorldData(new TagCompound{["passages.v1"]=archive});
            DetourChecks();JoinInProgress();return;
        }
        Check(Why(0)==""&&Why(1)!=""&&Why(19)!="","initial order");
        Check(!(bool)Ask("TryCall",actor,19),"skip final");HandbookProbe();ChartTraffic(true);
        T.hardMode=NPC.downedBoss1=NPC.downedBoss2=NPC.downedBoss3=NPC.downedMechBossAny=NPC.downedPlantBoss=NPC.downedGolemBoss=NPC.downedMoonlord=false;
        for(int chapter=0;chapter<4;chapter++) {
            foreach(int x in new[]{0,2,1,3,4}){
                int i=chapter*5+x;
                if(i is 2 or 3 or 4 or 5 or 7 or 8 or 9 or 10)Check(Why(i)!="","vanilla gate "+i);
                switch(i){case 2:NPC.downedBoss1=true;break;case 3:NPC.downedBoss2=true;break;case 4:NPC.downedBoss3=true;break;case 5:T.hardMode=true;break;case 7:NPC.downedMechBossAny=true;break;case 8:NPC.downedPlantBoss=true;break;case 9:NPC.downedGolemBoss=true;break;case 10:NPC.downedMoonlord=true;break;}
                if(x==2)Check(Why(i-1)==""&&Why(i+1)!="","double gate "+i);
                Check(Why(i)=="","locked "+i+":"+Why(i));
                Test(i);
                if(x==2)Check(Why(i+1)!="","one branch insufficient "+i);
            }
        }
        Check(Voyage.Progress==20&&Voyage.Completed==1048575,"completed");
        var tag=new TagCompound();
        step.SaveWorldData(tag);step.ClearWorld();Check(Voyage.Progress==0,"blank");
        step.LoadWorldData(tag);Check(Voyage.Progress==20,"save flags");
        using var buf=new MemoryStream();
        using(var bw=new BinaryWriter(buf,System.Text.Encoding.UTF8,true))step.NetSend(bw);
        step.ClearWorld();buf.Position=0;using(var br=new BinaryReader(buf))step.NetReceive(br);
        Check(Voyage.Progress==20,"network flags");
        Write("World save and net flags roundtrip 20/20; distinct hazard modes="+all.Count+" "+string.Join(',',all));
        Witness();CheckHabitat();InspectChart();
        Write("Distinct items in 4 x 20 roles = "+newTypes.Count+". Failing: "+string.Join(" · ",failedKinds));
        WardrobeChecks();JewelChecks();IsletChecks();RelayChecks();CheckCloudbank();KarstChecks();StrandChecks();Crossings();
        Check(failedKinds.Count==0&&newTypes.Count==80,"all new casts touch target");
        ChartTraffic(false);
        var old=T.npc.First(n=>n.active&&n.ModNPC is TideLord);
        actor.dead=true;
        for(int k=0;k<112;k++) old.ModNPC.AI();
        Check(!old.active,"retreat cleanup");actor.dead=false;
        Write("Refight and all players dead retreat verified.");Spar();JoinInProgress();DetourChecks();
    }
    void Test(int i){
        var center=new Vector2(T.spawnTileX*16,16*110);
        actor.Center=center;actor.velocity=Vector2.Zero;
        var boss=Id("Enemy",i);var active=Id("Tool",i);var passive=Id("Trinket",i);var bag=Id("Cache",i);var pet=Id("Familiar",i);
        var g=new Item(active);var ac=new Item(passive);var bc=new Item(bag);var pc=new Item(pet);
        Check(g.ModItem is Gift&&ac.accessory&&bc.ModItem.CanRightClick()&&pc.buffType==Id("Friend",i),"gear "+i);
        ac.ModItem.UpdateAccessory(new Player(),false);
        var list=new List<DropRateInfo>();
        foreach(var rule in T.ItemDropsDB.GetRulesForItemID(bag))rule.ReportDroprates(list,new DropRateInfoChainFeed(1));
        foreach(var drop in new[]{active,passive,pet,Heritage.Seal(i),Id("Material",i/5)})Check(list.Any(k=>k.itemId==drop&&k.dropRate==1),"cache "+i+":"+drop);
        list.Clear();
        foreach(var rule in T.ItemDropsDB.GetRulesForNPCID(boss,false))rule.ReportDroprates(list,new DropRateInfoChainFeed(1));
        Check(list.Any(k=>k.itemId==bag),"boss contains bag "+i);
        Check(list.Any(k=>k.itemId==Heritage.Seal(i)&&k.stackMin==4&&k.stackMax==4),"classic set material "+i);
        foreach(var p in T.ActiveProjectiles)p.active=false;
        foreach(var it in T.ActiveItems)it.active=false;
        Check((bool)Ask("TryCall",actor,i),"call "+i);
        var n=T.npc.First(q=>q.active&&q.type==boss);var lord=(TideLord)n.ModNPC;
        TestCounterpoint(n);
        Check(n.boss&&n.lifeMax>500&&lord.Index==i,"enemy "+i);
        Check(!(bool)Ask("TryCall",actor,i),"duplicate call "+i);
        var hero=n.Center;
        int peak=0,live=0,exposure=0,dodge=0,mid=0,contacts=0;
        var states=new HashSet<string>();float maxDist=0;
        int movements=i==19?4:i>=10?3:2;
        var frames=T.npcFrameCount[boss];
        const int section=1080;
        for(int j=0;j<movements*section;j++){
            AdvanceClock(7200*i+j);int bar=j/section;
            if(j%section==0)n.life=(int)(n.lifeMax*(bar==0?1:bar==1?.47f:bar==2?.25f:.10f));
            actor.velocity=new Vector2(233*Sin(j*.031f),81*Cos(j*.043f))+center-actor.Center;actor.Center+=actor.velocity;
            for(int k=n.oldPos.Length-1;k>0;k--)n.oldPos[k]=n.oldPos[k-1];
            if(n.oldPos.Length>0)n.oldPos[0]=n.position;
            n.AI();n.position+=n.velocity;lord.FindFrame(FrameHeight(lord.Name));
            Check(n.frame.Y<frames*FrameHeight(lord.Name)&&n.frame.Y>=0,"animation "+i);
            Check(n.active&&float.IsFinite(n.Center.X+n.Center.Y+n.velocity.X+n.velocity.Y),"active npc "+i+" at "+j);
            if(j%section==90)Check((int)n.ai[1]==bar,"phase "+i+"."+bar);
            maxDist=Max(maxDist,(n.Center-actor.Center).Length());
            int slot=0;if(lord.CanHitPlayer(actor,ref slot))contacts++;
            int count=0;bool within=false;
            foreach(var p in T.ActiveProjectiles)if(p.ModProjectile is Echo or CantataNote){
                var e=p.ModProjectile;
                count++;
                for(int k=p.oldPos.Length-1;k>0;k--)p.oldPos[k]=p.oldPos[k-1];
                if(p.oldPos.Length>0)p.oldPos[0]=p.position;
                p.ModProjectile.AI();
                if(!p.active)continue;
                Check(float.IsFinite(p.Center.X+p.Center.Y+p.velocity.X+p.velocity.Y),"finite projectile");
                var state=((EchoMode)(int)p.ai[1]).ToString();
                if(states.Add(state)){
                    all.Add(state);
                    using var buffer=new MemoryStream();
                    using(var w=new BinaryWriter(buffer,System.Text.Encoding.UTF8,true))e.SendExtraAI(w);
                    buffer.Position=0;using(var r=new BinaryReader(buffer))e.ReceiveExtraAI(r);
                }
                if(e.CanDamage()!=false){
                    live++;if(e.Colliding(p.Hitbox,actor.Hitbox)??p.Hitbox.Intersects(actor.Hitbox))within=true;
                    if((p.Center-actor.Center).LengthSquared()<190*190)mid++;
                }
                if(--p.timeLeft<=0)p.Kill();
            }
            if(within){exposure++;if(dodge==0)dodge=40;}if(dodge>0)dodge--;
            peak=Math.Max(peak,count);
            if(device!=null)Sample(i,bar,j%section,n,actor);
        }
        Check(peak<700&&live>0,"projectiles "+i);
        Check(states.Count>=1,"no patterns "+i);
        Check(!n.dontTakeDamage,"invulnerable "+i);
        if(i==0)Challenge(n);
        int casts=UseGift(i,g,n);
        Trial(i,n,g);
        ArmoryTrials(i,n);
        foreach(var p in T.ActiveProjectiles)p.active=false;
        n.playerInteraction[actor.whoAmI]=true;
        n.lastInteraction=actor.whoAmI;
        n.life=0;n.checkDead();
        Check(Voyage.Cleared(i),"kill "+i);
        var drops=T.item.Where(t=>t.active&&t.ModItem!=null).Select(t=>t.ModItem.Name).ToArray();
        bool has(int itemtype)=>T.item.Any(t=>t.active&&t.type==itemtype);
        if(!T.expertMode)Check(has(active)&&has(passive)&&has(Id("Material",i/5)),"drops "+i+" "+string.Join(',',drops));
        Write($"{i+1:00} {lord.Name,-13} HP {n.lifeMax,7} x{movements} peak {peak,3} live {live,6} near {mid,5} overlap {exposure,4} contact {contacts,3} distance {maxDist,5:0} casts {casts,4} loot {string.Join(',',drops)} :: {string.Join(',',states)}");
    }
    void Challenge(NPC n){
        foreach(var z in T.ActiveProjectiles)z.active=false;
        var nav=actor.GetModPlayer<Navigator>();
        actor.velocity=Vector2.Zero;
        int Gauge()=>(int)typeof(Navigator).GetField("Charge",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(nav);
        bool Respond()=>(bool)typeof(Navigator).GetMethod("Answer",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(nav,null);
        Projectile Call(EchoMode mode,float x,float v){
            int k=Projectile.NewProjectile(n.GetSource_FromAI(),actor.Center+new Vector2(x,0),new Vector2(v,0),ModContent.ProjectileType<Echo>(),17,0,T.myPlayer,n.whoAmI,(int)mode,0);
            var shot=T.projectile[k];
            for(int t=0;t<7;t++)shot.ModProjectile.AI();
            return shot;
        }
        var beam=Call(EchoMode.Beam,85,-1);
        var seed=Call(EchoMode.Bud,45,1);
        var off=Call(EchoMode.Bolt,285,1);
        var inbound=Call(EchoMode.Bolt,55,-1);
        nav.PostUpdate();Check(Gauge()==0&&!Respond(),"inbound notes grant no graze");
        for(int a=0;a<5;a++){
            var passed=Call(EchoMode.Bolt,41,1);
            nav.PostUpdate();
            Check(Gauge()==a+1,"graze "+a);
            for(int t=0;t<26;t++)nav.PostUpdate();
            Check(Gauge()==a+1,"no duplicate charge");
            if(a<4)Check(!Respond(),"premature answer");
        }
        Check(Respond()&&!inbound.active&&off.active&&seed.active&&beam.active&&Gauge()==0,"selective clear");
        Call(EchoMode.Bolt,40,1);
        for(int t=0;t<260;t++)nav.PostUpdate();Check(Gauge()==0,"rest enforced");
        for(int t=0;t<12;t++)nav.PostUpdate();Check(Gauge()==1,"recharge");
        nav.UpdateDead();Check(Gauge()==0,"death reset");
        Write("Countertide: pass direction, no duplicates, five-charge gate, radius, protected beam and seed, cooldown and death reset PASS.");
    }
    int UseGift(int i,Item g,NPC boss){
        int previous=T.myPlayer;
        try {
            T.myPlayer=0;boss.Center=actor.Center+new Vector2(310,-90);
            boss.velocity=Vector2.Zero;actor.velocity=Vector2.Zero;Array.Fill(boss.oldPos,boss.position);
            T.screenPosition=(actor.Center+boss.Center)*.5f-new Vector2(640,360);
            T.mouseX=(int)(actor.Center.X-T.screenPosition.X+38);T.mouseY=(int)(actor.Center.Y-T.screenPosition.Y-55);
            foreach(var p in T.ActiveProjectiles)p.active=false;
            var source=new EntitySource_ItemUse_WithAmmo(actor,g,0);
            var v=(boss.Center-actor.Center).SafeNormalize(Vector2.UnitX)*g.shootSpeed;
            if(g.ModItem is LavaFang)Check(g.ModItem.CanUseItem(actor)&&!g.noMelee,"normal sword swing");
            g.ModItem.Shoot(actor,source,actor.Center,v,g.shoot,g.damage,g.knockBack);
            if(g.ModItem is LavaFang){
                Check(!T.projectile.Any(p=>p.active&&p.ModProjectile is Spark),"no projectile on normal swing");
                return 0;
            }
            Check(T.projectile.Any(z=>z.active&&z.owner==0&&(z.ModProjectile is Spark or Chorus)),"spawn gear "+i);
            int result=0;
            for(int k=0;k<115;k++){
                if(device!=null&&sweep){
                    boss.ModNPC.FindFrame(FrameHeight(boss.ModNPC.Name));
                    if(k>0&&k%g.useTime==0&&g.buffType==0)g.ModItem.Shoot(actor,source,actor.Center,v,g.shoot,g.damage,g.knockBack);
                }
                foreach(var p in T.ActiveProjectiles)if(p.ModProjectile is Spark or Chorus){
                    for(int j=p.oldPos.Length-1;j>0;j--)p.oldPos[j]=p.oldPos[j-1];
                    if(p.oldPos.Length>0)p.oldPos[0]=p.position;
                    p.ModProjectile.AI();p.position+=p.velocity;
                    if(p.ModProjectile is Spark)result++;
                    Check(float.IsFinite(p.Center.X+p.Center.Y+p.velocity.X+p.velocity.Y),"gear position");
                    if(--p.timeLeft<=0)p.Kill();
                }
                // Hit visuals are recorded by Trial using Projectile.Update.
            }
            Check(result>0,"no active missiles "+i);return result;
        }finally{T.myPlayer=previous;}
    }

}
