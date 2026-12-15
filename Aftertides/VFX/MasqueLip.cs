using System;
using Microsoft.Xna.Framework;
using static System.MathF;
namespace Aftertides;

// The rests are negative space. Engrave only the two existing ranks that
// actually bound a rest, never a third rank in the opening. The X voices
// are discrete labels from OrganScore: on a late/missing Echo we prefer
// silence to predicting a pair from the player or conductor's position.
internal struct LipPair
{
    MasquePitch left,right;
    int lt,rt,seen;
    internal void Hear(MasquePitch p,int step,int side,bool answer)
    {
        if(p.Cut!=(answer?Stitch.Heel:Stitch.Reed)||step>p.Span||
           !PrimitiveTrail.Finite(p.O)||!PrimitiveTrail.Finite(p.D))return;
        float residual=p.D.X-(answer?87:53)*side;
        int interval=answer?56:23;
        if(Abs(residual-interval)<.1f){left=p;lt=step;seen|=1;}
        else if(Abs(residual+interval)<.1f){right=p;rt=step;seen|=2;}
        else if(Abs(residual)<interval)seen|=4;
    }

    // Sample both at the same altitude, not the same fractional age:
    // the carved pipe on one side can be 35 px higher than its sister.
    internal bool Read(bool answer,out int age,out int strike)
    {
        age=Math.Min(lt,rt)+(answer?20:36);
        strike=Math.Max(lt,rt);
        if(seen!=3||Abs(lt-rt)>6||age<0||strike>=(answer?13:18)||
           Abs(right.O.X-left.O.X-(answer?352:142))>.25f)return false;
        if(answer)return lt==rt&&left.D.Y<-352&&right.D.Y<-352;
        return left.D.Y>385&&right.D.Y>385;
    }

    // These two paths are strictly monotone in depth. Clamp the curled
    // opening to the near edge of the real score, never across the lane.
    internal void Wind(Span<Vector2> arc,int side,bool answer,Vector2 camera,
        float clock,float press,float spread)
    {
        var p=side<0?left:right;
        float dir=answer?-1:1;
        float plane=(left.O.Y+right.O.Y)*.5f+dir*(answer?97:159);
        float lo=0,hi=p.Span;
        for(int i=0;i<10;i++){
            float guess=(lo+hi)*.5f;
            if((p.At(guess).Y-plane)*dir<0)lo=guess;
            else hi=guess;
        }
        float k=(lo+hi)*.5f;
        float extent=(answer?6.4f:4.55f)*(.7f+.3f*spread);
        for(int i=0;i<arc.Length;i++){
            float u=i/(float)(arc.Length-1);
            var tube=p.At(k+extent*(2*u-1))-camera;
            float curl=Sin(PI*u)*(6+2*Cos(clock*.17f+side+u*4));
            float opening=(1.5f+11*u*u+curl)*(1-.31f*press)*spread;
            arc[i]=tube-new Vector2(side*opening,0);
        }
    }
}
