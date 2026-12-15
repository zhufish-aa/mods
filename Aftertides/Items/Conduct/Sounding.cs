using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal sealed partial class Lead
{
    // 71. Rotation rather than sideways translation. Keep the FIRST floor
    // interception as the fulcrum of the second sweep. A wall is a stop,
    // not another target. No collision ray or floor scan inside PreDraw.
    Vector2 FogBank=>Echo(26,191);
    // Set to the lead side of the *old* mark, never to an offset from the camera.
    // A high target calls for a low, lateral perch, not a light another 174px above it.
    Vector2 OriginalLamp=>FogBank-X*124-Y*Math.Clamp(122-.37f*(stand.Y-FogBank.Y),54,122);
    Vector2 Perch=>berth;
    bool LampFits(Vector2 position){
        Vector2 corner=position-new Vector2(3);
        return WorldGen.InWorld((int)position.X/16,(int)position.Y/16,8)&&
            !Collision.SolidCollision(position-new Vector2(9),18,18)&&
            Collision.CanHitLine(stand-new Vector2(1),2,2,corner,6,6)&&
            Collision.CanHitLine(corner,6,6,corner,6,6);
    }
    Vector2 HarbourLight(){
        var mast=OriginalLamp;
        if(LampFits(mast))return mast;
        // Never audition future enemy positions. Walk back down the initial
        // sight line, no farther than the lead could still illuminate at once.
        var hand=aim-stand;
        float reach=Math.Clamp(hand.Length()-62,0,292);
        var axis=hand.SafeNormalize(-Y);
        for(float k=reach;k>=12;k-=12){
            var candidate=stand+axis*k;
            if(LampFits(candidate))return candidate;
        }
        return stand;
    }
    Vector2 Horizon(Vector2 goal,out bool touched){
        var d=(goal-Perch).SafeNormalize(Y);
        var cap=CloseWater.End(Perch,d,365,out bool blocked);
        touched=blocked&&!Near(Perch,cap,5);
        return cap;
    }
    void Beacon(){
        if(Age==1&&local)berth=HarbourLight();
        if(local&&Age==18){
            var delta=ReadAim(aim,205);
            float shift=Abs(delta.X)<39?0:delta.X;
            root=(Near(Perch,OriginalLamp,1)?FogBank:aim)+Vector2.UnitX*(shift*.66f);
            Decide(SignOr(shift,0),Age,root);
        }
        if(Age<=18){
            float t=U(Age,0,18);
            here=Mix(origin,Perch,S(t))+X*(34*Sin(PI*t));
            tip=Perch;
        }else if(Age<=58){
            here=Perch;
            if(Age is >=38 and <=41)return;
            bool back=Age>=42;
            float t=back?U(Age,42,58):U(Age,19,37);
            var direction=back?(feature==1?spur:root)-Perch:root-Perch;
            float angle=back?.86f-1.7f*Glide(t):-.97f+1.94f*Glide(t);
            var beam=Perch+direction.SafeNormalize(Y).RotatedBy(side*angle)*375;
            tip=Horizon(beam,out bool hit);
            if(!back&&hit&&feature==0){
                feature=1;spur=tip;Send();
            }
            grounded=hit;
            if(!Near(Perch,tip,5))HitTip(tip,Perch,back?2:1,back?25:33);
        }else Release(Perch,-Y*11,58);
    }
    // 75. The opening and closing fish are two shores of one actor. Repositioning
    // the night fish by an additional order gives up the convergence outright.
    Vector2 Strait=>Echo(21,174);
    Vector2 Dawn=>Strait-X*174+Y*28;
    Vector2 Dusk=>Strait+X*181-Y*37;
    Vector2 DayFish(float t){
        float u=Glide(t);
        return Mix(Dawn,Dusk,u)-Y*(72*Sin(Tau*u)*Sin(PI*u));
    }
    // A legal secondary mark can be on the other side of the summoner.
    // Trade the third strike for time to reach that shore. The local origin
    // and the chosen shore are in the packet; do not follow a moving target.
    int CrossingEnd=>Route==0?57:57+(int)Math.Clamp((Vector2.Distance(Dusk,root)-525f)/60f,0f,12f);
    Vector2 Inlet()=>feature!=1?pick:Mix(tip,pick,EaseInOutQuint(U(Age,44,52)));
    Vector2 NightFish(float t){
        if(Route==1)return Skim(Dusk,Inlet(),66,t,-38*side);
        float f=Glide(t);
        return Mix(Dusk,Strait-X*59+Y*28,f)+Y*(64*Sin(PI*f)*Sin(f*Tau));
    }
    Vector2 Eddy(float p){
        float t=Glide(p);
        return NightFish(1)+X*(126*t)-Y*(37*Sin(PI*t));
    }
    void Twin(bool gesture){
        if(gesture&&Age is >=30 and <=40&&Route==0&&ConfirmedRetap() is NPC n&&
            n.whoAmI!=mark&&Near(Dusk,n.Center,1550)){
            mark=n.whoAmI;kind=n.type;
            root=n.Center;
            tip=root+Bound(n.velocity*9,100);
            Decide(1,Age,tip);
        }
        // One player-directed bend after the second tap. A thumb on the old
        // shore makes no extra choice; the fish never reads another enemy.
        if(local&&Route==1&&Age==45){
            var pull=ReadAim(root,236);
            var landing=root+pull;
            if(pull.LengthSquared()>=48*48&&Near(landing,Dusk,1570)&&
                WorldGen.InWorld((int)landing.X/16,(int)landing.Y/16,8)&&
                Collision.CanHitLine(captain.Center,1,1,landing,1,1)){
                feature=1;pick=landing;Send();
            }
        }
        if(Age<=13){
            float t=U(Age,0,13);
            here=Mix(origin,Dawn,S(t))+Y*(33*Sin(PI*t));
        }else if(Age<=29)MoveHit(DayFish(U(Age,13,29)),1,56);
        else if(Age<=41){
            float t=U(Age,29,41);
            here=Dusk+X*(23*Sin(t*PI))+Y*(18*Sin(t*Tau));
        }else if(Age<=CrossingEnd)MoveHit(NightFish(U(Age,41,CrossingEnd)),2,Route==0?48:60);
        else if(Route==1)Release(NightFish(1),Bound(NightFish(1)-NightFish(.72f),36),CrossingEnd);
        else if(Age<=59)here=NightFish(1);
        else if(Age<=67)MoveHit(Eddy(U(Age,59,67)),3,73);
        else Release(Eddy(1),X*17,67);
    }
}
