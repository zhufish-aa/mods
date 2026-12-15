using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Utilities;
using Aftertides;
using T=Terraria.Main;

namespace SoundingLab;

public sealed partial class Probe
{
    // Private, in-process tests. No client process, transport, input, rendering or audio.
    // Run only after the normal scripted routes; the completed records are preconditions.
    void JoinInProgress()
    {
        Check(T.dedServ && T.netMode==NetmodeID.Server && !T.gameMenu &&
            Path.GetFullPath(T.SavePath).TrimEnd('\\').Equals(Lab,StringComparison.OrdinalIgnoreCase) &&
            T.worldName.StartsWith("Driftglass",StringComparison.Ordinal) && File.Exists(Lab+@"\qa-local.flag"),
            "JIP requires the isolated server");
        Check(!T.player.Take(T.maxPlayers).Skip(1).Any(p=>p!=null&&p.active) &&
            Netplay.Clients?.Any(c=>c?.Socket?.IsConnected()==true)!=true,"JIP cannot run with connected players");
        Check(!(bool)GetPass("Running") && !(bool)Ask("Busy") && Voyage.Progress==20 &&
            Crossing.Gold==20,"JIP must follow the completed route suite");

        var players=T.player.Take(3).ToArray();
        var items=T.item.ToArray();
        var oldRandom=T.rand;
        int oldPlayer=T.myPlayer,oldMode=T.netMode;
        var undo=JipSaveState();
        var baseline=JipWorld();
        Write("JIP BEGIN: scripted slots, direct mod packets and isolated decoder; NOT two clients.");
        try {
            T.myPlayer=T.maxPlayers;
            T.rand=new UnifiedRandom(40721);
            for(int i=0;i<T.item.Length;i++)T.item[i]=new Item();
            JipRoutes();
            JipPost();
            JipEcho();
        } finally {
            T.myPlayer=oldPlayer;T.netMode=oldMode;T.rand=oldRandom;
            Array.Copy(items,T.item,items.Length);
            Array.Copy(players,T.player,players.Length);
            undo();
        }
        Check(baseline.SequenceEqual(JipWorld()),"JIP leaked world state");
        Write("JIP END: original player slots, item references and world snapshot restored. In-process only.");
    }

    // The linked game exposes one set of static world fields per process. A receiver
    // gets cleared fields, not a reference to the author's live values. Restore the
    // authoritative private fields (crew, delays, etc.) even if decoding throws.
    static Action JipSaveState()
    {
        var restore=new List<Action>();
        foreach(Type t in new[]{typeof(Crossing),typeof(Voyage),typeof(ReefLedger),typeof(IsletPost),
                                typeof(Songbook),typeof(TideHud)}) {
            foreach(var f in t.GetFields(LocalStatic)){
                if(f.IsLiteral)continue;
                if(f.FieldType.IsArray && (t==typeof(Crossing)||t==typeof(ReefLedger)||t==typeof(IsletPost))
                    && f.GetValue(null) is Array array){
                    var copy=(Array)array.Clone();
                    restore.Add(()=>Array.Copy(copy,array,copy.Length));
                } else if(!f.IsInitOnly&&f.FieldType.IsValueType){
                    object old=f.GetValue(null);
                    restore.Add(()=>f.SetValue(null,old));
                }
            }
        }
        return ()=>{foreach(var f in restore)f();};
    }
    static byte[] JipBytes(Action<BinaryWriter> send)
    {
        using var stream=new MemoryStream();
        using(var w=new BinaryWriter(stream,Encoding.UTF8,true))send(w);
        return stream.ToArray();
    }
    static void JipRead(byte[] bytes,Action<BinaryReader> receive,string label)
    {
        using var stream=new MemoryStream(bytes,false);
        using var r=new BinaryReader(stream);
        receive(r);
        Check(stream.Position==stream.Length,"JIP unread bytes: "+label);
    }
    static ModSystem[] JipSystems()=>new ModSystem[]{ModContent.GetInstance<Voyage>(),
        ModContent.GetInstance<ReefLedger>(),ModContent.GetInstance<IsletPost>(),ModContent.GetInstance<Crossing>()};
    static byte[] JipWorld()=>JipBytes(w=>{foreach(var m in JipSystems())m.NetSend(w);});
    static byte[] JipWave(bool full)=>JipBytes(w=>C("WriteWave",w,full));
    static void JipSend(int who,byte opcode,params byte[] fields)
    {
        using var stream=new MemoryStream(new[]{opcode}.Concat(fields).ToArray(),false);
        using var reader=new BinaryReader(stream);
        ModContent.GetInstance<global::Aftertides.Aftertides>().HandlePacket(reader,who);
    }
    static void JipDrop(Player p)
    {
        p.GetModPlayer<Navigator>().PlayerDisconnect();
        p.active=false;
    }
    static Player JipPlayer(int slot,string name,Vector2 position,bool atlas=true)
    {
        var p=T.player[slot]=new Player();
        p.whoAmI=slot;p.name=name;p.active=true;p.dead=p.ghost=false;
        p.statLife=p.statLifeMax=p.statLifeMax2=500;p.direction=1;
        p.Center=position;p.velocity=Vector2.Zero;p.selectedItem=0;
        if(atlas)p.inventory[0]=new Item(ModContent.ItemType<TideAtlas>());
        return p;
    }
    static int JipAmount(int type,Player at=null)=>T.item.Take(T.maxItems)
        .Where(it=>it.active && it.type==type && (at==null||Vector2.DistanceSquared(it.Center,at.Center)<80*80))
        .Sum(it=>it.stack);

