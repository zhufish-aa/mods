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

// A stricter travel pass for the already isolated, transient ShoreChecks strip.
// Terrain and owned tools are fixtures. After spawn the pilot only supplies
// controls through native Player.Update. No velocity, position, progress,
// time-of-flight or hit state is ever written by the pilot.
public sealed partial class Probe
{
    void ShoreStroll(Vector2 origin,Action clear,Action<int,int,ushort> block,Action<int,int> water)
    {
        Check(T.dedServ&&T.netMode==NetmodeID.Server&&Netplay.Clients?.Any(c=>c?.Socket?.IsConnected()==true)!=true,
            "private control rig only");
        var archive=ModContent.GetInstance<ShoreBook>();
        byte[] before=JipBytes(archive.NetSend);
        using var scene=new WildTake(this);
        var saved=T.player.Take(3).ToArray();int me=T.myPlayer;
        var old=actor;
        var failures=new List<string>();
        int total=0,taps=0,succeeded=0,replies=0,following=0,samples=0,portable=0,onsite=0;
        float longest=0;
        try{
            archive.ClearWorld();T.myPlayer=255;
            for(int k=0;k<T.combatText.Length;k++)T.combatText[k]??=new CombatText();
            if(font!=null)Terraria.GameContent.FontAssets.CombatText=new[]{Supply(font),Supply(font)};
            for(int i=0;i<20;i++){
                clear();
                for(int x=-39;x<=39;x++)block(x,2,TileID.Stone);
                actor=JipPlayer(0,"Walker",origin);
                // Keep an ordinary starter with the book and no movement stats.
                actor.statLife=actor.statLifeMax=actor.statLifeMax2=100;
                var walk=new ShorePilot(this,i,origin,block,water);
                try{
                    if(scene.Enabled&&font!=null&&device!=null&&i is 0 or 1 or 3 or 4 or 10 or 15){
                        scene.Begin("WildShore","field"+(i+1).ToString("00"));
                        walk.Film=scene;
                        Call(ProgramType("TideFX"),"Reset");
                    }
                    walk.Start();
                    Check(ShoreBook.Done(i),"native completion absent");
                    walk.CarryReceipt();
                    if(walk.WakeChecks==0)onsite++;else portable++;
                    succeeded++;
                    Write($"SHORE WALK {i+1:00} PASS {walk.Report}");
                }catch(Exception failure){
                    var error=failure.GetBaseException();
                    string reason=$"#{i+1:00} {walk.Phase}: {error.GetType().Name}: {error.Message}";
                    failures.Add(reason);
                    Write($"SHORE WALK {i+1:00} FAIL {reason} :: {walk.Report}");
                    Write(failure.ToString());
                }finally{
                    scene.End();
                    total+=walk.Ticks;taps+=walk.Actions;longest=Math.Max(longest,walk.Peak);
                    replies+=walk.Replies;following+=walk.FollowTicks;samples+=walk.WakeChecks;
                    actor.active=false;
                    if(T.player[1]!=saved[1])T.player[1].active=false;
                    if(T.player[2]!=saved[2])T.player[2].active=false;
                }
            }
            if(ShoreBook.Complete!=20)
                failures.Add($"world archive {ShoreBook.Complete}/20; unsigned: "+
                    string.Join(",",Enumerable.Range(0,20).Where(i=>!ShoreBook.Done(i)).Select(i=>(i+1).ToString("00"))));
            if(replies!=20||portable!=15||onsite!=5||samples!=855)
                failures.Add($"receipt coverage {replies}/20, returning {portable}/15, on site {onsite}/5, retained points {samples}/855");
            var result=failures.Count==0?"PASS":("FAIL: "+string.Join(" | ",failures));
            Write($"SHORE WALK {succeeded}/20 {total} Player.Update ticks; {taps} actual packet commands; maximum physical step {longest:0.00}px; "+
                $"before sign {total-following}t, after reply {following}t; {replies} owner replies; {portable} returning, {onsite} on site, {samples} previous points verified; {result}");
            Check(failures.Count==0,"native shore walks: "+result);
        }finally{
            clear();T.myPlayer=me;actor=old;Array.Copy(saved,T.player,saved.Length);
            JipRead(before,archive.NetReceive,"restore shore archive after native rig");
        }
    }

