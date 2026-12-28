using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Aftertides.Effects;
using static System.MathF;

namespace Aftertides;

// 12. The copper lamp is a physical part of the actor until it leaves his
// palm. It has ONE position, even in the frame where an arrow bats it back.
// The body is harmless. Only the committed fist and the outgoing lamp hit.
internal sealed partial class AshBearer : StormFight
{
    const int Votive=5, Pyre=6;
    const int Offering=1, Strike=2, Rain=3, Furnace=4;
    enum Flight:byte { Lift, Thrown, Answer, Catch, Broken, Lost }
    static readonly string[] Kilns={"RedSun","Wildfire","Slipfire",
        "Clinker","Match","Kindle","Wicklight","Blowback","Smite","Hearth",
        "Unmask","Spill","HotAir","Singe","CastIron","Bellows","Return"};
    protected override string[] Materials=>Kilns;
    internal static readonly Color Red=new(255,83,26),Orange=new(255,154,38),
        Honey=new(255,219,120),Ash=new(151,240,219);
    internal AshBearer(TideLord owner):base(owner){}

    Flight state;
    int started,delay,count,carrier,drive;
    int age=>Time-started;
    int RetortAt=>24-Phase-Mode;
    // When the lantern cracks in open air the empty hand can still cast.
    // Pier is a stable part of the original flight, including on rejoin.
    bool Unspent=>InPlay && state==Flight.Lost && pier.Y==end.Y;
    int Toss=>67-Phase*4-Mode*2;
    int Second=>36-Phase*4-Mode;
    int FistAt=>(Chain==0?53:45)-Phase*3-Mode;
    int Extra=>Phase>=2?2:1;
    bool InPlay=>Act==Offering && Age>0 && !Returning;
    internal bool FlyingLamp=>InPlay && state==Flight.Thrown;
    internal Vector2 Lantern=>lamp;
    internal int Reflections=>count;
    internal int LaunchTime=>Toss;
    Vector2 lamp,before,start,end,pivot,hook,lastFist,fist,pier,stream;
    protected override int AfterChase()=>Form!=0 ? Offering : Act switch {Offering=>Strike,Strike=>Rain,Rain=>Furnace,_=>Offering};
    float loft, roll;
    EffectInstance smoke,jet;
    bool reflected;
    int lastEvent=-1;

