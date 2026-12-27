using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;

namespace Aftertides;

// 05. The spent core is cover. The breath is clipped physically, even when
// the target changes height. Deliberately putting it between the two actors
// makes the hot face shear back into the open throat.
internal sealed partial class BlackGlass : StormFight
{
    const int Smelt=1, Bite=2, Mortar=3, Quarry=4, Overtake=5;
    const int Throw=29, Wind=68, Lock=99, Fire=118;
    const int Reach=59, Rip=53;
    static readonly string[] Palette={"Kilnfire","Coal","Scales","Firemouth","Flashpoint","Harrow","Backdraft","Throat"};
    protected override string[] Materials=>Palette;
    internal static readonly Color Heat=new(255,117,26);
    internal override float Radius=>27;
    int ruin, recoil, approach, distanceTicks;
    float height, arch, chin, rake, stretch, pant;
    bool sheltered, detached;
    Vector2 ledge, spark;
    internal BlackGlass(TideLord owner):base(owner) { }
    protected override void Reset()
    {
        ruin=recoil=approach=distanceTicks=0;
        chin=rake=stretch=arch=height=pant=Tilt=0;
        ledge=spark=C;
        sheltered=detached=false;
        Settle();
    }
    protected override void Entry()
    {
        Look();
        Glide(P+Local(-285,-143+18*Sin(Age*.047f)),15,.152f);
        if(Time==-37)StormStage.Play("Stormtide/CinderBeast",C,.66f);
        if(Phase>0)Prime(Gate(-46,-35,-24,-6));
    }
    protected override int Opening()=>Smelt;
    protected override void Start()
    {
        approach=distanceTicks=0;
        if(Act==Smelt) {
            ruin=0;
            sheltered=detached=false;
            Hand=Running?RunTo:Side;
        }
        if(Act is Bite or Overtake) {
            Hand=Running && Distance<420?-RunTo:Side;
            height=P.Y;
        }
        if(Act==Quarry)Hand=Running?-RunTo:Side;
        if(Act==Mortar)Hand=Running?RunTo:Side;
        if(Act==Overtake)Chain=0;
    }
    protected override void Conduct()
    {
        if(recoil>0)recoil--;
        switch(Act) {
            case Smelt:Furnace();break;
            case Bite:
            case Overtake:ChargeJaw();break;
            case Mortar:Volcanic();break;
            case Quarry:BreakFloor();break;
        }
    }

