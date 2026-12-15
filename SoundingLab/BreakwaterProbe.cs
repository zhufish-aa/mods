using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Aftertides;
using T=Terraria.Main;

namespace SoundingLab;

// Private Driftglass test only. A real NPC.UpdateNPC and real loader hooks in
// an isolated FNA target. The player trajectory below is a deterministic driver,
// not a second client or a claim about human completion.
public sealed partial class Probe
{
    void BreakwaterChecks()
    {
        Check(T.dedServ&&T.netMode==NetmodeID.Server&&!T.gameMenu&&
            T.worldName.StartsWith("Driftglass",StringComparison.Ordinal)&&
            Path.GetFullPath(T.SavePath).TrimEnd('\\').Equals(Lab,StringComparison.OrdinalIgnoreCase)&&
            File.Exists(Lab+@"\qa-local.flag")&&!T.player.Take(T.maxPlayers).Skip(1).Any(p=>p?.active==true)&&
            Netplay.Clients?.Any(c=>c?.Socket?.IsConnected()==true)!=true,"Encounter: isolated session only");
        Check(!(bool)Ask("Busy")&&!(bool)GetPass("Running")&&
            !T.projectile.Take(T.maxProjectiles).Any(p=>p?.active==true),"Encounter: no fight in progress");
        Check(device!=null&&batch!=null&&target!=null&&font!=null,"Encounter requires private FNA + combat typeface");
        var oldFonts=Terraria.GameContent.FontAssets.CombatText;
        var oldNumbers=T.combatText.ToArray();
        var display=ModContent.GetInstance<global::Aftertides.Display>();
        var config=ModContent.GetInstance<EncounterOptics>();
        Check(config!=null&&display!=null,"Encounter: client configs loaded");
        Check(!new EncounterOptics().OpenWaters,"native feedback must be off by default");
        var water=ModContent.GetInstance<Breakwater>();
        Type fx=ProgramType("TideFX"),particles=ProgramType("CustomParticleSystem");
        const BindingFlags Instance=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        object Field(object o,string name)=>o.GetType().GetProperty(name,Instance)?.GetValue(o)
            ??o.GetType().GetField(name,Instance)!.GetValue(o);
        int Meter(Type t,string k)=>(int)t.GetProperty(k,LocalStatic)!.GetValue(null);
        Array pool=(Array)typeof(Breakwater).GetField("pool",LocalStatic)!.GetValue(null);
        int Hits()=>pool.Cast<object>().Count(v=>(float)Field(v,"Size")>0);
        string Source()=>pool.Cast<object>().Where(v=>(float)Field(v,"Size")>0)
            .Select(v=>Field(v,"Source").ToString()).FirstOrDefault()??"none";
        Array queue=(Array)fx.GetField("entries",LocalStatic)!.GetValue(null);
        int Cards(string name){
            int n=0,used=Meter(fx,"Count");
            for(int i=0;i<used;i++)if(Field(queue.GetValue(i),"shape").ToString()==name)n++;
            return n;
        }
        var route=typeof(Crossing).GetProperty("Route",LocalStatic);
        var storm=typeof(Crossing).GetField("Storm",LocalStatic);
        var port=(Vector2[])GetPass("Quays");
        var quay=port[2];int oldRoute=(int)GetPass("Route");
        var oldStorm=(bool)GetPass("Storm");
        int stock=ActiveStat("Stock");
        var live=T.player[0];var before=actor;
        var camera=T.screenPosition;
        uint sourceTick=T.GameUpdateCount;
        var visual=T.timeForVisualEffects;var global=T.GlobalTimeWrappedHourly;
        int me=T.myPlayer,w0=T.screenWidth,h0=T.screenHeight;
        float volume=T.soundVolume;
        var matrix=T.GameViewMatrix;
        bool dim=display.LowFlash,quiet=display.QuietTrails,enabled=config.OpenWaters;
        var fail=new List<string>();
        using var take=new WildTake(this);
        bool strict=take.Enabled||Environment.GetEnvironmentVariable("AFTERTIDES_ENCOUNTER_FAST")!="1";
        var slots=Enumerable.Range(5,T.maxNPCs-6).Where(i=>!T.npc[i].active)
            .GroupBy(k=>k&1).OrderBy(g=>g.Key).Select(g=>g.First()).ToArray();
        Check(slots.Length==2,"Encounter: free even and odd slots");
        var saved=slots.Select(i=>T.npc[i]).ToArray();
        int tx=0,ty=0;
        bool Blank(int x,int y){
            for(int dx=-17;dx<=19;dx++)for(int dy=-7;dy<14;dy++){
                var t=T.tile[x+dx,y+dy];
                if(t.HasTile||t.WallType>0||t.LiquidAmount>0||t.HasActuator||t.RedWire||t.BlueWire||t.GreenWire||
                   t.YellowWire||t.IsActuated||t.TileColor!=0||t.WallColor!=0)return false;
            }
            return true;
        }
        for(int y=102;y<160&&tx==0;y+=7)for(int dx=-320;dx<420;dx+=24){
            int x=T.spawnTileX+dx;
            if(!WorldGen.InWorld(x,y,33)||!Blank(x,y))continue;
            tx=x;ty=y;break;
        }
        Check(tx!=0,"Encounter: private sky patch");
        var touched=new HashSet<Point>();
        Tile Cell(int dx,int dy){
            Check(dx>=-17&&dx<=19&&dy>=-7&&dy<14,"Encounter bounds");
            var point=new Point(tx+dx,ty+dy);touched.Add(point);
            return T.tile[point.X,point.Y];
        }
        void Erase(){foreach(var view in touched)T.tile[view.X,view.Y].ClearEverything();touched.Clear();}
        var center=new Vector2(tx*16+8,ty*16+8);
        int updates=0,frames=0,peak=0,peakParticles=0,records=0,bright=0;
        int releases=0,windups=0,passages=0,crashes=0,negative=0,wounds=0,shots=0,mechanisms=0;
        int clock=3700,theme=4,reactionTicks=0;
        var measure=new TideWitness(fx);
        void Tick(){AdvanceClock(++clock);}
        void Local(bool on){
            T.myPlayer=on?0:255;T.netMode=on?NetmodeID.SinglePlayer:NetmodeID.Server;T.dedServ=!on;
        }
        void ResetRoom(){
            Local(false);
            measure.Topic="";
            water.OnWorldUnload();Call(fx,"Reset");
            Erase();foreach(int i in slots)T.npc[i]=new NPC(){whoAmI=i,active=false};
            for(int i=0;i<T.maxProjectiles;i++)if(T.projectile[i].active)T.projectile[i].active=false;
            route.SetValue(null,-1);storm.SetValue(null,false);port[2]=center;
            actor=JipPlayer(0,"Slackwater",center,false);T.screenPosition=center-new Vector2(W/2,H/2);
            T.myPlayer=0;ActorTextures();T.myPlayer=255;
            display.LowFlash=display.QuietTrails=config.OpenWaters=false;
            Tick();
        }
        void Case(string label,Action run){
            try{ResetRoom();run();Write("BREAKWATER "+label+" PASS");}
            catch(Exception e){fail.Add(label);Write("BREAKWATER "+label+" FAIL "+e);}
            finally{take.End();Local(false);water.OnWorldUnload();Call(fx,"Reset");device.SetRenderTarget(null);}
        }
        NPC New(int type,int slot=0){
            Local(false);
            int index=slots[slot];
            var n=T.npc[index]=new NPC();
            n.SetDefaults(type);n.whoAmI=index;n.target=0;n.active=true;
            n.Center=center-new Vector2(128,126);
            return n;
        }
        NPC Guardian(int k,bool gale,int extra=0){
            theme=extra!=0?19:k switch{0=>4,1=>9,2=>11,_=>17};
            route.SetValue(null,theme);
            storm.SetValue(null,gale);
            var n=New(ModContent.NPCType<UndertowShade>(),gale?1:0);
            n.ai[0]=(int)GetPass("Session");n.ai[1]=0;n.ai[2]=k;n.ai[3]=theme;
            n.ModNPC.OnSpawn(new EntitySource_WorldEvent());
            n.velocity=new Vector2(2,-1);
            return n;
        }

        (int count,int sparks,int ribbons,int motes) Frame(string tag,NPC keeper=null,Projectile bolt=null,bool light=false,Color? texture=null)
        {
            bool server=T.dedServ;
            Local(true);
            device.SetRenderTarget(target);device.Clear(light?new Color(243,234,209):new Color(18,34,57));
            int used,cores,ribbons;
            try{
                batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
                try{
                    if(!light&&(take.Active||!string.IsNullOrEmpty(tag)))TideWindow.Passage(batch,W,H,T.screenPosition,theme,clock/60f,1);
                    // The tile and its release stay in the same fixed camera.
                    // Read the installed tile frames; no invented emitter art.
                    if(take.Active)foreach(Point at in touched)
                    {
                        var cell=T.tile[at.X,at.Y];
                        if(!cell.HasTile || cell.IsTileInvisible)continue;
                        var art=FieldNative("Tiles_"+cell.TileType);
                        int u=cell.TileFrameX,v=cell.TileFrameY;
                        if(art!=null&&u>=0&&v>=0&&u+16<=art.Width&&v+16<=art.Height)
                            batch.Draw(art,new Vector2(at.X*16,at.Y*16)-T.screenPosition,
                                new Rectangle(u,v,16,16),Color.White);
                    }
                    water.PostDrawTiles();
                    if(keeper!=null){
                        Check(!NPCLoader.PreDraw(keeper,batch,T.screenPosition,Color.White),"NPC uses its own animation");
                        NPCLoader.PostDraw(keeper,batch,T.screenPosition,Color.White);
                    }
                    if(bolt!=null){
                        Color color=texture??Color.White;
                        if(ProjectileLoader.PreDraw(bolt,ref color))NativeShot(bolt,ref color);
                        ProjectileLoader.PostDraw(bolt,color);
                    }
                }finally{batch.End();}
                used=Meter(fx,"Count");cores=Cards("ImpactStar");ribbons=Cards("NoiseRibbon");
                peak=Math.Max(peak,used);frames++;
                var blend=device.BlendState;var depth=device.DepthStencilState;var raster=device.RasterizerState;
                var tex0=device.Textures[0];var tex1=device.Textures[1];var s0=device.SamplerStates[0];var s1=device.SamplerStates[1];
                measure.Before(clock,used,!light&&string.IsNullOrEmpty(tag));
                Call(fx,"Flush",device,Matrix.Identity);
                Check(Meter(fx,"Count")==0&&Meter(fx,"Overflow")==0&&device.BlendState==blend&&
                    device.DepthStencilState==depth&&device.RasterizerState==raster&&
                    device.Textures[0]==tex0&&device.Textures[1]==tex1&&device.SamplerStates[0]==s0&&device.SamplerStates[1]==s1,
                    "encounter flush / device state");
                batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
                try{DrawTestActor();}finally{batch.End();}
            }finally{device.SetRenderTarget(null);Local(!server);}
            measure.After(target);
            if(!light)take.Add(clock,keeper,bolt,cores);
            if(!string.IsNullOrEmpty(tag)){
                using var file=File.Create(Log+"FNA\\Breakwater_"+tag+".png");
                target.SaveAsPng(file,W,H);records++;
            }
            int motes=Meter(particles,"Alive");
            peakParticles=Math.Max(peakParticles,motes);
            if(light)bright++;
            return (used,cores,ribbons,motes);
        }
        void Empty(){
            take.End();
            for(int i=0;i<44;i++)Tick();
            var result=Frame(null);
            Check(result.count==0&&result.motes==0&&Hits()==0,"stale cards or motes "+result);
        }

        void Clock(int k,bool gale){
            var n=Guardian(k,gale);
            take.Begin("WildKeepers",(gale?"storm":"calm")+k);
            int length=new[]{138,158,184,209}[k];
            var image=maps[(string)Field(n.ModNPC,"Sheet")];
            Check(image.Width==64&&image.Height==1024&&T.npcFrameCount[n.type]==16,"body atlas "+k);
            var pixels=new Color[image.Width*image.Height];
            image.GetData(pixels);
            uint posed=0;
            var pins=ProgramType("KeeperPins");
            int hitCount=0,warns=0,cores=0,contacts=0;
            float error=0;
            for(int t=0;t<length;t++){
                Tick();
                Vector2 was=actor.Center;
                actor.Center=center+new Vector2(56*MathF.Sin((t+1)*.061f),26*MathF.Sin((t+1)*.083f));
                actor.velocity=actor.Center-was;
                actor.direction=actor.velocity.X>0?1:-1;
                Vector2 c=n.Center;
                var (next,start,end)=LegacyGuard(k,t,n,actor,gale);
                // NPC.UpdateNPC_Inner's post-AI x-only drift trim (double compare).
                if((double)MathF.Abs(next.X)<.005)next.X=0;
                bool biting=start>=0&&t>=start&&t<end;
                bool charge=start>=0&&t<start;
                int offset=t-start;
                bool beep=charge&&offset>=-2;
                bool flare=biting&&offset<3;
                Local(false);n.UpdateNPC(n.whoAmI);updates++;
                int slot=0;
                bool now=n.ModNPC.CanHitPlayer(actor,ref slot);
                if(now)hitCount++;
                Check(n.active&&(int)n.ai[1]==t+1&&biting==now,$"contact {t}, {now} expected {biting}");
                int cell=(int)Field(n.ModNPC,"Cell");
                int pose=charge?1:biting?2:start>=0&&t>=end&&t-end<12?3:0;
                Check(cell>=0&&cell<16&&cell/4==pose,$"wrong posture k={k} t={t} expected={pose}, live cel={cell}");
                if(biting&&MathF.Abs(n.velocity.X)>.08f)
                    Check(n.spriteDirection==MathF.Sign(n.velocity.X),"turned attack toward player behind");
                bool unseen=(posed&(1u<<cell))==0;
                if(unseen)
                {
                    var sockets=Call(pins,"At",k,cell);
                    bool Anchored(string name)
                    {
                        Vector2 v=(Vector2)Field(sockets,name);
                        int x=(int)(32-v.X),y=(int)(32+v.Y);
                        return (uint)x<64&&(uint)y<64&&pixels[cell*4096+y*64+x].A>127;
                    }
                    Check(Anchored("First")&&Anchored("Second")&&(k!=3||Anchored("Lure")),"detached anatomy "+k+"."+cell);
                    posed|=1u<<cell;
                }
                error=Math.Max(error,Vector2.Distance(n.velocity,next));
                Check(error<.001f,$"legacy velocity {t} {n.velocity} != {next}");
                if(t>0)Check(Vector2.Distance(n.oldPos[1]+new Vector2(n.width/2,n.height/2),c)<.035f,$"physical history {t} {n.oldPos[1]} + {n.width/2},{n.height/2} vs {c}");
                Check(Vector2.Distance(n.Center,c+n.velocity)<.04f,"inactive hidden displacement "+t);
                bool photo=(start>=0&&offset is -17 or -3 or -1 or 0 or 3 or 9)||t==24||unseen;
                string prefix=(gale?"Gale":"Calm")+k+"_"+t.ToString("000");
                if(!strict&&!photo&&!beep&&!flare&&!charge&&!biting)continue;
                measure.Topic=charge||biting?(gale?"gale":"calm")+k+"."+start+(charge?".wind":".live"):"";
                var r=Frame(photo?prefix:null,n);
                if(charge){
                    Check(r.ribbons>=2&&r.count>=6,$"warn {k}/{t} "+r);
                    warns++;
                }
                if(biting){
                    Check(r.ribbons>=1,$"measured body history {k}/{t} "+r);
                    if(n.Hitbox.Intersects(actor.Hitbox))contacts++;
                }
                Check(r.sparks==(beep||flare?1:0),$"core gate {k}/{t}: "+r);
                if(beep)windups++;
                if(flare){Check(r.motes>0,"release has particles");cores++;releases++;}
                if(start>=0&&offset is -3 or 0 or 5){
                    display.LowFlash=display.QuietTrails=true;
                    var b=Frame("Light"+prefix,n,null,true);
                    display.LowFlash=display.QuietTrails=false;
                    Check(b.motes==r.motes,"duplicate emit on same-tick redraw");
                    if(charge)Check(b.ribbons>=2,"comfort preview missing");
                }
            }
            if(k==2)
            {
                // The second bell stroke has only three recovery ticks left
                // before the next pass. Ensure recoil survives the wrap, with
                // no new collision or false white flash on re-entry.
                for(int t=0;t<10;t++)
                {
                    Tick();Local(false);n.UpdateNPC(n.whoAmI);updates++;
                    int cell=(int)Field(n.ModNPC,"Cell"),slot=0;
                    Check(!n.ModNPC.CanHitPlayer(actor,ref slot)&&cell/4==(t<9?3:0),"post-loop bell recovery "+t);
                    bool unseen=(posed&(1u<<cell))==0;
                    posed|=1u<<cell;
                    measure.Topic="";
                    Check(Frame(unseen?(gale?"Gale":"Calm")+k+"_wrap"+t:null,n).sparks==0,"unexpected wrap flash");
                }
            }
            Check(posed==0xffff,"unseen posture "+k+" "+posed.ToString("X"));
            Write($"ANATOMY {k} gale={gale} actual 16/16 cells, posture and heading checked");
            int expected=k switch {0=>28,1=>25,2=>44,_=>71};
            Check(hitCount==expected&&warns==(k==2?60:k==3?47:30)&&cores==(k<2?3:6),"attack windows");
            take.End();
            int prev=(int)n.ai[0];n.ai[0]=prev+1;Tick();
            Check(Frame(null,n).count==0,"stale crossing paints");
            n.ai[0]=prev;n.IsABestiaryIconDummy=true;Tick();
            Check(Frame(null,n).count==0,"bestiary paints");
            n.IsABestiaryIconDummy=false;n.active=false;
            Empty();passages++;
            Write($"CLOCK {k} gale={gale} {length} NPC.UpdateNPC; contact ticks={hitCount}, overlaps={contacts}; charge={warns} blast={cores}, max drift={error:F7}");
        }

        void SweepHit(string label,int duration,NPC body=null,Vector2? wound=null)
        {
            measure.Topic=label;
            take.Begin("WildMarks",label);
            take.WorldMark=wound;
            int energy=0,shards=0;
            for(int age=0;age<=duration+3;age++){
                if(age>0)
                {
                    Tick();
                    if(body!=null)
                    {
                        Local(false);
                        body.UpdateNPC(body.whoAmI);reactionTicks++;
                        Local(true);
                    }
                }
                var m=Frame(age is 0 or 4 or 10?label+"_"+age.ToString("00"):null,body);
                Check(m.sparks==(age<3?1:0),$"{label} age {age} wrong core {m}");
                if(age<3){energy+=m.sparks;Check(m.motes>0&&m.count>=4,"impact materials "+m);}
                if(age==0)shards=m.motes;
                if(age is 1 or 2)Check(m.motes==shards,"repeated impact spray "+label);
            }
            Check(energy==3&&Hits()==0,"retire "+label);
            Empty();wounds++;
        }
        void GuardDamage(int kind,bool fatal){
            var n=Guardian(kind,false,1);
            n.Center=center+new Vector2(-61,4);n.ai[1]=kind==2&&fatal?154:14;
            n.UpdateNPC(n.whoAmI);
            Local(true);Tick();
            var hit=new NPC.HitInfo{Damage=fatal?n.life+80:13,HitDirection=-1,Crit=kind==1};
            int before=n.life;
            n.StrikeNPC(hit,false,true);
            Check(n.life<before&&fatal==(n.life<=0),"actual NPC strike outcome");
            Check(Hits()==1&&Source()=="Keeper","missing local guard impact");
            if(!fatal){
                var again=hit;NPCLoader.HitEffect(n,in again);
                Check(Hits()==1,"repeat NPC effect dedup");
            }
            SweepHit((fatal?"Sink":"Cut")+kind,fatal?25:16,fatal?null:n,n.Center);
            crashes++;
        }
        void Contact(int type,bool open,string expect,bool shade=false){
            NPC n=shade?Guardian(0,false):New(type);
            n.Center=center-new Vector2(15,2);
            if(shade){
                n.Center=center-new Vector2(87,0);n.ai[1]=78;
                for(int i=0;i<8;i++){Tick();n.UpdateNPC(n.whoAmI);}
            }
            config.OpenWaters=open;
            var check=typeof(Player).GetMethod("Update_NPCCollision",Instance,null,Type.EmptyTypes,null)!.CreateDelegate<Action<Player>>();
            Local(true);Tick();
            int hp=actor.statLife;check(actor);
            Write($"BODY {(shade?"Keeper":type)} open={open} hp {hp}>{actor.statLife} rarity={n.rarity} source={Source()}");
            Check(actor.statLife<hp,"real body collision missed");
            Check(Source()==expect,"contact source "+expect);
            if(expect=="none"){Check(Frame(null).count==0,"opt-out draw");negative++;return;}
            SweepHit(expect+"Body",expect=="Rare"?20:16,shade?n:null);
        }
        void Ignore(string label,Player.HurtInfo hit){
            Local(true);Tick();PlayerLoader.OnHurt(actor,hit);
            Check(Hits()==0&&Frame(null).count==0,label);negative++;
        }
        void Filter(){
            var n=New(NPCID.Zombie);
            var boss=New(NPCID.EyeofCthulhu,1);
            config.OpenWaters=true;
            var impact=new Player.HurtInfo{DamageSource=PlayerDeathReason.ByNPC(n.whoAmI),Damage=13,HitDirection=1};
            Ignore("boss running",impact);
            boss.active=false;impact.PvP=true;Ignore("PvP",impact);impact.PvP=false;
            impact.DamageSource=PlayerDeathReason.ByOther(2);Ignore("no actual lava",impact);
            impact.DamageSource=PlayerDeathReason.ByOther(3);Ignore("no actual thorns",impact);
            impact.DamageSource=PlayerDeathReason.ByOther(0);Ignore("fall",impact);
            impact.DamageSource=PlayerDeathReason.ByOther(1);Ignore("drowning",impact);
            var ghost=Guardian(1,false);ghost.ai[0]++;
            impact.DamageSource=PlayerDeathReason.ByNPC(ghost.whoAmI);Ignore("expired keeper",impact);
            ghost.ai[0]--;Ignore("non-damaging keeper",impact);
            var unarmed=New(NPCID.Bunny);
            impact.DamageSource=PlayerDeathReason.ByNPC(unarmed.whoAmI);Ignore("friendly",impact);
            Local(true);
            var other=T.player[1];try{
                var visitor=JipPlayer(1,"Observer",center,false);
                var foe=New(NPCID.Zombie);
                Local(true);
                impact.DamageSource=PlayerDeathReason.ByNPC(foe.whoAmI);
                PlayerLoader.OnHurt(visitor,impact);Check(Hits()==0,"foreign hurt");negative++;
                PlayerLoader.OnHurt(actor,impact);Check(Hits()==1&&Source()=="Common","permitted control");
                config.OpenWaters=false;
                Check(Frame(null).count==0&&Hits()==0,"disable while impact exists");negative++;
            }finally{T.player[1]=other;}
        }
        void Terrain(bool lava){
            config.OpenWaters=true;
            var t=Cell(0,1);
            if(lava){t.LiquidType=LiquidID.Lava;t.LiquidAmount=255;}
            else t.ResetToType(TileID.Spikes);
            Local(true);Tick();int hp=actor.statLife;
            if(lava){
                Check(Collision.LavaCollision(actor.position,actor.width,actor.height),"test lava must touch");
                actor.Hurt(PlayerDeathReason.ByOther(2),44,0);
            }else{
                var tile=Collision.HurtTiles(actor.position,actor.width,actor.height,actor);
                Check(tile.type==TileID.Spikes&&tile.x==tx&&tile.y==ty+1,"verified spike position");
                typeof(Player).GetMethod("ApplyTouchDamage",Instance)!.Invoke(actor,new object[]{tile.type,tile.x,tile.y});
            }
            Write($"TERRAIN lava={lava} hp {hp}>{actor.statLife} source={Source()}");
            Check(actor.statLife<hp&&Source()==(lava?"Lava":"Thorn"),"terrain hit");
            SweepHit(lava?"Lava":"Spike",lava?20:16);
        }

        void WireShot(bool enabled){
            config.OpenWaters=enabled;
            int x=enabled?-13:-11;
            Tile plate=Cell(x-1,0);plate.RedWire=true;
            Tile block=Cell(x,0);block.ResetToType(TileID.Traps);
            block.RedWire=true;block.TileFrameX=18;block.TileFrameY=0;
            Local(true);Tick();
            Wiring.TripWire(tx+x-1,ty,1,1);
            var p=T.projectile.Take(T.maxProjectiles).Single(a=>a.active&&a.type==ProjectileID.PoisonDart);
            int life=actor.statLife;
            int samples=0,trail=0;
            Write($"MECH spawn {p.type} speed={p.velocity} hostile={p.hostile} trap={p.trap} owner={p.owner}");
            if(enabled)take.Begin("WildMarks","tripwire");
            for(int t=0;t<=36&&p.active&&actor.statLife==life;t++){
                var r=Frame(enabled&&t is 0 or 5 or 13?"Wired_"+t.ToString("00"):null,null,p);
                if(!enabled)Check(r.count==0&&r.motes==0,"unrequested trap graphics");
                else{
                    if(t<3)Check(r.sparks==1&&r.motes>=1,"mechanism release "+t+" "+r);
                    if(t>=3)Check(r.sparks==0,"long trap flash");
                    if(t>=2&&r.ribbons>0)trail++;
                }
                Tick();p.Update(p.whoAmI);samples++;
            }
            Write($"MECH open={enabled} real TripWire -> {samples} Projectile.Update, moving wake={trail}, hp {life}>{actor.statLife} source={Source()}");
            Check(actor.statLife<life&&Source()==(enabled?"Dart":"none"),"mechanism damage and opt-in");
            if(enabled){
                Check(trail>=3,"real dart path");
                SweepHit("DartBody",16);
            }else negative++;
            shots++;
        }

        void Machine(int index)
        {
            // Native launch, not a hand-moved projectile. Probe the three
            // types of loose boulder by removing support in the empty patch.
            int id=index switch{
                1=>ProjectileID.PoisonDartTrap,2=>ProjectileID.FlamethrowerTrap,
                3=>ProjectileID.SpikyBallTrap,4=>ProjectileID.SpearTrap,5=>ProjectileID.VenomDartTrap,
                6=>ProjectileID.GeyserTrap,7=>ProjectileID.Boulder,8=>ProjectileID.BouncyBoulder,_=>ProjectileID.LifeCrystalBoulder
            };
            string kind=index switch{1 or 4 or 5=>"Dart",2 or 6=>"Jet",3=>"Ball",_=>"Boulder"};
            config.OpenWaters=true;Local(true);
            int x=-8,y=index<7?index*2-6:-2;
            // Pre-position a still target at the measured native lane BEFORE
            // triggering the mechanism. Never move either participant to hit.
            actor.Center=center+(index switch{
                1 or 5=>new Vector2(102,16*y),
                2=>new Vector2(52,-35),
                // ID 185 receives fresh native ±1 px/tick vertical scatter.
                // At 55 px the unmodified trajectories of the fastest high
                // and slowest low arcs still overlap a single standing actor.
                3=>new Vector2(-59,8),
                4=>new Vector2(8,32),
                6=>new Vector2(-120,-37),
                _=>new Vector2(-121,83)
            });
            Vector2 actorStart=actor.Center;
            if(index<7){
                Tile wire=Cell(x-1,y);wire.RedWire=true;
                Tile mechanism=Cell(x,y);
                if(index==6){
                    mechanism.ResetToType(TileID.GeyserTrap);
                    mechanism.TileFrameX=mechanism.TileFrameY=0;
                    var twin=Cell(x+1,y);twin.ResetToType(TileID.GeyserTrap);twin.TileFrameX=18;twin.TileFrameY=0;
                }else{
                    mechanism.ResetToType(TileID.Traps);
                    mechanism.TileFrameX=(short)(index is 3 or 4?72:18);
                    mechanism.TileFrameY=(short)(index*18);
                }
                mechanism.RedWire=true;
                Wiring.TripWire(tx+x-1,ty+y,1,1);
            }else{
                ushort material=index switch{7=>TileID.Boulder,8=>TileID.BouncyBoulder,_=>TileID.LifeCrystalBoulder};
                for(int j=0;j<2;j++)for(int k=0;k<2;k++){
                    Tile block=Cell(x+j,y+k);block.ResetToType(material);
                    block.TileFrameX=(short)(18*j);block.TileFrameY=(short)(18*k);
                }
                // Dedicated test worlds have no Main.Map. Preserve the entire
                // support / frame / TileBreak pipeline, skipping only minimap
                // invalidation on this disposable blank strip.
                bool map=T.mapEnabled,locked=WorldGen.destroyObject;
                try{
                    if(T.Map==null)T.mapEnabled=false;
                    WorldGen.Check2x2(tx+x,ty+y,material);
                }finally{T.mapEnabled=map;WorldGen.destroyObject=locked;}
            }
            Projectile Of(int key)=>T.projectile.Take(T.maxProjectiles).FirstOrDefault(p=>p.active&&p.type==key);
            var shot=Of(id);
            Check(shot!=null,"native link #"+index+" expected "+id+" got "+string.Join(",",T.projectile.Take(T.maxProjectiles).Where(p=>p.active).Select(p=>p.type)));
            int hp=actor.statLife;
            if(index==2){
                Check(!shot.hostile&&shot.alpha==255&&Frame(null,null,shot).count==0,"emitter must be invisible");
                for(int f=0;f<11&&Of(ProjectileID.FlamesTrap)==null;f++){shot.Update(shot.whoAmI);Tick();}
                shot=Of(ProjectileID.FlamesTrap);
                Check(shot!=null,"native 187 -> 188");
            }
            bool certified=shot.TryGetGlobalProjectile<TrapTrace>(out var gt)&&(bool)Field(gt,"linked");
            Write($"TRAP {index} actual id={shot.type} position={shot.Center-center} velocity={shot.velocity} alpha={shot.alpha} hide={shot.hide} hostile={shot.hostile} trap={shot.trap} verified={certified}");
            Check(certified,"source not recognised #"+index);
            take.Begin("WildMarks","trap"+index);
            measure.Topic="machine"+index+".flight";
            int active=0,lanes=0,invisible=0;
            for(int f=0;f<52&&shot.active&&hp==actor.statLife;f++){
                var picture=Frame(f is 0 or 6 or 10?"Trap"+index+"_"+f.ToString("00"):null,null,shot);
                if(shot.hide||shot.alpha>=240){invisible++;Check(picture.count==0,"transparent parent conveyed no trace");}
                else{
                    active++;
                    if(picture.ribbons>0)lanes++;
                }
                Tick();
                shot.Update(shot.whoAmI);
                Check(actor.Center==actorStart,"stationary mechanism target #"+index);
            }
            Write($"TRAP {index} visible={active} with wake={lanes} hidden={invisible} hp {hp}>{actor.statLife} source={Source()}");
            if(active>3)Check(lanes>=1,"visible mechanism had no history #"+index);
            Check(hp>actor.statLife&&Source()==kind,"genuine overlap and expected mechanism injury #"+index);
            if(index==6){
                var injury=pool.Cast<object>().Single(v=>(float)Field(v,"Size")>0);
                Vector2 mark=(Vector2)Field(injury,"At");
                Write($"GEYSER receiver {mark-actor.Center}, moving centre {shot.Center-actor.Center}");
                Check(mark.Y>=actor.Bottom.Y-1,"geyser entered through feet");
            }
            measure.Topic="machine"+index+".hit";
            Check(Frame("Trap"+index+"_contact",null,shot.active?shot:null).sparks==1,"impact flash #"+index);
            for(int j=1;j<22;j++)
            {
                Tick();
                if(shot.active)shot.Update(shot.whoAmI);
                var m=Frame(null,null,shot.active?shot:null);
                Check(actor.Center==actorStart,"stationary aftermath #"+index);
                Check(m.sparks==(j<3?1:0),"impact retirement");
            }
            Empty();
            mechanisms++;
        }
        void Comfort()
        {
            int normal=0;
            for(int i=0;i<=1;i++){
                if(i!=0)ResetRoom();
                display.QuietTrails=display.LowFlash=i==1;
                var n=Guardian(1,true);
                n.ai[1]=101;n.Center=center-new Vector2(168,80);
                for(int j=0;j<11;j++){
                    Tick();Local(false);n.UpdateNPC(n.whoAmI);
                    var seq=Frame(j is 2 or 6 or 9?"Quiet"+i+"_"+j.ToString("00"):null,n,null,true);
                    if(j<6)Check(seq.ribbons>=2,"quiet lane missing");
                    if(j==6){
                        if(i==0)normal=seq.motes;
                        else{
                            Write($"COMFORT independent release: {normal} -> {seq.motes} initial motes");
                            Check(seq.motes>0&&seq.motes<normal,"quiet not less");
                        }
                    }
                }
            }
            Empty();
        }

        void RejectShot(){
            config.OpenWaters=true;Local(true);Tick();
            int id=Projectile.NewProjectile(new EntitySource_Misc("EncounterProbe"),center-Vector2.UnitX*140,
                new Vector2(12,0),ProjectileID.PoisonDart,20,0);
            var p=T.projectile[id];
            Check(p.active&&p.trap&&p.hostile,"untrusted projectile setup");
            Check(Frame(null,null,p).count==0,"same ID with no native wiring");
            var hi=new Player.HurtInfo{DamageSource=PlayerDeathReason.ByProjectile(p.owner,p.whoAmI),Damage=15};
            Ignore("unknown trap origin",hi);
            p.active=false;
            var source=Cell(-8,0);source.ResetToType(TileID.Traps);
            id=Projectile.NewProjectile(new EntitySource_Wiring(tx-8,ty),center-Vector2.UnitX*126,
                new Vector2(12,0),ProjectileID.PoisonDart,20,0);
            p=T.projectile[id];
            Check(Frame(null,null,p,false,Color.Black).count==0,"invisible projectile disclosure");negative++;
            Tick();Tick();Check(Frame(null,null,p).sparks==0,"late entry replayed firing");negative++;
            T.screenPosition+=new Vector2(W*2,0);
            Check(Frame(null,null,p).count==0,"offscreen trap projection");negative++;
            T.screenPosition-=new Vector2(W*2,0);
            config.OpenWaters=false;
            Check(Frame(null,null,p).count==0,"disabled trace");negative++;
        }

        try{
            T.soundVolume=0;T.screenWidth=W;T.screenHeight=H;
            T.GameViewMatrix=new Terraria.Graphics.SpriteViewMatrix(device);
            for(int j=0;j<T.combatText.Length;j++)T.combatText[j]=new CombatText();
            Terraria.GameContent.FontAssets.CombatText=new[]{Supply(font),Supply(font)};
            Write("BREAKWATER isolated loader / projectile / native contact / FNA; no external clients.");
            for(int k=0;k<4;k++){
                Case("calm "+k,()=>Clock(k,false));
                Case("gale "+k,()=>Clock(k,true));
            }
            for(int k=0;k<4;k++){
                Case("chip "+k,()=>GuardDamage(k,false));
                Case("death "+k,()=>GuardDamage(k,true));
            }
            Case("local guard contact",()=>Contact(0,false,"Keeper",true));
            Case("native off",()=>Contact(NPCID.Zombie,false,"none"));
            Case("common",()=>Contact(NPCID.Zombie,true,"Common"));
            Case("rare",()=>Contact(NPCID.Tim,true,"Rare"));
            Case("filters",Filter);
            Case("spike",()=>Terrain(false));
            Case("lava",()=>Terrain(true));
            Case("untrusted and occluded",RejectShot);
            Case("trap off",()=>WireShot(false));
            Case("trap on",()=>WireShot(true));
            Case("independent comfort",Comfort);
            for(int j=1;j<=9;j++)Case("native mechanism "+j,()=>Machine(j));
            measure.Report(s=>Write(s),44);
            Write($"BREAKWATER mechanism matrix {mechanisms}/9 extra native types");
            Write($"BREAKWATER summary: {passages}/8 cycles, {updates} NPC.UpdateNPC + {reactionTicks} live reaction ticks, {releases} strike and {windups} warning cores; {crashes} StrikeNPC, {wounds} wound sequences, {shots} wired traps, {negative} exclusions.");
            Write($"BREAKWATER FNA {frames} frames, {bright} bright redraws, {records} samples, peak {peak} commands / {peakParticles} particles. Failed "+string.Join(", ",fail));
            const int clockTicks=2*(138+158+184+209)+2*10; // both bell loops +10 post-wrap ticks each
            const int woundTicks=5*(16+3); // 4 living chip targets, 1 moving shoulder-check
            Check(fail.Count==0&&passages==8&&updates==clockTicks&&reactionTicks==woundTicks&&wounds==14&&releases==36&&windups==24&&shots==2&&crashes==8&&mechanisms==9,"encounter aggregate");
        }finally{
            Local(false);Erase();
            for(int i=0;i<slots.Length;i++)T.npc[slots[i]]=saved[i];
            for(int i=0;i<T.maxProjectiles;i++)if(T.projectile[i].active)T.projectile[i].active=false;
            measure.Topic="";
            water.OnWorldUnload();Call(fx,"Reset");
            route.SetValue(null,oldRoute);storm.SetValue(null,oldStorm);port[2]=quay;
            typeof(Crossing).GetField("Stock",LocalStatic)!.SetValue(null,stock);
            T.player[0]=live;actor=before;
            Terraria.GameContent.FontAssets.CombatText=oldFonts;
            Array.Copy(oldNumbers,T.combatText,oldNumbers.Length);
            T.GameViewMatrix=matrix;AdvanceClock(unchecked((int)sourceTick));
            T.GlobalTimeWrappedHourly=global;T.timeForVisualEffects=visual;
            display.LowFlash=dim;display.QuietTrails=quiet;config.OpenWaters=enabled;
            T.myPlayer=me;T.screenWidth=w0;T.screenHeight=h0;T.screenPosition=camera;T.soundVolume=volume;
        }
        Check(Blank(tx,ty),"temporary trap patch cleanup");
    }

