using System;
using Microsoft.Xna.Framework;
using Terraria;
using Aftertides.Effects;
using static System.MathF;
using A=Aftertides.FugueArt;
namespace Aftertides;

internal sealed partial class Maestro
{
    float Collapse=>OnStage && Muted?Gate(ShotAt+1,ShotAt+9,ShotAt+37,ShotAt+63):0;
    float PressGrip=>OnStage && Act==Press?Gate(DrawAt-15,DrawAt+8,Thrust+travel+1,Thrust+travel+17):0;
    float HornDraw=>OnStage && Act==Stop?
        Gate(Elevate-8,ReadAt-15,ShotAt+1,ShotAt+12):0;
    float RackLift=>!OnStage?0:Act switch {
        Stop=>Gate(-3,16,Elevate+3,Elevate+29),
        Press=>travel==0?0:Gate(Thrust+travel-4,Thrust+travel+10,Thrust+travel+16,Thrust+travel+33),
        Duet or Tutti=>Max(BatonLift(-1),BatonLift(1)),
        Canon or Counterpoint=>Charge,
        Full=>Gate(-6,Lift-2,Lift+(Bars-1)*BeatLength+AirTime+5,Lift+(Bars-1)*BeatLength+AirTime+52),
        _=>0
    };
    float Bob=>Sin(Gait)*4.6f+weight*.57f;
    float Roll=>sway*.076f+Tilt;
    Vector2 Brow=>C+X(sway*6,Bob+39*Collapse-8*pressure);
    Vector2 Nozzle(Vector2 centre)=>centre+Barrel+Aim*47;

    // The conductor lifts his wrist on the intake and plays the actual
    // downbeat at the ivory tip. All three places (cue, flash and first
    // collision sample) read this same pose at its own time, including lag.
    void Gesture(int s,Vector2 centre,out Vector2 wrist,out Vector2 axis)
    {
        float wave=Sin(Gait+s);
        float prepare=0,whip=0;
        if(OnStage && Act is Duet or Tutti) {
            prepare=BatonLift(s);whip=BatonCut(s);
        } else if(OnStage && Act is Canon or Counterpoint) {
            bool principal=s==LeadHand;
            int stroke=Downstroke+(principal?0:13);
            float strength=principal?1:Countered?.08f:.68f;
            prepare=Gate(stroke-38,stroke-14,stroke-9,stroke+1)*strength;
            whip=Gate(stroke-6,stroke,stroke+4,stroke+17)*strength;
        } else if(OnStage && Act==Full) {
            int t=PulseTime+AirTime;
            bool rear=s!=(Time<PulseTime?Face:hand);
            if(rear)t-=AirTime;
            prepare=Gate(t-AirTime-7,t-11,t-7,t+1)*(rear?.71f:1);
            whip=Gate(t-7,t,t+4,t+17)*(rear?.68f:1);
        }
        var angle=.22f+.18f*wave-.13f*s*weight/16-1.32f*prepare+.38f*whip+.48f*Collapse;
        axis=X(s*Cos(angle),Sin(angle));
        wrist=centre+X(s*(138+7*wave+32*prepare+67*whip-35*Collapse),
            40+12*Cos(Gait+s)+weight-112*prepare-31*whip+24*Collapse);
        if(Act==Full && whip>0 && s==hand && Time>=PulseTime) {
            var through=Mark+stream*1.2f-wrist;
            through.X=s*Max(93,through.X*s);
            axis=UnitVector(Mix(axis,UnitVector(through),whip));
        }
    }
    Vector2 StickTip(int s,Vector2 centre)
    {
        Gesture(s,centre,out var limb,out var dir);
        return limb+dir*69;
    }
    protected override void Advance()
    {
        float lean=Math.Clamp(Speed.X*.012f,-.28f,.28f);
        float wind=0;
        if(OnStage) {
            switch(Act) {
                case Stop:
                    wind=HornDraw*(1-.63f*Gate(ShotAt,ShotAt+3,ShotAt+6,ShotAt+10));
                    lean+=hand*(-.093f*wind+.18f*Collapse);
                    break;
                case Answer:
                    wind=Gate(Now-18,Now-2,Now+LastKey-4,Now+LastKey+4);
                    lean+=hand*Down*wind*.086f;
                    break;
                case Press:
                    wind=PressGrip;
                    lean+=hand*(Cutting?.22f:-.13f)*wind;
                    break;
                case Duet: case Tutti:
                    wind=Charge;
                    lean+=Solo*.19f*(BatonCut(Solo)-Charge);
                    break;
                case Canon: case Counterpoint:
                    wind=Charge;
                    lean+=LeadHand*.23f*(Gate(Downstroke-3,Downstroke+4,Downstroke+8,Downstroke+21)-wind);
                    break;
                case Full:
                    wind=.27f+.73f*Charge;
                    lean+=hand*Gate(PulseTime,PulseTime+AirTime-5,PulseTime+AirTime,PulseTime+AirTime+8)*.132f;
                    break;
            }
        }
        pressure+=.38f*(wind-pressure);
        sway+=.11f*(Face-sway);
        Tilt+=.25f*(lean-Tilt);
        weight+=.21f*(Math.Clamp(-Speed.Y*.95f,-18,21)-weight);
        skirt+=.17f*(weight*1.73f-skirt);
        Gait=(Gait+.065f+.00175f*Speed.Length())%Tau;
        clasp+=.29f*((Dressed && Covered?1:0)-clasp);
        if(!OnStage)return;
        if(Muted && spark!=Turn && Time>=ShotAt+2 && Time<=ShotAt+8) {
            spark=Turn;
            StormStage.Hit("Stormtide/SplinterStop","Stormtide/SplitPipe",Seam,Aim,1.03f,3.1f);
            StormStage.Fx("Stormtide/Backfire",C+Speed+X(hand*78,-34),Aim.ToRotation(),.89f);
        }
        if(Act==Full && Time==PulseTime+AirTime)PlayBeat();
        if(Act is Duet or Tutti)StrikeBeat();
        if(Act is Canon or Counterpoint)CueBank();
        if(!EffectManager.CanRun)return;
        if(Act==Stop && Time>=ReadAt-17 && Time<ShotAt) {
            var port=Nozzle(C+Speed);
            mist??=StormStage.Emit("Stormtide/WickAir",port,EffectRenderLayer.BehindProjectiles,7,Stamp+Turn);
            mist?.SetPosition(port).SetRotation(Aim.ToRotation()).SetScale(.68f+.38f*Charge);
        } else {mist?.Stop();mist=null;}
        if(Cutting) {
            void Plume(ref EffectInstance jet,Vector2 at,int s) {
                jet??=StormStage.Emit("Stormtide/PressureDrop",at,EffectRenderLayer.BehindNPCs,8,Stamp+Turn+s);
                jet?.SetPosition(at).SetRotation(Aim.ToRotation()).SetScale(new Vector3(1,s,1));
            }
            Plume(ref upperJet,lip,-1);
            Plume(ref lowerJet,lower,1);
        } else {
            upperJet?.Stop();upperJet=null;
            lowerJet?.Stop();lowerJet=null;
        }
    }

