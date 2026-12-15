using System;
using Terraria;
using Microsoft.Xna.Framework;
using static System.MathF;

namespace Aftertides;

// tt is an exact binary fraction even at the upper clock bound. The main
// projectile still stores the integer beat in the integer part of ai[2].
// Direction remains recoverable on late join through Echo's original shot.
internal enum Figure {
    None, Fork, Backtine, Wheel, Recoil, Ratchet, Rack, Slip,
    Root, Cleft, LeftPod, RightPod, Seed, CurlSeed,
    EastWing, WestWing, Flare, Corona, Rain, Wake, Foam
}

internal readonly record struct HighPitch(Vector2 Home,Vector2 Delta,Figure Cut,int Span)
{
    internal bool Wheel=>Cut is Figure.Wheel or Figure.Recoil or Figure.Ratchet;
    internal bool Bud=>Cut is Figure.LeftPod or Figure.RightPod;
    internal bool Leaf=>Cut is Figure.Seed or Figure.CurlSeed;
    internal bool FromBranch(int lead)=>Leaf&&lead is >=29 and <=45&&(lead-29)%4==0;
    internal float Inset=>Cut switch{
        Figure.LeftPod or Figure.RightPod=>15,
        Figure.Seed or Figure.CurlSeed=>13,
        Figure.Rain or Figure.Foam or Figure.Wake=>12,
        Figure.Fork or Figure.Backtine=>10,
        _=>11
    };
    // Trim the glow by path length, not by an integer number of steps.
    // The remaining samples are points actually occupied in prior frames.
    internal int Engrave(Span<Vector2> path,int step,int limit,Vector2 screen)
    {
        int end=Math.Min(step,Math.Min(limit,path.Length)-1);
        var previous=At(step);
        float gap=Inset;
        for(int i=1;i<=end;i++){
            var next=At(step-i);
            float span=Vector2.Distance(previous,next);
            if(gap<span-.001f){
                path[0]=Vector2.Lerp(previous,next,gap/span)-screen;
                path[1]=next-screen;
                int count=2;
                for(int k=i+1;k<=end;k++)path[count++]=At(step-k)-screen;
                return count;
            }
            previous=next;gap=Math.Max(0,gap-span);
        }
        return 0;
    }
    internal static float Script(int warning,int span,Figure f)
    {
        if(warning is <24 or >112||span is <20 or >124||f is <=Figure.None or >Figure.Foam)
            throw new ArgumentOutOfRangeException(nameof(warning),"The engraved cue is outside its score.");
        return (warning+1)+.5f+(((int)f<<7)|span)/8192f;
    }
    internal static int Token(float trait)=>(int)((trait-(int)trait)*8192)-4096;
    internal static bool Belongs(int id,float trait)
    {
        if(id is <5 or >9||trait is <25 or >=114||!float.IsFinite(trait))return false;
        int code=Token(trait);
        if((code&127) is <20 or >124)return false;
        Figure f=(Figure)(code>>7);
        return id switch {
            5=>f is Figure.Fork or Figure.Backtine,
            6=>f is >=Figure.Wheel and <=Figure.Slip,
            7=>f is >=Figure.Root and <=Figure.CurlSeed,
            8=>f is >=Figure.EastWing and <=Figure.Corona,
            _=>f is >=Figure.Rain and <=Figure.Foam
        };
    }
    internal static HighPitch From(Vector2 home,Vector2 shot,float trait)
    {
        int code=Token(trait);
        return new(home,shot*100,(Figure)(code>>7),code&127);
    }
    internal Vector2 Before(int remaining,int warning)
    {
        if(!Wheel||remaining<=0)return Home;
        float q=Math.Clamp((remaining-7f)/Math.Max(warning-7,1),0,1);
        float a=(Cut==Figure.Recoil?1:-1)*(1-Cos(PI*q))*.53f;
        // The missing teeth first revolve. The entire foreseen departure
        // arc is fixed even while the counterweight is still arriving.
        return Home-Delta+Delta.RotatedBy(a);
    }
    internal Vector2 At(float step)
    {
        float q=Math.Clamp(step/Span,0,1);
        float v=q-.029f*Sin(Tau*q);
        float lip=Sin(PI*v);
        Vector2 rib=new Vector2(-Delta.Y,Delta.X).SafeNormalize(Vector2.UnitX);
        if(Wheel){
            float offset=Cut switch {Figure.Recoil=>-.15f,Figure.Wheel=>.14f,_=>.028f};
            return Home-Delta*(1.86f*v)+(rib*(offset*Delta.Length()*lip));
        }
        switch(Cut){
            case Figure.Fork:
                return Home+new Vector2(Delta.X*v*v,Delta.Y*(v+.089f*lip));
            case Figure.Backtine:
                return Home+Delta*v+rib*(Sin(Tau*v)*18-33*lip);
            case Figure.Rack:
                return Home+Delta*(q-.051f*Sin(Tau*q))+rib*(15*lip);
            case Figure.Slip:
                return Home+Delta*v-rib*(33*lip+9*Sin(Tau*v));
            case Figure.Root:
            case Figure.Cleft:
            case Figure.LeftPod:
            case Figure.RightPod:{
                int side=Cut is Figure.Root or Figure.LeftPod?-1:1;
                return Home+Delta*v+rib*(side*(25*lip+16*Sin(Tau*v)));
            }
            case Figure.Seed:
            case Figure.CurlSeed:{
                float d=Cut==Figure.Seed?1:-1;
                return Home+new Vector2(Delta.X*v+22*d*Sin(Tau*v),Delta.Y*(v*.49f+v*v*.51f)-36*lip);
            }
            case Figure.EastWing:return Home+Delta*v+rib*(88*lip+32*Sin(Tau*v));
            case Figure.WestWing:return Home+Delta*v-rib*(88*lip+32*Sin(Tau*v));
            case Figure.Flare:return Home+Delta*v+rib*(64*lip);
            case Figure.Corona:return Home+Delta*v-rib*(64*lip);
            case Figure.Rain:
                return Home+new Vector2(Delta.X*v+9*Sin(Tau*v),Delta.Y*(q*.64f+q*q*.36f));
            case Figure.Wake:
                return Home+Delta*v+new Vector2(25*lip,-68*lip);
            case Figure.Foam:
                return Home+Delta*v+new Vector2(-13*Sin(Tau*v),44*lip);
            default:return Home;
        }
    }
}
public sealed partial class Echo
{
    bool HighVoice=>Kind==EchoMode.Lance&&HighPitch.Belongs(index,Trait);
    HighPitch HighLine=>HighPitch.From(home,shot,Trait);
    int HighStep=>Age-Clock+1;
    bool HighRest=>HighVoice&&HighStep>HighLine.Span;
    void SetHighLife()
    {
        if(HighVoice)Projectile.timeLeft=Clock-1+HighLine.Span+5;
    }
    bool StepHigh()
    {
        if(!HighVoice)return false;
        var s=HighLine;
        int n=HighStep;
        var v=n<=0?s.Before(1-n,Clock-1):s.At(n);
        var w=n<=0?s.Before(2-n,Clock-1):s.At(n-1);
        Projectile.Center=v;
        Projectile.velocity=v-w;
        if(n==1&&SurgeFragments.Observe)
            SurgeFragments.Spawn(home,v-w,index,SurgeFragments.Fire,Owner);
        return true;
    }
    bool spentPod;
    // NPC-side harvest, on the update after a real branch tip was reached.
    // A cut root no longer exists here. Never create children inside a
    // projectile update or rely on the order of the projectile slots.
    internal bool PickPod(int owner,out Vector2 tip,out int side)
    {
        tip=default;side=0;
        if(spentPod||!started||Owner!=owner||index!=7||!HighVoice||!Projectile.active)return false;
        var line=HighLine;
        if(!line.Bud||HighStep!=line.Span)return false;
        tip=Projectile.Center;
        if(!PrimitiveTrail.Finite(tip)||Vector2.DistanceSquared(tip,line.At(line.Span))>4)return false;
        side=line.Cut==Figure.LeftPod?-1:1;
        spentPod=true;return true;
    }
    internal bool Projected(int owner,out HighPitch curve,out int remaining,out int warning)
    {
        curve=default;remaining=warning=0;
        if(!started||owner!=Owner||!HighVoice||HighStep>0||!Projectile.active)return false;
        curve=HighLine;
        remaining=1-HighStep;warning=Clock-1;
        return true;
    }
    void DrawHigh()
    {
        int n=HighStep;
        var h=HighLine;
        if(n<=0)Surge.Unfurl(Projectile,index,h,1-n,Clock-1);
        else if(n>h.Span)Surge.Unbind(Projectile,index,h,n-h.Span);
        else Surge.HighHead(Projectile,index,h,n,Clock-1);
    }
}