    // Reference equations from the old movement controller, kept outside the mod.
    static (Vector2 next,int first,int last) LegacyGuard(int k,int tick,NPC n,Player actor,bool gale)
    {
        Vector2 c=n.Center,p=actor.Center,v=n.velocity;
        float side=n.whoAmI%2==0?1:-1,top=gale?1.18f:1;
        (Vector2,int,int) Follow(Vector2 where,float cap,float rate=.1f){
            var delta=where-c;
            return(Vector2.Lerp(v,delta.SafeNormalize(Vector2.UnitY)*Math.Min(cap*top,delta.Length()*.082f),rate),-1,-1);
        }
        (Vector2,int,int) Dash(int start,int end,float speed,int lead=0){
            if(tick<start)v*=.83f;
            else if(tick==start)v=(p+actor.velocity*lead-c).SafeNormalize(Vector2.UnitY)*(speed*top);
            else if(tick>=end)v*=.945f;
            return(v,start,end);
        }
        if(k==0)return tick<48?Follow(p+new Vector2(side*171,-103+MathF.Sin(tick*.087f)*42),7):Dash(78,106,9);
        if(k==1)return tick<77?Follow(p+new Vector2(MathF.Cos(tick*.043f)*227,MathF.Sin(tick*.043f)*112-72),10):Dash(107,132,14,8);
        if(k==2){
            if(tick<55)return Follow(p+new Vector2(0,-193),13,.152f);
            if(tick<117)return Dash(85,111,15,3);
            return tick<133?Follow(p+new Vector2(143*side,-14),14,.19f):Dash(163,181,15);
        }
        if(tick<68)return Follow(p+new Vector2(side*266,-53),12);
        if(tick<135)return Dash(98,125,18,6);
        float a=(tick-135)*.076f;
        var turn=Follow(p+new Vector2(side*MathF.Cos(a)*151,MathF.Sin(a)*140),17,.18f);
        return(turn.Item1,152,196);
    }
}
