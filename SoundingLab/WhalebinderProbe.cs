using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Aftertides;
using T=Terraria.Main;

namespace SoundingLab;

// Copy only to SoundingLab. In Probe.Run, AFTER the legacy player is created:
// if(reach=="whalebinder"){WhalebinderChecks();return;}
// No server boot, saves, config mutation or player interaction in this file.
// Optional AFTERTIDES_OPHIDIAN_MOVIE=1 uses the existing private FNA recorder.
public sealed partial class Probe
{
    // One unregistered rectangle carries many counterfactual controls.
    // We ask the actual NPCs and note objects for eligibility, never touch
    // the real test actor or invoke Hurt/Strike on these shadow routes.
    sealed class Counterwake
    {
        sealed class Trace
        {
            public Vector2 Here,Motion,End;
            public int Lag,Along,Across,First=-1,Index=-1,EndTick=-1,Head,Body,After,Notes;
            public float Cap,Force;
            public void Swim(Vector2 goal)
            {
                var delta=goal-Here;float a=Force;
                var v=delta.SafeNormalize(Vector2.Zero)*MathF.Min(Cap,MathF.Max(0,
                    MathF.Sqrt(2*a*delta.Length()+a*a*.25f)-a*.5f));
                var diff=v-Motion;
                Motion+=diff.SafeNormalize(Vector2.Zero)*MathF.Min(a,diff.Length());
                Here+=Motion;
            }
        }
        readonly List<Trace> routes=new();
        readonly List<string> cases=new(){"phase\tmove\tstart\tpass\tdraw\talong\tacross\tcap\tdelay\thead\tnotes\tbody\tpost\tfirst\tlink\treached"};
        readonly List<string> track=new(){"tick\tphase\tmove\tage\tactorX\tactorY\tfirst\tlast\tpins"};
        readonly Player ghost;
        int phase,start=-1,pass=-1,draw=-1;
        string maneuver;
        Vector2 refuge,forward,sight;
        public Counterwake()
        {
            var random=T.rand;
            try
            {
                T.rand=new Terraria.Utilities.UnifiedRandom(18139);
                ghost=new Player{active=false,whoAmI=T.maxPlayers,width=20,height=42};
            }
            finally{T.rand=random;}
        }
        void Close()
        {
            foreach(var p in routes)
                cases.Add(FormattableString.Invariant($"{phase}\t{maneuver}\t{start}\t{pass}\t{draw}\t{p.Along}\t{p.Across}\t{p.Cap:F1}\t{p.Lag}\t{p.Head}\t{p.Notes}\t{p.Body}\t{p.After}\t{p.First}\t{p.Index}\t{p.EndTick}"));
            routes.Clear();
        }
        public void Test(int tick,Whalebinder boss,NPC[] links,Vector2 at)
        {
            int low=-1,high=-1;
            var head=boss.NPC;
            var mode=boss.ActionName;
            var record=new System.Text.StringBuilder(860);
            for(int j=0;j<=links.Length;j++)
            {
                var v=j==0?head.Center:links[j-1].Center;
                if(boss.IsHarmful(j)){if(low<0)low=j;high=j;}
                record.Append(FormattableString.Invariant($"\t{v.X:F3},{v.Y:F3}"));
            }
            track.Add(FormattableString.Invariant($"{tick}\t{boss.Movement+1}\t{mode}\t{boss.ActionTick}\t{at.X:F2}\t{at.Y:F2}\t{low}\t{high}")+record);
            if(mode is "BiteSign" or "TailSign" && boss.ActionTick==0)
            {
                Close();start=tick;pass=draw=-1;phase=boss.Movement+1;maneuver=mode;
                const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
                var rope=typeof(Whalebinder).GetField("Rope",flags).GetValue(boss);
                Vector2 Pose(string name)=>(Vector2)rope.GetType().GetProperty(name,flags).GetValue(rope);
                refuge=boss.QuietWater;forward=Pose("Forward");sight=Pose("Sight");
                var side=(refuge-sight).SafeNormalize(Vector2.UnitY);
                foreach(int x in new[]{-192,-96,0,48,96,144,192,240,288})
                foreach(int y in new[]{-92,0,92,138})
                foreach(int delay in new[]{0,38})
                for(int k=0;k<2;k++)
                    routes.Add(new Trace{Here=at,End=sight+x*forward+y*side,Lag=delay,Along=x,Across=y,
                        Cap=k==0?7.9f:9.2f,Force=k==0?.72f:.88f});
            }
            if(routes.Count==0)return;
            if(pass<0 && mode is "Bite" or "Return" && Vector2.Dot(head.Center-sight,forward)>=0)pass=tick;
            if(mode=="DrawOff" && draw<0)draw=tick;
            if(draw>=0 && tick>draw+56 && mode is "Reach" or "SetStage"){Close();return;}
            if(mode is not ("BiteSign" or "TailSign" or "Bite" or "Return" or "DrawOff" or "Reach" or "SetStage")){Close();return;}
            foreach(var p in routes)
            {
                if(tick-start>=14)p.Swim(pass>=0 && tick>=pass+p.Lag?p.End:refuge);
                if(pass>=0 && p.EndTick<0 && Vector2.DistanceSquared(p.Here,p.End)<4)p.EndTick=tick;
                ghost.Center=p.Here;
                int slot=0;
                if(head.Hitbox.Intersects(ghost.Hitbox)&&boss.CanHitPlayer(ghost,ref slot))p.Head++;
                foreach(var n in links)
                {
                    if(!n.Hitbox.Intersects(ghost.Hitbox)||!n.ModNPC.CanHitPlayer(ghost,ref slot))continue;
                    if(p.First<0){p.First=tick;p.Index=((WhalebinderSpine)n.ModNPC).Link;}
                    p.Body++;
                    if(mode=="DrawOff")p.After++;
                    break;
                }
                foreach(var shot in T.ActiveProjectiles)
                {
                    if(shot.ModProjectile is not WhalebinderNote note || note.CanDamage()!=true)continue;
                    if(note.Colliding(shot.Hitbox,ghost.Hitbox)==true){p.Notes++;break;}
                }
            }
        }
        public void Save(string prefix)
        {
            Close();
            File.WriteAllLines(prefix+"-wake.tsv",cases);
            File.WriteAllLines(prefix+"-swim.tsv",track);
        }
    }

