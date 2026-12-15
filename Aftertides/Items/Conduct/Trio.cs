using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal sealed partial class Lead
{
    // No pursuit correction after the first bell. A fresh jump inside the gesture,
    // not the height of a player's character, chooses the high or low return.
    // Keep the predicted crosswalk fixed after the order: no aim snap on a turn.
    Vector2 BellSeat=>aim+Bound(drift*16,145)+Y*Min(sole,27);
    Vector2 BellFar=>BellSeat+X*117;
    void Porter(){
        var near=BellSeat-X*112;
        if(pressed&&signal==0&&Age is >=11 and <=33)Decide(1,Age,BellFar);
        if(Age<=10){
            float t=U(Age,0,10);
            here=Mix(origin,near,S(t))-Y*(26*Sin(PI*t));
        }else if(Age<=24){
            float t=Glide(U(Age,10,24));
            MoveHit(Mix(near,BellFar,t)-Y*(8*Sin(t*PI)),1,32);
        }else if(Age<=34){
            float t=U(Age,24,34);
            here=BellFar+X*(18*Sin(t*PI))-Y*((Route==1?25:7)*Sin(t*PI));
        }else if(Age<=48){
            float t=Glide(U(Age,34,48));
            MoveHit(Mix(BellFar,near-X*18,t)-Y*((Route==1?143:16)*Sin(PI*t)),2,Route==1?40:31);
        }else{
            float t=U(Age,48,58);
            here=near-X*(18+21*EaseOutExpo(t))-Y*(32*S(t));
        }
    }

    // No player teleport: shelter and surf are mutually exclusive. Read a horizontal
    // displacement once at the split, not a direction flag or facing from a mouse move.
    Vector2 Eaves=>aim+Bound(drift*15,174)+Y*Min(34,sole);
    Vector2 Cloud=>Eaves-Y*163;
    Vector2 Keel(float progress){
        float t=Glide(progress);
        if(Route==0)return Eaves-Y*(216*t)+X*(24*Sin(Tau*t)*Sin(PI*t));
        // The wave carries the rider's drop or ascent. Its forward reach
        // depends on the real crossing, not the direction of the cursor.
        var lean=pick-stand;
        float run=Math.Clamp(Abs(lean.X)*1.33f+178,278,422);
        float plunge=Math.Clamp(lean.Y*1.32f,-158,212);
        float crest=Sin(PI*t)*(48f-.13f*plunge);
        return Eaves+new Vector2(Route*run*t,plunge*t-crest-9*Sin(Tau*t));
    }
    void Whale(){
        if(Age<=16){
            float t=U(Age,0,16);
            here=Mix(origin,Cloud,S(t))+X*(31*Sin(PI*t))-Y*(16*Sin(t*PI));
        }else if(Age<=23){
            float t=U(Age,16,23);
            MoveHit(Mix(Cloud,Eaves,t*t*(2-t)),1,59);
        }else if(Age<=32){
            if(Age==31&&local){
                float crossing=captain.MountedCenter.X-stand.X;
                Decide(Abs(crossing)<80?0:SignOr(crossing,0),Age,captain.MountedCenter);
            }
            here=Eaves-Y*(Sin(PI*U(Age,23,32))*13);
        }else if(Age<=50){
            MoveHit(Keel(U(Age,32,50)),2,Route==0?62:48);
        }else{
            float t=U(Age,50,60);
            here=Keel(1)-Y*(18*EaseOutBack(t))+new Vector2(Route*22*EaseOutExpo(t),0);
        }
    }

    // The idle second beat folds back through the *same* curved path. An explicit fresh
    // gesture commits instead to a crossing of the new lock, with no tracking afterwards.
    Vector2 Ray=>(aim-stand).SafeNormalize(X);
    Vector2 Gate=>aim-Ray*216;
    Vector2 Far=>aim+Ray*206;
    Vector2 Artery(float u){
        var n=Normal(Ray);
        return Mix(Gate,Far,u)+n*(side*Sin(Tau*Unit(u))*51);
    }
    int Second=>Route==1?signal+4:57;
    Vector2 Cross(float u){
        if(Route==0)return Artery(1-u);
        var d=(pick-Far).SafeNormalize(-Ray);
        float length=(pick-Far).Length();
        return Mix(Far,pick+d*Min(82,Max(46,length*.25f)),u)
            +Normal(d)*(side*Min(19,length*.12f)*Sin(Tau*Unit(u)));
    }
    void Heart(bool gesture){
        if(gesture&&Age is >=27 and <=52&&signal==0&&ConfirmedRetap(true) is NPC next&&Near(Far,next.Center,715)){
            // Re-marking the same foe commits immediately. A different foe gives one
            // more tempo to see a feint before release, never following during flight.
            feature=next.whoAmI==mark?0:1;
            root=next.Center;
            // A second mark while still in flight is consumed by the native
            // target feature but cannot recursively spawn another lead.
            mark=next.whoAmI;
            kind=next.type;
            Decide(1,Math.Max(Age,32),feature==1?root:next.Center+Bound(next.velocity*11,172));
        }
        if(local&&feature==1&&Age==Second-1&&Marked() is NPC other&&
           Near(other.Center,root,154)&&Near(Far,other.Center,780)){
            // Only an uninterrupted, visible departure can be read. If the foe
            // vanished or teleported, keep the point the player actually chose.
            pick=other.Center+Bound(CrossingSpeed(other)*9,116);
            feature=2;Send();
        }
        if(Age<=12){
            float t=U(Age,0,12);
            here=Mix(origin,Gate,S(t))-Y*(44*Sin(t*PI));
        }else if(Age<=30){
            MoveHit(Artery(Glide(U(Age,12,30))),1,42);
        }else if(Age<=Second){
            float t=U(Age,30,Second);
            here=Far+Ray*(19*Sin(t*PI))+Normal(Ray)*(side*15*Sin(PI*t)*Sin(Tau*t));
        }else if(Age<=Second+17){
            float t=Glide(U(Age,Second,Second+17));
            MoveHit(Cross(t),2,Route==1?38:62);
        }else{
            float t=U(Age,Second+17,duration);
            var goal=Cross(1);
            var carry=Bound(goal-Cross(.82f),29);
            here=goal+carry*EaseOutExpo(t)-Y*(22*EaseInOutQuint(t));
            // The manual tap does NOT grant an earlier next cast. A player who elects a short
            // response gives up the broader delayed sweep and must wait through its silent coast.
        }
    }
}
