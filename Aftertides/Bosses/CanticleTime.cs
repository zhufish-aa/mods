using System;
using Microsoft.Xna.Framework;
using static System.MathF;

namespace Aftertides;

// Durations come from the recorded three movements. q is a sixteenth;
// subtract two rounded *absolute* boundaries rather than adding rounded beats.
internal readonly record struct CanticleTime(int Id,int Phase,int Part,int Age,int Base,int Bpm)
{
    internal static int Rate(int id,int phase) => id switch {
        10=>phase==0?145:phase==1?155:168,
        11=>phase==0?128:phase==1?144:129,
        _=>phase==0?148:phase==1?138:164
    };
    internal static CanticleTime Read(int id,int phase,int tick)
    {
        long t=Math.Max(0,tick-1);
        int n=id==10?42:48, rate=Rate(id,phase);
        int part=(int)(((2*t+1)*rate-1)/(1800*n));
        int start=(int)(((long)part*n*900+rate/2)/rate);
        return new(id,phase,part,(int)(t-start),start,rate);
    }
    internal int Units=>Id==10?42:48;
    internal int Q(int n)=>(int)((((long)Part*Units+n)*900+Bpm/2)/Bpm)-Base;
    internal int Act=>Part&3;
    internal int Flow=>(((Part>>2)+Phase)&1)==0?1:-1;
    internal int Length=>Q(Units);
    internal int Rest=>Q(Id==10?31:Id==11?37:38);
    internal int Climax=>Q(Id switch{
        10=>Act<2&&Phase==0?8:10,
        11=>Act==2?12:8,
        _=>Act switch{1=>10,2=>12,_=>8}});
    internal int Hold=>Math.Clamp(Q(4),17,29);
    internal bool Hush=>Age>=Climax-Hold&&Age<Climax;
    internal bool Open=>Age>=Rest;
    internal int ReplyEnd=>Id==10?Q(9):Id==11?Q(11):Q(19);
    internal bool Duet=>Id switch{10=>Act is 0 or 2,11=>Act is 0 or 3,_=>Act==1};
    internal bool Ask=>!Duet&&Act==(Id==12?0:1)&&Age==Q(3);
    internal bool Major=>Age==Climax||Id switch{
        10=>Age==Q(Act==1?15:14)||Age==Q(Act==3?20:22),
        11=>Act==2?Age==Q(18)||Age==Q(24):Age==Q(16)||Age==Q(24),
        _=>Act switch{
            0=>Age==Q(16)||Age==Q(24),
            1=>Age==Q(24),
            2=>Age==Q(16)||Age==Q(20)||Age==Q(24),
            _=>Age==Q(13)||Age==Climax+60||Age==Q(24)}
    };
    // First run is complete and held before the return preview, even in
    // the fastest third movement. Always evaluate the SAME samples in reverse.
    internal int Swim=>Q(6);
    internal int Freeze=>Climax+Swim;
    internal int Replay=>Q(24);
    internal bool Outbound=>Age>=Climax&&Age<Freeze;
    internal bool Homebound=>Age>=Replay&&Age<Replay+Swim;
}

internal enum CanticleKind : byte
{
    Eyelid,Blind,Arch,Spout,Teardrop,
    Vigil,Ferry,Incense,Orison,Cinder,
    Sand,Quill,Footprint,Absent,
    Corona,Coronet,
    Catafalque,Flotsam,Wickflight
}