    void JipSnapshot(string label,byte[] opening,byte[] obsolete)
    {
        var bytes=JipWorld();
        var latest=JipWave(true);
        var delta=JipWave(false);
        var cue=C("Sample");
        string[] fields={"Route","Captain","Carrier","Session","Storm","Direction","Seed","Age","Step","Elapsed","Errors","Stock","Value","Other","Marker"};
        var expected=fields.Select(GetPass).ToArray();
        var quays=((Vector2[])GetPass("Quays")).ToArray();
        bool Matches()=>fields.Select(GetPass).SequenceEqual(expected) && quays.SequenceEqual((Vector2[])GetPass("Quays"))
            && Equals(cue,C("Sample"));
        int age=ActiveStat("Age"),step=ActiveStat("Step"),captain=ActiveStat("Captain"),holder=ActiveStat("Carrier");
        int oldMode=T.netMode,oldMe=T.myPlayer;
        var restore=JipSaveState();
        byte report=(byte)GetPass("Report");
        void Receive(byte[] contents)=>JipSend(255,report,contents);
        void ClearReceiver(){
            foreach(var m in JipSystems())m.ClearWorld();
            // ClearWorld need not clear visual state on an idle route. Deliberately
            // blank that residual data so a missing field cannot pass by aliasing.
            Array.Clear((Vector2[])GetPass("Quays"));
            foreach(string f in new[]{"Age","Step","Elapsed","Errors","Direction","Stock","Value","Other","Marker","Seed"})
                typeof(Crossing).GetField(f,LocalStatic)!.SetValue(null,0);
            typeof(Crossing).GetField("Storm",LocalStatic)!.SetValue(null,false);
        }
        try{
            T.netMode=NetmodeID.MultiplayerClient;T.myPlayer=1;
            ClearReceiver();
            Receive(delta);
            Check(!(bool)GetPass("Running"),"JIP partial report created a route");
            Receive(opening);Receive(delta);
            Check(latest.SequenceEqual(JipWave(true)) && Matches(),"JIP opening + delta "+label);
            Receive(obsolete);
            Check(latest.SequenceEqual(JipWave(true)),"JIP obsolete delta overwrote "+label);
            ClearReceiver();
            JipRead(bytes,r=>{foreach(var m in JipSystems())m.NetReceive(r);},label);
            Check(bytes.SequenceEqual(JipWorld()) && Matches(),
                "JIP cold snapshot "+label);
            Receive(delta);Receive(delta);C("Advance");
            Check(bytes.SequenceEqual(JipWorld()),"JIP repeated report or client advanced authority "+label);
        } finally {
            T.netMode=oldMode;T.myPlayer=oldMe;restore();
        }
        Check(bytes.SequenceEqual(JipWorld()),"JIP receiver leaked "+label);
        Write($"JIP snapshot {label}: world={bytes.Length} full={latest.Length} delta={delta.Length} age={age} step={step} captain={captain} carrier={holder}.");
    }

