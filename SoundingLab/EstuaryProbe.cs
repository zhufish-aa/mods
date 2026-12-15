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

// Only loaded in the parent's dedicated test mod. Terrain is a temporary blank
// sky patch in an isolated Driftglass world; existing caves are read-only.
// Following drivers are deterministic trajectories, not a live second client.
public sealed partial class Probe
{
    void EstuaryChecks()
    {
        Check(T.dedServ&&T.netMode==NetmodeID.Server&&!T.gameMenu&&
            T.worldName.StartsWith("Driftglass",StringComparison.Ordinal)&&
            Path.GetFullPath(T.SavePath).TrimEnd('\\').Equals(Lab,StringComparison.OrdinalIgnoreCase)&&
            File.Exists(Lab+@"\qa-local.flag")&&!T.player.Take(T.maxPlayers).Skip(1).Any(p=>p?.active==true)&&
            Netplay.Clients?.Any(c=>c?.Socket?.IsConnected()==true)!=true,"Estuary: isolated session only");
        Check(!(bool)Ask("Busy")&&!(bool)GetPass("Running")&&
            !T.projectile.Take(T.maxProjectiles).Any(p=>p?.active==true),"Estuary: private empty world only");
        Check(device!=null&&batch!=null&&target!=null&&font!=null,"Estuary: private FNA + combat font");
        using var take=new WildTake(this);
        var oldFonts=Terraria.GameContent.FontAssets.CombatText;
        var oldNumbers=T.combatText.ToArray();
        var display=ModContent.GetInstance<global::Aftertides.Display>();
        var world=ModContent.GetInstance<DeepReef>();
        var life=ModContent.GetInstance<EstuaryLife>();
        var light=ModContent.GetInstance<EstuaryLight>();
        Type fx=ProgramType("TideFX"),particles=ProgramType("CustomParticleSystem"),grid=ProgramType("EstuaryMap");
        const BindingFlags Instance=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        object Prop(object o,string key) {
            for(var t=o.GetType();t!=null;t=t.BaseType)
            {
                var p=t.GetProperty(key,Instance);
                if(p!=null)return p.GetValue(o);
                var f=t.GetField(key,Instance);
                if(f!=null)return f.GetValue(o);
            }
            throw new InvalidDataException("No property: "+key);
        }
        int Meter(Type t,string k)=>(int)t.GetProperty(k,LocalStatic)!.GetValue(null);
        var queue=(Array)fx.GetField("entries",LocalStatic)!.GetValue(null);
        int Cards(string tag)
        {
            int n=0,used=Meter(fx,"Count");
            for(int i=0;i<used;i++)if(Prop(queue.GetValue(i),"shape").ToString()==tag)n++;
            return n;
        }
        byte[] Shelf()
        {
            using var stream=new MemoryStream();
            using(var w=new BinaryWriter(stream,System.Text.Encoding.UTF8,true))world.NetSend(w);
            return stream.ToArray();
        }
        void Publish(byte[] b){using var r=new BinaryReader(new MemoryStream(b));world.NetReceive(r);}
        var archive=Shelf();var oldActor=actor;
        var players=T.player.Take(3).ToArray();
        var savedNPC=T.npc.Take(T.maxNPCs).ToArray();
        var oldItems=T.item.Take(T.maxItems).ToArray();
        var oldShots=T.projectile.Take(T.maxProjectiles).ToArray();
        var camera=T.screenPosition;uint sourceTick=T.GameUpdateCount;
        var visual=T.timeForVisualEffects;var global=T.GlobalTimeWrappedHourly;
        int me=T.myPlayer,w0=T.screenWidth,h0=T.screenHeight;
        bool dim=display.LowFlash,quiet=display.QuietTrails;
        var matrix=T.GameViewMatrix;float vol=T.soundVolume;
        int tx=0,ty=0,band=0;
        const int Left=-28,Right=28,Top=-16,Bottom=14;
        bool Blank(int x,int y)
        {
            for(int dx=Left;dx<=Right;dx++)for(int dy=Top;dy<=Bottom;dy++)
            {
                var q=T.tile[x+dx,y+dy];
                if(q.HasTile||q.WallType>0||q.LiquidAmount>0||q.HasActuator||q.RedWire||q.GreenWire||
                   q.BlueWire||q.YellowWire||q.IsActuated||q.TileColor!=0||q.WallColor!=0)return false;
            }
            return true;
        }
        for(int y=72;y<162&&tx==0;y+=9)for(int dx=-528;dx<554;dx+=34)
        {
            int x=T.spawnTileX+dx;
            if(!WorldGen.InWorld(x,y,38)||!Blank(x,y))continue;
            tx=x;ty=y;break;
        }
        Check(tx!=0,"Estuary: empty private sky volume");
        Point land=new(tx,ty);Vector2 c=new(tx*16+8,ty*16+8);
        int[] rock={ModContent.TileType<RootReef>(),ModContent.TileType<Breathstone>(),ModContent.TileType<WhaleBone>()};
        int[] veil={ModContent.WallType<RootVeil>(),ModContent.WallType<LagoonVeil>(),ModContent.WallType<OssuaryVeil>()};
        int[] mat={ModContent.ItemType<Windstitch>(),ModContent.ItemType<BreathVesicle>(),ModContent.ItemType<ColdfireWax>()};
        int[] evil={ModContent.NPCType<HookMantis>(),ModContent.NPCType<HushDart>(),ModContent.NPCType<RibCantor>()};
        int[] good={ModContent.NPCType<SpindleGlider>(),ModContent.NPCType<Airlung>(),ModContent.NPCType<LamplitPolyp>()};
        Tile At(int x,int y)
        {
            Check(x>=Left&&x<=Right&&y>=Top&&y<=Bottom,"Estuary: scratch bounds");
            return T.tile[tx+x,ty+y];
        }
        void Erase(){for(int x=Left;x<=Right;x++)for(int y=Top;y<=Bottom;y++)At(x,y).ClearEverything();}
        void Block(int x,int y,bool on)
        {
            var q=At(x,y);
            q.HasTile=on;q.TileType=(ushort)(on?rock[band]:0);
            if(on)q.LiquidAmount=0;
        }
        void Build(bool pulse)
        {
            for(int x=Left;x<=Right;x++)for(int y=Top;y<=Bottom;y++)
            {
                var q=At(x,y);q.WallType=(ushort)veil[band];
                if(band==1&&y>0&&y<=11){q.LiquidType=LiquidID.Water;q.LiquidAmount=255;}
                if(y==-14||y==(band==1?12:1)||x==Left||x==Right)Block(x,y,true);
            }
            using var memory=new MemoryStream();
            using(var w=new BinaryWriter(memory,System.Text.Encoding.UTF8,true))
            {
                void Put(int x,int y){w.Write((short)x);w.Write((short)y);}
                w.Write(true);
                Put(tx+Left,ty+Top);Put(Right-Left+1,Bottom-Top+1);
                // A miniature valid survey: spring vent lies 11 tiles east
                // of Source; the three ribs ascend in X along Whale's floor.
                Put(tx-2,ty-16);Put(28,17);
                Put(tx,ty);Put(tx-7,ty-3);Put(tx-11,ty);Put(tx,ty);
                w.Write(pulse);w.Write(pulse);
                w.Write((byte)1);Put(tx,ty);w.Write((byte)1);Put(tx,ty);
                w.Write((byte)3);Put(tx,ty);Put(tx+12,ty);Put(tx+24,ty);
                // Shelf v1 always has a genuine 3-wide 3+8*n descent;
                // keep it clear of the observation stage and landing floor.
                w.Write((byte)1);Put(tx+Left+1,ty+Top);Put(3,19);
            }
            Publish(memory.ToArray());
            Check(DeepReef.Present&&DeepReef.Heart==land&&DeepReef.Upwelling==pulse&&
                DeepReef.ZoneAt(c)==band&&DeepReef.Trail(c,band,out Vector2 v)&&v==c,"Estuary: publication of test landmarks");
        }
        var bad=new List<string>();int runs=0,completed=0,shots=0,updates=0,pictures=0,frames=0,peak=0,peakMotes=0,clock=4700;
        void Tick(){AdvanceClock(++clock);}
        void Local(bool on)
        {
            T.myPlayer=on?0:255;T.netMode=on?NetmodeID.SinglePlayer:NetmodeID.Server;T.dedServ=!on;
        }
        void Release()
        {
            Local(false);Erase();life.ClearWorld();Call(fx,"Reset");
            for(int i=0;i<T.maxNPCs;i++)T.npc[i]=savedNPC[i];
            for(int i=0;i<T.maxItems;i++)T.item[i]=oldItems[i];
            for(int i=0;i<T.maxProjectiles;i++)T.projectile[i]=oldShots[i];
            for(int i=0;i<3;i++)T.player[i]=players[i];
        }
        void Case(string label,int zone,bool pulse,Action run)
        {
            try
            {
                Release();runs++;band=zone;
                for(int i=0;i<T.maxNPCs;i++)if(!T.npc[i].active)T.npc[i]=new NPC(){whoAmI=i};
                for(int i=0;i<T.maxItems;i++)if(!T.item[i].active)T.item[i]=new Item(){whoAmI=i};
                for(int i=0;i<T.maxProjectiles;i++)T.projectile[i]=new Projectile(){whoAmI=i};
                display.LowFlash=display.QuietTrails=false;
                Tick();Build(pulse);
                actor=JipPlayer(0,"Sounding",c,false);T.screenPosition=c-new Vector2(W/2,H/2);
                T.myPlayer=0;ActorTextures();T.myPlayer=255;
                run();completed++;Write("ESTUARY "+label+" PASS");
            }
            catch(Exception e){bad.Add(label);Write("ESTUARY "+label+" FAIL "+e);}
            finally{take.End();Local(false);device.SetRenderTarget(null);}
        }
        var engine=typeof(Lighting).GetField("_activeEngine",LocalStatic);
        bool actualTerrain=false;
        int tilesRendered=0;
        var ribbonTest=new TideWitness(fx);
        var speak=typeof(EstuaryGuest).GetMethod("HelpLocal",Instance);
        var integrated=typeof(DeepReef).GetMethod("NearbyAnimal",LocalStatic)!=null;
        var callBook=new SortedSet<int>();
        bool FieldCue(NPC animal)
        {
            if(!integrated||animal?.ModNPC is not EstuaryGuest g||animal.ai[0]>=4)return false;
            int labels=T.combatText.Count(q=>q.active);
            speak.Invoke(g,null);
            Check(labels==T.combatText.Count(q=>q.active),"duplicate animal combat text");
            var card=Call(typeof(DeepReef),"Prompt",actor);
            int code=(int)Prop(card,"Code");
            if(code<100)return false;
            var line=(string)Prop(card,"Text");
            var badge=(string)Prop(card,"Icon");
            Check(code>=100+band*15&&code<115+band*15&&line.Length is >0 and <=44,"whistle mismatch "+code+" "+line);
            Check(!line.Contains('↓'),"unavailable glyph");
            bool fresh=callBook.Add(code);
            if(fresh||take.Active)Call(typeof(DeepReef),"PaintDiscovery",batch,actor.Bottom-T.screenPosition,card,1f);
            if(!fresh)return false;
            Write($"FIELD notice {code} {badge}: {line}");
            return true;
        }
        int windFront=0,pearlsFront=0,fryFront=0,transfers=0;
        int pearlTick=-1;
        Vector2 lastIntake=default;
        float pearlStep=0;
        void CheckFront(NPC n)
        {
            if(n.ai[0] is not (2 or 3)||n.ModNPC is not (SpindleGlider or Airlung or LamplitPolyp))return;
            bool root=n.ModNPC is SpindleGlider;
            bool fry=n.ModNPC is LamplitPolyp;
            Vector2 goal=fry?(Vector2)Prop(Prop(n.ModNPC,"Fry"),"At"):(Vector2)Prop(n.ModNPC,root?"Tuft":"Bubble");
            bool carrying=n.ModNPC is Airlung&&((IReadOnlyList<byte>)Prop(n.ModNPC,"Marked")).Contains((byte)actor.whoAmI);
            if(carrying)
            {
                goal=(Vector2)n.ModNPC.GetType().GetMethod("AirPocket",Instance).Invoke(n.ModNPC,new object[]{actor});
                Check(!((bool)Prop(n.ModNPC,"ShowFree")),"free pearl must cede to carried pearl");
                int drawAge=(int)Prop(n.ModNPC,"IntakeAge");
                if(drawAge==10)
                    Check(MathF.Abs(goal.X-actor.Center.X)>17 && goal.Y>=actor.Center.Y-1,"pearl in carrier's face");
                else if(drawAge==0)transfers++;
                if(clock==pearlTick+1 && drawAge<10)
                {
                    float step=Vector2.Distance(goal-actor.Center,lastIntake);
                    pearlStep=MathF.Max(pearlStep,step);
                    Check(step<10f,"pearl snapped from mouth to hip "+step);
                }
                pearlTick=clock;lastIntake=goal-actor.Center;
            }
            var gap=goal-actor.Center;
            if(MathF.Abs(gap.X)>=actor.width*.5f+18||MathF.Abs(gap.Y)>=actor.height*.5f+18)return;
            var d=new PlayerDrawSet();
            var entries=new List<DrawData>();
            d.BoringSetup(actor,entries,new List<int>(),new List<int>(),actor.position,0,actor.fullRotation,actor.fullRotationOrigin);
            foreach(var layer in PlayerDrawLayerLoader.GetDrawLayers(d))layer.DrawWithTransformationAndChildren(ref d);
            var goalTexture=maps[root?"Estuary/Windstitch":fry?"Estuary/LanternFry":"Estuary/BreathVesicle"];
            int atTarget=entries.Count(row=>row.texture==goalTexture&&Vector2.DistanceSquared(row.position,goal-T.screenPosition)<1.01f);
            Check(atTarget==1,"player occlusion: expected one catch at "+goal/16+", found "+atTarget);
            if(carrying)Check(entries.Count(row=>row.texture==goalTexture)==1,"a second pearl covered the carrier");
            if(Vector2.DistanceSquared(goal,actor.Center-new Vector2(0,actor.height*.25f))<=49)
            {
                var cloth=entries.First(row=>row.texture==goalTexture&&Vector2.DistanceSquared(row.position,goal-T.screenPosition)<1.01f);
                Check(cloth.color.A<=100,"eye line concealed by foreground catch "+cloth.color.A);
            }
            if(root)windFront++;else if(fry)fryFront++;else pearlsFront++;
        }
        void Field()
        {
            int x=(int)(T.screenPosition.X/16),y=(int)(T.screenPosition.Y/16);
            var clip=Rectangle.Intersect(new Rectangle(x-2,y-2,W/16+5,H/16+5),new Rectangle(3,3,T.maxTilesX-6,T.maxTilesY-6));
            var k=new FieldTally();
            ulong old=SiteFingerprint(clip);
            engine.SetValue(null,fieldKey);T.drawToScreen=true;
            FieldTiles(clip,k);
            ProgramType("DeepReef")?.GetMethod("PaintFlows",LocalStatic)?.Invoke(null,new object[]{batch});
            Check(SiteFingerprint(clip)==old,"terrain changed during frame");
            Check(k.Walls>0&&k.Blocks>0,"need both real wall and foreground");
            tilesRendered+=k.Walls+k.Blocks+k.NativeWalls+k.Wet;
        }
        (int count,int ribbon,int cores) Frame(NPC n,string tag=null,Projectile shot=null,bool bright=false,NPC second=null)
        {
            var oldLight=engine.GetValue(null);var direct=T.drawToScreen;
            Local(true);device.SetRenderTarget(target);
            device.Clear(bright?new Color(242,236,206):new Color(17,33,54));
            int used,paths,flash;
            try
            {
                batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
                try
                {
                    if(actualTerrain&&(tag!=null||take.Active)&&!bright)Field();
                    light.PostDrawTiles();
                    if(n!=null)
                    {
                        Check(!NPCLoader.PreDraw(n,batch,T.screenPosition,new Color(163,184,211)),"own animated sprite");
                        NPCLoader.PostDraw(n,batch,T.screenPosition,Color.White);
                    }
                    if(second!=null)
                    {
                        Check(!NPCLoader.PreDraw(second,batch,T.screenPosition,new Color(163,184,211)),"paired hunter art");
                        NPCLoader.PostDraw(second,batch,T.screenPosition,Color.White);
                    }
                    if(shot!=null)
                    {
                        foreach(var bolt in T.projectile.Take(T.maxProjectiles))
                        {
                            if(!bolt.active||bolt.ModProjectile is not RibEcho)continue;
                            Color tint=Color.White;
                            Check(!ProjectileLoader.PreDraw(bolt,ref tint),"own Rib Echo");
                            ProjectileLoader.PostDraw(bolt,tint);
                        }
                    }
                }
                finally{batch.End();}
                used=Meter(fx,"Count");paths=Cards("NoiseRibbon");flash=Cards("ImpactStar");
                peak=Math.Max(peak,used);frames++;
                var blend=device.BlendState;var raster=device.RasterizerState;var depth=device.DepthStencilState;
                var tex0=device.Textures[0];var tex1=device.Textures[1];
                var s0=device.SamplerStates[0];var s1=device.SamplerStates[1];
                ribbonTest.Topic="";
                if(!actualTerrain&&n?.ModNPC is EstuaryGuest && n.ai[0] is 2 or 3 or 4)
                    ribbonTest.Topic="guest"+band+"."+(int)n.ai[0];
                if(!actualTerrain&&n?.ModNPC is EstuaryHunter && n.ai[0] is 1 or 2)
                    ribbonTest.Topic="hunt"+band+"."+(int)n.ai[0]+(DeepReef.Upwelling?".late":"");
                ribbonTest.Before(clock,used,!bright);
                Call(fx,"Flush",device,Matrix.Identity);
                Check(Meter(fx,"Count")==0&&Meter(fx,"Overflow")==0&&device.BlendState==blend&&
                    device.DepthStencilState==depth&&device.RasterizerState==raster&&
                    device.Textures[0]==tex0&&device.Textures[1]==tex1&&device.SamplerStates[0]==s0&&device.SamplerStates[1]==s1,
                    "FNA render state leak");
                peakMotes=Math.Max(peakMotes,Meter(particles,"Alive"));
                batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
                try{
                    ActorTextures();DrawTestActor();
                    if(actualTerrain&&(tag!=null||take.Active)&&n!=null)CheckFront(n);
                    if(!bright&&FieldCue(n))tag=(tag??"Frame")+"-Card"+callBook.Count.ToString("D2");
                }finally{batch.End();}
            }
            finally{device.SetRenderTarget(null);engine.SetValue(null,oldLight);T.drawToScreen=direct;Local(false);}
            ribbonTest.After(target);
            if(!bright)take.Add(clock,n,shot,flash);
            if(tag!=null)
            {
                using var file=File.Create(Log+"FNA\\Estuary_"+tag+".png");
                target.SaveAsPng(file,W,H);pictures++;
            }
            return(used,paths,flash);
        }
        NPC Guide()
        {
            actor.Center=c-new Vector2(0,band==1?-26:22);
            while(T.GameUpdateCount%23!=0)Tick();
            life.PostUpdateNPCs();
            var n=T.npc.Take(T.maxNPCs).FirstOrDefault(q=>q.active&&q.type==good[band]);
            Check(n!=null,"site did not welcome its resident");
            Check(n.friendly&&n.dontTakeDamage&&n.damage==0,"neutral safety");
            return n;
        }
        void Step(NPC n)
        {
            Tick();n.UpdateNPC(n.whoAmI);updates++;
            Check(float.IsFinite(n.position.X+n.position.Y),"NPC position");
            Check(!Collision.SolidCollision(n.position,n.width,n.height),"body inside solid: "+n.FullName+" "+(n.Center-c));
        }
        void Net(NPC n)
        {
            var copy=new NPC();copy.SetDefaults(n.type);
            Array.Copy(n.ai,copy.ai,n.ai.Length);
            using var mem=new MemoryStream();
            using(var w=new BinaryWriter(mem,System.Text.Encoding.UTF8,true))n.ModNPC.SendExtraAI(w);
            var original=mem.ToArray();
            mem.Position=0;
            using(var r=new BinaryReader(mem,System.Text.Encoding.UTF8,true))copy.ModNPC.ReceiveExtraAI(r);
            Check(mem.Position==original.Length,"extra AI trailing bytes");
            mem.SetLength(0);
            using(var w=new BinaryWriter(mem,System.Text.Encoding.UTF8,true))copy.ModNPC.SendExtraAI(w);
            Check(mem.ToArray().SequenceEqual(original),"extra AI round trip");
            Check(original.Length<=32,"small entry payload");
        }
        void Follow(Player p,Vector2 goal,float cap)
        {
            Vector2 d=goal-p.Center;
            p.velocity=d.LengthSquared()<=cap*cap?d:d.SafeNormalize(Vector2.Zero)*cap;
            p.position+=p.velocity;
        }
        // Deliberately scripted peers for lifecycle/net tests. Only inputs in
        // Physical() below certify that an action works with player physics.
        Action Routine(NPC n,Player p,int delay)
        {
            var route=(Vector2[])Prop(n.ModNPC,"path");
            var home=route[0];var end=route[^1];
            int j=band==1?route.Length-1:0;
            int held=0;
            p.Center=n.Center;p.velocity=Vector2.Zero;p.controlDown=false;
            return ()=>
            {
                int age=(int)n.ai[1],step=(int)n.ai[0];
                p.controlDown=false;
                if(step<2 || step>=4 && !(step==4&&band==1&&
                    ((IReadOnlyList<byte>)Prop(n.ModNPC,"Marked")).Contains((byte)p.whoAmI)))
                    {p.velocity=Vector2.Zero;return;}
                if(band==0)
                {
                    // Rise on the invitation, bank, then descend onto the tuft.
                    Vector2 goal=step==2?(age<10+delay?home:home-new Vector2(0,48)):
                        age<=14?end-new Vector2(0,48):end;
                    Follow(p,goal,4.1f);
                }
                else if(band==1)
                {
                    // Dive below the opening pearl. Once taken, it may be
                    // surfaced at ANY breathing space; this route moves back
                    // through the original immersion point for repeatability.
                    bool picked=((IReadOnlyList<byte>)Prop(n.ModNPC,"Marked")).Contains((byte)p.whoAmI);
                    if(!picked)
                    {
                        Vector2 goal=step==2&&age<13+delay?end:end-Vector2.UnitY*46;
                        Follow(p,goal,2.78f);
                    }
                    else
                    {
                        if(j>=0&&Vector2.DistanceSquared(p.Center,route[j])<.5f)j--;
                        Follow(p,j<0?home-Vector2.UnitY*32:route[j],3.07f);
                    }
                }
                else
                {
                    if(step==2&&age>delay)
                    {
                        if(j<route.Length-1&&Vector2.DistanceSquared(p.Center,route[j])<.5f)j++;
                        Follow(p,route[j],3.2f);
                        p.direction=home.X<p.Center.X?-1:1;
                        if((bool)Prop(n.ModNPC,"Listening")&&Vector2.DistanceSquared(end,p.Center)<29*29)
                            p.controlDown=++held<=31+delay;
                    }
                    else p.velocity=Vector2.Zero;
                }
            };
        }
        void NoShortcut()
        {
            var n=Guide();
            var path=(Vector2[])Prop(n.ModNPC,"path");
            actor.Center=n.Center;
            int ringing=0;bool ready=false,tooHigh=false;
            for(int i=0;i<310&&n.active;i++)
            {
                actor.velocity=Vector2.Zero;
                if(n.ai[0]>=2)
                {
                    ready=true;
                    // Former goal: arrive at a marker and stay by the animal.
                    // No up-through-tuft, pearl catch or timed release here.
                    if(band==0)Follow(actor,path[^1],2.73f);
                    if(band==1)Follow(actor,n.Center,2.71f);
                    if(band==2)
                    {
                        Follow(actor,n.Center,3.7f);
                        actor.direction=actor.Center.X<path[0].X?1:-1;
                        if((bool)Prop(n.ModNPC,"Listening"))
                        {
                            ringing++;
                            if(ringing<=39)actor.direction*=-1;
                            actor.controlDown=ringing<=37||ringing>=46&&ringing<125;
                            if(ringing<39)Check((int)Prop(n.ModNPC,"Pitch")==0,"wrong-facing note");
                            tooHigh|=(int)Prop(n.ModNPC,"Pitch")>60;
                        }
                    }
                }
                Step(n);
                // The happy-path actor turns toward its mother on approach.
                // Only the negative control can show the opposite-facing
                // prompt and the held-too-long warning. Render those too.
                if(band==2&&n.active&&ringing is >=1 and <=138)
                {
                    if(ringing==1)take.Begin("WildHunt","mistakes");
                    bool witness=ringing is 9 or 112;
                    T.screenPosition=(n.Center+actor.Center)*.5f-new Vector2(W/2,H/2);
                    if(take.Active||witness)Frame(n,witness?"Away"+ringing:null);
                    if(ringing==138)take.End();
                }
            }
            Check(ready&&JipAmount(mat[band])==0&&n.ai[0]!=4&&(band!=2||tooHigh),"passive follow or overheld note rewarded");
        }
        void Play(bool pulse)
        {
            var n=Guide();var guest=(EstuaryGuest)n.ModNPC;
            var party=JipPlayer(1,"Reed",n.Center+new Vector2(3,0),false);
            var waiting=JipPlayer(2,"Dry",c+new Vector2(292,0),false);
            var me=Routine(n,actor,0);var partner=Routine(n,party,band==0?0:3);
            actor.breath=60;int total=0;
            bool start=false,returning=false,shield=false;
            int prev=-1;Vector2 begin=n.Center;float maxStep=0;
            for(int i=0;i<680&&n.active;i++)
            {
                me();partner();
                if(i==60)waiting.Center=c-new Vector2(0,16);
                var from=n.Center;Step(n);
                maxStep=Math.Max(maxStep,Vector2.Distance(n.Center,from));
                if(!n.active)break;
                int stage=(int)n.ai[0],age=(int)n.ai[1];
                if(stage!=prev){Net(n);prev=stage;}
                if(stage==2)start=true;
                if(stage==3)returning=true;
                if(stage==2&&band==2)shield|=(bool)Call(typeof(EstuaryLife),"Protected",c-new Vector2(0,16),2);
                string tag=stage switch{
                    0 when age==1=>"idle",1 when age==3=>"invite",
                    2 when age is 1 or 8 or 31=>"out"+age,
                    3 when age==1=>"back",4 when age is 0 or 6 or 21=>"gift"+age,_=>null};
                string prefix="G"+band+(pulse?"b":"a")+"_";
                T.screenPosition=(n.Center+actor.Center)*.5f-new Vector2(W/2,H/2);
                var sample=Frame(n,tag==null?null:prefix+tag);
                if(stage is 2 or 4 && age<=2)Check(sample.cores==1,"guide burst "+sample);
                if(stage==2&&age==8)
                {
                    int was=Meter(particles,"Alive");
                    display.LowFlash=display.QuietTrails=true;
                    Frame(n,prefix+"quiet",null,true);
                    display.LowFlash=display.QuietTrails=false;
                    Check(was==Meter(particles,"Alive"),"duplicate particles");
                }
                total=JipAmount(mat[band]);
            }
            Write($"GAME {band} pulse={pulse} start={begin-c} nodes={Prop(guest,"Length")} crew=2+1 drops={total} maxStep={maxStep:F2} breath={actor.breath} state={n.ai[0]}");
            Check(start&&returning&&total==(pulse?6:4)&&!n.active,"crew, completion and retirement");
            Check(band!=1||actor.breath>60,"no surface breath");
            Check(band!=2||shield,"unlit mother");
            Check(maxStep<=5.06f,"guest discontinuity");
            while(T.GameUpdateCount%23!=0)Tick();
            actor.velocity=Vector2.Zero;party.velocity=Vector2.Zero;
            // The polyp's player stayed at the calf. It is valid to meet a
            // DIFFERENT anemone at a second bone there. Test that, then return
            // the party to the first home to also exercise the original site.
            Point site=(Point)Prop(guest,"Site");
            bool duplicate()=>T.npc.Take(T.maxNPCs).Any(a=>a.active&&a.type==good[band]&&(Point)Prop(a.ModNPC,"Site")==site);
            life.PostUpdateNPCs();
            Check(!duplicate(),"same-site cooldown after excursion");
            actor.Center=party.Center=waiting.Center=(Vector2)Prop(guest,"Home");
            Tick();while(T.GameUpdateCount%23!=0)Tick();
            life.PostUpdateNPCs();
            Check(!duplicate(),"same-site cooldown on return");
            if(!DeepReef.Present)
                Check(!T.npc.Take(T.maxNPCs).Any(a=>a.active&&a.type==good[band]),"adjacent garden bypassed cooldown");
        }
        NPC Hunt()
        {
            actor.Center=c+new Vector2(0,band==1?80:-39);
            if(band==1)actor.itemAnimation=12;
            int slot=NPC.NewNPC(new EntitySource_WorldEvent(),tx*16-126,ty*16,evil[band],1,0,0,0,0,actor.whoAmI);
            Check(slot<T.maxNPCs,"open creature slot");
            var n=T.npc[slot];
            n.Center=actor.Center+new Vector2(band==2?-225:-144,0);
            n.target=0;
            Frame(n,"H"+band+"_first");
            return n;
        }
        var nativeContact=typeof(Player).GetMethod("Update_NPCCollision",Instance,null,Type.EmptyTypes,null)!.CreateDelegate<Action<Player>>();
        int wounded=0;
        void LocalContact()
        {
            var saved=engine.GetValue(null);
            try
            {
                Local(true);engine.SetValue(null,fieldKey);
                nativeContact(actor);
            }
            finally{engine.SetValue(null,saved);Local(false);}
        }
        void Clash(bool pulse)
        {
            var n=Hunt();int wind=0,burst=0,contact=0,shotCount=0;
            take.Begin("WildHunt","hunter"+band+(pulse?".chorus":""));
            bool released=false;int previous=-1;
            int hurt=-100,lifeBefore=actor.statLife;
            var fixedTarget=actor.Center;
            float drift=0;var seen=new HashSet<int>();
            for(int i=0;i<280&&n.active;i++)
            {
                Step(n);
                int stage=(int)n.ai[0],age=(int)n.ai[1],span=(int)Prop(n.ModNPC,"Span");
                if(band==0 && i is 25 or 55 or 80 or 180)
                {
                    object m=n.ModNPC;
                    if(stage==1)Write($"MANTIS step={i} pos={n.Center-c} phase={stage}/{age} target={actor.Center-c} hook={(Vector2)Prop(m,"Focus")-c} arc={m.GetType().GetMethod("Unblocked",Instance).Invoke(m,null)}");
                }
                if(stage!=previous){Net(n);previous=stage;}
                if(stage==2)released=true;
                int first=band==2?0:1;
                bool held=stage==2&&age<first;
                bool warning=stage==1||held,pre=held||stage==1&&age>=span+first-2;
                bool fire=stage==2&&age>=first&&age<first+3;
                bool window=(bool)Prop(n.ModNPC,"Dangerous");
                Check(window==(stage==2&&age>=1&&age<=span&&band<2),"body clock and attack pose split");
                if(fire&&band<2)Check(window,"early release");
                if(stage==2&&age>0&&band<2)
                {
                    var pos=(Vector2)n.ModNPC.GetType().GetMethod(band==0?"SwingAt":"RushAt",Instance).Invoke(n.ModNPC,new object[]{age});
                    drift=Math.Max(drift,Vector2.Distance(pos,n.Center));
                }
                int cd=0;bool dangerous=n.ModNPC.CanHitPlayer(actor,ref cd);
                if(dangerous&&n.Hitbox.Intersects(actor.Hitbox))contact++;
                Check(!dangerous || stage==2 && band!=2,"premature contact");
                // Use the real contact pass and native hostile projectile
                // updates. Collision numbers alone are not visual proof.
                LocalContact();
                Projectile shot=null;
                foreach(var a in T.projectile.Take(T.maxProjectiles))
                {
                    if(!a.active || a.ModProjectile is not RibEcho)continue;
                    if(seen.Add(a.whoAmI)){shotCount++;shots++;}
                    LocalNote(a);
                    if(!a.active)continue;
                    var delta=(Vector2)Call(typeof(RibEcho),"At",Prop(a.ModProjectile,"Axis"),Prop(a.ModProjectile,"Voice"),(int)a.ai[0]);
                    var expected=(Vector2)Prop(n.ModNPC,"Origin")+delta;
                    drift=Math.Max(drift,Vector2.Distance(expected,a.Center));
                    shot=a;
                }
                Check(actor.Center==fixedTarget,"receiver moved during contact test");
                if(actor.statLife<lifeBefore&&hurt<0)
                {
                    hurt=i;wounded++;
                    Check(band==2?shotCount>0:dangerous&&n.Hitbox.Intersects(actor.Hitbox),"real hit outside attack window");
                    Write($"CONTACT band={band} late={pulse} frame={i} phase={stage}/{age} life={lifeBefore}>{actor.statLife} centre={actor.Center-c}");
                    if(band==2)take.WorldMark=actor.Center;
                }
                string tag=stage switch{
                    0 when age==12=>"rest",1 when age==11=>"prepare",
                    1 when age==span-2=>"flint",2 when age is 0 or 1 or 4 or 12 or 17=>"fire"+age,
                    3 when age==12=>"winddown",_=>null};
                var prefix="H"+band+(pulse?"b":"a")+"_";
                var r=Frame(n,tag==null?null:prefix+tag,shot);
                if(warning)
                {
                    if(r.ribbon<=0)throw new Exception($"missing lane age={age} state={stage} {r}");
                    if(pre)wind++;
                }
                if(fire)burst++;
                bool second=band==2&&pulse&&stage==2&&age is >=14 and <=18;
                bool wound=i-hurt is >=0 and <3;
                Check((r.cores>0)==(pre||fire||second||wound),$"flash gate stage={stage} age={age} hurt={hurt} frame={i} {r}");
                if(warning&&age==span-3)
                {
                    display.LowFlash=display.QuietTrails=true;
                    Check(Frame(n,prefix+"bright",shot,true).ribbon>0,"comfort hides warning");
                    display.LowFlash=display.QuietTrails=false;
                }
                if(released&&stage==3&&age>=14&&i-hurt>=22)break;
            }
            Write($"PREDATOR band={band} pulse={pulse} fore={wind} burst={burst} body={contact} projectiles={shotCount} drift={drift:F5}");
            Check(released&&wind==2&&burst==3&&drift<.06f,"forecast and real release");
            Check(band==2?shotCount==(pulse?2:1):contact>0,"no active threat");
            Check(hurt>=0&&actor.statLife>0,"no actual local wound in threat window");
        }
        // Run the local effect hook on the SAME native update which
        // actually kills each note. Server-only simulation correctly skips
        // optical marks and cannot be used to certify local interception.
        void LocalNote(Projectile p)
        {
            var saved=engine.GetValue(null);
            try
            {
                Local(true);engine.SetValue(null,fieldKey);
                p.Update(p.whoAmI);
            }
            finally{engine.SetValue(null,saved);Local(false);}
        }
        void Recoil(NPC subject,NPC other=null)
        {
            if(!take.Active)return;
            int duration=other!=null&&DeepReef.Upwelling?40:22;
            for(int j=1;j<=duration&&subject.active;j++)
            {
                Step(subject);
                if(other!=null){other.UpdateNPC(other.whoAmI);updates++;}
                Projectile live=null;
                foreach(var p in T.projectile.Take(T.maxProjectiles))
                {
                    if(!p.active||p.ModProjectile is not RibEcho)continue;
                    LocalNote(p);if(p.active)live=p;
                    else if(other!=null)Check(p.localAI[1]>0,"second note escaped the ward");
                }
                var shot=Frame(subject,null,live,false,other);
                if(other==null&&band==1)Check(shot.cores==0,"a cancelled dash flashed as a hit");
            }
        }
        void Spoil(int kind)
        {
            NPC n=Hunt();bool acted=false;
            take.Begin("WildHunt","counter"+kind);
            for(int i=0;i<170&&n.active;i++)
            {
                if(!acted&&(int)n.ai[0]==1&&n.ai[1]>=11)
                {
                    if(kind==0)
                    {
                        var focus=(Vector2)Prop(n.ModNPC,"Focus");
                        var tile=(focus-Vector2.UnitY).ToTileCoordinates();
                        Block(tile.X-tx,tile.Y-ty,false);
                    }
                    if(kind==1)actor.itemAnimation=0;
                    if(kind==2)
                    {
                        for(int y=-13;y<=0;y++)Block(-6,y,true);
                    }
                    acted=true;
                }
                if(acted&&kind==0)
                {
                    var saved=engine.GetValue(null);
                    try{Local(true);engine.SetValue(null,fieldKey);Step(n);}
                    finally{engine.SetValue(null,saved);Local(false);}
                }
                else Step(n);
                if(kind!=2)
                {
                    if(n.ai[0]==3)
                    {
                        Check(acted&&n.ai[1]<3,"did not interrupt");
                        var result=Frame(n,"cut_"+kind);
                        Check(kind==0?result.cores>0:result.cores==0,"interruption cue mismatch #"+kind);
                        Recoil(n);return;
                    }
                    Check((int)n.ai[0]!=2,"unexpected discharge");
                    if(take.Active)Frame(n);
                }
                else
                {
                    Projectile active=null;
                    foreach(var p in T.projectile.Take(T.maxProjectiles))
                    {
                        if(!p.active||p.ModProjectile is not RibEcho)continue;
                        LocalNote(p);
                        Check(p.Center.X<c.X-70,"note went through wall");
                        if(!p.active)
                        {
                            Check(acted,"wall timing");
                            take.WorldMark=p.Center;
                            Check(Frame(n,"wall_stop").cores>0,"blocked note did not break");
                            Recoil(n);return;
                        }
                        active=p;
                    }
                    if(take.Active)Frame(n,null,active);
                }
            }
            throw new Exception("missing interrupt "+kind);
        }
        void CloseRoute()
        {
            var n=Guide();actor.Center=n.Center;
            for(int i=0;i<55;i++)
            {
                Step(n);
                if(n.ai[0]==2)
                {
                    // Remove its actual support or drain the air-column lip.
                    // Never cheat by materialising a solid over a live NPC.
                    if(band==1){var tile=At(0,1);tile.LiquidAmount=0;}
                    else Block(0,1,false);
                    break;
                }
            }
            Check(n.ai[0]==2,"no guide");
            for(int i=0;i<68&&n.active;i++)Step(n);
            Check(!n.active&&JipAmount(mat[band])==0,"damaged landmark rewarded");
        }
        void NoRide()
        {
            var n=Guide();actor.Center=n.Center;
            for(int i=0;i<255&&n.active;i++)Step(n);
            Check(JipAmount(mat[band])==0&&n.ai[0]!=4,"idle award");
        }
        void Drop()
        {
            var n=Hunt();Step(n);
            int before=JipAmount(mat[band]);
            n.playerInteraction[0]=true;n.lastInteraction=0;
            n.StrikeNPC(new NPC.HitInfo{Damage=n.life+240,HitDirection=1});
            int amount=JipAmount(mat[band])-before;
            Check(!n.active && amount is 1 or 2,"native loot "+amount);
        }
        void Bed()
        {
            // No generated survey, trigger by the game's own 64-cell bed predicate.
            Publish(new byte[]{0});Erase();
            Check(!DeepReef.Present,"unexpected generation on old-map fixture");
            for(int x=-23;x<=23;x++)
            {
                if(band==1)
                {
                    for(int y=-4;y<=9;y++)
                    {
                        if(Math.Abs(x)>7||y>=8)Block(x,y,true);
                        else if(y>0){var q=At(x,y);q.LiquidType=LiquidID.Water;q.LiquidAmount=255;}
                    }
                }
                else for(int y=1;y<=5;y++)Block(x,y,true);
            }
            Check(DeepReef.ZoneAt(c)==band,"bed unrecognised");
            Play(false);
            Check(!T.npc.Take(T.maxNPCs).Any(n=>n.active&&n.ModNPC is EstuaryHunter),"forced predator on hand-built bed");
        }
        void Ambush()
        {
            actor.Center=c+new Vector2(0,band==1?80:-39);
            while(T.GameUpdateCount%23!=0)Tick();
            life.PostUpdateNPCs();
            int Count()=>T.npc.Take(T.maxNPCs).Count(n=>n.active&&n.type==evil[band]);
            Check(Count()==0,"quiet approach should not wake resident");
            actor.itemAnimation=10;actor.velocity=new Vector2(3.2f,0);
            for(int i=0;i<23;i++)Tick();
            life.PostUpdateNPCs();
            Check(Count()==1,"territory did not respond");
            var owner=T.npc.Take(T.maxNPCs).First(n=>n.active&&n.type==evil[band]);
            Check(Vector2.DistanceSquared(owner.Center,actor.Center)>=150*150&&owner.ai[0]==0,"unfair contact");
            owner.active=false;
            for(int i=0;i<23;i++)Tick();
            life.PostUpdateNPCs();
            Check(Count()==0,"ambient farm");
            var info=new NPCSpawnInfo{SpawnTileX=tx,SpawnTileY=ty+(band==1?12:1),Player=actor};
            float chance=owner.ModNPC.SpawnChance(info);
            Check(chance>0,"habitat not in spawn pool");
            info.PlayerInTown=true;Check(owner.ModNPC.SpawnChance(info)==0,"town exclusion");
            Write($"AMBUSH band={band} naturalWeight={chance} wake={owner.Center-c}");
        }
        void Sanctuary(bool chorus)
        {
            var guest=Guide();actor.Center=guest.Center;
            for(int i=0;i<41&&guest.ai[0]!=2;i++)Step(guest);
            Check(guest.ai[0]==2,"polyp failed to wake");
            Vector2 point=(Vector2)Prop(guest.ModNPC,"Home");
            var hunter=Hunt();
            // Let the two wards ingest a travelling note. At the earlier
            // start the upgraded bell already touched the singer's lips:
            // its note correctly vanished after just two updates at x=164.
            hunter.Center-=Vector2.UnitX*72;
            actor.Center=point;
            int fired=0;float caught=0;
            take.Begin("WildHunt","shelter"+(chorus?".chorus":""));
            for(int i=0;i<151&&caught<=0;i++)
            {
                Step(guest);
                hunter.UpdateNPC(hunter.whoAmI);updates++;
                Check(!Collision.SolidCollision(hunter.position,hunter.width,hunter.height),"paired hunter in solid");
                Projectile active=null;
                foreach(var p in T.projectile.Take(T.maxProjectiles))
                {
                    if(!p.active||p.ModProjectile is not RibEcho)continue;
                    fired++;LocalNote(p);
                    if(p.active){active=p;continue;}
                    Check(p.localAI[1]>0,"wall, not ward, consumed note");
                    caught=Vector2.Distance(p.Center,point);
                    take.WorldMark=p.Center;
                    break;
                }
                if(caught>0)
                    Check(Frame(guest,chorus?"ward_late":"ward_begin",active,false,hunter).cores>0,"unlit ward catch");
                else if(take.Active)Frame(guest,null,active,false,hunter);
            }
            Recoil(guest,hunter);
            Write($"SANCTUARY chorus={chorus} flightTicks={fired} swallowedAt={caught:F2}px");
            Check(fired>=3&&(chorus?caught>=158&&caught<=172:caught>=101&&caught<=115),"missing acoustic shadow");
        }
        void LiveSite(Point marker,int zone,int serial)
        {
            // Do not replace natural terrain. Only temporary player, NPC and
            // item slots in the isolated laboratory are owned by this case.
            try
            {
                Release();
                band=zone;
                for(int i=0;i<T.maxNPCs;i++)if(!T.npc[i].active)T.npc[i]=new NPC(){whoAmI=i};
                for(int i=0;i<T.maxItems;i++)if(!T.item[i].active)T.item[i]=new Item(){whoAmI=i};
                var goal=marker.ToWorldCoordinates()+new Vector2(0,zone==1?16:-16);
                actor=JipPlayer(0,"Garden",goal,false);
                T.myPlayer=0;ActorTextures();T.myPlayer=255;
                int baseLoot=JipAmount(mat[band]);
                Tick();while(T.GameUpdateCount%23!=0)Tick();
                life.PostUpdateNPCs();
                var n=T.npc.Take(T.maxNPCs).FirstOrDefault(a=>a.active&&a.type==good[zone]);
                Check(n!=null,"no actual visitor near "+marker);
                var route=(Vector2[])Prop(n.ModNPC,"path");
                Check((Point)Prop(n.ModNPC,"Site")==marker,"wrong landmark");
                actor.Center=n.Center;actualTerrain=true;
                var act=Routine(n,actor,0);float longest=0;int done=0;
                bool exposed=false;
                for(int i=0;i<720&&n.active&&done<3;i++)
                {
                    act();
                    longest=Math.Max(longest,actor.velocity.Length());
                    Check(!Collision.SolidCollision(actor.position,actor.width,actor.height),"actor clipped terrain at "+actor.Center/16);
                    Step(n);
                    if(!n.active)break;
                    int phase=(int)n.ai[0],age=(int)n.ai[1];
                    if(phase==4)done++;
                    if(phase==2&&age is 8 or 14 or 57||phase==3&&age is 12 or 34||phase==4&&age==1||
                        zone==2&&phase==2&&(int)Prop(n.ModNPC,"Pitch")==25)
                    {
                        Vector2 at=(actor.Center+n.Center)*.5f;
                        T.screenPosition=new Vector2((int)at.X-W/2,(int)at.Y-H/2);
                        Frame(n,"Site"+zone+"_"+serial+"_"+phase+"_"+age);
                        exposed=true;
                    }
                }
                var delta=JipAmount(mat[zone])-baseLoot;
                Write($"WILD-GAME band={zone} at={marker} nodes={route.Length} maxDriverPx={longest:F2} award={delta} state={n.ai[0]}");
                Check(delta==(DeepReef.Upwelling?3:2)&&done==3&&exposed,"native site action failed");
            }
            finally{take.End();actualTerrain=false;Release();}
        }
        int nativeTicks=0,nativeSpans=0;
        void Physical(Point marker,int zone,int serial)
        {
            // A second pass. The only initial conditions are position,
            // ownership of a vanilla flipper for the water route, and 100 HP.
            // From the first Update forward there are no position/velocity
            // assignments, gifts, AI writes, teleports or artificial terrain.
            try
            {
                Release();band=zone;
                for(int i=0;i<T.maxNPCs;i++)if(!T.npc[i].active)T.npc[i]=new NPC(){whoAmI=i};
                for(int i=0;i<T.maxItems;i++)if(!T.item[i].active)T.item[i]=new Item(){whoAmI=i};
                var home=marker.ToWorldCoordinates()+new Vector2(0,zone==1?16:-16);
                actor=JipPlayer(0,"Drifter",home,false);
                actor.statLife=actor.statLifeMax=actor.statLifeMax2=100;
                if(zone==1)actor.armor[3].SetDefaults(ItemID.Flipper);
                T.myPlayer=0;ActorTextures();T.myPlayer=255;
                int before=JipAmount(mat[zone]);
                Tick();while(T.GameUpdateCount%23!=0)Tick();
                life.PostUpdateNPCs();
                var n=T.npc.Take(T.maxNPCs).FirstOrDefault(a=>a.active&&a.type==good[zone]);
                Check(n!=null,"native reception");
                var trail=(Vector2[])Prop(n.ModNPC,"path");
                var end=trail[^1];
                bool kicked=false;int held=0;
                var origin=actor.Center;float step=0;
                int tick=0,consumed=0;bool started=false,turned=false;
                float low=0,high=0;
                int h(int dx,float speed)
                {
                    if(Math.Abs(dx)<5)return 0;
                    int side=Math.Sign(dx);
                    float brake=zone==1?1.72f:1.3f;
                    return dx*speed>0&&speed*speed*brake>Math.Abs(dx)+3?-side:side;
                }
                actualTerrain=true;
                string history="";
                int stage=-1;
                take.Begin("WildTides","field"+zone+"."+serial);
                for(;tick<610&&n.active;tick++)
                {
                    int s=(int)n.ai[0];
                    if(s!=stage)
                    {
                        history+=" "+s+"@"+tick;
                        if(s==2)started=true;
                        if(s==3)turned=true;
                        stage=s;
                    }
                    if(s>=4)break;
                    var old=actor.Center;
                    T.screenPosition=new Vector2((int)old.X-W/2,(int)old.Y-H/2);
                    int side=0;
                    actor.controlUp=actor.controlDown=actor.controlJump=actor.controlUseItem=false;
                    if(zone==0)
                    {
                        // Space, steer into the bright landing. Never follow
                        // the body itself. A mistimed jump can be re-tried.
                        side=h((int)((s==3?end.X:home.X)-old.X),actor.velocity.X);
                        actor.controlJump=s==2&&n.ai[1]>=13&&actor.velocity.Y==0 ||
                            s==2&&actor.velocity.Y<0 || s==3&&n.ai[1]<5&&actor.velocity.Y<0;
                    }
                    else if(zone==1)
                    {
                        side=h((int)((s<3?end.X:home.X)-old.X),actor.velocity.X);
                        int beat=(int)Prop(n.ModNPC,"Beat");
                        if(s<2||s==2&&!kicked)
                        {
                            actor.controlDown=true;
                            bool bottom=old.Y>=end.Y+6||old.Y>=end.Y-1&&actor.velocity.Y==0;
                            if(s==2 && bottom && Math.Abs(end.X-old.X)<22 && beat is >=6 and <=46)kicked=true;
                        }
                        if(s==3||kicked)
                        {
                            actor.controlDown=false;
                            actor.controlJump=actor.velocity.Y>-.2f;
                            if(s==2&&old.Y<end.Y-65)kicked=false;
                        }
                    }
                    else if(s==2)
                    {
                        if(Math.Abs(end.X-old.X)>34)side=h((int)(end.X-old.X),actor.velocity.X);
                        else
                        {
                            int face=old.X<home.X?1:-1;
                            side=actor.direction==face?0:face;
                            if((bool)Prop(n.ModNPC,"Listening")&&actor.direction==face)
                                actor.controlDown=++held<=33;
                        }
                    }
                    actor.controlLeft=side<0;actor.controlRight=side>0;
                    actor.Update(0);
                    nativeTicks++;
                    float here=Vector2.Distance(old,actor.Center);
                    step=MathF.Max(step,here);
                    low=MathF.Max(low,actor.Center.Y-origin.Y);
                    high=MathF.Max(high,origin.Y-actor.Center.Y);
                    Check(here<24&&actor.active&&!actor.dead&&actor.statLife>0,"impossible player motion");
                    Step(n);
                    bool key=n.ai[0]==2&&n.ai[1] is 9 or 39||n.ai[0]==3&&n.ai[1]==7||
                        zone==2&&n.ai[0]==2&&(int)Prop(n.ModNPC,"Pitch")==26;
                    if(key||take.Active)
                    {
                        var middle=actor.Center;
                        T.screenPosition=new Vector2((int)middle.X-W/2,(int)middle.Y-H/2);
                        Frame(n,key?"Keys"+zone+"_"+serial+"_"+(int)n.ai[0]+"_"+(int)n.ai[1]:null);
                    }
                    if(tick%60==59)history+=$" [{(actor.Center-home)/16}|{(n.Center-home)/16} vy={actor.velocity.Y:F1} beat={Prop(n.ModNPC,"Beat")} hold={Prop(n.ModNPC,"Pitch")}]";
                    if(Vector2.DistanceSquared(actor.Center,home)>460*460)break;
                }
                consumed=JipAmount(mat[zone])-before+actor.inventory.Where(it=>it.type==mat[zone]).Sum(it=>it.stack);
                Write($"KEY-GAME band={zone} site={marker} route={(end-home)/16} inputTicks={tick} maxStep={step:F2} depth={low:F1} up={high:F1} hp={actor.statLife} flippers={zone==1} award={consumed} path={history}");
                Check(started&&turned&&consumed==(DeepReef.Upwelling?3:2),"native game failed");
                nativeSpans++;
                if(take.Active||zone==0)
                {
                    actor.controlLeft=actor.controlRight=actor.controlUp=actor.controlDown=actor.controlJump=false;
                    for(int i=0;i<27&&n.active;i++)
                    {
                        actor.Update(0);Step(n);
                        T.screenPosition=new Vector2((int)actor.Center.X-W/2,(int)actor.Center.Y-H/2);
                        if(take.Active)Frame(n);
                    }
                    if(zone==0)
                    {
                        Write($"LANDING {marker} at={(actor.Center-home)/16} hp={actor.statLife} vy={actor.velocity.Y} ankle={actor.Bottom}/16");
                        Check(!actor.dead&&actor.statLife==100&&actor.velocity.Y==0&&MathF.Abs(home.Y-actor.Center.Y)<6,"wind court led into shaft");
                    }
                }
            }
            finally{take.End();actualTerrain=false;Release();}
        }
        void RealSites()
        {
            if(!DeepReef.Present){Write("ESTUARY no generated shelf in this world; scratch fixtures only.");return;}
            for(int zone=0;zone<3;zone++)
            {
                int total=0,clear=0;float length=0;
                var points=(IReadOnlyList<Point>)Call(typeof(DeepReef),"Signs",zone);
                int serial=0,physical=0;
                foreach(var site in points)
                {
                    object[] args={site,zone,null};total++;
                    if(!(bool)Call(grid,"Route",args))continue;
                    var path=(Vector2[])args[2];clear++;
                    try{LiveSite(site,zone,serial++);}
                    catch(Exception e){bad.Add("natural "+zone+"."+serial);Write("WILD-GAME FAIL at "+site+" "+e);}
                    physical++;
                    try{Physical(site,zone,serial-1);}
                    catch(Exception e){bad.Add("controls "+zone+"."+serial);Write("KEY-GAME FAIL "+zone+" at "+site+" "+e);}
                    for(int i=1;i<path.Length;i++)
                    {
                        float d=Vector2.Distance(path[i],path[i-1]);
                        Check(d==16,"unconnected native route");
                        length+=d/16;
                    }
                }
                Write($"ESTUARY real band={zone} actual landings {clear}/{total} walkable path length {length} tiles");
                Check(clear>0,"all native landmarks unusable band "+zone);
                Check(physical==clear,"missing control test at a live site");
                if(zone==0)Check(windFront>0,"no avatar-overlap sample for Windstitch");
                if(zone==1)Check(pearlsFront>0,"no avatar-overlap sample for Breath Vesicle");
                if(zone==2)Check(fryFront>0,"no avatar-overlap sample for Lantern Fry");
            }
        }
        try
        {
            T.soundVolume=0;T.screenWidth=W;T.screenHeight=H;
            T.GameViewMatrix=new Terraria.Graphics.SpriteViewMatrix(device);
            for(int j=0;j<T.combatText.Length;j++)T.combatText[j]=new CombatText();
            Terraria.GameContent.FontAssets.CombatText=new[]{Supply(font),Supply(font)};
            Write("ESTUARY isolated NPC.UpdateNPC, FNA and private simulated party. Not external clients.");
            try{RealSites();}catch(Exception e){bad.Add("natural");Write("ESTUARY natural FAIL "+e);}
            for(int i=0;i<3;i++)
            {
                Case("friend "+i,i,false,()=>Play(false));
                Case("return "+i,i,true,()=>Play(true));
                Case("bed "+i,i,false,Bed);
                Case("silent "+i,i,false,NoRide);
                Case("no shortcut "+i,i,false,NoShortcut);
                Case("broken "+i,i,false,CloseRoute);
                Case("territory "+i,i,false,Ambush);
                Case("hunter "+i,i,false,()=>Clash(false));
                Case("counter "+i,i,false,()=>Spoil(i));
                Case("drop "+i,i,false,Drop);
            }
            Case("ward",2,false,()=>Sanctuary(false));
            Case("chorus ward",2,true,()=>Sanctuary(true));
            Case("second phrase",2,true,()=>Clash(true));
            if(integrated)
            {
                Write("FIELD signs = "+string.Join(",",callBook));
                foreach(int code in new[]{100,102,103,115,117,118,130,132,136,137,138,139,133})
                    Check(callBook.Contains(code),"animal cue absent "+code);
            }
            ribbonTest.Report(s=>Write(s),17);
            Write($"ESTUARY contacts: {wounded}/4 genuine injuries; local shoulder transfers={transfers}, max relative delta={pearlStep:F2}");
            Write($"ESTUARY hands: {nativeSpans} natural routes / {nativeTicks} real Player.Update calls");
            Write($"ESTUARY terrain samples from Main.tile = {tilesRendered}; front-layer occlusion verified on {windFront} tuft, {pearlsFront} pearl, {fryFront} fry frames");
            Write($"ESTUARY completed {completed}/{runs}; {updates} native NPC.UpdateNPC ticks, {shots} notes");
            Write($"ESTUARY FNA {frames} frames / {pictures} snapshots; peak {peak} commands / {peakMotes} motes; failed: "+string.Join(", ",bad));
            Check(bad.Count==0&&completed==runs,"Estuary aggregate");
        }
        finally
        {
            Release();Publish(archive);
            actor=oldActor;Terraria.GameContent.FontAssets.CombatText=oldFonts;
            Array.Copy(oldNumbers,T.combatText,oldNumbers.Length);
            T.GameViewMatrix=matrix;AdvanceClock(unchecked((int)sourceTick));
            T.GlobalTimeWrappedHourly=global;T.timeForVisualEffects=visual;
            display.LowFlash=dim;display.QuietTrails=quiet;
            T.myPlayer=me;T.screenWidth=w0;T.screenHeight=h0;T.screenPosition=camera;T.soundVolume=vol;
        }
        Check(Blank(tx,ty)&&archive.SequenceEqual(Shelf()),"Estuary cleanup");
    }
}
