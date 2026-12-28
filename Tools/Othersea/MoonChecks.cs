// Runs against the actual mod in an isolated mainland after the final save.
// Capture the game calls that normally pass to native Effekseer and XAudio.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoMod.RuntimeDetour;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Aftertides;
using T=Terraria.Main;

namespace OtherseaCheck;
public sealed partial class Studio
{
    static bool Surge=>(bool)typeof(Moonfall).GetProperty("Running",All).GetValue(null);
    static Vector2 CacheAt=>(Vector2)typeof(Moonfall).GetProperty("Treasure",All).GetValue(null);
    static void Surf()=>ModContent.GetInstance<Moonfall>().PostUpdateEverything();
    static void Falling(Projectile q){
        q.ModProjectile.AI();
        var travel=Collision.TileCollision(q.position,q.velocity,q.width,q.height);
        q.position+=travel;
        if(travel!=q.velocity||--q.timeLeft<=0)q.Kill();
    }
    // Reuse the real boss and its internal transitions on the disposable
    // mainland. No graphics capture is needed for these edge cases.
    void MoonRoutes(Player p,NPC n,Vector2 ground){
        var crab=(MoonClaw)n.ModNPC;
        var type=typeof(MoonClaw);
        var enter=type.GetMethod("NextExchange",All);
        var next=type.GetMethod("Begin",All);
        var move=next.GetParameters()[0].ParameterType;
        void Attack(string name,int duration)=>next.Invoke(crab,
            new object[]{Enum.Parse(move,name),duration,n.Center,1});
        string State()=>Enum.GetName(move,(int)n.ai[0]);
        int Duration()=> (int)type.GetField("length",All).GetValue(crab);
        n.Center=ground-Vector2.UnitY*50;
        n.ai[3]=1;n.life=n.lifeMax*4/10;
        T.rand=new Terraria.Utilities.UnifiedRandom(417);
        string last="";
        var order=new HashSet<string>();
        for(int i=0;i<24;i++){
            enter.Invoke(crab,new object[]{p,1});
            var action=State();
            if(last==action)throw new Exception($"Repeated {action} on round {i}");
            if(action=="MoonfallCast"&&Duration()!=136)throw new Exception("early return wave");
            order.Add(last=action);
        }
        Require(order.SetEquals(new[]{"Cannon","Mortar","MoonfallCast"}),"all three openers in 24 decisions, no consecutive repeat");
        n.life=n.lifeMax/4;
        enter.Invoke(crab,new object[]{p,1});
        Require(State()=="MoonfallCast"&&Duration()==189,"quarter-health return wave");
        // Deserialize a late join just before the last outbound pair.
        n.ai[1]=102;
        var copy=new NPC();
        copy.SetDefaults(n.type);
        Array.Copy(n.ai,copy.ai,n.ai.Length);
        copy.Center=n.Center;
        using var data=new MemoryStream();
        using var w=new BinaryWriter(data);
        crab.SendExtraAI(w);w.Flush();data.Position=0;
        using var r=new BinaryReader(data);
        var peer=(MoonClaw)copy.ModNPC;
        peer.ReceiveExtraAI(r);
        Require(data.Position==data.Length&&
            new[]{"start","goal","length","overturned"}.All(key=>{
                var f=type.GetField(key,All);return Equals(f.GetValue(crab),f.GetValue(peer));
            }),"late join restores origin, landing, cast duration and interrupt");
        int x=(int)ground.X/16,y=(int)ground.Y/16;
        for(int k=1;k<=13;k++){
            var block=T.tile[x+21,y-k];
            block.ResetToType((ushort)ModContent.TileType<MirrorStone>());
        }
        Attack("Cannon",135);
        n.ai[1]=37;
        crab.AI();
        var jet=T.projectile.Single(q=>q.active&&q.ModProjectile is ClawJet);
        var wall=(x+21)*16;
        float end=jet.Center.X+jet.ai[0];
        Require(end<=wall&&end>=wall-8,"jet stops at first wall");
        for(int i=0;i<9;i++)jet.ModProjectile.AI();
        var behind=new Rectangle(wall+24,(int)jet.Center.Y-10,20,20);
        Require(jet.ModProjectile.Colliding(jet.Hitbox,behind)==false,"no damage beyond wall");
        jet.Kill();
        for(int k=1;k<=13;k++)T.tile[x+21,y-k].ClearEverything();
        Attack("MoonfallCast",136);
        n.ai[1]=21;
        crab.AI();
        var pillars=T.projectile.Where(q=>q.active&&q.ModProjectile is MoonShaft).ToArray();
        Require(pillars.Length==12,"normal moonlight has two incoming fronts");
        n.ai[1]=63;crab.AI();
        Require(T.projectile.Count(q=>q.active&&q.ModProjectile is MoonShaft)==13,"middle column arrives last");
        n.ai[1]=102;crab.AI();
        Require(T.projectile.Count(q=>q.active&&q.ModProjectile is MoonShaft)==13,"normal cast has no return wave");
        // Empty ground must never trap the boss in a buried state.
        for(int k=0;k<89;k++)T.tile[x,y+k].ClearEverything();
        type.GetMethod("Dive",All).Invoke(crab,new object[]{p,1});
        Require(State()=="Vault","missing terrain uses airborne route");
        Call("Moonfall","Stop");
        Require(!Surge&&!T.projectile.Any(q=>q.active&&q.ModProjectile is LunarCast),"wipe removes pending columns");
    }
    void MoonCheck(Player p,Point[] sites){
        var ground=Ledge(2,sites);
        // Extend both edges beyond the camera for the complete ground attack.
        for(int x=-105;x<=105;x++)for(int y=-28;y<4;y++){
            if(Math.Abs(x)<19)continue;
            var t=T.tile[(int)ground.X/16+x,(int)ground.Y/16+y];
            t.ClearEverything();
            if(y<0)continue;
            t.ResetToType((ushort)ModContent.TileType<MirrorStone>());
            t.TileFrameX=t.TileFrameY=2;
        }
        var system=ModContent.GetInstance<Moonfall>();
        var saved=new TagCompound();
        var previous=p.Center;
        if(g==null)Init();
        T.myPlayer=0;T.gameMenu=false;T.BackgroundEnabled=true;T.ColorOfTheSkies=Color.White;
        p.Bottom=ground;p.direction=1;p.velocity=Vector2.Zero;p.immune=true;p.statLife=500;p.dead=false;
        p.selectedItem=0;SetLight(p,false);
        Require((bool)Call("Moonfall","CanRing",p),"has lamp on mainland surface");
        var stone=ground.ToTileCoordinates();
        bool Shelf()=> (bool)Call("Moonfall","Shelf",stone.X,stone.Y);
        Require(Shelf(),"clean native ground can open");
        Tile floor=T.tile[stone.X,stone.Y];
        floor.TileFrameX|=16384;
        Require(!Shelf(),"lit ore protected");
        floor.TileFrameX=2;floor.TileFrameY|=16384;
        Require(!Shelf(),"ruin ore protected");
        floor.TileFrameY=2;floor.BlueWire=true;
        Require(!Shelf(),"mechanism protected");
        floor.BlueWire=false;floor.TileType=TileID.WoodBlock;
        Require(!Shelf(),"foreign construction protected");
        floor.TileType=(ushort)ModContent.TileType<MirrorStone>();
        Require(Shelf(),"recovered ledge");
        p.Center+=new Vector2(0,1400);
        Require(!(bool)Call("Moonfall","CanRing",p),"underground bell rejected");
        p.Bottom=ground;
        Inspect(p,4);
        Require(!Surge,"forged bell request refused");
        for(int i=0;i<419;i++)Surf();
        Require(!Surge,"first exploration grace");
        Surf();
        Require(Surge,"first surface sortie starts");
        for(int i=0;i<109;i++)Surf();
        Require(T.npc.Any(n=>n.active&&n.ModNPC is Forager),"surge spawns");
        p.dead=true;
        for(int i=0;i<245;i++)Surf();
        p.dead=false;
        Require(!Surge&&!T.npc.Any(n=>n.active&&n.ModNPC is Forager),"wipe cleanup");
        system.SaveWorldData(saved);system.ClearWorld();system.LoadWorldData(saved);
        for(int i=0;i<451;i++)Surf();
        Require(!Surge,"no forced retry on reload");
        p.inventory[3].SetDefaults(ModContent.ItemType<SplitBell>());p.selectedItem=3;
        Inspect(p,4);p.selectedItem=0;
        Require(Surge,"held bell starts retry");
        NPC n=null;
        int kills=0;
        for(int i=0;i<1300&&n==null;i++){
            Surf();
            foreach(var a in T.ActiveNPCs){
                if(a.ModNPC is MoonClaw)n=a;
                if(a.ModNPC is not Forager f)continue;
                if(kills==0){
                    var place=a.Center;a.Center=p.Center;
                    SetLight(p,true);
                    var h=a.GetIncomingStrikeModifiers(DamageClass.Generic,1);
                    f.ModifyIncomingHit(ref h);
                    Require(h.ToHitInfo(100,false,0).Crit,"lantern forces crit on tagged hunter");
                    SetLight(p,false);a.Center=place;
                }
                f.OnKill();a.active=false;kills++;
            }
        }
        Require(kills==15&&n!=null,"6+9 kills and a single duelist");
        if(Environment.GetEnvironmentVariable("OTHERSEA_MOON_ROUTES")=="1"){
            var rng=T.rand;
            try{MoonRoutes(p,n,ground);}
            finally{T.rand=rng;p.Center=previous;}
            return;
        }
        var fx=root+"/build/fx";Directory.CreateDirectory(fx);
        using var stream=File.Create(fx+"/moon.rgba");
        var frames=new List<List<object[]>>();
        int id=0;
        bool Play(string name,Vector2 at,Vector2 v,float scale){
            var x=at-T.screenPosition-new Vector2(W/2,H/2);
            if(!float.IsFinite(x.X+x.Y+v.X+v.Y+scale))throw new Exception($"Bad cue {name} at {frames.Count} {x} {v} {scale}");
            var ops=frames[^1];
            ops.Add(new object[]{++id,"play","Harbour/"+name,3,7,(int)T.GameUpdateCount,0});
            ops.Add(new object[]{id,"position",x.X,-x.Y});ops.Add(new object[]{id,"rotation",-v.ToRotation()});
            ops.Add(new object[]{id,"scale",scale,scale,scale});
            return true;
        }
        bool Special(string name,Vector2 at,int side,float scale){
            var x=at-T.screenPosition-new Vector2(W/2,H/2);
            var ops=frames[^1];
            ops.Add(new object[]{++id,"play","Moonfall/"+name,3,7,(int)T.GameUpdateCount,0});
            ops.Add(new object[]{id,"position",x.X,-x.Y});
            ops.Add(new object[]{id,"scale",name=="Skylight"?1:scale*side,name=="Riptide"?1:scale,
                name=="Skylight"||name=="Riptide"?1:scale});
            return true;
        }
        using var special=new Hook(typeof(MoonClaw).GetMethod("Fracture",All),(Func<string,Vector2,int,float,bool>)Special);
        void Sound(string name,Vector2 at,float gain)=>frames[^1].Add(new object[]{0,"sound",name,gain});
        using var emit=new Hook(TypeOf("Foredeck").GetMethod("Play",All),(Func<string,Vector2,Vector2,float,bool>)Play);
        using var hear=new Hook(TypeOf("DeckSound").GetMethod("Play",All),(Action<string,Vector2,float>)Sound);
        var clock=typeof(T).GetField("_gameUpdateCount",All);
        var lighting=new Terraria.DataStructures.TileDrawInfo();
        var pixels=new byte[W*H*4];
        T.screenPosition=ground-new Vector2(420,411);
        // Play the real launcher and resolve its four projectile substeps.
        // Keep the lamp in the bag. Do not synthesize an impact on a miss.
        p.inventory[4].SetDefaults(ModContent.ItemType<RainHarpoon>());
        p.selectedItem=4;
        p.gravDir=1;
        int impacts=0;
        int phase=-1,shards=0,spikes=0,far=0,live=0,rain=0;
        int lifted=0,heaves=0,stunned=0,passes=0,returnFrames=0;
        bool struck=false;
        int jetCount=0,jetTicks=0,shafts=0,shaftTicks=0,mines=0,bounces=0,breaches=0,hidden=0;
        int finish=-1,entered=0;
        float initial=0,goal=0;
        var moves=new HashSet<int>();
        for(int frame=0;frame<2100&&(finish<0||frame<finish+52);frame++){
            frames.Add(new List<object[]>());
            clock.SetValue(null,(uint)(1400+frame));
            Vector2 last=p.Center;
            int tick=frame-entered;
            float Slide(int from,int duration)=>MathHelper.SmoothStep(0,1,Math.Clamp((tick-from)/(float)duration,0,1));
            float Hop(int from,int duration,float height)=>height*MathF.Sin(MathF.PI*Math.Clamp((tick-from)/(float)duration,0,1));
            float jump=phase switch{
                14=>Hop(33,78,196), 1=>Hop(21,42,112), 2=>Hop(-15,42,112),
                16=>Hop(17,56,116), 17=>Hop(56,51,111), 11=>Hop(39,68,208),
                15=>Hop(9,41,83), _=>0
            };
            float run=phase switch{
                3=>MathHelper.Lerp(initial,-164,Slide(1,37)),
                5=>MathHelper.Lerp(initial,initial>0?-146:178,Slide(1,44)),
                17=>MathHelper.Lerp(initial,49,Slide(23,52)),
                18=>MathHelper.Lerp(initial,goal,Slide(13,42)),
                20=>initial+(initial>0?-76:76)*Slide(35,34),
                11=>MathHelper.Lerp(initial,goal,Slide(54,53)),
                12=>MathHelper.Lerp(initial,goal,Slide(57,26)),
                _=>initial
            };
            p.Bottom=ground+new Vector2(run,-jump);
            p.direction=p.Center.X>n.Center.X?-1:1;p.velocity=p.Center-last;
            bool lit=phase==3||heaves==2&&phase is 11 or 12;
            SetLight(p,lit);
            typeof(Lightkeeper).GetField("Focus",All).SetValue(p.GetModPlayer<Lightkeeper>(),0);
            ModContent.GetInstance<Othersea>().PreUpdatePlayers();
            // Finish the first breach and the second slam before advancing.
            if(phase==19&&breaches==1&&tick==41)n.life=n.lifeMax*43/100;
            if(phase==7&&heaves==1&&tick==19)n.life=n.lifeMax*22/100;
            if(frame==finish){
                n.life=0;n.ModNPC.HitEffect(default);n.ModNPC.OnKill();n.active=false;
            }
            if(n.active){
                n.UpdateNPC(n.whoAmI);
                if(n.ai[0] is 2 or 10 && Collision.SolidCollision(n.position,n.width,n.height))
                    throw new Exception($"Bite clipped terrain at {tick}");
                if(phase!=(int)n.ai[0]){
                    moves.Add(phase=(int)n.ai[0]);
                    entered=frame;
                    initial=run;
                    if(phase==19)breaches++;
                    if(phase==18)goal=initial>0?-192:207;
                    if(phase==11||phase==12){
                        float x=n.Center.X-ground.X;
                        goal=x+(x<0?1:-1)*(phase==12?274:heaves==0?194:91);
                    }
                    if(phase==9&&heaves==2)finish=frame+6;
                    Log($"Moon {frame} phase {phase} at {n.Center-ground} player {p.Center-ground}");
                }
                if(n.dontTakeDamage){
                    if(phase!=18)throw new Exception("armour stuck outside burrow");
                    hidden++;
                }
                if(n.ai[0]==11&&n.ai[1]==0)heaves++;
                if(n.ai[0]==12)stunned++;
                if(n.ai[0]==15&&n.ai[1]==0)passes++;
                if((n.ai[0]==11&&n.ai[1]==117)||(n.ai[0]==12&&n.ai[1] is 24 or 51)){
                    var aim=(n.Center+new Vector2(0,16)-p.Center).SafeNormalize(Vector2.UnitX*p.direction);
                    var item=p.HeldItem;
                    Projectile.NewProjectile(p.GetSource_Misc("MoonCheck"),p.Center,aim*item.shootSpeed,
                        item.shoot,item.damage,item.knockBack,p.whoAmI,1,item.useAnimation);
                }
                T.dedServ=false;
                foreach(var q in T.ActiveProjectiles)if(q.ModProjectile is ShoulderGun gun)gun.AI();
                T.dedServ=true;
                foreach(var q in T.ActiveProjectiles)if(q.ModProjectile is DeckRound bolt){
                    for(int i=0;i<=q.extraUpdates&&q.active;i++){
                        bolt.AI();
                        q.position+=Collision.TileCollision(q.position,q.velocity,q.width,q.height);
                        if(--q.timeLeft<=0){q.Kill();break;}
                        if(!q.Hitbox.Intersects(n.Hitbox))continue;
                        var h=n.GetIncomingStrikeModifiers(DamageClass.Ranged,p.direction);
                        n.ModNPC.ModifyIncomingHit(ref h);
                        var hit=h.ToHitInfo(q.damage,false,q.knockBack);
                        Require(hit.Crit==(heaves==2),"harpoon contacted shell on frame "+frame+", crit="+hit.Crit);
                        hit.HideCombatText=true;
                        int damage=n.StrikeNPC(hit);
                        T.dedServ=false;
                        bolt.OnHitNPC(n,hit,damage);
                        T.dedServ=true;
                        q.Kill();
                        impacts++;
                        struck=heaves==2;
                    }
                }
            }
            foreach(var q in T.ActiveProjectiles)if(q.ModProjectile is LunarCast cast){
                bool jet=cast is ClawJet;
                if(q.timeLeft==130){if(jet)jetCount++;else shafts++;}
                cast.AI();q.timeLeft--;
                if(!q.active)continue;
                var delta=jet?new Vector2(Math.Sign(q.ai[0])*32,0):new Vector2(0,-50);
                var mid=q.Center+delta;
                var contact=new Rectangle((int)mid.X-4,(int)mid.Y-4,8,8);
                var lane=contact;
                lane.Offset(jet?0:67,jet?-60:0);
                bool liveBeam=cast.CanDamage()!=false;
                if((cast.Colliding(q.Hitbox,contact)==true)!=liveBeam||cast.Colliding(q.Hitbox,lane)==true)
                    throw new Exception($"off-axis collision on {frame}");
                if(liveBeam){if(jet)jetTicks++;else shaftTicks++;}
            }
            foreach(var q in T.ActiveProjectiles)if(q.ModProjectile is SkipMine mine){
                if(q.timeLeft==160)mines++;
                mine.AI();
                var old=q.velocity;
                q.velocity=Collision.TileCollision(q.position,old,q.width,q.height);
                q.position+=q.velocity;
                if(q.velocity!=old){
                    if(mine.OnTileCollide(old))q.Kill();else bounces++;
                }
                if(--q.timeLeft<=0)q.Kill();
            }
            foreach(var q in T.ActiveProjectiles)if(q.ModProjectile is TideGlass glass){
                if(q.timeLeft==146)lifted++;
                glass.AI();q.timeLeft--;
                if(!q.active||glass.CanDamage()==false)continue;
                returnFrames++;
                var low=new Rectangle((int)q.Center.X-10,(int)ground.Y-42,20,42);
                if(glass.Colliding(q.Hitbox,low)==true||glass.Colliding(q.Hitbox,q.Hitbox)!=true)
                    throw new Exception("returning glass does not match its lane");
            }
            foreach(var q in T.ActiveProjectiles)if(q.ModProjectile is MoonShard shard){
                if(q.timeLeft==172)shards++;
                shard.AI();
                var travel=Collision.TileCollision(q.position,q.velocity,q.width,q.height);
                q.position+=travel;
                if(travel!=q.velocity||--q.timeLeft<=0)q.active=false;
            }
            foreach(var q in T.ActiveProjectiles)if(q.ModProjectile is MoonRain drop){
                if(q.timeLeft==156)rain++;
                Falling(q);
            }
            foreach(var q in T.ActiveProjectiles)if(q.ModProjectile is MoonSpine spine){
                if(q.timeLeft==110){
                    spikes++;
                    far=Math.Max(far,(int)Math.Abs(q.Center.X-n.Center.X));
                }
                spine.AI();
                q.timeLeft--;
                var victim=new Rectangle((int)q.Center.X-10,(int)q.Center.Y-48,20,42);
                bool collides=spine.Colliding(q.Hitbox,victim)==true;
                if(collides!=(q.ai[0]>=0&&q.ai[0]<12))throw new Exception("wrong crystal damage window");
                if(collides)live++;
            }
            if(n.ai[0]==12&&T.projectile.Any(q=>q.active&&q.ModProjectile is (TideGlass or MoonRain)))
                throw new Exception("interrupted tide remained active");
            T.dedServ=false;
            g.SetRenderTarget(target);g.Clear(Color.Black);
            NativeSky(2,frame);
            Call("OtherseaArt","Paint",batch,Matrix.Identity);
            batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null,null,Matrix.Identity);
            Ground(true,p,p.direction,0,frame,lighting);
            if(n.active)n.ModNPC.PreDraw(batch,T.screenPosition,Color.White);
            Color color=Color.White;
            foreach(var q in T.ActiveProjectiles)if(q.ModProjectile is LunarCast or SkipMine or MoonShard or MoonSpine or MoonRain or TideGlass or ShoulderGun or DeckRound)q.ModProjectile.PreDraw(ref color);
            Call("Moonfall","DrawTreasure",batch);
            batch.End();g.SetRenderTarget(null);
            target.GetData(pixels);stream.Write(pixels);
            T.dedServ=true;
        }
        File.WriteAllText(fx+"/w1.json",JsonSerializer.Serialize(new{width=W,height=H,units=100,leadIn=0,frames}));
        Log($"Moon {shards} shards, {id} effects, {moves.Count} actions");
        Log($"Tide {heaves} casts, {lifted} rising crystals, {returnFrames} airborne, {stunned} stagger frames, {passes} releases");
        Log($"Fault {spikes} eruptions, extent {far} px, {live} active frames, {rain} drops");
        Require(impacts==4&&struck&&heaves==2&&passes==1&&stunned==84&&returnFrames>0,"dark hit releases the wave, lit hit breaks the charge");
        Require(rain==22&&lifted==40&&spikes==60&&live==spikes*12,"spines, the two tidal fronts and one rain cycle");
        Log($"Arsenal {jetCount} jets {jetTicks} ticks, {shafts} shafts {shaftTicks} ticks, {mines} mines {bounces} rebounds, {breaches} breaches {hidden} hidden frames");
        Require(jetCount==6&&jetTicks==jetCount*16&&shafts==23&&shaftTicks==shafts*10,"single and twin jets, closing and returning moonlight");
        Require(mines==6&&bounces==6&&breaches==2&&hidden>0,"each shell bounced once and both breaches finished");
        Require(shards==102&&moves.Count>=19,"slams, eruptions, mine splits and uncancelled salvo");
        Require(!Surge&&CacheAt!=default&&!T.projectile.Any(q=>q.active&&q.ModProjectile is (LunarCast or SkipMine or MoonShard or MoonSpine or MoonRain or TideGlass)),"victory clears shards, opens pit");
        var loc=CacheAt;
        var lip=(loc+new Vector2(0,15)).ToTileCoordinates();
        for(int x=-1;x<=1;x++)for(int y=-2;y<0;y++)
            if(T.tile[lip.X+x,lip.Y+y].HasTile)throw new Exception("pit contains a solid tile");
        using var sync=new MemoryStream();
        using var w=new BinaryWriter(sync);system.NetSend(w);w.Flush();system.ClearWorld();
        sync.Position=0;
        using var r=new BinaryReader(sync);system.NetReceive(r);
        Require(CacheAt==loc&&sync.Position==6,"cache and event state for a late join");
        saved=new TagCompound();system.SaveWorldData(saved);system.ClearWorld();system.LoadWorldData(saved);
        Require(CacheAt==loc,"unopened cache survives reload");
        p.Center=loc;SetLight(p,false);Inspect(p);
        Require(CacheAt==loc,"cache remains in darkness");
        SetLight(p,true);Inspect(p);
        Require(CacheAt==default&&!(bool)Call("Moonfall","Open",p),"cache claimed once");
        // Actual tile overlay at world zoom with each independent ore flag.
        T.dedServ=false;
        T.screenPosition=ground-new Vector2(512,312);
        var detector=new Item(ModContent.ItemType<VeinCompass>());
        int row=stone.Y+5;
        for(int i=-1;i<=1;i++){
            var cell=T.tile[stone.X+i*4,row];
            if(i<=0)cell.TileFrameY|=16384;
            if(i>=0)cell.TileFrameX|=16384;
        }
        for(int take=0;take<2;take++){
            p.GetModPlayer<VeinSight>().ResetEffects();
            if(take==1)detector.ModItem.UpdateInventory(p);
            g.SetRenderTarget(target);g.Clear(Color.Black);
            var offset=T.drawToScreen?0:T.offScreenRange;
            batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null,null,Matrix.CreateTranslation(-offset,-offset,0));
            for(int i=-1;i<=1;i++)ModContent.GetInstance<MirrorStone>().PostDraw(stone.X+i*4,row,batch);
            batch.End();g.SetRenderTarget(null);
            var screen=new Color[W*H];target.GetData(screen);
            int amber=screen.Count(c=>c.R==255&&c.G==187),dew=screen.Count(c=>c.G==255&&c.B==229);
            Require(take==0?amber+dew==0:amber>100&&dew>100,"detector contours "+take+" amber="+amber+" jade="+dew);
        }
        T.dedServ=true;
        p.Center=previous;
    }
}
