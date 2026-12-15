using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Aftertides;
using T=Terraria.Main;

namespace SoundingLab;

// A passer-by in the same private workbench fixture, after the six
// genuine deliveries and the world round-trip in ShoreVisitFilm. No
// item, mod command or direct writes to position / velocity / progress.
// All clips are consecutive: not even a respawn between letters.
public sealed partial class Probe
{
    // The other extreme: none of the optional leaves had ever been
    // signed. A new author posts the first one on foot, then a separate
    // no-book reader joins by network copy. Temporary visual preferences
    // stay in this dedicated, isolated lab; no config access or persistence.
    void FirstBench(ShoreBook archive,WildTake reel,Vector2 origin,Action clear,
        Action<int,int,ushort> block,Action<int,int> water)
    {
        int me=T.myPlayer;
        var options=ModContent.GetInstance<global::Aftertides.Display>();
        bool quiet=options.QuietTrails,dim=options.LowFlash;
        try{
            clear();T.myPlayer=255;
            for(int x=-39;x<=39;x++)block(x,2,TileID.Stone);
            archive.ClearWorld();
            actor=JipPlayer(0,"First author",origin);
            actor.statLife=actor.statLifeMax=actor.statLifeMax2=100;
            var journey=new ShorePilot(this,19,origin,block,water);
            journey.Start(firstOnly:true);
            actor.active=false;
            var bytes=JipBytes(archive.NetSend);
            archive.ClearWorld();
            JipRead(bytes,archive.NetReceive,"first bench as late arrival");
            Check(ShoreBook.Complete==1&&ShoreBook.Done(19)&&ShoreBook.Letters==1&&ShoreBook.Signed(0),
                "only the first letter");
            var fields=typeof(ShoreBook).GetField("sites",LocalStatic)!;
            object row=((Array)fields.GetValue(null))!.GetValue(19)!;
            var pin=(Vector2)row.GetType().GetProperty("A",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic)!.GetValue(row);
            int floor=(int)((origin.Y+21)/16);
            var strip=new Rectangle((int)(origin.X/16)-39,floor-8,79,23);
            options.QuietTrails=options.LowFlash=true;
            Write($"SHORE FIRST author on foot {journey.Ticks}t, {journey.Actions} packets; isolated single delivery / single signed site");
            ReadAtBench(archive,reel,pin,strip,floor,firstOnly:true);
            Check(bytes.SequenceEqual(JipBytes(archive.NetSend)),"first reader changed the archive");
        }finally{T.myPlayer=me;options.QuietTrails=quiet;options.LowFlash=dim;}
    }

