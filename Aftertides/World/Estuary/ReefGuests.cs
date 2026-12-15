using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using static System.MathF;
using static Aftertides.EstuaryMap;

namespace Aftertides;

// No journey timer or position-only payout. Every participant performs the
// animal's own action, measured on the host from ordinary player controls.
public abstract partial class EstuaryGuest : EstuaryBody
{
    internal sealed class Rider
    {
        internal readonly Player Person;
        internal Vector2 Last,Pick;
        internal int Hold;
        internal float Deep;
        internal bool First,Finished,Gift;
        internal Rider(Player p){Person=p;Last=p.Center;Deep=Last.Y;}
    }
    readonly List<Rider> crew=new();
    readonly List<byte> picked=new();
    Vector2[] path=Array.Empty<Vector2>();
    int index,lonely,elapsed,hint=-1;
    internal int Beat,Pitch;
    internal Vector2 Delivered;
    internal Point Site=>new((int)NPC.ai[2],(int)NPC.ai[3]);
    internal Vector2 Home=>PointOf(Site,Band);
    internal Vector2 End=>path.Length==0?NPC.Center:path[^1];
    internal int Way=>index;
    internal int Length=>path.Length;
    internal float Breath=>.5f+.5f*Sin(((float)NPC.localAI[1]+NPC.whoAmI*7)*.074f);
    internal float Ward=>DeepReef.Chorus?164:107;
    internal bool Open=>State is 1 or 2 or 3 or 4;
    internal bool Flying=>Open && NPC.velocity.LengthSquared()>.25f;
    internal override float Opacity=>base.Opacity*(State==5?1-EaseFade(Age/38f):1);
    static float EaseFade(float u)=>VFXEasing.EaseInOutQuint(u);
    internal abstract int Invitation { get; }
    internal abstract bool Respond(Player p);
    internal abstract string Help(int stage);
    internal abstract void Interact(Rider r);
    internal abstract void Perform();
    internal virtual bool Ready=>true;
    internal virtual int Prompt(Player p)=>State==1?0:State;
    internal bool HasPearl(Player p)=>p!=null&&picked.Contains((byte)p.whoAmI);
    internal IReadOnlyList<byte> Marked=>picked;
    internal bool Keeps(Vector2 near)
    {
        if(State==5 || Band!=1 && !Open || path.Length==0)return false;
        Vector2 post=Band==2?Home:NPC.Center;
        float radius=Band==0?310:Band==1?94:Ward;
        return Vector2.DistanceSquared(near,post)<radius*radius&&See(near,post);
    }
    internal void Settle(Vector2[] route)
    {
        path=route;index=Band==1?path.Length-1:0;
        NPC.Center=path[index];
        Turn(Band==1?Home.X-End.X:End.X-Home.X);NPC.netUpdate=true;
    }
    public sealed override void SetDefaults()
    {
        Body(24,22);NPC.friendly=true;NPC.dontTakeDamage=true;NPC.lifeMax=5;
        NPC.damage=0;NPC.value=0;NPC.npcSlots=0;NPC.lavaImmune=true;
    }
    public sealed override bool CheckActive()=>false;
    public sealed override bool CanHitPlayer(Player p,ref int cooldownSlot)=>false;
    public sealed override bool CanBeHitByNPC(NPC attacker)=>false;
    public sealed override bool CanHitNPC(NPC target)=>false;
    public sealed override void SendExtraAI(BinaryWriter w)
    {
        w.Write((sbyte)Face);w.Write((byte)index);w.Write((byte)path.Length);
        // Tiny local graph; cardinal directions plus the landmark in NPC.ai.
        for(int i=1;i<path.Length;i++)
        {
            Vector2 d=path[i]-path[i-1];
            w.Write((byte)(d.X>0?0:d.X<0?1:d.Y>0?2:3));
        }
        w.Write((byte)Beat);w.Write((byte)Pitch);w.Write((byte)picked.Count);
        foreach(byte id in picked)w.Write(id);
        if(State==4)
        {
            w.Write((short)(Delivered.X-Home.X));w.Write((short)(Delivered.Y-Home.Y));
        }
    }
    public sealed override void ReceiveExtraAI(BinaryReader r)
    {
        Turn(r.ReadSByte());index=r.ReadByte();int n=r.ReadByte();
        bool valid=n is >=1 and <=MaxNodes && index<n;
        if(path.Length!=n)path=new Vector2[n];
        if(n!=0)path[0]=Home;
        for(int i=1;i<n;i++)
        {
            int key=r.ReadByte();valid&=key<4;
            path[i]=path[i-1]+16*(key switch{0=>Vector2.UnitX,1=>-Vector2.UnitX,2=>Vector2.UnitY,_=>-Vector2.UnitY});
        }
        Beat=r.ReadByte();Pitch=r.ReadByte();int m=r.ReadByte();picked.Clear();
        for(int i=0;i<m;i++){byte id=r.ReadByte();if(id<Main.maxPlayers&&!picked.Contains(id))picked.Add(id);}
        if(State==4)Delivered=Home+new Vector2(r.ReadInt16(),r.ReadInt16());
        if(!valid){path=Array.Empty<Vector2>();index=0;}
    }

