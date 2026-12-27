using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
namespace Aftertides;

// 09. The shell is solid cover. The sun is released first; the insect
// finishes banking and flares its elytra well before final aim. Occlusion
// by the shell and occlusion by terrain are resolved separately.
internal sealed partial class HighNoon : StormFight
{
    const int Eclipse=1, Gore=2, Strafe=3, Pitch=4;
    const int Lift=32, Bleach=29;
    int Lock=>repeat==0?(Phase==0?91:80):58;
    int At=>Lock+Bleach;
    int Stab=>46-6*Phase-7*echo;
    int Upturn=>Stab+(span==0?12:span);
    int FanStart=>Phase==0?53:46;
    int Toss=>Phase==0?64:55;
    static readonly string[] Sun={"Umbra","Zenith","Flareout","Breach","Fleck","Chaff","Kilnstone","Scoop","Breakshell"};
    protected override string[] Materials=>Sun;
    internal static readonly Color Gold=new(255,174,59);
    internal static readonly Color Quartz=new(255,238,169);
    internal static readonly Color Hot=new(255,61,31);
    int repeat,echo,intercept,span,broken;
    Vector2 globe,crest,foot,drift,thrust,anchor,tip;
    float shell,wing,clench,tiltSun,overheat;
    bool hidden,aloft;
    float passing;
    internal HighNoon(TideLord owner):base(owner){}
    internal int Rupture=>broken;
    internal bool Shade=>hidden;
    internal Vector2 Beacon=>globe;
    internal Vector2 Roof=>C-X(0,27);
    internal override float Radius=>38;
    protected override int Opening()=>Eclipse;
    protected override void Reset()
    {
        repeat=echo=intercept=span=broken=0;
        shell=wing=clench=tiltSun=overheat=0;
        hidden=aloft=false;
        passing=0;
        globe=crest=foot=thrust=anchor=tip=C;
        drift=Vector2.Zero;
    }
    protected override void Entry()
    {
        Face=Side;
        Soar(P+Local(-317,-181),27);
        shell=.33f;
        if(Time==-34)StormStage.Play("Stormtide/Carapace",C,.83f);
    }
    protected override void Start()
    {
        if(Act!=Eclipse) repeat=0;
        if(Act!=Gore)echo=0;
        if(Act==Eclipse) {
            broken=0;
            hidden=false;
        }
        if(Act!=Eclipse)overheat=0;
        Face=Hand;
        intercept=Running?RunTo:0;
        span=0;
    }
    protected override void Conduct()
    {
        switch(Act) {
            case Eclipse: Noon();break;
            case Gore: Lunge();break;
            case Strafe: Sweep();break;
            case Pitch: Heave();break;
        }
    }
    void Soar(Vector2 dest,float cap,float acceleration=.2f)
    {
        Glide(dest,cap,acceleration,.162f);
        Tilt+=(Math.Clamp(Speed.X*Face*.0096f+Speed.Y*.009f,-.27f,.29f)-Tilt)*.19f;
    }
    // Clear the space below the ceiling without treating the underside of
    // a wooden platform as stone. Each ray still checks its own path down.
    static Vector2 Ceiling(Vector2 p)
    {
        float reach=StormMath.ClipLength(p,-Vector2.UnitY,345);
        return p-X(0,Math.Clamp(reach-23,Min(reach*.66f,52),314));
    }
    // Drift back between attacks if the player has already cleared us.
    // Never move the locked shell, a live horn or a fired trajectory.
    void Recover(float brake)
    {
        var away=C-P;
        if(away.LengthSquared()<423*423) { Brake(brake);return; }
        Soar(P+UnitVector(away)*281,23,.22f);
    }
    void Noon()
    {
        int air=repeat==0?Lift:14;
        if(Time<air) {
            Look();
            float distance=repeat==0?224:175;
            Soar(Lead(11,147)+Local(-distance,-139-Ease(3,air)*37),25);
            if(Time==3)StormStage.Play("Stormtide/Carapace",C);
            globe=SolarPin;
            Prime(Ease(1,air));
        } else if(Time<Lock) {
            if(Time==air) {
                anchor=globe=SolarPin;
                var perch=Running?Lead(31,248)+X(RunTo*163,-143):P+Local(-145,-142);
                Commit(perch);
                crest=perch;
                StormStage.Hit("Stormtide/Umbra","Stormtide/Unseal",globe,-Vector2.UnitY,.84f,1);
                Sync();
            }
            if(Time<Lock-29) {
                if(Running && intercept!=0 && Math.Sign(V.X)==intercept && Time<Lock-34)
                    crest=Mix(crest,P+Local(-132,-151)+V*9,.15f);
                if(Flying && Vector2.DistanceSquared(crest,P)>313*313)
                    crest=Mix(crest,Lead(21,216,.68f)+Local(-108,-137),.23f);
                Soar(crest,25);
            } else {
                if(Time==Lock-29)Sync();
                Brake(.75f);
                Tilt*=.81f;
            }
            var toward=Ceiling(P);
            if(Time<air+19) {
                float rise=Ease(air,air+19);
                globe=Mix(anchor,toward,rise)-X(0,29*Sin(rise*PI));
            } else globe=Mix(globe,toward,.34f);
            Prime(Ease(air+9,Lock));
            if(Time==Lock-18)StormStage.Play("Stormtide/Noon",globe,.88f);
        } else if(Time<At) {
            Brake(.67f);
            if(Time==Lock) {
                // Running out of cover stays possible. Crossing under it at
                // the last instant also works; no velocity lead to invalidate it.
                globe=Ceiling(P);
                Project();
                Commit(foot);
                Sync();
                StormStage.Play("Stormtide/GlassTick",globe,.81f);
            }
            Prime(.9f+.1f*Ease(Lock,At-5));
            overheat=Ease(Lock,At);
        } else {
            int t=Time-At;
            if(t==0) {
                Project();
                if(hidden)broken=Time;
                ZenithBeam.Fire(Lord,globe,foot,hidden);
                Sync();
                Speed=X(0,hidden?4.1f:-2.1f);
                StormStage.Hit("Stormtide/Umbra","Stormtide/Sunder",globe,Vector2.UnitY,1,1.1f);
            }
            if(hidden) {
                if(t<56)Open(1.56f);
                Brake(.82f);
                Tilt+=(.31f*Gate(At,At+10,At+39,At+57)-Tilt)*.23f;
                overheat=1-Ease(At+24,At+57);
                if(t>=57)Begin(Gore);
            } else {
                if(t<5)Brake(.87f);else Recover(.87f);
                overheat=1-Ease(At,At+21);
                if(t>=24) {
                    if(Phase==1 && repeat==0) {repeat=1; Begin(Eclipse);}
                    else Begin(Gore);
                }
            }
        }
    }
    void Project()
    {
        float dx=Abs(globe.X-C.X);
        float shellTop=C.Y-23+9*Pow(Unit(dx/62),2);
        float limit=StormMath.ClipLength(globe,Vector2.UnitY,850);
        hidden=dx<=62 && shellTop>globe.Y+22 && shellTop<=globe.Y+limit+1;
        foot=globe+Vector2.UnitY*(hidden?shellTop-globe.Y:limit);
    }
    void Lunge()
    {
        if(Time<Stab-21) {
            Look();
            var aim=intercept==0 ? Local(-293,echo==0?-84:-183) : X(intercept*290,-129);
            Soar(Lead(13,141)+aim,Vector2.DistanceSquared(C,P)>576*576?35:29);
            if(Time==4)StormStage.Play("Stormtide/Clack",C,.8f);
        } else if(Time<Stab) {
            if(Time==Stab-21) {
                Commit(Lead(Running?36:15,275,.6f));
                Face=Mark.X<C.X?-1:1;
                Sync();
            }
            Aim=UnitVector(Mark-C);
            Speed=.67f*Speed-Aim*.84f;
            Tilt+=.23f*(Math.Clamp(Atan2(Aim.Y,Abs(Aim.X)),-.7f,.61f)+.3f-Tilt);
            Prime(Ease(Stab-19,Stab-2));
            if(Time==Stab-10)StormStage.Play("Stormtide/Clamp",Forehead,.91f);
        } else {
            int t=Time-Stab;
            if(t==0) {
                Aim=UnitVector(Mark-C);
                Seat=C;
                anchor=Mark-Local(32,12);
                float y=StormMath.FloorAt(Mark.X,Mark.Y,18,78);
                if(float.IsFinite(y))anchor.Y=Min(anchor.Y,y-54);
                span=(int)Math.Clamp(MathF.Ceiling(Vector2.Distance(C,anchor)/(25.6f+Phase+Mode)),9,30);
                StormLimb.Reach(Lord,1,span+13,1.23f);
                StormStage.Hit("Stormtide/Chaff","Stormtide/Flit",WingHinge,-Aim,.93f,1.58f);
                Sync();
            }
            if(t<span) {
                float u=(t+1f)/span;
                Speed=Mix(Seat,anchor,u*(.83f+.17f*u))-C;
                Arm();
                Tilt+=(.49f-Tilt)*.31f;
            } else {
                int up=t-span;
                if(up==0) {
                    StormStage.Hit("Stormtide/Scoop","Stormtide/Cleave",Forehead,Local(.21f,-1),1.09f,2.42f);
                    Speed=Local(9,-1.7f);
                }
                if(up<12) {
                    Tilt+=(-.67f-Tilt)*.41f;
                    Speed=Local(9-up*.39f,-2.15f-.89f*up);
                    Arm(up<9);
                } else {
                    Brake(.82f);
                    Tilt*=.87f;
                    Open(1.13f);
                }
                if(up>=29) {
                    if(Phase==1 && echo==0){echo++; Begin(Gore);}
                    else Begin(Strafe);
                }
            }
        }
    }
    void Sweep()
    {
        int t=Time-FanStart;
        if(t<-20) {
            Look();
            Soar(Lead(11,120)+Local(-242,-238),26.9f);
            if(Time==5) StormStage.Play("Stormtide/Carapace",C);
        } else if(t<0) {
            if(t==-20) {
                // All volleys follow this reading. Never re-aim at a
                // player who changes direction after the carapace opens.
                aloft=Flying && !float.IsFinite(StormMath.FloorAt(P.X,P.Y,6,91));
                passing=aloft?Math.Clamp(V.X,-9,9):0;
                Commit(aloft?Lead(44,328,.46f):Lead(Running?40:19,286,.28f));
                Face=C.X>Mark.X?-1:1;
                Sync();
            }
            Brake(.82f);
            Prime(Ease(FanStart-19,FanStart-4));
        } else {
            int interval=Phase==0?17:14;
            int volleys=Phase==0?3:4;
            if(t==0) {
                Seat=C;
                thrust=Mark+Local(280,-183);
                Sync();
            }
            // Preserve the beats and start banking four ticks past the
            // final shot so the next horn windup stays within view.
            if(t<=interval*(volleys-1)+4) {
                float v=(t+1f)/(interval*volleys);
                Speed=Mix(Seat,thrust,v)-X(0,29*Sin(PI*v))-C;
                Tilt=.21f*Cos(v*PI);
                int section=t/interval;
                if(t%interval==0) {
                    // The open lane steps from one side to the other.
                    var source=Tail;
                    float bias=(section%2==0?-1:1)*(aloft?.052f:.17f);
                    int n=aloft?(Phase==0?7:9):(Phase==0?5:6);
                    var pick=Mark+Local((section-1)*91,0);
                    if(aloft)pick=Mark+X(passing*(15+t),-31);
                    var centre=UnitVector(pick-source);
                    float step=aloft?.223f:.264f;
                    float speed=(aloft?11.1f:8.1f)+Phase+Mode*.43f;
                    StormStage.Hit("Stormtide/Chaff","Stormtide/Beads",source,centre,.78f,.85f,.74f);
                    for(int i=0;i<n;i++) {
                        if(i==(section%2==0?n/2-1:n/2+1))continue;
                        var d=centre.RotatedBy((i-(n-1)*.5f)*step+bias);
                        StormRound.Fire(Lord,StormAmmo.Mica,source,d*speed,6,82,.92f,aloft?.045f:.083f);
                    }
                }
            } else {
                Recover(.82f);
                Tilt*=.85f;
                if(t>=interval*volleys+17)Begin(Pitch);
            }
        }
    }
    void Heave()
    {
        int t=Time-Toss;
        if(t<-23) {
            Look();
            Soar(Lead(16,130)+Local(-338,-124),24.5f);
            if(Time==6)StormStage.Play("Stormtide/Roll",C,.77f);
        } else if(t<0) {
            if(t==-23) {
                var p=Lead(41,287);
                float floor=StormMath.FloorAt(p.X,p.Y,30,222);
                var bed=float.IsFinite(floor)?X(p.X,floor):p+X(0,23);
                Face=C.X>p.X?-1:1;
                Commit(bed-X(0,21));
                Sync();
            }
            Speed=Speed*.72f-Local(.86f,.24f);
            Prime(Ease(Toss-22,Toss-4));
            Tilt+=.28f*(.4f-Tilt);
        } else {
            if(t==0) {
                globe=HornSeat;
                Daystone.Throw(Lord,globe,Mark,Phase);
                StormStage.Hit("Stormtide/Umbra","Stormtide/Pitch",globe,UnitVector(Mark-globe),.95f,2.04f);
                Speed=Local(-5,.7f);
                Sync();
            }
            if(t<9)Brake(.88f);else Recover(.88f);
            Tilt+=(-.39f*(1-Ease(Toss+7,Toss+23))-Tilt)*.26f;
            if(t>=37)Begin(Eclipse);
        }
    }
    protected override void Write(BinaryWriter w)
    {
        w.Write((byte)repeat); w.Write((byte)echo); w.Write((sbyte)intercept); w.Write(span);w.Write(broken);
        w.Write(hidden);w.Write(aloft);w.Write(passing);
        w.Write(shell);w.Write(wing);w.Write(clench);w.Write(tiltSun);w.Write(overheat);
        foreach(var point in new[]{globe,crest,foot,drift,thrust,anchor,tip}) {w.Write(point.X);w.Write(point.Y);}
    }
    protected override void Read(BinaryReader r)
    {
        repeat=r.ReadByte();echo=r.ReadByte();intercept=r.ReadSByte();span=r.ReadInt32();broken=r.ReadInt32();
        hidden=r.ReadBoolean();aloft=r.ReadBoolean();passing=r.ReadSingle();
        shell=r.ReadSingle();wing=r.ReadSingle();clench=r.ReadSingle();tiltSun=r.ReadSingle();overheat=r.ReadSingle();
        globe=Get(r);crest=Get(r);foot=Get(r);drift=Get(r);thrust=Get(r);anchor=Get(r);tip=Get(r);
    }
    static Vector2 Get(BinaryReader r)=>new(r.ReadSingle(),r.ReadSingle());
}