    void ReadAtBench(ShoreBook archive,WildTake reel,Vector2 pin,Rectangle strip,int floor,bool firstOnly=false)
    {
        Check(T.dedServ&&T.netMode==NetmodeID.Server&&reel.Enabled&&ShoreBook.Letters==(firstOnly?1:6),
            "a matching delivery set is required");
        var memory=JipBytes(archive.NetSend);
        actor=JipPlayer(0,"Reader",new Vector2(pin.X+(firstOnly?125:-210),floor*16-21),false);
        actor.statLifeMax=actor.statLifeMax2=actor.statLife=100;
        var hand=actor.GetModPlayer<ShoreHand>();
        const BindingFlags inst=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        object G(object o,string f)=>o.GetType().GetField(f,inst)?.GetValue(o)??o.GetType().GetProperty(f,inst)!.GetValue(o);
        object Post()=>G(G(hand,"Yard"),"Post");
        int Read(string n)=>(int)G(Post(),n);
        var bodies=ProgramType("CustomParticleSystem");
        var fx=ProgramType("TideFX");
        var art=ProgramType("ShorePost");
        int Place(int bit)=>(int)Call(art,"StationX",bit);
        int Beat(int bit)=>(int)Call(art,"Chime",bit);
        int Meter(Type t,string name)=>(int)t.GetProperty(name,LocalStatic)!.GetValue(null);
        var voices=new List<string>();
        var pitches=new List<int>();
        var actions=new List<string>();
        int f=0,shown=0,peak=0,shards=0,bursts=0,leaps=0,folds=0;
        float max=0,height=0;
        var former=T.dayTime;var sun=T.time;
        T.dayTime=true;T.time=19020;
        Call(fx,"Reset");
        void Confirm(){
            int n=Meter(fx,"Count"),stars=0;
            var rows=(Array)fx.GetField("entries",LocalStatic)!.GetValue(null);
            for(int i=0;i<n;i++)if(G(rows.GetValue(i),"shape").ToString()=="SharpSpark")stars++;
            int want=Read("First")>0&&Read("Age")<3||Read("OpenAge") is >=0 and <3?1:0;
            Check(stars==want,$"stamp core {stars}/{want} t{f}");
            bursts+=stars;
            int alive=Meter(bodies,"Alive");
            shards=Math.Max(shards,alive);
            Check(alive<=4,"repeated paper shards");
        }
        void Frame(int side=0,bool jump=false,bool record=true){
            Check(++f<=5200,"stall input budget");
            int k=(firstOnly?301200:215700)+f;
            AdvanceClock(k);T.time++;
            Vector2 past=actor.Center;T.screenPosition=past-new Vector2(W/2,H/2);
            actor.controlLeft=side<0;actor.controlRight=side>0;actor.controlJump=jump;actor.controlUseItem=false;
            actor.Update(0);
            float step=Vector2.Distance(past,actor.Center);
            max=Math.Max(max,step);height=Math.Max(height,(floor*16-21)-actor.Center.Y);
            Check(actor.active&&!actor.dead&&actor.statLife==100&&step<12&&
                !actor.HasItem(ModContent.ItemType<TideAtlas>()),"physical no-book reader");
            int sound=(int)Call(typeof(ShoreBook),"StepYard",hand);
            if(sound>0){
                voices.Add((f-1)+":"+sound);pitches.Add(sound);
                if(Read("OpenAge")==0){folds++;actions.Add("open"+Read("Reply")+"@"+(f-1));}
                else{
                    Check(jump&&actor.velocity.Y<-.6f,"a chime without a real jump");
                    leaps++;actions.Add("take"+Read("Leaf")+"@"+(f-1));
                }
            }
            if(record){
                if(VisitDraw(19,actor.Center,pin,strip,reel,k,archive,ref peak,Confirm))shown++;
            }
        }
        void Hold(int ticks){for(int j=0;j<ticks;j++)Frame();}
        void Approach(int bit){
            float x=pin.X+Place(bit);
            for(int j=0;j<205;j++){
                float dx=x-actor.Center.X,v=actor.velocity.X;
                if(Math.Abs(dx)<6&&Math.Abs(v)<.22f&&actor.velocity.Y==0&&
                    Math.Abs(actor.Bottom.Y-floor*16)<.8f)return;
                int sign=Math.Sign(dx);
                Frame(Math.Abs(dx)<3?0:dx*v>0&&v*v*1.29f>Math.Abs(dx)+3?-sign:sign);
            }
            throw new Exception($"Cannot reach sign {bit} d={actor.Center-pin}, v={actor.velocity}");
        }
        void Take(int bit,bool high,int expect){
            Approach(bit);Hold(25);
            Check(Read("Raised")==bit&&Read("Hold")==17,"stand and preload "+bit+" at "+(actor.Center-pin));
            int start=pitches.Count;
            int ticks=high?13:2;
            for(int j=0;j<ticks;j++)Frame(0,true);
            Check(pitches.Count==start+1&&pitches[^1]==Beat(bit)&&Read("Leaf")==bit,
                "jump must pluck "+bit+" at "+(actor.Center-pin)+" v="+actor.velocity+" age="+Read("Age"));
            for(int j=0;j<134&&Math.Abs(actor.Bottom.Y-floor*16)>.8f;j++)Frame();
            Hold(11);
            Check(Math.Abs(actor.Bottom.Y-floor*16)<.8f&&Read("Reply")==expect,"landing and intended pair "+expect);
        }
        try{
            if(firstOnly){
                reel.Begin("WildFirst","first");
                Approach(4);Hold(26);
                Check(Read("Raised")==0&&Read("Hold")==0,"sky has no matching letters yet");
                for(int j=0;j<3;j++)Frame(jump:true);
                Check(actor.velocity.Y<0,"a real jump under the uncollected tag");
                for(int j=0;j<134&&Math.Abs(actor.Bottom.Y-floor*16)>.8f;j++)Frame();
                Check(Read("First")==0&&pitches.Count==0&&Math.Abs(actor.Bottom.Y-floor*16)<.8f,
                    "a missing seal cannot sound, claim the desk or invent a reply");
                int rejected=f;
                Take(2,false,-1);
                Take(1,true,0);
                for(int step=0;step<181&&Read("First")!=0;step++)Frame();
                Check(shown==f&&bursts==9&&shards==0&&folds==1&&leaps==2&&Read("First")==0&&
                    pitches.SequenceEqual(new[]{Beat(2),Beat(1),5})&&(int)G(hand,"Worn")==-1&&(int)G(hand,"LastLetter")==-1,
                    $"first visitor {shown}/{f}; {bursts} cores, {shards} flecks, {leaps}/{folds} lifts and replies");
                Write($"SHORE FIRST PASS: quiet + dim, {f}t visible; unavailable sky silent through {rejected}; "+
                    $"tree, water, seal voices={string.Join(',',voices)}; {bursts} reduced cores, peak commands {peak}, 0 flecks.");
                return;
            }
            int[] first ={1,4,1,4,2,8};
            int[] second={2,1,8,2,8,4};
            for(int i=0;i<6;i++){
                int from=f,initial=actions.Count;voices.Clear();pitches.Clear();
                reel.Begin("WildLetters","read"+(i+1).ToString("00"));
                Take(first[i],i%2==0,-1);
                Take(second[i],i%2!=0,i);
                for(int step=0;step<181&&Read("First")!=0;step++)Frame();
                Check(Read("First")==0&&pitches.SequenceEqual(new[]{Beat(first[i]),Beat(second[i]),5}),
                    "one story per jump pair "+i);
                Check(memory.SequenceEqual(JipBytes(archive.NetSend))&&(int)G(hand,"LastLetter")==-1&&(int)G(hand,"Worn")==-1,
                    "reading must not change a selection or the world");
                Write($"SHORE POST {i+1:00} {f-from}t actions={string.Join(',',actions.Skip(initial))} voices={string.Join(',',voices)}");
                reel.End();
            }
            Check(shown==f&&bursts==54&&shards>0&&folds==6&&leaps==12&&height>105,
                $"all letters and sparks {shown}/{f}, {bursts} cores, {shards} motes, {leaps}/{folds} lifts/folds, rise={height:0.0}");
            int recorded=f;
            // Remove only the real fixture's addressed bench cell, and
            // put it back even on failure. A client can temporarily lack
            // the tile after a network section switch.
            int bit=second[5];
            for(int n=0;n<25;n++)Frame(record:false);
            Frame(jump:true,record:false);
            Check(Read("First")==bit,"pick before testing loss of support");
            var seat=T.tile[(int)(pin.X/16),(int)(pin.Y/16)];
            Check(seat.HasTile&&seat.TileType==TileID.WorkBenches,"tracked workbench");
            try{
                seat.HasTile=false;
                Frame(record:false);
                object[] test={actor.Center,T.GlobalTimeWrappedHourly,0f};
                Check(Read("First")==0&&(int)Call(typeof(ShoreBook),"NearSite",test)==-1,"no orphan tag after removal");
            }finally{seat.HasTile=true;}
            object[] again={actor.Center,T.GlobalTimeWrappedHourly,0f};
            Check((int)Call(typeof(ShoreBook),"NearSite",again)==19&&memory.SequenceEqual(JipBytes(archive.NetSend)),
                  "returning the bench must restore exactly the same archive");
            Write($"SHORE POST PASS: 6 replies, 12 visitor jumps, {recorded} unbroken Player.Update/draw pairs including reversed orders; "+
                $"maximum rise {height:0.00}px, peak step {max:0.00}px; cores {bursts}, peak commands {peak}, motes {shards}; "+
                "first cancels on removed bench; no mod keys, outfit, book, preferred letter or world writes.");
        }finally{reel.End();T.dayTime=former;T.time=sun;actor.active=false;}
    }
}