    internal bool Near(Player p,Vector2 goal,float reach)=>Awake(p)&&
        Vector2.DistanceSquared(p.Center,goal)<=reach*reach&&DeepReef.ZoneAt(p.Center)==Band&&See(p.Center,goal);
    bool ValidSite()
    {
        if(path.Length==0||!Lives(Site,Band)|| Band==0&&!WindBank(Home,End))return false;
        if(Age%13!=0)return true;
        foreach(var cell in path)if(!Safe(cell,Band))return false;
        return true;
    }
    internal void PickUp(Rider r)
    {
        r.First=true;r.Pick=r.Person.Center;
        byte slot=(byte)r.Person.whoAmI;
        if(!picked.Contains(slot))picked.Add(slot);
        NPC.netUpdate=true;
    }
    internal void BreatheAgain()
    {
        if(!Host)return;
        picked.Clear();
        foreach(var r in crew)if(!r.Finished)r.First=false;
        Change(2);
    }
    internal bool Heard=>crew.Exists(r=>r.Finished);
    internal bool Started=>crew.Exists(r=>r.First);
    internal int HeldBy(Player p)
    {
        foreach(var r in crew)if(r.Person==p)return r.Hold;
        return 0;
    }
    internal int Strongest()
    {
        int max=0;
        foreach(var r in crew)max=Math.Max(max,r.Hold);
        return max;
    }
    void Enter()
    {
        int candidate=-1;
        foreach(var p in Main.ActivePlayers)
        {
            if(!Near(p,NPC.Center,Band==1?76:92)||!Respond(p))continue;
            candidate=p.whoAmI;break;
        }
        if(candidate<0)
        {
            if(State!=0)Change(0);
            return;
        }
        if(State==0){NPC.target=candidate;Change(1);return;}
        if(Age<Invitation)return;
        elapsed=lonely=Beat=Pitch=0;crew.Clear();picked.Clear();
        if(Band==2)index=Math.Min(path.Length-1,1);
        Change(2);
    }
    void Listen()
    {
        // The server never accepts a "catch" claim. A movement discontinuity
        // disqualifies the attempt but not somebody else's turn.
        bool nearby=false;
        for(int i=crew.Count-1;i>=0;i--)
        {
            Rider r=crew[i];var p=r.Person;
            if(Awake(p)&&Main.player[p.whoAmI]==p&&Vector2.DistanceSquared(p.Center,r.Last)<86*86&&
                Vector2.DistanceSquared(p.Center,Home)<640*640)continue;
            if(r.Gift)continue;
            picked.Remove((byte)p.whoAmI);crew.RemoveAt(i);NPC.netUpdate=true;
        }
        foreach(var p in Main.ActivePlayers)
        {
            if(!Awake(p)||Vector2.DistanceSquared(p.Center,Home)>640*640||DeepReef.ZoneAt(p.Center)!=Band)continue;
            nearby=true;
            Rider r=null;
            foreach(var old in crew)if(old.Person==p){r=old;break;}
            if(r==null)
            {
                if(State>=4||!Near(p,NPC.Center,Band==2?132:117))continue;
                r=new(p);crew.Add(r);
            }
            if(!r.Gift&&!r.Finished)Interact(r);
            r.Last=p.Center;
        }
        if(nearby)lonely=0;else lonely++;
        if(lonely>240||++elapsed>2400)Change(5);
    }
    internal void FollowPath(float speed,bool outward)
    {
        int end=outward?path.Length-1:0;
        if(Vector2.DistanceSquared(NPC.Center,path[index])<=.5f)
        {
            if(index==end){NPC.velocity=Vector2.Zero;return;}
            index+=outward?1:-1;
            if(Host)NPC.netUpdate=true;
        }
        if(!Clear(path[index],24,42)){NPC.velocity=Vector2.Zero;Change(5);return;}
        NPC.velocity=Toward(NPC.Center,path[index],speed);Turn(NPC.velocity.X);
        NPC.rotation=Math.Clamp(NPC.velocity.Y*.04f*Face,-.19f,.19f);
    }

