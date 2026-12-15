using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Aftertides;
using T=Terraria.Main;

namespace SoundingLab;

// Opt-in only, in the same isolated Driftglass harness. The walk fixtures use
// an empty patch of sky and are removed in finally. Scripted positions through
// the actual host action packets, NOT a claim of 20 human or two-client runs.
public sealed partial class Probe
{
    void ShoreChecks()
    {
        Check(T.dedServ&&T.netMode==NetmodeID.Server&&!T.gameMenu&&
            T.worldName.StartsWith("Driftglass",StringComparison.Ordinal)&&
            Path.GetFullPath(T.SavePath).TrimEnd('\\').Equals(Lab,StringComparison.OrdinalIgnoreCase)&&
            File.Exists(Lab+@"\qa-local.flag")&&
            !T.player.Take(T.maxPlayers).Skip(1).Any(p=>p!=null&&p.active)&&
            Netplay.Clients?.Any(c=>c?.Socket?.IsConnected()==true)!=true,"Shore: isolated session only");
        var v=ModContent.GetInstance<Voyage>();
        var archive=ModContent.GetInstance<ShoreBook>();
        var v0=JipBytes(v.NetSend);var old=JipBytes(archive.NetSend);
        var players=T.player.Take(3).ToArray();
        var prior=actor;
        int oldMe=T.myPlayer,w0=T.screenWidth,h0=T.screenHeight;
        var camera=T.screenPosition;
        uint sourceTick=T.GameUpdateCount;var oldTime=T.GlobalTimeWrappedHourly;
        var oldVisual=T.timeForVisualEffects;var oldMatrix=T.GameViewMatrix;
        int painted=0,hitFrames=0,peak=0,privateReplies=0;
        int timed=0,flashes=0,particlePeak=0,signatureParticles=0,reduced=0;
        using var reel=new WildTake(this);
        bool trace=reel.Enabled||Environment.GetEnvironmentVariable("AFTERTIDES_SHORE_SEQUENCE")=="1";
        bool plates=Environment.GetEnvironmentVariable("AFTERTIDES_SHORE_PLATES")=="1";
        Type fx=ProgramType("TideFX");
        int Meter(Type kind,string property)=>(int)kind.GetProperty(property,LocalStatic)!.GetValue(null);
        var passport=Landfall.Passport;
        int left=0,top=0;
        bool Clear(int x,int y){
            for(int a=-41;a<=41;a++)for(int b=-35;b<=31;b++){
                var t=T.tile[x+a,y+b];
                if(t.HasTile||t.WallType!=0||t.LiquidAmount!=0||t.HasActuator||t.RedWire||t.BlueWire||
                   t.GreenWire||t.YellowWire||t.IsActuated||t.TileColor!=0||t.WallColor!=0)return false;
            }
            return true;
        }
        for(int y=76;y<160&&left==0;y+=7)
        for(int dx=0;dx<560;dx+=22){
            int x=T.spawnTileX+dx;
            if(!WorldGen.InWorld(x,y,45)||!Clear(x,y))continue;
            left=x;top=y;break;
        }
        Check(left>0,"Shore: blank fixture strip");
        var touched=new HashSet<Point>();
        Tile Cell(int x,int y){
            Check(Math.Abs(x)<=40&&y>=-34&&y<30,"shore test patch bounds");
            touched.Add(new Point(left+x,top+y));
            return T.tile[left+x,top+y];
        }
        void Erase(){foreach(var tile in touched)T.tile[tile.X,tile.Y].ClearEverything();touched.Clear();}
        void Put(int x,int y,ushort type){
            Tile tile=Cell(x,y-2);tile.ResetToType(type);tile.TileFrameX=tile.TileFrameY=0;
        }
        void Water(int x,int y){
            Tile tile=Cell(x,y-2);tile.ClearEverything();tile.LiquidType=LiquidID.Water;tile.LiquidAmount=255;
        }
        var origin=new Vector2(left*16+8,top*16-21);
        Vector2 At(float x,float y=0)=>origin+new Vector2(x,y)*16;
        Check(!(bool)Ask("Busy")&&!((bool)GetPass("Running")),"Shore: start at rest");
        const BindingFlags Instance=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        object G(object o,string f)=>o.GetType().GetField(f,Instance)?.GetValue(o)??o.GetType().GetProperty(f,Instance)!.GetValue(o);
        object Invoke(object o,string m,params object[] a)=>o.GetType().GetMethod(m,Instance)!.Invoke(o,a);
        ShoreHand h=null;object run=null;
        int page=-1,frames=0,actions=0,locations=0;
        byte[] delayedLetter=null;
        uint Footprints()=>(uint)typeof(ShoreBook).GetProperty("Footprints",LocalStatic)!.GetValue(null);
        object Site(int i)=>((Array)typeof(ShoreBook).GetField("sites",LocalStatic)!.GetValue(null))!.GetValue(i);
        bool Visible(int i)=>(bool)Call(ProgramType("ShoreGround"),"Maintained",i,Site(i));
        string Where()=>page+"@"+h.Stage+" age "+G(run,"Age")+" p="+actor.Center+" first="+G(run,"A");
        int I(string n)=>(int)G(run,n);
        ushort Token()=>(ushort)G(h,"Issue");
        void Step(int n){
            for(int j=0;j<n;j++){h.PostUpdate();frames++;}
        }
        void Move(float x,float y=0,int ticks=16){
            var begin=actor.Center;var end=At(x,y);
            actor.velocity=(end-begin)/ticks;
            for(int k=1;k<=ticks;k++){actor.Center=Vector2.Lerp(begin,end,k/(float)ticks);Step(1);}
            actor.velocity=Vector2.Zero;
        }
        void Wire(int action,ushort serial=0){
            JipSend(0,111,(byte)page,(byte)action,(byte)serial,(byte)(serial>>8));actions++;
        }
        void Pulse(int next){
            Step((int)G(h,"Cool"));
            Wire(1,Token());
            if(next<0){
                Check(h.Page<0&&ShoreBook.Done(page),"shore win "+Where());
                Check((Footprints()&(1u<<page))!=0&&Visible(page),"shore scene missing "+Where());
                locations++;
                if(page!=19||ShoreBook.Letters==6){Freeze("Site");PrivateReply();}
            }
            else Check(h.Page==page&&h.Stage==next,"shore tap expected "+next+" "+Where());
        }
        Recipe RecipeFor(int i)=>T.recipe.Take(Recipe.numRecipes).Single(r=>!r.Disabled&&r.createItem.type==Heritage.Seal(i));
        void Begin(int i){
            page=i;Erase();
            for(int n=-39;n<=39;n++)Put(n,2,TileID.Stone);
            actor=JipPlayer(0,"Shore",origin);
            h=actor.GetModPlayer<ShoreHand>();run=G(h,"Record");
            Wire(0);
            Check(h.Page==i&&h.Stage==0,"shore open "+i);
            Step(8);
        }
        void PrivateReply(){
            var signed=JipBytes(writer=>Invoke(h,"Write",writer,Enum.Parse(ProgramType("ShoreBeat"),"Win"),page));
            Check(signed.Length==56,"success snapshot size");
            if(page==19)delayedLetter=signed;
            if(page==16)Check(signed[6]==0,"no secret in the survey receipt");
            var host=actor;var hostHand=h;var hostWalk=run;
            bool dedicated=T.dedServ;
            int mode=T.netMode,me=T.myPlayer;float savedVolume=T.soundVolume;
            try{
                actor=JipPlayer(0,"Listener",host.Center);h=actor.GetModPlayer<ShoreHand>();run=G(h,"Record");
                T.netMode=NetmodeID.MultiplayerClient;T.myPlayer=0;T.soundVolume=0;T.dedServ=false;
                JipSend(255,112,signed);
                Check((bool)G(h,"Finished")&&ShoreBook.Pinned(page)&&(int)G(h,"SplashTime")==42,
                    "post-signature display state "+Where());
                privateReplies++;
                if(trace&&device!=null&&font!=null){
                    // Same owner packet, kinematic clock and particle pool.
                    // Only the first frame resets the shared renderer.
                    reel.Begin("WildSeals","seal"+(page+1).ToString("00"));
                    int hold=reel.Enabled&&page is 10 or 15?108:48;
                    for(int age=0;age<hold;age++){
                        if(age>0)Step(1);
                        Check((int)G(h,"SplashTime")==Math.Max(0,42-age),"signature duration");
                        Freeze(age==1?"Hit":"Beat"+age.ToString("00"),age);
                    }
                    reel.End();
                    Step(108-hold);
                }else{Step(1);Freeze("Hit");Step(106);}
                Freeze("Coda");
                Check((int)G(h,"SplashTime")==0&&(bool)G(h,"Finished"),"wake yields to coda");
            }finally{
                T.netMode=mode;T.myPlayer=me;T.soundVolume=savedVolume;T.dedServ=dedicated;
                actor=T.player[0]=host;h=hostHand;run=hostWalk;
            }
        }
        void Freeze(string suffix="",int stamp=-1){
            if(device==null||font==null)return;
            int beforeDraw=T.myPlayer;T.myPlayer=0;T.screenWidth=W;T.screenHeight=H;
            var focus=suffix=="Site"?(Vector2)G(Site(page),"A"):actor.Center;
            T.screenPosition=focus-new Vector2(W*.5f,H*.5f);
            bool light=suffix is "Sun" or "Quiet";
            bool actorPass=suffix!="Site"&&!actor.mount.Active;
            if(actorPass)ActorTextures();
            AdvanceClock(frames+1800);if(stamp<=0)Call(fx,"Reset");
            device.SetRenderTarget(target);device.Clear(light?new Color(244,229,189):new Color(17,34,57));
            batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
            if(!light)TideWindow.Passage(batch,W,H,T.screenPosition,page,frames/60f,1);
            if(suffix=="Site")Call(typeof(ShoreBook),"PaintSite",batch,T.screenPosition,focus+new Vector2(32,0),frames/60f,page,.9f);
            else Call(typeof(ShoreBook),"PaintShore",batch,T.screenPosition,h,frames/60f);
            batch.End();
            int entries=Meter(fx,"Count");peak=Math.Max(peak,entries);painted++;
            if(suffix=="Hit"){
                int live=Meter(ProgramType("CustomParticleSystem"),"Alive");
                Check(entries>=5&&live>0,$"trigger materials {page}, batches={entries}, motes={live}");
                hitFrames++;
            }
            if(stamp>=0){
                // A flash always submits one 2-D sharp-spark card. Other
                // glints use soft glow / ImpactStar; sparks in the shared
                // particle pool are not part of the draw queue.
                var queue=(Array)fx.GetField("entries",LocalStatic)!.GetValue(null);
                int core=0;
                for(int k=0;k<entries;k++)if(G(queue.GetValue(k),"shape").ToString()=="SharpSpark")core++;
                Check(core==(stamp<4?1:0),$"flare duration {page+1} @ {stamp} got {core}");
                flashes+=core;timed++;
            }
            var blend=device.BlendState;var oldDepth=device.DepthStencilState;var raster=device.RasterizerState;
            Call(fx,"Flush",device,Matrix.Identity);
            Check(Meter(fx,"Count")==0&&Meter(fx,"Overflow")==0&&device.BlendState==blend&&
                device.DepthStencilState==oldDepth&&device.RasterizerState==raster,"shared afterglow flush");
            batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
            if(stamp>=0){
                var live=Meter(ProgramType("CustomParticleSystem"),"Alive");
                if(stamp==0)signatureParticles=live;
                if(stamp<4)Check(live==signatureParticles&&live>0,$"emission duplicated {page+1} @ {stamp}");
                if(stamp>=36)Check(live==0,$"particle release {page+1} @ {stamp}");
                particlePeak=Math.Max(particlePeak,live);
            }
            if(actorPass){
                bool dedicated=T.dedServ;
                try{T.dedServ=false;DrawTestActor();}
                finally{T.dedServ=dedicated;}
            }
            if(suffix!="Site")Call(typeof(TideHud),"ShoreStrip",h,W,H);
            batch.End();device.SetRenderTarget(null);
            if(stamp>=0&&reel.Active){
                reel.WorldMark=(Vector2)G(h,"SplashFlare");
                reel.Add(frames+1800,null,null,stamp<4?1:0);
            }
            if(stamp<0||stamp==1||plates&&(stamp is 3 or 8 or 16 or 27 or 43))
                using(var plate=File.Create(Log+"FNA\\Shore"+suffix+"_"+Terraria.Localization.Language.ActiveCulture.Name+"_"+(page+1).ToString("00")+".png"))
                    target.SaveAsPng(plate,W,H);
            T.myPlayer=beforeDraw;
            if(suffix==""&&page is 1 or 2 or 8 or 10 or 14 or 15 or 16 or 17 or 18){
                Freeze("Sun");
                // Only touch this disposable fixture's in-memory object.
                // No config file is loaded, written or synchronized here.
                var options=ModContent.GetInstance<global::Aftertides.Display>();
                if(options!=null){
                    bool quiet=options.QuietTrails,dim=options.LowFlash;
                    var before=JipBytes(archive.NetSend);
                    try{
                        options.QuietTrails=true;options.LowFlash=true;
                        Freeze("Quiet");reduced++;
                    }finally{options.QuietTrails=quiet;options.LowFlash=dim;}
                    Check(before.SequenceEqual(JipBytes(archive.NetSend)),"reduced feedback leaves authority untouched");
                }
            }
        }
        try{
            if(device!=null)T.GameViewMatrix=new Terraria.Graphics.SpriteViewMatrix(device);
            v.ClearWorld();archive.ClearWorld();page=2;
            actor=JipPlayer(0,"No progress",origin);h=actor.GetModPlayer<ShoreHand>();
            Wire(0);JipSend(0,111,2,1);JipSend(0,111,222,0,0,0);JipSend(0,112,new byte[56]);
            Check(h.Page<0&&ShoreBook.Complete==0,"locked or forged leaves");
            var registered=new HashSet<int>();
            for(int i=0;i<20;i++){
                var r=RecipeFor(i);
                int material=(int)Call(ProgramType("Soundings"),"Spool",i/5);
                Check(registered.Add(r.createItem.type)&&r.createItem.stack==1&&r.requiredItem.Count==1&&
                    r.requiredItem[0].type==material&&r.requiredItem[0].stack==2&&r.requiredTile.Contains(TileID.WorkBenches)&&
                    r.DecraftDisabled&&r.Conditions.Count>=2&&!r.Conditions.All(a=>a.IsMet()),"recipe input and lock "+i);
                Check(r.Conditions.All(a=>!string.IsNullOrEmpty(a.Description.Value)&&!a.Description.Value.StartsWith("Mods.")),"translated recipe "+i);
                Check(!T.recipe.Take(Recipe.numRecipes).Any(t=>!t.Disabled&&t.createItem.type==material&&
                    t.requiredItem.Any(a=>a.type==Heritage.Seal(i))),"no material loop "+i);
                Check(ShoreBook.Hint(i).Length>25&&ShoreBook.Pitch(i).Length<=52&&ShoreBook.Title(i)!="","logbook copy "+i);
                Voyage.Record(i);
                Check(!r.Conditions.All(a=>a.IsMet()),"boss alone does not grant plate "+i);
            }
            actor=JipPlayer(0,"No atlas",origin,false);h=actor.GetModPlayer<ShoreHand>();Wire(0);
            Check(h.Page<0,"book required");
            Begin(0);Water(0,0);
            Wire(1,(ushort)(Token()+1));Check(h.Stage==0,"stale client");
            Pulse(1);Move(-5,0,70);actor.direction=1;Freeze();Pulse(2);
            int pausedAt=I("Age");actor.hostile=true;Step(170);Check(I("Age")==pausedAt,"pause during PvP");
            actor.hostile=false;Step(76);Pulse(-1);

            Begin(1);Put(0,0,TileID.Torches);Put(5,-3,TileID.Torches);Put(10,0,TileID.Torches);
            Pulse(1);Move(5,-2);Pulse(2);
            var t=Cell(0,-2);t.TileFrameX=66;Move(10);Pulse(0);Check(!ShoreBook.Done(1),"removed torch");
            t.TileFrameX=0;Move(0);Pulse(1);Move(5,-2);Pulse(2);Move(10);Freeze();Pulse(-1);

            t.TileFrameX=66;Check(!Visible(1)&&ShoreBook.Done(1),"torch arch goes dark, page remains");
            t.TileFrameX=0;Check(Visible(1),"torch arch relights");
            Begin(2);Pulse(1);Move(7,0,57);Move(9,-3,13);Freeze();Pulse(3);Move(11);Pulse(-1);
            Begin(3);Put(0,-1,TileID.WorkBenches);Put(6,-1,TileID.Furnaces);
            Pulse(1);Move(6);Pulse(2);Step(94);Freeze();Pulse(3);Step(116);Pulse(-1);
            Begin(4);Put(0,-1,TileID.Furnaces);Water(10,0);Pulse(1);Move(10,0,60);Freeze();Pulse(-1);
            Begin(5);Put(0,2,TileID.SnowBlock);Pulse(1);
            for(int j=0;j<3;j++){Move(6,0,45);Move(0,0,45);if(j==2)Freeze();Pulse(j==2?-1:j+2);}
            Write("SHORE 01–06: host activation, arch invalidation, ground/air, heat, snow, pause PASS");
            Begin(6);
            for(int j=-2;j<=34;j++)Put(j,1,TileID.MinecartTrack);
            actor.mount.SetMount(MountID.Minecart,actor,false);
            Check(actor.mount.Active&&actor.mount.Cart,"actual minecart type");
            Pulse(1);Move(30,0,130);actor.velocity=new Vector2(4,0);Pulse(3);
            actor.velocity=Vector2.Zero;Move(2,0,140);Freeze();Pulse(-1);

            Begin(7);Put(0,1,TileID.Saplings);Put(10,1,TileID.Saplings);Put(5,2,TileID.Dirt);
            Pulse(1);Move(10);Pulse(2);Move(5);Freeze();Pulse(-1);
            Begin(8);Pulse(1);
            int roofX=(int)((actor.Center.X-72)/16)-left,roofY=(int)((actor.Center.Y-108)/16)-top;
            Put(roofX,roofY+2,TileID.Stone);Step(8);Freeze();Pulse(2);
            Move(12);Put((int)((actor.Center.X+72)/16)-left,roofY+2,TileID.Stone);Pulse(-1);
            Begin(9);Pulse(1);Move(0,-22,130);Pulse(2);Step(204);
            var plane=((Vector2)G(run,"Plane")-origin)/16;
            Move(plane.X,plane.Y,8);Freeze();Pulse(-1);
            Begin(10);
            for(int x=-6;x<=6;x++)for(int j=0;j<10;j++)Water(x,j);
            Pulse(1);Move(0,7,55);Pulse(2);Move(0,0,151);
            Pulse(2);Check(h.Stage==2,"riding a bubble is not a drawing");
            Move(-4,3,37);Pulse(3);Move(-5,5,17);Pulse(3);
            Move(5,4,67);Pulse(4);Freeze();Move(0,0,39);Pulse(-1);
            uint portrait=(uint)G(Site(10),"Other");
            Check((portrait&0x80000000u)!=0,"original constellation");

            Begin(11);Put(0,0,TileID.Campfire);
            var friend=JipPlayer(1,"First",At(9));var other=JipPlayer(2,"Second",At(19));
            Pulse(1);Move(9);Pulse(2);Step(8);Pulse(2);Move(19);Pulse(3);Freeze();
            Move(0);Pulse(-1);friend.active=other.active=false;
            Write("SHORE 07–12: cart, living pair, ray occlusion, plane, two immersed wings and one portrait, two scripted assistants PASS");
            Begin(12);Pulse(1);Move(21,0,164);Pulse(2);Move(0,0,130);Pulse(3);Move(21,0,157);Freeze();Pulse(-1);
            Begin(13);Pulse(1);Step(134);Freeze();Step(160);
            for(int j=0;j<5;j++){
                int note=(int)Invoke(run,"Key",j);
                actor.direction=note==0?-1:1;Move(0,note==2?-3:0,13);Pulse(j==4?-1:2);
            }
            Begin(14);Move(0,-12);Pulse(1);Move(6,-12);
            for(int sign=1;sign>=-1;sign-=2)for(int j=1;j<=108;j++){
                float a=sign*j*MathF.Tau/108;
                Move(6*MathF.Cos(a),-12+6*MathF.Sin(a),1);
                if(sign==1&&j==89)Freeze();
            }
            Move(0,-12);Pulse(-1);
            Begin(15);Put(0,1,TileID.Plants);Put(4,0,TileID.Torches);var wall=Cell(12,-2);wall.WallType=WallID.Wood;
            Pulse(1);Move(4,0,34);Pulse(2);Move(12,0,54);Pulse(3);
            Step(57);Check(h.Stage==3&&I("Count")==0,"lamp at the receiver is not a shadow");
            Move(8,0,37);Step(6);Freeze();Step(40);Pulse(4);Check(I("Count")==32,"only the middle of the light path");
            Move(1,0,37);Freeze("Lit");Pulse(-1);
            wall.WallType=0;Check(!Visible(15),"removed wall hides lodging");
            wall.WallType=WallID.Wood;Check(Visible(15),"restored wall restores lodging");
            Begin(16);
            var centre=At(0,-17);
            var wheel=Enumerable.Range(0,32).Select(n=>(Vector2)Call(ProgramType("ShoreGround"),"Star",centre,n)).ToArray();
            Check(wheel.Distinct().Count()==32&&wheel.Count(q=>q.Y<centre.Y)==16&&wheel.Count(q=>q.Y>centre.Y)==16,
                "both sides of the baseline are possible");
            Move(0,-13);Pulse(1);Move(10,-13);Pulse(2);Freeze();
            var bearings=JipBytes(writer=>Invoke(h,"Write",writer,Enum.Parse(ProgramType("ShoreBeat"),"Step"),page));
            Check(bearings.Length==56&&bearings[6]==0,"do not include the star direction in owner data");
            float r1=(float)G(run,"Amount"),r2=(float)G(run,"Extra");
            float tx=(r1*r1-r2*r2+160*160)/320,ty=MathF.Sqrt(MathF.Max(0,r1*r1-tx*tx));
            // This third station lies strictly inside either radius. Resolve
            // the two public intersections from its rounded third range.
            Move(5,-10);Pulse(3);Freeze("Fix");
            float residual(float y)=>MathF.Abs(Vector2.Distance(new(tx,y),new(80,48))-I("Count"));
            if(residual(-ty)<residual(ty))ty=-ty;
            Check(residual(ty)<1,"three observed radii agree");
            Move(tx/16,-13+ty/16,48);Pulse(-1);
            Write("SHORE BEARINGS PASS: 32 open-air outcomes, 16 above and 16 below; masked owner seed; actual third range fixes the branch.");
            Begin(17);Put(0,0,TileID.Torches);Pulse(1);Move(0,-10);Pulse(2);
            for(int j=0;j<3;j++){
                Step(55);Move((float)G(run,"ShipX")/32,-10,8);
                if(j==1)Freeze();Pulse(j==2?-1:j+3);
            }
            Begin(18);Pulse(1);Freeze();
            for(int j=0;j<7&&h.Page>=0;j++){
                int Nearer(int m){int k=(m%7+7)%7;return k>3?k-7:k;}
                int a=Nearer((I("Other")-2*I("Count"))*5);
                int b=Nearer((I("Count")-2*I("Other"))*5);
                Move((a==0?1:-1)*((a==0?b:a)>0?4:8));
                Pulse(Math.Abs(a)+Math.Abs(b)==1?-1:1);
            }
            Check(ShoreBook.Done(18),"coupled rings");
            for(int a=0;a<4;a++)for(int b=a+1;b<4;b++){
                Begin(19);Put(0,0,TileID.WorkBenches);Water(13,0);Put(-13,1,TileID.Saplings);Pulse(1);
                void Visit(int k){switch(k){case 0:Move(13);break;case 1:Move(-13);break;case 2:Move(0,-25);break;default:Move(0,25);break;}}
                Visit(a);Pulse(2);Visit(b);Pulse(3);Move(0);if(a==2&&b==3)Freeze();Pulse(-1);
            }
            Check(ShoreBook.Complete==20&&ShoreBook.Letters==6&&Landfall.Passport==passport,"notes do not sign harbours");
            for(int i=0;i<20;i++)Check(RecipeFor(i).Conditions.All(c=>c.IsMet()),"earned the recipe "+i);
            Write("SHORE 13–20: pace, notes, winding, glow-worm, actual range intersection, moving beam, coupled rings and six endings PASS");
            Check(locations==25&&Footprints()==0xfffffu,"one movable scene per page");
            var saved=new TagCompound();archive.SaveWorldData(saved);
            var packet=JipBytes(archive.NetSend);
            archive.ClearWorld();Check(ShoreBook.Complete==0&&ShoreBook.Letters==0,"archives clear");
            Check(packet.Length==138,"all sites including a personal drawing and signed clock occupy 138 bytes, got "+packet.Length);
            Check(BitConverter.ToUInt32(packet,132)==portrait,"immutable portrait at suffix");
            Check(BitConverter.ToUInt16(packet,136)==(0x8000|164),"first lap and true lead not recorded");
            var previous=packet.Take(136).ToArray();
            previous[3]&=0xdf;
            JipRead(previous,archive.NetReceive,"pre-watch world + portrait");
            Check(Footprints()==0xfffffu&&JipBytes(archive.NetSend).SequenceEqual(previous),"no inferred times for a previous world");
            var onlyWatch=packet.Take(132).Concat(packet.Skip(136)).ToArray();onlyWatch[3]&=0xbf;
            JipRead(onlyWatch,archive.NetReceive,"clock without portrait");
            Check(Footprints()==0xfffffu&&JipBytes(archive.NetSend).SequenceEqual(onlyWatch),"clock is independent of drawing");
            var noClock=(byte[])packet.Clone();noClock[136]=71;noClock[137]=0;
            JipRead(noClock,archive.NetReceive,"invalid first lap");
            Check(Footprints()==0xfffffu&&JipBytes(archive.NetSend).SequenceEqual(previous),"damaged watch preserves drawing and unclocked race");
            var legacy=previous.Take(132).ToArray();
            legacy[3]&=0xbf;
            JipRead(legacy,archive.NetReceive,"pre-portrait sites");
            Check(Footprints()==0xfffffu&&JipBytes(archive.NetSend).SequenceEqual(legacy),
                "legacy bubble retained without moving the next nine signatures");
            byte[] broken=(byte[])previous.Clone();
            Array.Fill(broken,(byte)255,132,4);
            JipRead(broken,archive.NetReceive,"corrupt portrait");
            Check(Footprints()==0xfffffu&&JipBytes(archive.NetSend).SequenceEqual(legacy),
                "reject a bad portrait without losing the page");
            archive.ClearWorld();
            byte[] tagged;
            using(var stream=new MemoryStream()){
                TagIO.ToStream(saved,stream,true);
                tagged=stream.ToArray();
            }
            using(var stream=new MemoryStream(tagged))archive.LoadWorldData(TagIO.FromStream(stream,true));
            Check(JipBytes(archive.NetSend).SequenceEqual(packet),"compressed tag save/load");
            var watchless=new TagCompound{["read.1"]=saved.GetList<string>("read.1").ToList(),
                ["letters.1"]=63,["places.1"]=saved.GetCompound("places.1")};
            archive.LoadWorldData(watchless);
            var untouched=new TagCompound();archive.SaveWorldData(untouched);
            Check(!watchless.ContainsKey("watch.1")&&!untouched.ContainsKey("watch.1")&&
                JipBytes(archive.NetSend).SequenceEqual(previous),"never write an invented time to pre-watch save");
            foreach(object defect in new object[]{-1,0,71,3601,65536+164,"wrong type"}){
                watchless["watch.1"]=defect;
                archive.LoadWorldData(watchless);
                Check(JipBytes(archive.NetSend).SequenceEqual(previous),"damaged watch tag "+defect);
            }
            archive.LoadWorldData(saved);
            Check(JipBytes(archive.NetSend).SequenceEqual(packet),"clock after switching worlds");
            var priorTags=new TagCompound{["read.1"]=saved.GetList<string>("read.1").ToList(),["letters.1"]=63};
            archive.LoadWorldData(priorTags);
            var shortWire=JipBytes(archive.NetSend);
            Check(shortWire.Length==5&&ShoreBook.Complete==20&&Footprints()==0,"pre-scenery save");
            JipRead(shortWire,archive.NetReceive,"pre-scenery network");
            Check(ShoreBook.Complete==20&&ShoreBook.Letters==6&&Footprints()==0,"pre-scenery network flags");
            archive.LoadWorldData(new TagCompound());
            Check(ShoreBook.Complete==0&&ShoreBook.Letters==0&&Footprints()==0,"old worlds have no gratis claims");
            JipRead(packet,archive.NetReceive,"shore world");
            Check(ShoreBook.Complete==20&&ShoreBook.Letters==6&&Footprints()==0xfffffu&&
                JipBytes(archive.NetSend).SequenceEqual(packet),"network world plus places");
            Write("SHORE SCENES PASS: 20 distinct sites, 25 host finishes, arch turns off and on, compressed tag and world sync 138 B (164/157 ticks), time only 134 B, old 136 B / 132 B / 5 B, invalid watch, portrait and empty saves");
            Begin(16);Move(0,-13);Pulse(1);Move(11,-13);Pulse(2);
            object none=Enum.ToObject(ProgramType("ShoreBeat"),0);
            byte[] Snapshot(ShoreHand who)=>JipBytes(writer=>Invoke(who,"Write",writer,none,page));
            var bytes=Snapshot(h);Check(bytes.Length==56,"private snapshot length");
            var peer=JipPlayer(1,"Peer",At(8)).GetModPlayer<ShoreHand>();
            JipRead(bytes,r=>Invoke(peer,"Read",r),"shore private");
            Check(peer.Page==16&&peer.Stage==2&&Snapshot(peer).SequenceEqual(bytes)&&
                (Vector2)G(G(peer,"Record"),"Secret")==Vector2.Zero,"no hidden position on wire");
            peer.PlayerDisconnect();Check(peer.Page<0,"slot cleanup");
            ushort stale=Token();Wire(2,stale);Check(h.Page<0,"stop");
            Step(9);Wire(0);Step(9);Wire(1,stale);Check(h.Page==16&&h.Stage==0,"replay stale command denied");
            actor.dead=true;h.UpdateDead();Check(h.Page<0,"death cleanup");
            Erase();peer.Player.active=false;
            int vacant=Array.FindIndex(T.npc,n=>n!=null&&!n.active);
            Check(vacant>=0&&vacant<T.maxNPCs,"empty fixture NPC slot");
            var priorNPC=T.npc[vacant];
            try{
                var guide=new NPC{whoAmI=vacant,active=true,friendly=true,townNPC=true,type=NPCID.Guide,netID=NPCID.Guide,life=40,
                    width=18,height=40,Center=At(4,-2),GivenName="Alba"};
                T.npc[vacant]=guide;
                actor=JipPlayer(0,"Sounder",origin);h=actor.GetModPlayer<ShoreHand>();run=G(h,"Record");
                Put(5,0,(ushort)(int)Ask("Seam",0));Put(6,0,TileID.Copper);Put(-33,0,TileID.Copper);
                Water(-6,0);Water(-6,1);Put(8,-4,TileID.BloomingHerbs);
                void Scan(bool switchLetter,int expected,string suffix=""){
                    Check((bool)Invoke(h,"Sweep",switchLetter),"survey accepted");
                    int source=(int)G(h,"EchoSource");
                    int radius=(int)G(h,"EchoRange");
                    int want=19+2*Enumerable.Range(0,20).Count(k=>Landfall.Has(k)&&
                        (int)Call(typeof(Landfall),"Region",k)==(int)Call(typeof(Landfall),"Region",source));
                    Check(source==expected&&radius==want&&(int)G(h,"EchoCount")==1,
                        "source, range, count "+source+"/"+radius+"/"+G(h,"EchoCount")+" expected source "+expected);
                    var hit=Invoke(h,"Reading",0);
                    Vector2 target=(Vector2)G(hit,"At");
                    var correct=source switch{0=>At(5)-new Vector2(0,3),1=>guide.Center,6=>At(-6)-new Vector2(0,3),_=>At(8,-4)-new Vector2(0,3)};
                    Check(target==correct&&!string.IsNullOrEmpty((string)G(hit,"What")),"nearest in-range echo, not buried or duplicated "+target+" want "+correct);
                    Check(!(bool)Invoke(h,"Sweep",false),"survey cooldown");
                    Step(63);
                    if(suffix!="")Freeze(suffix);
                }
                foreach(int source in new[]{0,1,6,3}){
                    page=source;Invoke(h,"Wear",page);Scan(false,source,"Echo");
                }
                page=19;Invoke(h,"Wear",page);
                int[] mark=new[]{6,3,1,0};int pair=0;
                for(int first=0;first<4;first++)for(int second=first+1;second<4;second++){
                    Scan(pair>0,mark[first],pair==0?"Echo":"");
                    Scan(false,mark[second]);
                    Check((int)G(h,"SelectedLetter")==pair++,"cycling letters");
                }
                var remembered=new TagCompound();h.SaveData(remembered);
                h.LoadData(remembered);h.OnEnterWorld();
                Check((int)G(h,"Worn")==19&&(int)G(h,"SelectedLetter")==5,"pin and reply survive player save");
                Invoke(h,"Wear",-1);var unpinned=new TagCompound();h.SaveData(unpinned);
                h.LoadData(unpinned);h.OnEnterWorld();
                Check((int)G(h,"Worn")==-1&&(bool)G(h,"unpinned"),"explicit unpin survives");
                Write("SHORE ECHO PASS: 4 real tile/NPC channels, region radii, cooldown, 6 paired letters, player pin/unpin restore");
            }finally{T.npc[vacant]=priorNPC;}
            Erase();
            // Reuse the isolated fixture to run the SP button and V dispatch.
            // No window, sound output, or real account. Audio volume is restored.
            bool dedicated=T.dedServ;
            int net=T.netMode,me=T.myPlayer;
            var keys=T.keyState;float volume=T.soundVolume;
            try{
                archive.ClearWorld();
                for(int n=-19;n<=19;n++)Put(n,2,TileID.Stone);
                actor=JipPlayer(0,"Local",origin);h=actor.GetModPlayer<ShoreHand>();run=G(h,"Record");
                T.myPlayer=0;T.soundVolume=0;T.netMode=NetmodeID.SinglePlayer;T.dedServ=false;T.keyState=default;
                page=2;
                ShoreBook.Toggle(page);
                Check(ShoreBook.Active(page)&&ShoreBook.Current==page,"SP log action");
                Step(8);Call(typeof(ShoreBook),"Press",h);
                Move(7,0,58);Move(9,-3,13);Call(typeof(ShoreBook),"Press",h);
                Move(11);Call(typeof(ShoreBook),"Press",h);
                Check(ShoreBook.Done(2)&&ShoreBook.Pinned(2)&&(bool)G(h,"Finished"),"SP end and automatic pin");
                Step(52);Freeze("Solo");
                Check(Footprints()==4,"one scene on SP completion");
                var nearestArgs=new object[]{origin,3f,0f};
                Check((int)Call(typeof(ShoreBook),"NearSite",nearestArgs)==2&&(float)nearestArgs[2]>.85f,"walk back to actual site");
                T.keyState=new Microsoft.Xna.Framework.Input.KeyboardState(Microsoft.Xna.Framework.Input.Keys.LeftShift);
                ShoreBook.Toggle(page);
                Check(ShoreBook.Active(page),"SP shift replay");
                T.keyState=default;Step(8);ShoreBook.Toggle(page);Check(!ShoreBook.Active(page)&&ShoreBook.Done(page),"SP cancel leaves scene");
                Write("SHORE SINGLE PASS: real log toggle, V dispatch, auto-pin, shift replay, cancel and site lookup; scripted controls");
            }finally{
                T.dedServ=dedicated;T.netMode=net;T.myPlayer=me;T.keyState=keys;T.soundVolume=volume;
                JipRead(packet,archive.NetReceive,"restore site fixture");
            }
            reel.Dispose();
            if(device!=null&&font!=null)ShoreCurtain(origin,delayedLetter,archive);
            if(Environment.GetEnvironmentVariable("AFTERTIDES_SHORE_PHYSICS")=="1")
                ShoreStroll(origin,Erase,Put,Water);
            if(Environment.GetEnvironmentVariable("AFTERTIDES_SHORE_VISIT")=="1")
                ShoreVisitFilm(origin,Erase,Put,Water);
            Check(privateReplies==20,"private ending delivery");
            if(device!=null&&font!=null){
                Check(hitFrames==20&&painted>=93,"all signature, visit, and daylight frames");
                if(trace){
                    Check(timed==20*48+(reel.Enabled?120:0)&&flashes==20*4,"measured 20 signature timelines");
                    Write($"SHORE SEQUENCE PASS: {timed} continuous FNA frames, {flashes} peak cores (ticks 0–3 only), single bursts peak {particlePeak}, particles reclaimed by tick 36.");
                }
                Write($"SHORE FNA PASS: {painted} full draws including {hitFrames} post-signature bursts, {reduced} reduced-flash daylight frames; peak={peak} shared VFX commands, zero overflow and state restored.");
            }
            v.ClearWorld();Check(!ShoreBook.Done(0)&&!RecipeFor(0).Conditions.All(c=>c.IsMet()),"boss flag still required");
            Write($"SHORE PASS: {actions} actual mod packet commands, {frames} ShoreHand updates. 20/20 pages, 20 one-way bench recipes, 6/6 letters, persistence, stale and bogus packets, no passport gain. Scripted positions, no live clients.");
        }finally{
            Erase();Call(fx,"Reset");T.GameViewMatrix=oldMatrix;
            AdvanceClock(unchecked((int)sourceTick));T.GlobalTimeWrappedHourly=oldTime;T.timeForVisualEffects=oldVisual;
            T.myPlayer=oldMe;T.screenWidth=w0;T.screenHeight=h0;T.screenPosition=camera;
            Array.Copy(players,T.player,players.Length);actor=prior;
            JipRead(v0,v.NetReceive,"restore voyage");JipRead(old,archive.NetReceive,"restore field notes");
        }
        Check(Clear(left,top),"temporary sky patch restored");
    }
}
