using System;
using Microsoft.Xna.Framework;
using static System.MathF;

namespace Aftertides;

internal sealed partial class SoundingGlass
{
    const int Ford=7, Strait=8;
    int AfterMirror=>Form switch {1=>Ford,2=>Strait,_=>Plunge};

    // A high pass lays down a moving ford. The vacant column walks a
    // tile group per beat. No row pursues the player after it appears.
    void CrossWells()
    {
        const int start=31, step=37, delay=35;
        if(Time<start) {
            Look();
            GlideAt(X(-cross*362,-194),46,.28f);
            if(Time==12)StormStage.Play("Stormtide/Glisten",Pupil,.78f);
        }
        int elapsed=Time-start;
        if(elapsed==0) {
            casting=Course;
            cross=Running?RunTo:Side;
            Commit(InterceptShelf(Estimate(delay,587,.54f)));
            Sync();
        }
        if(elapsed<0)return;
        int row=elapsed/step, t=elapsed%step;
        if(row<3) {
            float u=elapsed/(3f*step);
            GlideAt(X(cross*(773*u-392),-176-112*Sin(PI*u)),47,.27f);
            Prime(Gate(Time-t,Time-t+10,Time-t+18,Time-t+31));
            if(t==0) {
                // A sustained flight may have left the first bank behind.
                var centre=InterceptShelf(Estimate(delay+2,677,.56f));
                int hole=cross*(row-1);
                lure=centre+X(148*hole,0);
                for(int j=-3;j<=3;j++) {
                    if(j==hole || (Countered && Abs(j-hole)==1))continue;
                    var foot=Surface(centre+X(148*j,20));
                    Underwell.Raise(Lord,foot,delay,1,Phase);
                }
                StormStage.Play("Stormtide/Sink",lure,.77f);
                Sync();
            }
            if(t==17 && !Countered) {
                // Shards peel away from the banks, never down the gap.
                var origin=Tip(-cross);
                for(int s=-1;s<=1;s+=2) {
                    var d=UnitVector(lure+X(324*s,0)-origin);
                    for(int j=0;j<3;j++)
                        StormRound.Fire(Lord,StormAmmo.Shard,origin,
                            LaunchVelocity(d*(10+2*j)+X(s*j*2,0),casting*.56f),8,68,1,delay:7);
                }
                StormStage.Hit("Stormtide/Prism","Stormtide/Spindle",origin,Vector2.UnitY,.94f,1.11f);
            }
        } else {
            Brake(.77f);
            Open(Countered?1.56f:1.2f);
            if(t>=26)Begin(Sailing && !Countered?Plunge:Volley);
        }
    }

    // One eye holds the far shore while the shell moves to the opposite
    // one. Reverse the sweep from the other side after the first closes.
    void PartingGaze()
    {
        int pass=Time/89;
        int t=Time%89;
        if(pass==0 && t==1) { cross=Running?RunTo:Side; Sync(); }
        int from=(pass==0?1:-1)*cross;
        if(pass<(Countered?1:2)) {
            GlideAt(X(-from*386,pass==0?-239:-103),49,.3f);
            Look(51);
            Prime(Gate(Time-t,Time-t+14,Time-t+19,Time-t+31));
            if(t==18) {
                var aim=Estimate(36,523,.56f);
                lure=aim+X(from*435,pass==0?-59:-105);
                Commit(lure);
                if(Host)GlassFan.Cast(Lord,Pupil,lure,-from,pass==0?-1:1,false,true);
                StormStage.Hit("Stormtide/Prism","Stormtide/Glisten",Pupil,UnitVector(lure-Pupil),1.2f,1);
                Sync();
            }
            if(t==54)Speed+=X(-from*12,-5);
        } else {
            Brake(.78f);
            if(t>=14)Open(1.44f);
            if(t>=35)Begin(Countered?Volley:Running?Cistern:Plunge);
        }
    }
}
