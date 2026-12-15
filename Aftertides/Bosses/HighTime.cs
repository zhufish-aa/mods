using System;
using Terraria;
using Microsoft.Xna.Framework;
using static System.MathF;
namespace Aftertides;

// One monotonic, integer musical clock. Quantise the absolute sixteenth
// boundary, not the duration of a sixteenth, so an hour has no extra beat.
internal readonly record struct HighTime(int Id,int Phase,int Part,int Age,int Base,int Bpm)
{
    internal bool Late=>Phase>0;
    internal int Act=>Part&3;
    internal int Flow=>(((Part>>2)+(Id is 6 or 8?1:0))&1)==0?1:-1;
    internal static HighTime Read(int id,int phase,int tick)
    {
        int bpm=id switch {
            5=>phase==0?148:174,6=>phase==0?144:154,7=>phase==0?124:136,
            8=>phase==0?150:162,9=>phase==0?116:126,_=>throw new ArgumentOutOfRangeException(nameof(id))
        };
        int n=id==6?60:48;
        long t=Math.Max(0,tick-1);
        int part=(int)(((t*2+1)*bpm-1)/(1800*n));
        int start=(int)(((long)part*n*900+bpm/2)/bpm);
        return new(id,phase,part,(int)(t-start),start,bpm);
    }
    internal int Q(int q)=>(int)((((long)Part*(Id==6?60:48)+q)*900+Bpm/2)/Bpm)-Base;
    internal int Length=>Q(Id==6?60:48);
    internal int Coda=>Q(Id switch {6=>48,7=>38,9=>40,_=>36});
    // End the solo on the old cadence but let the counter-melody run
    // across that bar. Different numbers of sixteenths, same music clock.
    internal int Rest=>Q((Id==6?60:48)-(Act switch{
        0=>Late?2:3,1=>Late?3:4,2=>Late?1:2,_=>1
    }));
    internal int Climax=>Q((Id,Act) switch {
        (5,0)=>12,(5,1)=>20,(5,2)=>11,(5,3)=>10,
        (6,0)=>12,(6,1)=>24,(6,2)=>11,(6,3)=>10,
        (7,0)=>10,(7,1)=>18,(7,2)=>9, (7,3)=>11,
        (8,0)=>8, (8,1)=>20,(8,2)=>12,(8,3)=>10,
        (9,0)=>12,(9,1)=>17,(9,2)=>10,(9,3)=>10,
        _=>throw new ArgumentOutOfRangeException()
    });
    internal int Hold=>Math.Clamp(Q(4),16,28);
    internal int AnswerBy=>Climax-(Id switch {5=>32,6=>48,7=>34,8=>33,_=>40});
    internal bool Open=>Age>=Rest;
    internal bool Hush=>Age<Climax&&Climax-Age<=Hold;
    internal int PulseAt=>Id switch {5=>Q(28),6=>Q(37),7=>Q(23),8=>Q(27),_=>Q(30)};
    internal bool Heavy{
        get{
            if(Age==Climax)return true;
            int late=(Id,Act) switch {
                (5,0)=>Climax+36,(5,1)=>Climax+11,(5,2)=>PulseAt,(5,3)=>Coda-(Late?77:73),
                (6,0)=>Q(30),(6,1)=>Q(39),(6,2)=>PulseAt,(6,3)=>Q(31),
                (7,0)=>Climax+12,(7,1)=>Climax+42,(7,2)=>Climax+(Late?51:62),(7,3)=>Climax+24,
                (8,0)=>PulseAt,(8,1)=>Climax+20,(8,2)=>PulseAt,(8,3)=>Climax+51,
                (9,0)=>Q(24),(9,1)=>Climax+67,(9,2)=>PulseAt,(9,3)=>Climax+61,
                _=>-1
            };
            return Age==late;
        }
    }
}

// Tick-locked collision and forecast share this exact centreline. No
// extrapolation from the actor's previous velocity. 0 is the departure
// pose; Step=1 affects the first AFTER-integration position.
internal readonly record struct HighRun(int First,int Go,int Count,int Sign,
    Vector2 From,Vector2 To,float Arch,float Curl)
{
    internal int End=>Go+Count;
    internal bool Exists=>Count>0;
    internal bool Dashing(int age)=>Exists&&age>=Go&&age<End;
    internal bool Warns(int age)=>Exists&&age>=First&&age<Go;
    internal int Step(int age)=>age-Go+1;
    internal Vector2 At(float u)
    {
        u=Math.Clamp(u,0,1);
        float v=u-.034f*Sin(Tau*u);
        var p=Vector2.Lerp(From,To,v);
        Vector2 d=To-From;
        Vector2 rib=new Vector2(-d.Y,d.X).SafeNormalize(Vector2.UnitY)*Sign;
        return p+rib*(Arch*Sin(PI*v)+Curl*Sin(Tau*v));
    }
    internal static HighRun For(HighTime m)
    {
        int s=m.Flow,c=m.Climax;
        bool second=m.Act==2&&m.Age>=m.PulseAt-(m.Id==6?64:m.Id==9?76:36);
        if(second)s=-s;
        if(m.Id==5){
            if(m.Act==0)
                return new(0,c,39,s,new(-327*s,0),new(320*s,-7),-132,-18);
            if(m.Act!=2)return default;
            if(!second)return new(0,c,36,s,new(-299*s,0),new(315*s,-6),-54,14);
            int go=m.PulseAt;
            return new(go-36,go,35,s,new(-282*s,0),new(283*s,-5),-146,36);
        }
        if(m.Id==6){
            if(m.Act==1){
                int go=m.Q(39);
                return new(go-55,go,44,s,new(-298*s,-156),new(268*s,-32),88,44);
            }
            if(m.Act!=2)return default;
            if(!second)return new(0,c,46,s,new(-266*s,-164),new(256*s,-53),114,-39);
            int b=m.PulseAt;
            return new(b-64,b,42,s,new(-259*s,148),new(254*s,28),-93,48);
        }
        if(m.Id==8){
            int b=m.PulseAt;
            if(m.Act==0)return new(b-49,b,39,s,new(-215*s,-261),new(130*s,253),-42,11);
            if(m.Act!=2)return default;
            if(!second)return new(0,c,36,s,new(-163*s,-247),new(173*s,247),15,-11);
            return new(b-36,b,36,s,new(-142*s,225),new(219*s,-247),38,22);
        }
        if(m.Id==9){
            if(m.Act==0)
                return new(0,c,55,s,new(-438*s,117),new(436*s,-105),-34,39);
            if(m.Act!=2)return default;
            if(!second)return new(0,c,52,s,new(-380*s,232),new(388*s,-162),-44,22);
            int b=m.PulseAt;
            return new(b-76,b,53,s,new(-388*s,-188),new(401*s,148),18,-72);
        }
        return default;
    }
}
