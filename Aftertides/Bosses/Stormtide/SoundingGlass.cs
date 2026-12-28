using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;

namespace Aftertides;

// 11 • A vertical sea. Cover the reflected eye with a real player's feet
// at the instant the shell closes. Every pool is a finite, visible body.
// No world writes, arena rails, grappling restrictions or flight overrides.
internal sealed partial class SoundingGlass : StormFight
{
    const int Spectrum=5, Eclipse=6;
    const int Mirror=1, Plunge=2, Volley=3, Cistern=4;
    const int Reveal=9, Rebound=14;
    int Blink=>88-3*Phase-Mode*2;
    int Launch=>(echo>0?48:63)-Phase*4-Mode;
    int Lock=>Launch-(25-Phase*2);
    int Shot=>50-Phase*3;
    int Interval=>24-Phase*2;
    int Rank=>3+Phase;
    int Spokes=>7+Mode+Phase;
    int Corners=>4+Phase;
    int Banks=>3+Phase;
    int BankStep=>24-Phase*3;
    Vector2 casting;
    protected override int AfterChase()=>Form!=0 ? Mirror : Act switch {Mirror=>Plunge,Plunge=>Volley,Volley=>Cistern,_=>Mirror};
    int Torrent=>53-4*Phase;
    int Spacing=>146+Phase*5;
    int Centre=>Phase==0?0:1;
    internal static readonly Color Ice=new(80,247,231);
    internal static readonly Color Lilac=new(199,151,252);
    static readonly string[] Glassware={"DeepIris","Facet",
        "Nacre","Stalactite","Wellhead","Plumb","Clap","Return","Fissure","Prism","Drift","Rupture"};
    protected override string[] Materials=>Glassware;
    int markSide,echo,span,won,cycle,cross;
    bool floor;
    Vector2 still,light,lure;
    int lastJet=-100;
    // A rank may contain three sources. Keep one contact transient and
    // one camera kick per beat, regardless of simultaneous projectiles.
    internal void Discharge(Vector2 at,Vector2 axis)
    {
        if(Age-lastJet<11)return;
        lastJet=Age;
        StormStage.Play("Stormtide/Pneuma",at,Act==Mirror?.47f:.68f);
        if(Glass.Flash>.65f)AbyssalCinema.Punch(at,axis,1.59f,6,721);
    }
    // Idle articulation does not need a render frame to advance.
    float gape=1,pitch,bias,flutter,squint;
    Vector2 sight;
    internal Vector2 Reflection=>still;
    internal int Witness=>won;
    internal override float Radius=>44;
    internal SoundingGlass(TideLord lord):base(lord) {}
    protected override int Opening()=>Mirror;
    protected override int Reprise()=>Phase==1?Spectrum:Eclipse;
    protected override void Reset()
    {
        Release();
        markSide=echo=span=won=cycle=cross=0;
        still=light=lure=C;
        casting=default;
        lastJet=-100;
        floor=false;
        gape=1;
        pitch=bias=flutter=squint=0;
        sight=Vector2.Zero;
    }
    protected override void Entry()
    {
        Look();
        GlideAt(X(FarSide*232,-168+12*Sin(Gait)),38,.18f);
        if(Time==-36)StormStage.Play("Stormtide/Lacuna",C,.81f);
    }
    protected override void Start()
    {
        Release();
        if(Act!=Plunge)echo=0;
        if(Act==Mirror) { ++cycle; won=0; }
        cross=Running ? RunTo : FarSide;
        markSide=Running?RunTo:(cycle+Phase)%2==1?-Hand:Hand;
        Face=Hand;
        span=0;
        Aim=UnitVector(D);
    }
    protected override void Conduct()
    {
        switch(Act) {
            case Spectrum: case Eclipse: Refraction();break;
            case Ford: CrossWells();break;
            case Strait: PartingGaze();break;
            case Mirror: Extinguish();break;
            case Plunge: SoundBed();break;
            case Volley: Filtration();break;
            case Cistern: Invert();break;
        }
    }
    // Upturned wells can also form in open air. A floating player's
    // reflection is close enough to cover without falling a screen.
    internal static Vector2 Surface(Vector2 sight)
    {
        float y=StormMath.FloorAt(sight.X,sight.Y,28,112);
        return new(sight.X,float.IsFinite(y)?y-5:sight.Y+31);
    }
    void Extinguish()
    {
        int t=Time-Blink;
        if(Time<Reveal) {
            GlideAt(X(FarSide*216,Form==2?-96:-176),41,.29f);
            return;
        }
        if(Time==Reveal) {
            int dx=Spacing;
            var basePoint=Target.Bottom;
            // When pursuing a runner, move the pair with them at release,
            // but never change the chosen well after the pupil appears.
            if(Sailing)basePoint.X+=Math.Clamp(Course.X*16,-237,237);
            still=Surface(basePoint+X(markSide*dx,0));
            var other=Surface(basePoint-X(markSide*dx,0));
            Commit(basePoint);
            Underwell.Raise(Lord,still,-t,0,Phase);
            Underwell.Raise(Lord,other,-t+5,1,Phase);
            StormStage.Play("Stormtide/Sink",still,.77f);
            Sync();
        }
        if(t<0) {
            // Drift across the chosen reflection in the second act. The
            // final act guards the opposite, low bank instead.
            float reach=Form switch {1=>-251+442*Ease(Reveal,Blink-12),2=>-267,_=>-98};
            var middle=Mark+X(reach*markSide,Form==2?-114:Form==1?-249:-196);
            if(Sailing || Distance>514)GlideAt(X(FarSide*255,-188-25*Ease(Blink-25,Blink-9)),45,.26f);
            else Glide(middle+X(0,-26*Ease(Blink-25,Blink-9)),26,.27f);
            if(t==-27) {
                // The late third rim pressures both stationary and
                // straight-line flight. It never hides the teal reflection.
                var basePoint=Sailing || Running?Estimate(35,714,.67f)+X(0,20):Mark;
                if(Abs(Abs(basePoint.X-Mark.X)-Spacing)<100)basePoint=Mark;
                // If the player is already committed to a run, the late
                // well may be in open sky. Keep enough room on both sides.
                Underwell.Raise(Lord,Surface(basePoint),33,1,Phase);
                // Outer banks only. Keep the central walk to the real
                // reflection open, including simultaneous players.
                for(int s=-1;s<=1;s+=2) {
                    var rim=basePoint+X(s*(346+Phase*8),-25);
                    if(Abs(rim.X-still.X)<124 || Abs(Abs(rim.X-Mark.X)-Spacing)<96)continue;
                    float roof=StormMath.ClipLength(rim,-Vector2.UnitY,210);
                    if(roof>=68) Underwell.Raise(Lord,rim-X(0,roof-5),37,2,Phase);
                }
                StormStage.Play("Stormtide/Tighten",C,.75f);
            }
            Prime(Ease(Blink-38,Blink-7));
            return;
        }
        if(t==0) {
            Brake(.21f);
            if(Host) {
                foreach(var p in Main.ActivePlayers) {
                    if(p.dead || p.ghost || p.whoAmI>=Main.maxPlayers)continue;
                    var foot=p.Bottom-still;
                    if(Abs(foot.X)>(Phase==2?34:39) || foot.Y>13 || foot.Y< -47)continue;
                    won=p.whoAmI+1;
                    Countered=true;
                    foreach(var q in Main.ActiveProjectiles)
                        if(q.ModProjectile is Underwell pool && pool.Belongs(Lord))pool.Seal();
                    light=still;
                    break;
                }
                Sync();
            }
            StormStage.Play("Stormtide/Latch",C,.93f);
        }
        if(won!=0) {
            Brake(.87f);
            if(t==Rebound) {
                Speed=UnitVector(C-still)*6.4f;
                StormStage.Hit("Stormtide/Fissure","Stormtide/Breakglass",C,Speed,1.18f,3.86f);
            }
            if(t>=Rebound && t<Rebound+53)Open(1.63f);
            if(t>=Rebound+58)Begin(AfterMirror);
        } else {
            // There is always a way out between the shafts. Missing the
            // reflection forces a second dodge, not guaranteed damage.
            if(t<19) {
                Brake(.72f);
                if(t==5) {
                    casting=Course;
                    Commit(Estimate(16,354,.67f));
                }
                if(t>=5) DriftWith(casting*.83f,.43f);
                if(t>5) {
                    Aim=UnitVector(Mark-C);
                    Prime(Ease(Blink+6,Blink+18));
                }
            } else if(t==19) {
                // Move the gap a spoke inward in later phases. Simply
                // adding two shots closed the ascending route between wells.
                Salvo(Pupil,Aim,7+2*Centre,.89f,13.1f,markSide>0?2+Centre:6+Centre,true);
                Speed=-7*Aim;
            } else {
                GlideAt(X((Sailing?FarSide:cross)*240,-143),42,.24f);
                if(t>=46)Begin(AfterMirror);
            }
        }
    }
    void Salvo(Vector2 from,Vector2 axis,int count,float arc,float pace,int skip,bool heavy)
    {
        StormStage.Hit("Stormtide/Prism",heavy?"Stormtide/Belch":"Stormtide/Spindle",from,axis,
            heavy?1.1f:.73f,heavy?2.52f:1.27f,.78f);
        for(int j=0;j<count;j++) {
            if(j+1==skip)continue;
            float f=j*2f/(count-1)-1;
            float yaw=arc*f;
            if(Act==Mirror && Phase>0) {
                int edge=j+1-skip;
                yaw+=Math.Sign(edge)*(.086f+.012f*Phase)/(edge*edge);
            }
            Vector2 aim=axis.RotatedBy(yaw);
            var velocity=LaunchVelocity(aim*(pace+Mode*.67f+Phase*.64f-Abs(f)*1.08f),
                X(casting.X*.86f,casting.Y*.56f),30);
            StormRound.Fire(Lord,heavy?StormAmmo.Shard:StormAmmo.Pearl,
                from+aim*8,velocity,heavy?9:7,92,heavy?1.25f:1.06f);
        }
    }
    void SoundBed()
    {
        int t=Time-Launch;
        if(Time<Lock) {
            var offset=X((Sailing?FarSide:Running?RunTo:echo==0?-Hand:Hand)*(246+WakeVelocity*123),-215-24*Sin(Gait));
            GlideAt(offset,46,.28f);
            if(Time==6)StormStage.Play("Stormtide/Glisten",Pupil,.83f);
        } else if(t<0) {
            if(Time==Lock) {
                casting=Course;
                var pick=Estimate(Sailing || Running?Launch-Lock+12:15,768,.74f);
                float y=StormMath.FloorAt(pick.X,pick.Y,32,139);
                floor=float.IsFinite(y);
                Commit(floor?X(pick.X,y-49):pick);
                StormStage.Play("Stormtide/Creak",C);
                Sync();
            }
            DriftWith(casting*.79f,.61f);
            Aim=UnitVector(Mark-C);
            Prime(Ease(Lock,Launch-4));
        } else {
            if(t==0) {
                Seat=C;
                span=Math.Clamp((int)Round(Vector2.Distance(Seat,Mark)/(22+2*Phase+Mode)),10,26);
                StormStage.Play("Stormtide/Drop",C,.91f);
                if(Glass.Flash>.65f)AbyssalCinema.Punch(C,Aim,1.23f,6,848);
                Sync();
            }
            if(t<span) {
                float u=(t+1f)/span;
                float h=u*(.48f+.52f*u);
                var to=Mix(Seat,Mark,h);
                // The lip falls last. The attack is aimed once, then moves
                // on the same arc as the closing eye and its wings.
                to.Y-=38*4*h*(1-h);
                Speed=to-C;
                Arm();
            } else {
                int post=t-span;
                if(post==0) {
                    var loc=floor?Mark+X(0,46):Mark;
                    StormStage.Hit(floor?"Stormtide/Clap":"Stormtide/Rupture","Stormtide/Ingot",loc,
                        floor?Vector2.UnitY:Aim,1.16f,4.14f);
                    int n=Corners;
                    for(int side=-1;side<=1;side+=2) for(int j=0;j<n;j++) {
                        float k=j/(float)(n-1);
                        var v=X(side*(3.2f+k*11.6f),-14.65f+10.25f*k);
                        if(!floor)v=LaunchVelocity(v,casting*.44f);
                        StormRound.Fire(Lord,StormAmmo.Pearl,loc+X(0,-7),v,8,92,1.08f,.32f,1);
                    }
                    Speed=X(Aim.X*5,-10.6f);
                    Sync();
                }
                if(post<4)Arm();
                if(post>6 && Distance>430)GlideAt(X(FarSide*189,-134),41,.21f);
                else Brake(.91f);
                if(Phase>0 && echo==0 && post>=17) {
                    ++echo;
                    Begin(Plunge);
                } else {
                    if(post>7)Open(1.21f);
                    if(post>=31)Begin(Form==0?Volley:Reprise());
                }
            }
        }
    }
    void Filtration()
    {
        int t=Time-Shot;
        int target=Math.Clamp((t+Interval-1)/Interval,0,Rank-1);
        int side=((target+cycle)%2==0?1:-1)*cross;
        int wind=t-target*Interval;
        if(t<-15) {
            GlideAt(X((Sailing?FarSide:cross)*326,-123),43,.24f);
            if(Time==6)StormStage.Play("Stormtide/Lacuna",Pupil,.72f);
        } else if(wind<0) {
            if(wind< -14)GlideAt(X((Sailing?FarSide:cross)*326,-132),43,.23f);
            else DriftWith(casting,.48f);
            if(wind==-14) {
                casting=Course;
                Commit(Estimate(Sailing?17:12,411,.83f));
                StormStage.Play("Stormtide/Pincer",Tip(side),.64f);
            }
            if(wind>=-14)Prime(Ratio(-14,-2,wind));
        } else if(wind==0) {
            var from=Tip(side);
            bool slam=target+1==Rank;
            Aim=UnitVector(Mark-from);
            int count=Spokes+(slam?2:0);
            int gap=side<0?count/2-1:count/2+2;
            Salvo(from,Aim,count,slam?1.29f:1.04f,slam?14.6f:12.7f,gap,slam);
            Speed=casting-Aim*6.6f;
            Sync();
        } else {
            if(Distance>488 || Sailing)GlideAt(X(FarSide*211,-137),41,.22f);
            else Brake(.86f);
            if(wind>=23)Begin(Form==0?Cistern:Reprise());
        }
    }
    // A diving target stops at the platform before the predicted
    // intercept. Do the same at the selected column's X and commit
    // once. No correction after the rim is visible, even on a drop.
    Vector2 InterceptShelf(Vector2 aim)
    {
        float down=aim.Y-P.Y;
        if(down<=0)return aim;
        float feet=Target.height*.5f;
        float room=StormMath.ClipLength(X(aim.X,P.Y),Vector2.UnitY,down+feet);
        if(room<down+feet)aim.Y=P.Y+Max(0,room-feet);
        return aim;
    }
    void Invert()
    {
        int t=Time-Torrent;
        int step=BankStep;
        int groups=Banks;
        int delay=Torrent-12;
        if(t < -delay) {
            GlideAt(X(FarSide*251,-151),40,.19f);
            return;
        }
        int elapsed=t+delay;
        if(elapsed%step==0 && elapsed/step<groups) {
            int row=elapsed/step;
            bool fall=(row&1)==0;
            int lean=Sailing?FarSide:Running?RunTo:Side;
            var core=InterceptShelf(Estimate(Running||Sailing?delay+5:14,904,.54f));
            if(row==0)cross=lean;
            Commit(core);
            lure=core;
            StormStage.Play("Stormtide/Sink",core,.63f);
            // Alternating ranks leave one extra-wide lane. Their
            // width comes from actual sources with the same lead time.
            int count=Phase==2?3:2;
            int open=(row%2==0?-cross:cross);
            for(int j=-count;j<=count;j++) {
                if(j==open)continue;
                // The two outside ports vent AWAY from the opening.
                // Moving farther out is risky, crossing one lane to the
                // original gap remains viable. No new shots on arrival.
                bool vent=Phase>0 && Abs(j)==2 &&
                    (row==0 || row==groups-1 || Phase==2 && row==1);
                int side=vent?Math.Sign(j):0;
                var at=InterceptShelf(core+X(j*(Phase==2?162:182),0));
                if(fall) {
                    float top=StormMath.ClipLength(at,-Vector2.UnitY,239);
                    if(top<62)continue;
                    Underwell.Raise(Lord,at-X(0,top-6),delay,2,Phase,side);
                } else Underwell.Raise(Lord,Surface(at+X(0,20)),delay,1,Phase,side);
            }
            Sync();
        }
        GlideAt(X(244*(Sailing?FarSide:cross),-137-57*Cos(elapsed*PI/step)),44,.24f);
        Prime(Gate(12,Torrent-6,Torrent+(groups-1)*step,Torrent+groups*step));
        if(t>=(groups-1)*step+43)Begin(Phase==0?Mirror:Reprise());
    }

