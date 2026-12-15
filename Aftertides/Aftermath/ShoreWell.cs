using System;
using Microsoft.Xna.Framework;
using static System.MathF;

namespace Aftertides;

// A ray is a little drawing, not a random reward. Each vector is in the
// diver's own coordinates, in pixels relative to the marked waterline.
// Half-tile precision keeps all four points and stroke order in one uint.
// The old world row (zero) has no drawing and still uses its bubble.
internal readonly record struct WellRay(Vector2 Tail,Vector2 First,Vector2 Second)
{
    internal Vector2 Left=>First.X<0?First:Second;
    internal Vector2 Right=>First.X<0?Second:First;
    // Live drawing and airborne form use the same four vertices. A deep
    // tail takes longer to clear the surface than a shallow one. The wing
    // that the player actually set first also pulls out of the water first.
    internal readonly record struct Flight(Vector2 Nose,Vector2 Tail,Vector2 First,Vector2 Second,float Phase);
    internal Vector2 Emergence(float t,int age)
    {
        float side=First.X<0?-1:1;
        float u=ShoreWalk.Ease(age/27f);
        return new Vector2(side*(42*u+9*Sin(PI*u))+5*Sin(2.4f*t)*u,(-59-4*Sin(3*t))*u);
    }
    float Span=>Min(.65f,Min(139/Max(1,Right.X-Left.X),94/Max(1,Tail.Y)));
    internal Vector2 Ascend(Vector2 surface,float phase,float t,int sealAge,float salute)
    {
        // The ink drawing is still under water. Its moving midpoint was
        // pulling the little ray DOWN through a person on the pier before
        // it could take off. Rise on the bank we drew first, then glide
        // inward, meeting the midpoint only when the last stroke is up.
        var held=Emergence(t,sealAge);
        var top=new Vector2(.35f*Tail.X*Span+7*Sin(t*.83f),
            -92-17*salute-4*Sin(t*2.4f)-7*Cos(t*1.29f));
        float across=phase*phase*(2-phase),height=phase*(1.44f-.44f*phase);
        return surface+new Vector2(MathHelper.Lerp(held.X,top.X,across)+
            (First.X<0?-4:4)*Sin(PI*phase),MathHelper.Lerp(held.Y,top.Y,height));
    }
    internal Flight Unfold(Vector2 surface,float age,float t,float salute)
    {
        float span=Span;
        float duration=Math.Clamp(25+(Tail.Y-80)*.082f,25,50);
        float phase=ShoreWalk.Ease(age/duration);
        float lead=ShoreWalk.Ease((age-1)/duration);
        float answer=ShoreWalk.Ease((age-3)/duration);
        float draw=ShoreWalk.Ease((age-5)/duration);
        // The centre of the body, not the nose, has to clear a visitor
        // standing on a jetty. Deeper drawings keep their longer tails.
        float stand=92+17*salute+.35f*Tail.Y*span;
        var to=new Vector2(0,-stand-4*Sin(t*2.4f));
        static Vector2 Wing(Vector2 from,Vector2 to,float scale,float u){
            float curl=Sin(PI*u);
            return Vector2.Lerp(from,to+from*scale,u)+new Vector2(6*MathF.Sign(from.X),-11)*curl;
        }
        return new Flight(surface+to*phase,
            surface+Vector2.Lerp(Tail,to+Tail*span,draw),
            surface+Wing(First,to,span,lead),surface+Wing(Second,to,span,answer),phase);
    }
    internal uint Ink(){
        static uint q(float x)=>(uint)Round(x*.125f);
        return 0x80000000u |
               (First.X>0?1u<<29:0) |
               q(Tail.X+24) | (q(Tail.Y-80)<<3) |
               (q(Abs(First.X)-48)<<9) | (q(First.Y-24)<<13) |
               (q(Abs(Second.X)-48)<<19) | (q(Second.Y-24)<<23);
    }
    internal static bool Read(uint bits,out WellRay ray){
        ray=default;
        if((bits&0xc0000000u)!=0x80000000u)return false;
        int side=(bits&(1u<<29))==0?-1:1;
        float take(int s,int mask)=>8*((int)(bits>>s)&mask);
        var tail=new Vector2(take(0,7)-24,take(3,63)+80);
        var a=new Vector2(side*(48+take(9,15)),24+take(13,63));
        var b=new Vector2(-side*(48+take(19,15)),24+take(23,63));
        if(tail.X>24||tail.Y>416||Abs(a.X)>160||Abs(b.X)>160||
           a.Y>tail.Y-16||b.Y>tail.Y-16)return false;
        ray=new(tail,a,b);
        return true;
    }
}

