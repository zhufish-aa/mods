using Microsoft.Xna.Framework;
using System;
using static System.MathF;
using static Aftertides.ShorePrint;
namespace Aftertides;

internal readonly partial struct ShoreInk
{
    void Badge(int i,Vector2 p)
    {
        float angle=Sin(2.7f*t);
        switch(i){
            case 0:Crab(p,angle>.25f);break;
            case 1:
                Pendant(p-X(14),true,.54f);
                Pendant(p-Y(8),false,.83f);
                Pendant(p+X(14),true,.54f);
                Cord(p-X(14),p-Y(8),Sea,4,3);Cord(p-Y(8),p+X(14),Sea,4,3);
                break;
            case 2:FlyKite(p-Y(6),.64f);break;
            case 3:Vase(p,.5f+.5f*angle);break;
            case 4:Ember(p+Y(4),.78f+.20f*angle);break;
            case 5:SnowDeer(p+Y(15),3,.63f);break;
            case 6:Cel(SignalFlag,p,1.45f,angle*.11f);break;
            case 7:Shoot(p+Y(10),-1);Shoot(p+Y(10),1);break;
            case 8:
                Cel(ShorePrint.Corona,p,1.37f);
                Cel(Umbra,p+new Vector2(8*angle,-4),1.27f);break;
            case 9:Plane(p,angle*.28f);break;
            case 10:
                RayBody(p,.72f,new WellRay(new Vector2(0,96),new Vector2(-88,49),new Vector2(88,38)));break;
            case 11:
                Pendant(p+X(7),false,.88f);Pendant(p-X(7)+Y(5*angle),true,.72f);
                break;
            case 12:Timepiece(p,t*.25f,tone);break;
            case 13:Note(p-X(6)+Y(angle*5),1,false);Note(p+X(6)-Y(angle*4),2,true);break;
            case 14:Bloom(p,.9f);break;
            case 15:Mote(p);break;
            case 16:Cel(ShorePrint.Compass,p,1.68f,t*.45f);Lamp(p,Cold,17);break;
            case 17:Boat(p+Y(7),.93f,Cold);Lamp(p-Y(13),Honey,11);break;
            case 18:
                Cel(Sundial,p,1.63f,angle*.17f);
                Cel(North,p+new Vector2(11*Cos(t*2),7*Sin(t*2)),.8f,t*.27f);
                break;
            case 19:Letter(p,.86f);Lamp(p+new Vector2(8,-6),Honey,9);break;
        }
    }
    static Vector2 Loft(Vector2 lamp,int age,int order)
    {
        float phase=ShoreWalk.Ease((age-order*3)/23f);
        float drift=3*Sin(PI*phase)*(order==1?-1:1);
        return lamp+new Vector2(drift,-(order==0?38:49)*phase-4*Sin(PI*phase));
    }

    internal void Follow(ShoreHand h,Vector2 camera,int i)
    {
        var player=h.Player;
        var p=player.Center-camera;
        var piece=h.Pocket(t)-camera;
        if(!quiet||h.EchoTime>0)Badge(i,piece);
        if(h.EchoTime<=0)return;
        var origin=h.EchoCenter-camera;
        float time=290-h.EchoTime;
        float u=Unit(time/76),reach=h.EchoRange*16*(.16f+.84f*Rise(u));
        float opacity=Quint(h.EchoTime/34f);
        if(time<76){
            Wash(Sigil.TornRing,origin,2*reach,2*reach,.19f*t,tone,.44f*(1-Quint(u)),u,Quint(u)*.68f,true);
            if(!quiet)Wash(Sigil.Crest,origin,reach,reach,-.22f*t,Sea,.20f*(1-Quint(u)),1-u,u*.77f,true);
        }
        for(int n=0;n<h.EchoCount;n++){
            var echo=h.Reading(n);var at=echo.At-camera;
            if(Vector2.Distance(origin,at)>reach)continue;
            Spectrum c=new(tone.Edge,echo.Tint,tone.Core);
            Cel(ShorePrint.Compass,at,1.06f,t*.18f,opacity,tint:echo.Tint);
            Lamp(at,c,17,.52f*opacity);
            if(n==0){
                Bearing(p,at,c);
                if(time<110&&!quiet)Cord(at,piece,c,13,5,.58f*(1-Quint(time/110)));
            }
        }
    }
    internal void Close(ShoreHand h,Vector2 camera,int i)
    {
        var w=h.Record;
        int age=326-h.Flash;
        float u=age/326f;
        // A newly signed souvenir rises from the recorded site, not from
        // the player's forehead. Remote returns have their own tableau.
        if(i==5){
            SnowDeer(w.A-camera+new Vector2(-29,21),3);
        }else if(i==1){
            var l=Loft(w.A-camera,age,1);var m=Loft(w.B-camera,age,0);var r=Loft(w.C-camera,age,2);
            Cord(l,m,Honey,12);Cord(m,r,Honey,12);
            Pendant(l,true);Pendant(m);Pendant(r,true);
            // Pass below the rope but inside both quays. In particular,
            // never moor behind the player lighting the far lamp.
            if(age>9){
                float sail=ShoreWalk.Ease((age-9)/302f);
                float side=Math.Sign(w.C.X-w.A.X);
                var start=w.A+X(25*side);
                var moor=w.C-X(39*side);
                var at=Vector2.Lerp(start,moor,sail)-camera;
                Boat(at+Y(-6-9*Sin(PI*sail)+2*Sin(12*u)),ShoreWalk.Ease((age-9)/19f),Honey);
            }
        }else if(i==10){
            var surface=w.A-camera;
            Eddy(surface,t*.5f,Sea);
            Constellation(surface,w.Drawing,.92f,age,w.Age);
        }else if(i==15){
            var pocket=w.B-camera;
            var lamp=w.C-camera;
            float rest=ShoreWalk.Ease((age-32)/40f);
            float seek=ShoreWalk.Ease(age/38f);
            float side=pocket.X>lamp.X?1:-1;
            var old=pocket+new Vector2(-side*(31+4*Cos(t*3)),-23-9*Sin(t*2));
            var fly=Vector2.Lerp(old,pocket+Y(5),seek)-Y(10*Sin(seek*PI));
            if(age<82)Seam(lamp,pocket,Y(6),Honey,.83f*(1-Quint(age/82f)),9);
            Cradle(pocket,1-rest);
            if(rest<.79f){
                float settle=1-Quint((rest-.08f)/.71f);
                Mote(fly,.9f-.41f*seek,side>0,settle);
                if(seek>.01f)Cradle(pocket,1-rest,seek*(1-Quint(rest)));
            }
            float blink=Sin(PI*Unit((age-70)/38f));
            Lamp(pocket+Y(5),Honey,15,.4f*blink);
        }else if(i==19){
            var start=w.A-camera-Y(47);
            var q=start+new Vector2((ShoreWalk.Ease(u)-.5f)*162,8*Sin(u*Tau));
            for(int n=0;n<20;n++){
                float a=PI+n*PI/19;
                var star=start+new Vector2(Cos(a)*141,Sin(a)*89);
                float k=Rise((age-n*7)/16f);
                if(ShoreBook.Done(n)&&k>0){
                    Cel(North,star,.54f*k,.39f*t,1,tint:Atlas.Data[n].Pearl);
                    Lamp(star,new Spectrum(Sea.Edge,Atlas.Data[n].Pearl,Sea.Core),9*k,.5f);
                }else Cel(Rest,star,.72f,strength:.45f);
            }
            Boat(q,1.25f,Honey);Letter(q-Y(34),.7f);
            for(int k=0;k<4;k++)if((w.Bits&(1<<k))!=0){
                var bank=start+new Vector2((k-1.5f)*52,24);
                switch(k){
                    case 0:Eddy(bank,t*.52f,Sea);break;
                    case 1:Shoot(bank,1);break;
                    case 2:FlyKite(bank-Y(5),.52f);break;
                    default:Cel(Globule,bank,1.24f);Lamp(bank,Cold,15);break;
                }
            }
        }else Collect(i,h,camera,age);
    }
}
