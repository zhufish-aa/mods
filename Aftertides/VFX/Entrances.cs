using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

// Non-damaging presentation only. No function below spawns or changes a hazard.
// A limb grows from its local socket. Its glint travels lengthways across an
// actual warped surface while the tip bends away from the curve at a slower rate.
internal static partial class Surge
{
    static readonly int[] Glazes={
        0xF4B249,0xF4B249,0xF4B249,0xF4B249,0xF4B249,
        0x97C7EE,0xD7823D,0x6BAF42,0xD46118,0x67CEFF,
        0x6954D2,0xD64A22,0x38B89E,0x2587BD,0xBA224D,
        0x28B9B6,0x357DE9,0xDA6436,0x309FFF,0xE8A949
    };
    static readonly Sigil[] KeyInstruments={
        Sigil.Chanter,Sigil.Wick,Sigil.Leeward,Sigil.Crazing,Sigil.Furnace,
        Sigil.Boreal,Sigil.Remontoire,Sigil.Mangrove,Sigil.SunTalon,Sigil.Viaduct,
        Sigil.IrisGate,Sigil.Thurible,Sigil.Glasswing,Sigil.Bellmouth,Sigil.HibiscusTrain,
        Sigil.Calyx,Sigil.Meridian,Sigil.Farol,Sigil.Solfish,Sigil.Plume
    };
    readonly partial struct Rig
    {
        Spectrum AnswerInk=>new(c.Edge,RGB(Glazes[id]),c.Core);
        Vector2 Seat(int hand)=>id switch{
            0=>A(.72f*hand,-.20f),1=>A(.52f*hand,.24f),2=>A(.69f*hand,-.25f),3=>A(.58f*hand,-.20f),4=>A(-.48f,.03f),
            5=>A(-.49f,-.58f),6=>A(.38f*hand,.42f),7=>A(.44f*hand,.32f),8=>A(.53f*hand,-.2f),9=>A(.32f*hand,-.35f),
            10=>A(.44f*hand,-.36f),11=>A(.54f*hand,.19f),12=>A(.59f*hand,-.13f),13=>A(.58f*hand,.19f),14=>A(.49f*hand,.33f),
            15=>A(.49f*hand,.32f),16=>A(.43f*hand,-.38f),17=>A(.49f*hand,.37f),18=>Rad(cycle+PI*.5f*hand,.70f),_=>A(.53f*hand,-.48f)
        };
        void CurtainWing(int hand,int section,Vector2 root,Vector2 tip,float curl,float breadth,float rise,float shut,
                          float amount,Spectrum glaze,Sigil tool,bool mirror=false,bool across=false)
        {
            Vector2 offset=tip-root;
            float length=offset.Length();
            if(length<4||amount<=.01f||shut>=1)return;
            Vector2 cross=N(offset/length);
            float part=section*1.32f+wind+hand*.81f;
            Span<Vector2> rib=stackalloc Vector2[13];
            for(int j=0;j<rib.Length;j++){
                float k=j/(rib.Length-1f);
                float sleeve=k*(1-k)*(3*curl+.09f*length*Sin(k*6.2f-part));
                rib[j]=root+k*offset+cross*sleeve;
            }
            float flow=beat*.83f+section;
            float glazeAt=rise*1.7f-.31f+shut*.51f;
            TideFX.Warp(tool,rib,breadth,glaze,amount*.89f,flow,shut,
                reversed:!across,flipX:mirror,landscape:across,glint:glazeAt,flex:.17f);
            if(!quiet&&length>27){
                Vector2 tangent=cross*hand;
                Plume(rib[10],rib[7]+tangent*breadth*.19f,rib[4]-tangent*breadth*.23f,root,
                    breadth*.112f,glaze,amount*.72f,-flow,shut);
            }
            int lift=t+22-section*2-(hand>0?3:0);
            Vector2 outward=offset/length;
            if((uint)lift<=2)TideFX.Flash(rib[10],Min(47,breadth*.72f),glaze,lift,amount*.91f);
            Scatter(742+section*3+hand,rib[10],outward*3+cross*(hand*2.17f),Grain(id),glaze,
                quiet?3:8,4.1f,22,8,.09f,lift);
        }
        void Curtain()
        {
            if(shift<=.003f)return;
            float u=Unit(1+t/(phase==0?80f:60f));
            float up=EaseInOutQuint(u/.50f),release=EaseOutExpo((u-.61f)/.39f);
            float ash=EaseInOutQuint((u-.69f)/.31f);
            float presence=.91f*o*shift*(quiet?.73f:1);
            TideFX.Stamp(Sigil.SmokePuff,A(0,-.02f),X(2.80f*r,2.21f*r),tilt+.1f*Sin(beat),c,.48f*presence,beat,ash);
            // The wake follows real inter-tick displacement. Pausing the actor
            // cannot generate a fake trail at a moving camera's expense.
            if(!quiet&&actor.velocity.LengthSquared()>8f){
                Span<Vector2> path=stackalloc Vector2[9];
                int n=Travel(actor,actor.oldPos,camera,path,8);
                if(n>1)TideFX.Trail(path[..n],.47f*r,c,presence*.35f,beat,ash);
            }
            // Studio direction for each silhouette; the colour pivot and trajectory
            // are tied to this creature, not to a shared circular screen flare.
            for(int h=-1;h<=1;h+=2){
                float a=EaseInOutQuint((u-(h>0?.08f:0))/.51f);
                float snap=EaseOutBack((u-.58f-(h>0?.031f:0))/.37f);
                float flutter=Sin(PI*u*2+.25f*h);
                float d=.28f+.72f*a,stretch=.78f+.22f*a+.12f*snap;
                var root=Seat(h);var glaze=h<0?c:AnswerInk;
                Vector2 end;float bow,wide;
                bool across=false;
                var sigil=KeyInstruments[id];
                switch(id){
                case 0: // clamp: the wrists tuck in at the sound
                    end=A(h*(.82f+.47f*d-.17f*snap),-.17f-.56f*a+.34f*snap);bow=h*.16f;wide=.68f;break;
                case 1: // counterweighted lantern tassels
                    end=A(h*(.43f+.38f*d)+.21f*flutter,.45f+.92f*stretch-.18f*snap);
                    bow=-.21f*flutter;wide=.36f;break;
                case 2:
                    end=A(h*(.82f+.73f*d),-.32f-.67f*a+.42f*snap);bow=h*(.14f+.33f*snap);wide=.53f;break;
                case 3:
                    end=A(h*(.69f+.43f*d-.15f*snap),-.37f-.59f*d+h*.19f*release);
                    wide=.78f;bow=.18f*h;break;
                case 4: // two banks rooted at different parts of the same spine
                    root=A(h*.49f,-.12f);
                    end=A(-.31f+h*(.60f+.53f*d),-.28f-d*(h>0?.58f:.22f)-.17f*snap);
                    wide=.62f;bow=-.13f;across=true;break;
                case 5:
                    root=A(-.52f+h*.10f,-.52f);
                    end=A(-.51f+h*(.20f+.46f*d)+.09f*flutter,-.68f-.72f*d-.13f*snap);
                    wide=.65f;bow=.08f*h;break;
                case 6:
                    end=A(h*(.64f+.48f*d)+.23f*flutter,.58f+.41f*d-.26f*snap*h);
                    wide=.66f;bow=.17f*h;break;
                case 7:
                    end=A(h*(.60f+.48f*d-.17f*release),.46f+.69f*d+.17f*flutter);
                    wide=.91f;bow=.16f*h;break;
                case 8:
                    end=A(h*(.84f+.44f*d),-.19f-.53f*d-.26f*snap);
                    wide=.84f;bow=-.31f*h;break;
                case 9:
                    root=A(.04f*h,-.38f);end=A(h*(.63f+.59f*d),-.35f-.17f*d+.14f*flutter);
                    wide=.58f;bow=h*.09f;across=true;break;
                case 10:
                    end=A(h*(.81f+.32f*d),-.35f-.52f*d+.66f*release);
                    wide=.52f;bow=h*(.10f+.29f*snap);break;
                case 11:
                    end=A(h*(.83f+.24f*d)+.18f*flutter,.45f+.68f*d-.19f*snap);
                    wide=.61f;bow=h*.24f;break;
                case 12:
                    end=A(h*(1.01f+.47f*d),-.12f+.64f*flutter-.27f*snap);
                    wide=.53f;bow=h*.13f;across=true;break;
                case 13:
                    for(int j=0;j<3;j++){
                        float organ=EaseOutExpo((u-.057f*j)/.65f);
                        var socket=A(h*(.50f+.24f*j),-.21f+.17f*j);
                        var mouth=A(h*(.62f+.30f*j),-.29f+.19f*j-(.27f+.51f*organ)+.12f*release);
                        CurtainWing(h,j,socket,mouth,h*.06f*r,.41f*r,organ,ash,presence,glaze,sigil,h>0);
                    }
                    continue;
                case 14:
                    end=A(h*(.72f+.66f*d)+.31f*flutter,.48f+.41f*d-.36f*snap);
                    wide=.88f;bow=h*.29f;break;
                case 15:
                    end=A(h*(.65f+.45f*d),.45f-.71f*d-.53f*snap);
                    wide=.62f;bow=h*.31f;break;
                case 16:
                    end=Rad(h*PI*.5f+.41f+u*1.91f,1.11f+.23f*d);
                    root=Rad(h*PI*.5f+.35f+u*1.91f,.56f);
                    wide=.71f;bow=.33f;break;
                case 17:
                    end=A(h*(.92f+.19f*d),.57f-.79f*d-.35f*snap);
                    wide=.45f;bow=h*.17f;break;
                case 18:
                    root=Rad(cycle+h*PI*.5f,.77f);
                    end=Rad(cycle+h*PI*.5f+.94f+.28f*flutter,1.07f+.38f*release);
                    sigil=h<0?Sigil.Solfish:Sigil.Lunafish;wide=.59f;bow=.21f;across=true;break;
                default:
                    for(int j=0;j<3;j++){
                        float pluck=EaseInOutQuint((u-.046f*j)/.48f);
                        var basePoint=A(h*(.33f+.17f*j),-.49f+.19f*j);
                        var corona=A(h*(.43f+.36f*j+.23f*pluck+.16f*snap),
                            -.71f-.54f*pluck+.30f*j+.11f*Sin(j+beat));
                        CurtainWing(h,j,basePoint,corona,h*r*(.20f-.042f*j),r*(.41f+.057f*j),pluck,ash,
                            presence*(1-.045f*j),j==0?AnswerInk:c,j==2?Sigil.Leeward:Sigil.Plume,h<0);
                    }
                    continue;
                }
                CurtainWing(h,0,root,end,r*bow,r*wide,a,ash,presence,glaze,sigil,h>0,across);
            }
        }

        void StrikeCue(){
            if(t<0||actor.ModNPC is not TideLord lord||!lord.Bill.Declared||lord.Bill.Open)return;
            var bill=lord.Bill;
            int moment=-bill.ToBeat;
            if(moment< -bill.Hold||moment>13)return;
            int hand=(bill.Accent+phase)%2==0?-1:1;
            var from=Seat(hand);
            Vector2 outside=(from-p).SafeNormalize(-Vector2.UnitY);
            var normal=N(outside);
            float gain=EaseInCubic(1+moment/(float)bill.Hold);
            float shot=EaseOutExpo(moment/13f);
            float lose=EaseInOutQuint(moment/13f);
            float weight=o*Room(from,96)*(quiet?.58f:1)*(1-lose);
            if(weight<=.012f)return;
            float length=r*(.15f+.54f*(1-gain)+.37f*shot);
            var high=from+outside*length+normal*(r*(.16f-.13f*gain-.28f*shot));
            float ink=beat*1.6f+hand;
            float amount=(.33f+.38f*gain)*weight;
            TideFX.Stamp(Sigil.SmokePuff,from,X(1.21f*r,.87f*r),tilt,c,.48f*amount,ink,lose);
            Plume(from,from+normal*.21f*r,high-normal*.14f*r,high,
                  r*(.056f+.077f*gain),AnswerInk,amount,-ink,lose);
            if((uint)moment<3)TideFX.Flash(from,r*.58f,c,moment,weight*.82f);
            Scatter(847+hand,from,outside*3+normal*2,Grain(id),c,quiet?2:6,4.8f,19,7,.1f,moment);
        }
    }
}