    sealed class ShorePilot
    {
        readonly Probe host;
        readonly int page;
        readonly Vector2 origin;
        readonly ShoreHand hand;
        readonly object w;
        readonly Action<int,int,ushort> put;
        readonly Action<int,int> pool;
        Player P=>host.actor;
        internal WildTake Film;
        public int Ticks,Actions,Replies,FollowTicks,WakeChecks;
        public string Phase {get;private set;}="setup";
        public float Peak;
        const BindingFlags state=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        static object Read(object o,string n)=>o.GetType().GetField(n,state)?.GetValue(o)??o.GetType().GetProperty(n,state)!.GetValue(o);
        TVal Get<TVal>(string n)=>(TVal)Read(w,n);
        int Age=>Get<int>("Age");
        bool held;
        float oldReach,oldDrift,peakReach,peakDrift,peakHand;
        Vector2 oldGrip;
        int gripTurns;
        int priorFace;
        int Step=>hand.Stage;
        public string Report=>$"t={Ticks} after={FollowTicks} keys={Actions} step={Step} age={Age} at={(P.Center-origin)/16} v={P.velocity} d={Peak:0.00} mount={P.mount.Type} wet={P.wet} turns={gripTurns} grip={peakReach:0.00} armXY={peakHand:0.00} sail={peakDrift:0.00} {memo}";
        string memo="";
        public ShorePilot(Probe p,int i,Vector2 centre,Action<int,int,ushort> place,Action<int,int> water){
            host=p;page=i;origin=centre;put=place;pool=water;hand=P.GetModPlayer<ShoreHand>();w=Read(hand,"Record");
        }
        Vector2 At(float x,float y=0)=>origin+new Vector2(x,y)*16;
        void Wire(int op){
            ushort issue=(ushort)Read(hand,"Issue");
            JipSend(0,111,(byte)page,(byte)op,(byte)issue,(byte)(issue>>8));Actions++;
        }
        void Tick(int side=0,bool jump=false,bool up=false,bool down=false){
            if(Replies!=0)FollowTicks++;
            Check(++Ticks<=4600,"movement budget");
            host.AdvanceClock(19000+page*5000+Ticks);
            var a=P.Center;T.screenPosition=a-new Vector2(W/2,H/2);
            P.controlLeft=side<0;P.controlRight=side>0;
            P.controlUp=up;P.controlDown=down;P.controlJump=jump;
            P.controlUseItem=false;
            P.Update(0);
            if(hand.Page==page&&Step>0){
                float reach=(float)Read(hand,"Reach"),drift=(float)Read(hand,"Drift");
                var grip=(Vector2)Read(hand,"HandOffset");
                if(held){
                    peakHand=Math.Max(peakHand,Vector2.Distance(grip,oldGrip));
                    Check(peakHand<19.5f,"arm jumped between grips: "+peakHand);
                    peakReach=Math.Max(peakReach,Math.Abs(reach-oldReach)*23);
                    peakDrift=Math.Max(peakDrift,Math.Abs(drift-oldDrift)*73);
                    if(priorFace!=P.direction)gripTurns++;
                    Check(peakReach<7.6f&&peakDrift<17.8f,"grip cannot snap across the actor");
                }
                held=true;oldGrip=grip;oldReach=reach;oldDrift=drift;priorFace=P.direction;
            }
            if(Film?.Active==true)host.RecordWalk(Film,origin,page,hand,w);
            float step=Vector2.Distance(a,P.Center);
            Peak=Math.Max(Peak,step);
            Check(P.active&&!P.dead&&P.statLife>0&&step<=33,"ordinary living player without jump cuts");
            var rel=(P.Center-origin)/16;
            Check(Math.Abs(rel.X)<39&&rel.Y is >-34 and <29,"fixture edge");
        }
        void Wait(int n){for(int i=0;i<n;i++)Tick();}
        void Ring(int expected){
            for(int j=0;j<8&&(int)Read(hand,"Cool")>0;j++)Tick();
            Wire(1);
            Check(expected<0?hand.Page<0&&ShoreBook.Done(page):hand.Page==page&&Step==expected,"wanted stage "+expected);
        }
        static int Axis(float dx,float v,float brake,float tolerance=4){
            if(Math.Abs(dx)<tolerance)return 0;
            int side=Math.Sign(dx);
            return dx*v>0&&v*v*brake>Math.Abs(dx)+3?-side:side;
        }
        void Walk(float tiles,float margin=6){
            float x=At(tiles).X;
            for(int j=0;j<450;j++){
                float dx=x-P.Center.X;
                if(Math.Abs(dx)<margin&&Math.Abs(P.velocity.X)<.24f)return;
                Tick(Axis(dx,P.velocity.X,1.29f,margin*.54f));
            }
            throw new Exception("walk to "+tiles);
        }
        void Face(int side){
            for(int k=0;k<7&&P.direction!=side;k++)Tick(side);
            Check(P.direction==side,"look direction");
        }
        void Lift(){
            // The late-game mount is a fixture, not a teleport. Movement
            // remains native, including acceleration and braking.
            P.mount.SetMount(MountID.UFO,P,false);
            Check(P.mount.Active,"mount up");
        }
        void FlyTowards(Vector2 target){
            var d=target-P.Center;
            int y=Axis(d.Y,P.velocity.Y,1.28f,3f);
            Tick(Axis(d.X,P.velocity.X,1.30f),up:y<0,down:y>0);
        }
        void Fly(Vector2 target,float margin=10){
            for(int j=0;j<395;j++){
                if(Vector2.Distance(P.Center,target)<margin&&P.velocity.LengthSquared()<2.8f)return;
                FlyTowards(target);
            }
            throw new Exception("fly to "+(target-origin)/16);
        }
        void DryLand(){
            for(int j=0;j<175&&(Math.Abs(P.velocity.Y)>.02f||P.Center.Y<origin.Y-2);j++)Tick();
            Check(Math.Abs(P.Center.Y-origin.Y)<3,"landing back on runway");
            Tick();
        }
        void Track(){
            for(int n=-38;n<=38;n++)put(n,1,TileID.MinecartTrack);
            int x=(int)(origin.X/16),y=(int)((origin.Y+21)/16)-1;
            for(int n=-38;n<=38;n++)Minecart.FrameTrack(x+n,y,false,true);
            // A spawned mount on bare stone is NOT a train: native movement
            // dismounts it as soon as a direction is pressed. Drop in from
            // above so the normal Player.Update track collision seats it.
            for(int j=0;j<12;j++)Tick(jump:true);
            P.mount.SetMount(MountID.Minecart,P,false);
            for(int j=0;j<210&&!P.onTrack;j++)Tick();
            memo=$"framed={T.tile[x,y].TileFrameX}/{T.tile[x,y].TileFrameY} tracked={P.onTrack} ";
            Check(P.onTrack&&P.mount.Cart,"landed on railway");
            Wait(5);Ring(1);
            for(int j=0;j<420&&(Step<2||Math.Abs(P.velocity.X)<2.1f);j++){
                Tick(P.velocity.X>4?-1:1);
                Check(P.onTrack&&P.mount.Cart,"stay seated outbound");
            }
            Check(Step==2,"outbound mark");
            memo+="turn="+(P.Center-origin)/16+" speed="+P.velocity.X.ToString("0.0");
            Ring(3);
            for(int j=0;j<480&&P.Center.X-origin.X>55;j++){
                Tick(P.velocity.X< -4?1:-1);
                Check(P.onTrack&&P.mount.Cart,"stay seated inbound");
            }
            for(int j=0;j<70&&P.velocity.X< -2.33f;j++)Tick(1);
            Ring(-1);
        }
        void Letters(){
            Ring(1);Lift();Fly(At(0,-23));Ring(2);
            while(Age<379&&Step==2){
                var plane=Get<Vector2>("Plane");
                if(Age>=123&&Vector2.DistanceSquared(P.Center,plane)<49*49)break;
                FlyTowards(plane);
            }
            memo="catch="+Age;Ring(-1);
        }
        void Diving(){
            P.armor[3].SetDefaults(ItemID.Flipper);
            Ring(1);
            var a=Get<Vector2>("A");
            for(int k=0;k<200&&P.Center.Y-a.Y<122;k++)Tick(down:true);
            memo="tail="+((P.Center.Y-a.Y)/16).ToString("0.00");
            Ring(2);
            var b=Get<Vector2>("B");
            for(int side=-1;side<=1;side+=2){
                var x=a.X+side*(side<0?68:84);
                for(int j=0;j<252;j++){
                    float y=P.Center.Y;
                    if(Math.Abs(x-P.Center.X)<14&&y-a.Y>29&&b.Y-y>23&&(int)Read(hand,"Cool")==0)break;
                    int horizontal=Axis(x-P.Center.X,P.velocity.X,1.73f);
                    bool kick=y>=b.Y-14&&P.velocity.Y>=-.2f;
                    Tick(horizontal,jump:kick,down:!kick&&y-a.Y<24);
                }
                memo+=" wing="+(P.Center-a)/16;
                Ring(side<0?3:4);
            }
            for(int j=0;j<192;j++){
                if(Vector2.Distance(P.Center,a)<50&&(int)Read(hand,"Cool")==0)break;
                Tick(Axis(a.X-P.Center.X,P.velocity.X,1.72f),jump:P.velocity.Y>-.25f&&P.Center.Y>a.Y+6);
            }
            memo+=" signed="+(P.Center-a)/16;Ring(-1);
        }
        void Town(){
            // The packet fixture uses two helpers. This second, independent
            // pass must also work solo: real town NPC data, no other player.
            var slots=Enumerable.Range(0,T.maxNPCs).Where(k=>T.npc[k]!=null&&!T.npc[k].active).Take(2).ToArray();
            Check(slots.Length==2,"two free town fixture slots");
            var old1=T.npc[slots[0]];var old2=T.npc[slots[1]];
            try{
                Furniture(-1,0,TileID.Campfire,3,2);
                void Resident(int slot,int type,float x){
                    var n=new NPC{whoAmI=slot};
                    n.SetDefaults(type);n.Center=At(x);n.active=true;T.npc[slot]=n;
                    Check(n.townNPC&&n.friendly&&n.life>0,"living townsfolk");
                }
                Resident(slots[0],NPCID.Guide,9);Resident(slots[1],NPCID.Merchant,19);
                Ring(1);Walk(9);Ring(2);Wait(9);Ring(2); // one wick per guest
                Walk(19);Ring(3);Walk(0);Ring(-1);
                memo="solo Guide + Merchant; duplicate rejected";
            }finally{T.npc[slots[0]]=old1;T.npc[slots[1]]=old2;}
        }
        void ReturnLetters(bool firstOnly){
            // First letter: the starter's on-foot trip, no mount.
            Furniture(0,1,TileID.WorkBenches,2,1);
            Jetty(11,15,4);Sapling(-13);
            Ring(1);Walk(13);Ring(2);Walk(-13);Ring(3);Walk(0);Ring(-1);
            Check(ShoreBook.Signed(0)&&ShoreBook.Letters==1,"first shore letter on foot");
            if(firstOnly)return;

            // The return variants use a clear shaft in the disposable
            // bridge. Every changed tile was registered by the fixture.
            int tx=(int)(origin.X/16),ty=(int)((origin.Y+21)/16);
            for(int n=17;n<=29;n++){
                put(n,2,TileID.Stone);
                var floor=T.tile[tx+n,ty];floor.ClearEverything();
            }
            Lift();
            float longestDock=0,drift=0;
            void Dock(int letter){
                // Hover half a tile above the bench rather than above its
                // scan limit. A closing approach is not a full stop: the UFO
                // can keep rising long after the last directional key.
                Phase=$"letter {letter} brake above bench";
                Fly(At(0,-2),6);
                Vector2 start=P.Center;
                for(int n=0;n<30&&P.velocity.LengthSquared()>.08f*.08f;n++)Tick();
                float reach=Vector2.Distance(P.Center,At(0,13f/16));
                drift=Math.Max(drift,Vector2.Distance(P.Center,start));
                longestDock=Math.Max(longestDock,reach);
                Check(reach<70&&P.velocity.LengthSquared()<=.08f*.08f,$"bench approach {reach:0.00}px, still moving {P.velocity}");
                memo=$"dock max={longestDock:0.00}px coast={drift:0.00}px";
            }
            Dock(2);
            void Travel(int k){
                switch(k){
                    // Touch down on top of the wet jetty. The mount's
                    // 8 px rider offset is part of the real hitbox.
                    case 0:Fly(At(13,-.5f),6);break;
                    case 1:Fly(At(-13,-3));break;
                    case 2:Fly(At(0,-26));break;
                    case 3:Fly(At(23,-3));Fly(At(23,26));break;
                }
            }
            int letter=0;
            for(int a=0;a<4;a++)for(int b=a+1;b<4;b++){
                if(a==0&&b==1)continue;
                Phase=$"letter {letter+2} opening ({a},{b})";
                Wait(8);Wire(0);Wait(8);Ring(1);
                Phase=$"letter {letter+2} outbound ({a},{b})";
                Travel(a);Ring(2);Check(Get<int>("Bits")==1<<a,"first stamp "+a);
                Travel(b);Ring(3);Check(Get<int>("Bits")==((1<<a)|(1<<b)),"second stamp "+b);
                if(b==3)Fly(At(23,-3));
                Dock(letter+2);Ring(-1);letter++;
                Check(ShoreBook.Signed(letter)&&ShoreBook.Letters==letter+1,"six physical replies, pair "+letter);
            }
            memo+=" six unique letters from walking, flying and shaft travel, no warps";
        }
        void Melody(){
            Ring(1);Wait(293);
            for(int k=0;k<5;k++){
                int note=(int)w.GetType().GetMethod("Key",state)!.Invoke(w,new object[]{k});
                memo+=note;DryLand();Wait(8);
                if(note==2){Tick(jump:true);Tick(jump:true);}
                else Face(note==0?-1:1);
                Ring(k==4?-1:2);
            }
        }
        void RoseKnot(){
            Lift();Fly(At(0,-14));Ring(1);
            var heart=Get<Vector2>("A");
            Fly(heart+new Vector2(112,0));
            for(int step=1;step<=2;step++){
                int elapsed=Ticks;
                float start=MathF.Atan2(P.Center.Y-heart.Y,P.Center.X-heart.X);
                for(int j=1;j<=490&&Step==step;j++){
                    float angle=start+(step==1?1:-1)*j*.0255f;
                    FlyTowards(heart+new Vector2(MathF.Cos(angle),MathF.Sin(angle))*112);
                }
                memo+=" circle="+(Ticks-elapsed);
                Check(Step==step+1,"signed physical orbit");
            }
            Fly(heart,24);Ring(-1);
        }
        void Cross(){
            Lift();Fly(At(0,-12));Ring(1);Fly(At(10,-12));Ring(2);
            var a=Get<Vector2>("A");var b=Get<Vector2>("B");
            float ra=Get<float>("Amount"),rb=Get<float>("Extra");
            float len=Vector2.Distance(a,b);
            float along=(ra*ra-rb*rb+len*len)/(2*len);
            float offset=MathF.Sqrt(MathF.Max(0,ra*ra-along*along));
            var e=(b-a)/len;
            var edge=a+e*along;
            Vector2 perpendicular=new(e.Y,-e.X);
            Fly(edge+perpendicular*offset,17);
            Wire(1);
            if(hand.Page>=0){Fly(edge-perpendicular*offset,17);Ring(-1);}
            memo=$"ranges={ra:0.0}/{rb:0.0}";
        }
        void Keep(){
            Post(0,0);Ring(1);
            Lift();Fly(At(0,-11));Ring(2);
            var lamp=Get<Vector2>("B");
            for(int j=0;j<3;j++){
                for(int k=0;k<239;k++){
                    float gap=Get<float>("ShipX")*.5f+lamp.X-P.Center.X;
                    if(Math.Abs(gap)<14&&(int)Read(hand,"Cool")==0)break;
                    FlyTowards(P.Center+new Vector2(gap,lamp.Y-P.Center.Y));
                }
                Ring(j==2?-1:j+3);
            }
        }
        void Dials(){
            Ring(1);
            for(int k=0;k<6&&hand.Page>=0;k++){
                int Short(int n){int d=(n%7+7)%7;return d>3?d-7:d;}
                int a=Get<int>("Count"),b=Get<int>("Other");
                int left=Short((b-2*a)*5),right=Short((a-2*b)*5);
                int target=(left==0?1:-1)*((left==0?right:left)>0?4:8);
                Walk(target);Ring(Math.Abs(left)+Math.Abs(right)==1?-1:1);
            }
        }
        void Furniture(int x,int y,ushort type,int width,int height){
            var tx=(int)(origin.X/16);var ty=(int)((origin.Y+21)/16)-2;
            for(int row=0;row<height;row++)for(int col=0;col<width;col++){
                put(x+col,y+row,type);
                var piece=T.tile[tx+x+col,ty+y+row];
                piece.TileFrameX=(short)(18*col);piece.TileFrameY=(short)(18*row);
            }
        }
        // Capture the same owner payload as the authority sends, then keep
        // driving this very player in the same terrain. The input pilot does
        // not assign a position, velocity, frame index or grip position.
        internal void CarryReceipt()
        {
            Phase="serialize owner receipt";
            var log=ModContent.GetInstance<ShoreBook>();
            byte[] before=JipBytes(log.NetSend);
            var message=Enum.Parse(ProgramType("ShoreBeat"),"Win");
            var signed=JipBytes(writer=>typeof(ShoreHand).GetMethod("Write",state)!.Invoke(hand,new object[]{writer,message,page}));
            Check(signed.Length==56,"unchanged owner-only receipt");
            bool dedicated=T.dedServ;int me=T.myPlayer,network=T.netMode;
            float volume=T.soundVolume;
            Vector2 launch=P.Center;
            try{
                T.netMode=NetmodeID.MultiplayerClient;T.myPlayer=0;T.soundVolume=0;T.dedServ=false;
                Phase="deliver owner receipt";
                JipSend(255,112,signed);
                Check((bool)Read(hand,"Finished")&&ShoreBook.Pinned(page),"real walker accepts reply");
                Replies++;
            }finally{
                T.netMode=network;T.myPlayer=me;T.soundVolume=volume;T.dedServ=dedicated;
            }
            Phase="post-sign travel";
            bool stays=page is 1 or 5 or 10 or 15 or 19;
            int count=(int)Read(hand,"WakeCount");
            Check(count==(stays?0:1),"origin enrolled only for portable pages");
            Vector2 previous=(Vector2)Read(hand,"WakePoint");
            Vector2 lastFoot=P.Center;
            // Acknowledging an action must not silently move the launch
            // attachment to the operator's feet.
            Vector2 Location(string key)=>(Vector2)Read(w,key);
            Vector2 anchor=page switch{
                4=>P.Center+(Vector2)Read(hand,"HandOffset")-new Vector2(0,4),
                7=>(Location("A")+Location("B"))*.5f-new Vector2(0,56),
                9=>Location("Plane"),
                11=>P.Center+(Vector2)Read(hand,"HandOffset")+new Vector2((float)Read(hand,"Reach")*6,-11),
                12=>Vector2.Lerp(Location("A"),Location("B"),Math.Clamp(Age/(float)Math.Max(1,Get<int>("Count")),0,1))-new Vector2(0,51),
                14=>Location("RoseHead"),
                16=>(Vector2)Read(hand,"SplashFlare"),
                _=>(Vector2)Read(hand,"SplashPoint")
            };
            if(!stays)Check(Vector2.DistanceSquared(anchor,previous)<.0001f,"return origin differs from live socket");
            int hold=page switch{0 or 1=>349,3 or 4 or 10 or 15=>108,_=>65};
            int direct=page switch{0 or 1 or 4 or 12=>-1,3 or 15=>1,_=>0};
            int turns=0,lastDirection=P.direction;
            float shift=0,longest=0,total=0;
            var past=typeof(ShoreHand).GetMethod("WakeAt",state)!;
            var receipt=typeof(ShoreHand).GetMethod("Souvenir",state)!;
            var pocket=typeof(ShoreHand).GetMethod("Pocket",state)!;
            for(int age=1;age<=hold;age++){
                int move=age<=14?direct:age<=36?-direct:0;
                if(page is 0 or 1 && age is >=110 and <=150)move=age<130?1:-1;
                if(page is 0 or 1 && age is >=287 and <=327)move=age<307?-1:1;
                Tick(move);
                Check((bool)Read(hand,"Finished")== (age<326),"post-signature clock "+age);
                if(P.direction!=lastDirection){turns++;lastDirection=P.direction;}
                if(age<40)shift=Math.Max(shift,Vector2.Distance(P.Center,launch));
                total+=Vector2.Distance(P.Center,lastFoot);lastFoot=P.Center;
                count=(int)Read(hand,"WakeCount");
                if(stays||age>57)Check(count==0,"site not carried or wake expired");
                else{
                    Check(count==Math.Min(12,age+1),"bounded receipt history "+age+" count="+count);
                    var old=(Vector2)past.Invoke(hand,new object[]{1});
                    Check(Vector2.DistanceSquared(old,previous)<.0001f,"previous world position was rewritten");
                    var next=(Vector2)Read(hand,"WakePoint");
                    longest=Math.Max(longest,Vector2.Distance(next,previous));
                    previous=next;WakeChecks++;
                    if(age>=45){
                        var above=P.Center-new Vector2(0,59+6*MathF.Sin(age/326f*MathF.PI));
                        Check(Vector2.DistanceSquared(above,next)<.0001f,"arrive at the moving target");
                    }
                }
                if(page==0&&age is >=189 and <=325){
                    var args=new object[]{T.GlobalTimeWrappedHourly};
                    var terminal=(Vector2)receipt.Invoke(hand,args);
                    var socket=(Vector2)pocket.Invoke(hand,args);
                    Check(Vector2.DistanceSquared(terminal,socket)<.0001f,"continuous shoulder docking "+age);
                }
            }
            if(direct!=0)Check(shift>3&&turns>0,"real post-receipt travel and turn");
            Phase="check untouched world record";
            Check(hand.Page<0&&ShoreBook.Done(page)&&JipBytes(log.NetSend).SequenceEqual(before),
                "presentation cannot alter the world record");
            memo+=$" receipt={hold}t move={total:0.0}px switch={turns} wake={WakeChecks} peak={longest:0.00}px";
        }
        void Basin(int first,int last,int depth=2){
            for(int x=first;x<=last;x++){
                for(int y=2;y<2+depth;y++)pool(x,y);
                put(x,2+depth,TileID.Stone);
            }
            for(int y=3;y<2+depth;y++){
                put(first-1,y,TileID.Stone);
                put(last+1,y,TileID.Stone);
            }
        }
        void Jetty(int first,int last,int depth){
            Basin(first,last,depth);
            for(int x=first;x<=last;x++){
                put(x,2,TileID.Platforms);
                var foot=T.tile[(int)(origin.X/16)+x,(int)((origin.Y+21)/16)];
                foot.LiquidAmount=0;
            }
        }
        void Sapling(int x){
            put(x,2,TileID.Grass);
            Furniture(x,0,TileID.Saplings,1,2);
        }
        void Post(int x,int high){
            int tx=(int)(origin.X/16)+x,ty=(int)((origin.Y+21)/16)-2;
            for(int y=high;y<=1;y++){
                // Register every cell with the rollback guard. The flame
                // at the top is wall-mounted, not a floating test pixel.
                put(x,y,y==high?TileID.Torches:TileID.Dirt);
                var cell=T.tile[tx,ty+y];
                if(y!=high)cell.ClearEverything();
                cell.WallType=WallID.Wood;
            }
        }
        void Prepare(){
            switch(page){
                case 0:Basin(2,9);break;
                case 1:Post(0,0);Post(5,-3);Post(10,0);break;
                case 3:
                    Furniture(-3,1,TileID.WorkBenches,2,1);
                    Furniture(6,0,TileID.Furnaces,3,2);break;
                case 4:
                    Furniture(-1,0,TileID.Furnaces,3,2);Basin(11,16);break;
                case 10:
                    // Stand on the pier before the dive. The pool is
                    // already full while the player opens the field notes.
                    Jetty(-7,7,12);
                    break;
                case 15:{
                    put(0,2,TileID.Grass);put(0,1,TileID.Plants);put(5,1,TileID.Torches);
                    var x0=(int)(origin.X/16);var y0=(int)(origin.Y/16);
                    for(int n=12;n<=14;n++)for(int row=-2;row<=1;row++){
                        put(n,row,TileID.Dirt);
                        var tile=T.tile[x0+n,y0+row];tile.ClearEverything();tile.WallType=WallID.Wood;
                    }
                    break;
                }
            }
        }
        public void Start(bool firstOnly=false){
            Phase="field scenery";Prepare();
            Phase="book activation";
            Wait(12);Wire(0);Wait(9);
            Check(hand.Page==page&&Step==0,"normal activation");
            Phase="field controls";
            switch(page){
                case 0:
                    Ring(1);Walk(-6);Face(1);
                    for(int i=0;i<2;i++){
                        while(Age%132 is <65 or >101)Tick();
                        Ring(i==0?2:-1);
                    }
                    break;
                case 1:
                    Ring(1);Walk(5);Ring(2);Walk(10);Ring(-1);break;
                case 2:
                    Ring(1);Walk(8);Check(Step==2,"run-up");
                    for(int i=0;i<21&&P.Center.Y>origin.Y-46;i++)Tick(jump:true);
                    memo="rise="+((origin.Y-P.Center.Y)/16).ToString("0.00");
                    Ring(3);DryLand();Ring(-1);break;
                case 3:
                    Ring(1);Walk(6);Ring(2);Wait(92);Ring(3);Wait(124);Ring(-1);break;
                case 4:
                    Ring(1);Walk(10);memo="heat="+Get<float>("Amount").ToString("0.0");Ring(-1);break;
                case 5:
                    put(0,2,TileID.SnowBlock);Ring(1);
                    for(int j=0;j<3;j++){Walk(6-j);Walk(0);Ring(j==2?-1:j+2);}
                    break;
                case 6:Track();break;
                case 7:
                    Sapling(0);Sapling(10);put(5,2,TileID.Dirt);
                    Ring(1);Walk(10);Ring(2);Walk(5);Ring(-1);break;
                case 8:
                    Ring(1);
                    for(int x=-6;x<=2;x++)put(x,-6,TileID.Stone);
                    Ring(2);Walk(-6);Ring(-1);break;
                case 9:Letters();break;
                case 10:Diving();break;
                case 11:Town();break;
                case 12:
                    Ring(1);Walk(21);Ring(2);Walk(0);Ring(3);Walk(21);
                    memo=$"laps={Get<int>("Count")}/{Age}";Ring(-1);break;
                case 13:Melody();break;
                case 14:RoseKnot();break;
                case 15:{
                    Ring(1);Walk(5);Ring(2);Walk(13);Ring(3);
                    Wait(38);Check(Step==3&&Get<int>("Count")==0,"wall is not a personal shadow");
                    Walk(9);Wait(33);Check(Step==4,"block the torch");
                    memo="shade="+Get<int>("Count")+" span="+(Get<Vector2>("B")-Get<Vector2>("C"))/16;
                    Ring(4);Walk(2);Ring(-1);break;
                }
                case 16:Cross();break;
                case 17:Keep();break;
                case 18:Dials();break;
                case 19:ReturnLetters(firstOnly);break;
            }
        }
    }
}
