using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
namespace Aftertides;

internal sealed partial class Maestro
{
    int CutIn=>55-Phase*4-Mode;
    int Pulse=>56-Phase*3-Mode*2;
    int Sections=>Form==0?3+Phase:Form==1?3:2;
    int Hits=>6+Phase+Mode;
    int LastKey=>3*(Hits-1);
    int Verse=>Math.Clamp((Time-CutIn+Pulse-LastKey-1)/Pulse,0,Sections-1);
    int Now=>CutIn+Verse*Pulse;
    int Down=>Verse%2==0?1:-1;
    Vector2 Upper(int s,Vector2 origin)=>origin+X(178*s,-77);
    Vector2 Bass(int s,Vector2 origin)=>origin+X(157*s,85);

    // The hand aims once. The entire animal plunges or rises in recoil
    // as it plays. That translation spaces each row in the broadside.
    void Staccato()
    {
        int row=Verse;
        int t=Time-Now;
        int up=Down;
        if(t< -17) {
            Station(477,up>0?-186:18,54);
            hand=Face;
            return;
        }
        if(t==-17) {
            hand=Face=Side;
            stream=Course;
            Commit(Estimate(25,687,.73f));
            Aim=UnitVector(Mark-C);
            StormStage.Play("Stormtide/PistonSet",C,.71f);
        }
        if(t<0) {
            Station(468,up>0?-179:6,55);
            Prime(Ease(Now-17,Now-2));
            return;
        }
        if(t==0) {
            var muzzle=up>0?Upper(hand,C):Bass(hand,C);
            Aim=UnitVector(Mark-muzzle+X(0,-up*95));
            // A vertical dive by the target mustn't turn the held
            // shoulder inside out while the mouths are already firing.
            if(Aim.X*hand<.32f)Aim=UnitVector(X(hand*.45f,Aim.Y));
            Sync();
        }
        if(t<=LastKey) {
            float plunge=up*(9+2.7f*Cos(PI*t/LastKey));
            if(Distance>538)DriftWith(Course+LimitLength(D*.043f,27),.48f);
            else DriftWith(stream*.94f+X(0,plunge),.46f);
            if(t%3==0) {
                int key=t/3;
                var pos=up>0?Upper(hand,C+Speed):Bass(hand,C+Speed);
                int gap=Hits/2+((row%3) switch {0=>-1,1=>1,_=>0});
                if(key!=gap) {
                    float angle=hand*up*(key/(Hits-1f)-.5f)*1.31f;
                    var axis=Aim.RotatedBy(angle);
                    // Offset pairs travel along the pressure gradient.
                    // They are not a full-circle pattern centred on the boss.
                    int toes=1+(Phase==2 || (key+row)%2==0?1:0);
                    for(int j=0;j<toes;j++) {
                        var d=axis.RotatedBy(j*up*hand*.64f);
                        var v=LaunchVelocity(d*(16.7f+Mode+Phase-j*3.6f),
                            stream*(j==0?.87f:.69f),35);
                        StormRound.Fire(Lord,j==0?StormAmmo.Reed:StormAmmo.Ruby,pos,v,j==0?7.3f:9.3f,
                            106,j==0?.99f:1.13f);
                    }
                    StormStage.Hit("Stormtide/Tongue","Stormtide/Crackle",pos,axis,.81f,key%3==0?.77f:0,key%3==0?.74f:.39f);
                }
                if(key==2 || key==Hits-2) {
                    var mouth=up>0?Bass(hand,C+Speed):Upper(hand,C+Speed);
                    var sight=UnitVector(Mark+stream*(t-7)-mouth);
                    int n=5+Mode+Phase;
                    for(int i=0;i<n;i++) {
                        if(i==(key==2?2:n-2))continue;
                        var dir=sight.RotatedBy(up*hand*(i/(n-1f)-.59f)*1.93f);
                        StormRound.Fire(Lord,StormAmmo.Ruby,mouth,LaunchVelocity(dir*(12.2f+Mode+.72f*Phase),stream*.73f),8.9f,109,1.075f);
                    }
                    StormStage.Hit("Stormtide/Sforzando","Stormtide/SpitValve",mouth,sight,1,1.84f,.69f);
                }
            }
        } else Station(336,-112);
        if(Time>=CutIn+(Sections-1)*Pulse+LastKey+26-2*Phase)Begin(Form==0?Press:Reprise());
    }