    // The core is thrown to the far side, never spawned over the player.
    // At 60 Hz there is well over a second to get behind it on foot.
    void Furnace()
    {
        if(ruin>0) {
            if(ruin>47)Brake(.86f);
            else {
                var rest=spark+X(-Face*13,12);
                if(Distance>534)rest=P-Local(356,72);
                Glide(rest,Distance>534?12:5.8f,.126f);
            }
            Open(1.60f);
            if(--ruin==0)Begin(Bite);
            return;
        }
        if(Time<Throw) {
            Glide(Lead(13,101,.23f)+X(-Hand*278,-132),17,.2f);
            Look();
            Prime(Ease(4,Throw-4));
            if(Time==12)StormStage.Play("Stormtide/Gravel",C,.55f);
        } else if(Time==Throw) {
            Face=Side;
            Hand=Face;
            var point=P+X(Face*105+Math.Clamp(V.X*(Running?52:27),-352,352),18);
            var y=StormMath.FloorAt(point.X,point.Y,48,125);
            ledge=X(point.X,float.IsFinite(y)?y:point.Y+4);
            Commit(ledge);
            var muzzle=JawPoint(C,-.2f);
            CalderaCore.Drop(Lord,muzzle,ledge,Hand);
            StormStage.Hit("Stormtide/Firemouth","Stormtide/Scoria",muzzle,Local(1,-.29f),.81f,1.36f);
            Speed+=Local(-2.7f,-3);recoil=9;
        } else if(Time<Lock-8) {
            float lift=Gate(Throw,Wind,Lock-21,Lock-7);
            float behind=(P.X-ledge.X)*Hand;
            float lane=Math.Clamp(341f-Max(0,behind)*.64f-(Running?88:0),107,341);
            var floor=ledge+X(-Hand*lane,-55-43*lift+37*Ease(Wind,Lock-11));
            // Only pull past the target when it has doubled back a long way.
            floor.X=Hand>0?Min(floor.X,P.X-164):Max(floor.X,P.X+164);
            if(behind>136 && Running)floor.X=P.X-Hand*168;
            Glide(floor,18.9f,.225f,.159f);
        } else if(Time<Lock)Brake(.54f);
        else if(Time<=Fire+28)Speed=Vector2.Zero;
        if(Time==Wind) StormStage.Play("Stormtide/Bellows",C,.74f);
        if(Time>=Wind && Time<Fire) {
            Prime(Gate(Wind,Fire-17,Fire-1,Fire+2));
            if(Time==Lock) {
                // Commit before ignition. No steering after the jaw opens.
                Face=Side;
                var point=Lead(Running?17:4,123,.26f);
                var ray=point-C;
                float theta=Math.Clamp(Atan2(ray.Y,Max(32,Abs(ray.X))),-.91f,.94f);
                // Aim into the usable face of the rock on level ground.
                // Aiming through a runner's boots would put the lower
                // envelope of the flame inside the stone floor.
                float across=(ledge.X-C.X)*Face;
                if(across>74 && point.Y>ledge.Y-56 && point.Y<ledge.Y+12 &&
                    C.Y<ledge.Y-30 && Abs(point.X-ledge.X)<392)
                    theta=Min(theta,Atan2(ledge.Y-22-C.Y,across));
                Aim=Local(Cos(theta),Sin(theta));
                Commit(point);
                StormStage.Play("Stormtide/Flint",C,.63f);
                Sync();
            }
        }
        if(Time==Fire) {
            var muzzle=C+Aim*24;
            float reach=Min(1150,Max(730,Vector2.Distance(C,Mark)+244));
            CalderaDraft.Ignite(Lord,muzzle,Aim,reach,Phase,Mode);
            recoil=13;
        }
        if(Time>Fire+28) {
            int age=Time-Fire-28;
            if(age==1 && Host) {
                detached=Distance>490;
                Sync();
            }
            bool encore=Phase>0 && !sheltered && !detached;
            if(encore && age<=25) {
                // A short snap of the upper jaw announces the second breath.
                // The paired shots do not occupy the just-cleared centre.
                if(age==2) {
                    Face=Side;
                    Speed=Vector2.Zero;
                    var focus=Lead(Running?34:8,214,.14f);
                    float floor=StormMath.FloorAt(P.X,P.Y,1,110);
                    if(float.IsFinite(floor) && V.Y>=0)focus.Y=floor-Target.height*.5f;
                    Aim=UnitVector(focus-C);
                    Commit(focus);
                    StormStage.Play("Stormtide/Gravel",C,.67f);
                    Sync();
                }
                if(age<=21)Prime(Smooth(age/20f));
                if(age==22) {
                    float gap=Math.Clamp(96f/Max(122,(Mark-C).Length()),.191f,.39f);
                    Fan(C+Aim*42,Aim,4,gap,10.2f,.87f);
                    recoil=9;
                }
            } else {
                if(Distance>394)Glide(Lead(13,134)+X(-Side*234,-85),23,.29f);
                else Brake(.68f);
                if(age<=39)Open(1.18f);
            }
            if(age>(encore?51:33)-3*Mode)Begin(Bite);
        }
    }
    internal void Crack(Vector2 contact)
    {
        if(Act!=Smelt || sheltered || !Host)return;
        sheltered=true;
        spark=contact;
        Sync();
    }
    internal void Choke()
    {
        if(Act!=Smelt || ruin>0)return;
        StormStage.Hit("Stormtide/Throat","Stormtide/Rupture",C+Aim*24,-Aim,1.15f,3.45f);
        ruin=66;
        spark=C;
        Speed=-Aim*9-X(0,4);
        recoil=17;
        Sync();
    }
    void Fan(Vector2 from,Vector2 forward,int count,float gap,float speed,float power)
    {
        float angle=forward.ToRotation();
        for(int i=0;i<count;i++) {
            float d=i-(count-1)*.5f;
            StormRound.Fire(Lord,StormAmmo.Ember,from,Axis(angle+gap*d)*(speed-.31f*Abs(d)),
                d==0?8:6,125,power);
        }
        StormStage.Hit("Stormtide/Firemouth","Stormtide/Scoria",from,forward,.77f,1.44f,.67f);
    }