    // Each arm has a separate shoulder, elbow and travelling flex. Orient
    // the local sections to the tangent so suckers don't flip on a lift.
    void Armature(StormPen p,int s,int arm,Vector2 end,float tension,Color lit)
    {
        bool plated=arm==1 || arm==2;
        var art=plated?A.Plate:A.Sucker;
        float size=plated?1.18f+tension*.21f:1.38f;
        float level=arm-1.5f;
        float phase=Gait+arm*1.46f+.62f*s;
        float wiggle=Sin(phase);
        var root=C+X(s*(36+arm*2),12+level*18+Bob*.67f);
        var elbow=root+X(s*(arm==3?5:43+12*wiggle),level*21+18+weight+Sin(phase+.5f)*14);
        var bend=end+X(s*(-34-12*tension),arm==0?-21:arm==3?36:16+Sin(phase-1)*22+skirt*.48f);
        if(arm==0)elbow+=X(-23*s,-28);
        // Little clearance behind folded trumpets. Shorten the elbow
        // before it could kink back through the wrist.
        float room=Smooth(((end.X-root.X)*s-20)/53);
        elbow=Mix(Vector2.Lerp(root,end,.33f)+X(-12*s,9*level),elbow,room);
        bend=Mix(Vector2.Lerp(root,end,.69f)+X(-11*s,7*level),bend,room);
        elbow=Mix(elbow,Vector2.Lerp(root,end,.39f)+X(0,31),tension*.79f);
        bend=Mix(bend,Vector2.Lerp(root,end,.77f)-X(0,12),tension*.94f);
        Vector2 Segment(float u)
        {
            float v=1-u;
            var pt=root*(v*v*v)+elbow*(3*v*v*u)+bend*(3*v*u*u)+end*(u*u*u);
            pt.Y+=4*u*v*room*(1-tension*.95f)*Sin(phase*2-5.4f*u)*(plated?6.9f:3);
            return pt;
        }
        const int count=14;
        int cols=(int)(art.Cut.Width*(plated?.64f:.66f));
        var a=root;
        for(int i=0;i<count;i++) {
            int x0=cols*i/count,x1=cols*(i+1)/count;
            var b=Segment(x1/(float)cols);
            var d=b-a;
            var cut=art.Cut;
            cut.X+=x0;cut.Width=x1-x0;
            var layer=new StormPart(cut,X(d.Length()+1.36f,art.Size.Y*size),X(.5f,.5f),default);
            p.Part(layer,(a+b)*.5f,d.ToRotation()+(s<0?PI:0),face:-s,tint:lit);
            a=b;
        }
    }

