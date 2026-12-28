using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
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
    void SongCheck(Player p){
        var system=ModContent.GetInstance<Whalesong>();
        bool Active()=> (bool)typeof(Whalesong).GetProperty("Active",All).GetValue(null);
        void Tick()=>system.PostUpdateEverything();
        T.myPlayer=0;T.netMode=NetmodeID.SinglePlayer;T.gameMenu=false;
        p.active=true;p.dead=false;p.immune=true;p.statLife=600;p.gravDir=1;p.selectedItem=0;
        p.inventory[0].SetDefaults(ModContent.ItemType<InnerLantern>());
        p.inventory[2].SetDefaults(ModContent.ItemType<WhaleHorn>());
        var posts=(Vector2[])Get("Posts");
        var old=posts.ToArray();Array.Clear(posts);
        p.Center=Port(0);
        Require(!(bool)Call("Whalesong","CanCall",p),"harbour rejects horn");
        p.Center=Port(8);SetLight(p,true);
        Call("Whalesong","Request",p);Require(!Active(),"forged horn refused");
        Inspect(p,1);
        Require(posts.Any(x=>x!=default),"beacon in Ivory Ribs");
        for(int i=0;i<299;i++)Tick();
        Require(!Active(),"no instant ambush");
        Tick();Require(Active(),"first beacon starts hunt");
        for(int i=0;i<98;i++)Tick();
        Require(T.npc.Any(n=>n.active&&n.ModNPC is AbyssShoal),"school at beacon");
        p.dead=true;for(int i=0;i<183;i++)Tick();p.dead=false;
        Require(!Active()&&!T.npc.Any(n=>n.active&&n.ModNPC is AbyssShoal),"wipe removes shoal");
        var save=new TagCompound();
        system.SaveWorldData(save);system.ClearWorld();system.LoadWorldData(save);
        for(int i=0;i<365;i++)Tick();
        Require(!Active(),"no forced repeat");
        Array.Clear(posts);
        var eye=Port(8)+new Vector2(-36,-329);
        p.Center=eye;p.selectedItem=2;
        Call("Whalesong","Request",p);Require(Active(),"horn restarts hunt");
        T.rand=new Terraria.Utilities.UnifiedRandom(941);
        bool dry=Environment.GetEnvironmentVariable("SONG_DRY")=="1";
        if(!dry&&g==null)Init();
        T.dedServ=true;T.BackgroundEnabled=true;T.ColorOfTheSkies=Color.White;
        p.selectedItem=4;p.inventory[4].SetDefaults(ModContent.ItemType<RainHarpoon>());
        T.screenPosition=eye-new Vector2(W/2,H/2);
        var fx=root+"/build/fx";Directory.CreateDirectory(fx);
        var info=new System.Diagnostics.ProcessStartInfo("ffmpeg",
            $"-loglevel error -nostdin -y -filter_threads 1 -f rawvideo -pixel_format rgba -video_size {W}x{H} -framerate 60 -i pipe:0 -c:v libx264rgb -crf 0 -preset ultrafast -threads 2 {fx}/w1.mkv"){
            UseShellExecute=false,RedirectStandardInput=true};
        using var encoder=dry?null:System.Diagnostics.Process.Start(info);
        var frames=new List<List<object[]>>();
        int id=0;
        bool Cue(string key,Vector2 at,Vector2 v,float a){
            var ops=frames[^1];var pt=at-eye;
            ops.Add(new object[]{++id,"play",key,3,7,(int)T.GameUpdateCount,0});
            ops.Add(new object[]{id,"position",pt.X,-pt.Y});ops.Add(new object[]{id,"rotation",-v.ToRotation()});
            ops.Add(new object[]{id,"scale",key=="Whalesong/Voltaic"?v.Length()/900:a,a,a});
            return true;
        }
        bool Play(string key,Vector2 at,Vector2 v,float a)=>Cue("Harbour/"+key,at,v,a);
        bool Special(string key,Vector2 at,Vector2 v,float a)=>Cue("Whalesong/"+key,at,v,a);
        void Sound(string name,Vector2 at,float gain)=>frames[^1].Add(new object[]{0,"sound",name,gain});
        using var emit=new Hook(TypeOf("Foredeck").GetMethod("Play",All),(Func<string,Vector2,Vector2,float,bool>)Play);
        using var custom=new Hook(typeof(LanternMoray).GetMethod("Flash",All),(Func<string,Vector2,Vector2,float,bool>)Special);
        using var hear=new Hook(TypeOf("DeckSound").GetMethod("Play",All),(Action<string,Vector2,float>)Sound);
        var clock=typeof(T).GetField("_gameUpdateCount",All);
        var lighting=new Terraria.DataStructures.TileDrawInfo();
        var pixels=new byte[W*H*4];
        var seen=new HashSet<int>();
        int kills=0,last=-1,finish=-1,arcs=0,hits=0,stuns=0;
        var fish=new Dictionary<NPC,int>();
        int atBoss=0;
        for(int f=0;f<3500&&(finish<0||f<=finish+48);f++){
            frames.Add(new List<object[]>());
            clock.SetValue(null,(uint)(1800+f));
            var prev=p.Center;
            p.Center=eye+new Vector2(72*MathF.Sin(.032f*f),67*MathF.Sin(.047f*f+.7f));
            p.velocity=p.Center-prev;
            SetLight(p,f<255);
            if(!dry)ModContent.GetInstance<Othersea>().PreUpdatePlayers();
            Tick();
            NPC enemy=null;
            foreach(var n in T.ActiveNPCs){
                if(n.ModNPC is AbyssShoal mob){
                    if(!fish.ContainsKey(n))fish[n]=f;
                    n.UpdateNPC(n.whoAmI);
                    if(enemy==null)enemy=n;
                    if(f-fish[n]>=(kills%3)*9+94){
                        mob.OnKill();n.active=false;kills++;fish.Remove(n);
                    }
                }else if(n.ModNPC is LanternMoray boss){
                    if(atBoss==0)atBoss=f;
                    enemy=n;n.UpdateNPC(n.whoAmI);
                    int move=(int)n.ai[0],age=(int)n.ai[1],stage=(int)n.ai[3];
                    if(last!=move){
                        Log($"Hunt {f} stage {stage+1} move {move} head {n.Center-eye}");
                        seen.Add(last=move);
                        if(move==8)stuns++;
                    }
                    if(move==3&&age==64)n.life=n.lifeMax*62/100;
                    if(move==10&&age==42)n.life=n.lifeMax*27/100;
                    if(move==6&&age==62){
                        var copy=new NPC();
                        copy.SetDefaults(n.type);
                        Array.Copy(n.ai,copy.ai,n.ai.Length);
                        copy.Center=n.Center;
                        using var data=new MemoryStream();
                        using var w=new BinaryWriter(data);
                        boss.SendExtraAI(w);w.Flush();data.Position=0;
                        using var r=new BinaryReader(data);
                        var peer=(LanternMoray)copy.ModNPC;
                        peer.ReceiveExtraAI(r);
                        var spine=typeof(LanternMoray).GetMethod("Spine",All);
                        Vector2 Joint(LanternMoray m,int i)=>(Vector2)spine.Invoke(m,new object[]{i});
                        Require(Enumerable.Range(1,8).All(i=>Vector2.DistanceSquared(Joint(boss,i),Joint(peer,i))<.01f),
                            "mid-volley join restores eight hurtboxes");
                    }
                    if(move==7&&stage==1&&age==72){
                        boss.HitEffect(new NPC.HitInfo{Damage=270});
                        Require(n.ai[0]==7,"unlit hit cannot interrupt the lure");
                    }
                    if(move==7&&stage==2&&age==72){
                        SetLight(p,true);
                        boss.HitEffect(new NPC.HitInfo{Damage=270});
                    }
                    if(move==8&&age==76){
                        n.life=0;boss.HitEffect(default);boss.OnKill();finish=f;
                    }
                }else if(n.ModNPC is MorayScale scale)scale.AI();
            }
            if(enemy!=null)p.direction=enemy.Center.X<p.Center.X?-1:1;
            foreach(var q in T.ActiveProjectiles)if(q.ModProjectile is AbyssCast cast){
                cast.AI();if(!q.active)continue;
                if(cast.ShouldUpdatePosition())q.position+=q.velocity;
                if(--q.timeLeft<=0)q.Kill();
                if(q.ai[0]<0){
                    if(q.ai[1]==0)arcs++;
                    var direction=q.ai[2].ToRotationVector2();
                    Vector2 centre=q.Center-direction*q.ai[0]*.5f;
                    bool Hit(Vector2 a)=>cast.Colliding(q.Hitbox,new Rectangle((int)a.X-5,(int)a.Y-5,10,10))==true;
                    if(Hit(centre)!=(q.ai[1] is >=1 and <=11)||Hit(centre+new Vector2(-direction.Y,direction.X)*55))
                        throw new Exception("arc mismatch at "+f);
                    if(Hit(centre))hits++;
                }
            }
            if(dry)continue;
            if(enemy!=null&&enemy.active&&f%59==15){
                var aim=(enemy.Center-p.Center).SafeNormalize(Vector2.UnitX);
                var item=p.HeldItem;
                Projectile.NewProjectile(p.GetSource_Misc("SongCheck"),p.Center,aim*item.shootSpeed,
                    item.shoot,item.damage,item.knockBack,p.whoAmI,1,item.useAnimation);
            }
            T.dedServ=false;
            foreach(var q in T.ActiveProjectiles)if(q.ModProjectile is ShoulderGun gun)gun.AI();
            T.dedServ=true;
            foreach(var q in T.ActiveProjectiles)if(q.ModProjectile is DeckRound bolt){
                for(int j=0;j<=q.extraUpdates&&q.active;j++){
                    bolt.AI();
                    q.position+=q.velocity;
                    if(--q.timeLeft<=0){q.Kill();break;}
                    var hit=T.npc.FirstOrDefault(x=>x.active&&x.ModNPC is (AbyssShoal or LanternMoray or MorayScale)&&x.Hitbox.Intersects(q.Hitbox));
                    if(hit==null)continue;
                    var m=hit.GetIncomingStrikeModifiers(DamageClass.Ranged,p.direction);
                    hit.ModNPC.ModifyIncomingHit(ref m);
                    var infoHit=m.ToHitInfo(q.damage,false,q.knockBack);
                    infoHit.HideCombatText=true;
                    T.dedServ=false;
                    bolt.OnHitNPC(hit,infoHit,infoHit.Damage);
                    T.dedServ=true;
                    q.Kill();
                }
            }
            T.dedServ=false;g.SetRenderTarget(target);g.Clear(Color.Black);
            Call("OtherseaArt","Paint",batch,Matrix.Identity);
            batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null,null,Matrix.Identity);
            Ground(false,p,p.direction,0,f,lighting);
            foreach(var n in T.ActiveNPCs)if(n.ModNPC is AbyssShoal or LanternMoray)n.ModNPC.PreDraw(batch,T.screenPosition,Color.White);
            Color color=Color.White;
            foreach(var q in T.ActiveProjectiles)if(q.ModProjectile is AbyssCast or ShoulderGun or DeckRound)q.ModProjectile.PreDraw(ref color);
            batch.End();g.SetRenderTarget(null);target.GetData(pixels);
            encoder.StandardInput.BaseStream.Write(pixels);
            T.dedServ=true;
        }
        if(!dry){
            encoder.StandardInput.Close();encoder.WaitForExit();
            Require(encoder.ExitCode==0,"FNA movie exported");
        }
        File.WriteAllText(fx+"/w1.json",JsonSerializer.Serialize(new{width=W,height=H,units=100,leadIn=0,frames}));
        Log($"Hunt kills {kills} moves {seen.Count} stuns {stuns} arcs {arcs} live {hits}, boss at {atBoss}, victory {finish}");
        Require(kills==38&&seen.Count==14&&stuns==1&&finish>0,"three schools, all moves, light interrupt, kill");
        Require(arcs==23&&hits==arcs*11,"actual ray footprint on all active ticks");
        Require(!Active()&&!T.projectile.Any(q=>q.active&&q.ModProjectile is AbyssCast)&&
            !T.npc.Any(n=>n.active&&n.ModNPC is LanternMoray or MorayScale or AbyssShoal),"all ordnance, fish and links cleared");
        Array.Copy(old,posts,posts.Length);
        File.WriteAllText(root+"/temporary.profile","");
    }
}
