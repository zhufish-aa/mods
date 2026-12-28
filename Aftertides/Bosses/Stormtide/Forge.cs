using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;

namespace Aftertides;

internal sealed partial class AshBearer
{
    const int Relay=7, Anvil=8;
    const int PinAt=29, Drop=PinAt+30, Crash=Drop+16;
    int Spread=>Countered?138:93;
    // Fliers invite a short coal curtain before the dive. A broken mask
    // leaves the two hands farther apart and cannot ignite the floor.
    int AfterLamp=>Form switch {
        1=>Relay, 2 when Flying && !Countered=>Rain, 2=>Anvil, _=>Strike
    };
    const int Stride=50;
    int PalmIndex=>Time/Stride;
    int PalmTime=>Time%Stride;
    int Casts=>Countered?2:3;

    Sleeve ForgePose(int side,Sleeve rest)
    {
        if(Act==Relay) {
            if(PalmIndex>=Casts || side!=carrier)return rest;
            float up=Gate(Time-PalmTime,Time-PalmTime+12,Time-PalmTime+20,Time-PalmTime+38);
            float send=Smooth(Ratio(12,19,PalmTime));
            return new(rest.Cuff+X(side*(58*send-22),-up*(71+29*send)),side,side*up*(send-.58f));
        }
        float lift=Gate(3,PinAt,Drop-7,Drop+4);
        float punch=Gate(Drop-5,Crash-5,Crash+4,Crash+28);
        float angle=side*(1.46f*punch-.54f*lift);
        var final=X(side*Spread,86)-X(side*27.17f,-.14f).RotatedBy(angle);
        var at=Mix(rest.Cuff,X(side*64,-109),lift);
        return new(Mix(at,final,punch),side,angle,Time>7 && Time<Crash+21);
    }

    // Each flame travels from the currently lifted palm. The previous
    // explosion has left the inside lane before the next descent.
    void PassEmbers()
    {
        int row=PalmIndex,t=PalmTime;
        if(row>=Casts) {
            Brake(.79f);
            if(t>=19)Open(Countered?1.57f:1.24f);
            if(t>=44)Begin(Running && !Countered?Strike:Furnace);
            return;
        }
        if(t==0 || Time==1) {
            carrier=(row%2==0?1:-1)*Hand;
            StormStage.Play("Stormtide/Inhale",C,.62f);
        }
        Look();
        if(t<17)GlideAt(X(Hand*(row-1)*262,-203-43*(row%2)),44,.27f);
        else if(t==17) {
            var root=Socket(carrier);
            var target=Estimate(46,697,.66f)+X(carrier*125,0);
            float floor=StormMath.FloorAt(target.X,Target.Bottom.Y-18,21,203);
            if(float.IsFinite(floor))target.Y=Min(target.Y+26,floor-17);
            var high=target+X(119*carrier,-295);
            Commit(target);
            FallingSun.Cast(Lord,root,high,target,32,22,carrier);
            StormStage.Hit("Stormtide/Match","Stormtide/Handful",root,UnitVector(high-root),1.09f,1.2f);
            Speed-=UnitVector(high-root)*8;
        } else GlideAt(X(Hand*(row-.55f)*258,-193),35,.19f);
        Prime(Gate(Time-t,Time-t+13,Time-t+18,Time-t+29));
    }

    void TwinImpact()
    {
        if(Time<PinAt) {
            Look();
            GlideAt(X(-Hand*78,-290),51,.32f);
            if(Time==8)StormStage.Play("Stormtide/BellowsOpen",C,.74f);
        } else if(Time<Drop) {
            if(Time==PinAt) {
                var target=Estimate(Drop-PinAt+13,648,.67f);
                float floor=StormMath.FloorAt(target.X,Target.Bottom.Y-25,18,221);
                if(float.IsFinite(floor))target.Y=Min(target.Y+8,floor-19);
                Commit(target);
                StormStage.Play("Stormtide/Ingot",C,.88f);
            }
            // The landing stays put from the first glint under each fist.
            Glide(Mark-X(0,311),39,.3f);
            Prime(Ease(PinAt,Drop-5));
        } else if(Time<Crash) {
            if(Time==Drop) {
                Seat=C;
                StormLimb.Reach(Lord,3,Crash-Drop,1.28f);
                StormLimb.Reach(Lord,4,Crash-Drop,1.28f);
                StormStage.Play("Stormtide/Stroke",C);
                Sync();
            }
            hook=Knuckle(-1);
            lastFist=Knuckle(1);
            float u=(Time-Drop+1f)/(Crash-Drop);
            Speed=Mix(Seat,Mark-X(0,86),u*(.26f+.74f*u))-C;
        } else {
            if(Time==Crash) {
                Speed=X(0,-7);
                for(int side=-1;side<=1;side+=2) {
                    var at=Knuckle(side);
                    StormStage.Hit("Stormtide/Smite","Stormtide/ImpactIron",at,Vector2.UnitY,
                        1.28f,side<0?4.3f:0,side<0?.92f:.38f);
                    // The space between the fists is safe even at impact.
                    for(int i=0;i<6+Mode;i++) {
                        float a=-1.37f+1.57f*i/(5+Mode);
                        var v=X(side*Cos(a),Sin(a))*(12.6f+Mode+i%2);
                        StormRound.Fire(Lord,StormAmmo.Cinder,at,v,8,86,1,.19f,delay:5);
                    }
                    float floor=StormMath.FloorAt(at.X,at.Y,8,39);
                    if(!Countered && float.IsFinite(floor))
                        StormRound.Fire(Lord,StormAmmo.Oil,X(at.X,floor-12),X(14*side,0),12,60,1.04f);
                }
            } else Brake(.82f);
            Open(Countered?1.68f:1.31f);
            if(Time>=Crash+(Countered?57:33))Begin(Countered?Pyre:Strike);
        }
    }
}
