using System;
using Microsoft.Xna.Framework;
using static System.MathF;
namespace Aftertides;

// The orchestration changes metre in the middle of the waltz. All acts
// resolve to a multiple of 48 sixteenths: 3x4/4, 4x3/4, 4x6/8 or 2x12/8.
// Stock tML's music clock is not assumed to be an audio-sample transport.
internal readonly record struct MasqueTime(int Id,int Phase,int Part,int Age,int Base,int Tempo)
{
    // In the middle movement the pool flowers before the charged stem.
    // Even a fast clear gets to answer an entire three-bed canon here.
    internal int Act=>Id==15&&Phase==1&&(Part&3)>=2?(Part&3)^1:Part&3;
    internal int Flow=>((Part/4+Phase)&1)==0?1:-1;
    internal int Q(int q)=>(int)((((long)Part*48+q)*900+Tempo/2)/Tempo)-Base;
    internal int Coda=>Q(38);
    internal int Rest=>Q(48-(Act switch{
        0=>Phase==0?3:2,1=>Phase==0?4:2,2=>Id==14&&Phase<2?4:1,_=>1
    }));
    internal int Length=>Q(48);
    internal int Hold=>Q(4);
    internal int Climax=>Q((Id,Act) switch{
        (13,0)=>10, (13,1)=>20, (13,2)=>9,  (13,3)=>12,
        (14,0)=>12, (14,1)=>20, (14,2)=>9,  (14,3)=>10,
        (15,0)=>9,  (15,1)=>7,  (15,2)=>12, (15,3)=>9,
        _=>throw new ArgumentOutOfRangeException(nameof(Id))
    });
    internal int Return=>(Id,Act) switch {
        (13,0)=>Q(23), (13,1)=>Q(27), (13,2)=>Q(24), (13,3)=>Q(22),
        (14,0)=>Coda-47, (14,1)=>Q(27), (14,2)=>Phase==2?Q(26):Rest-51,(14,3)=>Q(23),
        (15,0)=>Q(23), (15,1)=>Q(27), (15,2)=>Q(25), (15,3)=>Q(21),
        _=>-1
    };
    // Last choice precedes the first *affected* telegraph. Later hazards
    // are never hidden retroactively. The lotus' first two drops are real.
    internal int Seal=>Id switch{13=>Climax-37,14=>Q(12)+1,_=>Return-36};
    internal bool Hush=>Age<Climax&&Age>=Climax-Hold;
    internal static MasqueTime At(int id,int phase,int tick)
    {
        int bpm=id switch{
            13=>phase switch{0=>128,1=>150,_=>166},
            14=>phase switch{0=>148,1=>132,_=>172},
            15=>phase switch{0=>132,1=>140,_=>152},
            _=>throw new ArgumentOutOfRangeException(nameof(id))
        };
        long t=Math.Max(0,tick-1);
        int i=(int)(((2*t+1)*bpm-1)/(1800*48));
        int z=(int)(((long)i*48*900+bpm/2)/bpm);
        return new(id,phase,i,(int)(t-z),z,bpm);
    }
}

// The physical body, the look-ahead and the torn silk all take the same
// signed sample. The well, two dances and the ruptured pool have distinct
// rhythms. Coordinates are relative to one authoritative, frozen AI mark.
internal readonly record struct MasqueRun(int Call,int Release,int Count,int Side,int Motif)
{
    internal bool Exists=>Count>0;
    internal int End=>Release+Count;
    internal bool Preparing(int t)=>Exists&&Call<=t&&t<Release;
    internal bool Charging(int t)=>Exists&&Release<=t&&t<End;
    internal Vector2 From=>At(0);
    internal Vector2 At(float step)
    {
        float u=Math.Clamp(step/Count,0,1);
        float b=u-.028f*Sin(Tau*u),half=Sin(PI*b),swing=Sin(Tau*b);
        return Motif switch{
            // A heavy low pipe lifts its shoulder just before the upstroke.
            1=>new(Side*(-351+690*b),169-335*b+42*swing-25*half),
            // A curtsy sketches an asymmetric shallow crescent.
            2=>new(Side*(-318+665*b),-170+32*b+171*half-25*swing),
            // The hip and heel go through different diagonals on the return.
            3=>new(Side*(-320+657*b),105-252*b-34*swing+15*half),
            4=>new(Side*(-310+658*b),-124+223*b+54*swing+14*half),
            // No vertical teleport. Lean back under water, then overreach.
            5=>new(Side*(-132+256*b-55*swing+14*half),272-557*b+16*half),
            // Sow a second flower while leaning over the old one. The
            // shoulder drops from high left to its actual landing socket.
            6=>new(Side*(-241+434*b+76*half-24*swing),-202+350*b-48*swing-27*half),
            // A third, low skip catches the upturn of the second bow.
            7=>new(Side*(-263+531*b),81-129*half+18*swing),
            _=>default
        };
    }
    internal static MasqueRun Read(MasqueTime m)
    {
        int s=m.Flow;
        if(m.Id==14&&m.Act==0)return new(m.Return-52,m.Return,43,s,2);
        if(m.Id==15&&m.Act==3&&m.Phase>=1)return new(0,m.Climax,37,s,6);
        if(m.Act!=2)return default;
        if(m.Id==13)return new(0,m.Climax,47,s,1);
        if(m.Id==15)return new(0,m.Climax,40,s,5);
        if(m.Phase==2){
            if(m.Age<m.Return-45)return new(0,m.Climax,40,s,3);
            if(m.Age<m.Q(40)-34)return new(m.Return-45,m.Return,37,-s,4);
            return new(m.Q(40)-34,m.Q(40),34,s,7);
        }
        if(m.Age<m.Return-47)return new(0,m.Climax,40,s,3);
        return new(m.Return-47,m.Return,47,-s,4);
    }
}