    protected override int Opening()=>Offering;
    protected override int Reprise()=>Phase==1?Votive:Pyre;
    protected override void Reset()
    {
        state=Flight.Lift;
        started=delay=count=drive=0;
        carrier=Face;
        lastEvent=-1;
        loft=roll=0;
        lamp=before=start=end=pivot=hook=lastFist=fist=pier=C;
        stream=Vector2.Zero;
        hands[0]=Idle(-1);hands[1]=Idle(1);
        hem=lag=bow=0;
    }
    protected override void Release()
    {
        smoke?.Stop(); jet?.Stop();
        smoke=jet=null;
    }
    protected override void Entry()
    {
        Look(28);
        GlideAt(X(FarSide*371,-155),42,.2f);
        if(Time==-31)StormStage.Play("Stormtide/Procession",C,.67f);
    }
    protected override void Start()
    {
        Release();
        Face=Hand;
        started=delay=drive=count=0;
        state=Flight.Lift;
        carrier=Face;
        roll=loft=0;
        if(Act!=Strike)Chain=0;
        if(Act==Strike)carrier=Chain%2==0?Face:-Face;
    }
    protected override void Conduct()
    {
        switch(Act) {
            case Votive: case Pyre: Immolation();break;
            case Relay: PassEmbers();break;
            case Anvil: TwinImpact();break;
            case Offering: Rally();break;
            case Strike: Hammer();break;
            case Rain: Coals();break;
            case Furnace: Bellows();break;
        }
    }
    void To(Flight next)
    {
        started=Time;
        state=next;
        Sync();
    }
    void Approach(float distance,float height,float cap)
    {
        Look(33);
        int flank=Abs(Course.X)>7.4f ? FarSide:-Face;
        GlideAt(X(flank*(distance+91*WakeVelocity),-height),Sailing?46:cap,.25f);
    }
    void Rally()
    {
        switch(state) {
            case Flight.Lift:
            case Flight.Catch:
                bool second=state==Flight.Catch;
                int go=second?Second:Toss;
                if(age<go-(second?17:22)) {
                    if(Form==2 && !second)Approach(261,238,43);
                    else Approach(second?361:385,second?112:Form==1?87:149,second?29:24);
                    if(!second && age<19)carrier=Face;
                } else DriftWith(stream*.64f,.55f);
                if(age==go-(second?17:22)) {
                    Look(24);
                    // The hand points to this committed target for the
                    // entire last part of the wind-up. No tracking in flight.
                    stream=Course;
                    var goal=Estimate((second?17:22)+(Sailing?1:Running?8:4),686,.75f);
                    if(!Sailing && Vector2.Distance(goal,C)<153)goal=C+UnitVector(goal-C)*153;
                    Commit(goal);
                    Aim=UnitVector(Mark-C);
                }
                if(age==(second?6:go-30))
                    StormStage.Play("Stormtide/Latch",C,.63f);
                Prime(Smooth(Ratio(go-35,go-3,age)));
                if(age>=go)CastLamp(second);
                break;
            case Flight.Thrown:
                if(Distance>449 || Sailing)GlideAt(X(FarSide*308,-142),43,.23f);
                else Brake(.72f);
                before=lamp;
                float f=Unit(age/(float)delay);
                lamp=Mix(start,end,f)-X(0,4*loft*f*(1-f));
                roll+=.19f*Face;
                if(age==3 && age<delay)StormLimb.Reach(Lord,1,delay,1.13f);
                if(age>=delay) ShatterLamp();
                break;
            case Flight.Answer:
                if(Distance>596)GlideAt(X(FarSide*235,-134),45,.27f);
                else Brake(.48f);
                before=lamp;
                float q=Unit(age/(float)delay);
                end=(Intercept?Socket(-carrier):Head)+Speed;
                lamp=Mix(start,end,q)-X(0,4*loft*q*(1-q));
                roll-=.25f*Face;
                if(age>=delay) {
                    if(Intercept) {
                        carrier=-carrier;
                        Speed=-Local(4,-.4f);
                        To(Flight.Catch);
                    } else {
                        Countered=true;
                        Speed=-Local(12,3.1f);
                        To(Flight.Broken);
                    }
                }
                break;
            case Flight.Lost:
                if(Unspent) {
                    if(age<RetortAt)DriftWith(stream*.73f,.56f);
                    else GlideAt(X(FarSide*269,-142),43,.24f);
                    Prime(Smooth(Ratio(1,RetortAt-3,age))*(1-Smooth(Ratio(RetortAt-2,RetortAt+3,age))));
                    if(age==RetortAt)Retort();
                    if(age>=RetortAt+6)Begin(AfterLamp);
                } else {
                    if(Distance>416)GlideAt(X(FarSide*293,-160),42,.22f);
                    else Brake(.82f);
                    if(age>=27-Phase*4)Begin(AfterLamp);
                }
                break;
            case Flight.Broken:
                if(age>26 && Distance>560)GlideAt(X(FarSide*207,-119),44,.23f);
                else Brake(.81f);
                if(age<=60)Open(1.61f);
                if(age>=68)Begin(AfterLamp);
                break;
        }
    }
    bool Intercept=>Phase>0 && count==1;
    void CastLamp(bool second)
    {
        before=lamp=start=Socket(carrier);
        roll=-.39f*Face;
        Vector2 delta=Mark-start;
        var u=UnitVector(delta);
        float length=Max(198,delta.Length()+110);
        if(Abs(delta.X)<123 && delta.Y>0)length=Max(138,delta.Length()+80);
        int steps=(int)Math.Clamp(Ceiling(length/(12.7f+Phase*.86f+Mode*.55f+(second?1.7f:0))),17,55);
        var dest=start+u*length;
        if(stream.LengthSquared()>57) {
            // The lamp leaves a moving palm. Solve a finite intercept in
            // the launch frame. Subsequent changes in course are dodges.
            var carried=X(stream.X*.91f,stream.Y*.61f);
            var shot=LaunchVelocity(u*(15.3f+Mode*.9f+Phase+(second?1.8f:0)+Abs(stream.X)*.39f),carried,32);
            steps=(int)Math.Clamp(Ceiling(length/Max(10,(shot-carried).Length())),13,45);
            dest=start+shot*steps;
        }
        float arch=(second?14:25)*Math.Clamp(length/338,.52f,1.14f);
        // Sample this trajectory against the first actual support. An open
        // ocean also works: the lantern breaks in the air at its last point.
        delay=steps;
        end=dest;
        loft=arch;
        bool support=false;
        Vector2 prev=start;
        for(int i=1;i<=steps;i++) {
            float f=i/(float)steps;
            var p=Mix(start,dest,f)-X(0,4*arch*f*(1-f));
            float y=StormMath.FloorAt(p.X,prev.Y+13,1,Max(1,p.Y-prev.Y));
            if(p.Y>prev.Y && float.IsFinite(y)) {
                end=X(p.X,y-13);
                delay=i;
                // Reparameterising the parabolic flight to a shorter
                // interval scales the curvature by the squared fraction.
                loft=arch*f*f;
                support=true;
                break;
            }
            prev=p;
        }
        pier=support?end+X(0,13):end;
        To(Flight.Thrown);
        Speed=stream*.54f-u*3.4f;
        var target=StormEscort.Issue<ProcessionFlame>(Lord,lamp,end,Turn);
        if(Host && target==null) {
            // At the NPC cap do not turn a parry into an unblockable hit.
            To(Flight.Broken);
            return;
        }
    }
    internal void Answer(Vector2 at)
    {
        if(!FlyingLamp)return;
        // Remove the outgoing hit as soon as a weapon wins the
        // exchange, even if that projectile updated before the lamp.
        foreach(var q in Main.ActiveProjectiles)
            if(q.ModProjectile is StormLimb arm && arm.Belongs(Lord) && q.ai[1]==1)arm.Clear();
        ++count;
        before=lamp=start=at;
        float distance=Vector2.Distance(Head,at);
        delay=(int)Math.Clamp(Ceiling(distance/19.7f),12,32);
        loft=Math.Clamp(distance*.094f,8,47);
        To(Flight.Answer);
    }
    void ShatterLamp()
    {
        To(Flight.Lost);
        bool floor=pier.Y>lamp.Y+7;
        int per=4+Phase;
        for(int i=0;i<per;i++)foreach(int side in new[]{-1,1}) {
            var axis=Axis(-PI*.5f+side*(.25f+i*1.21f/Max(1,per-1)));
            var kick=LaunchVelocity(axis*(10.8f+Mode*.7f),stream*.51f);
            StormRound.Fire(Lord,StormAmmo.Cinder,lamp,kick,7.3f,119,.99f,.225f);
        }
        if(!floor) {
            // In the sky, the lower half bursts too. Offset their spacing
            // from the hot upper half and leave a long, readable break.
            int n=5+2*Phase;
            for(int i=0;i<n;i++) if(i!=n/2+Face) {
                var v=Axis(.21f+i*2.72f/(n-1))*(12+Mode);
                StormRound.Fire(Lord,StormAmmo.Wick,lamp,LaunchVelocity(v,stream*.68f),7.6f,104);
            }
        }
        if(!floor) {
            // A successful return skips the entire reply. A miss gives a
            // fresh tell, and a new direction fixed at the sound of glass.
            stream=Course;
            Look();
            Commit(Estimate(RetortAt+5,626,.76f));
            Aim=UnitVector(Mark-Fingers(-carrier));
        }
        if(floor)foreach(int sign in new[]{-1,1})
            StormRound.Fire(Lord,StormAmmo.Oil,pier-X(0,12),X(sign*(10.9f+Mode+.71f*Phase),0),12,65,1.06f);
    }
    void Retort()
    {
        var hand=Fingers(-carrier);
        var axis=UnitVector(Mark-hand);
        int count=4+Phase;
        int gap=-(count/2)*Face;
        for(int i=-count;i<=count;i++) {
            if(i==gap || i==gap-Face)continue;
            var v=axis.RotatedBy(i*(1.32f/count))*(15.4f+Mode+Phase*.52f);
            StormRound.Fire(Lord,StormAmmo.Wick,hand,LaunchVelocity(v,stream*.78f),7.45f,100,1.01f);
        }
        Speed=stream*.65f-axis*5.1f;
        StormStage.Hit("Stormtide/Bellows","Stormtide/Handful",hand,axis,1.05f,1.97f,.84f);
    }
    internal override bool Limb(int part,out Vector2 a,out Vector2 b,out float r)
    {
        if(part==1) {a=before;b=lamp;r=13;return FlyingLamp && age>=3;}
        if(part is 3 or 4) {
            a=part==3?hook:lastFist;
            b=Knuckle(part==3?-1:1);
            r=21;
            return Act==Anvil && Time>=Drop && Time<Crash && !Returning;
        }
        a=lastFist;b=fist;r=19;
        return Act==Strike && drive>0 && Time>=FistAt && Time<FistAt+drive && !Returning;
    }
    // Present events from the replicated state. Remote hits can interrupt
    // the throw between ticks and a late join must not replay old impacts.
    void Echo()
    {
        if(!InPlay || state==Flight.Lift || !StormStage.Presents)return;
        int evt=(Turn*64+count*8+(int)state);
        if(evt==lastEvent || age>6)return;
        lastEvent=evt;
        switch(state) {
            case Flight.Thrown:StormStage.Hit("Stormtide/HotAir","Stormtide/Sling",start,UnitVector(end-start),.64f,1.4f);break;
            case Flight.Answer:StormStage.Hit("Stormtide/Singe","Stormtide/ReturnCopper",start,UnitVector(Head-start),.94f,2.2f);break;
            case Flight.Catch:StormStage.Hit("Stormtide/CastIron","Stormtide/Gauntlet",end,-Aim,.82f,2.1f);break;
            case Flight.Broken:StormStage.Hit("Stormtide/Unmask","Stormtide/Porcelain",end,-Local(1,.25f),1.11f,4.5f);break;
            case Flight.Lost:StormStage.Hit("Stormtide/Spill","Stormtide/OilFire",lamp,-Vector2.UnitY,1.08f,3.4f);break;
        }
    }
}