    int Thrust=>(Chain==0?67:50)-4*Phase-2*Mode;
    int DrawAt=>Thrust-(Chain==0?26:21);
    bool Cutting=>OnStage && Act==Press && travel>0 && Time>=Thrust && Time<Thrust+travel;
    float OpeningWidth=>110-Phase*13-Mode*4;
    internal int Contraction=>Thrust;
    internal override bool Limb(int part,out Vector2 a,out Vector2 b,out float radius)
    {
        radius=24;
        a=part==0?oldLip:oldLower;
        b=part==0?lip:lower;
        return Cutting && (uint)part<2;
    }
    // Only the iron ends are armed. A deliberate path runs between
    // the valves; the robe and all eight tentacles are harmless.
    void Pinch(Vector2 origin,float along,out Vector2 high,out Vector2 low)
    {
        var radial=X(-Aim.Y,Aim.X)*hand;
        float aperture=OpeningWidth+58*(1-Smooth(along*1.89f))+26*Smooth((along-.76f)*4.18f);
        var reach=origin+Aim*(133+38*Smooth(along*2.4f));
        high=reach-radial*aperture;
        low=reach+radial*aperture;
    }
    void Scissor()
    {
        if(Time<DrawAt) {
            GlideAt(X(FarSide*534,Chain==0?-162:-48),51,.31f);
            Look(42);hand=Face;
            if(Time==DrawAt-18)StormStage.Play("Stormtide/ArmourSet",C,.66f);
            return;
        }
        if(Time==DrawAt) {
            hand=Face=Side;
            stream=Course;
            var target=Estimate(Thrust-DrawAt+10,738,.65f);
            Commit(target);
            var arc=Mark-(C+stream*((Thrust-DrawAt)*.79f));
            Aim=UnitVector(X(hand*Max(158,arc.X*hand),Math.Clamp(arc.Y,-264,264)));
            StormStage.Play("Stormtide/DoubleLatch",C,.8f);
        }
        if(Time<Thrust) {
            if(Distance>506 && Vector2.Dot(D,stream-Course)<0)
                DriftWith(Course+LimitLength(D*.042f,23),.41f);
            else DriftWith(stream*.79f,.46f);
            Prime(Ease(DrawAt,Thrust-3));
            Pinch(C+Speed,0,out lip,out lower);
            return;
        }
        int tick=Time-Thrust;
        if(tick==0) {
            passFrom=C;
            float length=Math.Clamp(Vector2.Dot(Mark-C,Aim)+304,454,1138);
            passTo=passFrom+Aim*length;
            travel=(int)Math.Clamp(Ceiling(length/(33+Mode*2+Phase*2.35f)),11,31);
            Pinch(C,0,out lip,out lower);
            StormLimb.Reach(Lord,0,travel,1.23f);
            StormLimb.Reach(Lord,1,travel,1.23f);
            StormStage.Hit("Stormtide/BowStroke","Stormtide/WindPunch",lip,Aim,1.17f,3.55f);
            StormStage.Fx("Stormtide/BowStroke",lower,Aim.ToRotation(),1.17f);
            Sync();
        }
        if(tick<travel) {
            float along=(tick+1f)/travel;
            float run=.8f*along+.2f*Smooth(along);
            Speed=Mix(passFrom,passTo,run)-C;
            oldLip=lip;oldLower=lower;
            Pinch(C+Speed,along,out lip,out lower);
            if(tick==travel/2) {
                StormStage.Hit("Stormtide/CopperSeal","Stormtide/BiteDown",lip,Aim,1,2.24f);
                StormStage.Fx("Stormtide/CopperSeal",lower,Aim.ToRotation());
            }
            if(tick%2==1) {
                var radial=X(-Aim.Y,Aim.X);
                for(int s=-1;s<=1;s+=2) {
                    var v=radial*(s*hand*(10.1f+Mode+Phase))+Aim*(tick%4==1?4.2f:-3.1f);
                    StormRound.Fire(Lord,StormAmmo.Reed,s==-1?lip:lower,v,7.7f,87,1,delay:5);
                }
            }
        } else {
            int t=tick-travel;
            if(t==0) {
                Speed=Aim*8;
                stream=Course;
                Commit(Estimate(25,610,.74f));
                StormStage.Play("Stormtide/DrawBell",C,.69f);
            }
            if(t<10 && Distance<598)Brake(.73f);
            else Station(315,-92,53);
            if(t<16)Prime(Ease(Thrust+travel,Thrust+travel+14));
            if(t==16) {
                int count=6+Phase+Mode;
                var pos=C+Speed+X(0,-88);
                var chase=UnitVector(Mark-pos);
                for(int i=-count;i<=count;i++) {
                    if(i==hand||i==2*hand)continue;
                    var d=chase.RotatedBy(i*1.56f/count);
                    StormRound.Fire(Lord,StormAmmo.Reed,pos,LaunchVelocity(d*(14.8f+Mode+.87f*Phase),stream*.78f),7.55f,104);
                }
                StormStage.Hit("Stormtide/Vent","Stormtide/SpitHorn",pos,chase,1.08f,2.6f);
            }
            if(t<29)Open(1.21f);
            if(t>=38-Phase*4) {
                if(Chain==0 && (Phase==2 || Phase==1 && round%2==0)) {
                    ++Chain;Begin(Press);
                } else Begin(Form switch {1=>Duet,2=>Counterpoint,_=>Full});
            }
        }
    }
}
