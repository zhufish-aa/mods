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
            ops.Add(new object[]{id,"scale",scale*side,scale,scale});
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
        float crossAt=0;
        int passFrame=0;
        var moves=new HashSet<int>();
        for(int frame=0;frame<1110;frame++){
            int tick=frame-113;
            frames.Add(new List<object[]>());
            clock.SetValue(null,(uint)(1400+frame));
            Vector2 last=p.Center;
            float Slide(int from,int duration)=>MathHelper.SmoothStep(0,1,Math.Clamp((tick-from)/(float)duration,0,1));
            float Hop(int from,int duration,float height)=>height*MathF.Sin(MathF.PI*Math.Clamp((tick-from)/(float)duration,0,1));
            float jump=Hop(-36,78,196)+Hop(60,66,118)+Hop(346,70,203)+Hop(501,66,131)+Hop(766,71,196);
            float run=245*Slide(90,44)-326*Slide(164,74)+156*Slide(380,55)-202*Slide(502,63)+247*Slide(622,74);
            if(heaves==2&&n.ai[0]==11){
                // Move under the raised arms after clearing the outward ridge.
                crossAt=n.Center.X-ground.X+84;
                passFrame=frame-(int)n.ai[1];
            }
            if(passFrame!=0)run=MathHelper.Lerp(run,crossAt,Slide(passFrame-113+67,41));
            p.Bottom=ground+new Vector2(run,-jump);
            p.direction=p.Center.X>n.Center.X?-1:1;p.velocity=p.Center-last;
            bool lit=tick>=99&&tick<192||heaves>=2;
            SetLight(p,lit);
            typeof(Lightkeeper).GetField("Focus",All).SetValue(p.GetModPlayer<Lightkeeper>(),0);
            ModContent.GetInstance<Othersea>().PreUpdatePlayers();
            // Hit the half-health threshold exactly on the second salvo.
            if(n.ai[0]==7&&n.ai[1]==18&&n.ai[3]==0)n.life=n.lifeMax*43/100;
            if(frame==1058){
                n.life=0;n.ModNPC.HitEffect(default);n.ModNPC.OnKill();n.active=false;
            }
            if(n.active){
                n.UpdateNPC(n.whoAmI);
                if(n.ai[0] is 2 or 10 && Collision.SolidCollision(n.position,n.width,n.height))
                    throw new Exception($"Bite clipped terrain at {tick}");
                if(phase!=(int)n.ai[0]){
                    moves.Add(phase=(int)n.ai[0]);
                    Log($"Moon {frame} phase {phase} at {n.Center-ground} player {p.Center-ground}");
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
            foreach(var q in T.ActiveProjectiles)if(q.ModProjectile is MoonShard or MoonSpine or MoonRain or TideGlass or ShoulderGun or DeckRound)q.ModProjectile.PreDraw(ref color);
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
        Require(shards==64&&moves.Count>=14,"both slams and one uncancelled salvo");
        Require(!Surge&&CacheAt!=default&&!T.projectile.Any(q=>q.active&&q.ModProjectile is (MoonShard or MoonSpine or MoonRain or TideGlass)),"victory clears shards, opens pit");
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
