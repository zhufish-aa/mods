using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Aftertides.Effects;
using static System.MathF;
using A=Aftertides.LanternSaintArt;
namespace Aftertides;

internal sealed partial class AshBearer
{
    struct Sleeve
    {
        public Vector2 Cuff;
        public float Tilt;
        public int Face;
        public bool Closed;
        public Sleeve(Vector2 at,int face,float pitch,bool fist=false) {
            Cuff=at;Face=face;Tilt=pitch;Closed=fist;
        }
        public Vector2 Hand => Cuff+X(Face*(Closed?27.17f:25.19f),Closed?-.14f:1.43f).RotatedBy(Tilt);
    }
    readonly Sleeve[] hands=new Sleeve[2];
    float lag,hem,bow;
    Sleeve Idle(int side)=>new(X(side*(79+4*Cos(Gait)),1+Sin(Gait+.67f*side)*7),side,side*(.08f+.114f*Sin(Gait)));
    Sleeve Palm(int side)=>hands[(side+1)/2];
    Vector2 Fingers(int side)=>C+Palm(side).Hand;
    Vector2 Socket(int side)=>Fingers(side)+X(0,-23).RotatedBy(Palm(side).Tilt);
    Vector2 Knuckle(int side)=>C+Palm(side).Hand;
    Vector2 Collar=>C+X(0,-57.8f).RotatedBy(Tilt*Face);
    Vector2 Head=>Collar+X(Face*10,-17).RotatedBy(bow);
    float Burn=>state==Flight.Lift ? Ease(7,23):1;
    bool Carrying=>InPlay && state is Flight.Lift or Flight.Catch;
    bool InAir=>InPlay && state is Flight.Thrown or Flight.Answer;
    Sleeve Pose(int side)
    {
        var rest=Idle(side);
        if(Age<=0 || Returning)return rest;
        if(Act is Votive or Pyre)return LiftFire(side);
        if(Act is Relay or Anvil)return ForgePose(side,rest);
        if(Act==Offering) {
            if(Carrying && side==carrier) {
                int go=state==Flight.Lift?Toss:Second;
                float high=Smooth(Ratio(2,go-21,age));
                float swing=Smooth(Ratio(go-14,go-1,age));
                var at=Mix(X(side*73,5),X(side*71,-77),high);
                at=Mix(at,Local(86,-42)+Aim*15,swing);
                return new(at,swing>.48f?Face:side,-side*high*(.27f-.33f*swing));
            }
            if(state==Flight.Thrown && side==carrier) {
                var weight=Smooth(Ratio(3,21,age));
                return new(Mix(Local(91,-31)+Aim*13,rest.Cuff,weight),Face,Face*.45f*(1-weight));
            }
            if(state==Flight.Answer && side==-carrier && Intercept)
                return new(X(72*side,-53),side,-side*.1f);
            if(state==Flight.Broken) {
                float limp=1-Smooth(Ratio(34,66,age));
                float shock=1-Smooth(Ratio(3,17,age));
                return new(Mix(rest.Cuff,X(side*(46+47*shock),45-102*shock),limp),side,side*limp*(1.03f-1.34f*shock));
            }
            if(Unspent && side==-carrier) {
                var lift=Smooth(Ratio(0,RetortAt-8,age));
                var thrust=Smooth(Ratio(RetortAt-8,RetortAt-1,age));
                var at=Mix(rest.Cuff,X(77*side,-98),lift);
                at=Mix(at,Local(83,-40)+Aim*22,thrust);
                return new(at,thrust>.44f?Face:side,-side*.41f*lift+Face*.56f*thrust);
            }
            if(state==Flight.Lost) return new(X(side*55,26),side,side*.69f);
        }
        if(Act==Strike) {
            int t=Time-FistAt;
            if(side!=carrier)return new(X(side*55,17*Cos(t*.1f)),side,side*.38f);
            var goal=t< -24 ? UnitVector(D):Aim;
            float angle=Atan2(goal.Y,Abs(goal.X))*Face;
            if(t<0) {
                var wind=Ease(0,FistAt-13);
                var at=Mix(rest.Cuff,X(side*68,-51-23*(Chain%2)),wind);
                at=Mix(at,X(side*49,-83),Ease(FistAt-20,FistAt-6));
                return new(at,wind>.5f?Face:side,angle*wind,Time>5);
            }
            if(t<drive) {
                var offset=X(Face*27.17f,-.14f).RotatedBy(angle);
                return new(fist-C-Speed-offset,Face,angle,true);
            }
            float recover=Smooth(Ratio(3,19,t-drive));
            var locked=Mark-pivot-X(Face*27.17f,-.14f).RotatedBy(angle);
            return new(Mix(locked,rest.Cuff,recover),recover>.6f?side:Face,angle*(1-recover),recover<.81f);
        }
        if(Act==Rain) {
            if(side==-carrier && Counterstroke>=0) {
                float lockOn=Smooth(Ratio(0,7,Counterstroke));
                return new(Mix(rest.Cuff,X(side*80,-63),lockOn),side,-side*.31f*lockOn);
            }
            for(int k=0;k<Waves;k++) {
                int hit=LiftAt+k*Period;
                if(Time<hit-18 || Time>=hit+18 || carrier!=side)continue;
                float scoop=Gate(hit-18,hit-10,hit-9,hit-1);
                float cast=Gate(hit-10,hit-2,hit+4,hit+17);
                return new(rest.Cuff+X(side*(9*scoop-10*cast),46*scoop-102*cast),side,-side*.51f*cast);
            }
        }
        if(Act==Furnace) {
            for(int k=0;k<Rows;k++) {
                int top=k%2==0?1:-1;
                int strike=ClapAt+k*ClapPeriod+(top==side?0:7);
                if(Time<strike-24 || Time>=strike+13)continue;
                float roll=Gate(strike-24,strike-11,strike-5,strike+3);
                float push=Gate(strike-9,strike-1,strike+2,strike+13);
                float height=side==top?-92:38;
                var at=Mix(rest.Cuff,X(side*71,height),roll);
                at=Mix(at,Local(side==top?77:61,height+22),push);
                return new(at,push>.34f?Face:side,-side*.12f*roll+Face*.22f*push);
            }
        }
        return rest;
    }
    protected override void Advance()
    {
        Gait=(Gait+.083f+.002f*Speed.Length())%Tau;
        bool broken=InPlay && state==Flight.Broken;
        float slump=broken?Gate(started,started+9,started+41,started+66):0;
        float lunge=Act==Strike?Gate(FistAt-5,FistAt+3,FistAt+drive,FistAt+drive+14):0;
        float bowTo=Math.Clamp(Atan2(D.Y,Abs(D.X))*.32f,-.35f,.36f);
        Tilt+=(.012f*Sin(Gait)+Math.Clamp(-Speed.X*Face*.008f,-.115f,.16f)-.21f*lunge-.26f*slump-Tilt)*.32f;
        bow+=.32f*(Face*(bowTo+.44f*slump-.13f*Charge)-bow);
        lag+=.19f*(Math.Clamp(-Speed.X*1.06f,-23,23)-lag);
        hem+=.14f*(lag-hem);
        for(int s=-1;s<=1;s+=2) {
            var desired=Pose(s);
            var hand=Palm(s);
            bool exact=Act==Strike && s==carrier && Time>=FistAt && Time<FistAt+drive;
            float move=exact || Act==Anvil && Time>=Drop && Time<Crash?1:Act==Furnace?.81f:.51f;
            desired.Cuff=Mix(hand.Cuff,desired.Cuff,move);
            desired.Tilt=hand.Tilt+(desired.Tilt-hand.Tilt)*move;
            hands[(s+1)/2]=desired;
        }
        Echo();
        if(InAir) {
            bool back=state==Flight.Answer;
            if(smoke==null || !smoke.IsAlive() || back!=reflected) {
                smoke?.Stop();
                reflected=back;
                smoke=StormStage.Emit(back?"Stormtide/Return":"Stormtide/Wicklight",lamp,EffectRenderLayer.BehindNPCs,8,Body.whoAmI);
            }
            smoke?.SetPosition(lamp).SetRotation((lamp-before).SafeNormalize(Aim).ToRotation());
        } else {smoke?.Stop();smoke=null;}
        if(Act==Strike && Age>0 && Time>=FistAt && Time<FistAt+drive && !Returning) {
            jet??=StormStage.Emit("Stormtide/Blowback",fist,EffectRenderLayer.BehindNPCs,7,Body.whoAmI);
            var velocity=fist-lastFist;
            float length=Math.Clamp(velocity.Length()*.036f,.74f,1.72f);
            jet?.SetPosition(fist).SetRotation(velocity.ToRotation()).SetScale(new Vector3(length,1,1));
        } else {jet?.Stop();jet=null;}
    }
    void Drape(StormPen p)
    {
        // The brooch, cowl and collar are rigid. Delayed lateral inertia
        // only reaches the hem, in twelve bands of the original brocade.
        var cloth=A.Robe;
        int row=0;
        const int start=123;
        while(row<cloth.Cut.Height) {
            int height=row==0?start:Math.Min(13,cloth.Cut.Height-row);
            float f=Unit((row-start+5f)/(cloth.Cut.Height-start));
            float x=f*f*(hem+7*Sin(Gait-f*3));
            float y=(row/(float)cloth.Cut.Height-cloth.Pivot.Y)*cloth.Size.Y;
            var cut=cloth.Cut;
            cut.Y+=row;cut.Height=height;
            var strip=new StormPart(cut,X(cloth.Size.X,cloth.Size.Y*height/cloth.Cut.Height+.17f),X(cloth.Pivot.X,0),default);
            p.Part(strip,C+X(x,y).RotatedBy(Tilt*Face),Tilt*Face);
            row+=height;
        }
    }
    void ArmArt(StormPen p,int side,bool far)
    {
        var hand=Palm(side);
        var at=C+hand.Cuff;
        var joint=C+X(side*30,-41).RotatedBy(Tilt*Face);
        var tint=far?new Color(199,172,188):Color.White;
        p.Bone(A.Sleeve,joint,at,side,tint);
        p.Part(hand.Closed?A.Knuckles:A.Offering,at,hand.Tilt,face:hand.Face,tint:tint);
    }
    protected override void Paint(StormPen p)
    {
        int front=Unspent?-carrier:Age>0 && (Act is Strike or Offering or Rain)?carrier:Face;
        bool both=Age>0 && Act is Furnace or Votive or Pyre or Anvil or Relay;
        if(!both)ArmArt(p,-front,true);
        Drape(p);
        p.Part(A.Mask,Collar,bow);
        if(both)ArmArt(p,-front,false);
        ArmArt(p,front,false);
        if(Age<=0 || Returning)return;
        if(Carrying || InAir) {
            var pos=Carrying?Socket(carrier):lamp;
            bool back=state==Flight.Answer;
            var color=back?Ash:Orange;
            p.Part(A.Lamp,pos,Carrying?Palm(carrier).Tilt:roll,Carrying?.77f+.23f*Burn:1,face:-1,opacity:Burn);
            p.Shine(pos,color,(.58f+.36f*Charge)*Burn,41);
            if(Carrying)StormCue.DrawIn(p.Batch,pos-p.Camera,UnitVector(Mark-pos),31,Honey,Charge);
            else StormCue.Incandesce(p.Batch,pos-p.Camera,color,.74f,18);
        }
        if(Unspent && age<RetortAt)
            StormCue.DrawIn(p.Batch,Fingers(-carrier)-p.Camera,UnitVector(Mark-Fingers(-carrier)),38,Honey,Charge);
        if(InPlay && state==Flight.Broken && age<57)
            p.Shine(Head,Ash,.37f+.22f*Sin(age*.2f),37);
        if(Act==Relay && Charge>0)p.Shine(Socket(carrier),Orange,Charge*.79f,39);
        if(Act==Anvil && Time>=PinAt && Time<Drop) {
            for(int s=-1;s<=1;s+=2) {
                var goal=Mark+X(s*Spread,0);
                StormCue.DrawIn(p.Batch,Knuckle(s)-p.Camera,UnitVector(goal-Knuckle(s)),38,Orange,Charge);
                StormCue.Pool(p.Batch,goal-p.Camera+X(0,13),47,Honey,Charge);
            }
        }
        if(Act==Strike && Time<FistAt && Charge>0) {
            StormCue.DrawIn(p.Batch,Fingers(carrier)-p.Camera,Aim,34,Orange,Charge);
            StormCue.Incandesce(p.Batch,Mark-p.Camera,Orange,Charge,23);
        }
        if(Act==Rain && Counterstroke is >=0 and <12)
            StormCue.DrawIn(p.Batch,Fingers(-carrier)-p.Camera,
                UnitVector(Mark+X(0,-147)-Fingers(-carrier)),34,Honey,Counterstroke/11f);
        if(Act==Rain && Charge>0)StormCue.Incandesce(p.Batch,Socket(carrier)-p.Camera,Orange,Charge,30);
        if(Act is Votive or Pyre)for(int s=-1;s<=1;s+=2)
            StormCue.Incandesce(p.Batch,Fingers(s)-p.Camera,Orange,Heave,39);
        if(Act==Furnace && Charge>0)for(int s=-1;s<=1;s+=2)
            StormCue.DrawIn(p.Batch,Fingers(s)-p.Camera,Aim,34,Honey,Charge);
    }
    internal override void Protect(Vector2 camera)
    {
        base.Protect(camera);
        if(InAir)CuePocket.Guard(before-camera,lamp-camera,27,.98f);
        if(Act==Strike && Time>=FistAt && Time<FistAt+drive)CuePocket.Guard(lastFist-camera,fist-camera,32,.96f);
    }
    protected override void Write(BinaryWriter w)
    {
        w.Write((byte)state);w.Write((short)started);w.Write((byte)delay);w.Write((byte)count);
        w.Write((sbyte)carrier);w.Write((byte)drive);
        void Pin(Vector2 p){w.Write(p.X);w.Write(p.Y);}
        Pin(lamp);Pin(before);Pin(start);Pin(end);Pin(pivot);Pin(hook);Pin(lastFist);Pin(fist);Pin(pier);Pin(stream);
        w.Write(loft);w.Write(roll);w.Write(hem);w.Write(lag);w.Write(bow);
        foreach(var arm in hands) {
            Pin(arm.Cuff);w.Write(arm.Tilt);w.Write((sbyte)arm.Face);w.Write(arm.Closed);
        }
    }
    protected override void Read(BinaryReader r)
    {
        state=(Flight)r.ReadByte();started=r.ReadInt16();delay=r.ReadByte();count=r.ReadByte();
        carrier=r.ReadSByte();drive=r.ReadByte();
        Vector2 Pin()=>new(r.ReadSingle(),r.ReadSingle());
        lamp=Pin();before=Pin();start=Pin();end=Pin();pivot=Pin();hook=Pin();lastFist=Pin();fist=Pin();pier=Pin();stream=Pin();
        loft=r.ReadSingle();roll=r.ReadSingle();hem=r.ReadSingle();lag=r.ReadSingle();bow=r.ReadSingle();
        for(int i=0;i<2;i++) {
            var point=Pin();float pitch=r.ReadSingle();
            hands[i]=new(point,r.ReadSByte(),pitch,r.ReadBoolean());
        }
    }
}
