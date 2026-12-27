// Isolated fixed-camera review with the mod's sprites, draw hooks, held
// poses, projectiles and the real effects call stream. No vanilla client assets.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Aftertides;
using static Terraria.ModLoader.ModContent;
using T=Terraria.Main;

namespace HarbourCheck;
public sealed partial class Studio
{
    static string FxRoot => root+"/build/fx/";
    readonly byte[] pixels=new byte[W*H*4];
    static int HeightOf(NPC n,Texture2D texture)=>texture.Height/T.npcFrameCount[n.type];
    bool displayPlatform=true;
    void Avatar(bool ownLayer=false)
    {
        if(planes!=null && !ownLayer)return;
        var at=sailor.Center-T.screenPosition;
        var feet=at+new Vector2(0,22);
        if(displayPlatform){
        var halo=maps["FX/Halo"];
        batch.Draw(halo,feet,null,new Color(94,201,242,0)*.46f,0,halo.Size()*.5f,
            new Vector2(81f/halo.Width,19f/halo.Height),SpriteEffects.None,0);
        batch.Draw(maps["FX/Pixel"],new Rectangle((int)feet.X-18,(int)feet.Y,36,1),new Color(163,234,247));
        }
        var flip=sailor.direction<0?SpriteEffects.FlipHorizontally:SpriteEffects.None;
        int stride=onFoot?Math.Clamp(sailor.legFrame.Y/56,0,19):0;
        int bob=stride is 7 or 8 or 9 or 14 or 15 or 16?2:0;
        Color light=sailor.GetImmuneAlpha(Color.White,0);
        foreach(var key in new[]{"Boots_Legs","Coat_Body","Helm_Head"}) {
            bool boots=key=="Boots_Legs";
            batch.Draw(maps["Wardrobe/AtelierSkywhaleGuard"+key],at-new Vector2(20,30+(boots?0:bob)),
                new Rectangle(0,boots?stride*56:0,40,56),light,0,Vector2.Zero,1,flip,0);
        }
        bool equipped=false;
        foreach(var projectile in T.ActiveProjectiles)if(projectile.ModProjectile is ShoulderGun){equipped=true;break;}
        if (onFoot && !equipped) {
            int arm=stride==5?2:3+Math.Clamp((stride-6)/2,0,5);
            batch.Draw(maps["Wardrobe/AtelierSkywhaleGuardCoat_Body"],at-new Vector2(20,30+bob),
                new Rectangle(arm*40,56,40,56),light,0,Vector2.Zero,1,flip,0);
        }
        foreach(var q in T.ActiveProjectiles) {
            if(q.ModProjectile is not ShoulderGun hold) continue;
            var wrist=q.Center-T.screenPosition;
            var shoulder=at+new Vector2(sailor.direction,-4);
            var arm=wrist-shoulder;
            Check(arm.Length()<33,"wrist off frame");
            void Sleeve(float a,float l,float width,Color colour) =>
                batch.Draw(maps["FX/Pixel"],shoulder+arm*a,new Rectangle(0,0,1,1),colour,arm.ToRotation(),
                    new Vector2(0,.5f),new Vector2(arm.Length()*l,width),SpriteEffects.None,0);
            Sleeve(0,1,8,new Color(19,21,37));
            Sleeve(0,1,5,new Color(75,104,143));
            Sleeve(0,.36f,6,new Color(168,160,126));
            var tint=Color.White;
            hold.PreDraw(ref tint);
            Sleeve(.77f,.235f,5,new Color(246,197,132));
        }
    }
    void View(int tick,int setting,Action actors,bool landscape=true)
    {
        var random=T.rand;
        try {
            T.dedServ=false;
            float time=29+tick/60f;
            T.GlobalTimeWrappedHourly=time;
            g.SetRenderTarget(target);g.Clear(new Color(12,23,44));
            batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null,null,Matrix.Identity);
            if(setting==1) TideWindow.Clouds(batch,W,H,T.screenPosition,time,1,true);
            else TideWindow.Passage(batch,W,H,T.screenPosition,setting==0?0:15,time,1);
            batch.Draw(maps["FX/Pixel"],new Rectangle(0,0,W,H),new Color(5,8,21)*(setting==1?.2f:.34f));
            if(landscape) Invoke("Backdrop",batch,sailor);
            actors();
            if(landscape && planes==null) Invoke("Weather",batch,sailor);
            batch.End();
            g.SetRenderTarget(null);
            target.GetData(pixels);
            if(planes!=null)Stack(landscape);
        } finally { T.dedServ=true; T.rand=random; }
    }
    void ShootTake(int setting,int id,int facing,bool miss)
    {
        ClearActors();
        var mode=new[]{"Fog","Rain","Lights"}[setting];
        Set("Season",Key("Watch",mode));
        Set("Wave",setting==2?3:1);
        Set("Points",8);
        Set("Remaining",13680);
        T.dayTime=setting!=2;
        sailor.direction=facing;
        Vector2 origin=sailor.Center;
        int left=facing==1?214:W-214;
        T.screenPosition=origin-new Vector2(left,292);
        var enemies=new List<NPC>();
        if(!miss) {
            Vector2 At(float range,float rise=0) => origin+new Vector2(facing*range,rise);
            if(setting==0) enemies.Add(Spawn<ShardDoll>(At(390)));
            if(setting==1) {
                enemies.Add(Spawn<Kitefish>(At(309,-18)));
                enemies.Add(Spawn<SailVulture>(At(509,-28)));
            }
            if(setting==2) {
                enemies.Add(Spawn<WakeGunner>(At(406)));
                enemies.Add(Spawn<WakeSailor>(At(465,8)));
            }
        }
        var hits=new Dictionary<int,int>();
        var struck=new HashSet<(ModProjectile,int)>();
        string key="w"+(setting+1+(facing==-1?3:0)+(miss?6:0));
        var aim=new Vector2(facing,setting==1?-.052f:0).SafeNormalize(Vector2.UnitX);
        if(!Take(key))return;
        int frames=miss?82:120;
        Clip(key,frames,f=>{
            Tick();
            if (f==6 || !miss && f==56) Fire(id,aim);
            foreach(var q in T.ActiveProjectiles) if(q.ModProjectile is ShoulderGun) q.ModProjectile.AI();
            foreach(var q in T.ActiveProjectiles) if(q.ModProjectile is DeckRound round) {
                for(int sub=0;sub<q.MaxUpdates && q.active;sub++){
                    round.AI();
                    q.position+=q.velocity;
                    if(--q.timeLeft<=0){ q.Kill(); break; }
                    foreach(var n in enemies) {
                        if(!q.Hitbox.Intersects(n.Hitbox)||!struck.Add((q.ModProjectile,n.whoAmI)))continue;
                        AtHit(q.Hitbox,4);
                        round.OnHitNPC(n,default,q.damage);
                        hits[n.whoAmI]=f;
                        Log($"{key} hit at {f}, range {(q.Center-origin).Length():F1}, speed {q.velocity.Length()*q.MaxUpdates:F1}.");
                        if(--q.penetrate==0){ q.Kill(); break; }
                    }
                }
            }
            foreach(var q in T.ActiveProjectiles) if(q.ModProjectile is BroadsideShock shock){
                foreach(var n in enemies)if(shock.CanHitNPC(n)!=false && shock.Colliding(q.Hitbox,n.Hitbox)==true &&
                    struck.Add((q.ModProjectile,n.whoAmI)))hits[n.whoAmI]=f;
                if(--q.timeLeft<=0)q.Kill();
            }
            View(f,setting,()=>{
                foreach(var n in enemies) {
                    if(hits.TryGetValue(n.whoAmI,out var struckAt)) {
                        // Dispatch the real contact reaction without changing the
                        // stationary shooting range or inventing camera motion.
                        if(f==struckAt) n.ModNPC.HitEffect(new NPC.HitInfo{Damage=1,HitDirection=facing});
                        int leftOver=Math.Max(0,4-f+struckAt);
                        typeof(FleetFoe).GetField("recoil",All).SetValue(n.ModNPC,leftOver);
                    }
                    n.spriteDirection=-facing;
                    n.ai[1]=f;
                    n.ModNPC.FindFrame(HeightOf(n,maps["Harbour/"+n.ModNPC.Name]));
                    n.ModNPC.PreDraw(batch,T.screenPosition,Color.White);
                }
                Avatar();
                if(planes==null)Projectiles();
            });
        });
        Check(hits.Count==enemies.Count,"target coverage "+key);
    }
    partial void Film()
    {
        Active();
        T.myPlayer=0;
        sailor.Center=AtSurface;
        sailor.gravDir=1;
        var at=sailor.Center.ToTileCoordinates();
        for(int x=at.X-85;x<=at.X+85;x++)
        for(int y=at.Y-50;y<=at.Y+30;y++) T.tile[x,y].ClearEverything();
        Directory.CreateDirectory(FxRoot);
        var suite=Environment.GetEnvironmentVariable("HARBOUR_REEL")??"right";
        int[] ids={ ItemType<LetterPistol>(),ItemType<RainHarpoon>(),ItemType<LegionCannon>() };
        if(suite is "setting" or "concert" or "crew" or "dodge" or "response") Views();
        else if(suite=="range" || suite=="sparse") {
            var config=GetInstance<Display>();
            bool old=config.QuietTrails,light=config.LowFlash;
            config.QuietTrails=config.LowFlash=suite=="sparse";
            try {
                for(int pass=0;pass<(suite=="range"?3:1);pass++)
                    for(int k=0;k<3;k++)ShootTake(k,ids[k],pass==1?-1:1,pass==2);
            } finally {
                config.QuietTrails=old;
                config.LowFlash=light;
            }
        } else for(int k=0;k<3;k++) ShootTake(k,ids[k],suite=="left"?-1:1,suite=="miss");
    }
    partial void Views();
}