    void Pay()
    {
        if(!Host || !Ready || !Heard || !Lives(Site,Band))return;
        foreach(var r in crew)
        {
            var p=r.Person;
            if(!r.Finished||r.Gift||Main.player[p.whoAmI]!=p||!Awake(p))continue;
            foreach(var cell in path)if(!Safe(cell,Band)){Change(5);return;}
            int id=Item.NewItem(NPC.GetSource_Loot(),p.Hitbox,Material(Band),DeepReef.Upwelling?3:2);
            if((uint)id>=Main.maxItems)continue;
            r.Gift=true;picked.Remove((byte)p.whoAmI);NPC.netUpdate=true;
            if(State!=4)
            {
                Delivered=Band==1?p.Center:Band==0?End:Home;
                EstuaryLife.RestHere(Site);Change(4);
            }
        }
    }
    // The optional discovery card replaces local floating text when present.
    static partial void Whistle(EstuaryGuest guest,Player p,int stage,ref bool mounted);
    void HelpLocal()
    {
        if(Main.dedServ||Main.gameMenu||Main.myPlayer>=Main.maxPlayers||State>=4)return;
        var p=Main.LocalPlayer;
        if(!Near(p,NPC.Center,259)&&!Near(p,Home,224))return;
        int stage=Prompt(p);
        bool mounted=false;
        Whistle(this,p,stage,ref mounted);
        if(mounted||hint==stage)return;
        hint=stage;
        string text=Help(stage);
        if(text.Length>0)CombatText.NewText(NPC.Hitbox,EstuaryLight.Palette(Kind).Core,text);
    }
    public sealed override void AI()
    {
        Tick();NPC.localAI[1]++;NPC.timeLeft=450;
        if(State==5)
        {
            NPC.velocity=Vector2.Zero;if(Age>38)Withdraw();return;
        }
        if(path.Length==0){NPC.velocity=Vector2.Zero;if(Host)Withdraw();return;}
        // A local guest may be one packet behind the host's departure.
        // Stop breath, prompts, calls and the catch while waiting for it.
        if(!Host&&!EstuaryLife.SafeTime){NPC.velocity=Vector2.Zero;return;}
        if(Host)
        {
            if(!Clear(NPC.Center,NPC.width,NPC.height)){NPC.velocity=Vector2.Zero;Withdraw();return;}
            if(!EstuaryLife.SafeTime||!ValidSite()){NPC.velocity=Vector2.Zero;Change(5);return;}
            if(Age%30==29)
            {
                bool player=false;
                foreach(var other in Main.ActivePlayers)
                    if(Awake(other)&&Vector2.DistanceSquared(other.Center,Home)<1024*1024){player=true;break;}
                if(!player){Change(5);return;}
            }
        }
        if(State<2)
        {
            NPC.velocity=Vector2.Zero;
            if(Host)Enter();
        }
        else
        {
            if(Host)Listen();
            NPC.velocity=Vector2.Zero;
            if(State!=5)
            {
                Perform();
                if(Host && State!=5)
                {
                    Pay();
                    if(State==4 && (Age>260 || Age>104&&crew.TrueForAll(r=>r.Gift)))Change(5);
                }
            }
        }
        if(Band==1&&State<5&&(int)NPC.localAI[1]%29==0)
            foreach(var p in Main.ActivePlayers)
                if((Host||p.whoAmI==Main.myPlayer)&&HeadWet(p)&&Near(p,NPC.Center,72))
                    p.breath=Math.Min(p.breathMax,p.breath+9);
        if(!Main.dedServ)
        {
            Lighting.AddLight(NPC.Center,EstuaryLight.Palette(Kind).Body.ToVector3()*(.39f+.21f*Breath));
            if(Band==2&&Open)Lighting.AddLight(Home,new Vector3(.65f,.57f,.28f));
            if(State!=NPC.localAI[0] && State is 2 or 3 or 4 && Age<=6)
                SoundEngine.PlaySound(Soundboard.Touch((Band+(State==4?1:0))%4),NPC.Center);
            HelpLocal();
        }
        NPC.localAI[0]=State;
    }
}

