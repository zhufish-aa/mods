using System;
using Microsoft.Xna.Framework;
using static System.MathF;
namespace Aftertides;

public abstract partial class TideLord
{
    void RainScore(MasqueTime m,MasqueRun run)
    {
        int t=m.Age,s=m.Flow,c=m.Climax,r=m.Return;
        if(m.Act==0){
            int n=Expert?9:8;
            for(int bank=0;bank<2;bank++){
                int beat=bank==0?c:r;
                int side=bank==0?s:-s;
                if(t==beat-39){
                    if(bank==0)firstRoom=Reading(10);
                    else secondRoom=Reading(12);
                }
                for(int i=0;i<=2*n;i++){
                    int k=(i-n)*side;
                    int slit=bank==0?s:0;
                    if(k==slit||k==slit+s)continue;
                    // Group the launches as two compound beats, never a
                    // rectangular rain sheet; the inner contour is a boat.
                    int go=beat+i+i/3*3;
                    float x=k*(Expert?57:64);
                    Vector2 root=(bank==0?firstRoom:secondRoom)+X(x,147+72*Cos(k*.31f));
                    Inlay(m,root,X(-k*13+side*69,-448+38*Cos(k*.7f)),Stitch.Dew,go,39,64);
                    if(m.Phase==2&&i%3==0&&Math.Abs(k)>=4)
                        Inlay(m,root,X(-k*11,-353),Stitch.Pollen,go+9,37,58);
                }
            }
            return;
        }
        if(m.Act==1){
            for(int i=0;i<=1;i++){
                var drop=DanceCard.Drop(SoloCard.Origin,i==1);
                Inlay(m,drop.O,drop.D,drop.Cut,c+DanceCard.Lag(m,i==1),35,drop.Span);
            }
            if(t==r-36)secondRoom=Reading(9);
            int n=Expert?9:7;
            bool openCup=SoloCard.Won(Index);
            for(int j=-n;j<=n;j++){
                int go=r+Math.Abs(j)*2;
                if(openCup){
                    // The two true grazes turn the cup inside out. The
                    // central strip stays open through both curling lobes,
                    // not just where they left the sockets.
                    if(j==0)continue;
                    int hand=Math.Sign(j);
                    float u=(Math.Abs(j)-1)/(n-1f);
                    var lip=secondRoom+X(hand*(81+171*Sin(u*1.42f)),183-106*u*u);
                    var bud=X(hand*(132-157*u),-402+91*u*u);
                    Inlay(m,lip,bud,hand>0?Stitch.Involute:Stitch.Evert,go-2,36,71);
                    continue;
                }
                float d=j/(float)n;
                float a=1.38f*d;
                Vector2 cup=secondRoom+X(268*Sin(a),202-114*d*d);
                var spur=X(-d*282+s*57,-395+88*d*d);
                Inlay(m,cup,spur,d<0?Stitch.Involute:Stitch.Evert,go,36,71);
            }
            if(!openCup){
                for(int j=-2;j<=2;j++){
                    Vector2 point=secondRoom+X(63*j,-204+24*Math.Abs(j));
                    Inlay(m,point,X(-j*49,394),Stitch.Pollen,r+6+3*Math.Abs(j),35,63);
                }
            }
            return;
        }
        if(m.Act==2){
            int step=t-c;
            if(step is >=1 and <=36&&step%3==1){
                int arm=((step/3)%2==0?s:-s);
                var point=Mark+run.At(step+1)+X(37*arm,38);
                Inlay(m,point,X(arm*(267+step*3),-102-4*step),arm==s?Stitch.Involute:Stitch.Evert,t+36,36,51);
            }
            if(t==r-38)lastRoom=Reading(13);
            for(int i=0;i<13;i++){
                if(i is 4 or 5)continue;
                int k=i-6;
                // The two bent calyxes blow in opposite directions after
                // the body has ceased to deal contact damage.
                var root=lastRoom+X(s*86*k,167+23*Cos(k));
                Inlay(m,root,X(-s*(41*k+64),-359),Stitch.Dew,r+i*2,38,71);
            }
            return;
        }
        int count=m.Phase==0?2:3;
        for(int bed=0;bed<count;bed++){
            bool transfer=run.Motif==6;
            int open=bed==0?(transfer?run.End+4:c):bed==1?r:m.Q(29);
            if(t==open-39){
                // Rooms are WORLD centres. Do not add the shoulder offset
                // twice: the first socket has to grow at the landing point.
                if(bed==0)firstRoom=transfer?Mark+run.At(run.Count):Reading(14)+X(173*s,161);
                else if(bed==1){
                    // Enlarge the next room, not the bullet: a cautious
                    // step and a long aerial strafe lead to different beds.
                    float carry=Math.Clamp(16*V.X,-87,87);
                    secondRoom=Reading(9)+X(carry-142*s,166);
                }else lastRoom=Reading(13)+X(0,211);
            }
            int side=bed==1?-s:s;
            var baseAt=bed==0?firstRoom:bed==1?secondRoom:lastRoom;
            // The flowers are deliberately lop-sided. Inner and outer
            // petals leave the same lip at different offsets, bent against
            // the prevailing current. The outer socket stays unoccupied.
            int n=bed==2?8:Expert?14:12;
            for(int j=0;j<=n;j++){
                if(j==n/2+1||j==n/2+2)continue;
                float u=j/(float)n;
                float a=side*((u-.5f)*2.82f-(bed==2?0:.72f));
                Vector2 spine=X(Sin(a),-Cos(a));
                float size=bed==2?321:436;
                float twist=(u-.5f)*2.55f;
                var home=baseAt+X(103*side*Sin(twist),45*Cos(twist)-26-17*side*Sin(twist));
                var trace=spine*(size+41*Cos(5*PI*u));
                int go=open+j+(j/4)*3;
                Inlay(m,home,trace,side>0?Stitch.Floodbud:Stitch.Ebbbud,go,39,bed==2?49:75);
                if(j%3==0&&bed!=2)
                    Inlay(m,home,trace*.77f,Stitch.Pollen,go+9,34,54);
            }
        }
    }
}
