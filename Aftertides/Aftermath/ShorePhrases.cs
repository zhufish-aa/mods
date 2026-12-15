using System;
using Microsoft.Xna.Framework;
using static System.MathF;
namespace Aftertides;

// Only #13 has this extension. The original unsigned difference is
// already present in Mood; the high bit records which pass was faster.
// A previous or unreadable watch is NOT a tie and grants no live clock.
internal readonly record struct ShoreSplit(int Outbound,int Repeat)
{
    internal bool Recorded=>Outbound>0;
    internal ushort Pack()=>Outbound is >=72 and <=3600 && Abs(Repeat-Outbound)<=60
        ?(ushort)(Outbound|(Repeat<Outbound?0x8000:0)):(ushort)0;
    internal static ShoreSplit Restore(int stamp,int margin)
    {
        int first=stamp&0x7fff;
        bool ahead=(stamp&0x8000)!=0;
        return (uint)stamp>ushort.MaxValue || (uint)margin>60 || first is <72 or >3600 || ahead&&margin==0?
            default:new ShoreSplit(first,first+(ahead?-margin:margin));
    }
}

// The souvenirs are read-only projections of saved marks. Evaluate by
// phase, not Draw count: a late visitor and a fast display see the same
// return stroke. Clock wraps at exactly 3600 s. Use whole turns per hour
// and reduce BEFORE converting to float, including a negative lag.
internal static class ShorePhrases
{
    internal static float Cycle(float t,int turns,float offset=0)
    {
        double value=t*(double)turns/3600+offset;
        return (float)(value-Math.Floor(value));
    }
    internal static float Round(float t,int turns,float offset=0)=>Tau*Cycle(t,turns,offset);
    internal readonly record struct Runner(Vector2 At,float Hand,float Strike,float Air,float Turn);
    internal static Runner Run(float t,Vector2 course,int split,bool other)
    {
        // Two legs of 187.5 ticks. Replay the saved difference in real
        // game ticks; a tie remains a tie. At the gate use the first
        // derivative of the course for the trailing pressure, so the wind
        // cannot point the wrong way when the runner has stopped.
        float u=Cycle(t,576,other?-split/375f:0)*2;
        float progress=1-Abs(1-u);
        float f=ShoreWalk.Ease(progress);
        float near=Min(progress,1-progress)*187.5f;
        float effort=(u<=1?1:-1)*4*progress*(1-progress);
        float pulse=1-ShoreWalk.Ease((near-1)/2f);
        float lift=1-ShoreWalk.Ease(near/21);
        float hop=lift*(2.7f+Cos(near*.25f)*1.5f);
        var q=course*f-new Vector2(0,(other?30:56)+hop);
        return new Runner(q,f,pulse,effort,lift);
    }
    // The marks contain two elapsed times, not a recording of the path.
    // In live play each pace reference meets its pole on the saved tick.
    // The shape lifts and winds before release, flares for three ticks,
    // then sways independently on its spring after crossing the line.
    internal static Runner Pace(float t,Vector2 course,int time,bool other,in ShoreYard yard)
    {
        int clock=yard.Elapsed+(yard.State==ShoreYard.Act.Finish?yard.Age:0);
        float f=Min(1,clock/(float)time);
        float remaining=time-clock;
        bool waiting=clock==0;
        float rebound=Max(0,-remaining);
        float turn=waiting?1:1-ShoreWalk.Ease(Abs(remaining)/16);
        float strike=(clock is >=1 and <=3 || remaining<=0&&remaining> -3)?1:0;
        float pressure=waiting?0:ShoreWalk.Ease(clock/8f)*ShoreWalk.Ease(remaining/12);
        float loaded=waiting?1-ShoreWalk.Ease(yard.Age/22f):0;
        float rock=Sin(Round(t,865,other?.13f:.38f));
        float bob=(other?3:2)*rock+turn*(2+1.5f*rock)+4*loaded;
        float recovery=Sin(rebound*.48f)*(1-ShoreWalk.Ease(rebound/22));
        float height=(other?45:77)+bob+6*recovery;
        return new Runner(course*f-new Vector2(0,height),f-.04f*loaded+.035f*recovery,strike,pressure,turn);
    }
    internal static Runner Blend(Runner loop,Runner race,float f)=>new(
        Vector2.Lerp(loop.At,race.At,f),
        loop.Hand+(race.Hand-loop.Hand)*f,loop.Strike+(race.Strike-loop.Strike)*f,
        loop.Air+(race.Air-loop.Air)*f,loop.Turn+(race.Turn-loop.Turn)*f);
    internal readonly record struct Pluck(float Raise,float Energy,float Flash,float Ring,float Lean);
    internal static Pluck Strum(float t,int n)
    {
        // One 200-tick bar. Each note preloads before its OWN downbeat.
        // The pick releases over five ticks rather than snapping to a
        // second rest position as soon as the integer beat changes.
        return Pick(Cycle(t,1080,-n*.2f)*200);
    }
    internal static Pluck Pick(float k)
    {
        if(k<0||k>=200)return default;
        if(k>193){
            float f=(k-193)/7;
            float press=f*f*f;
            return new Pluck(-1.9f*press,.23f*press,0,0,.08f*press);
        }
        if(k>=32)return default;
        float pick=ShoreWalk.Ease(k/5);
        float sustain=1-ShoreWalk.Ease((k-4)/21);
        float trail=1-ShoreWalk.Ease((k-7)/25);
        float response=Sin((k-5)*.425f)*ShoreWalk.Ease((k-5)/6)*trail;
        float up=(-1.9f+11.9f*pick)*sustain+1.65f*response;
        float flash=ShoreWalk.Ease(k/2)*(1-ShoreWalk.Ease((k-4)/2));
        return new Pluck(up,(.23f+.77f*pick)*sustain,flash,trail*pick,
            (.08f-.22f*pick)*sustain+.09f*response);
    }
    // This is the return flight only, not the live catch simulation.
    // Both ends of each tiny wisp are evaluated on its recent ellipsoid.
    internal static Vector2 AirMail(float theta)=>new(58*Sin(theta),-20*Cos(theta));
}