    void Trumpet(StormPen p,int s,bool high)
    {
        float off=high?-1:1;
        var lit=high?new Color(206,192,201):new Color(242,224,227);
        float d=Sin(Gait-.8f*s+off);
        float fold=1-.19f*PressGrip-.13f*Collapse;
        float angle=.61f*off+.21f*d+Collapse*.8f;
        var axis=X(s*Cos(angle),Sin(angle));
        var bell=C+X(s*(144+16*d)*fold,off*(103+9*d+(high?24:0))+13+weight+34*Collapse);
        float scale=.83f,draw=0,load=0;
        if(OnStage && Act==Stop && high && s==hand) {
            float q=HornDraw;
            draw=q;
            scale+=.55f*q;
            axis=UnitVector(Mix(axis,Aim,q));
            bell=Mix(bell,Nozzle(C),q);
            if(Time<ShotAt)load=Charge;
            if(Time>ShotAt && !broken) {
                float reply=Gate(ShotAt+1,Falling+6,LastAnswer,LastAnswer+16);
                draw=reply;
                bell=Mix(bell,Upper(s,C),reply);
                axis=UnitVector(Mix(axis,UnitVector(Mark+stream*3-bell),reply));
                int count=(Time-Falling+EchoStep-1)/EchoStep;
                if(count%2==1)load=Charge;
            }
        } else if(OnStage && Act==Answer && s==hand) {
            float pull=Gate(0,CutIn-17,CutIn+(Sections-1)*Pulse+LastKey,CutIn+(Sections-1)*Pulse+LastKey+18);
            int t=Time-Now;
            bool main=high==(Down==1);
            var end=high?Upper(s,C):Bass(s,C);
            var aim=UnitVector(Mark-end);
            if(main && t>=0 && t<=LastKey)aim=Aim.RotatedBy(s*Down*(t/(float)LastKey-.5f)*1.31f);
            if(!main && t>=0 && t<=LastKey)aim=UnitVector(Mark+stream*(t-7)-end);
            if(t< -17)aim=UnitVector(P-end);
            axis=UnitVector(Mix(axis,aim,pull));
            bell=Mix(bell,end,pull);
            draw=pull;
            if(t<0)load=Charge*(main?1:.76f);
            scale+=.25f*draw;
        }
        var wrist=bell-axis*(44.7f*scale);
        Armature(p,s,high?0:3,wrist,draw,lit);
        float theta=axis.ToRotation()+(s<0?PI:0);
        p.Part(A.Horn,wrist,theta,scale,face:-s,tint:Color.Lerp(lit,Color.White,draw));
        if(load>.001f)
            StormCue.DrawIn(p.Batch,bell-p.Camera,axis,scale*32,high?Ivory:Carmine,load);
    }
    void Wrist(StormPen p,int s,int index)
    {
        bool lead=index==1;
        float open=OnStage && Act==Press && s==hand?PressGrip:0;
        var lit=lead?Color.White:new Color(231,217,219);
        Gesture(s,C,out var end,out var dir);
        if(lead) {
            float w=Cos(Gait+s*.76f);
            float angle=-.32f+.4f*w;
            dir=X(s*Cos(angle),Sin(angle));
            end=C+X(s*(172+13*w-39*Collapse),-25+23*Sin(Gait+s)+skirt*.6f+65*Collapse);
            if(OnStage && Act is Full or Duet or Tutti)end=Mix(end,C+X(112*s,4+15*w),RackLift);
            if(OnStage && s==hand) {
                float tuck=Act==Stop?Gate(4,Elevate+8,ShotAt+1,ShotAt+22):
                    Act==Answer?Gate(0,CutIn-21,CutIn+(Sections-1)*Pulse+LastKey,CutIn+(Sections-1)*Pulse+LastKey+18):0;
                end=Mix(end,C+X(s*(122+12*w),1+10*Sin(Gait)),tuck);
            }
        }
        if(open>0) {
            float brace=Gate(DrawAt-15,DrawAt-2,DrawAt,DrawAt+9);
            end+=X(-26*s,lead?-93:72)*brace;
            if(Time>=DrawAt) {
                float reach=open*Ease(DrawAt,DrawAt+10);
                var contact=lead?lip:lower;
                if(travel>0 && Time>=Thrust+travel)contact+=C-passTo;
                end=Mix(end,contact,reach);
                dir=UnitVector(Mix(dir,Aim,reach));
            }
        }
        float tension=Max(open,!lead && Act==Full?Charge:0);
        Armature(p,s,index,end,tension,lit);
        float theta=dir.ToRotation()+(s<0?PI:0);
        if(!lead) {
            float size=1-open;
            p.Part(A.Baton,end,theta,size,face:-s);
            if(OnStage && (Act==Full && s==hand || Act is Duet or Tutti && Playing(s)) && Charge>.01f)
                StormCue.DrawIn(p.Batch,StickTip(s,C)-p.Camera,dir,34,Carmine,Charge);
        }
        if(lead || open>.01f) {
            float scale=lead?.76f+open*.51f:open*1.27f;
            p.Part(A.Cuff,end,theta+s*PI/2,scale,face:-s,tint:Color.Lerp(lit,Color.White,open));
            p.Shine(end,open>.5f?Ivory:Honey,open*.75f,33);
        }
        if(open>0 && Time<Thrust)
            StormCue.DrawIn(p.Batch,end-p.Camera,dir,47,Honey,Charge);
    }