    // The second pass watches the take-off, not the landing. It winds up
    // again from the opposite side; it cannot reverse with contact enabled.
    int Teeth=>Act==Overtake && Chain>0 ? 46 : Reach;
    int Sweep=>distanceTicks>0?distanceTicks:Act==Overtake?32:35;
    void ChargeJaw()
    {
        int f=Time-Teeth;
        bool second=Act==Overtake && Chain>0;
        if(f<-21) {
            var wait=Lead(Running?18:4,141,.22f)+X(-Hand*(second?238:291),second?-111:-24);
            // Get back into the frame before showing the clenched teeth.
            if(Time==8 && Distance>418 && ++approach<=32) Time--;
            else if(f==-24 && (P.X-C.X)*Hand<228 && Running && ++approach<=51) Time--;
            Glide(wait,Distance>368?27.1f:20.2f,.257f,.148f);
            Look();
        } else if(f<0) {
            if(f==-21) {
                Face=Side;
                var goal=Lead(Running?36:10,243,.21f)-X(0,14);
                if((goal.X-C.X)*Face<38)goal.X=C.X+Face*38;
                Commit(goal);
                Aim=UnitVector(goal-C);
                height=goal.Y;
                StormStage.Play("Stormtide/CinderBeast",C,.72f);
            }
            // Neck retracts, then the jaw snaps forward. Body is harmless.
            Speed=-Aim*(1.18f*Gate(Teeth-21,Teeth-17,Teeth-10,Teeth));
            Prime(Smooth((21+f)/18f));
        } else if(f<Sweep) {
            if(f==0) {
                Aim=UnitVector(Mark-C);
                // Carry the bite a short distance past the committed point,
                // even if the runner dodges by meeting us early. A fixed
                // duration would leave the entire recovery off screen.
                distanceTicks=Math.Clamp((int)Ceiling(((Mark-C).Length()+157)/(17.6f+Phase*1.12f+Mode*.68f)),13,Sweep);
                StormStage.Hit("Stormtide/Scales","Stormtide/Chomp",C-Local(18,6),-Aim,1.27f,2.63f);
                Sync();
            }
            var velocity=Aim*(17.6f+Phase*1.12f+Mode*.68f)*(.73f+.27f*Smooth(f*.32f));
            // Rake the ground on a downward dive instead of tunnelling past
            // it. The horizontal heading and the endpoint stay committed.
            if(velocity.Y>0) {
                var floor=StormMath.FloorAt(C.X+velocity.X,C.Y,1,28+velocity.Y);
                if(float.IsFinite(floor))velocity.Y=Math.Clamp(floor-26-C.Y,0,velocity.Y);
            }
            Speed=velocity;
            Arm();
            if(f%7==1)StormStage.Fx("Stormtide/Scales",C-Local(30,0),(-Aim).ToRotation(),.64f);
        } else {
            Brake(.779f);
            if(f==Sweep+2 && Act==Overtake && !second) {
                Chain=1;
                distanceTicks=approach=0;
                Hand=Side;
                Time=0;
                Sync();
                return;
            }
            if(f>=Sweep+7) {
                Open(1.24f);
                if(Distance>382)Glide(Lead(10,106)+X(-Side*266,-122),17,.26f);
                else Glide(X(C.X,height-99),7,.18f);
            }
            if(f>=Sweep+33-2*Mode) Begin(Act==Bite?Mortar:Smelt);
        }
    }
    int Volleys=>Phase==0?2:3;
    int Space=>43-Mode*2-Phase*2;
    void Volcanic()
    {
        int index=Math.Clamp((Time-15)/Space,0,Volleys-1);
        int t=Time-43-index*Space;
        if(t<-16) {
            Look();
            if(Time==4 && Distance>450 && ++approach<=32)Time--;
            Glide(Lead(22,154,.3f)+X(-Hand*(index==1?232:277),index==1?-179:-112),23,.255f);
        } else if(t>4 && Distance>325) Glide(Lead(16,103)+X(-Side*243,-138),19,.31f);
        else Brake(.73f);
        if(t==-16) {
            Face=Side;
            spark=Lead(Running?39:13,256,.29f);
            Commit(spark);
            StormStage.Play("Stormtide/Gravel",C,.5f);
        }
        if(t<0)Prime(Smooth((17+t)/14f));
        if(t==0) {
            var muzzle=JawPoint(C,pant);
            int count=index==1 ? 4+Phase : 5+Phase;
            // Slower/lower outside coals. Neighbouring paths are separated
            // by more than a player width when they cross the firing line.
            float travel=37-Mode*2;
            float g=.257f;
            for(int i=0;i<count;i++) {
                float j=i-(count-1)*.5f;
                float frames=travel+1.42f*j;
                var vel=(spark+X(Face*j*67,4)-muzzle)/frames-X(0,g*(frames+1)*.5f);
                StormRound.Fire(Lord,StormAmmo.Ember,muzzle,vel,7,104,.87f,g,index==1 && Abs(j)>1?1:0);
            }
            StormStage.Hit("Stormtide/Firemouth","Stormtide/Scoria",muzzle,Local(1,-.36f),.94f,1.69f);
            recoil=10;
        }
        if(index==Volleys-1 && t>11)Open(1.17f);
        if(index==Volleys-1 && t>42-Mode*2)Begin(Quarry);
    }
    void BreakFloor()
    {
        int f=Time-Rip;
        if(f<-23) {
            Look();
            if(Time==5 && Distance>460 && ++approach<=32)Time--;
            Glide(Lead(Running?27:7,178,.39f)+X(-Hand*159,-204),25,.25f,.166f);
        } else if(f<0) {
            if(f==-23) {
                var goal=Lead(Running?38:11,240,.22f)+X(0,18);
                if((goal-C).Length()>445) goal=C+UnitVector(goal-C)*445;
                var floor=StormMath.FloorAt(goal.X,goal.Y,61,141);
                if(float.IsFinite(floor))goal.Y=floor;
                Face=Math.Sign(goal.X-C.X)==-1?-1:1;
                ledge=goal;
                Commit(goal);
                StormStage.Play("Stormtide/Gravel",C,.64f);
                StormStage.Fx("Stormtide/Flashpoint",goal,-PI*.5f,.82f);
            }
            Brake(.64f);
            Prime(Smooth((f+23)/20f));
        } else if(f<15) {
            if(f==0) {
                Seat=C;
                Aim=UnitVector(ledge-Local(37,36)-C);
                StormLimb.Reach(Lord,0,17,1.16f);
                StormStage.Play("Stormtide/Chomp",C,.72f);
                Sync();
            }
            var end=ledge-Local(37,36);
            Speed=Mix(Seat,end,Pow((f+1)/15f,1.54f))-C;
            Arm();
        } else {
            if(f==15) {
                Speed=Vector2.Zero;
                StormStage.Hit("Stormtide/Throat","Stormtide/Rupture",ledge,-Vector2.UnitY,1.43f,3.8f);
                foreach(int sign in Edges) {
                    StormRound.Fire(Lord,StormAmmo.Slag,ledge+X(sign*6,-13),X(sign*(6.6f+.52f*Mode),0),12,86,1.02f,.176f,0,3);
                    if(Phase>0)StormRound.Fire(Lord,StormAmmo.Ember,ledge-X(0,17),X(sign*6,-7.85f),7,83,.94f,.254f);
                }
            }
            if(f<43) { Brake(.37f); Open(1.38f); }
            else Glide(P+Local(-231,-146),13.2f,.14f);
            if(f>=77-Mode*3) Begin(Phase!=0?Overtake:Smelt);
        }
    }
    static readonly int[] Edges={-1,1};

