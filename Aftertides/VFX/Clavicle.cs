using System;
using Microsoft.Xna.Framework;
using Terraria;
using static Aftertides.Filigree;
using static Aftertides.VFXEasing;
using static System.MathF;

namespace Aftertides;

public abstract partial class TideLord
{
    // All visual times are the last COMPLETED AI tick. The note simulation,
    // the particle launch and these material poses share the same origin.
    partial void ZenithInk(Vector2 camera,bool front){
        var m=Stanza.Read(Index,Phase,Tick-2);
        var here=C-camera;
        if(Tick<=1||escaping!=0)return;
        int a=m.Age,s=m.Side;
        Vector2 q=Mark-camera;
        float t=(Tick-2)*.032f;
        int key=unchecked(NPC.whoAmI*28081+Index*19531+(Tick-2-a)*441+Phase*15983);
        if(Index==16){
            if(m.Theme==0){
                if(!front){
                    float wake=EaseOutExpo(a/44f)*(1-EaseInCubic((a-147)/33f));
                    TideFX.Stamp(Sigil.SextantSail,q,new(565,487),-.24f*t*s,Aureole.Midnight,wake*.87f,t,.05f);
                    for(int j=0;j<3;j++){
                        float r=j*Tau/3f+s*t*.57f;
                        var end=q+U(r)*(201+19*Sin(t*2.1f+j));
                        TideFX.Stamp(Sigil.CompassVane,end,new(163,147),r+PI*.6f,Aureole.Winter,.6f*wake,-t);
                    }
                    Pen(q,here,22,Aureate,wake*.64f,t,0,71*Sin(t));
                    Aureole.Eye(q,a-54,123,276,false,t,key);
                }else{
                    Flare(q,433,Aureate,a-107,key+33,.91f);
                    Flare(here,199,Frosted,a-54,key+2,.89f);
                }
            }else if(m.Theme==1){
                var n=X(-zAxis.Y,zAxis.X);
                float angle=zAxis.ToRotation();
                float pull=EaseInCubic(a/54f);
                if(!front){
                    if(a<54){
                        for(int h=-1;h<=1;h+=2){
                            Vector2 bow=here+n*(h*(111-pull*64));
                            TideFX.Stamp(Sigil.SextantSail,bow,new(246,195),angle+h*(1.02f-pull*.8f),Frosted,.68f+pull*.27f,t*h);
                        }
                    }else if(a<108){
                        Span<Vector2> wake=stackalloc Vector2[18];
                        float shed=EaseInCubic((a-82)/26f);
                        for(int h=-1;h<=1;h+=2){
                            for(int i=0;i<wake.Length;i++){
                                float u=i/17f;
                                wake[i]=q+zAxis*((Min(82,a)-53-u*Min(17,a-53))*44-638)+n*h*(39+u*(18+22*Sin(11*u+t*7)));
                            }
                            TideFX.Trail(wake,64*(1-shed),h==1?Aureate:Aureole.Winter,.99f,-t*2,shed);
                            TideFX.Trail(wake,17*(1-shed),Aureole.Pearl,.92f,t*3,shed);
                        }
                    }
                }else{
                    Flare(zTarget-camera,229,Aureate,a-54,key,.78f,angle);
                    if(a is >=48 and <83)TideFX.Stamp(Sigil.CompassVane,here+zAxis*58,new(264,188),angle,Aureate,.9f,t);
                }
            }else if(!front){
                float tempo=(a-34f)/(Expert?7:9);
                for(int d=-1;d<=1;d+=2){
                    var pole=q+X(469*d,134*Sin(Max(0,tempo)*.29f)*s);
                    TideFX.Stamp(Sigil.Noctant,pole,new(138,177+31*Cos(t*2)),t*d*.64f,d>0?Aureole.Winter:Aureate,.85f,t);
                    Pen(here,pole,14,Aureole.Winter,.61f,t,0,-63*d);
                }
            }
        }else if(m.Theme==1){
            int dt=a-64;
            if(!front){
                if(a>=9&&a<=87){
                    float approach=1-EaseInOutQuint((a-9)/55f),fade=EaseInCubic((a-64)/23f);
                    for(int h=-1;h<=1;h+=2){
                        float r=1.15f*s*approach;
                        var e=U(r)*h;
                        var fish=q+e*approach*521;
                        var tone=h>0?Aureole.Summer:Aureole.Winter;
                        var tilt=r+(h>0?PI:0);
                        Pen(fish,fish+e*(175+242*approach),53,tone,.81f*(1-fade),t*h,fade,h*93);
                        TideFX.Stamp(h>0?Sigil.Solfish:Sigil.Lunafish,fish,new(275,242+31*Sin(5*t)),tilt,tone,1-fade,t*h,fade);
                    }
                }
                TideFX.Stamp(Sigil.EclipseTails,q,new(649),t*.3f*s,Aureole.Midnight,1-EaseInCubic((a-136)/32f),-t,.12f);
            }else Aureole.Eye(q,dt,79,346,true,t,key);
        }else if(m.Theme==2&&!front){
            float k=Max(0,(a-18f)/(Expert?6:8));
            float rise=EaseInCubic(a/36f);
            float gone=EaseInOutQuint((a-142f)/26f);
            TideFX.Stamp(Sigil.SmokePuff,q,new(204,178),.6f*t,Soot,.93f*(1-gone),t,gone);
            for(int h=-1;h<=1;h+=2){
                float theta=k*s*.105f+(h>0?0:PI);
                var knot=q+U(theta)*(85-44*rise);
                var hue=h>0?Aureole.Summer:Aureole.Winter;
                TideFX.Stamp(Sigil.EclipseTails,knot,new(178,135),theta+PI*.5f,hue,.91f*(1-gone),-t,gone);
            }
            Flare(q,225,Aureole.Pearl,a-36,key);
        }
    }
}
