using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;

namespace Aftertides;

// 06. The lowered rack only attacks in front. A descending player can
// break the cap of ice on the withers and stop the hind-leg follow-up.
// Neither the player nor the map is moved to resolve a counter.
internal sealed partial class Hoarfrost : StormFight
{
    const int Run=1, Kick=2, Stampede=3, Cast=4, Bound=5, Buckle=6, Canter=7;
    internal static readonly Color Sleet=new(112,212,255);
    static readonly string[] Ice={"Crown","Hoof","Crust","Loose","Rime","Knuckle"};
    protected override string[] Materials=>Ice;
    int passage,landed,round,afterRun;
    bool charging,climbing;
    float hurdle,pace,beat;
    int Go=>Phase==0?54:47;
    float RushSpeed=>13.4f+.6f*Mode+Phase*1.8f;
    int Front=>Phase==0?54:48;
    int Shake=>Phase==0?48:40;
    int Leap=>Phase==0?44:37;
    internal Hoarfrost(TideLord owner):base(owner) { }
    protected override int Opening()=>Run;
    protected override void Reset()
    {
        round=passage=landed=afterRun=0;
        pace=beat=hurdle=0;
        charging=climbing=false;
    }
    protected override void Entry()
    {
        Look();
        Skate(P.X-Face*372,10,.83f,0,12);
        if(Time==-33)StormStage.Play("Stormtide/Rut",C,.66f);
    }
    protected override void Start()
    {
        Release();
        if(Act is not (Kick or Buckle))Face=Hand;
        passage=landed=-1;
        charging=climbing=false;
        if(Act==Run) { ++round;Chain=0; }
    }
    protected override void Conduct()
    {
        switch(Act) {
            case Run: ChargeLane();break;
            case Kick: BackKick();break;
            case Stampede: StrikeIce();break;
            case Cast: ShakeRack();break;
            case Bound: ClearDrift();break;
            case Buckle: Stumble();break;
            case Canter: Pursuit();break;
        }
    }
    // Do not spend the wind-up at the far end of a long bridge.
    // A canter cannot hurt and always comes BEFORE the visible warning.
    void Next(int next)
    {
        if(Abs(D.X)<465) { Begin(next);return; }
        afterRun=next;
        Begin(Canter);
    }
    void Pursuit()
    {
        Look(56);
        if(Abs(D.X)<245 || Time>=76) {
            Rest(3.7f);
            if(Abs(Speed.X)<5 || Time>=84)Begin(afterRun);
        } else Skate(P.X,23.5f+Phase,2.7f,0,16);
    }
    void Rest(float brake=1.25f)=>Skate(C.X,0,brake,0,0);
    void FrameSide(float near,float speed,float grip=.95f)
    {
        Look(46);
        Skate(P.X-Face*near,speed,grip,0,12);
    }
    void ChargeLane()
    {
        int a=Go;
        if(Time<a) {
            if(Time<a-25) FrameSide(Running && RunTo==Face?188:365,Running?19:13,Running?1.96f:.95f);
            else Rest(2);
            if(Time==a-26) {
                if(Abs(D.X)>28)Face=Side;
                float speed=Math.Clamp(V.X*Face,0,8);
                float pass=26+(Abs(D.X)+26*speed)/Max(5,RushSpeed-speed);
                Commit(Lead(Running && RunTo==Face?Min(94,pass):25,639,0));
            }
            Prime(Rise(8,a-6));
            if(Time==8 || Time==a-21) {
                StormStage.Play("Stormtide/Paw",C,.65f);
                StormStage.Fx("Stormtide/Hoof",Body.Bottom+Local(34,-1),0,.46f,mirror:-Face);
            }
            if(Time==a-15)StormStage.Play("Stormtide/Rut",C);
            if(Time==a-14)FreezeTip(3,.74f);
            return;
        }
        if(Time==a) {
            StormStage.Play("Stormtide/Sprint",C,.91f);
            StormLimb.Reach(Lord,1,92,1.16f);
            StormStage.Fx("Stormtide/Hoof",Body.Bottom-Local(45,0),0,1,mirror:-Face);
        }
        charging=true;
        // The rack never turns back when a player rolls through. The
        // first player to actually land on the ice earns the interruption.
        float along=(Mark.X-C.X)*Face;
        if(passage<0 && along<0)passage=Time;
        Skate(C.X+Face*216,RushSpeed,3.85f,0,12);
        if(Host && Time>a+2 && OnBack()) {
            Begin(Buckle);Scatter();return;
        }
        Arm();
        if((passage>=0 && Time>=passage+15) || Time>=a+78 || (Time>a+9 && Abs(Speed.X)<1)) {
            Arm(false);
            if(D.X*Face>104 || Abs(D.X)>525) {
                Chain=Bound;
                Next(Bound);
            } else Begin(Kick);
        }
    }
    bool OnBack()
    {
        var cap=Saddle;
        foreach(var p in Main.ActivePlayers) {
            if(p.dead || p.ghost || p.gravDir<0)continue;
            float fall=p.velocity.Y;
            if(fall<.14f)continue;
            float dx=(p.Center.X-cap.X)*Face,dy=p.Bottom.Y-cap.Y;
            if(dx>=-56 && dx<=44 && dy>=-5 && dy<=13+fall)return true;
        }
        return false;
    }
    void Scatter()
    {
        StormStage.Hit("Stormtide/Crust","Stormtide/Splinter",Saddle+X(0,6),Local(1,-.18f),1.04f,3.15f,.95f);
    }
    void Stumble()
    {
        if(Time==1 && !Host) Scatter();
        Rest(1.72f);
        if(Time==9) {
            StormStage.Play("Stormtide/Heel",C,.72f);
            StormStage.Fx("Stormtide/Hoof",Body.Bottom+Local(37,-3),0,.81f,mirror:Face);
        }
        if(Time<=62)Open(1.53f);
        if(Time>=74)Next(Stampede);
    }
    void BackKick()
    {
        // The raised hind pair aim up behind the deer. No firing through
        // the animal: a player that ran with it has already found the gap.
        Rest(1.9f);
        int back=Phase==0?36:31;
        if(Time==9) {
            Commit(Lead(14,145));
            StormStage.Play("Stormtide/Horn",C,.62f);
        }
        Prime(Gate(4,back-5,back,back+5));
        if(Time==back) {
            StormLimb.Reach(Lord,2,11,.93f);
            var foot=Hoof(false,false);
            var v=Mark-foot;
            var axis=UnitVector(X(-Face*Max(96,-Face*v.X),Math.Clamp(v.Y,-240,20)));
            StormStage.Hit("Stormtide/Loose","Stormtide/Heel",foot,axis,.96f,1.93f);
            int count=Phase==0?3:4;
            for(int i=0;i<count;i++)
                StormRound.Fire(Lord,StormAmmo.Needle,foot,axis.RotatedBy((i-.5f*(count-1))*.26)*(8.8f+Mode*.42f),7,96,.94f);
        }
        if(Time>=back+31)Next(Stampede);
    }
    void StrikeIce()
    {
        int a=Front;
        if(Time<a-31) FrameSide(Running && RunTo==Face?132:282,Running?16:11,1.51f);
        else Rest();
        if(Time==a-27)StormStage.Play("Stormtide/Horn",C);
        Prime(Gate(9,a-7,a,a+8));
        if(Time==a) {
            StormLimb.Reach(Lord,3,9,1.11f);
            var at=Hoof(true,false);
            StormStage.Hit("Stormtide/Hoof","Stormtide/Heel",at,Local(1,0),1.17f,3);
            // The stones skip in different strides. Their apexes separate
            // the low fast pair from the slower high pair on the next beat.
            for(int s=-1;s<=1;s+=2) {
                for(int j=0;j<2+Phase;j++) {
                    float pace=(10+Mode*.53f)-j*2.24f;
                    var u=X(s*pace,-3.75f-j*2.41f);
                    StormRound.Fire(Lord,StormAmmo.Hail,at+X(9*s,-13),u,9,125,1,.245f,2);
                }
            }
        }
        if(Time>a+8 && Time<a+29)Open(1.18f);
        if(Time>=a+36) {
            Chain=Flying || (round%2==0 && Phase>0)?Bound:Cast;
            Next(Chain);
        }
    }
    protected override void Write(BinaryWriter w)
    {
        w.Write(passage);w.Write(landed);w.Write(round);w.Write((byte)afterRun);w.Write(charging);w.Write(climbing);
        w.Write(hurdle);w.Write(pace);w.Write(beat);
    }
    protected override void Read(BinaryReader r)
    {
        passage=r.ReadInt32();landed=r.ReadInt32();round=r.ReadInt32();afterRun=r.ReadByte();
        charging=r.ReadBoolean();climbing=r.ReadBoolean();
        hurdle=r.ReadSingle();pace=r.ReadSingle();beat=r.ReadSingle();
    }
}
