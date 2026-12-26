// Disposable in-game fixture. Never modifies live worlds or characters.
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Aftertides;
using T=Terraria.Main;

namespace OtherseaCheck;
public sealed partial class Studio
{
    static bool CheckWildlife=>Environment.GetEnvironmentVariable("OTHERSEA_FAUNA")=="1";
    static Dictionary<int,float> Pool(Player p,Point tile,bool safe=false){
        var pool=new Dictionary<int,float>{{0,1}};
        ModContent.GetInstance<LampReward>().EditSpawnPool(pool,new NPCSpawnInfo{
            SpawnTileX=tile.X,SpawnTileY=tile.Y,Player=p,PlayerSafe=safe});
        return pool;
    }
    static void Islands(Player p){
        var from=p.Center;
        Require(Pool(p,from.ToTileCoordinates()).Count==0,"no wild spawns in port");
        foreach(int y in new[]{250,680,1170}){
            p.Center=new Vector2(128*16,y*16);
            var pool=Pool(p,new Point(126,y));
            Require(pool.Count>=2&&!pool.ContainsKey(0)&&pool.ContainsKey(ModContent.NPCType<DuskRay>()),"mixed island pool at "+y);
        }
        p.Center=from;
    }
    static void HabitatPools(Player p,Point[] sites){
        var from=p.Center;
        int rate=0,max=0;
        ModContent.GetInstance<LampReward>().EditSpawnRate(p,ref rate,ref max);
        Require(rate==420&&max==3,"existing wildlife cap and frequency");
        var types=new HashSet<int>();
        for(int i=1;i<sites.Length;i++){
            p.Center=(Vector2)Call("Reflection","Centre",i);
            var local=new HashSet<int>();
            // Wide animals need clear shoulders. A seed itself can stand
            // on a narrow step. Sample the supporting ledges on either side.
            for(int x=-13;x<=13;x++)for(int y=-9;y<=9;y++){
                var q=sites[i]+new Point(x,y);
                if(T.tile[q.X,q.Y].HasUnactuatedTile&&!T.tile[q.X,q.Y-1].HasUnactuatedTile)
                    local.UnionWith(Pool(p,q).Keys);
            }
            Require(local.Count>=2&&!local.Contains(0)&&Pool(p,sites[i],true).Count==0,
                $"two or more species near {i}, safe walls respected: "+string.Join(", ",local.Select(k=>NPCLoader.GetNPC(k)?.Name)));
            types.UnionWith(local);
        }
        Require(types.Count(k=>NPCLoader.GetNPC(k) is Forager)==8,"every new species reachable from mainland");
        p.Center=from;
    }
    static void SetLight(Player p,bool lit){
        var hand=p.GetModPlayer<Lightkeeper>();
        typeof(Lightkeeper).GetField("Lowered",All).SetValue(hand,!lit);
        typeof(Lightkeeper).GetField("Focus",All).SetValue(hand,lit?78:0);
    }
    // Give both takes identical footing, enough headroom and no other actors.
    // Use the actual scene, blocks and light shader over this test ledge.
    static Vector2 Ledge(int biome,Point[] sites){
        int x=540,y=biome is 7 or 15?(int)T.rockLayer+82:(int)T.worldSurface-48;
        while(sites.Any(site=>Math.Abs(site.X-x)<65&&Math.Abs(site.Y-y)<64))x+=150;
        for(int a=x-55;a<=x+55;a++)for(int b=y-48;b<=y+38;b++){
            var t=T.tile[a,b];t.ClearEverything();
            int edge=Math.Max(0,Math.Abs(a-x)-19);
            if(b<y+(int)(edge*.48*Math.Sin(a*.25))&&(biome is not (7 or 15)||b>y-23+(int)(2*Math.Sin(a*.28))))continue;
            t.ResetToType((ushort)ModContent.TileType<MirrorStone>());
            t.TileFrameX=t.TileFrameY=(short)biome;
        }
        TypeOf("OtherseaArt").GetField("previousEye",All).SetValue(null,Vector2.Zero);
        return new Vector2(x*16+8,y*16);
    }
    void Encounters(Player p,Point[] sites){
        p.Center=(Vector2)Call("Reflection","Centre",2);
        Require(Pool(p,sites[2]).Count==0,"restored jungle blocks spawns");
        if(g==null)Init();
        T.myPlayer=0;T.gameMenu=false;T.BackgroundEnabled=true;T.ColorOfTheSkies=Color.White;
        p.selectedItem=0;p.direction=1;p.velocity=Vector2.Zero;p.immune=true;p.statLife=500;p.dead=false;
        var notes=p.GetModPlayer<FieldNotes>();
        int Records(){
            var tag=new TagCompound();notes.SaveData(tag);return tag.GetInt("wildlife.v1");
        }
        var clock=typeof(T).GetField("_gameUpdateCount",All);
        var lighting=new Terraria.DataStructures.TileDrawInfo();
        using var stream=File.Create(root+"/build/fauna.rgba");
        var pixels=new byte[W*H*4];
        int[] regions={2,3,4,9,7,11,15,5};
        int[] types={ModContent.NPCType<MossCrown>(),ModContent.NPCType<AmberSting>(),ModContent.NPCType<HoarfrostOwl>(),
            ModContent.NPCType<MirrorMoth>(),ModContent.NPCType<Bellcap>(),ModContent.NPCType<BriarHound>(),
            ModContent.NPCType<KilnWarden>(),ModContent.NPCType<TideFang>()};
        bool capture=Environment.GetEnvironmentVariable("OTHERSEA_CAPTURE")=="1";
        for(int k=0;k<types.Length;k++){
            int zone=regions[k];
            var ground=Ledge(zone,sites);
            p.Bottom=ground;
            T.screenPosition=p.Center-new Vector2(W/2-60,H/2+65);
            Require(Pool(p,new Point((int)ground.X/16+12,(int)ground.Y/16)).ContainsKey(types[k]),"target species in habitat "+zone);
            foreach(bool lit in new[]{false,true}){
                SetLight(p,lit);
                T.dedServ=true;
                int x=(int)(ground.X/16)+(k is 0 or 1 or 5?11:15);
                int index=NPCLoader.GetNPC(types[k]).SpawnNPC(x,(int)ground.Y/16);
                var n=T.npc[index];
                var f=(Forager)n.ModNPC;
                if(k is 2 or 3 or 6 or 7)n.position.Y-=k==2?155:k==7?56:90;
                Require((bool)Call("Othersea","Bright",n.Center)==lit&&!Collision.SolidCollision(n.position,n.width,n.height),
                    f.Name+" starts in "+(lit?"light":"ruin"));
                int hits=0,shots=0,strikes=0,phase=0,returns=0;
                var frames=new HashSet<int>();
                int h=maps["Othersea/"+f.Name].Height/T.npcFrameCount[n.type];
                for(int t=0;t<156;t++){
                    clock.SetValue(null,(uint)(480+(k*2+(lit?1:0))*156+t));
                    ModContent.GetInstance<Othersea>().PreUpdatePlayers();
                    double counter=n.frameCounter;
                    n.UpdateNPC(index);
                    // Dedicated servers lack a client atlas. Advance once
                    // using the actual FNA texture height for this frame.
                    n.frameCounter=counter;f.FindFrame(h);
                    if(n.frame.Y<0||n.frame.Y/h>=12)throw new Exception("atlas overflow");
                    frames.Add(n.frame.Y/h);
                    if(!n.active||p.dead)throw new Exception($"Lost {f.Name} in {phase} at {t}");
                    int state=(int)n.ai[0];
                    if(state!=phase){
                        Log($"{f.Name} {t} -> {state} {n.Center-p.Center} {n.velocity}");
                        if(state==2)strikes++;
                        if(state==5)returns++;
                        phase=state;
                    }
                    int slot=0;
                    if(f.CanHitPlayer(p,ref slot)){
                        if(phase is not (2 or 5))throw new Exception("contact outside active frames");
                        if(n.Hitbox.Intersects(p.Hitbox))hits++;
                    }
                    foreach(var q in T.ActiveProjectiles){
                        if(q.ModProjectile is not WildShot shot)continue;
                        if(q.timeLeft==100)shots++;
                        shot.AI();
                        Vector2 travel=Collision.TileCollision(q.position,q.velocity,q.width,q.height);
                        q.position+=travel;
                        if(travel!=q.velocity||--q.timeLeft<=0)q.active=false;
                        if(q.active&&q.Hitbox.Intersects(p.Hitbox)&&shot.CanHitPlayer(p)){hits++;q.active=false;}
                    }
                    T.dedServ=false;
                    notes.PostUpdate();
                    if(t%2==0&&capture){
                        g.SetRenderTarget(target);g.Clear(Color.Black);
                        if(zone is 2 or 3 or 4)NativeSky(zone,t);
                        Call("OtherseaArt","Paint",batch,Matrix.Identity);
                        batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null,null,Matrix.Identity);
                        Ground(true,p,1,0,t,lighting);
                        f.PreDraw(batch,T.screenPosition,Color.White);
                        Color color=Color.White;
                        foreach(var q in T.ActiveProjectiles)if(q.ModProjectile is WildShot shot)shot.PreDraw(ref color);
                        batch.End();g.SetRenderTarget(null);
                        target.GetData(pixels);stream.Write(pixels);
                    }
                    T.dedServ=true;
                }
                Log($"Sample {f.Name} lit={lit} strikes={strikes}, return={returns}, shots={shots}, hits={hits}, frames={string.Join(',',frames)}");
                if(!lit)Require(strikes>0&&hits>0&&frames.Contains(7)&&frames.Contains(8)&&frames.Contains(11),
                    "windup, attack hits stationary target in darkness, recovery");
                if(lit&&k is 0 or 2)Require(hits==0,"light shortens attack before impact at this distance");
                if(k==5)Require(returns==(lit?0:1),"hound second pass");
                if(!lit&&k is 2 or 3)Require(frames.Contains(10),"complete diving motion");
                if(k is 1 or 3&&lit)Require(strikes==0&&hits==0,"lantern interrupts attack");
                if(k==4||k==6)Require(shots==(k==6&&!lit?3:1),"spore or kiln shot count");
                Require(((Records()&(1<<k))!=0)==lit,"only illuminated sightings recorded");
                n.active=false;
                foreach(var q in T.ActiveProjectiles)if(q.ModProjectile is WildShot)q.active=false;
            }
        }
        Point tile=p.Bottom.ToTileCoordinates();
        var ray=T.npc[NPCLoader.GetNPC(ModContent.NPCType<DuskRay>()).SpawnNPC(tile.X+9,tile.Y)];
        for(int y=tile.Y-6;y<tile.Y;y++)T.tile[tile.X+5,y].ResetToType((ushort)ModContent.TileType<MirrorStone>());
        T.dedServ=false;notes.PostUpdate();
        Require(Records()==255,"light through a wall alone does not grant a sighting");
        for(int y=tile.Y-6;y<tile.Y;y++)T.tile[tile.X+5,y].ClearTile();
        notes.PostUpdate();notes.PostUpdate();
        Require(Records()==511,"all nine species observed, including the ray, no kills");
        ray.active=false;T.dedServ=true;
        var saved=new TagCompound();notes.SaveData(saved);notes.LoadData(new TagCompound());
        Require(Records()==0,"empty journal for unvisited character");
        notes.LoadData(saved);Require(Records()==511,"personal observations round trip");
        if(capture)Require(!(bool)TypeOf("OtherseaArt").GetField("failed",All).GetValue(null)&&
            stream.Length==W*H*4L*1248,"full dual-state gameplay animation rendered");
    }
}
