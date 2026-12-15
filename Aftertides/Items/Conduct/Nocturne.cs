using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal sealed partial class Lead
{
    Vector2 TimeGate=>Echo(18);
    Vector2 LastPrint=>TimeGate+X*72;
    Vector2 FoxStep(float t){
        if(Route==1)return Skim(LastPrint,pick,117,t,22*side);
        return LastPrint+(pick-LastPrint).SafeNormalize(-X)*(151*Glide(t))-Y*(39*Sin(PI*t));
    }
    void Print(){
        if(Age<=30)RecordPath();
        if(local&&Age<=42){
            var foot=captain.MountedCenter;
            if(!Near(foot,stand,32))departed=true;
            if(departed&&Age>=12&&Near(foot,stand,16)&&signal==0){
                var enemy=Marked();
                var p=enemy==null?TimeGate:enemy.Center+Bound(enemy.velocity*10,114);
                Decide(1,Age,LastPrint+Bound(p-LastPrint,466));
            }
            if(Age==42){
                if(Route==0)Decide(0,Age,LastPrint+(foot-stand).SafeNormalize(-X)*148);
                else Send(); // Final samples, not a packet per footprint.
            }
        }
        if(Age<=12){
            float t=U(Age,0,12);
            here=Mix(origin,TimeGate-X*99+Y*23,S(t))-X*(24*Sin(PI*t));
        }else if(Age<=24){
            float t=Glide(U(Age,12,24));
            MoveHit(Mix(TimeGate-X*99+Y*23,LastPrint,t)-Y*(22*Sin(PI*t)),1,37);
        }else if(Age<=42){
            float f=U(Age,24,42);
            here=LastPrint+X*(14*Sin(PI*f))-Y*(11*Sin(Tau*f));
        }else if(Age<=57)MoveHit(FoxStep(U(Age,42,57)),2,Route==1?63:33);
        else Release(FoxStep(1),Bound(FoxStep(1)-FoxStep(.68f),21),57);
    }
    // 55. Retune an empty reed, never an already-playing one. Persist each of
    // the last three actual seats so the ears of foam can fold away in order.
    Vector2 Band=>Echo(17)+Y*79;
    Vector2 Mouth(int k)=>k==0?root:k==1?spur:berth;
    Vector2 Spring(int index,float f){
        float t=Glide(f);
        return Mouth(index)-Y*(179*t)+X*((index-1)*23*t+10*Sin(t*PI));
    }
    void Pipe(){
        if(Age==1)root=spur=berth=Band;
        if(local&&Age is 8 or 27 or 46){
            int move=captain.controlLeft?-1:captain.controlRight?1:0;
            var dest=Band+Vector2.UnitX*(move*112);
            if(Age==8)root=dest;
            else if(Age==27)spur=dest;
            else berth=dest;
            Decide(move,Age,dest);
        }
        if(Age<=11){
            float t=U(Age,0,11);
            here=Mix(origin,Band,S(t))+X*(32*Sin(PI*t))+Bound(root-Band,117)*S(U(Age,7,11));
        }else if(Age<=59){
            int k=(Age-12)/19;
            int beat=Age-12-19*k;
            if(beat<10){
                float t=(beat+1)/10f;
                here=Mouth(k)+Y*(6*Sin(PI*t));
                HitTip(Spring(k,t),Spring(k,t-.1f),k+1,48);
            }else{
                float u=S(U(beat,9,18));
                here=Mix(Mouth(k),Band,u)+Y*(19*Sin(PI*u))
                    +(Mouth(k+1)-Band)*S(U(beat,14,18));
            }
        }else Release(Mouth(2),Y*18-X*11,59);
    }
    // 59. Fold a fan into a needle. The remote end is chosen before the
    // feather closes. Keeping the cursor inside twelve tiles covers a wide gate.
    Vector2 Eye=>Echo(21);
    Vector2 Pin=>Eye-X*76+Y*29;
    Vector2 Fan(float f){
        float t=Glide(f);
        return Pin+X*(74+70*Sin(t*PI))-Y*(117*Cos(t*PI)+32);
    }
    Vector2 Needle(float f)=>Route==1?Skim(Pin,pick,38,f,7*side):
        Mix(Pin,Eye+X*119-Y*16,Glide(f))+Y*(Sin(f*Tau)*23);
    void Quill(){
        if(local&&Age==33){
            var pt=ReadAim(Eye,478);
            bool cast=pt.LengthSquared()>=192*192;
            Decide(cast?1:0,Age,cast?Eye+pt:Eye);
        }
        if(Age<=12){
            float t=U(Age,0,12);
            here=Mix(origin,Pin,S(t))-X*(26*Sin(PI*t));
        }else if(Age<=34){
            float t=U(Age,12,34);
            here=Pin-X*(13*Sin(t*PI));
            HitTip(Fan(t),Fan(U(Age-1,12,34)),1,51);
        }else if(Age<=38)here=Pin-X*(14*Sin(PI*U(Age,34,38)));
        else if(Age<=53){
            float t=U(Age,38,53);
            here=Pin-X*(29*Sin(t*PI));
            HitTip(Needle(t),Needle(U(Age-1,38,53)),2,Route==1?28:86);
        }else Release(Pin,-X*16,53);
    }
    // 63. Wait while the player traces three tiles BELOW the original mark.
    // This is not a down-key gesture; the platform under the player stays under them.
    Vector2 Bulb=>Echo(17)+Y*(52+sole);
    int Bloom=>signal==0?36:signal;
    Vector2 Petal(int i,float f){
        float t=Glide(f);
        return Bulb-Y*(t*(i==0?182:151))+X*((i==1?1:i==2?-1:0)*(126*t*t+15*Sin(t*Tau)));
    }
    void Lotus(){
        if(local&&Age is >=13 and <=36&&signal==0){
            var cursor=Main.MouseWorld;
            bool sink=Finite(cursor)&&cursor.Y-aim.Y>=48;
            if(sink)crouch=true;
            if(!sink||Age==36)Decide(crouch?(Age==36?2:1):0,Age,Bulb);
        }
        if(Age<=12)here=Mix(origin,Bulb,S(U(Age,0,12)))+Y*(Sin(PI*U(Age,0,12))*19);
        else if(Age<Bloom)here=Bulb+Y*(6+5*Sin((Age-12)*.24f));
        else if(Age<Bloom+32){
            int k=(Age-Bloom)/11,b=(Age-Bloom)%11;
            float t=(b+1)*.1f;
            here=Bulb+Y*(7*Sin(t*PI));
            if(b<10)HitTip(Petal(k,t),Petal(k,t-.1f),k+1,k==0?47:44);
        }else{
            // Even early release costs the entire bar; the three spent husks settle around the fixed root.
            float t=U(Age,Bloom+31,duration);
            here=Bulb-Y*(EaseOutBack(t)*24)+X*(Sin(Tau*t)*19);
        }
    }
    // 67. The second mooring borrows a NEW angle from the player's own body.
    // Unlike a beam only the tightening end has contact, never its slack tail.
    Vector2 Prow=>Echo(21,172);
    Vector2 OtherBank=>Prow+Ray*183;
    Vector2 Tensile=>(Prow-pick).SafeNormalize(Ray);
    bool Sling=>Abs(Route)==2;
    Vector2 Bridle=>new Vector2(-SignOr(pick.X-stand.X,side),0);
    Vector2 SailBend=>Prow+Bridle*137+Y*((pick.Y-stand.Y)*.45f);
    Vector2 SailEnd=>Prow+Bridle*Math.Clamp(Abs(pick.X-stand.X)*1.42f+148,265,375)
        +Y*Math.Clamp((pick.Y-stand.Y)*1.04f,-230,230);
    Vector2 Haul(float f){
        float t=Glide(f);
        if(Sling){
            // When cast sideways the bill flies around the point, not
            // through it. A settled foe can stay under the entire arc.
            var crown=Mix(OtherBank,SailBend,t);
            return Mix(crown,Mix(SailBend,SailEnd,t),t);
        }
        // At the mid-point the bow goes taut across the original prow. The far
        // half now takes the renewed angle, without teleporting at the joint.
        return t<.5f?Mix(OtherBank,Prow,t*2)-Y*(31*Sin(Tau*t)):
            Prow+Tensile*((t*2-1)*234)-Normal(Tensile)*(18*Sin(Tau*t)*side);
    }
    void Tern(){
        var a=Prow-Ray*172;
        if(Age<=12){
            float t=U(Age,0,12);
            here=Mix(origin,a,S(t))-Y*(41*Sin(t*PI));
        }else if(Age<=28){
            float t=Glide(U(Age,12,28));
            MoveHit(Mix(a,OtherBank,t)+Normal(Ray)*(26*Sin(Tau*t)),1,42);
        }else if(Age<=35){
            if(local&&Age==32){
                var d=Prow-captain.MountedCenter;
                int axis=Abs(d.Y)<Abs(d.X)*.48f?0:SignOr(d.Y,0);
                var lift=captain.MountedCenter-stand;
                if(Abs(lift.Y)>=96&&Abs(lift.X)>=80)axis=SignOr(lift.X,1)*2;
                Decide(axis,Age,captain.MountedCenter);
            }
            here=OtherBank+Ray*(23*Sin(U(Age,28,35)*PI));
        }else if(Age<=55)MoveHit(Haul(U(Age,35,55)),2,35);
        else Release(Haul(1),Sling?(SailEnd-SailBend).SafeNormalize(Tensile)*23:Tensile*23,55);
    }
}
