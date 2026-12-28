using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;

namespace Aftertides;

internal sealed partial class SecondHand
{
    const int ShoalStop=7,SplitSecond=8;
    const int ReadCut=52,SealAt=61,CutAt=82,GlideTicks=22;
    bool Slicing=>Act==SplitSecond && Time>=CutAt && Time<CutAt+GlideTicks && Touch;

    // Stagger the actual fin strokes, but align the STOP and RETURN of
    // every scale. Their path remains in world space as the player moves.
    void Shed(int beat)
    {
        int side=(beat%2==0?1:-1)*Hand;
        int travel=SealAt-Time;
        int wait=(Act==SplitSecond?119:94)-SealAt;
        var origin=FinTip(side);
        // Sample once per wing beat. The centre of the school stays open.
        var centre=Estimate(travel,484,.68f);
        int limit=Countered?3:4;
        for(int i=1;i<=limit;i++) {
            float height=(i*64+29+beat*11)*side;
            var dest=centre+X(Hand*(beat*111-108),height);
            var speed=LimitLength((dest-origin)/travel,26);
            TimeGrain.Release(Lord,origin,speed,travel,wait,8.6f);
        }
        StormStage.Hit("Stormtide/Wingbeat","Stormtide/Brittle",origin,
            UnitVector(centre-origin),1.02f,.8f);
    }

    void Pendulum()
    {
        bool dash=Act==SplitSecond;
        if(Time<ReadCut) {
            Face=Hand;
            // P2 banks high over the line. P3 comes in low and cuts it.
            GlideAt(X(-Hand*409,dash?-96:-229),49,.32f);
            if(Time==11)StormStage.Play("Stormtide/FanIntake",C,.74f);
            if(Time is 23 or 29 or 35 or 41)Shed((Time-23)/6);
        } else if(Time<CutAt) {
            if(Time==ReadCut) {
                stream=Course;
                Commit(Estimate(CutAt-Time+10,711,.76f));
                Aim=UnitVector(Mark-C);
                Face=Aim.X<0?-1:1;
                StormStage.Play("Stormtide/LatchFin",C,.87f);
            }
            Brake(.52f);
            Prime(Ease(ReadCut,CutAt-5));
            if(Time==SealAt)StormStage.Hit("Stormtide/Hibernate","Stormtide/Standstill",Jaw,Aim,1.1f,1.36f);
        } else if(Time<CutAt+GlideTicks) {
            int frame=Time-CutAt;
            if(frame==0) {
                from=C;
                other=dash?C+Aim*Math.Clamp(Vector2.Dot(Mark-C,Aim)+302,486,1032):
                    Mark+X(Face*385,-242);
                if(!dash)other.Y=Min(other.Y,from.Y+44);
                StormStage.Hit("Stormtide/Outrush","Stormtide/SurgeIn",Jaw,Aim,dash?1.5f:1,2.62f);
                Sync();
            }
            float u=(frame+1f)/GlideTicks;
            var next=Mix(from,other,u*(.68f+.32f*u));
            if(dash)Arm();
            else next.Y-=76*Sin(u*PI);
            Speed=next-C;
            if(!dash) {
                Aim=UnitVector(Speed);
                // The torso is folded away from the lane. The blue
                // school falls from the leading fin, not the old mark.
                if(frame%4==2 && (frame!=10 || !Countered)) {
                    var fin=FinTip(1);
                    for(int k=-1;k<=1;k++)
                        StormRound.Fire(Lord,StormAmmo.Fry,fin,
                            X(Face*(k*5+1),12-Abs(k)*2),7.6f,76,1,delay:12);
                }
            }
        } else {
            int post=Time-CutAt-GlideTicks;
            if(post==0) {
                Speed*=.13f;
                StormStage.Play("Stormtide/GlassBrake",C,.85f);
            }
            if(post<12)Brake(.78f);
            else {Look(65);GlideAt(X(-Side*384,-148),46,.24f);}
            // At the second release the body stays out of contact.
            if(post==15 && dash && !Countered) {
                var d=UnitVector(Mark-Jaw);
                for(int i=-5;i<=5;i++)if(Abs(i)>1)
                    StormRound.Fire(Lord,StormAmmo.Fry,Jaw,d.RotatedBy(i*.23f)*14,8,84,1,delay:9);
                StormStage.Hit("Stormtide/Gorge","Stormtide/Shoalfall",Jaw,d,1.16f,1.46f);
            }
            if(post>17)Open(Countered?1.61f:1.21f);
            if(post>=(dash?60:39)) {
                if(Countered)Begin(Shoal);
                else if(Running || Sailing)Begin(Passage);
                else Begin(dash?Hunt:Shoal);
            }
        }
    }
}
