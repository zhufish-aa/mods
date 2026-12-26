using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
namespace Aftertides;

public sealed partial class WakeTrace
{
    float FlightTicks=>Math.Clamp(Round(reach/38f),5,14);
    // Flight is swept, not sampled: fast deliveries do not skip thin enemies between updates.
    void Flight(float frames,int dye=0,float width=16)
    {
        float u=Sat(Frame/frames);
        Vector2 h=L(Origin,Focus,u),tail=L(Origin,Focus,(Frame-1.8f)/frames);
        Thread(tail,h,width,dye);
        Thread(L(Origin,Focus,(Frame-4)/frames),tail,-2,dye);
        int mark=Slot switch {5 or 37=>43,17=>26,29=>8,33=>31,_=>-1};
        if(mark>=0){
            float tilt=Slot is 5 or 37?D.Y*.27f:angle;
            Seal(mark,h,Slot is 5 or 37?64:54,47,tilt,.88f,true);
        }
        Pin(h,mark>=0?.61f:.93f,angle,dye);
    }
    void LongPhrase()
    {
        float flight=FlightTicks;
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
                        Pin(point,.57f,a);
                    }
                } else {
                    var chip=There(116*g,turn*37*Sin(f*PI));
                    Bend(Focus,There(55*g,turn*47),chip,17);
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