internal sealed partial class ShoreWalk
{
    // 11. The water is a canvas. Leave the well, take a breath and come
    // back if you like; time, velocity and assumed equipment do not matter.
    internal Vector2 LastWing => A+new Vector2(C.X<A.X?Amount:-Amount,Extra);
    internal WellRay Drawing=>new(B-A,C-A,LastWing-A);
    internal bool CanTail(Vector2 p) => Abs(p.X-A.X)<=24 && p.Y-A.Y is >=80 and <=416;
    internal bool CanWing(Vector2 p) => Abs(p.X-A.X) is >=48 and <=160 && p.Y-A.Y>=24 && B.Y-p.Y>=16;
    internal bool SameBank(Vector2 p) => Step>=3 && (C.X-A.X)*(p.X-A.X)>0;
    ShoreBeat DrawRay(in ShoreView v)
    {
        if(Step==0){
            if(!Found(v.Water))return ShoreBeat.Need;
            A=v.Water;
            return StepTo(1);
        }
        if(Step==1){
            if(!CanTail(v.P) || !v.Submerged)return ShoreBeat.Space;
            B=v.P;return StepTo(2);
        }
        if(Step==2||Step==3){
            if(!CanWing(v.P))return ShoreBeat.Space;
            if(!v.Submerged)return ShoreBeat.Mist;
            if(SameBank(v.P))return ShoreBeat.Again;
            if(Step==2){C=v.P;return StepTo(3);}
            Amount=Abs(v.P.X-A.X);Extra=v.P.Y-A.Y;
            return StepTo(4);
        }
        return Close(v.P,A,63)?ShoreBeat.Win:ShoreBeat.Back;
    }

    // 16. A lit shelter is too bright to open until the visitor throws a
    // shadow across the folded leaves. Test the segment against the actual
    // body bounds; no arbitrary "stand on this dot" zone and no follow AI.
    internal const int ShadeTime=32;
    internal bool LampSpan(Vector2 at)=>Abs(at.X-C.X) is >=80 and <=224 && Abs(at.Y-C.Y)<=80;
    internal bool InShade(in ShoreView v,bool middle=true)=>CastShade(v,middle,out _);
    internal bool CastShade(in ShoreView v,bool middle,out float edge)
    {
        Vector2 half=v.Half;
        if(half.X<1||half.Y<1)half=new(10,21);
        Vector2 a=C-v.P, span=B-C;
        float lo=middle?.2f:0,hi=middle?.8f:1;
        static bool Clip(float o,float d,float pad,ref float min,ref float max)
        {
            if(Abs(d)<.0001f)return Abs(o)<=pad;
            float f=(-pad-o)/d,g=(pad-o)/d;
            min=Max(min,Min(f,g));max=Min(max,Max(f,g));
            return max>=min;
        }
        bool blocked=span.LengthSquared()>=80*80 &&
            Clip(a.X,span.X,half.X,ref lo,ref hi) && Clip(a.Y,span.Y,half.Y,ref lo,ref hi);
        edge=blocked?lo:1;
        return blocked;
    }
    internal bool LightReturned(in ShoreView v)=>!InShade(v,false) && !Close(v.P,B,31) && Close(v.P,B,310);
    ShoreBeat Lantern(in ShoreView v)
    {
        if(Step==0){
            if(!Found(v.Near))return ShoreBeat.Need;
            A=v.Near;
            return StepTo(1);
        }
        if(Step==1){
            if(!Found(v.Extra))return ShoreBeat.Need;
            C=v.Extra;
            return StepTo(2);
        }
        if(Step==2){
            if(!v.Backed)return ShoreBeat.Mist;
            if(!LampSpan(v.Near))return ShoreBeat.Space;
            if(v.Glare!=0)return ShoreBeat.Narrow;
            B=v.Near;Count=0;
            return StepTo(3);
        }
        if(Step==3)return ShoreBeat.Wait;
        if(!Close(v.P,B,310))return ShoreBeat.Far;
        return LightReturned(v)?ShoreBeat.Win:ShoreBeat.Here;
    }
    ShoreBeat Shadow(in ShoreView v)
    {
        if(v.Missing)return Again(v.P,ShoreBeat.Changed);
        if(InShade(v))Count=Math.Min(ShadeTime,Count+1);
        else Count=Math.Max(0,Count-2);
        if(Count>=ShadeTime)return StepTo(4);
        return ShoreBeat.None;
    }
}
