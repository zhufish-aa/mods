using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal sealed partial class Lead
{
    // 07. Catch the lantern within nine tiles to restart from the player's hand.
    // Leave it behind and it reels UP THE SAME REED, even when the quarry has left.
    Vector2 WaterSeat=>Echo(23,275)+Y*(sole+18);
    Vector2 Wick=>WaterSeat-X*31-Y*189;
    Vector2 Flicker(float f){
        if(Route==1)return Skim(root,pick,61,f,-16*side);
        return Mix(WaterSeat,Wick,Glide(f))+X*(22*Sin(f*PI));
    }
    void Reed(){
        if(Age<=12){
            float t=U(Age,0,12);
            here=Mix(origin,Wick,S(t))+X*(31*Sin(PI*t));
        }else if(Age<=25){
            float t=U(Age,12,25);
            MoveHit(Mix(Wick,WaterSeat,t*t*(2-t))-X*(21*Sin(t*PI)),1,35);
        }else if(Age<=34){
            if(Age==32&&local){
                var hand=captain.MountedCenter;
                var marked=Marked();
                bool caught=Near(hand,WaterSeat,144)&&marked!=null;
                root=caught?hand:WaterSeat;
                Decide(caught?1:0,Age,caught?marked.Center:Wick);
            }
            here=Mix(WaterSeat,Route==1?root:WaterSeat,S(U(Age,31,34)))-Y*(10*Sin(PI*U(Age,25,34)));
        }else if(Age<=49){
            MoveHit(Flicker(U(Age,34,49)),2,Route==1?39:32);
        }else Release(Flicker(1),Bound(Flicker(1)-Flicker(.75f),21),49);
    }
    // 11. Where the paper nose points on the twelfth tick fixes its one fly-by.
    Vector2 Fold=>Echo(31,194);
    Vector2 Beak=>(pick-Fold).SafeNormalize((X+Y*.55f).SafeNormalize(X));
    Vector2 Flight(float f){
        var d=Beak;
        return Fold+d*((Glide(f)-.5f)*534)+Normal(d)*(side*33*Sin(Tau*f));
    }
    void Kite(){
        if(Age==12&&local){
            var wind=ReadAim(aim,267);
            bool order=wind.LengthSquared()>49*49;
            var axis=order?wind.SafeNormalize(X):(X+Y*.55f).SafeNormalize(X);
            Decide(!order?0:Abs(axis.X)>Abs(axis.Y)?SignOr(axis.X,1):2*SignOr(axis.Y,1),Age,Fold+axis*137);
        }
        var join=Fold-X*107-Y*101;
        if(Age<=12){
            float t=U(Age,0,12);
            here=Mix(origin,join,S(t))-Y*(32*Sin(PI*t));
        }else if(Age<=19){
            float t=U(Age,12,19);
            here=Mix(join,Flight(0),S(t))-Normal(Beak)*(side*24*Sin(PI*t));
        }else if(Age<=43){
            MoveHit(Flight(U(Age,19,43)),1,43);
        }else Release(Flight(1),Beak*37,43);
    }
    // 15. A second mark swings the loose wing out to a different enemy. Not a
    // second homing attack on the first, and holding the button is not a new order.
    Vector2 Seam=>Echo(19);
    Vector2 LeftGlaze=>Seam-X*128-Y*38;
    Vector2 RightGlaze=>Seam+X*122+Y*34;
    Vector2 ReturnGlaze=>Seam+X*41-Y*85;
    int ShearEnd=>Route==1?62+(int)Math.Clamp((Vector2.Distance(ReturnGlaze,pick)-480f)*.012f,0,6):62;
    Vector2 CutGlass(float f)=>Route==1?Skim(ReturnGlaze,pick,52,f,18*side):
        Mix(ReturnGlaze,Seam-X*52+Y*97,Glide(f))+X*(18*Sin(Tau*f));
    void Moth(bool gesture){
        if(gesture&&Age is >=26 and <=43&&signal==0&&ConfirmedRetap() is NPC other&&
            other.whoAmI!=mark&&Near(other.Center,ReturnGlaze,978)){
            mark=other.whoAmI;kind=other.type;
            // Shear width stays narrow on the long route. The player gives up the
            // second cut at the old seam; no adjustment after this point.
            root=other.Center;
            // Aim for the crossing, not for the retreating tip of the shadow.
            Decide(1,Age,root+AwayCut(other));
        }
        if(Age<=12){
            float t=U(Age,0,12);
            here=Mix(origin,LeftGlaze,S(t))+Y*(19*Sin(PI*t));
        }else if(Age<=25){
            float t=U(Age,12,25);
            MoveHit(Mix(LeftGlaze,RightGlaze,Glide(t))-Y*(12*Sin(PI*t)),1,37);
        }else if(Age<=46){
            float t=U(Age,25,46);
            here=Mix(RightGlaze,ReturnGlaze,S(t))+X*(54*Sin(PI*t));
        }else if(Age<=ShearEnd){
            MoveHit(CutGlass(U(Age,46,ShearEnd)),2,Route==1?31:52);
        }else Release(CutGlass(1),Bound(CutGlass(1)-CutGlass(.75f),24),ShearEnd);
    }
    // 19. Sample, then transcribe the six real steps to the opponent's shoreline.
    // One moving mouth; a loop back on itself cannot grant a second hit.
    Vector2 KilnFront=>Echo(29,186)+Y*sole;
    Vector2 Vent=>feature!=0?root:KilnFront;
    // The sampled trail is the player's intent, not pushback, a conveyor or
    // the falling tail of a previous dash. Acquire it on the owning side;
    // the ordinary packet already carries all seven positions.
    Vector2 pressedInk;
    KilnManeuver walk;
    void KilnPrint(){
        if(!local||marksUsed>=7)return;
        if(Age==1){
            spur=stand;
            pressedInk=Vector2.Zero;walk=default;
        }
        var rider=captain.MountedCenter;
        var delta=rider-spur;
        spur=rider;
        int step=captain.controlLeft==captain.controlRight?0:captain.controlRight?1:-1;
        // Read the hand at the same cadence as the movement. In particular a
        // reversal on the last tick cannot eat four earlier intentional steps.
        walk.Sample(rider.X-stand.X,delta.X,delta.LengthSquared(),step);
        if(step!=0&&step*delta.X>0&&delta.LengthSquared()<=21*21){
            // The ink follows only purposeful movement.
            pressedInk+=delta;
        }
        if(Age%5!=0)return;
        pressedInk.Y=Math.Clamp(pressedInk.Y,-31,31);
        var prior=marks[marksUsed-1];
        marks[marksUsed++]=stand+Bound(prior-stand+pressedInk,320);
        pressedInk=Vector2.Zero;
    }
    bool Laid=>Age<30?local&&walk.Verdict!=0:Route!=0;
    // A returned fire is a single rising breaker, not two damage rolls.
    // All clients derive the leaning side from the same reduced footprint.
    float BackDraft(float f){
        float u=Unit((f-.24f)/.76f);
        return Route==2?Sin(PI*Glide(u)):0;
    }
    int FireHand(){
        if(Route==2)return heading;
        for(int i=1;i<marksUsed;i++){
            float d=marks[i].X-stand.X;
            if(Abs(d)>3)return SignOr(d,side);
        }
        return side;
    }
    Vector2 Ember(float f){
        var rest=Laid?Vent+(Trace(f)-stand)*.77f:Vent;
        float puff=Abs(Sin(PI*3*Unit(f)));
        float curl=BackDraft(f);
        return rest-Y*(puff*(Route==0?88:47)+126*curl)+X*(Sin(f*Tau)*14)
            +Vector2.UnitX*(FireHand()*43*curl*Cos(PI*f));
    }
    void Kiln(){
        if(Age<=30){
            KilnPrint();
            // Route the kiln back across the original player's feet if the player
            // deliberately sets a near-side hearth. No enemy lookup after placing it.
            if(local&&Age==10){
                var cursor=Main.MouseWorld;
                if(Near(cursor,stand,272)&&!Near(cursor,aim,86)&&
                   WorldGen.InWorld((int)cursor.X/16,(int)cursor.Y/16,8)&&
                   Collision.CanHitLine(captain.Center,1,1,cursor,1,1)){
                    feature=1;root=cursor;Send();
                }else if(Marked() is NPC foe){
                    var seat=foe.Center+Y*sole;
                    var estimate=seat+Bound(foe.velocity*21,412);
                    bool open=WorldGen.InWorld((int)estimate.X/16,(int)estimate.Y/16,8)&&
                        Collision.CanHitLine(captain.Center,1,1,estimate,1,1);
                    root=open?estimate:seat;
                    feature=2;Send();
                }
            }
            float t=U(Age,0,30);
            var stall=Mix(origin,KilnFront,.23f);
            here=(Age<=10?Mix(origin,stall,S(U(Age,0,10))):Mix(stall,Vent,S(U(Age,10,30))))+
                X*(24*Sin(2*PI*t))-Y*(34*Sin(PI*t));
            if(local&&Age==30){
                // One verdict from a genuine departure and crossing or a continuous lay.
                if(walk.Verdict==2)heading=walk.Hand;
                Decide(walk.Verdict,Age,marks[marksUsed-1]);
            }
        }else if(Age<=50)MoveHit(Ember(U(Age,30,50)),1,Route==0?69:44);
        else Release(Ember(1),new Vector2(side*14,-22),50);
    }
    // 23. A landing wins if the player really broke contact and settled on a
    // surface before the hare. Read a short support profile once; stop at gaps.
    Vector2 SnowSeat=>Echo(30,185)+Y*(sole+11);
    Vector2 CloudFoot=>SnowSeat-X*57-Y*178;
    Vector2 JackDrop=>feature==1?berth:SnowSeat;
    float IceBow=>Route==0?0:Math.Clamp(berth.Y-tip.Y,0,76);
    float Uplift(float t)=>IceBow*Sin(PI*Uprush(t));
    static float Uprush(float t)=>Math.Clamp(t*1.33f,0,1);
    Vector2 Ice(float t){
        if(Route==0)return JackDrop-Y*(196*Glide(t))+X*(47*Sin(PI*t));
        return Mix(JackDrop,spur,Glide(t))-Y*(5*Sin(PI*t)+Uplift(t));
    }
    // Owner-side input buffer only: surface, direction, crest and endpoint
    // already travel in the decision packet. Don't count displacement from
    // knockback, or the first few steps lost to inherited skid, as intentions.
    int strideTicks,travelDir,lastRun,runTick,landingAge,brakeDir,brakeAge;
    int BrakeInput(bool stable){
        if(Age==1){
            strideTicks=travelDir=lastRun=landingAge=brakeDir=0;runTick=brakeAge=-90;
        }
        var key=captain.controlLeft==captain.controlRight?0:captain.controlRight?1:-1;
        if(!stable&&Abs(captain.velocity.Y)>1.1f){
            departed=true;
            if(grounded){landingAge=brakeDir=0;grounded=false;}
        }
        if(departed&&stable&&!grounded){
            grounded=true;landingAge=Age;
            if(Age-brakeAge>4)brakeDir=0;
        }
        if(captain.controlLeft&&captain.controlRight||key!=0&&key==-brakeDir)brakeDir=0;
        if(key!=0&&key==-lastRun&&Age-runTick<=3&&(!grounded||Age-landingAge<=8)){
            if(brakeDir==0){
                brakeDir=key;brakeAge=Age;
            }
            // A held input cannot renew its own buffer every tick.
            lastRun=0;
        }
        if(key!=0&&captain.velocity.X*key>=.25f){
            strideTicks=key==travelDir?strideTicks+1:1;
            travelDir=key;
            if(strideTicks>=4){lastRun=key;runTick=Age;}
        }else strideTicks=0;
        if(!stable||!grounded)return 0;
        return key!=0?key:brakeDir!=0?brakeDir:side;
    }
    void Jack(){
        if(local&&Age<=26){
            bool stable=Abs(captain.velocity.Y)<.25f&&Collision.TileCollision(captain.position,Y*3,captain.width,captain.height).Y<2;
            int slide=BrakeInput(stable);
            // Sliding only begins on solid footing.
            if(Age==26){
                // Start above the mark, not inside the first platform under a falling target.
                // Stop at the first supported bank. No horizontal traversal through gaps.
                var probe=new Vector2(SnowSeat.X,Min(aim.Y-22,SnowSeat.Y-36));
                var basePt=FloorGrip(probe,184,out bool exists);
                feature=exists?1:0;
                berth=exists?basePt-Y*16:SnowSeat;
                spur=tip=berth;
                if(slide!=0&&exists){
                    // Read the resulting bank once before the first impact.
                    for(int i=0;i<28;i++){
                        var next=FloorGrip(spur+new Vector2(slide*8,10),14,out bool ok);
                        if(!ok||Abs(next.Y-spur.Y-16)>6||Abs(next.Y-16-berth.Y)>8||
                           Collision.SolidCollision(next-new Vector2(7,26),14,25))break;
                        spur=next-Y*16;
                    }
                }
                int skid=Near(spur,berth,37)?0:SignOr(spur.X-berth.X,side);
                // Reversing the bank at touchdown piles snow up ahead of the
                // shoe. Measure the actual corridor once, and lower the plume
                // if there is a ceiling. Never send a point through solid terrain.
                if(skid!=0&&skid==brakeDir){
                    float crest=76;
                    for(int i=1;i<=16&&crest>0;i++){
                        float t=i/16f;
                        var point=Mix(berth,spur,Glide(t))-Y*(5*Sin(PI*t));
                        float wave=Sin(PI*Uprush(t));
                        if(wave<=.01f)continue;
                        float lift=crest*wave;
                        var ceiling=Collision.TileCollision(point-new Vector2(9,9),-Y*lift,18,18);
                        if(-ceiling.Y<lift-.01f)crest=Max(0,(-ceiling.Y-.4f)/wave);
                    }
                    if(crest>9)tip=berth-Y*crest;
                }
                Decide(skid,Age,spur);
            }
        }
        if(Age<=26){
            float t=U(Age,0,26);
            here=Mix(origin,CloudFoot,S(t))-Y*(51*Sin(PI*t));
        }else if(Age<=34){
            float t=U(Age,26,34);
            MoveHit(Mix(CloudFoot,JackDrop,t*t),1,49);
        }else if(Age<=38)here=JackDrop-Y*(9*Sin(PI*U(Age,34,38)));
        else if(Age<=54)MoveHit(Ice(U(Age,38,54)),2,Route==0?43:46);
        else Release(Ice(1),Route==0?-Y*12:new Vector2(Route*11,0),54);
    }
}