    void FloatValve(StormPen p)
    {
        if(!Dressed)return;
        float begin=Ease(Elevate,Elevate+12);
        float balance=Gate(Elevate,Elevate+9,Elevate+14,Elevate+24);
        float fall=broken?Ease(ShotAt+1,ShotAt+13):Ease(LastAnswer+9,LastAnswer+20);
        float q=begin*(1-fall);
        float theta=-hand*(.44f*balance+.73f*fall);
        float brightness=Math.Clamp(clasp+(broken?.21f:0),0,1);
        var head=chest-X(0,31*q).RotatedBy(theta);
        var scale=.83f+.17f*q;
        p.Part(A.Organ,head,theta,scale,face:-1,opacity:q);
        var pivot=chest+X(hand*15,4).RotatedBy(theta);
        int age=Time-ShotAt-2;
        if(broken && age>0) {
            pivot+=Aim*(age*4.8f)+X(0,age*(-5.4f+.36f*age));
            theta+=hand*age*.32f;
        }
        p.Part(A.Key,pivot,theta+hand*(.76f*brightness-.39f),.99f*scale,face:hand,opacity:q);
        var near=chest+X(-hand*15,0);
        p.Shine(near,Color.Lerp(Honey,Ivory,brightness),q*(.34f+brightness*.55f),37);
        if(Time<ShotAt) {
            if(brightness>.04f)
                StormCue.Incandesce(p.Batch,near-p.Camera,Ivory,brightness*q,26);
        } else if(!broken) {
            int count=(Time-Falling+EchoStep-1)/EchoStep;
            if(count%2==0 && Time<=LastAnswer)
                StormCue.DrawIn(p.Batch,chest-p.Camera,UnitVector(Mark+stream*3-chest),42,Carmine,Charge);
        }
    }

    protected override void Paint(StormPen p)
    {
        float lifted=RackLift;
        var neck=C+X(sway*2,Bob+42+Collapse*19);
        var peak=Brow;
        var turn=Roll;
        var rank=C+X(-3*sway,44+Bob-12*lifted+17*Collapse);
        var rack=turn*.43f;
        float height=.79f+lifted*.43f;
        if(Act==Press && lifted>0)
            rank=Mix(rank,C+X(0,-88)+X(0,112*height).RotatedBy(rack),lifted);
        p.Part(A.Bourdon,rank,rack,face:-1,
            stretch:X(.92f+.13f*lifted,height),tint:new Color(217,207,230));
        if(Act==Press && travel!=0 && Time>=Thrust+travel)
            StormCue.DrawIn(p.Batch,C+X(0,-88)-p.Camera,UnitVector(Mark-C),43,Ivory,Charge);
        for(int s=-1;s<=1;s+=2) {
            Trumpet(p,s,true);
            Trumpet(p,s,false);
            Wrist(p,s,1);
            Wrist(p,s,2);
        }
        p.Part(A.Jabot,neck,turn*.67f,face:-1,stretch:X(1+.04f*Sin(Gait),1+skirt*.007f));
        for(int s=-1;s<=1;s+=2) {
            var corner=peak+X(42*s,4).RotatedBy(turn);
            p.Part(s<0?A.MantleL:A.MantleR,corner,
                turn+s*(.058f*Sin(Gait+s*.4f)+.014f*skirt-.29f*pressure),face:-1);
        }
        p.Part(A.Mask,peak,turn,face:-1,stretch:X(1+.03f*pressure,1-.06f*pressure));
        if(pressure>.07f || Collapse>.05f)
            p.Part(A.Beak,peak+X(.5f,27+pressure*5+Collapse*8).RotatedBy(turn),turn,face:-1);
        for(int s=-1;s<=1;s+=2) {
            var iris=peak+X(s*23+sway*2,5).RotatedBy(turn);
            p.Shine(iris,Collapse>.38f?Honey:Ivory,.22f+.47f*Charge,19);
        }
        p.Shine(neck,Honey,.16f+.76f*Collapse,32);
        FloatValve(p);
    }
}