    void WhalebinderChecks()
    {
        Check(T.dedServ && T.netMode==NetmodeID.Server && !T.gameMenu &&
              T.worldName.StartsWith("Driftglass",StringComparison.Ordinal) &&
              Path.GetFullPath(T.SavePath).TrimEnd('\\').Equals(Lab,StringComparison.OrdinalIgnoreCase) &&
              File.Exists(Lab+@"\qa-local.flag") && !T.ActiveWorldFileData.IsCloudSave &&
              !T.player.Take(T.maxPlayers).Skip(1).Any(p=>p?.active==true) &&
              Netplay.Clients?.Any(c=>c?.Socket?.IsConnected()==true)!=true,"whalebinder: isolated Driftglass only");
        Check(!(bool)Ask("Busy") && !(bool)GetPass("Running") &&
              !T.projectile.Take(T.maxProjectiles).Any(p=>p?.active==true),"whalebinder: clear field");
        var world=ModContent.GetInstance<WhalebinderWorld>();
        var voyage=ModContent.GetInstance<Voyage>();
        var chorus=typeof(DeepReef).GetProperty("Chorus",LocalStatic);
        bool moon=NPC.downedMoonlord,had=DeepReef.Chorus,hard=T.hardMode;
        int me=T.myPlayer,w=T.screenWidth,h=T.screenHeight;
        var camera=T.screenPosition;
        uint tick=T.GameUpdateCount;
        var tag=new TagCompound();world.SaveWorldData(tag);
        var before=new TagCompound();voyage.SaveWorldData(before);
        var savedPack=actor.inventory.ToArray();Vector2 orig=actor.Center;
        var c=new Vector2(T.spawnTileX*16,128*16);
        int call=ModContent.ItemType<WhalebinderCall>(),scale=ModContent.ItemType<WhalebinderScale>();
        int type=ModContent.NPCType<Whalebinder>();
        var fx=ProgramType("TideFX");
        var flight=ProgramType("SurgeFragments");
        var display=ModContent.GetInstance<global::Aftertides.Display>();
        bool quiet=display?.QuietTrails??false,dim=display?.LowFlash??false;
        bool movie=device!=null && Environment.GetEnvironmentVariable("AFTERTIDES_OPHIDIAN_MOVIE")=="1";
        bool matrix=Environment.GetEnvironmentVariable("AFTERTIDES_OPHIDIAN_MATRIX")=="1";
        int frames=0,paint=0,peak=0,quills=0,cuts=0,bends=0,loops=0,chip=0,wire=0;
        var forms=new HashSet<string>();
        int[] visible=new int[3],armedOnce=new int[3],overlap=new int[3];
        int rests=0,turns=0,silences=0,routes=0,forecasts=0,armedQuills=0,recalled=0;
        var schedule=new List<string>{"tick\tphase\tbeat\tpart\tfirstVisible\tfirstArmed\tdamagingTogether\tactiveBody"};
        bool IsOwned(Projectile p)=>p.active && p.ModProjectile is WhalebinderNote or WhalebinderQuill;
        var cues=new List<string>{"tick\tclip\tgain\tsemitones\tdx\tdy"};
        var focus=c;
        void Note(int index,string clip,Vector2 point,float gain,int semitones=0)
        {
            if(!movie&&!matrix)return;
            var local=point-actor.Center;
            cues.Add(FormattableString.Invariant($"{index}\t{clip}\t{gain:0.###}\t{semitones}\t{local.X:0.##}\t{local.Y:0.##}"));
        }
        var shots=new HashSet<string>();
        int Meter(string n)=>(int)fx.GetProperty(n,LocalStatic).GetValue(null);
        void Summon(params byte[] bytes)
        {
            using var r=new BinaryReader(new MemoryStream(bytes));
            ModContent.GetInstance<global::Aftertides.Aftertides>().HandlePacket(r,actor.whoAmI);
        }
        void Draw(NPC boss,string label,int sample)
        {
            if(device==null)return;
            bool record=movie && sample%2==0;
            if(label!=null && !shots.Add(label))label=null;
            if(label==null && !record)return;
            bool bright=label=="Bright";
            T.screenPosition=(matrix&&!movie?actor.Center:focus)-new Vector2(W/2,H/2);
            device.SetRenderTarget(target);
            int owner=T.myPlayer;
            try
            {
                T.myPlayer=0;
                device.Clear(bright?new Color(242,236,214):new Color(14,23,41));
                world.PostDrawTiles();
                batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
                try
                {
                    if(!bright)TideWindow.Paint(batch,W,H,T.screenPosition,13,1,sample/60f,1,0);
                    if(boss!=null)
                    {
                        Check(!boss.ModNPC.PreDraw(batch,T.screenPosition,Color.White),"custom body");
                        // Drawing the links after the head may not submit its effects twice.
                        int first=Meter("Count");
                        foreach(NPC n in T.ActiveNPCs)
                            if(n.ModNPC is WhalebinderSpine)n.ModNPC.PreDraw(batch,T.screenPosition,Color.White);
                        Check(Meter("Count")==first,"tail re-queued visual effects");
                        foreach(Projectile p in T.ActiveProjectiles)
                            if(p.ModProjectile is WhalebinderQuill q)q.Paint(batch,T.screenPosition);
                            else if(p.ModProjectile is WhalebinderNote page)page.Paint(batch,T.screenPosition);
                            else if(p.ModProjectile is WhaleInk stroke && stroke.Age>=1)stroke.Paint(batch,T.screenPosition);
                            else if(p.ModProjectile is WhaleSinger singer)singer.Paint(batch,T.screenPosition);
                            else if(p.ModProjectile is LittleKnot pet)pet.Paint(batch,T.screenPosition);
                    }
                }
                finally{batch.End();}
                int queued=Meter("Count");
                peak=Math.Max(peak,queued);
                var blend=device.BlendState;var raster=device.RasterizerState;var depth=device.DepthStencilState;
                var a=device.Textures[0];var b=device.Textures[1];var sa=device.SamplerStates[0];var sb=device.SamplerStates[1];
                Call(fx,"Flush",device,Matrix.Identity);
                Check(Meter("Count")==0 && Meter("Overflow")==0 && device.BlendState==blend &&
                      device.RasterizerState==raster && device.DepthStencilState==depth &&
                      device.Textures[0]==a && device.Textures[1]==b && device.SamplerStates[0]==sa &&
                      device.SamplerStates[1]==sb,"whalebinder: shared render state restored");
                if(font!=null)
                {
                    batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
                    try{ DrawTestActor(); }
                    finally{batch.End();}
                }
                paint++;
            }
            finally{device.SetRenderTarget(null);T.myPlayer=owner;}
            if(label!=null)
            {
                using var file=File.Create(Log+"FNA\\Whalebinder_"+T.GameMode+"_"+label+".png");
                target.SaveAsPng(file,W,H);
            }
            // The bright-background stress plate is not part of the film.
            if(record && bright){Draw(boss,null,sample);return;}
            if(record)Frame();
            if(matrix && !movie && display!=null && label is "Warning" or "ThroughGate" or "Duet" or
                "KnotHush" or "TwinHush" or "Pairs" or "Reeds" or "Page" or "Tail" or "Eye" or "WornFold" or "WornLead")
            {
                bool oldLow=display.LowFlash,oldQuiet=display.QuietTrails;
                try{display.LowFlash=true;display.QuietTrails=true;Draw(boss,label+"Quiet",sample);}
                finally{display.LowFlash=oldLow;display.QuietTrails=oldQuiet;}
            }
        }

        try
        {
            world.ClearWorld();voyage.ClearWorld();
            Check(!WhalebinderWorld.Downed && Voyage.Progress==0,"empty side route");
            Check(Language.Exists("Mods.Aftertides.Bestiary.Whalebinder") &&
                Language.Exists("Mods.Aftertides.Whalebinder.Rise") &&
                Language.Exists("Mods.Aftertides.Items.WhalebinderCall.Tooltip") &&
                Language.Exists("Mods.Aftertides.Projectiles.WhalebinderQuill.DisplayName"),"bilingual keys registered");
            var recipes=T.recipe.Take(Recipe.numRecipes).Where(r=>!r.Disabled&&r.createItem.type==call).ToArray();
            Check(recipes.Length==2 && recipes.All(r=>r.requiredTile.Contains(TileID.MythrilAnvil)&&
                r.requiredItem.Any(i=>i.type==ModContent.ItemType<OctaveInk>()&&i.stack==6)) &&
                recipes.Any(r=>r.requiredItem.Any(i=>i.type==ItemID.SoulofFlight&&i.stack==3)&&r.Conditions.Count>0) &&
                recipes.Any(r=>r.requiredItem.Any(i=>i.type==ModContent.ItemType<HarmonicShard>()&&i.stack==3)),
                "normal and legacy whistle recipes");
            actor.Center=c;actor.velocity=Vector2.Zero;actor.direction=1;
            var whistle=actor.inventory[3]=new Item(call);
            Check(!whistle.consumable && whistle.maxStack==1,"reusable call");
            actor.inventory[6]=new Item(ModContent.ItemType<Organ>());
            T.hardMode=true;NPC.downedMoonlord=false;
            Check(!WhalebinderWorld.Request(actor),"reject before Moon Lord");
            NPC.downedMoonlord=true;
            Check(!WhalebinderWorld.Request(actor),"reject before Fugue");
            Voyage.Record(13);uint required=Voyage.Completed;
            Check(Voyage.Progress==1 && Voyage.Cleared(13) && !Voyage.Cleared(14),"not gated by later bosses");
            actor.inventory[58]=actor.inventory[6];actor.inventory[6]=new Item();
            chorus.SetValue(null,false);
            Check(!WhalebinderWorld.Request(actor),"item on cursor cannot satisfy old route");
            chorus.SetValue(null,true);
            Check(WhalebinderWorld.Gate(actor)=="","Whalefall chorus route");
            chorus.SetValue(null,false);
            actor.inventory[6]=actor.inventory[58];actor.inventory[58]=new Item();
            Check(WhalebinderWorld.Gate(actor)=="","Organ route");
            actor.inventory[6]=new Item(ModContent.ItemType<Resonator>());
            Check(WhalebinderWorld.Gate(actor)=="","Resonator route");
            actor.inventory[3]=new Item();actor.inventory[58]=whistle;
            Check(!WhalebinderWorld.Request(actor),"whistle on cursor cannot summon");
            actor.inventory[3]=whistle;actor.inventory[58]=new Item();
            if(device!=null)
            {
                if(matrix && !movie && display!=null){display.LowFlash=false;display.QuietTrails=false;}
                T.screenWidth=W;T.screenHeight=H;
                T.GameViewMatrix??=new Terraria.Graphics.SpriteViewMatrix(device);
                if(font!=null){T.myPlayer=0;ActorTextures();T.myPlayer=me;}
                Call(flight,"Replay",true);Call(fx,"Reset");
                if(movie)OpenMovie("Whalebinder_"+T.GameMode);
            }
            Summon(121,0);Check(!NPC.AnyNPCs(type),"reject payload on empty command");
            Summon(121);Check(NPC.AnyNPCs(type),"real mod packet entry point");
            Check(!WhalebinderWorld.Request(actor) && !(bool)Ask("TryCall",actor,14),"reject overlaps");
            var head=T.npc.Single(n=>n.active&&n.type==type);
            var worm=(Whalebinder)head.ModNPC;
            var links=T.npc.Where(n=>n.active&&n.ModNPC is WhalebinderSpine)
                .OrderBy(n=>((WhalebinderSpine)n.ModNPC).Link).ToArray();
            Check(links.Length==worm.SegmentCount && links.All(n=>n.realLife==head.whoAmI),"all links attached");
            var versions=new HashSet<int>();
            bool scar=false,cut=false,armed=false,observed=false,freed=false,joined=false;
            Vector2 pilot=c,dodge=c;
            int breaksAt=-1;
            float maxSpan=0;
            var samples=new HashSet<string>();
            var proof=matrix && !movie?new Counterwake():null;
            for(int i=0;i<3800;i++)
            {
                AdvanceClock(7100+i);frames++;
                int j=i;
                if(i==726)head.life=(int)(head.lifeMax*.59f);
                if(i==1570)head.life=(int)(head.lifeMax*.27f);
                // A moving actor, not a teleported flag: thread the actual
                // opening during the first loop, later break the live clasp.
                var destination=c+new Vector2(76*MathF.Sin(j*.028f),42*MathF.Sin(j*.039f));
                if(worm.ActionName=="Hitch" && worm.EscapeCount==0)
                {
                    var mouth=(head.Center+links[^1].Center)*.5f;
                    var direction=(mouth-links[links.Length/2-1].Center).SafeNormalize(Vector2.UnitX);
                    destination=pilot=mouth+direction*92;
                }
                else if(worm.ActionName=="Freed" && worm.ActionTick<=30)destination=pilot;
                else if((worm.ActionName=="BiteSign" || worm.ActionName=="TailSign") && worm.ActionTick>=12)
                    destination=dodge=worm.QuietWater;
                else if(worm.ActionName is "Bite" or "Return" or "DrawOff")destination=dodge;
                else if(worm.ActionName is "Hush" or "Declare")destination=worm.QuietWater;
                var stride=destination-actor.Center;
                float step=Math.Min(stride.Length(),10.3f);
                Vector2 now=actor.Center+stride.SafeNormalize(Vector2.Zero)*step;
                actor.velocity=now-actor.Center;actor.Center=now;actor.direction=actor.velocity.X>0?1:-1;
                focus=Vector2.Lerp(focus,Vector2.Lerp(c,actor.Center,.63f),.163f);
                head.UpdateNPC(head.whoAmI);
                Check(head.active && head.life>0,"boss persisted at "+i+" / "+worm.ActionName);
                versions.Add(worm.Movement);
                string mode=worm.ActionName;
                int age=worm.ActionTick;
                if(i==0)Note(i,"Wake",head.Center,.51f);
                if(age==0)
                {
                    switch(mode)
                    {
                        case "Reach" when worm.ActionLength>=48:
                        case "SetStage":Note(i,"Settle",head.Center,.22f);break;
                        case "Hoist":Note(i,"Hoist",worm.QuietWater,.41f,worm.Movement==2?3:0);turns++;break;
                        case "Hush":Note(i,"Hush",worm.QuietWater,.36f);break;
                        case "Declare":Note(i,"Open",worm.QuietWater,.52f);break;
                        case "BiteSign":case "LoopSign":Note(i,"Draw",head.Center,.35f);break;
                        case "TailSign":Note(i,"Turn",links[^1].Center,.39f);break;
                        case "Bite":case "Wind":case "Return":Note(i,"Strike",head.Center,.54f);break;
                        case "Hitch":Note(i,"Draw",head.Center,.35f,3);break;
                        case "Haul":Note(i,"Strike",links[links.Length/2-1].Center,.54f,-3);break;
                        case "Freed":Note(i,worm.CutCount>0?"Answer":"Near",actor.Center,worm.CutCount>0?.61f:.55f);break;
                    }
                }
                if(mode=="Freed")
                {
                    Check(!worm.IsHarmful(0) && Enumerable.Range(1,links.Length).All(k=>!worm.IsHarmful(k)) &&
                        !T.projectile.Any(IsOwned),"no hazard after release");
                    if(age==7)
                    {
                        Check(worm.EscapeCount==1 && head.CalculateHitInfo(1210,1,false,0,DamageClass.Melee,false).Damage>1500,
                            "voluntary exit rewarded");
                        freed=true;
                    }
                }
                if(mode=="Broken" && age==73 && freed)
                {
                    Check(head.CalculateHitInfo(1210,1,false,0,DamageClass.Melee,false).Damage>1500,
                        "duet extends the counter");
                    joined=true;
                }
                if(mode=="Return"&&age==1)bends++;
                if(mode=="Haul"&&age==1)loops++;
                Vector2 prev=head.Center;
                int slot=0;
                foreach(var n in links)
                {
                    n.UpdateNPC(n.whoAmI);
                    int link=((WhalebinderSpine)n.ModNPC).Link;
                    float d=Vector2.Distance(n.Center,prev);
                    Check(n.active && n.realLife==head.whoAmI && d<=52.5f && float.IsFinite(d),
                        $"detached spine t={i}, link={link}, d={d}");
                    maxSpan=Math.Max(maxSpan,d);prev=n.Center;
                    if(!observed && worm.IsHarmful(link) && link==8)
                    {
                        var old=actor.Center;actor.Center=n.Center;
                        Check(n.ModNPC.CanHitPlayer(actor,ref slot),"real body contact");actor.Center=old;observed=true;
                    }
                    if(worm.BrokenLink>0 && Math.Abs(link-worm.BrokenLink)<=3)
                        Check(n.dontTakeDamage && !worm.IsHarmful(link),"hole with no collision");
                }
                if(!scar && mode=="BiteSign"&&age==22)
                {
                    var n=links[worm.WeakLink-1];int hp=head.life;
                    var hit=n.CalculateHitInfo(276,1,false,0,DamageClass.Melee,false);
                    n.StrikeNPC(hit);
                    Note(i,"Twine",n.Center,.25f);
                    Check(head.life<hp && worm.KnotHealth>0,"realLife hit reaches shared pool");
                    scar=true;chip=hp-head.life;
                }
                if(samples.Add(mode+worm.Movement))
                {
                    using var s=new MemoryStream();
                    using(var writer=new BinaryWriter(s,System.Text.Encoding.UTF8,true))worm.SendExtraAI(writer);
                    Check(s.Length>100 && s.Length<1100,"compact joining snapshot");wire++;
                }
                int together=0,appeared=0,firstHarm=0;
                string section="";
                var stage=worm.Movement;
                foreach(Projectile p in T.ActiveProjectiles)
                {
                    if(p.ModProjectile is WhalebinderNote paper)
                    {
                        paper.AI();if(!p.active)continue;
                        if(paper.BeatIndex==1)
                        {
                            appeared++;visible[stage]++;
                            if(forms.Add(paper.Form))
                            {
                                using var s=new MemoryStream();
                                using(var tx=new BinaryWriter(s,System.Text.Encoding.UTF8,true))paper.SendExtraAI(tx);
                                s.Position=0;
                                var anchor=p.Center;
                                using(var rx=new BinaryReader(s,System.Text.Encoding.UTF8,true))paper.ReceiveExtraAI(rx);
                                Check(s.Length<50 && s.Position==s.Length && p.Center==anchor,
                                    "synchronized cue: "+paper.Form);
                            }
                            section=paper.Form;
                        }
                        if(paper.BeatIndex==paper.Warning && paper.First)
                            Note(i,paper.Timbre,p.Center,paper.Level,paper.PitchStep);
                        if(paper.BeatIndex<=paper.Warning)
                        {
                            Check(paper.Warning>=25 && paper.CanDamage()==false,"unarmed forecast "+paper.Form);
                            if(paper.BeatIndex>=0)forecasts++;
                        }
                        else
                        {
                            together++;
                            if(paper.BeatIndex==paper.Warning+1){armedOnce[stage]++;firstHarm++;section=paper.Form;}
                            Check(paper.CanDamage()==true && paper.Colliding(p.Hitbox,p.Hitbox)==true,"active "+paper.Form);
                            if(mode is "Bite" or "Return" or "Declare" or "DrawOff")
                            {
                                var safe=mode=="Declare"?worm.QuietWater:dodge;
                                Check(paper.Colliding(p.Hitbox,new Rectangle((int)safe.X-10,(int)safe.Y-21,20,42))==false,
                                    "decorative channel invaded by "+paper.Form);
                                routes++;
                            }
                        }
                        continue;
                    }
                    if(p.ModProjectile is not WhalebinderQuill q)continue;
                    q.AI();if(!p.active)continue;
                    if(q.Beat==1)quills++;
                    if(q.Beat+1==q.ArmsAt && p.ai[2]<=13)
                        Note(i,"Shear",p.Center,.29f,(int)p.ai[2]==5?0:(int)p.ai[2]==9?3:7);
                    if(q.Beat<q.ArmsAt)Check(q.CanDamage()==false,"inactive scute forecast");
                    if(q.Beat>=q.ArmsAt)
                    {
                        together++;
                        if(q.Beat==q.ArmsAt)armedQuills++;
                        Check(q.CanDamage()==true && q.Colliding(p.Hitbox,p.Hitbox)==true,"active arc");armed=true;
                    }
                }
                proof?.Test(i,worm,links,actor.Center);
                int dangerousBody=Enumerable.Range(0,links.Length+1).Count(worm.IsHarmful);
                overlap[stage]=Math.Max(overlap[stage],together);
                if(mode is "Reach" or "SetStage" or "Broken" or "Freed" or "Hoist" or "Hush")
                {
                    Check(together==0 && dangerousBody==0,$"no damage during {mode} {age}");
                    if(mode=="Hush")silences++;
                    if(mode is "Reach" or "SetStage" or "Broken" or "Freed")rests++;
                }
                schedule.Add($"{i}\t{stage+1}\t{mode}\t{section}\t{appeared}\t{firstHarm}\t{together}\t{dangerousBody}");
                if(mode=="Hitch" && ((!cut && worm.Movement==2 && age==71) ||
                    (worm.Movement==1 && age==32 && cuts==0 && freed)))
                {
                    var n=links[worm.WeakLink-1];int hp=head.life;
                    var from=n.Center;
                    recalled+=T.projectile.Count(IsOwned);
                    var hit=n.CalculateHitInfo(worm.KnotHealth+850,1,false,0,DamageClass.Melee,false);
                    n.StrikeNPC(hit);
                    Note(i,"Twine",from,.25f);Note(i,"Knot",from,.56f);
                    Note(i,freed?"Answer":"Deep",from,freed?.61f:.48f);
                    Check(head.life<hp && worm.ActionName=="Broken" && worm.CutCount==cuts+1 && worm.BrokenLink>0,
                        "server strike diverts current trajectory");
                    Check(!T.projectile.Any(IsOwned),"all quills and woven banks recalled");
                    if(worm.Movement==2)cut=true;
                    cuts++;breaksAt=i;
                }
                string label=(mode,age) switch{
                    ("Breach",74)=>"Breach",("BiteSign",42)=>"Warning",("Bite",21)=>"Bite",
                    ("LoopSign",38)=>"Cable",("Wind",77)=>"Wind",("Haul",28)=>"Haul",
                    ("Hitch",8) when worm.Movement==0=>"Loop",("Hitch",35) when worm.Movement==2=>"Pairs",
                    ("Hitch",59) when worm.Movement==2=>"Flight",("TailSign",57)=>"Tail",
                    ("Freed",2)=>"ThroughGate",("Freed",26)=>"Calf",("Freed",41)=>"Exposed",
                    ("Broken",34)=>"Duet",("Broken",46)=>"Wake",
                    ("Hush",12) when stage==1=>"KnotHush",("Hush",18) when stage==2=>"TwinHush",
                    ("Declare",31) when stage==1=>"KnotRain",("Declare",33) when stage==2=>"TwinRise",
                    ("Bite",32) when stage==2=>"Eye",("Return",32) when stage==2=>"Page",
                    ("Hitch",68) when stage==2=>"Reeds",("DrawOff",14) when stage==2=>"Off",
                    ("Return",29)=>"Hook",("BiteSign",39)=>"Bright",_=>null};
                if(breaksAt>=0 && i-breaksAt is 1 or 21)label=i-breaksAt==1?"Snap":"Escape";
                Draw(head,label,i);
                if(i>3500 && cut && bends>0 && loops>=2 && joined)break;
            }
            proof?.Save(Log+"Whalebinder_"+T.GameMode);
            File.WriteAllLines(Log+"Whalebinder_"+T.GameMode+"-score.tsv",schedule);
            Write($"WHALebinder STAGE forms={forms.Count} wovenVisible={string.Join('/',visible)} armed={string.Join('/',armedOnce)} quillsArmed={armedQuills} peakHarm={string.Join('/',overlap)} forecastSamples={forecasts} safeSamples={routes} recalledByCuts={recalled} harmless={rests} hushed={silences} changes={turns}");
            Check(turns==2 && silences>=44 && rests>=500 && forms.Count==17 && armedOnce.Sum()>350 && routes>0 &&
                overlap[2]>54 && recalled>40,"timing, live density and cancellation");
            Check(versions.Count==3 && scar && cut && armed && quills>=6 && bends>0 && loops>0 && observed && freed && joined,
                $"all movements: versions={versions.Count} scar={scar} cut={cut} armed={armed} shots={quills} hook={bends} loops={loops} hit={observed} guided={freed} reunion={joined}");
            Check(actor.inventory[3]==whistle && whistle.stack==1,"whistle retained");
            head.lastInteraction=actor.whoAmI;
            // A fatal strike on a real body NPC must trigger the head's world
            // flag, drop and one cleanup, not just its own visual death.
            var final=links.Last(n=>n.active&&!n.dontTakeDamage);
            int strikes=0,previousHP=head.life,sum=0;
            // This is real mitigated damage, not raw source damage or an
            // instant-kill flag. Every individual tail strike must change
            // the shared pool by exactly the damage the engine accepted.
            for(;strikes<128 && head.active && head.life>0;strikes++)
            {
                int old=head.life;
                var hit=final.CalculateHitInfo(3900,1,false,0,DamageClass.Melee,false);
                int applied=final.StrikeNPC(hit);
                sum+=applied;
                if(strikes==0 || head.life<=0 || !head.active)
                    Write($"Whalebinder lethal probe link={((WhalebinderSpine)final.ModNPC).Link} raw=3900 actual={applied} hp={old}->{head.life} active={head.active} links={links.Count(n=>n.active)} downed={WhalebinderWorld.Downed}");
                Check(applied==hit.Damage && applied>0 && Math.Max(0,head.life)==Math.Max(0,old-applied),
                    $"tail strike {strikes}: hp={old}->{head.life} hit={hit.Damage} applied={applied}");
            }
            Check(previousHP<=sum && head.life<=0 && !head.active && links.All(n=>!n.active) && WhalebinderWorld.Downed,
                $"body kill: {strikes} hits, hp={previousHP}->{head.life}, active={head.active}, remaining={links.Count(n=>n.active)}, downed={WhalebinderWorld.Downed}");
            int count=T.item.Where(it=>it.active && it.type==scale).Sum(it=>it.stack);
            Check(count is >=16 and <=20 && Voyage.Completed==required,"16-20 scales and no mainline progress");
            Note(frames-1,"Loose",head.Center,.47f);
            if(device!=null)
            {
                for(int end=0;end<48;end++)
                {
                    AdvanceClock(7100+frames+end);
                    Draw(null,end==8?"Dissolve":null,frames+end);
                }
            }
            if(movie)FinishMovie();
            if(movie||matrix)
                File.WriteAllLines(Log+"Whalebinder_"+T.GameMode+"-cues.tsv",cues);
            var snapshot=new TagCompound();world.SaveWorldData(snapshot);
            world.ClearWorld();Check(!WhalebinderWorld.Downed,"new world clear");
            world.LoadWorldData(snapshot);Check(WhalebinderWorld.Downed,"side flag persisted");
            using var net=new MemoryStream();
            using(var bw=new BinaryWriter(net,System.Text.Encoding.UTF8,true))world.NetSend(bw);
            world.ClearWorld();net.Position=0;
            using(var br=new BinaryReader(net,System.Text.Encoding.UTF8,true))world.NetReceive(br);
            Check(WhalebinderWorld.Downed && WhalebinderWorld.Request(actor),"network flag and immediate refight");
            var again=T.npc.Single(n=>n.active&&n.type==type);
            actor.dead=true;
            for(int k=0;k<85&&again.active;k++)again.UpdateNPC(again.whoAmI);
            actor.dead=false;
            Check(!again.active && !T.npc.Any(n=>n.active&&n.ModNPC is WhalebinderSpine) &&
                T.item.Where(it=>it.active&&it.type==scale).Sum(it=>it.stack)==count,"retreat no orphan or duplicate reward");
            if(matrix && !movie)WhaleRefrainChecks(c,Draw);
            if(matrix && !movie && Environment.GetEnvironmentVariable("AFTERTIDES_OPHIDIAN_RAVEL")=="1")RavelFitting();
            Write($"WHALebinder PASS difficulty={T.GameMode} frames={frames} spine={links.Length} span={maxSpan:F2} " +
                $"sharedHit={chip} loops={loops} reversals={bends} cuts={cuts} guided={worm.EscapeCount} duet={joined} scutes={quills} drops={count} " +
                $"wire={wire} render={paint} peakQueue={peak} images={shots.Count} movie={movie}");
        }
        finally
        {
            if(movie)FinishMovie();
            if(device!=null){Call(flight,"Replay",false);Call(fx,"Reset");device.SetRenderTarget(null);}
            if(display!=null){display.LowFlash=dim;display.QuietTrails=quiet;}
            T.myPlayer=me;T.screenPosition=camera;T.screenWidth=w;T.screenHeight=h;
            actor.dead=false;actor.Center=orig;Array.Copy(savedPack,actor.inventory,savedPack.Length);
            AdvanceClock((int)tick);NPC.downedMoonlord=moon;T.hardMode=hard;chorus.SetValue(null,had);
            world.ClearWorld();world.LoadWorldData(tag);voyage.LoadWorldData(before);
        }
    }
}