    protected override void Write(BinaryWriter w)
    {
        w.Write(casting.X);w.Write(casting.Y);
        w.Write((sbyte)markSide);w.Write((byte)echo);w.Write((byte)span);w.Write((ushort)won);
        w.Write(cycle);w.Write((sbyte)cross);w.Write(floor);
        w.Write(still.X);w.Write(still.Y);
        w.Write(light.X);w.Write(light.Y);w.Write(lure.X);w.Write(lure.Y);
        w.Write(gape);w.Write(pitch);w.Write(bias);w.Write(flutter);w.Write(squint);
        w.Write(sight.X);w.Write(sight.Y);
    }
    protected override void Read(BinaryReader r)
    {
        casting=new(r.ReadSingle(),r.ReadSingle());
        markSide=r.ReadSByte();echo=r.ReadByte();span=r.ReadByte();won=r.ReadUInt16();
        cycle=r.ReadInt32();cross=r.ReadSByte();floor=r.ReadBoolean();
        still=new(r.ReadSingle(),r.ReadSingle());
        light=new(r.ReadSingle(),r.ReadSingle());lure=new(r.ReadSingle(),r.ReadSingle());
        gape=r.ReadSingle();pitch=r.ReadSingle();bias=r.ReadSingle();flutter=r.ReadSingle();squint=r.ReadSingle();
        sight=new(r.ReadSingle(),r.ReadSingle());
    }
}