    void JipRoutes()
    {
        var world=ModContent.GetInstance<Crossing>();
        Vector2 pier=new(T.spawnTileX*16,90*16);
        Vector2 wait=pier+new Vector2(420,-140),watch=pier-new Vector2(420,140);
        var a=JipPlayer(0,"CaptainA",pier);
        var b=JipPlayer(1,"ReliefB",wait);b.active=false;
        var visitor=JipPlayer(2,"Sightseer",watch,false);
        int silk=(int)Call(ProgramType("Soundings"),"Spool",0),shard=ModContent.ItemType<HarmonicShard>();
        int Count(int i)=>(int)C("Total",i);
        int prior=Count(0);
        byte start=(byte)GetPass("Start"),leave=(byte)GetPass("Leave");
        bool Live()=>(bool)GetPass("Running");
        int Stat(string f)=>ActiveStat(f);
        void SendStart(int who,byte route=0)=>JipSend(who,start,route,1);
        void SendLeave(int who,int epoch)=>JipSend(who,leave,(byte)epoch,(byte)(epoch>>8));
        void Tick(int n=1){
            while(n-->0){
                foreach(var p in T.ActivePlayers)p.GetModPlayer<Navigator>().PreUpdate();
                world.PostUpdateEverything();
            }
        }
        void Reach(Player picker,int before){
            Check(Live() && Stat("Step")==before,"JIP unexpected step "+before);
            var mark=C("Sample");
            Check(ReadMark(mark,"Kind").ToString()==(before%2==0?"Crab":"Dock"),"JIP route 0 cue");
            picker.Center=(Vector2)ReadMark(mark,"Spot");
            int limit=720;
            while(Live() && Stat("Step")==before && limit-->0){
                var crest=C("Sample");
                picker.Center=(Vector2)ReadMark(crest,"Spot");
                if(before%2==1&&(float)ReadMark(crest,"Fraction")>=.735f)picker.Center-=new Vector2(0,65);
                Tick();
            }
            Check(limit>=0 && (before==5?!Live():Live()&&Stat("Step")==before+1),"JIP reach "+before);
        }

        Tick(105);
        SendStart(T.maxPlayers);SendStart(b.whoAmI);SendStart(visitor.whoAmI);
        JipSend(0,start,0); // incomplete client command
        Check(!Live(),"JIP invalid sender, inactive, atlasless or short launch");
        a.dead=true;SendStart(0);a.dead=false;Tick(40);
        a.ghost=true;SendStart(0);a.ghost=false;Tick(40);
        Check(!Live(),"JIP dead/ghost can launch");

        SendStart(0);Check(Live() && Stat("Captain")==0 && (bool)GetPass("Storm"),"JIP first launch");
        int old=Stat("Session");
        var obsolete=JipWave(false);
        SendStart(0);SendLeave(2,old);SendLeave(0,old+1);
        Check(Live() && Stat("Session")==old && obsolete.SequenceEqual(JipWave(false)),"JIP duplicate launch/foreign leave");
        SendLeave(0,old);SendLeave(0,old);
        Check(!Live() && Count(0)==prior && JipAmount(silk)==0 && JipAmount(shard)==0,"JIP double cancellation rewarded");
        Tick(105);SendStart(0);
        int epoch=Stat("Session");
        Check(Live() && epoch!=old,"JIP session did not advance");
        var opening=JipWave(true);
        SendLeave(0,old);JipSend(0,(byte)GetPass("Report"),255);
        Check(opening.SequenceEqual(JipWave(true)),"JIP old leave or client report accepted");
        Reach(a,0);
        b.active=true;
        JipSnapshot("late-aboard",opening,obsolete);
        SendStart(1,18);SendLeave(1,epoch);
        Check(Live() && Stat("Route")==0 && Stat("Captain")==0,"JIP newcomer replaced an active passage");
        a.Center=wait;Reach(b,1);b.Center=wait;Reach(a,2);
        Check(Stat("Carrier")==0 && Stat("Captain")==0,"JIP missing captain's cargo");
        JipSnapshot("cargo-before-drop",opening,obsolete);

        // A leaves with cargo. A different character gets the *same* slot before
        // the next server tick; no membership, leave authority or payment may leak.
        JipDrop(a);
        var newcomer=JipPlayer(0,"NewSeat",watch);
        SendLeave(0,epoch);Tick();
        Check(Live() && Stat("Captain")==1 && Stat("Carrier")==1 && Stat("Step")==3,
            "JIP cargo/captain did not pass to contributor B");
        JipSnapshot("relief",opening,obsolete);
        JipDrop(visitor);
        var back=JipPlayer(2,"CaptainA",pier+new Vector2(300,-180));
        SendLeave(2,epoch);SendLeave(0,epoch);
        Check(Live() && Stat("Captain")==1,"JIP reconnect retained control");
        Reach(b,3);b.Center=wait;Reach(back,4);
        Check(Stat("Carrier")==2 && Stat("Captain")==1,"JIP returnee contribution");
        JipSnapshot("rejoined-contributor",opening,obsolete);
        back.Center=pier+new Vector2(300,-180);
        Reach(b,5);
        Check(Count(0)==prior+1 && Stat("Errors")==0,"JIP exactly one completed crossing");
        // Dropped cargo remains at the old wharf when its owners leave for the second passage.
        var payoutA=new Player(){Center=b.Center,name=b.name};
        var payoutB=new Player(){Center=back.Center,name=back.name};
        void VerifyRewards(){
            Check(Count(0)==prior+1 && JipAmount(silk)==16 && JipAmount(shard)==2,
                $"JIP duplicate/missing cargo: silk={JipAmount(silk)} shard={JipAmount(shard)}");
            foreach(var p in new[]{payoutA,payoutB})
                Check(JipAmount(silk,p)==8 && JipAmount(shard,p)==1,"JIP payout missing at "+p.name);
            Check(JipAmount(silk,newcomer)==0 && JipAmount(shard,newcomer)==0,"JIP recycled slot received payout");
        }
        VerifyRewards();
        SendLeave(1,epoch);SendStart(1);SendStart(1);
        JipSend(1,(byte)GetPass("Return"),0,3,8,1,0);
        Tick(10);
        Check(!Live(),"JIP post-finish duplicate started a new route");
        VerifyRewards();
        Write($"JIP crew: session={old}->{epoch}; captain+carrier 0->1; reconnect slot 2 contributed; earned 2x(8 silk+1 shard); recycled slot 0 earned 0.");

        // A second cooperative route exercises both independent partial meters.
        Tick(105);b.Center=pier;back.Center=wait;
        int scaleBefore=Count(18);
        SendStart(1,18);
        Check(Live() && Stat("Route")==18,"JIP scale launch");
        var scaleOpen=JipWave(true);
        int scaleEpoch=Stat("Session");
        b.Center=(Vector2)C("ScalePan",0);
        Tick(72);
        back.Center=(Vector2)C("ScalePan",1);Tick(9);
        Check(Stat("Value")>Stat("Other") && Stat("Other")>0 && Stat("Step")==0,"JIP distinct scale meters");
        JipSnapshot("two-pan",scaleOpen,obsolete);
        JipDrop(b);Tick();
        Check(Live() && Stat("Captain")==2,"JIP second handoff");
        JipDrop(back);JipPlayer(2,"NewSeat2",wait);
        SendLeave(2,scaleEpoch);Tick(120);
        Check(Live(),"JIP replacement gained leave authority or lost grace period");
        Tick(13);
        Check(!Live() && Count(18)==scaleBefore && JipAmount((int)Call(ProgramType("Soundings"),"Spool",3))==0,
            "JIP spectator inherited or abandoned route rewarded");
        VerifyRewards();
        Write("JIP scale: unequal meters round-tripped; crew loss timed out without progress or rewards.");
    }