    internal override bool Collides(Vector2 p,Vector2 half)
    {
        var snout=C+JawAxis*38;
        return Touch && (StormMath.Test(p,half,C-Speed,snout,Radius) ||
            StormMath.Test(p,half,snout-Speed,snout,19));
    }
    internal override bool Limb(int key,out Vector2 a,out Vector2 b,out float r)
    {
        a=Shoulder;
        b=Claw;
        r=15;
        return Act==Quarry && Time>=Rip && Time<Rip+17;
    }

    protected override void Write(BinaryWriter w)
    {
        w.Write((byte)ruin);w.Write((byte)approach);w.Write((byte)distanceTicks);w.Write((byte)recoil);w.Write(sheltered);w.Write(detached);
        w.Write(height);w.Write(arch);w.Write(chin);w.Write(rake);w.Write(stretch);w.Write(pant);
        w.Write(ledge.X);w.Write(ledge.Y);w.Write(spark.X);w.Write(spark.Y);
        WriteSpine(w);
    }
    protected override void Read(BinaryReader r)
    {
        ruin=r.ReadByte();approach=r.ReadByte();distanceTicks=r.ReadByte();recoil=r.ReadByte();sheltered=r.ReadBoolean();detached=r.ReadBoolean();
        height=r.ReadSingle();arch=r.ReadSingle();chin=r.ReadSingle();rake=r.ReadSingle();stretch=r.ReadSingle();pant=r.ReadSingle();
        ledge=new(r.ReadSingle(),r.ReadSingle());spark=new(r.ReadSingle(),r.ReadSingle());
        ReadSpine(r);
    }
}
