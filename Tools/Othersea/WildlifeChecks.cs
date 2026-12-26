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
    int islandSeen;
    static int[] Residents()=>new[]{
        ModContent.NPCType<HazelBoar>(),ModContent.NPCType<OrchidBlade>(),ModContent.NPCType<DuneRoller>(),
        ModContent.NPCType<SnowLynx>(),ModContent.NPCType<ReefPorter>(),ModContent.NPCType<GeodeMole>(),
        ModContent.NPCType<MycelBell>(),ModContent.NPCType<CoalDrake>(),ModContent.NPCType<PrismHart>(),
        ModContent.NPCType<GloomLamprey>(),ModContent.NPCType<VeinSpinner>(),ModContent.NPCType<VaultBow>(),
        ModContent.NPCType<StormFalcon>(),ModContent.NPCType<KeyMarten>(),ModContent.NPCType<SunProwler>(),
        ModContent.NPCType<DeckGunner>(),ModContent.NPCType<TrenchSquid>(),ModContent.NPCType<PostKoi>()};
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
            int native=Residents()[y<480?17:y>920?16:15];
            Require(pool.ContainsKey(native)&&!pool.ContainsKey(0)&&pool.ContainsKey(ModContent.NPCType<DuskRay>()),"mixed island pool at "+y);
        }
        p.Center=from;
    }
    static void HabitatPools(Player p,Point[] sites){
        var from=p.Center;
        int rate=0,max=0;
        ModContent.GetInstance<LampReward>().EditSpawnRate(p,ref rate,ref max);
        Require(rate==420&&max==3,"existing wildlife cap and frequency");
        var types=new HashSet<int>();
        var residents=Residents();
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
            Require(local.Contains(residents[i-1]),"native species near habitat "+i);
        }
        Require(types.Count(k=>NPCLoader.GetNPC(k) is Forager)==23,"all mainland foragers reachable");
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
        bool island=sites==null,cave=biome is 6 or 7 or 8 or 12 or 15;
        int x=island?128:540,y=island?biome:cave?(int)T.rockLayer+82:(int)T.worldSurface-48;
        while(!island&&sites.Any(site=>Math.Abs(site.X-x)<65&&Math.Abs(site.Y-y)<64))x+=150;
        for(int a=x-55;a<=x+55;a++)for(int b=y-48;b<=y+38;b++){
            var t=T.tile[a,b];t.ClearEverything();
            int edge=Math.Max(0,Math.Abs(a-x)-19);
            if(b<y+(int)(edge*.48*Math.Sin(a*.25))&&(!cave||b>y-23+(int)(2*Math.Sin(a*.28))))continue;
            if(island){t.ResetToType((ushort)ModContent.TileType<Thalassite>());continue;}
            t.ResetToType((ushort)ModContent.TileType<MirrorStone>());
            t.TileFrameX=t.TileFrameY=(short)biome;
            if(biome==6&&a==x+4&&b==y+4)t.TileFrameX=t.TileFrameY=16390;
        }
        TypeOf("OtherseaArt").GetField("previousEye",All).SetValue(null,Vector2.Zero);
        return new Vector2(x*16+8,y*16);
    }
    void Encounters(Player p,Point[] sites,bool extra=false){
        bool island=sites==null;
        if(!extra){
            p.Center=(Vector2)Call("Reflection","Centre",2);
            Require(Pool(p,sites[2]).Count==0,"restored jungle blocks spawns");
        }
        if(g==null)Init();
        T.myPlayer=0;T.gameMenu=false;T.BackgroundEnabled=true;T.ColorOfTheSkies=Color.White;
        p.selectedItem=0;p.direction=1;p.velocity=Vector2.Zero;p.immune=true;p.statLife=500;p.dead=false;
        var notes=p.GetModPlayer<FieldNotes>();
        int Records(){
            var tag=new TagCompound();notes.SaveData(tag);return tag.GetInt("wildlife.v1");
        }
        var clock=typeof(T).GetField("_gameUpdateCount",All);
        var lighting=new Terraria.DataStructures.TileDrawInfo();
        string reel=island?"islands":extra?"residents":"fauna";
        using var stream=File.Create(root+"/build/"+reel+".rgba");
        var pixels=new byte[W*H*4];
        int[] regions={2,3,4,9,7,11,15,5};
        int[] types={ModContent.NPCType<MossCrown>(),ModContent.NPCType<AmberSting>(),ModContent.NPCType<HoarfrostOwl>(),
            ModContent.NPCType<MirrorMoth>(),ModContent.NPCType<Bellcap>(),ModContent.NPCType<BriarHound>(),
            ModContent.NPCType<KilnWarden>(),ModContent.NPCType<TideFang>()};
        if(extra){
            regions=new[]{1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,680,1170,250};
            types=Residents();
        }
        int[] distances={11,6,12,11,15,9,4,15,11,11,15,15,15,9,11,16,12,9};
        string mode=Environment.GetEnvironmentVariable("OTHERSEA_CAPTURE");
        bool capture=mode=="1"||mode=="2"&&extra;
        int first=island?15:0,count=island?3:extra?15:8;
        for(int k=first;k<first+count;k++){
            int zone=regions[k];
            bool scout=extra&&k is 5 or 13 or 17;
            var ground=Ledge(zone,sites);
            p.Bottom=ground;
            T.screenPosition=p.Center-new Vector2(W/2-60,H/2+65);
            Require(Pool(p,new Point((int)ground.X/16+12,(int)ground.Y/16)).ContainsKey(types[k]),"target species in habitat "+zone);
            foreach(bool lit in new[]{false,true}){
                SetLight(p,lit);
                T.dedServ=true;
                int x=(int)(ground.X/16)+(extra?distances[k]:k is 0 or 1 or 5?11:15);
                int index=NPCLoader.GetNPC(types[k]).SpawnNPC(x,(int)ground.Y/16);
                var n=T.npc[index];
                var f=(Forager)n.ModNPC;
                if(extra)n.position.Y-=k switch{6=>135,9=>50,12=>130,16=>140,17=>70,_=>0};
                else if(k is 2 or 3 or 6 or 7)n.position.Y-=k==2?155:k==7?56:90;
                Require((bool)Call("Othersea","Bright",n.Center)==lit&&!Collision.SolidCollision(n.position,n.width,n.height),
                    f.Name+" starts in "+(lit?"light":"ruin"));
                int hits=0,shots=0,strikes=0,phase=0,returns=0;
                string hint="";
                var frames=new HashSet<int>();
                int h=maps["Othersea/"+f.Name].Height/T.npcFrameCount[n.type];
                // Even the short checks must exercise rendering, including
                // poses skipped by a light interruption or a stationary start.
                if(!lit){
                    T.dedServ=false;
                    int before=n.frame.Y;
                    g.SetRenderTarget(target);g.Clear(Color.Black);
                    batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null,null,Matrix.Identity);
                    for(int pose=0;pose<12;pose++){
                        n.frame.Y=pose*h;
                        f.PreDraw(batch,T.screenPosition,Color.White);
                    }
                    batch.End();g.SetRenderTarget(null);
                    n.frame.Y=before;T.dedServ=true;
                }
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
                        Rectangle damage=n.Hitbox;
                        MultipliableFloat multiplier=default;
                        f.ModifyCollisionData(p.Hitbox,ref slot,ref multiplier,ref damage);
                        if(f is OrchidBlade&&(damage.Width!=n.width+16||n.frame.Y/h is not (9 or 10)))
                            throw new Exception("sickle reach outside thrust");
                        if(damage.Intersects(p.Hitbox))hits++;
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
                    if(scout&&t==10)hint=(string)typeof(FieldNotes).GetProperty("Hint",All).GetValue(notes);
                    if(t%2==0&&capture){
                        g.SetRenderTarget(target);g.Clear(Color.Black);
                        if(zone is 2 or 3 or 4)NativeSky(zone,t);
                        Call("OtherseaArt","Paint",batch,Matrix.Identity);
                        batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null,null,Matrix.Identity);
                        Ground(!island,p,1,0,t,lighting);
                        f.PreDraw(batch,T.screenPosition,Color.White);
                        Color color=Color.White;
                        foreach(var q in T.ActiveProjectiles)if(q.ModProjectile is WildShot shot)shot.PreDraw(ref color);
                        batch.End();g.SetRenderTarget(null);
                        target.GetData(pixels);stream.Write(pixels);
                    }
                    T.dedServ=true;
                }
                Log($"Sample {f.Name} lit={lit} strikes={strikes}, return={returns}, shots={shots}, hits={hits}, frames={string.Join(',',frames)}");
                if(!lit&&!scout)Require(strikes>0&&hits>0&&frames.Contains(7)&&frames.Contains(8)&&frames.Contains(11),
                    "windup, attack hits stationary target in darkness, recovery");
                if(extra){
                    int expected=k switch{4 or 15=>1,6=>lit?2:3,7 or 10 or 16=>lit?1:3,11=>lit?1:2,_=>0};
                    Require(shots==expected,"correct volley size");
                    if(scout){
                        Require(!n.chaseable&&n.dontTakeDamage&&hits==0&&strikes==(lit?1:0),"peaceful guide");
                        Require(lit?hint.Any(char.IsDigit):hint=="","lantern guidance "+hint);
                    }
                    if(lit&&k is 0 or 1 or 2 or 3 or 4 or 6 or 8 or 9 or 12 or 14 or 15)
                        Require(hits==0,"light protects at this distance");
                }else{
                    if(lit&&k is 0 or 2)Require(hits==0,"light shortens attack before impact at this distance");
                    if(k==5)Require(returns==(lit?0:1),"hound second pass");
                    if(!lit&&k is 2 or 3)Require(frames.Contains(10),"complete diving motion");
                    if(k is 1 or 3&&lit)Require(strikes==0&&hits==0,"lantern interrupts attack");
                    if(k==4||k==6)Require(shots==(k==6&&!lit?3:1),"spore or kiln shot count");
                }
                Require(((Records()&(1<<(extra?k+9:k)))!=0)==lit,"only illuminated sightings recorded");
                n.active=false;
                foreach(var q in T.ActiveProjectiles)if(q.ModProjectile is WildShot)q.active=false;
            }
        }
        if(capture)Require(!(bool)TypeOf("OtherseaArt").GetField("failed",All).GetValue(null)&&
            stream.Length==W*H*4L*156*count,"full dual-state animation rendered for "+reel);
        if(island){
            islandSeen=Records();
            Require(islandSeen==(7<<24),"all island sightings");
            notes.LoadData(new TagCompound());
            return;
        }
        if(extra){
            var journal=new TagCompound();notes.SaveData(journal);notes.LoadData(journal);
            Require(Records()==(1<<27)-1,"all 27 personal observations round trip");
            Edges(p,sites);
            return;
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
        saved["wildlife.v1"]=Records()|islandSeen;
        notes.LoadData(saved);
        Encounters(p,sites,true);
    }
    static void Edges(Player p,Point[] sites){
        NPC TestAnimal(int type,int offset){
            var tile=p.Bottom.ToTileCoordinates();
            return T.npc[NPCLoader.GetNPC(type).SpawnNPC(tile.X+offset,tile.Y)];
        }
        void Wall(int dx){
            Point t=p.Bottom.ToTileCoordinates();
            for(int y=t.Y-10;y<t.Y;y++)T.tile[t.X+dx,y].ResetToType((ushort)ModContent.TileType<MirrorStone>());
        }
        p.Bottom=Ledge(3,sites);
        Wall(-5);
        foreach(bool lit in new[]{false,true}){
            SetLight(p,lit);
            var roller=TestAnimal(ModContent.NPCType<DuneRoller>(),12);
            int turns=0;
            for(int t=0;t<110;t++){
                float prev=roller.ai[2];
                roller.UpdateNPC(roller.whoAmI);
                if(roller.ai[0]==2&&prev<0&&roller.ai[2]>0)turns++;
            }
            roller.active=false;
            Require(turns==(lit?0:1),"one wall rebound only in darkness");
        }
        p.Bottom=Ledge(12,sites);
        SetLight(p,false);
        var archer=TestAnimal(ModContent.NPCType<VaultBow>(),15);
        for(int t=0;t<99;t++){
            if(t==34)Wall(7); // Break sight after the windup has begun.
            archer.UpdateNPC(archer.whoAmI);
        }
        archer.active=false;
        Require(!T.projectile.Any(q=>q.active&&q.ModProjectile is CryptBolt),"solid cover cancels release");
        p.Bottom=Ledge(6,sites);
        SetLight(p,true);
        var mole=TestAnimal(ModContent.NPCType<GeodeMole>(),9);
        T.dedServ=false;
        var notes=p.GetModPlayer<FieldNotes>();
        string Read(){
            for(int t=0;t<32;t++)notes.PostUpdate();
            return (string)typeof(FieldNotes).GetProperty("Hint",All).GetValue(notes);
        }
        Require(Read().Any(char.IsDigit),"prospecting after journal completion");
        Point q=p.Bottom.ToTileCoordinates()+new Point(4,4);
        T.tile[q.X,q.Y].ClearTile();
        string empty=Read();
        Require(empty.Length>0&&!empty.Any(char.IsDigit),"mined ore loses its bearing");
        mole.active=false;T.dedServ=true;
    }
}
