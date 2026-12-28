using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
namespace Aftertides;

internal sealed partial class SecondHand
{
    int LungeAt=>(Chain==0?64:48)-Phase*4-Mode*2;
    int Delayed=>21-2*Phase-Mode;
    int ReturnAt=>LungeAt+sweep+Delayed;
    bool Cutting=>Alive && Act==Passage && sweep>0 && (Time>=LungeAt && Time<LungeAt+sweep ||
        Time>=ReturnAt && Time<ReturnAt+sweep);
    internal bool Retreating=>Cutting && Time>=ReturnAt;
    internal Vector2 PlungeStart=>from;
    internal Vector2 PlungeEnd=>other;

    // He dives *through* the mark. His wings flare, then the animal swims
    // backwards through precisely the same water, tail first. A player can
    // keep moving through the open side instead of clearing new aim points.
    void Reverse()
    {
        int lockAt=LungeAt-(Chain==0?25:20);
        if(Time<lockAt) {
            Flank(462,Chain==0?-207:94,49,.27f);
            if(Time==lockAt-14)StormStage.Play("Stormtide/CatchAir",C,.76f);
        } else if(Time<LungeAt) {
            if(Time==lockAt) {
                stream=Course;
                var crossing=Estimate(LungeAt-lockAt+13,826,.82f);
                Commit(crossing);
                Aim=UnitVector(crossing-(C+stream*(LungeAt-lockAt)*.69f));
                Face=Aim.X<0?-1:1;
                StormStage.Play("Stormtide/LatchFin",C,.76f);
            }
            Prime(Ease(lockAt,LungeAt-5));
            // Keep the chosen bearing throughout the 25-frame tell.
            // Brake the approach if the player changes course. The ray
            // must not flip 180 degrees at the start of contact.
            if(Distance>472 && Vector2.Dot(D,stream-Course)<0)
                DriftWith(Course+LimitLength(D*.038f,22),.41f);
            else Coast(.69f);
        } else if(Time==LungeAt) {
            from=C;
            var way=Mark-from;
            float projection=Vector2.Dot(way,Aim);
            // A full-length return is still a return. A fast initial run
            // compresses the crossing in time, never in world space.
            float rush=Smooth(Ratio(7,18,Max(stream.Length(),Course.Length())));
            // Overrunning the mark produces a shorter cut in the original
            // direction, followed by the same telegraphed reverse.
            float reach=Math.Clamp(projection+319+Phase*31,424,1080);
            sweep=(int)Math.Clamp(Ceiling(reach/(34+Mode*1.5f+Phase*2.3f+12*rush)),10,29-9*rush);
            other=from+Aim*reach;
            StormStage.Hit("Stormtide/Outrush","Stormtide/SurgeIn",Jaw,Aim,1.06f,2.88f);
            Sync();
        }
        if(Time<LungeAt||sweep==0)return;
        bool back=Time>=ReturnAt;
        int tick=Time-(back?ReturnAt:LungeAt);
        if(tick<sweep) {
            if(tick==0 && back) {
                StormStage.Hit("Stormtide/Spur","Stormtide/SurgeOut",Spike,-Aim,1.12f,3.23f);
                Sync();
            }
            float f=(tick+1f)/sweep;
            // A short compression and release, with the reverse leg
            // sampling the exact same points in opposite order.
            if(back)f=1-f;
            float weight=f*.68f+.32f*Smooth(f);
            Speed=Mix(from,other,weight)-C;
            Arm();
            if(!back && tick%2==1) {
                var across=X(-Aim.Y,Aim.X);
                int lane=tick/2;
                var pos=C+Speed;
                // Two regiments leave the flank, a window on each face.
                // Omit the arch over the read point on the initial pass.
                if(tick>sweep/2-2 && tick<sweep/2+2)return;
                for(int s=-1;s<=1;s+=2) {
                    if(s*Face>0 && lane==1)continue;
                    var v=across*(s*(8.8f+Mode+.77f*Phase))+Aim*(lane%2==0?3.2f:-2.5f);
                    StormRound.Fire(Lord,StormAmmo.Fry,pos+across*(s*15),v,7.15f,79,.96f,delay:7);
                }
            }
            if(back && tick==sweep/2) {
                var at=C+Speed;
                var v=UnitVector(Mark-at);
                int n=6+Phase;
                for(int j=-n;j<=n;j++) if(j!=-Face && j!=-2*Face) {
                    var shot=v.RotatedBy(1.51f*j/n)*(16.1f+Mode);
                    StormRound.Fire(Lord,StormAmmo.Fry,at,
                        LaunchVelocity(shot,stream*.8f),7.55f,104,1,delay:6);
                }
                StormStage.Hit("Stormtide/Wingbeat","Stormtide/Downbeat",at,v,.93f,1.3f);
            }
        } else if(!back) {
            Speed=other-C;
            if(tick==sweep) {
                stream=Course;
                Commit(Estimate(Delayed+sweep*.5f,650,.78f));
                StormStage.Hit("Stormtide/Hibernate","Stormtide/GlassBrake",Jaw,Aim,1.14f,1.41f);
                Sync();
            }
            Prime(Ease(LungeAt+sweep,ReturnAt-3));
        } else {
            int t=tick-sweep;
            if(t==0) {
                Speed=Aim*4.7f;
                StormStage.Play("Stormtide/Slough",C,.67f);
            }
            if(Distance>543 || t>8)GlideAt(X((Distance>620?-Side:FarSide)*337,-162),56,.36f);
            else Brake(.72f);
            if(t<21)Open(1.25f);
            if(t>=27-Phase*3) {
                if(Phase==2 && Chain==0 && turns%2==0) {
                    Chain=1;
                    Begin(Passage);
                } else Begin(Form==0?Hunt:Reprise());
            }
        }
    }
    internal override float Radius=>24;
    internal override bool Collides(Vector2 p,Vector2 half)
    {
        if(!Touch)return false;
        // Only the armoured trunk cuts. Decorative outer fins and the
        // long flexible tail are never hidden contact damage.
        var lead=Aim*(Retreating?-1:1);
        return StormMath.Test(p,half,C-Speed-lead*53,C+lead*57,Radius);
    }
    internal override void Protect(Vector2 camera)
    {
        base.Protect(camera);
        if(Cutting || Slicing)CuePocket.Guard(C-Aim*66-camera,C+Aim*68-camera,31,.97f);
        if(Cast)CuePocket.Guard(previous-camera,point-camera,31,.99f);
    }
}
