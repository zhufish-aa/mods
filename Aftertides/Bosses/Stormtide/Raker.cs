using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
namespace Aftertides;

internal sealed partial class SecondHand
{
    int SchoolAt=>49-Phase*3-Mode;
    int SchoolStep=>52-4*Phase-2*Mode;
    int Schools=>Form==0?3+Phase:3;
    int FinNow=>Math.Clamp((Time-SchoolAt+SchoolStep-12)/SchoolStep,0,Schools-1);
    int FinTime=>SchoolAt+FinNow*SchoolStep;
    int FinFirst=>((FinNow+turns)%2==0?1:-1);
    // Broad lateral wing beats. One side shivers loose scales which
    // brake and come back. The other fin cuts straight through the
    // retreat path. There are deliberate omissions on both fronts.
    void Fold()
    {
        int brake=Time-SchoolAt-36+Phase*2;
        if(brake>=0 && brake%SchoolStep==0 && brake/SchoolStep<Schools)
            StormStage.Play("Stormtide/Brittle",C,.41f);
        int beat=FinTime;
        int side=FinFirst;
        if(Time<beat-21) {
            Flank(401,FinNow%2==0?-123:-218,46,.23f);
            return;
        }
        if(Time==beat-21) {
            stream=Course;
            var goal=Estimate(23,531,.8f);
            Commit(goal);Aim=UnitVector(goal-C);
            StormStage.Play("Stormtide/FanIntake",C,.72f);
        }
        if(Time<beat-12)Flank(388,FinNow%2==0?-123:-218,46,.29f);
        else if(Time<=beat+11)Strafe(0,.96f);
        else Flank(348,-131,44,.26f);
        Prime(Gate(beat-21,beat-5,beat+1,beat+12));
        if(Time==beat) {
            var at=FinTip(side);
            int n=6+Phase+Mode/2;
            var aim=UnitVector(Mark-at);
            int missing=side*Face*(FinNow%2==0?2:-2);
            for(int j=-n;j<=n;j++) {
                if(j==missing || j==missing+side*Face)continue;
                var axis=aim.RotatedBy(j*(1.17f/n));
                float fly=14.1f+.72f*Mode+Phase*.72f+Abs(j%2)*.86f;
                TimeGrain.Release(Lord,at,LaunchVelocity(axis*fly,stream*.82f),
                    38-Phase*2+2*(j%2),19-Phase+Math.Abs(j)%3);
            }
            StormStage.Hit("Stormtide/Wingbeat","Stormtide/FinTear",at,aim,1.11f,1.74f);
        }
        if(Time==beat+11) {
            var at=FinTip(-side);
            int n=5+Phase;
            var aim=UnitVector(Mark+stream*9+X(0,side*99)-at);
            for(int j=-n;j<=n;j++) {
                if(j==side*Face)continue;
                var angle=aim.RotatedBy(j*(1.23f/n));
                var velocity=angle*(14.6f+Mode+Phase*.9f);
                StormRound.Fire(Lord,StormAmmo.Fry,at,
                    LaunchVelocity(velocity,X(stream.X*.82f,stream.Y*.42f)),7.2f,99);
            }
            StormStage.Hit("Stormtide/Gorge","Stormtide/Slit",at,aim,.89f,1.2f,.68f);
        }
        if(Time>=SchoolAt+(Schools-1)*SchoolStep+51-Phase*3)Begin(Form==0?Passage:Reprise());
    }

    int FleeAt=>56-3*Phase-Mode;
    int RibStep=>45-Phase*3-Mode*2;
    int Packs=>Form==0?3+Phase:3;
    int Breach=>Math.Clamp((Time-FleeAt+RibStep-16)/RibStep,0,Packs-1);
    int Next=>FleeAt+Breach*RibStep;
    // Four gill slits in succession. The opening moves through the comb
    // instead of rotating four copies of an aimed fan. The next snap is
    // from the jaw and spawns the broad, slower part of the school.
    void RunDown()
    {
        int row=Breach;
        int t=Time-Next;
        int ascent=(row+turns)%2==0?-1:1;
        if(t< -18) {
            Flank(448,ascent==-1?-80:-246,47,.28f);
            return;
        }
        if(t==-18) {
            stream=Course;
            Commit(Estimate(23,602,.76f));
            Aim=UnitVector(Mark-C);
            StormStage.Play("Stormtide/IntakeGills",Jaw,.66f);
        }
        if(t< -8)Flank(386,ascent<0?-63:-202,46,.28f);
        else if(t<16)Strafe(ascent*6.6f,.95f);
        else if(t>=18)Flank(333,-153,47,.23f);
        Prime(Gate(Next-18,Next-4,Next,Next+14));
        if(t>=0 && t<12 && t%3==0) {
            int rib=t/3;
            var at=Gill(rib);
            int lanes=4+Phase;
            int gap=(row%3-1)*2;
            var core=Mark+X(0,19*ascent*(rib-1.5f));
            int travel=26-Mode-Phase;
            for(int i=-lanes;i<=lanes;i++) {
                if(i==gap || i==gap+ascent || (i+rib)%2!=0)continue;
                var target=core+X(0,i*(100-4*Phase));
                // At the crossing the opening spans two deliberately empty
                // lanes. A new direction after the inhale beats this read.
                var v=LaunchVelocity((target-at)/travel,
                    X(stream.X*.97f,stream.Y*.69f)*(1f+t*.85f/travel),36);
                StormRound.Fire(Lord,StormAmmo.Fry,at,v,7.2f,79,1.03f);
            }
            StormStage.Hit("Stormtide/Skipjack","Stormtide/Raker",at,
                UnitVector(core-at),.89f,.61f,rib==0?.68f:.39f);
        }
        if(t==15) {
            var at=Jaw;
            var aim=UnitVector(Mark+stream*13-at);
            int n=5+Phase+Mode/2;
            for(int i=-n;i<=n;i++) {
                if(i==-ascent*Face || i==-2*ascent*Face)continue;
                var dir=aim.RotatedBy(i*1.39f/n);
                TimeGrain.Release(Lord,at,LaunchVelocity(dir*(11.7f+Mode*.79f+Phase*.7f),
                    stream*.78f),40-Phase,15-Phase);
            }
            StormStage.Hit("Stormtide/Gorge","Stormtide/Shoalfall",at,aim,1.21f,2.36f);
            Speed=stream*.76f-aim*6;
        }
        if(Time>=FleeAt+(Packs-1)*RibStep+59-4*Phase)Begin(Phase==0?Barb:Reprise());
    }
}
