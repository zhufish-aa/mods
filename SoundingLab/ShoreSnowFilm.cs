using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Aftertides;
using T=Terraria.Main;
namespace SoundingLab;

// Start from actual signed sites. Every subsequent movement passes through
// the game's Player.Update. The controls are not direct stage setters.
public sealed partial class Probe
{
    void MatchingDepartures(ShoreBook archive,WildTake reel,Vector2 origin,Action clear,
        Action<int,int,ushort> put,Action<int,int> water,byte[] snow,byte[] track)
    {
        Check(T.dedServ&&T.netMode==NetmodeID.Server&&reel.Enabled,"isolated departure rig");
        int me=T.myPlayer;
        var options=ModContent.GetInstance<global::Aftertides.Display>();
        bool quiet=options.QuietTrails,dim=options.LowFlash,day=T.dayTime;double time=T.time;
        var m=Mount.mounts[MountID.Minecart];
        var face=m.frontTexture;int width=m.textureWidth,height=m.textureHeight;
        var details=(m.backTexture,m.frontTextureExtra,m.backTextureExtra,m.frontTextureGlow,
            m.backTextureGlow,m.frontTextureExtraGlow,m.backTextureExtraGlow);
        int x=(int)(origin.X/16),floor=(int)((origin.Y+21)/16);
        var strip=new Rectangle(x-39,floor-12,79,27);
        var flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        var sites=typeof(ShoreBook).GetField("sites",LocalStatic)!;
        object Get(object o,string n)=>o.GetType().GetField(n,flags)?.GetValue(o)??o.GetType().GetProperty(n,flags)!.GetValue(o);
        object Site(int i)=>((Array)sites.GetValue(null))!.GetValue(i)!;
        Vector2 Place(int i)=>(Vector2)Get(Site(i),"A");
        var fx=ProgramType("TideFX");var dust=ProgramType("CustomParticleSystem");
        int Read(Type t,string p)=>(int)t.GetProperty(p,LocalStatic)!.GetValue(null);
        int total=0,checks=0,trips=0,responses=0,stamps=0;
        void Load(byte[] bytes){
            archive.ClearWorld();JipRead(bytes,archive.NetReceive,"late arrival at an actual signed scene");
        }
        void Run(int part,int approach,int leave,bool fawn=false,bool reduced=false){
            options.QuietTrails=options.LowFlash=reduced;
            bool byCart=part>=2;
            T.dayTime=part%2!=0;T.time=T.dayTime?21230:16075;
            var memory=JipBytes(archive.NetSend);
            int i=byCart?6:5;
            var pin=Place(i);
            float start=byCart?pin.X-approach*88:pin.X-29-approach*179;
            actor=JipPlayer(0,"Visitor",new Vector2(start,floor*16-21),false);
            actor.statLife=actor.statLifeMax=actor.statLifeMax2=100;
            var hand=actor.GetModPlayer<ShoreHand>();
            object Guest()=>Get(Get(hand,"Yard"),"Calls");
            int Value(string s)=>(int)Get(Guest(),s);
            string Phase()=>Get(Guest(),"Stage").ToString();
            int count=0,peak=0,shards=0,lit=0,shown=0,planted=0;
            var notes=new List<string>();var pitches=new List<int>();var words=new List<int>();
            float max=0;
            string Status()=>$"shot {part}, f{count}, phase {Phase()}, at {actor.Center-pin}, speed {actor.velocity}, track={actor.onTrack}, face={actor.direction}, held={Value("Held")}, strokes={Value("Count")}";
            void Observe(){
                int n=Read(fx,"Count"),bright=0;
                var list=(Array)fx.GetField("entries",LocalStatic)!.GetValue(null);
                for(int j=0;j<n;j++)if(Get(list.GetValue(j),"shape").ToString()=="SharpSpark")bright++;
                int need=(uint)Value("StrikeAge")<3?1:0;
                if(need!=bright)throw new Exception(Status()+$" flashes {bright}/{need}");
                lit+=bright;
                shards=Math.Max(shards,Read(dust,"Alive"));
            }
            void Key(int side=0,bool bow=false,bool leap=false,bool visible=true){
                Check(++count<1100,"visitor movement budget");
                int k=421700+part*1300+count;AdvanceClock(k);T.time++;
                var p=actor.Center;T.screenPosition=p-new Vector2(W/2,H/2);
                actor.controlLeft=side<0;actor.controlRight=side>0;
                actor.controlJump=leap;actor.controlDown=bow;actor.controlUseItem=false;
                actor.Update(0);
                max=Math.Max(max,Vector2.Distance(p,actor.Center));
                Check(actor.active&&!actor.dead&&actor.statLife==100&&max<12&&!actor.HasItem(ModContent.ItemType<TideAtlas>()),
                    "visitor neither teleports nor needs the atlas");
                int beat=(int)Call(typeof(ShoreBook),"StepYard",hand);
                if(beat!=0){
                    Check(Value("StrikeAge")==0,"wrong strike time");
                    if(byCart){
                        Check(actor.onTrack&&actor.mount.Cart&&Value("Side")==leave&&Value("Arrival")==approach&&
                            (bool)Get(Guest(),"Returning")== (leave!=approach)&&(bool)Get(Guest(),"Fawn")==fawn,Status());
                        stamps++;
                    }else{
                        Check(actor.direction==approach&&actor.velocity.Length()<.35f&&Value("Side")==-approach,Status());
                        words.Add(Value("Length"));responses++;
                    }
                    notes.Add($"{count-1}:{beat}");pitches.Add(beat);
                }
                if(!visible)return;
                if(VisitDraw(i,actor.Center,pin,strip,reel,k,archive,ref peak,Observe))shown++;
                if(actor.onTrack)planted++;
            }
            void Wait(int length,bool down=false){for(int j=0;j<length;j++)Key(bow:down);}
            Call(fx,"Reset");
            string cut=part switch{0=>"greetL",1=>"greetR",2=>"paper",3=>"turn",4=>"fawn",_=>"cancel"};
            reel.Begin("WildSnow",cut);
            try{
                if(!byCart){
                    var target=pin.X-29-approach*83;
                    for(int step=0;step<148;step++){
                        float dx=target-actor.Center.X,v=actor.velocity.X;
                        if(Math.Abs(dx)<5&&Math.Abs(v)<.2f)break;
                        int sign=Math.Sign(dx);
                        Key(Math.Abs(dx)<3?0:dx*v>0&&v*v*1.29f>Math.Abs(dx)+3?-sign:sign);
                    }
                    for(int j=0;j<6&&actor.direction!=approach;j++)Key(approach);
                    Wait(18);Check(Phase()=="Facing",Status());
                    var taps=part==0?new[]{8,32,18}:new[]{37};
                    for(int j=0;j<taps.Length;j++){
                        Wait(taps[j],true);
                        if(j+1<taps.Length)Wait(j==0?11:16);
                    }
                    Check(pitches.Count==0,Status());
                    Wait(260);
                    Check(words.SequenceEqual(taps)&&pitches.SequenceEqual(part==0?new[]{1,5,3}:new[]{5})&&Phase()=="Facing",Status());
                    Wait(10,true);
                    Check(Phase()=="Hearing",Status());
                }else{
                    // Release jump in real idle updates first. A fresh player
                    // cannot jump until the game has seen released input.
                    Wait(18);
                    for(int j=0;j<12;j++)Key(leap:true);
                    Check(actor.velocity.Y<-.1f&&actor.Center.Y<pin.Y-16,Status());
                    actor.mount.SetMount(MountID.Minecart,actor,false);
                    for(int j=0;j<206&&!actor.onTrack;j++)Key();
                    Check(actor.onTrack&&actor.mount.Cart,Status());
                    for(int j=0;j<45;j++)Key(approach);
                    for(int j=0;j<82&&actor.velocity.X*approach>.09f;j++)Key(-approach);
                    Wait(41);
                    Check(Phase()=="Window"&&Value("Held")==20&&pitches.Count==0&&Value("Arrival")==approach&&
                        (bool)Get(Guest(),"Fawn")==fawn,Status());
                    if(leave==0){
                        actor.mount.Dismount(actor);
                        Wait(28);Check(Phase()=="None"&&notes.Count==0,Status());
                    }else{
                        for(int j=0;j<58;j++)Key(leave);
                        Wait(61);
                        Check(planted>120&&pitches.Count==1&&pitches[0]==(leave==approach?2:4),Status());
                    }
                }
                Check(shown==count&&lit==3*notes.Count&&shards<=4&&(!reduced||shards==0),Status()+$" shown={shown} cores={lit} particles={shards}");
                total+=shown;trips++;
                Write($"SHORE SNOW {cut} PASS: {shown} visible, {planted} on rails, max step {max:0.00}; "+
                    $"guest={(byCart?fawn?"deer":"bird":"visitor")}, approach={approach}, leave={leave}, presses={string.Join('/',words)}, "+
                    $"voices={string.Join(',',notes)}, dim={reduced}, {lit} cores, peak {peak} commands/{shards} flecks.");
            }finally{reel.End();}
            if(!byCart||leave==0){
                // Remove the actual snow under its greeting or the track
                // at the stop. The signed page itself must still exist.
                var at=!byCart?(Vector2)Get(Site(i),"B"):pin;
                Tile tile=T.tile[(int)(at.X/16),byCart?floor-1:(int)(at.Y/16)];
                ushort kind=tile.TileType;
                Check(tile.HasTile&&kind==(byCart?TileID.MinecartTrack:TileID.SnowBlock),"fixture prop");
                try{
                    tile.HasTile=false;
                    Key(visible:false);
                    var args=new object[]{pin,T.GlobalTimeWrappedHourly,0f};
                    Check(Phase()=="None"&&(int)Call(typeof(ShoreBook),"NearSite",args)!=i&&ShoreBook.Done(i),
                        "dismantled prop");
                    checks++;
                }finally{tile.HasTile=true;tile.TileType=kind;}
            }
            Check(memory.SequenceEqual(JipBytes(archive.NetSend)),"no archive mutation by the guest");actor.active=false;
        }

        try{
            T.myPlayer=255;
            clear();for(int j=-39;j<=39;j++)put(j,2,TileID.Stone);
            put(0,2,TileID.SnowBlock);
            Load(snow);
            Run(0,1,0);Run(1,-1,0,reduced:true);
            // Mount.Initialize explicitly omits artwork on dedicated
            // servers. Supply the exact local vanilla cart only for the
            // normal player draw layers here; restore it in finally.
            var image=Native("Mount_Minecart");
            Check(image?.Value!=null&&image.Value.Width>32,"actual cart art");
            var empty=Asset<Texture2D>.Empty;
            m.frontTexture=image;m.textureWidth=image.Value.Width;m.textureHeight=image.Value.Height;
            m.backTexture=m.frontTextureExtra=m.backTextureExtra=m.frontTextureGlow=
                m.backTextureGlow=m.frontTextureExtraGlow=m.backTextureExtraGlow=empty;
            clear();for(int j=-39;j<=39;j++)put(j,2,TileID.Stone);
            for(int j=-38;j<=38;j++)put(j,1,TileID.MinecartTrack);
            for(int j=-38;j<=38;j++)Minecart.FrameTrack(x+j,floor-1,false,true);
            Load(track);
            Run(2,1,1);Run(3,-1,1);
            // No fabricated signatures. A player builds the fawn 25 tiles
            // away, posts it, and goes offline. The next visitor uses the
            // normal world read rather than borrowing the author's state.
            var start=origin+new Vector2(400,0);
            actor=JipPlayer(0,"Snow author",start);
            actor.statLifeMax=actor.statLifeMax2=actor.statLife=100;
            var signer=new ShorePilot(this,5,start,(dx,dy,id)=>put(dx+25,dy,id),water);
            signer.Start();actor.active=false;
            Load(JipBytes(archive.NetSend));
            Check(Vector2.Distance(Place(5),Place(6))>360&&(bool)typeof(ShoreBook).GetProperty("HasSnowGuest",LocalStatic)!.GetValue(null),
                "turnstile keeps the fawn signature");
            Run(4,-1,-1,true,true);
            Load(track);Run(5,-1,0);
            Check(trips==6&&responses==4&&stamps==3&&checks==3,"all six little branches");
            Write($"SHORE SNOW PASS: {total} consecutive inputs/draws across {trips} approaches, "+
                $"{responses} physical greetings, {stamps} stamped tickets, {checks} dismantled props; "+
                $"independent guest author {signer.Ticks}t/{signer.Actions} packets, all visit bytes unchanged.");
        }finally{
            m.frontTexture=face;m.textureWidth=width;m.textureHeight=height;
            (m.backTexture,m.frontTextureExtra,m.backTextureExtra,m.frontTextureGlow,
                m.backTextureGlow,m.frontTextureExtraGlow,m.backTextureExtraGlow)=details;
            T.myPlayer=me;T.dayTime=day;T.time=time;
            options.QuietTrails=quiet;options.LowFlash=dim;Call(fx,"Reset");
        }
    }
}
