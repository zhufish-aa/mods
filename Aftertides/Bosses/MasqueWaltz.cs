using System;
using Microsoft.Xna.Framework;
using static System.MathF;
namespace Aftertides;

public abstract partial class TideLord
{
    void WaltzScore(MasqueTime m)
    {
        int t=m.Age,s=m.Flow,c=m.Climax,r=m.Return;
        if(m.Act==0){
            if(t==c-41)firstRoom=Reading(12);
            int n=Expert?10:8;
            // Two pleats open around the outer edge of a crescent. One
            // has a cut in its lining. The body, not the train, takes it.
            for(int j=0;j<=n;j++){
                float u=j/(float)n;
                int go=c+(m.Phase switch{0=>3*j,1=>2*j+j/4*5,_=>2*j+j/3*4});
                for(int hand=-1;hand<=1;hand+=2){
                    if(hand==s&&(j==2||m.Phase==0&&j==3))continue;
                    int side=hand*s;
                    var lip=firstRoom+X(side*(139+174*u),-186+134*u*u);
                    var hem=X(-side*(382-425*u),309+144*(1-u*u));
                    int when=go+(hand>0?6:0);
                    Inlay(m,lip,hem,side<0?Stitch.Underfold:Stitch.Flounce,when,41,62);
                    if(m.Phase==2&&j%3==0&&j>=3)
                        Inlay(m,lip,X(-side*95,271),Stitch.Dart,when+11,40,45);
                }
            }
            return;
        }
        if(m.Act==1){
            int hand=SoloCard.Side;
            if(t==c-40)firstRoom=Reading(11);
            // The reverse fan preserves the location of each old stamp.
            // Even a missed invitation has a visible way out: skip the
            // outermost dart on the side of the original step.
            for(int j=0;j<3;j++){
                var point=j==0?SoloCard.Second:j==1?SoloCard.First:SoloCard.Origin;
                if((j==0&&SoloCard.Then<0)||(j==1&&SoloCard.At<0))point=SoloCard.Origin;
                int side=j==1?hand:-hand;
                int n=Expert?4:3;
                int answer=c+m.Q(j*(m.Phase==1?4:3));
                Vector2 lead=firstRoom-point;
                if(lead.LengthSquared()>226*226)lead=To(lead,226);
                for(int k=-n;k<=n;k++){
                    if(k==hand*n)continue;
                    int time=answer+(hand*k+n)*2;
                    var knot=point+X(side*(169+8*Math.Abs(k)),k*34+(j==1?77:-89));
                    var end=lead*1.3f+X(-side*342,k*45+(j==1?-166:154));
                    Inlay(m,knot,end,j==1?Stitch.Baste:Stitch.Dart,time,40,58);
                }
            }
            // The return is not part of the recorded path. It stitches
            // the present to the past; a clean arc leaves it open.
            if(t==r-36)secondRoom=Reading(9);
            for(int k=-4;k<=4;k++){
                if(Math.Abs(k)<=1&&SoloCard.Won(Index))continue;
                var knot=secondRoom+X(k*79,170-12*Math.Abs(k));
                Inlay(m,knot,X(hand*78-k*18,-359),Stitch.Dart,r+Math.Abs(k)*3,36,73);
            }
            return;
        }
        // The counterstep is body contact alone. The long, flying tails
        // are ruffles drawn behind it. Nothing invisible rides the cloth.
        if(m.Act==2)return;
        int h=Expert?6:5;
        for(int pass=0;pass<2;pass++){
            int side=pass==0?s:-s;
            int beat=pass==0?c:r;
            if(t==beat-42){
                if(pass==0)firstRoom=Reading(13);
                else secondRoom=Reading(9);
            }
            int slip=pass==0?-1:0;
            float pitch=Expert?63:72;
            for(int j=0;j<=2*h;j++){
                int k=pass==0?j-h:h-j;
                if(k==slip||k==slip+1)continue;
                int go=beat+2*j;
                float dy=side*k*pitch;
                var from=(pass==0?firstRoom:secondRoom)+X(-side*(277+53*Cos(k*.61f)),dy-k*7);
                var trace=X(side*659,side*(74-5*k));
                Inlay(m,from,trace,Stitch.Hem,go,42,82);
                if((m.Phase>0||Expert)&&Math.Abs(k)>=4)
                    Inlay(m,from,trace+X(0,Math.Sign(dy)*86),pass==0?Stitch.Dart:Stitch.Baste,go+13,41,74);
            }
        }
    }
}
