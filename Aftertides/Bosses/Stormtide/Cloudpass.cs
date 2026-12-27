using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;

namespace Aftertides;

// 10. Water carries a city into the sky. A pass just above the lit house
// vents the wake and lets the tail settle. There is no forced movement,
// teleport, stamina tax or arena tile. A distant player can dodge normally.
internal sealed partial class Cloudpass : StormFight
{
    const int Passage=1, Sound=2, Blow=3, Squall=4;
    int Sail=>Phase==0?69:59;
    int Beat=>Phase==0?71:61;
    int Fire=>Phase==0?67:58;
    int Rain=>Phase==0?57:49;
    const int Hoist=25;
    static readonly string[] Water={"Thermal","Swell","Needlefish","Keel","Fluke","Undertow","Intake","Spout","Brume","Breaker","Sluice","Vapour"};
    protected override string[] Materials=>Water;
    internal static readonly Color Sky=new(64,181,255);
    internal static readonly Color Foam=new(170,252,249);
    internal static readonly Color Lantern=new(255,197,91);
    float jaw,fin,bend,rudder,turn,heel,wind,roll;
    int bearing,span,gust,rider,salvo,bank,skipper;
    Vector2 end,launch;
    bool shore,skyRain;
    float driftAtLock;
    internal override float Radius=>38;
    internal Cloudpass(TideLord owner):base(owner) {}
    internal int Passenger=>rider;
    internal Vector2 Lee=>Window;
    internal Vector2 Strike=>Blade;
    protected override int Opening()=>Passage;
    protected override void Reset()
    {
        Release();
        bearing=Face;
        jaw=fin=bend=rudder=turn=heel=wind=roll=0;
        gust=rider=span=salvo=bank=skipper=0;
        end=launch=C;
        skyRain=false;
        driftAtLock=0;
        shore=false;
    }
    protected override void Entry()
    {
        bearing=Face=Side;
        Swim(P+Local(-386,-143+11*Sin(Gait)),26);
        if(Time==-33)StormStage.Play("Stormtide/Fathom",C,.86f);
    }
    protected override void Start()
    {
        Release();
        skipper=Running?RunTo:0;
        // Swim out behind the player, keeping the stern towards them for
        // the sounding. All changes of aspect happen in the wind-up.
        bearing=Act==Sound?-Hand:Hand;
        bank=bearing==Face?0:1;
        span=0;
        rider=gust=0;
        wind=0;
        if(Act!=Blow)salvo=0;
    }
    void Swim(Vector2 dest,float cap,float tracking=.184f)
    {
        Glide(dest,cap,tracking,.15f);
        Tilt+=(Math.Clamp(Speed.Y*.012f+Speed.X*Face*.003f,-.34f,.26f)-Tilt)*.16f;
    }
    // Recover only after the strike. A player who rode the updraft
    // should be able to reach the whale during its exposed frames.
    void Coast(float drag)
    {
        var distance=C-P;
        if(distance.LengthSquared()<437*437){ Brake(drag);return; }
        Swim(P+UnitVector(distance)*270,24,.22f);
    }
    protected override void Conduct()
    {
        if(Time==10 && bank!=0) {
            Face=bearing;
            Sync();
        }
        switch(Act) {
            case Passage: Crossing();break;
            case Sound: Breach();break;
            case Blow: Cannon();break;
            case Squall: Downpour();break;
        }
    }
    void Crossing()
    {
        int t=Time-Sail;
        if(t < -26) {
            float ahead=skipper!=0?157:0;
            var lane=Lead(14,ahead,.25f);
            Swim(lane+X(-bearing*414,-136-34*Sin(Time*.06f)),27.7f);
            if(Time==9 && Turn>1)StormStage.Play("Stormtide/Fathom",C);
        } else if(t<0) {
            if(t==-26) {
                var pick=Lead(Running?52:11,332,.45f);
                pick.Y-=28;
                float floor=StormMath.FloorAt(pick.X,pick.Y,2,86);
                if(float.IsFinite(floor))pick.Y=Min(pick.Y,floor-48);
                Commit(pick);
                Face=bearing=Mark.X>C.X?1:-1;
                StormStage.Play("Stormtide/Fill",C,.92f);
                Sync();
            }
            Brake(.78f);
            Tilt+=(.176f+.13f*Ease(Sail-23,Sail-10)-Tilt)*.157f;
            wind=Ease(Sail-24,Sail-5);
            Prime(wind);
            if(t==-10)StormStage.Play("Stormtide/Billow",Window,.59f);
        } else {
            if(t==0) {
                Seat=C;
                end=Mark+Local(291,-45);
                span=(int)Math.Clamp(Round(Vector2.Distance(C,end)/(17.5f+Phase*1.85f+.44f*Mode)),30,69);
                StormLimb.Reach(Lord,1,span-1,1.23f);
                StormStage.Play("Stormtide/Swell",Brow,.93f);
                Sync();
            }
            if(t<span) {
                float u=(t+1f)/span;
                float run=u*(.91f+.09f*u);
                var to=Mix(Seat,end,run);
                float local=Unit(1-Abs(to.X-Mark.X)/Max(244,Abs(Seat.X-Mark.X)));
                to.Y=to.Y+(Mark.Y-to.Y)*Smooth(local);
                Speed=to-C;
                Tilt+=.25f*(Math.Clamp(Speed.Y*.035f,-.2f,.33f)-Tilt);
                if(t<span-2)Arm();
                if(t>2 && t+1<span) Draft();
                if(t%9==5)StormStage.Fx("Stormtide/Keel",Shoulder,Local(-1,.07f).ToRotation(),.69f);
            } else {
                int rest=t-span;
                if(rest<7)Brake(.68f);else Coast(.68f);
                Tilt*=.86f;
                wind=1-Ease(Sail+span,Sail+span+22);
                if(rider!=0) {
                    if(rest<47)Open(1.51f);
                    if(rest>=53)Begin(Sound);
                } else {
                    if(rest==8)StormStage.Play("Stormtide/Flank",Blade,.73f);
                    if(rest<19)Prime(Ease(Sail+span,Sail+span+18));
                    if(rest==20) {
                        var from=Blade;
                        // This is a rearward flick. Reserve the broad sheet
                        // for the downstroke against a surface. A 35 px
                        // release also clears the pier at our lowest trim.
                        StormStage.Hit("Stormtide/Brume","Stormtide/Thrash",from,Local(-1,-.53f),1.09f,2.08f);
                        bool deep=!float.IsFinite(StormMath.FloorAt(from.X,from.Y,6,275));
                        int count=(Phase==0?5:7)+(deep?4:0);
                        // Lifted flukes cast backwards. The upper gap is
                        // deliberate, and remains a way out after a miss.
                        for(int j=0;j<count;j++) {
                            if(j==1)continue;
                            float a=-1.62f+(deep?2.72f:1.81f)*j/(count-1);
                            var v=Local(-Cos(a),Sin(a))*((deep?11.64f:9.2f)+.68f*Phase+.41f*Mode);
                            StormRound.Fire(Lord,StormAmmo.Spray,from,v,7,94,1.04f,.072f);
                        }
                    }
                    if(rest>=34)Begin(Sound);
                }
            }
        }
    }

