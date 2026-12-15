using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal sealed partial class Lead
{
    // 27. Use the iron fish's last direction, not a fresh player-facing value.
    Vector2 Fin=>Vector2.UnitX*heading;
    Vector2 Axle=>Echo(19);
    Vector2 GearTooth=>Axle+Fin*106;
    int Throw=>Route==1?31:37;
    int Settle=>Route==1?42:55;
    Vector2 Lash(float t){
        float f=Glide(t);
        return GearTooth-Fin*((Route==1?181:367)*f)-Y*(Sin(Tau*f)*(Route==1?17:64)*(.4f+.6f*f));
    }
    void Gear(){
        var turn=Axle-Fin*114;
        if(local&&Age==26){
            int move=captain.controlLeft?-1:captain.controlRight?1:0;
            Decide(move==-heading?1:0,Age,GearTooth);
        }
        if(Age<=13){
            float t=U(Age,0,13);
            here=Mix(origin,turn,S(t))-Y*(33*Sin(PI*t));
        }else if(Age<=27){
            float f=Glide(U(Age,13,27));
            MoveHit(Mix(turn,GearTooth,f)-Y*(6*Sin(PI*f)),1,41);
        }else if(Age<Throw){
            float t=U(Age,27,Throw-1);
            here=GearTooth+Fin*(17*Sin(PI*t))+Y*(14*Sin(Tau*t));
        }else if(Age<=Settle)MoveHit(Lash(U(Age,Throw-1,Settle)),2,Route==1?53:38);
        else Release(Lash(1),-Fin*24,Settle);
    }
    // 31. No hit, no host. When the host vanishes leave the bud only at the
    // last known legal spot. A fresh order is only for a different enemy.
    Vector2 SeedBed=>Echo(17)+Y*(sole+19);
    Vector2 OpenPod(float t){
        if(Route==2)return Skim(root,pick,63,t,21*side);
        var stalk=(pick-root).SafeNormalize(X);
        float p=Glide(t);
        return root+stalk*((Route==0?113:187)*p)-Y*(57*Sin(PI*t));
    }
    void Pod(bool gesture){
        if(Age<=10){
            float t=U(Age,0,10);
            here=Mix(origin,SeedBed-Y*142-X*37,S(t))+Y*(21*Sin(PI*t));
        }else if(Age<=22){
            float t=Glide(U(Age,10,22));
            MoveHit(Mix(SeedBed-Y*142-X*37,SeedBed,t),1,45);
        }else if(Age<=43){
            if(feature==1){
                if(Marked() is NPC host&&Near(spur,host.Center,215))spur=host.Center;
                else if(local){feature=2;Send();}
            }
            float t=S(U(Age,22,30));
            var cushion=feature!=0?spur:SeedBed;
            here=Mix(SeedBed,cushion,t)+Y*(Sin(PI*U(Age,22,43))*8);
            if(gesture&&feature==1&&Age<=41&&Route!=2&&ConfirmedRetap() is NPC newHost&&
                newHost.whoAmI!=mark&&Near(newHost.Center,cushion,621))
                Decide(2,Age,newHost.Center+Bound(CrossingSpeed(newHost)*11,104));
            if(local&&Age==43){
                root=here;
                if(Route==2)Send();
                else{
                    var v=feature==1&&Marked() is NPC n?n.velocity:Vector2.Zero;
                    float dx=SignOr(v.X,side);
                    Decide(feature==1?1:0,Age,root+new Vector2(dx*142,-18));
                }
            }
        }else if(Age<=62)MoveHit(OpenPod(U(Age,43,62)),2,Route==2?37:57);
        else Release(OpenPod(1),Bound(OpenPod(1)-OpenPod(.83f),23),62);
    }
    // 35. Standing into the light carries the ember across the next shelf.
    // Releasing it instead gives it a parabola below the first enemy.
    // Against a rushing enemy, roll into the incoming path instead of chasing
    // the same slope 155 pixels behind it. No homing after the initial order.
    int SunHand=>Abs(drift.X)>5?-SignOr(drift.X,side):side;
    Vector2 SunX=>Vector2.UnitX*SunHand;
    Vector2 Noon=>Echo(20,335);
    Vector2 Ledge=>Noon+SunX*54;
    // Counter-roll borrows the oncoming momentum only; no late target lock.
    Vector2 SunRoll=>Route==2?-SunX*Math.Clamp(Abs(drift.X)*45,295,755)+Y*Math.Clamp(drift.Y*32,-175,175):
        Route==1?SunX*292:Y*216;
    Vector2 DropSun(float t){
        float u=Unit(t);
        if(Route==2)return Ledge+SunRoll*Glide(u)-Y*(29*Sin(PI*u));
        return Route==1?Ledge+SunX*(292*Glide(u))-Y*(18*Sin(PI*u)+9*Abs(Sin(PI*u*2))):
            Ledge+SunX*(44*u)-Y*(36*u-252*u*u);
    }
    void Sun(){
        var start=Noon-SunX*137-Y*8;
        if(Age<=11){
            float t=U(Age,0,11);
            here=Mix(origin,start,S(t))-Y*(34*Sin(PI*t));
        }else if(Age<=27){
            float t=Glide(U(Age,11,27));
            MoveHit(Mix(start,Ledge,t)+Y*(7*Sin(PI*t)),1,53);
        }else if(Age<=31){
            if(local&&Age==30){
                int move=captain.controlLeft?-1:captain.controlRight?1:0;
                Decide(move==0?0:move==SunHand?1:2,Age,Ledge);
            }
            here=Ledge+Y*(8*Sin(PI*U(Age,27,31)));
        }else if(Age<=49)MoveHit(DropSun(U(Age,31,49)),2,Route==0?62:47);
        else Release(DropSun(1),Route==2?Bound(SunRoll,42):Route==1?SunX*32:Y*15,49);
    }
    // 43. Lock the initial mirror's offset once. The incoming wing always skims
    // the old reflection; the facing of the mirror changes the reflected course.
    Vector2 GlassSeat=>Echo(21);
    Vector2 Hinge=>GlassSeat+X*103+Y*71;
    Vector2 WingStart=>GlassSeat-X*132-Y*91;
    Vector2 Reflect{
        get{
            var d=(Hinge-WingStart).SafeNormalize(X);
            var n=(Hinge-pick).SafeNormalize(-d);
            return (d-n*2*Vector2.Dot(d,n)).SafeNormalize(-d);
        }
    }
    Vector2 ReturnRay(float t)=>Hinge+Reflect*(339*Glide(t))+Normal(Reflect)*(13*Sin(Tau*t));
    void Lens(){
        if(Age==13&&local){
            var cursor=ReadAim(aim,231);
            var incoming=(Hinge-WingStart).SafeNormalize(X);
            float bend=cursor.LengthSquared()<=42*42?0:Math.Clamp(Vector2.Dot(cursor,Normal(incoming))/211,-1,1);
            Decide(SignOr(bend,0),Age,Hinge+incoming.RotatedBy(.89f*bend)*105);
        }
        if(Age<=13){
            float t=U(Age,0,13);
            here=Mix(origin,WingStart,S(t))-Y*(38*Sin(PI*t));
        }else if(Age<=27){
            float f=Glide(U(Age,13,27));
            MoveHit(Mix(WingStart,Hinge,f),1,38);
        }else if(Age<=31)here=Hinge+X*(9*Sin(PI*U(Age,27,31)));
        else if(Age<=48)MoveHit(ReturnRay(U(Age,31,48)),2,Route==0?38:56);
        else Release(ReturnRay(1),Reflect*23,48);
    }
    // 47. The middle votive goes to the uphill side by default. Walk round
    // the flame and it first comes to YOU before travelling back to the altar.
    Vector2 Flame=>Echo(16)+Y*sole;
    Vector2 FirstOil=>Flame-X*71-Y*109;
    Vector2 EmberBridge=>Route==1?root-Y*17:Flame+X*169-Y*21;
    Vector2 LastOil=>Route==1?(feature==1?tip:Flame):Flame-X*44-Y*87;
    Vector2 Votive(Vector2 a,Vector2 b,float u,float bow)=>Mix(a,b,Glide(u))-Y*(bow*Sin(PI*u));
    void Shrine(){
        if(Age<=9){
            float t=U(Age,0,9);
            here=Mix(origin,FirstOil,S(t))+X*(16*Sin(t*PI));
        }else if(Age<=20)MoveHit(Votive(FirstOil,Flame,U(Age,9,20),8),1,46);
        else if(Age<=26){
            if(local&&Age==25){
                var hand=captain.MountedCenter;
                bool crossed=Vector2.Dot(hand-Flame,X)>16&&Near(hand,Flame,425);
                root=hand;
                Decide(crossed?1:0,Age,Flame);
            }
            here=Flame-Y*(13*Sin(PI*U(Age,20,26)));
        }else if(Age<=38)MoveHit(Votive(Flame,EmberBridge,U(Age,26,38),Route==1?9:47),2,40);
        else if(Age<=44){
            // One catch, one redirect. Returning the cursor to the old wick keeps
            // the short throw. A flare through solid terrain is not a hand-off.
            if(local&&Age==39&&Route==1){
                var offset=ReadAim(Flame,359);
                var dest=Flame+offset;
                if(offset.LengthSquared()>=80*80&&Near(dest,root,565)&&
                   WorldGen.InWorld((int)dest.X/16,(int)dest.Y/16,8)&&
                   Collision.CanHitLine(captain.Center,1,1,dest,1,1)){
                    feature=1;tip=dest;Send();
                }
            }
            here=EmberBridge+Y*(9*Sin(PI*U(Age,38,44)));
        }
        else if(Age<=56)MoveHit(Votive(EmberBridge,LastOil,U(Age,44,56),Route==1?24:51),3,Route==1?60:34);
        else Release(LastOil,feature==1?Bound(LastOil-EmberBridge,22):-X*18,56);
    }
}