public sealed class SpindleGlider : EstuaryGuest
{
    internal override int Band=>0;
    internal override Fauna Kind=>Fauna.Glider;
    internal override int Phase=>State switch {1=>1,2 when Age<=8=>1,2 or 3=>2,4=>3,_=>0};
    internal override int Invitation=>12;
    internal override bool Respond(Player p)=>Still(p);
    internal EstuaryCatch Catch=>new("Windstitch",Tuft,.17f*Sin(.23f*Age),.78f,Opacity,1);
    internal Vector2 Serve=>Home-Vector2.UnitY*39;
    internal Vector2 Return=>End-Vector2.UnitY*(End==Home?22:32);
    internal Vector2 Tuft
    {
        get
        {
            if(State==2)return Serve+new Vector2(4*Sin(.092f*Age),-2*Breath);
            float u=VFXEasing.EaseInOutQuint(Age/16f);
            return Vector2.Lerp(Serve,Return,u)-Vector2.UnitY*(Sin(MathF.PI*u)*15+2*Breath);
        }
    }
    internal override void Interact(Rider r)
    {
        Player p=r.Person;float dy=p.Center.Y-r.Last.Y;
        if((State==2||State==3&&Age<10) && !r.First && dy<-.2f && p.Center.Y<Home.Y-19 && Near(p,Serve,24))
            PickUp(r);
        else if(State is 3 or 4 && r.First && (Age>=12||State==4) && dy>.2f &&
            p.Center.Y<End.Y-11 && Near(p,Tuft,24))r.Finished=true;
    }
    internal override void Perform()
    {
        if(Host && State==2 && Started)Change(3);
        if(Host && State==3 && Age>155)BreatheAgain();
        Vector2 aim=State==4?End:Tuft-Vector2.UnitY*10;
        Vector2 step=Toward(NPC.Center,aim,State==3?5.05f:3.84f);
        if(Pass(NPC.Center,NPC.Center+step,NPC.width,NPC.height))NPC.velocity=step;
        Turn(State==2?End.X-Home.X:Home.X-End.X);
        NPC.rotation=Math.Clamp(NPC.velocity.Y*Face*.037f,-.18f,.18f);
    }
    internal override string Help(int n)=>n switch {
        0=>Atlas.L("稍停，等它展翼","Pause for the wings to open"),
        2=>Atlas.L("跳起顶绒，落下再接","Jump into the tuft. Catch it as you fall"),
        3=>End.X>Home.X?Atlas.L("向右落接","Catch it on the right"):
            End.X<Home.X?Atlas.L("向左落接","Catch it on the left"):Atlas.L("下落接绒","Catch it on the way down"),_=>""};
    internal override void DrawBody(SpriteBatch b,Vector2 cam,Color tint)
    {
        Vector2 pos=NPC.Center-cam;
        if(State is 0 or 1)pos.Y-=Breath*1.7f;
        if(State is 2 or 3)pos.X+=Face*11;
        DrawCel(b,Name,16,Slice,pos,tint*Opacity,Face,NPC.rotation);
        if(State is 2 or 3)
            Catch.Base(b,cam);
    }
}