// Fixed world anchors. Both preview and collision call these functions; there
// is no camera, NPC targeting, interpolated rendering state or engine time here.
internal readonly partial record struct CanticleMark(CanticleKind Figure,int Stage,int Side,int Row,int Lane,
    int Count,int Hit,int Lead,int Life,Vector2 Origin,Vector2 Arm)
{
    internal int Id=>Outer?Chart:Figure<=CanticleKind.Teardrop?10:Figure<=CanticleKind.Cinder?11:12;
    internal bool Ribbon=>Outer?Band:Figure is CanticleKind.Arch or CanticleKind.Spout;
    internal int Span=>Outer?Radius:Ribbon?22:Figure is CanticleKind.Incense?18:14;
    internal int Pause=>Figure switch{ CanticleKind.Sand=>18,CanticleKind.Quill=>16,_=>0 };
    internal int Turn=>Pause>0?(Life-Pause)/2:Life;
    internal int Back=>Turn+Pause;
    internal bool Waiting(int age)=>Pause>0&&age>=Turn&&age<Back;
    internal bool Active(int age)=>(uint)age<(uint)Life&&!Waiting(age);
    internal int Foresight=>Figure==CanticleKind.Wickflight?Math.Min(Lead,22):Lead;
    internal bool Warning(int age)=>age>=-Foresight&&age<0||Waiting(age);
    internal bool Safe=>Stage is >=0 and <3&&Side is 1 or -1&&Row is >=0 and <9&&
        Lane is >=-16 and <=16&&Count is >0 and <=16&&Lead is >=16 and <=130&&
        Life is >=20 and <=210&&Life>Pause+12&&Hit>0&&
        (byte)Figure<=(byte)CanticleKind.Wickflight&&(!Outer||Exact)&&float.IsFinite(Origin.X+Origin.Y+Arm.X+Arm.Y);
    static float U(float v)=>Math.Clamp(v,0,1);
    static float Ease(float v){v=U(v);return v*v*(3-2*v);}
    static Vector2 N(Vector2 p)=>new(-p.Y,p.X);
    internal Vector2 Position(float age)
    {
        if(Figure==CanticleKind.Absent&&Row>=2)
            return (this with{Row=Row-2}).Point(U((Life-1-age)/(Life-1)));
        float t=Pause==0?U(age/(Life-1)):Rewind(age,Turn,Back,Life);
        return Point(t);
    }
    // Rewind the other side by integer index before converting to a
    // fraction. A reflected float subtraction can miss the previous point.
    static float Rewind(float age,int turn,int back,int life)
        =>age<turn?U(age/(turn-1)):age<back?1:U((life-1-age)/(life-back-1));
    internal Vector2 Point(float t)
    {
        if(Outer)return FieldPosition(t);
        float a=PI*t,s=Sin(a),j=Lane/(float)Count,d=Side;
        float roll=Sin(2*a);
        switch(Figure)
        {
            case CanticleKind.Eyelid:
            {
                // Two convex lashes, lenticular at the poles. The player
                // leaves the iris through one of the deliberately missing teeth.
                float skew=Lane*(Stage==0?72:67);
                float x=skew*(1.20f-.27f*s-.086f*j*j)+d*(Row==1?32:-26)*roll;
                float y=d*((2*t-1)*(308-94*j*j)+s*(44-98*j*j)+j*(38-27*s));
                return Origin+new Vector2(x,y);
            }
            case CanticleKind.Blind:
            {
                // Asymmetrical bellies advance before their long outer hooks.
                // A free pair of poles leaves a route over or under the curl.
                float half=Row==2?349:414;
                float x=d*((2*t-1)*(half-54*j*j)+s*(113-158*j*j-34*j));
                float y=Lane*(70-11*j*j)+(Row==0?25:Row==1?-35:20)*s+roll*(39-15*j*j);
                return Origin+new Vector2(x,y);
            }
            case CanticleKind.Teardrop:
                return Origin+new Vector2(Lane*(63+18*t)+d*(33*roll+17*s),-294+544*t*(.42f+.58f*t)+58*j*j);
            case CanticleKind.Vigil:
            {
                // Lanterns unfold from two folded sleeves. One hand
                // hauls them upward on the answer, not a third rain.
                float hand=Lane==0?-.44f*d:Lane;
                float rise=Row==1?-1:1;
                if(Stage==2&&Row==0&&d*Lane<0)rise=-rise;
                float x=hand*(42+27*s+14*t)+d*(76*roll-48*s)+29*j*j*j;
                float plumage=64*Sin(PI*Abs(j))-.31f*Abs(hand)*45;
                float y=rise*((2*t-1)*(270+plumage)+s*(31+68*Cos(PI*j)))+52*d*j;
                return Origin+new Vector2(x,y);
            }
            case CanticleKind.Ferry:
            {
                // Vessel strakes gather near the prow. On the last
                // short beat use only the stern and its low, short wake.
                float half=Row==3?277:396;
                float sail=Sin(a*.83f);
                float bow=Lane*(16+15*sail)+s*(62-133*j*j);
                float x=d*(half*(2*t-1)+bow);
                float lift=Row==0?39:Row==1?-90:Row==2?71:55;
                float y=lift+Lane*(55-9*j*j)+s*(74*j*j-74)+32*d*roll+21*Sin(a*3.3f+j);
                return Origin+new Vector2(x,y);
            }
            case CanticleKind.Incense:
            {
                float swing=(Row==3?.49f:.87f)-.09f*j;
                float alpha=d*swing*(1-2*t+.121f*roll);
                float cord=289+Lane*52;
                return Origin+new Vector2(Sin(alpha)*cord,Cos(alpha)*cord);
            }
            case CanticleKind.Orison:
            {
                // One half of a hanging heart. The other hand calls later.
                float filigree=Lane*(1-.40f*j*j);
                float w=221+filigree*43;
                float sweep=(.025f+.94f*t)*PI;
                float h=-13*Cos(sweep)+5*Cos(2*sweep)+2*Cos(3*sweep)+Cos(4*sweep);
                float l=Sin(sweep);
                float gap=99+filigree*24*(1-l);
                return Origin+new Vector2(d*(gap+w*l*l*l),h*(11+filigree*1.24f)-71);
            }
            case CanticleKind.Cinder:
                return Origin+new Vector2(Lane*67+d*54*s*(1-1.73f*t),-289+528*t*(.64f+.36f*t)+j*j*55);
            case CanticleKind.Sand:
            {
                // The hourglass lies on its side. Mouths are scalloped,
                // shallow diagonals meet at a narrower, perforated waist.
                float rank=Abs(Lane);
                float theta=(Row switch{0=>0f,1=>-.38f,2=>.42f,3=>-.16f,_=>.68f})
                    +(Stage switch{0=>0,1=>-.24f,_=>.32f});
                float c=Cos(theta),sn=Sin(theta);
                float x=d*((2*t-1)*(295-49*j*j)+s*(76-136*j*j));
                float y=Lane*(59-22*s-9*j*j)+d*(34*roll-18*s)
                    +Math.Sign(Lane)*(24-13*s+rank*2.6f);
                return Origin+new Vector2(c*x-sn*y,sn*x+c*y);
            }
            case CanticleKind.Quill:
                return Origin+Arm*(t*(186+23*Abs(Lane)))+N(Arm)*(Sin(PI*t)*Lane*47);
            case CanticleKind.Footprint:
            {
                // The basis is a sample of the player's old travel direction,
                // never adjusted to their current position.
                float transverse=Lane*(36+48*t)+d*(51*roll+41*s);
                float offset=(2*t-1)*(247-52*j*j)+s*(81-109*j*j-44*j);
                return Origin+Arm*transverse+N(Arm)*(d*offset);
            }
            case CanticleKind.Absent:
            {
                float u=Row>=2?1-t:t;
                // The pair of hands is offset at the axle. A second
                // uninterrupted pass is published sixty ticks later.
                float hand=Lane<0?PI:0;
                float theta=hand+(Row%2==0?-.43f:-.93f)*PI
                    +d*(.84f*PI*(u-.5f)+.26f*Sin(PI*u)+.31f*Abs(j));
                float reach=46+Abs(Lane)*48+19*Sin(PI*u)-11*Cos(PI*u);
                return Origin+new Vector2(Cos(theta),Sin(theta))*reach;
            }
            default:return Origin;
        }
    }
    internal Vector2 RibbonAt(float age,float v)
    {
        if(Outer)return FieldRail(age,v);
        // Arc length is a consequence of the visible lash unfurling.
        // The full form is drawn in advance, in thinner predictive ink.
        float d=Side;
        float u=age<0?1:Ease((age+2)/15);
        float x=v*u,h=Sin(PI*x);
        if(Figure==CanticleKind.Arch)
            return Origin+new Vector2(d*(234-111*h+Lane*(Lane<0?60:79)+15*Sin(Tau*x)),598-1214*x);
        return Origin+new Vector2(Lane*115+d*(19*Sin(Tau*x)+37*h),628-1284*x);
    }
}

// The newest stroke wins. A covered middle point cannot erase an
// otherwise visible older stroke. Use the same mask for drawing and firing.
internal static class CanticlePrints
{
    internal static int Keep(int present,ReadOnlySpan<Vector2> points)
    {
        int used=0;
        for(int slot=3;slot>=0;slot--){
            int bit=1<<slot;
            if((present&bit)==0)continue;
            bool covered=false;
            for(int next=3;next>slot;next--){
                if((used&(1<<next))!=0&&Vector2.DistanceSquared(points[slot],points[next])<59*59){
                    covered=true;break;
                }
            }
            if(!covered)used|=bit;
        }
        return used;
    }
}

// The ray's eye follows the measured bend. Position 0 is the first
// *stationary* shoulder, position n the last post-integration centre.
internal readonly record struct CanticleSwim(Vector2 From,Vector2 To,int Sign)
{
    internal Vector2 At(float u)
    {
        u=Math.Clamp(u,0f,1f);
        float v=u-.019f*Sin(Tau*u);
        return Vector2.Lerp(From,To,v)+new Vector2(23*Sign*Sin(PI*v),-58*Sin(PI*v)+35*Sign*Sin(Tau*v));
    }
    internal Vector2 Step(int t,int n)=>At(t/(float)n);
}

