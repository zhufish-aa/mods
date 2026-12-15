using System;
using Microsoft.Xna.Framework;
using static System.MathF;
namespace Aftertides;

// One performable variation for each of the twenty movements. A variation uses the same use time
// and mana as its base score. The packed input is transmitted in ai[1], never inferred from a
// spectator's controls. Its slide, reach, risk or delivery time changes, not just its colour.
public sealed partial class WakeTrace
{
    bool reprise;
    float RefrainPower()=>Slot switch {
        1=>.94f,4=>.93f,10=>1.58f,12=>.89f,18=>1.32f,21=>.92f,24=>.96f,
        30=>1.07f,34=>.89f,37=>.90f,40=>.93f,46=>.96f,50=>2.08f,
        53=>.95f,56=>.9f,62=>1.12f,65=>.94f,69=>.92f,72=>.94f,77=>.95f,_=>1
    };
    void Refrain()
    {
        var x=Vector2.UnitX;var y=Vector2.UnitY;
        float q=Spec.Repeat<=0?U:Sat((Frame-1-Verse*Spec.Repeat)/(float)(Spec.Repeat-1));
        float t=Ease(q),sign=Verse==0?1:-1;
        switch(Slot){
            case 1: { // A vertical delivery into a narrow shaft instead of three lateral bounces.
                float fall=Ease(Window(U,0,.45f));
                Vector2 moon=Focus-y*(181*(1-fall));
                Thread(moon-y*(17+47*Sin(PI*fall)),moon,23,1);
                Seal(47,moon,57,57,angle+fall*PI,.89f,true);
                Pin(moon,.85f,angle+fall*PI,0,27);
                if(U>.42f){
                    float wake=Window(U,.42f,1);
                    for(int s=-1;s<=1;s+=2){
                        Vector2 side=Focus+x*(s*(13+91*wake))-y*(137*Sin(PI*wake));
                        Bend(Focus,Focus-y*117,side,14);
                        Seal(0,side,58,41,s*(wake-.5f),.84f,true);
                        Pin(side,.56f,PI/2+s*wake);
                    }
                }
                break;
            }
            case 4: {
                float a=angle+turn*(U-.5f)*Tau;
                for(int j=0;j<3;j++){
                    float rot=a+j*Tau/3;
                    var tip=Origin+Ray(rot)*(93+18*Sin(U*PI));
                    Bend(Origin,Origin+Ray(rot-turn*.79f)*69,tip,16,j==1?1:0);
                    Arc(Origin,98,98,rot,-turn*.62f,.62f*turn,12,1,5);
                    Sheath(1,Origin,tip,52,.86f);
                    Pin(tip,.65f,rot);
                }
                break;
            }
            case 10: {
                if(Frame>12){
                    // The crossing is over. The silk fans out, with no second damage window.
                    float tail=Window(Frame,12,24);
                    if(tail>=1){Projectile.Kill();return;}
                    Opacity=.47f*(1-tail);
                    for(int j=-1;j<=1;j+=2){
                        var feather=There(98+47*tail,34*j*Ease(tail));
                        Bend(Focus,There(84,7*j),feather,-1.75f,1);
                        Seal(2,feather,63-29*tail,41-18*tail,angle+j*tail,.88f,true);
                    }
                    return;
                }
                float e=Ease(Frame/11f);
                var tip=There(98*e);
                Thread(Origin,tip,22,1);
                for(int j=-1;j<=1;j+=2) {
                    var a=L(Origin,tip,Sat(e*1.4f));
                    Arc(a,35,23,angle,j*1.78f,-j*1.77f,11,3,7);
                }
                Band(15,L(Origin,tip,.46f),tip,39,.85f);
                Seal(2,tip,103,72,angle,.91f,true);
                Pin(tip,.77f,angle);Opacity=1-.64f*e;break;
            }
            case 12: {
                float r=27+234*Sin(PI*Ease(U));
                Vector2 baseAt=At(11),tip=At(r);
                for(int j=-1;j<=1;j++) {
                    Thread(baseAt+N*j*8,tip,13,j==0?1:0);
                    Thread(At(r*.7f,j*11),tip,8,4);
                }
                Cameo(0,(baseAt+tip)*.5f,38,r*1.14f,angle+PI/2,.88f);
                Pin(tip,.79f,angle,1,21);
                break;
            }
            case 18: {
                float z=Sin(PI*t);
                var pool=Origin+x*sign*78+y*42;
                var tip=pool-y*(210*z);
                Arc(pool,92,18,0,0,Tau,18,4);
                for(int j=-1;j<=1;j++){
                    var end=tip+x*j*(29+39*z);
                    Bend(pool+x*j*26,pool-y*113+x*j*13,end,18,j==0?4:0);
                    Band(0,pool+x*j*26,end,54,.82f);
                    if(z>.22f)Seal(4,end+y*17,50,39,-PI/2,.76f,true);
                    Pin(end,.64f,-PI/2);
                }
                Seal(5,pool,130,59,0,.73f,true);
                break;
            }
            case 21: {
                Vector2 middle=Focus+y*sign*(184-368*t);
                Thread(Focus-y*187,Focus+y*187,-2,3);
                Thread(middle-x*61,middle+x*61,18,1);
                for(int j=-2;j<=2;j++){
                    var root=middle+x*j*26;
                    var tip=root-y*sign*(54-Abs(j)*11);
                    Thread(root,tip,14,j%2==0?1:3);
                    Sheath(6,root,tip,36,.87f);
                    Pin(tip,.54f,-PI*.5f*sign);
                }
                break;
            }
            case 24: {
                float open=Ease(Window(U,.3f,.83f)),r=31+121*open;
                Ring(Origin,r,15,0,19);
                Cameo(1,Origin,r*2.41f,r*2.41f,angle-U*1.3f+open*2.1f,.85f,false);
                for(int j=0;j<8;j++) {
                    float a=angle+Tau*j/8-U*1.3f+open*2.1f;
                    var tip=Origin+Ray(a)*(r+23);
                    Thread(Origin+Ray(a)*r*.78f,tip,19,j%2==0?4:1);
                    if(j%2==0)Pin(tip,.82f,a);
                }
                break;
            }
            case 30: {
                // Both notes stay on the launch anchor even if you move.
                float r=Verse==0?26+138*t:164-138*t;
                Arc(anchor,r,r*.65f,0,0,Tau,18,0,17);
                for(int j=0;j<5;j++){
                    float a=j*Tau/5+sign*t;
                    Vector2 end=anchor+new Vector2(Cos(a),.65f*Sin(a))*r;
                    Thread(anchor,end,12,j%2);
                    Seal(8,end,33+.17f*r,24+.14f*r,a,.8f,true);
                    Pin(end,.55f,a);
                }
                break;
            }
            case 34: {
                float z=154-308*t;
                var sun=Focus+x*(z*sign);
                Thread(sun-x*73,sun+x*73,26,4);
                Arc(sun,71,19,0,0,Tau,14,0,12);
                Thread(Focus-x*231,Focus+x*231,-2,1);
                Cameo(3,sun,119,119,angle+t*2,.83f);
                Pin(sun,.69f,angle+t*2,1,32);
                break;
            }
            case 37: {
                for(int j=-2;j<=2;j++){
                    float e=Ease(Window(U,.068f*Abs(j),.76f+.08f*Abs(j)));
                    var spot=Focus+x*(j*e*95)+y*(-154+e*298);
                    Thread(spot,spot-y*48-x*j*16,17,j%2==0?1:3);
                    if(j==0||e>.08f)Seal(43,spot-y*14,53,49,j*.21f,.88f,true);
                    Pin(spot,.54f,PI/2-j*.19f);
                }
                break;
            }
            case 40: {
                float a=angle+turn*Tau*(U-.5f);
                var moon=Origin+Ray(a)*(119+44*Sin(U*PI));
                Bend(Origin,Origin+Ray(a-.54f*turn)*86,moon,16);
                Arc(moon,39,43,a,-1.88f,3.76f,19,1);
                Cameo(7,moon,96,96,a,.84f);
                Pin(moon,.79f,a,1,36);
                break;
            }
            case 46: {
                Cameo(10,Focus,70,78,0,.91f);
                Pin(Focus,.66f,angle,0,33);
                float h=241*Ease(Window(U,.09f,.62f));
                for(int j=-1;j<=1;j+=2) {
                    var end=Focus+y*h*j;
                    Thread(Focus,end,22,1);
                    Bend(Focus,Focus+x*j*62,end,13,4);
                    Band(4,Focus,end,58,.82f);
                    if(h>70)Seal(31,end-y*19*j,49,42,PI/2*j,.78f,true);
                    Pin(end,.63f,PI/2*j);
                }
                break;
            }
            case 50: {
                if(Frame>13){
                    // Falling shards are visual only; the first beat has spent the whole bloom.
                    float tail=Window(Frame,13,24);
                    if(tail>=1){Projectile.Kill();return;}
                    Opacity=.45f*(1-tail);
                    for(int j=0;j<7;j++){
                        float a=angle+.51f+j*Tau/7;
                        var drift=Focus+Ray(a)*(172+11*tail)+y*(49*tail*tail);
                        Seal(32,drift,42-20*tail,25-9*tail,a+tail*1.52f,.82f,true);
                    }
                    return;
                }
                float g=Ease(Frame/12f);
                Flower(Focus,28+144*g,7,angle+g*.51f,19,1);
                for(int j=0;j<7;j++) {
                    var a=angle+g*.51f+j*Tau/7;
                    var petal=Focus+Ray(a)*(28+144*g);
                    Thread(Focus,petal,18,j%2);
                    Sheath(32,L(Focus,petal,.28f),petal,53,.76f);
                    Pin(petal,.67f,a);
                }
                Seal(42,Focus,87,87,angle+g,.9f,true);
                Pin(Focus,.78f,angle+g,4,41);Opacity=1-.56f*g;break;
            }
            case 53: {
                if(Verse==0){
                    Seal(33,Focus,83,83,-.33f*t,.93f,true);
                    Pin(Focus,.68f,angle-t*.36f,0,29);
                    for(int j=-2;j<=2;j++) {
                        Thread(There(-125*t,j*17),There(125*t,j*17),14,j%2==0?0:1);
                    }
                }else{
                    float z=Ease(Window(q,0,.94f));
                    var note=At(reach*(1-z),34*Sin(z*2*Tau));
                    var last=At(reach*(1-Sat(z-.19f)),34*Sin(Sat(z-.19f)*2*Tau));
                    Thread(last,note,23,1);
                    for(int j=-1;j<=1;j++){
                        var p=note+N*33*j;
                        Seal(33,p,38,37,.22f*j,.78f,true);
                        Pin(p,j==0?.71f:.54f,angle+PI,0,19);
                    }
                }
                break;
            }
            case 56: Waltz();break;
            case 62: {
                float r=22+132*Sin(PI*t);
                float start=angle+Verse*PI/3+U*2;
                for(int j=0;j<5;j++) {
                    float a=start+j*Tau/5;
                    var p=Origin+Ray(a)*r;
                    Arc(Origin,r,r,a,-.61f,1.22f,20,j%2,6);
                    Seal(17,p,75,53,a+PI/2,.83f,true);
                    Pin(p,.61f,a+PI/2);
                }
                break;
            }
            case 65: {
                float a=angle+turn*U*Tau;
                Vector2 edge=Focus+Ray(a)*187;
                Ring(Focus,187,-2,3,23);
                Thread(Focus,edge,18,0);
                for(int j=1;j<=8;j++){
                    Vector2 point=L(Focus,edge,j/9f);
                    Thread(point,point+Side(Ray(a))*(j%2==0?19:10),10,1);
                }
                Band(8,Focus,edge,37,.87f);
                Cameo(9,Focus,75,75,a,.84f);
                Pin(Focus,.55f,a,1,29);Pin(edge,.66f,a);
                break;
            }
            case 69: Lift();break;
            case 72: Eclipse();break;
            case 77: {
                for(int j=-1;j<=1;j+=2) {
                    Vector2 Goose(float p)=>At(reach*(Verse==0?p:1-p),j*74*Sin(p*Tau)*sign);
                    var head=Goose(t);
                    Thread(Goose(Sat(t-.17f)),head,18,j<0?3:1);
                    Vector2 wing=head-D*sign*41+N*j*(29+21*Sin(q*Tau*2));
                    Thread(wing,head,14,j<0?1:3);
                    Thread(wing,head-D*sign*29,11);
                    Seal(j<0?41:21,head,97,58,angle+Verse*PI,.89f,true);
                    Pin(head,.57f,angle+Verse*PI,0,24);
                }
                break;
            }
        }
    }
}