    void Draft()
    {
        if(rider!=0 || !Host)return;
        // Crossing at speed must work on a server even between two
        // consecutive player packets. Only occupants of the actual updraft
        // count. Neither a remote hit nor a pet can extinguish the wake.
        var a=Window;
        var b=a+Speed;
        float h=Phase==0?69:56;
        foreach(var p in Main.ActivePlayers) {
            if(p.dead || p.ghost || p.whoAmI>=Main.maxPlayers)continue;
            var c=p.Center;
            float mix=Unit((c.X-a.X)/(Abs(Speed.X)<.01f?.01f:Speed.X));
            var rel=c-Mix(a,b,mix);
            if(Abs(rel.X)>h || rel.Y>-19 || rel.Y<-(Phase==0?145:126))continue;
            if(Abs(p.velocity.Y)<.1f && !(p.controlJump || p.mount.Active))continue;
            rider=1+p.whoAmI;
            gust=Time;
            Sync();
            break;
        }
    }
    // The back half brakes against the water. Use exactly the same live
    // joints to place the swept collider, impact FX and outward low waves.
    void Breach()
    {
        int t=Time-Beat;
        if(t<-31) {
            Swim(Lead(15,142,.45f)+X(168*bearing,-137),28,.189f);
            if(Time==3)StormStage.Play("Stormtide/Flank",Stock);
        } else if(t<0) {
            if(t==-31) {
                var lockOn=Lead(Running?38:14,251,.6f);
                float y=StormMath.FloorAt(lockOn.X,lockOn.Y,29,131);
                shore=float.IsFinite(y);
                Commit(shore?X(lockOn.X,y-32):lockOn);
                Sync();
            }
            if(t==-19) {
                StormStage.Hit("Stormtide/Keel","Stormtide/Fill",Stock,-Vector2.UnitY,.92f,.45f,.72f);
            }
            float stroke=Ease(Beat-11,Beat+1);
            // Fold the trunk first. The spines lag, snap through, then
            // follow the mass below the register of the skyline.
            var aim=Mark+Local(161,-111-86*(1-stroke));
            Swim(aim,22,.27f);
            Tilt+=(.18f-.43f*stroke-Tilt)*.26f;
            Prime(Ease(Beat-29,Beat-8));
            if(t==-12) {
                launch=C;
                Sync();
            }
            if(t>=-11) {
                Speed=Mix(launch,Mark+Local(161,-111),stroke)-C;
                if(t==-9)StormLimb.Reach(Lord,2,15,1.42f);
            }
        } else {
            if(t==0) {
                StormStage.Hit("Stormtide/Fluke","Stormtide/Thrash",Mark,Vector2.UnitY,1.37f,4.33f,1);
                Speed=Vector2.Zero;
                for(int side=-1;side<=1;side+=2) {
                    var d=X(side,0);
                    if(shore) {
                        StormRound.Fire(Lord,StormAmmo.Tide,Mark+d*9+X(0,17),d*(10.4f+Phase*1.16f),15,84,1.21f);
                    } else {
                        StormRound.Fire(Lord,StormAmmo.Spray,Mark,d*(11.7f+Phase),10,81,1.14f);
                        // The tail can throw spray below the keel if it
                        // did not strike a surface. Keep the gap above.
                        StormRound.Fire(Lord,StormAmmo.Spray,Mark,X(7.8f*side,9.2f),7,59,.93f,.052f);
                        StormRound.Fire(Lord,StormAmmo.Spray,Mark,X(11.4f*side,5.45f),7,61,.93f,.036f);
                    }
                    int n=Phase==0?2:3;
                    for(int j=0;j<n;j++) {
                        var axis=X(side*(2.8f+3.16f*j),-11.6f+j*1.3f);
                        StormRound.Fire(Lord,StormAmmo.Spray,Mark,axis,7,88,.96f,.36f);
                    }
                }
                Sync();
            }
            if(t==1)Speed=Local(1.16f,-5.3f);
            if(t<8)Brake(.92f);else Coast(.92f);
            Tilt*=.92f;
            if(t>=6)Open(1.23f);
            if(t>=32)Begin(Blow);
        }
    }
    void Cannon()
    {
        int at=salvo==0?Fire:48;
        int t=Time-at;
        if(t<-23) {
            Swim(Lead(18,183)+X(-359*bearing,salvo==0?-171:-207),28);
            if(Time==8)StormStage.Play("Stormtide/Gullet",C);
        } else if(t<0) {
            if(t==-23) {
                var atSea=Lead(42,292,.54f);
                var bed=StormMath.FloorAt(atSea.X,atSea.Y,22,132);
                shore=float.IsFinite(bed);
                if(shore)atSea.Y=bed;
                Commit(atSea);
                if((Mark.X-C.X)*Face<64 && Abs(Mark.X-C.X)>168) {
                    // The player crossed underneath. Bank visibly and
                    // use a fresh telegraph, never fire out of the tail.
                    if(Chain==0) {
                        Chain=1;
                        Begin(Blow);
                        return;
                    }
                }
                if((Mark.X-C.X)*Face<72) {
                    var deflect=C+Local(213,Min(123,Mark.Y-C.Y));
                    float y=StormMath.FloorAt(deflect.X,deflect.Y,18,86);
                    shore=float.IsFinite(y);
                    if(shore)deflect.Y=y;
                    Commit(deflect);
                }
                launch=C;
                // Match a falling player while the shot gathers. Keep the
                // original destination after lock, even if they boost away.
                end=C+X(0,Math.Clamp(Mark.Y-C.Y-199,-146,246));
                StormStage.Play("Stormtide/Fill",Mouth,.73f);
                Sync();
            }
            var slow=Speed*.75f-Local(.71f,0);
            Speed=X(slow.X,Mix(launch,end,Ease(at-23,at-3)).Y-C.Y);
            Aim=UnitVector(Mark-C);
            Tilt+=(Math.Clamp(Atan2(Aim.Y,Abs(Aim.X))-.18f,-.51f,.64f)-Tilt)*.24f;
            Prime(Ease(at-24,at-5));
        } else {
            if(t==0) {
                Aim=UnitVector(Mark-Mouth);
                float d=Vector2.Distance(Mouth,Mark);
                float length=StormMath.ClipLength(Mouth,Aim,d);
                var strike=Mouth+Aim*length;
                bool contact=shore || length<d-.05f;
                if(length>14)
                    BoreShot.Loose(Lord,Mouth,strike,Phase,contact);
                StormStage.Hit("Stormtide/Brume","Stormtide/Cannonade",Mouth,Aim,1.03f,3.14f,.97f);
                Speed=-Aim*8.7f;
                Sync();
            }
            if(t<7)Brake(.84f);else Coast(.84f);
            Tilt+=(-.31f*(1-Ease(at+3,at+25))-Tilt)*.24f;
            if(t>=28) {
                if(Phase>0 && salvo==0) {salvo=1;Begin(Blow);}
                else Begin(Squall);
                Chain=0;
            }
        }
    }
    void Downpour()
    {
        int t=Time-Rain;
        int interval=Phase==0?21:17;
        int ranks=Phase==0?3:4;
        float height=Phase==0?214:237;
        if(t<-20) {
            Swim(Lead(12,98,.6f)+X(-301*bearing,-height),27.9f);
            if(Time==9)StormStage.Play("Stormtide/Draw",C);
        } else if(t<0) {
            if(t==-20) {
                // Fix all rows together before the first exhale. A late
                // change of direction can clear the entire rain field.
                skyRain=Flying && !float.IsFinite(StormMath.FloorAt(P.X,P.Y,6,114));
                driftAtLock=skyRain?Math.Clamp(V.X,-9,9):0;
                var watch=Lead(51,365,.48f);
                Commit(watch);
                Sync();
            }
            Brake(.77f);
            Tilt+=(-.25f-Tilt)*.13f;
            Prime(Ease(Rain-21,Rain-5));
        } else {
            if(t==0) {
                Seat=C;
                end=Mark+Local(295,-height+13);
                Sync();
            }
            // Ease out four ticks after the last release instead of
            // coasting a whole empty interval past the edge of the fight.
            if(t<=interval*(ranks-1)+4) {
                float u=(t+1f)/(interval*ranks);
                Speed=Mix(Seat,end,u)-X(0,31*Sin(PI*u))-C;
                Tilt+=.23f*(-.19f*Cos(PI*u)-Tilt);
                if(t%interval==0) {
                    int row=t/interval;
                    var cloud=Vent;
                    // Columns are made on the exhale. A moving gap of
                    // two shot widths remains open at the player's level.
                    StormStage.Hit("Stormtide/Vapour","Stormtide/Billow",cloud,-Vector2.UnitY,.91f,1.18f);
                    int count=(Phase==0?6:7)+(skyRain?3:0);
                    int gap=(int)Round((count-1)*.5f)+(row%2==0?0:1);
                    for(int j=0;j<count;j++) {
                        if(j==gap) continue;
                        const float g=.405f;
                        int steps=skyRain?36+(j%3)*6+(row%2)*4:42+(j%2)*3+(row%2)*2;
                        var dest=Mark+Local((j-(count-1)*.5f)*95+row*63-74,0);
                        // Mark already leads by 51 ticks, 20 before release.
                        if(skyRain)dest.X+=driftAtLock*(steps-31+row*interval)*.87f;
                        var v=(dest-cloud)/steps-X(0,(steps+1)*.5f*g);
                        StormRound.Fire(Lord,StormAmmo.Spray,cloud,v,7,84,.98f,g);
                    }
                }
            } else {
                Coast(.83f);
                Tilt*=.82f;
                if(t>=interval*ranks+27) Begin(Passage);
            }
        }
    }

