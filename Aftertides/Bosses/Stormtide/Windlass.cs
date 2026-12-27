using Microsoft.Xna.Framework;
using System;
using System.IO;
using Terraria;
using static System.MathF;

namespace Aftertides;

// 07. A heavy hull can outrun a player on a winch, never on its propeller.
// The hook, brass links, release coupling and prow share one moving cable.
// Only the travelling barb and the hull are threats. Crossing the links is safe.
internal sealed partial class Windlass : StormFight
{
    const int Haul=1, Battery=2, Field=3, Ram=4;
    const int Clamp=30, Launch=56, Catch=74;
    int ReleaseAt=>Phase==0?142:131;
    int Salvo=>Phase==0?53:46;
    int Drop=>Phase==0?42:37;
    int Run=>Phase==0?53:46;
    static readonly string[] Foundry={"Lug","Penetrate","Crimp","CoalDust","Scattershot","Grape","HotShell","RivetCloud","Lanyard"};
    protected override string[] Materials=>Foundry;
    internal static readonly Color Brass=new(255,162,68);
    internal static readonly Color GlassBlue=new(109,248,231);
    internal Windlass(TideLord owner):base(owner){ }

    int cut,transit,skip,recoil,shown,intercept;
    float helm,screw,shoal;
    Vector2 from,hook,cutAt,nose,jet;
    internal int Broken=>cut;
    protected override int Opening()=>Haul;
    protected override void Reset()
    {
        cut=transit=skip=recoil=shown=intercept=0;
        helm=screw=shoal=0;
        from=hook=cutAt=nose=jet=C;
    }
    protected override void Entry()
    {
        Face=Side;
        var skipGoal=Abs(V.X)>5.5f ? X(Math.Sign(V.X)*493,-154):Local(-394,-133);
        Rudder(P+skipGoal,27);
        helm=.14f;
        if(Time==-28) StormStage.Play("Stormtide/Capstan",C,.69f);
    }
    protected override void Start()
    {
        cut=transit=shown=recoil=0;
        shoal=0;
        Face=Hand;
        intercept=Act==Haul && Abs(V.X)>5.6f ? Math.Sign(V.X):0;
        if(Act!=Ram)skip=0;
    }
    protected override void Conduct()
    {
        if(recoil>0)recoil--;
        switch(Act) {
            case Haul: Keelhaul();break;
            case Battery: Volley();break;
            case Field: Lay();break;
            case Ram: Intercept();break;
        }
    }
    void Rudder(Vector2 location,float speed)
    {
        Glide(location,speed,.185f,.15f);
        Tilt+=(Math.Clamp(-Speed.X*Face*.009f+Speed.Y*.008f,-.23f,.27f)-Tilt)*.21f;
    }
    void Train(Vector2 target,float factor=.28f)
    {
        Vector2 v=target-Trunnion;
        float desire=Math.Clamp(Atan2(v.Y,Max(2,v.X*Face)),-1.13f,1.26f);
        helm+=(desire-helm)*factor;
    }
    void Park()
    {
        Brake(.52f);
        Tilt*=.74f;
    }
    void Keelhaul()
    {
        if(cut>0) { Slip();return; }
        if(Time<Clamp) {
            Look();
            if(intercept!=0) {
                // Get ahead on the high side before committing to a
                // backcast. Once latched, the anchor cannot follow a dodge.
                Rudder(P+X(intercept*561,-146),34);
            } else Rudder(Lead(13,159,.36f)+Local(-382,-138),Running?26:18);
            float lift=Gate(0,14,19,Clamp);
            Train(P-Local(0,192*lift));
            if(Time==8) StormStage.Play("Stormtide/Capstan",C,.76f);
        } else if(Time<Launch) {
            if(Time==Clamp) {
                Look(22);
                if(intercept==0 || Math.Sign(V.X)!=intercept || (C.X-P.X)*intercept<370)intercept=0;
                float plus=Running&&RunTo==Face?438:145;
                var pin=intercept==0 ? Lead(Running?64:16,389,.32f)+Local(plus,21):
                    P+X(intercept*207,21);
                if(intercept!=0)Face=-intercept;
                if((pin.X-C.X)*Face<258)pin.X=C.X+Face*258;
                float y=StormMath.FloorAt(pin.X,pin.Y,55,133);
                pin.Y=(float.IsFinite(y)?y:pin.Y)-8;
                Commit(pin);
            }
            Park();
            Train(Mark,.34f);
            Prime(Ease(Clamp,Launch-4));
            if(Time==Launch-12)StormStage.Play("Stormtide/Dog",Muzzle,.77f);
        } else if(Time==Launch) {
            from=Muzzle;
            Aim=UnitVector(Mark-from);
            hook=from;
            StormStage.Hit("Stormtide/Lug","Stormtide/Harpoon",from,Aim,.78f,1.87f);
            recoil=10;
            StormLimb.Reach(Lord,1,Catch-Launch+1,.97f);
            Speed=-Aim*5.4f;
            Sync();
        } else if(Time<=Catch) {
            Park();
            Train(Mark);
            hook=Mix(from,Mark,Rise(Launch,Catch));
            if(Time==Catch) {
                StormStage.Hit("Stormtide/Penetrate","Stormtide/BiteSteel",hook,Aim,.82f,2.4f);
                if(Host)StormEscort.Issue<ClutchBlock>(Lord,Coupler,Mark,Face);
                Sync();
            }
        } else if(Time<ReleaseAt) {
            // The weight pulls the hull backwards before the ratchet
            // releases. The exposed link is reachable from ground level.
            float pull=Ease(Catch,ReleaseAt-5);
            var goal=from-Local(139+48*pull,49+12*pull);
            if(intercept!=0) {
                goal.X+=intercept*397*pull;
                Rudder(goal,10.3f);
            } else Rudder(goal,4.6f);
            Train(Mark);
            Prime(pull);
            int clicks=ReleaseAt-Time;
            if(clicks is 44 or 26 or 12 or 5)StormStage.Play("Stormtide/Dog",Coupler,.61f);
        } else {
            int t=Time-ReleaseAt;
            if(t==0) {
                Seat=C;
                nose=Mark-Local(87,37);
                Aim=UnitVector(nose-C);
                transit=(int)Math.Clamp(Ceiling((nose-C).Length()/(18.4f+Mode*.88f+Phase)),16,52);
                StormLimb.Reach(Lord,2,transit,1.24f);
                StormStage.Hit("Stormtide/CoalDust","Stormtide/Winch",Jet,-Aim,1.26f,1.35f);
                Sync();
            }
            if(t<transit) {
                float u=Rise(ReleaseAt-1,ReleaseAt+transit-1);
                Speed=Mix(Seat,nose,u*(.68f+.32f*u))-C;
                Tilt+=.21f*(Atan2(Aim.Y,Abs(Aim.X))*.74f-Tilt);
                helm*=.83f;
                Arm(t>0);
            } else {
                int arrival=t-transit;
                if(arrival==0) {
                    Speed=-Aim*4;
                    recoil=8;
                    StormStage.Hit("Stormtide/Penetrate","Stormtide/BiteSteel",Mark,-Vector2.UnitY,1.16f,3);
                    if(Phase>0) {
                        for(int j=-2;j<=2;j++)
                            if(j!=0)Round(Mark-X(0,4),Axis(-PI/2+j*.46f),8.2f);
                    }
                }
                Brake(.83f);
                Open(1.19f);
                if(arrival>28)Begin(Battery);
            }
        }
    }
    internal bool Taut=>Act==Haul && Time>=Catch && Time<ReleaseAt && cut==0 && !Returning;
    internal Vector2 Coupler=>Cable(.72f);
    internal void Sever(Vector2 at)
    {
        if(!Host || !Taut)return;
        cut=Time;
        cutAt=at;
        jet=Muzzle;
        Speed=Local(-5.73f,-1.9f);
        Sync();
        SnapSound();
    }
    void SnapSound()
    {
        if(shown==cut || !StormStage.Presents)return;
        shown=cut;
        StormStage.Hit("Stormtide/Crimp","Stormtide/Part",cutAt,Local(1,-.25f),1.15f,2.41f);
    }
    void Slip()
    {
        int t=Time-cut;
        SnapSound();
        if(t<=61)Open(1.56f);
        if(t<=13) {
            Speed=Speed*.873f+X(0,.34f);
            Tilt+=.039f;
            helm*=.8f;
        } else {
            Brake(.9f);
            Tilt+=(.29f*(1-Ease(cut+39,cut+69))-Tilt)*.15f;
            helm+=(.68f-helm)*.15f;
            if(t==17)StormStage.Hit("Stormtide/CoalDust","Stormtide/Stall",Axle,-Vector2.UnitY,.91f,1.2f);
        }
        if(t>69)Begin(Battery);
    }
    protected override void Write(BinaryWriter w)
    {
        w.Write(cut);w.Write(transit);w.Write(skip);w.Write(recoil);w.Write((sbyte)intercept);
        w.Write(helm);w.Write(screw);w.Write(shoal);
        Write(w,from);Write(w,hook);Write(w,cutAt);Write(w,nose);Write(w,jet);
    }
    static void Write(BinaryWriter w,Vector2 p) {w.Write(p.X);w.Write(p.Y);}
    protected override void Read(BinaryReader r)
    {
        cut=r.ReadInt32();transit=r.ReadInt32();skip=r.ReadInt32();recoil=r.ReadInt32();intercept=r.ReadSByte();
        helm=r.ReadSingle();screw=r.ReadSingle();shoal=r.ReadSingle();
        from=Take(r);hook=Take(r);cutAt=Take(r);nose=Take(r);jet=Take(r);
    }
    static Vector2 Take(BinaryReader r)=>new(r.ReadSingle(),r.ReadSingle());
}