public sealed class Airlung : EstuaryGuest
{
    internal override int Band=>1;
    internal override Fauna Kind=>Fauna.Snail;
    internal override int Phase=>State switch {1=>1,2 or 3=>Beat<19?1:Beat<65?2:3,4=>3,_=>Breath>.81f?1:0};
    internal override int Invitation=>8;
    internal override bool Respond(Player p)=>HeadWet(p);
    internal EstuaryCatch Catch
    {
        get
        {
            float u=VFXEasing.EaseOutExpo(Beat/16f)*(1-VFXEasing.EaseInOutQuint((Beat-84)/12f));
            return new("BreathVesicle",Bubble,.14f*Sin(.12f*Beat),.77f,Opacity*u,-1);
        }
    }
    // The next swimmer still sees a catchable pearl. A swimmer already
    // carrying one sees the bubbles left by the free pearl instead.
    internal bool ShowFree=>State is 2 or 3 &&
        (Main.dedServ||Main.myPlayer>=Main.maxPlayers||!HasPearl(Main.LocalPlayer));
    // Client observation only. No additional network field and no mechanics
    // based on rendering: a late observer sees the pearl already at the hip.
    bool inHand;
    uint acquired;
    Vector2 atIntake;
    internal int IntakeAge=>inHand?(int)Math.Min(10u,unchecked(Main.GameUpdateCount-acquired)):10;
    void Intake()
    {
        if(Main.myPlayer>=Main.maxPlayers)return;
        var p=Main.LocalPlayer;
        bool current=Awake(p)&&HasPearl(p);
        if(current&&!inHand)
        {
            atIntake=Bubble-p.Center;
            acquired=unchecked(Main.GameUpdateCount-(atIntake.LengthSquared()>31*31?10u:0u));
        }
        inHand=current;
    }
    internal EstuaryCatch Carried(Player p)
    {
        float u=p==Main.LocalPlayer?VFXEasing.EaseInOutQuint(IntakeAge/10f):1;
        return new("BreathVesicle",AirPocket(p),.19f*Sin(.09f*Beat)+.29f*Sin(PI*u),.77f-.16f*u,Opacity,-1);
    }
    internal Vector2 Bubble
    {
        get
        {
            // A pulse is confined to the open column above this animal.
            // A hanging arch or a new block changes the next pulse in place.
            float ceiling=0;
            for(int i=7;i<=63;i+=7)
            {
                var cell=End-Vector2.UnitY*i;
                if(cell.Y<Home.Y+32||!Clear(cell,14,14,true))break;
                ceiling=i;
            }
            float scale=.27f+.73f*VFXEasing.EaseInOutQuint(Beat/73f);
            return End+new Vector2(Sin(Beat*.09f)*4,-ceiling*scale);
        }
    }
    internal override void Interact(Rider r)
    {
        Player p=r.Person;var point=p.Center;
        if(!r.First)
        {
            if(State==4||!Near(p,NPC.Center,105)||!HeadWet(p))return;
            if(point.Y>Bubble.Y+12)r.Deep=Max(r.Deep,point.Y);
            if(r.Deep-point.Y>=18 && point.Y<r.Last.Y-.12f && point.Y<Bubble.Y+12 &&
                Near(p,Bubble,23) && Beat>=5 && Beat<87)PickUp(r);
        }
        else
        {
            bool fromWater=Wet(r.Last-new Vector2(0,p.height*.5f-6))||Wet(r.Last)||Wet(p.Bottom);
            if(fromWater&&!HeadWet(p)&&point.Y<=r.Pick.Y-20)r.Finished=true;
        }
    }
    internal override void Perform()
    {
        Beat=(Beat+1)%96;
        if(Host&&State==2&&Started)Change(3);
        if(Host&&State==3&&!Started)Change(2);
    }
    internal override int Prompt(Player p)=>State<2?0:HasPearl(p)?3:2;
    internal override string Help(int n)=>n switch {
        0=>Atlas.L("潜到螺边，借一口气","Dive close for a breath"),
        2=>Atlas.L("从珠下方往上游","Swim up through the pearl"),
        3=>Atlas.L("带珠换气，水面任选","Carry it to any open surface"),_=>""};
    internal override void DrawBody(SpriteBatch b,Vector2 cam,Color tint)
    {
        DrawCel(b,Name,16,Slice,NPC.Center-cam+new Vector2(0,2-4*Breath),tint*Opacity,Face,NPC.rotation);
        if(State is not (2 or 3 or 4))return;
        Intake();
        if(ShowFree)Catch.Base(b,cam);
        foreach(byte slot in Marked)
        {
            var p=Main.player[slot];
            if(Awake(p))Carried(p).Base(b,cam);
        }
    }
    internal Vector2 AirPocket(Player p)
    {
        // Pin to the outer hip, not to p.direction. Turning while swimming
        // must not teleport the carried pearl 34 pixels across the face.
        float side=End.X<Home.X?-1:1;
        Vector2 hip=new(side*(19+2*Breath),4-4*Breath);
        if(p!=Main.LocalPlayer||IntakeAge>=10)return p.Center+hip;
        float u=IntakeAge/10f,arc=u*u*(3-2*u);
        return p.Center+Vector2.Lerp(atIntake,hip,arc)+new Vector2(2*side,5)*Sin(MathF.PI*arc);
    }
}

