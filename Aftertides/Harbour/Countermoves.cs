using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace Aftertides;

public abstract partial class SeaWarden
{
    // Show the complete move set once. On subsequent passes, watch a
    // player's route during the opening volley. The authority chooses
    // a single response for the whole exchange. No input inspection,
    // homing on a dodge, or changing a move while the telegraph is up.
    enum Course : byte { Opening, Close, Intercept }
    Course course;
    int Pass => Kind switch {
        KeeperKind.Captain or KeeperKind.Moray => 4,
        KeeperKind.Cruiser or KeeperKind.Clock => 3,
        _ => 0
    };
    int Leg => Pass>0 ? Beat%Pass : 0;
    bool Counter => course!=Course.Opening && Leg!=0;
    bool Pursuing => course==Course.Intercept && Leg!=0;
    int observed=-1,aloft;
    Vector2 routeMin,routeMax;

    // A long skybridge is a very different fight from short dodges on
    // deck. Only a sustained, uninterrupted run warrants a pass ahead.
    // Track displacement, never controls, and send the decision only.
    int runner=-1, strides, crossing, pursuitTicks;
    float lastX;
    void WatchRun(Player player)
    {
        float dx=player.Center.X-lastX;
        lastX=player.Center.X;
        if(runner!=player.whoAmI || Math.Abs(dx) is <2.5f or >18f)strides=0;
        else {
            int sign=Math.Sign(dx);
            strides=sign*Math.Min(120,1+Math.Max(0,sign*strides));
        }
        runner=player.whoAmI;
        if(T!=0)return;
        bool fast=Math.Abs(strides)>=72 && Math.Abs(dx)>4.3f;
        bool marching=Pattern==Move.Chime && Math.Abs(strides)>=100;
        crossing=fast || marching ? Math.Sign(strides) : 0;
    }

    bool Flanking => crossing!=0 && Pattern is Move.Cleave or Move.Dive or Move.Broadside
        or Move.Drop or Move.Siege or Move.Plummet;

    Vector2 PassAhead(Vector2 berth, float toTarget)
    {
        // Cross high above the runner, only lowering a blade on the far
        // side. The hull turns back towards the deck before firing.
        float distance=Pattern switch {
            Move.Cleave=>308, Move.Dive or Move.Plummet=>337, _=>374
        };
        if(Pattern==Move.Cleave && -toTarget*crossing<138)
            berth.Y=-115;
        if(Pattern==Move.Siege)berth.Y=-156;
        berth.X=(distance+44)*crossing;
        return berth;
    }

    // On a fast pass the hull coasts through the warning. Include the
    // deceleration before solving the first shell's travel time. Lock once
    // at the start of the 37/45-tick wind-up and keep the second gun angle.
    Vector2 SightAhead(Player player, Vector2 pivot, Vector2 lead)
    {
        float speed=player.velocity.X*crossing;
        if (speed<=4.3f)return player.Center+lead-pivot;
        float flight=Pattern switch { Move.Dive=>10,Move.Plummet=>12,_=>11 };
        if (Pattern==Move.Siege) {
            pivot+=NPC.velocity*((1-MathF.Pow(.82f,Warn+1))/.18f);
            for (int i=0;i<4;i++) {
                var predicted=player.Center+new Vector2((Warn+flight)*player.velocity.X,lead.Y);
                flight=Math.Clamp((Vector2.Distance(predicted,pivot)-25)/14.5f,0,20);
            }
        }
        float reach=(pivot.X-player.Center.X)*crossing;
        lead.X=crossing*Math.Clamp(speed*(Warn+flight),0,Math.Max(0,reach-24));
        return player.Center+lead-pivot;
    }

    void Observe(Player player)
    {
        if(UsesDeck)WatchRun(player);
        if(Pass==0 || Beat<Pass || Leg!=0)return;
        if(T==0 || observed!=player.whoAmI){
            observed=player.whoAmI;
            routeMin=routeMax=player.Center;
            aloft=0;
            course=Course.Opening;
        }
        routeMin=Vector2.Min(routeMin,player.Center);
        routeMax=Vector2.Max(routeMax,player.Center);
        if (Kind==KeeperKind.Moray || aloft>=32)return;
        // Repeated small hops over the same plank are distinct from
        // sustained flight, including a player hovering on a mount.
        // TileCollision tests a short neighbourhood of the starting
        // footprint. A single four-tile query can miss the deck below.
        var step=Vector2.UnitY*16;
        for(int i=0;i<4;i++) {
            if(Collision.TileCollision(player.position+step*i,step,player.width,player.height).Y>=16)continue;
            aloft=0;
            return;
        }
        aloft++;
    }

    void Commit()
    {
        if (Pass==0 || Beat<Pass || Leg!=0)return;
        Vector2 span=routeMax-routeMin;
        // Water cuts the distance a diver can cover during a bite.
        // One ordinary jump on the same deck should not count as flight.
        bool mobile=Kind==KeeperKind.Moray && Main.player[NPC.target].wet
            ? span.X>=83 || span.Y>=57
            : aloft>=32 || span.X>=128 || span.Y>=112;
        course=observed==NPC.target && mobile ? Course.Intercept : Course.Close;
    }

    Move Answer => Kind switch {
        // A deck sweep puts a fuse behind the player. The next lunge
        // arrives from the far side just after the blade trace releases.
        // Against flight, descend first and cut across the landing.
        KeeperKind.Captain => Pursuing
            ? Leg switch { 1=>Move.Dive, 2=>Move.Cleave, _=>Move.Thrust }
            : Leg switch { 1=>Move.Cleave, 2=>Move.Thrust, _=>Move.Dive },
        KeeperKind.Cruiser => (Leg==1)==Pursuing ? Move.Siege : Move.Drop,
        KeeperKind.Clock => (Leg==1)==Pursuing ? Move.Chime : Move.Plummet,
        // Interrupt a straight swim from below. Against an anchored
        // diver, flush them out first and bite through the exit lane.
        _ => Leg==3 ? Move.Pursuit : (Leg==1)==Pursuing ? Move.Breach : Move.Jet
    };

    Vector2 AttackStation(Vector2 first,float side) => Pattern switch {
        Move.Cleave => new((Pursuing?169:215)*side,-20),
        Move.Thrust => new(170*side,Pursuing?105:-161),
        Move.Dive when Pursuing => new(176*side,-239),
        Move.Plummet => new((Pursuing?243:205)*side,-224),
        Move.Chime => new(221*side,-195),
        Move.Siege => new(321*side,Pursuing?-62:-158),
        Move.Drop => new(326*side,Pursuing?-178:-211),
        Move.Breach => new(152*side,173),
        Move.Pursuit => new(207*side,Pursuing?-69:63),
        _ => first
    };

    // A pendulum strike discharges to either side of the bell, leaving
    // the middle open. Airborne bells ring at the end of their actual
    // sweep. The two warnings have independent, full-length fuses.
    void TollAgain(Vector2 at)
    {
        if(!HarbourWorld.Authority || !Counter || Pattern!=Move.Plummet)return;
        var level=at-Vector2.UnitY*18;
        foreach(int sign in new[]{-1,1}) {
            var site=level+Vector2.UnitX*(sign*facing*119);
            if(!Collision.CanHitLine(level,1,1,site,1,1))continue;
            StrikeLane.Ring(NPC,site,sign==1?9:0);
        }
    }
}
