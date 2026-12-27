using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;

namespace Aftertides;

// 08. The roots are both shelter and ammunition. A player can take a bud
// out of the volley by standing at it. The other thorns still have weight.
internal sealed partial class Heartwood : StormFight
{
    const int Orchard=1, Box=2, Rattle=3, Fell=4;
    const int Seed=35;
    int BudTime=>Phase==0 ? 92 : 84;
    int Spring=>Seed+BudTime;
    int Throw=>Spring+28;
    int Hit=>Phase==0?48:40;
    int Hurl=>Phase==0?50:42;
    int Drop=>Phase==0?61:52;
    static readonly string[] Plants={"Plant","Pollen","Sprout","Bark","Shear","SeedSplit","RootFall","Sap","Knock"};
    protected override string[] Materials=>Plants;
    internal static readonly Color Resin=new(255,126,50);
    internal static readonly Color LiveSap=new(81,247,204);
    int graft, shown, flurry, pulse, wind, course;
    Vector2 lastFist, knuckle, surge, strike;
    internal Heartwood(TideLord lord):base(lord) { }
    internal int Graft=>graft;
    internal Vector2 Chest=>C+Local(3,1).RotatedBy(Tilt*Face);
    protected override int Opening()=>Orchard;
    protected override void Reset()
    {
        graft=shown=flurry=pulse=wind=course=0;
        lastFist=knuckle=surge=strike=C;
        hold=Vector2.Zero;
    }
    protected override void Entry()
    {
        Face=Side;
        var spot=Abs(V.X)>5.65f ? X(Math.Sign(V.X)*390,-162) : Local(-290,-175);
        Float(P+spot,25);
        if(Time==-31)StormStage.Play("Stormtide/Trunk",C,.63f);
    }
    void Float(Vector2 at,float max)
    {
        Glide(at,max,.195f,.142f);
        Tilt+=(Math.Clamp(.0102f*Face*Speed.X+.006f*Speed.Y,-.21f,.28f)-Tilt)*.18f;
    }
    protected override void Start()
    {
        if(Act!=Box) flurry=0;
        if(Act!=Rattle) pulse=0;
        if(Act==Orchard)graft=shown=0;
        Face=Hand;
        course=Running?RunTo:0;
        wind=0;
    }
    protected override void Conduct()
    {
        if(wind>0)wind--;
        switch(Act) {
            case Orchard: Sow();break;
            case Box: Strike();break;
            case Rattle: Scatter();break;
            case Fell: Hammer();break;
        }
    }
    // Synchronise with damage arbitration on the host, never give two
    // openings when two players tend opposite flowers on the same beat.
    internal void Answer(Vector2 at)
    {
        if(!Host || Act!=Orchard || graft>0 || Returning || Time<Spring || Time>=Throw)return;
        graft=Time;
        Speed=Local(-6,2.6f);
        surge=UnitVector(C-at);
        Sync();
        Cracked();
    }
    void Cracked()
    {
        if(!StormStage.Presents || shown==graft)return;
        shown=graft;
        StormStage.Hit("Stormtide/SeedSplit","Stormtide/Rend",Chest,surge,1.18f,2.86f);
    }
    void Sow()
    {
        if(graft>0) {
            Cracked();
            if(Time-graft<55)Open(1.51f);
            if(Time-graft<15) Speed=Speed*.875f+X(0,.29f);
            else Brake(.88f);
            Tilt+=(.37f*Gate(graft,graft+9,graft+37,graft+58)-Tilt)*.26f;
            if(Time-graft>=59) Begin(Box);
            return;
        }
        if(Time<Seed) {
            Float(P+Local(-275,-160-Ease(2,26)*47),21);
            Look();
            Prime(Ease(6,Seed-6));
            if(Time==11)StormStage.Play("Stormtide/Trunk",C);
        } else if(Time==Seed) {
            Commit(Lead(Running?37:8,216,.42f));
            StormStage.Play("Stormtide/Rustle",C,.87f);
            for(int i=-2;i<=2;i++) {
                var fist=HandPoint(i>0);
                float dx=i==0?0:(Abs(i)==1?105:242)*Math.Sign(i);
                var bed=StormMath.Foot(Mark+X(dx,0),46,92);
                BriarStand.Sow(Lord,fist,bed,i,BudTime,Phase);
            }
            StormStage.Fx("Stormtide/Plant",HandPoint(true),-.5f*PI,.77f);
            StormStage.Fx("Stormtide/Plant",HandPoint(false),-.5f*PI,.77f);
            Speed=Local(-1.8f,4.3f);
        } else if(Time<Spring+2) {
            if(Time<Seed+14)Brake(.91f);
            else {
                Look(95);
                var place=Mix(Mark,Lead(16,125),Ease(Seed+9,Spring)*.86f);
                Float(place+Local(-290,-127+18*Sin(Time*.073f)),14.3f);
            }
            Prime(.8f*Ease(Seed+26,Spring));
        } else if(Time<Throw) {
            if(Time==Spring+2) {
                Commit(Lead(28,223));
                Aim=UnitVector(Mark-Chest);
                StormStage.Play("Stormtide/Pith",C,.86f);
            }
            Brake(.79f);
            Prime(.81f+.19f*Ease(Spring+2,Throw));
            Tilt+=(-.17f-Tilt)*.14f;
        } else {
            if(Time==Throw) {
                Kernel(Chest,Aim,Phase==0?5:7,.234f,10.7f);
                Speed=-Aim*4.8f;
                wind=12;
            }
            Brake(.9f);
            Tilt*=.87f;
            if(Time>=Throw+25)Begin(Box);
        }
    }
    void Kernel(Vector2 origin,Vector2 dir,int total,float gap,float speed,float gravity=0)
    {
        StormStage.Hit("Stormtide/Shear","Stormtide/Capsule",origin,dir,.82f,1.71f);
        for(int i=0;i<total;i++) {
            float j=i-(total-1)*.5f;
            var course=dir.RotatedBy(j*gap);
            StormRound.Fire(Lord,StormAmmo.Kernel,origin+course*5,course*(speed+Phase*.53f+Mode*.4f-Abs(j)*.31f),7.6f,98,.97f,gravity);
        }
    }
    void Strike()
    {
        int go=Hit-flurry*8;
        if(Time<go-21) {
            Look(42);
            var goal=Lead(10,112)+Local(-227-flurry*34,-86-flurry*30);
            Float(goal,25.3f);
            if(Time==4)StormStage.Play("Stormtide/Wrench",C,.8f);
        } else if(Time<go) {
            if(Time==go-21) {
                Commit(Lead(Running?34:16,239,.68f));
                Look(27);
                Aim=UnitVector(Mark-C);
                if(Aim.X*Face<-.35f)Face=-Face;
                Sync();
            }
            Brake(.68f);
            Prime(Ease(go-21,go-4));
            Tilt+=(-.35f-Tilt)*.18f;
            if(Time==go-12)StormStage.Play("Stormtide/Crease",HandPoint(flurry==0),.85f);
        } else {
            int t=Time-go;
            if(t==0) {
                Seat=C;
                Aim=UnitVector(Mark-C);
                strike=C+Aim*Math.Clamp((Mark-C).Length()-45,58,441);
                course=(int)Math.Clamp(Ceiling(Vector2.Distance(C,strike)/(22+Mode+Phase)),8,23);
                Sync();
                StormLimb.Reach(Lord,flurry+1,course+6,1.21f);
                sleeve=StormStage.Fx("Stormtide/Knock",HandPoint(flurry==0),Aim.ToRotation());
                StormStage.Hit("Stormtide/Bark","Stormtide/Drive",HandPoint(flurry==0),Aim,1.02f,1.83f);
            }
            if(t<course) {
                float u=(t+1)/(float)course;
                Speed=Mix(Seat,strike,u*(.69f+.31f*u))-C;
                Arm(t>=3);
                Tilt+=(.36f-Tilt)*.4f;
            } else {
                if(t==course) {
                    Speed=-Aim*2.8f;
                    StormStage.Hit("Stormtide/RootFall","Stormtide/Woodcut",HandPoint(flurry==0),Aim,.87f,2.13f);
                }
                Brake(.87f);
                Tilt*=.93f;
                Open(1.15f);
                if(t>=course+(Phase==1 && flurry==0?15:25)) {
                    if(Phase==1 && flurry==0) { flurry++;Begin(Box); }
                    else Begin(Rattle);
                }
            }
        }
    }
    void Scatter()
    {
        int at=pulse==0?Hurl:33;
        if(Time<at-19) {
            Look(58);
            float above=pulse==0?-193:-91;
            var site=course==0?Local(-356,above):X(course*310,above);
            Float(P+site,27.4f);
            if(Time==7)StormStage.Play("Stormtide/Pith",HandPoint(pulse==0),.78f);
        } else if(Time<at) {
            if(Time==at-19) {
                Look(23);
                Commit(Lead(40,235,.59f));
                Aim=UnitVector(Mark-HandPoint(pulse==0));
                Sync();
            }
            Brake(.8f);
            Prime(Ease(at-19,at-4));
        } else {
            if(Time==at) {
                Vector2 source=HandPoint(pulse==0);
                Aim=UnitVector(Mark-source);
                int n=pulse==0?5+Phase*2:4+Phase*2;
                Kernel(source,Aim,n,pulse==0?.236f:.204f,11.4f);
                Speed= -Aim*5.3f;
                wind=10;
            }
            Brake(.9f);
            if(Time>=at+15+3*(1-Phase)) {
                if(pulse==0) {pulse++; Begin(Rattle);}
                else Begin(Fell);
            }
        }
    }
    void Hammer()
    {
        if(Time<Drop-24) {
            Look();
            Float(Lead(13,106)+Local(-119,-252),27.1f);
            if(Time==7)StormStage.Play("Stormtide/Trunk",C);
        } else if(Time<Drop) {
            if(Time==Drop-24) {
                var predicted=Lead(34,231,.33f);
                var bottom=StormMath.Foot(predicted,26,124);
                Commit(bottom-X(0,3));
                if(Abs(Mark.X-C.X)>14)Face=Math.Sign(Mark.X-C.X);
            }
            Brake(.69f);
            Prime(Ease(Drop-24,Drop-5));
            Tilt+=(-.24f-Tilt)*.18f;
        } else {
            int t=Time-Drop;
            if(t==0) {
                Seat=C;
                strike=Mark-Local(34,76);
                course=(int)Math.Clamp(Ceiling((strike-Seat).Length()/25),10,24);
                Aim=UnitVector(strike-Seat);
                Sync();
                StormLimb.Reach(Lord,3,course+5,1.32f);
                StormStage.Play("Stormtide/Drive",C);
            }
            if(t<course) {
                float u=(t+1)/(float)course;
                Speed=Mix(Seat,strike,u*(.28f+.72f*u))-C;
                Arm(t>=4);
                Tilt+=.23f*(.31f-Tilt);
            } else {
                if(t==course) {
                    Speed=X(0,-2.25f);
                    StormStage.Hit("Stormtide/RootFall","Stormtide/Bury",Mark,Vector2.UnitY,1.33f,3.9f);
                    foreach(int side in new[]{-1,1})
                        for(int i=1;i<=(Phase==0?3:4);i++) {
                            float offset=side*(65*i+7*i*i);
                            var at=StormMath.Foot(Mark+X(offset,-18),43,90);
                            BriarStand.Knock(Lord,at,i,Phase);
                        }
                }
                Brake(.89f);
                Tilt*=.94f;
                Open(1.23f);
                if(t>=course+55-Phase*6)Begin(Orchard);
            }
        }
    }
    protected override void Write(BinaryWriter w)
    {
        w.Write(graft);w.Write(flurry);w.Write(pulse);w.Write(wind);w.Write(course);
        Put(w,lastFist);Put(w,knuckle);Put(w,surge);Put(w,strike);Put(w,hold);
    }
    static void Put(BinaryWriter w,Vector2 v){w.Write(v.X);w.Write(v.Y);}
    protected override void Read(BinaryReader r)
    {
        graft=r.ReadInt32(); flurry=r.ReadInt32(); pulse=r.ReadInt32(); wind=r.ReadInt32(); course=r.ReadInt32();
        lastFist=Get(r);knuckle=Get(r);surge=Get(r);strike=Get(r);hold=Get(r);
    }
    static Vector2 Get(BinaryReader r)=>new(r.ReadSingle(),r.ReadSingle());
}