public sealed class LamplitPolyp : EstuaryGuest
{
    internal override int Band=>2;
    internal override Fauna Kind=>Fauna.Polyp;
    internal override int Frames=>8;
    internal override int Phase=>Open?1:0;
    internal override int Invitation=>12;
    internal override bool Respond(Player p)=>true;
    internal override bool Ready=>State==4||State==3&&Way==0&&Vector2.DistanceSquared(Home,NPC.Center)<1;
    internal bool Listening=>State==2&&Vector2.DistanceSquared(End,NPC.Center)<1;
    internal const int Yellow=24,LastNote=59;
    int localPitch;
    internal int ListeningTicks {get;private set;}
    // On the host transition is decided by each rider's own held duration.
    // A second musician must not make the local player's petals open early.
    internal int Audible=>Main.dedServ||Main.myPlayer>=Main.maxPlayers?Pitch:
        Host?HeldBy(Main.LocalPlayer):localPitch;
    internal bool InTune=>Audible is >=Yellow and <=LastNote;
    internal bool Facing(Player p)=>Abs(Home.X-p.Center.X)<12 || Sign(Home.X-p.Center.X)==p.direction;
    internal override void Interact(Rider r)
    {
        if(!(Listening||State==3&&Age<24))return;
        var p=r.Person;
        if(!Near(p,End,93) || !Facing(p)){r.Hold=0;return;}
        if(p.controlDown)r.Hold=Math.Min(r.Hold+1,90);
        else
        {
            if(r.Hold is >=Yellow and <=LastNote){r.Finished=true;PickUp(r);}
            r.Hold=0;
        }
    }
    internal override void Perform()
    {
        if(Host && State==2 && Heard)Change(3);
        if(State==2)
        {
            FollowPath(3.71f,true);
            if(!Listening){localPitch=ListeningTicks=0;return;}
            ListeningTicks=Math.Min(60,ListeningTicks+1);
            Turn(Home.X-End.X);
            int old=Pitch;
            if(Host)Pitch=Strongest();
            else
            {
                localPitch=!Main.dedServ&&Main.myPlayer<Main.maxPlayers&&Near(Main.LocalPlayer,End,93)&&
                    Facing(Main.LocalPlayer)&&Main.LocalPlayer.controlDown ? Math.Min(90,localPitch+1) : 0;
            }
            if(Host&&Pitch!=old&&(Pitch==0||Pitch==1||Pitch==Yellow||Pitch==LastNote+1||Pitch%11==0))NPC.netUpdate=true;
        }
        else if(State==3)
        {
            localPitch=Pitch=ListeningTicks=0;FollowPath(4.32f,false);
        }
    }
    internal override int Prompt(Player p)=>State!=2?State==1?0:State:
        !Listening||!Near(p,End,93)?2:!Facing(p)?6:InTune?7:Audible>LastNote?8:9;
    internal override string Help(int n)=>n switch {
        0=>Atlas.L("靠近花心，唤醒游灯","Wake the lantern fry"),
        2=>Atlas.L("去游灯停下的地方","Find its listening perch"),
        6=>Home.X<End.X?Atlas.L("面向左边的母灯，按住下键","Face left, hold Down"):Atlas.L("面向右边的母灯，按住下键","Face right, hold Down"),
        9=>Atlas.L("按住下键，等金瓣张开","Hold Down until the gold petals open"),
        7=>Atlas.L("松开下键，应灯","Release Down now"),
        8=>Atlas.L("音太高，松开重试","Too high. Release, then try again"),
        3=>Atlas.L("听，母灯答应了","Hear her answer"),_=>""};
    internal bool FryVisible=>State is 2 or 3 || State==4 && Age<30;
    internal EstuaryCatch Fry
    {
        get
        {
            float size=State==2?.34f+.66f*VFXEasing.EaseOutBack(Age/21f)
                :State==4?1-VFXEasing.EaseInOutQuint(Age/30f):1;
            int pose=(((int)NPC.localAI[1]/14)&1)*4+(int)NPC.frameCounter;
            return new("LanternFry",NPC.Center+new Vector2(0,-1-4*Breath),NPC.rotation,size,Opacity,Face,8,pose);
        }
    }
    internal override void DrawBody(SpriteBatch b,Vector2 cam,Color tint)
    {
        Vector2 c=Home-cam;
        DrawCel(b,Name,8,Slice,c+new Vector2(0,Phase==0?1:0),tint*Opacity,-1,0);
        if(FryVisible)Fry.Base(b,cam);
    }
}