    protected override void Write(BinaryWriter w)
    {
        w.Write(jaw);w.Write(fin);w.Write(bend);w.Write(rudder);w.Write(turn);w.Write(heel);w.Write(wind);w.Write(roll);
        w.Write((sbyte)bearing); w.Write((byte)span);w.Write((short)gust);w.Write((byte)rider);
        w.Write((byte)salvo);w.Write((byte)bank);w.Write((sbyte)skipper);w.Write(shore);
        w.Write(skyRain);w.Write(driftAtLock);
        w.Write(end.X);w.Write(end.Y);w.Write(launch.X);w.Write(launch.Y);
    }
    protected override void Read(BinaryReader r)
    {
        jaw=r.ReadSingle();fin=r.ReadSingle();bend=r.ReadSingle();rudder=r.ReadSingle();turn=r.ReadSingle();
        heel=r.ReadSingle();wind=r.ReadSingle();roll=r.ReadSingle();
        bearing=r.ReadSByte();span=r.ReadByte();gust=r.ReadInt16();rider=r.ReadByte();
        salvo=r.ReadByte();bank=r.ReadByte();skipper=r.ReadSByte();shore=r.ReadBoolean();
        skyRain=r.ReadBoolean();driftAtLock=r.ReadSingle();
        end=new(r.ReadSingle(),r.ReadSingle());launch=new(r.ReadSingle(),r.ReadSingle());
    }
}
