using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;

namespace Aftertides;

// AI owns the contact window and lead. This also supplies the preview with those
// exact values; a client never pushes an interpolation result back into an actor.
internal readonly record struct KeeperMotion(int Start, int End, float Speed, int Lead, bool Sweep = false)
{
    internal bool Active => End > Start;
    internal int Charge => Sweep ? 17 : 30;
    internal Vector2 Aim(Vector2 position, Vector2 target, Vector2 targetVelocity) =>
        (target + targetVelocity * Lead - position).SafeNormalize(Vector2.UnitY) * Speed;

    // Same near-target brake, acceleration and wind multiplier in both paths.
    internal static Vector2 Chase(Vector2 at, Vector2 velocity, Vector2 to, float max, float accel)
    {
        Vector2 delta=to-at;
        return Vector2.Lerp(velocity,delta.SafeNormalize(Vector2.UnitY)*Min(max,delta.Length()*.082f),accel);
    }

    internal Vector2 Turn(Vector2 at, Vector2 velocity, Vector2 target, float side, int tick)
    {
        float a=(tick-135)*.076f;
        var to=target+new Vector2(side*Cos(a)*151,Sin(a)*140);
        return Chase(at,velocity,to,Speed,.18f);
    }

    // NPC.UpdateNPC_Inner trims *only* horizontal creep after AI. Keep it in
    // the preview, not in the AI, or a near-vertical landing can shift sideways.
    static Vector2 Step(Vector2 v){
        if(v.X<.005&&v.X>-.005)v.X=0;
        return v;
    }

    // Called after this tick's movement. A moving target can still turn the next
    // attack; the curling lane is the path if the target holds its present spot.
    // Only steps capable of damage get the saturated outer lane.
    internal int Predict(Vector2 pos, Vector2 velocity, int owner, Vector2 target, Vector2 targetVelocity,
        int tick, Vector2 camera, Span<Vector2> path)
    {
        if(!Active||tick>=Start)return 0;
        if(!Sweep){
            // During charge there are Start-tick-1 remaining braking steps.
            // Use the brake limit, not a line of arbitrary length to the player.
            for(int s=tick+1;s<Start;s++){velocity=Step(velocity*.83f);pos+=velocity;}
            Vector2 move=Step(Aim(pos,target,targetVelocity));
            path[0]=pos-camera;
            // Match the world's per-step float rounding even at the far coast.
            for(int t=Start;t<End;t++)pos+=move;
            path[1]=pos-camera;
            return 2;
        }
        float side=(owner&1)==0?1:-1;
        int n=0;
        for(int t=tick+1;t<End;t++){
            if(t==Start)path[n++]=pos-camera;
            velocity=Step(Turn(pos,velocity,target,side,t));
            pos+=velocity;
            if(t>=Start)path[n++]=pos-camera;
        }
        return n;
    }
}
