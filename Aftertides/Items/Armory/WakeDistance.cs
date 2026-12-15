using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
namespace Aftertides;

public sealed partial class WakeTrace
{
    // Flight is swept, not sampled: fast deliveries do not skip thin enemies between updates.
    void Flight(float frames,int dye=0,float width=16)
    {
        float u=Sat(Frame/frames);
        Vector2 h=L(Origin,Focus,u),tail=L(Origin,Focus,(Frame-1.8f)/frames);
        Thread(tail,h,width,dye);
        Thread(L(Origin,Focus,(Frame-4)/frames),tail,-2,dye);
        int mark=Slot switch {5 or 37=>43,13=>25,17=>26,29=>8,33=>31,53=>33,69=>19,_=>-1};
        if(mark>=0){
            float tilt=Slot is 5 or 37 or 69?D.Y*.27f:angle;
            Seal(mark,h,Slot is 5 or 37?64:54,47,tilt,.88f,true);
        }
        Pin(h,mark>=0?.61f:.93f,angle,dye);
    }
    void LongPhrase()
    {
        float flight=Math.Clamp(Round(reach/38f),5,14);
        float f=Window(Frame,flight,Spec.Duration);
        float g=Ease(f);
        var up=-Vector2.UnitY;
        var right=Vector2.UnitX;
        switch(Slot){
            case 1: {
                // A marble makes three diminishing hops. Each touchdown splashes laterally.
                float a=Frame/(float)Spec.Duration;
                float x=Sat(a*1.43f),y=Sat((Frame-1.8f)/Spec.Duration*1.43f);
                Vector2 Hop(float m)=>L(Origin,Focus,m)+up*(Abs(Sin(PI*3*m))*(1-m*.65f)*Math.Clamp(reach*.125f,15,63));
                var p=Hop(x);
                Thread(Hop(y),p,19);
                Pin(p,1,angle+U*7);
                int beatNow=(int)(x*3);
                if(beatNow>=1) {
                    float spread=beatNow==3?Window(a,.70f,1):x*3-beatNow;
                    var at=L(Origin,Focus,beatNow/3f);
                    Arc(at,8+42*spread,4+21*spread,0,PI,PI,12,1,8);
                    Seal(0,at+up*(3+11*spread),44+80*spread,27+54*spread,0,.96f-.39f*spread,true);
                    for(int s=-1;s<=1;s+=2)Thread(at,at+right*s*(12+39*spread)+up*(18*Sin(spread*PI)),9,1);
                }
                break;
            }
            case 5: {
                if(Frame<=flight){Flight(flight,4);break;}
                for(int s=-1;s<=1;s+=2) {
                    var lamp=Focus+right*(s*(9+113*g))+up*(26*Sin(f*PI));
                    var fold=Focus+right*(s*46)+up*(-31+56*f);
                    Thread(Focus,fold,11);Thread(fold,lamp,12,4);
                    Thread(Focus,lamp,14,1);
                    Seal(24,lamp-up*9,52,58,s*.31f,.9f,true);
                    Pin(lamp+up*12,.69f,s*.19f);
                }
                break;
            }
            case 13: {
                if(Frame<=flight){Flight(flight,1,21);break;}
                if(beat==2) {
                    for(int j=0;j<3;j++){
                        float a=angle+Tau*j/3+g*1.3f;
                        Vector2 point=Focus+Ray(a)*(12+101*g);
                        Thread(point,Focus+Ray(a+Tau/3)*(12+101*g),14,1);
                        Thread(Focus,point,11);
                        Seal(25,point,52,49,a,.86f,true);
                        Pin(point,.57f,a);
                    }
                } else {
                    var chip=There(116*g,turn*37*Sin(f*PI));
                    Bend(Focus,There(55*g,turn*47),chip,17);
                    Seal(25,chip,73,67,angle+turn*f*3,.93f,true);
                    Pin(chip,.61f,angle+turn*f*3);
                }
                break;
            }
            case 17: {
                if(Frame<=flight){Flight(flight,0,24);break;}
                for(int j=-2;j<=2;j++){
                    Vector2 Eject(float w)=>Focus+right*j*48*w+up*(w*(1-w)*(472-73*Abs(j)));
                    var p=Eject(f);
                    Thread(Eject(Max(0,f-.23f)),p,15,j==0?4:0);
                    if(f>.21f||j==0)Seal(26,p,j==0?47:32,j==0?45:30,j*f*4,.89f,true);
                    Pin(p,.56f,angle+j*f);
                }
                break;
            }
            case 21: {
                float x=Verse==0?Frame/17f:1-(Frame-17)/25f;
                float prev=Verse==0?Max(0,x-.107f):Min(1,x+.08f);
                var centre=L(Origin,Focus,x);
                Thread(Origin,Focus,-2,3);
                for(int j=-2;j<=2;j++){
                    var point=centre+N*(j*21)+D*(10-Abs(j)*9);
                    Thread(L(Origin,Focus,prev)+N*j*21,point,15,j%2==0?1:3);
                    Seal(6,point-D*(Verse==0?12:-12),74-Abs(j)*12,31,angle+Verse*PI,.86f,true);
                    if(j%2==0)Pin(point,.58f,angle+Verse*PI);
                }
                Thread(centre-N*48,centre+N*48,12);break;
            }
            case 29: {
                if(Frame<=flight){Flight(flight,0,22);break;}
                for(int j=-1;j<=1;j++){
                    Vector2 Drift(float w)=>There(259*w,j*109*Ease(w)+23*Sin(w*Tau+j));
                    var sprout=Drift(f);
                    Bend(Drift(Max(0,f-.28f)),Drift(Max(0,f-.14f)),sprout,14,j==0?1:0,4);
                    Seal(8,sprout-D*14,77,56,angle+j*.51f+.28f*Cos(f*Tau),.87f,true);
                    Pin(sprout,.57f,angle+j*.33f);
                }
                break;
            }
            case 33: {
                // The pupil begins closing before the arriving spark reaches it.
                if(Frame<=flight)Flight(flight,4);
                float r=8+73*(1-Ease(Window(U,.26f,.82f)));
                for(int j=0;j<4;j++) {
                    float a=angle+Tau*j/4+g;
                    var edge=Focus+Ray(a)*r;
                    var next=Focus+Ray(a+PI/2)*r;
                    Thread(edge,next,f>0?16:-2,j%2==0?1:4);
                    Pin(edge,.73f,a);
                }
                Cameo(2,Focus,2*r+14,2*r+14,angle+g,Frame<=flight?.36f:.66f);
                if(beat==2&&f>.35f) {
                    var back=L(Focus,Origin,Window(f,.35f,.82f));
                    Thread(Focus,back,19,4);
                    Seal(31,back,83,45,angle+PI,.82f,true);
                }
                break;
            }
            case 37: {
                if(Frame<=flight) {
                    Flight(flight,1);
                    for(int j=1;j<=3;j++){
                        float k=j*.25f;
                        if(Frame/flight<k)continue;
                        Vector2 w=L(Origin,Focus,k);
                        Thread(w-N*18,w+N*18,-2,4);
                    }
                } else for(int j=-2;j<=2;j++){
                    float w=Sat(f*1.5f-.19f*Abs(j));
                    Vector2 raindrop=Focus+right*(j*30)+up*(68-224*w);
                    Thread(raindrop,raindrop+up*54,13,j%2==0?1:3);
                    Sheath(41,raindrop+up*54,raindrop,28,.85f);
                    if(j%2==0)Pin(raindrop,.55f,PI/2);
                }
                break;
            }
            case 45: {
                int across=beat==2?3:0;
                for(int j=-across;j<=across;j++){
                    float w=Sat((Frame-.54f*Abs(j))/(flight+2));
                    var advance=At(w*reach,j*31*w);
                    Thread(At(Sat((Frame-2.6f-Abs(j)*.54f)/(flight+2))*reach,j*31*w),advance,16,4);
                    if(w>.34f||j==0)Seal(j==0?24:19,advance,34,38,.17f*Sin(U*Tau+j*.8f),.9f,true);
                    if(j==0||j%2==0)Pin(advance+up*16,.46f,angle+j*.11f);
                }
                if(beat!=2)for(int j=1;j<=3;j++) {
                    float w=Sat((Frame-j*4f)/(flight+2));
                    var lamp=At(reach*w,Sin(w*Tau)*j*11);
                    Thread(L(Origin,Focus,Sat(w-.13f)),lamp,13,1);
                    if(w>0&&w<.97f)Seal(19,lamp,28,35,Sin(w*Tau)*.3f,.84f,true);
                    Pin(lamp,.52f,angle);
                }
                break;
            }
            case 49: {
                if(Verse==0) {
                    float w=Frame/18f;
                    var boat=L(Origin,Focus,w);
                    Thread(L(Origin,Focus,w-.13f),boat,18,1);
                    Arc(boat,43,20,angle,0,PI,13,4);
                    Seal(22,boat,104,82,angle,.96f,true);Pin(boat,.75f,angle);
                } else {
                    float w=(Frame-18)/27f;
                    for(int j=-1;j<=1;j++){
                        var lower=Focus+right*j*37-up*68;
                        var higher=Focus+right*j*24+up*(231*Ease(w)-68);
                        Bend(lower,Focus+right*Sin(w*Tau+j)*43,higher,15,j==0?4:3);
                        Band(5,lower,higher,j==0?58:39,j==0?.9f:.8f);
                        if(w>.32f)Seal(14,L(lower,higher,Sat(1.34f*w-.22f)),53,31,-PI/2,.69f,true);
                        Seal(32,higher,39,34,-PI/2+w,.83f,true);
                        Pin(higher,.54f,-PI/2);
                    }
                }
                break;
            }
            case 53: {
                if(Verse==0){
                    Flight(17,1,21);
                    for(int j=-2;j<=2;j++)
                        Thread(At(0,j*12),At(reach*Frame/17f,j*12),-1.5f,j==0?4:0);
                    for(int j=1;j<=3;j++)
                        if(Frame>=4*j){
                            var key=At(reach*.25f*j,(j%2==0?-1:1)*12);
                            Seal(33,key,43,42,angle*.28f,.9f,true);
                            Pin(key,.45f,angle);
                        }
                } else {
                    // Hold the penultimate note for three ticks, then strike through the
                    // cursor rather than stopping the echo a few pixels short of a moving target.
                    float w=Window(Frame,20,35);
                    var note=At(reach*.75f,-12);
                    Thread(note,Focus,-2,4);
                    Seal(33,note,53,53,w*.35f,.82f,true);
                    Pin(note,.66f,angle+w*2);
                    if(w>0){
                        var tip=L(note,There(81),Ease(w));
                        Bend(note,There(-reach*.12f,19),tip,19,1);
                        Thread(There(-48),There(48),17,4);
                        Band(6,note,tip,34,.78f);
                        Pin(tip,.73f,angle,1,22);
                    }
                }
                break;
            }
            case 61: {
                if(Verse==0) {
                    for(int j=-1;j<=1;j++){
                        float w=Frame/16f;
                        var p=At(reach*w,Sin(w*PI)*j*61);
                        Thread(At(reach*(w-.10f),Sin((w-.10f)*PI)*j*61),p,16,1);
                        Seal(17,p-D*17,76,51,angle+j*.48f,.83f,true);
                        Pin(p,.58f,angle+j*.48f);
                    }
                } else {
                    float w=(Frame-16)/27f;
                    var baseAt=Focus+up*(157*Ease(w))+right*(27*Sin(Tau*w));
                    Flower(baseAt,17+49*w,6,w*PI,16,1);
                    Seal(35,baseAt,48+99*w,48+99*w,w*PI,.88f,true);
                    Pin(baseAt,.79f,w*3,0,25);
                }
                break;
            }
            case 65: {
                float w=Sat(Frame/flight);
                var hinge=At(reach*.5f,Sin(PI*w)*turn*47);
                var tip=At(reach*w);
                Thread(Origin,hinge,w>.44f?12:-2,0);
                Thread(hinge,tip,w>.44f?16:-2,1);
                if(w<=.44f)Thread(Origin,tip,15,1);
                Cameo(9,hinge,54,54,angle+PI*w,.9f);
                if(w>.44f)Band(8,hinge,tip,24,.77f);
                Pin(hinge,.61f,angle+PI*w);Pin(tip,.74f,angle);
                if(f>0) {
                    float a=angle+turn*(beat==2?PI*.5f:.45f)*Ease(f*2);
                    Vector2 end=Focus+Ray(a)*(178*Sin(f*PI*.72f));
                    Thread(Focus,end,18,3);Band(8,Focus,end,33,.88f);Pin(end,.62f,a);
                    for(int j=1;j<=5;j++) {
                        var p=L(Focus,end,j/6f);
                        Thread(p,p+Side(Ray(a))*(j==3?19:10),-2,1);
                    }
                }
                break;
            }
            case 69: Lift();break;
            case 77: {
                if(Verse==0){
                    float w=Frame/16f;
                    var boat=At(reach*w);
                    Thread(At(reach*(w-.13f)),boat,21,1);
                    Arc(boat,39,15,angle,0,PI,12);
                    Thread(boat-D*26,boat-N*32,12,1);
                    Thread(boat-N*32,boat+D*32,12,1);
                    Band(14,boat-D*62,boat+D*62,64,.93f);
                    Seal(46,boat-N*12,41,33,angle,.75f,true);
                    Pin(boat,.57f,angle);
                } else {
                    float w=(Frame-17)/20f;
                    Vector2 last=Focus;
                    for(int j=1;j<=6;j++){
                        float fold=Sat(w*6-j+1);
                        if(j==1||fold>0){
                            Vector2 p=At(reach*(1-(j-1+fold)/6f),fold*(j%2==0?-1:1)*37);
                            var tangent=Side((p-last).SafeNormalize(-D));
                            float lean=(j%2==0?-1:1)*17*fold;
                            Bend(last,(last+p)*.5f+tangent*lean,p,15-j*.47f,j%2==0?1:3,5);
                            Sheath(j%2==0?41:21,last,p,34-2*j,.63f-j*.03f);
                            if(fold<1||j==6) {
                                Seal(43,p,56,49,angle*.29f,.85f,true);
                                Pin(p,.54f,angle+PI+j*.64f);
                            }
                            last=p;
                        }
                    }
                }
                break;
            }
        }
    }
}