    void JipPost()
    {
        int shore=Enumerable.Range(0,4).FirstOrDefault(i=>IsletPost.Origin(i)!=default,-1);
        if(shore<0){
            Write("JIP postal race SKIP: no natural station in this world.");
            return;
        }
        var system=ModContent.GetInstance<IsletPost>();
        var origin=IsletPost.Origin(shore);
        var at=new Vector2((origin.X+4.5f)*16,(origin.Y+5)*16);
        int tune=shore*2+(T.dayTime?0:1);
        int bottle=(int)Call(typeof(IsletPost),"Miniature",shore);
        int parcel=(int)Call(typeof(IsletPost),"Cargo",shore);
        int oldBottle=JipAmount(bottle),oldParcel=JipAmount(parcel);
        var a=JipPlayer(0,"PostA",at);
        var b=JipPlayer(1,"PostB",at);
        byte request=(byte)typeof(IsletPost).GetField("Request",LocalStatic)!.GetRawConstantValue();
        var undo=JipSaveState();
        void Ring(Player p,int bell){
            var xy=JipBytes(w=>{w.Write((ushort)(origin.X+1+bell*3));w.Write((ushort)(origin.Y+5));});
            JipSend(p.whoAmI,request,xy);
        }
        void Wait(int ticks){
            while(ticks-->0){a.GetModPlayer<PostHand>().PostUpdate();b.GetModPlayer<PostHand>().PostUpdate();}
        }
        int Hand(Player p,string key)=>(int)typeof(PostHand).GetField(key,
            System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!.GetValue(p.GetModPlayer<PostHand>());
        void Play(){
            Ring(a,1);Ring(b,1);Wait(IsletPost.PreviewTicks(tune)+8);
            Check(Hand(a,"Route")==tune && Hand(b,"Route")==tune,"JIP two independent postal listeners");
            string notes=IsletPost.Phrase(tune);
            int played=0;
            foreach(char note in notes){
                Ring(a,note-'0');Ring(b,note-'0');
                Ring(b,note-'0');Ring(a,note-'0'); // duplicate bell in the same tick
                int step=++played%notes.Length;
                Check(Hand(a,"Step")==step && Hand(b,"Step")==step,"JIP each listener advanced exactly once");
                Wait(12);
            }
        }
        try{
            // A fresh postal ledger with the actual generated station left in place.
            system.ClearWorld();
            Play();
            Check(IsletPost.Has(tune) && IsletPost.Stamps==1 && JipAmount(bottle)==oldBottle+1 &&
                JipAmount(parcel)==oldParcel+1,"JIP same-tick postal claim not unique");
            var memo=JipBytes(system.NetSend);
            system.ClearWorld();JipRead(memo,system.NetReceive,"postal");
            JipDrop(b);b=JipPlayer(1,"PostB",at);
            Play();
            Check(memo.SequenceEqual(JipBytes(system.NetSend)) && JipAmount(bottle)==oldBottle+1 &&
                JipAmount(parcel)==oldParcel+1,"JIP duplicate postal claim after reconnect");
            Write($"JIP post {tune}: two simultaneous completions + replay after reload; one bottle, one parcel.");
        }finally{undo();}
    }

    void JipEcho()
    {
        int slot=Array.FindIndex(T.npc,0,T.maxNPCs,n=>!n.active);
        Check(slot>=0,"JIP no free fixture NPC slot");
        var old=T.npc[slot];
        var target=JipPlayer(1,"EchoListener",new Vector2(T.spawnTileX*16,90*16));
        try{
            var boss=T.npc[slot]=new NPC();
            boss.SetDefaults(Id("Enemy",16));
            boss.whoAmI=slot;boss.active=true;boss.target=1;boss.life=boss.lifeMax;
            boss.Center=target.Center+new Vector2(215,-104);
            Check(boss.ModNPC is TideLord lord && lord.Index==16 && boss.HasValidTarget,"JIP echo owner");
            int count=0;
            foreach(var mode in Enum.GetValues<EchoMode>()){
                float trait=mode switch{
                    EchoMode.Scallop=>10, EchoMode.Corona=>133, EchoMode.Tell or EchoMode.Crest=>84, EchoMode.Lance=>43, EchoMode.Compass=>-.57f,
                    EchoMode.Beam=>.9f, EchoMode.Arc=>.13f, EchoMode.Orbit=>-1f, EchoMode.Wave=>23f,
                    EchoMode.Curl=>.017f, EchoMode.Hunt=>53, EchoMode.Bud=>6, EchoMode.Reverse=>28, _=>0
                };
                Projectile New(){
                    var q=new Projectile();
                    q.SetDefaults(ModContent.ProjectileType<Echo>());
                    q.active=true;q.owner=T.maxPlayers;q.damage=21;
                    q.ai[0]=slot;q.ai[1]=(int)mode;q.ai[2]=trait;
                    return q;
                }
                var src=New();
                Check(src.netImportant,"JIP existing echo excluded from joining-player sync "+mode);
                src.Center=boss.Center+new Vector2(-22,16);src.velocity=new Vector2(-3.5f,1.25f);
                byte[] Extra(Projectile p)=>JipBytes(p.ModProjectile.SendExtraAI);
                Projectile Copy(){
                    var p=New();
                    // Ordinary projectile synchronization supplies these fields. Do
                    // NOT clone the mod instance or copy its timers, home, or shot.
                    p.position=src.position;p.velocity=src.velocity;
                    Check(!ReferenceEquals(p.ModProjectile,src.ModProjectile),"JIP aliased projectile");
                    var data=Extra(src);
                    JipRead(data,p.ModProjectile.ReceiveExtraAI,"echo "+mode);
                    Check(Extra(p).SequenceEqual(data),"JIP extra AI not a round-trip: "+mode);
                    return p;
                }
                void Step(Projectile p){
                    p.ModProjectile.AI();p.timeLeft--;
                    Check(p.active && p.timeLeft>0 && float.IsFinite(p.position.X+p.position.Y+p.velocity.X+p.velocity.Y),
                        "JIP projectile lifetime "+mode);
                }
                void Same(Projectile copy,int tick){
                    var a=src.ModProjectile;var b=copy.ModProjectile;
                    Check(src.position==copy.position && src.velocity==copy.velocity && src.timeLeft==copy.timeLeft &&
                        a.CanDamage()==b.CanDamage() && a.Colliding(src.Hitbox,target.Hitbox)==b.Colliding(copy.Hitbox,target.Hitbox) &&
                        Extra(src).SequenceEqual(Extra(copy)),"JIP divergent "+mode+" at "+tick);
                }
                var first=Copy();
                Check(Extra(src).Length==1 && first.ModProjectile.CanDamage()==false,"JIP unstarted "+mode);
                Step(src);Step(first);Same(first,1);
                for(int i=2;i<=29;i++)Step(src);
                var late=Copy();
                Check(Extra(src).Length>1 && late.timeLeft!=220,"JIP missing mid-flight state "+mode);
                Same(late,29);
                // Cross the 36/37, 43, 46/47, 52 and 54 tick gates; stay below
                // Bud's split at 70, which would spawn real child projectiles.
                for(int i=30;i<=63;i++){Step(src);Step(late);Same(late,i);}
                count++;
            }
            Check(count==17,"JIP EchoMode coverage changed (fifteen originals + Scallop + Corona)");
            Write($"JIP Echo: {count} distinct modes, cold + age 29 -> 63 on new instances; lifetime, position, velocity, collision and damage gates match.");
        }finally{T.npc[slot]=old;}
    }
}
