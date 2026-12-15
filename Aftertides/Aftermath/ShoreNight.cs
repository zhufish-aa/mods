using System;
using Microsoft.Xna.Framework;
using static System.MathF;

namespace Aftertides;

internal sealed partial class ShoreWalk
{

    // 12. Two town citizens, or a citizen and a second traveller. The person
    // who just received a flame will not take it again at the other end.
    ShoreBeat Visit(in ShoreView v)
    {
        if(Step==0){
            if(!Found(v.Near))return ShoreBeat.Need;
            A=v.Near;return StepTo(1);
        }
        if(Step==3)return Close(v.P,A,80)?ShoreBeat.Win:ShoreBeat.Back;
        if(v.Person<=0)return ShoreBeat.Need;
        if(Step==1){B=v.Near;Count=v.Person;return StepTo(2);}
        if(v.Person==Count)return ShoreBeat.Pair;
        C=v.Near;return StepTo(3);
    }

    // 13. Compete with the time you set, not somebody else's equipment.
    // The slower recording may be up to a minute. A miss only restarts lap two.
    ShoreBeat Race(in ShoreView v)
    {
        if(Step==0){A=v.P;return StepTo(1);}
        if(Step==1){
            if(Close(v.P,A,287))return ShoreBeat.Widen;
            if(Age<72)return ShoreBeat.Early;
            B=v.P;Count=Age;return StepTo(2);
        }
        if(Step==2){
            if(!Close(v.P,A,41))return ShoreBeat.Back;
            return StepTo(3);
        }
        if(!Close(v.P,B,41))return ShoreBeat.Here;
        if(Age<Count-60)return ShoreBeat.Early;
        if(Age>Count+60)return StepTo(2,ShoreBeat.Late);
        Other=Math.Abs(Age-Count);
        return ShoreBeat.Win;
    }

    // 14. A five-note, visually notated phrase. Melody and direction change
    // together; no player is required to hear, sing or hit a narrow beat.
    internal const int Briefing=288;
    static readonly int[,] Bars={
        {0,2,1,0,1}, {1,0,2,1,2}, {2,1,1,0,2}, {0,0,2,1,0},
        {1,2,0,1,0}, {2,0,2,1,1}, {1,0,1,2,0}, {0,1,2,2,0}
    };
    internal static int Tone(int seed,int j)=>Bars[seed%8,Math.Clamp(j,0,4)];
    internal int Key(int j)=>Tone(Seed,j);
    internal int CallIndex=>Step==1 && Age is >=18 and <258 ? (Age-18)/48:-1;
    ShoreBeat Play(in ShoreView v)
    {
        if(Step==0){A=v.P;return StepTo(1);}
        if(Step==1)return ShoreBeat.Wait;
        if(!Close(v.P,A,290))return ShoreBeat.Back;
        int key=!v.Ground?2:v.Face<0?0:1;
        if(key!=Key(Count)){Count=0;return StepTo(1,ShoreBeat.Pattern);}
        Count++;
        return Count>=5?ShoreBeat.Win:ShoreBeat.Note;
    }

    // 15. Signed winding angle, not accumulated distance. Oscillating across
    // the branch cut cannot fake a circle. A short lapse drops the thread only
    // after a grace interval, never the completed first half of the rose.
    internal bool Orbit(Vector2 p)=>Vector2.DistanceSquared(p,A) is >=2304 and <=57600;
    internal int Hand => Step==1?1:-1;
    ShoreBeat Dance(in ShoreView v)
    {
        if(Step==0){A=v.P;return StepTo(1);}
        return Step==3 && Close(v.P,A,50)?ShoreBeat.Win:Step==3?ShoreBeat.Back:ShoreBeat.Turn;
    }
    ShoreBeat Coil(Vector2 before,Vector2 p)
    {
        if(Step==3)return ShoreBeat.None;
        if(!Orbit(p)||!Orbit(before)){
            Count=Math.Min(61,Count+1);
            if(Count>60 && Amount>0){Amount=0;return ShoreBeat.Lost;}
            return ShoreBeat.None;
        }
        Count=0;
        var a=before-A; var b=p-A;
        float arc=Atan2(a.X*b.Y-a.Y*b.X,Vector2.Dot(a,b));
        if(Abs(arc)>1.4f)return ShoreBeat.None;
        Amount=Max(0,Amount+arc*Hand);
        if(Amount<6.045f)return ShoreBeat.None;
        Amount=0;
        return StepTo(Step+1);
    }


    // 17. The hidden position stays on the host. A second range circle leaves
    // at most two candidates. The third measurement is optional and replaceable.
    ShoreBeat Survey(in ShoreView v)
    {
        if(Step==0){
            if(!Found(v.Extra))return ShoreBeat.Space;
            A=v.P; Secret=v.Extra; Amount=Vector2.Distance(A,Secret);
            return StepTo(1);
        }
        if(Step==1){
            if(Close(v.P,A,111))return ShoreBeat.Widen;
            if(!Close(v.P,A,480))return ShoreBeat.Far;
            B=v.P;Extra=Vector2.Distance(B,Secret);return StepTo(2);
        }
        if(Close(v.P,Secret,38))return ShoreBeat.Win;
        if(!Close(v.P,A,520))return ShoreBeat.Far;
        C=v.P; Count=(int)Round(Vector2.Distance(v.P,Secret));
        return StepTo(3,ShoreBeat.Mark);
    }

    // 18. The player is the keeper, not the ship. Horizontal displacement
    // above the lamp controls a lens on a two-to-one pulley.
    internal float ShipX => Step switch{
        2=>-151+37*Sin(Age*.026f),3=>143+49*Cos(Age*.028f),_=>117*Cos(Age*.023f)
    };
    internal float LensX(Vector2 p)=>Math.Clamp(2*(p.X-B.X),-240,240);
    internal bool AtLamp(Vector2 p)=>p.Y<A.Y-84 && Abs(p.X-B.X)<150 && Abs(p.Y-B.Y)<128;
    internal bool BeamAligned(Vector2 p)=>AtLamp(p) && Abs(LensX(p)-ShipX)<=38;
    ShoreBeat Beam(in ShoreView v)
    {
        if(Step==0){
            if(!Found(v.Near))return ShoreBeat.Need;
            A=v.Near;return StepTo(1);
        }
        if(Step==1){
            if(v.P.Y>A.Y-128 || Abs(v.P.X-A.X)>79)return ShoreBeat.Space;
            B=v.P;return StepTo(2);
        }
        if(!BeamAligned(v.P))return ShoreBeat.Here;
        return Step==4?ShoreBeat.Win:StepTo(Step+1);
    }

    // 19. Coupled dials. A near step adds two notches here and one there;
    // a far step subtracts them. det=3 is invertible mod 7, so no soft-lock.
    // The hint gives ONE move from the player's actual board, not a rote answer.
    static int Mod7(int x)=>(x%7+7)%7;
    static int Nearer(int x) { int k=Mod7(x); return k>3?k-7:k; }
    internal (int Left,int Right) Solution=>(Nearer((Other-2*Count)*5),Nearer((Count-2*Other)*5));
    internal int Lever(Vector2 p)
    {
        float x=p.X-A.X;
        return Abs(x)<32||Abs(x)>202||Abs(p.Y-A.Y)>95?0:Math.Sign(x)*(Abs(x)>=96?2:1);
    }
    ShoreBeat Turn(in ShoreView v)
    {
        if(Step==0) {
            A=v.P;
            int a=((Seed&1)==0?1:-1)*(2+((Seed>>1)&1));
            int b=((Seed&4)==0?1:-1)*(2+((Seed>>3)&1));
            Count=Mod7(2*a+b);Other=Mod7(a+2*b);
            return StepTo(1);
        }
        int lever=Lever(v.P); if(lever==0)return ShoreBeat.Space;
        int by=Abs(lever)==1?1:-1;
        Count=Mod7(Count+(lever<0?2:1)*by);
        Other=Mod7(Other+(lever<0?1:2)*by);
        Bits=System.Math.Min(255,Bits+1);
        return Count==0&&Other==0?ShoreBeat.Win:ShoreBeat.Turn;
    }

    // 20. A closing letter has a home chosen by its author, not necessarily
    // world spawn. Two of four landscapes yield six different final letters.
    static readonly int[] Stamps={3,5,9,6,10,12};
    internal static int LetterCode(int n)=>(uint)n<6?Stamps[n]:0;
    internal static int Ending(int pair)=>Array.IndexOf(Stamps,pair);
    ShoreBeat Return(in ShoreView v)
    {
        if(Step==0){
            if(!Found(v.Near))return ShoreBeat.Need;
            A=v.Near;
            return StepTo(1);
        }
        if(Step==3)return Close(v.P,A,77)&&Found(v.Near)?ShoreBeat.Win:ShoreBeat.Back;
        if(Close(v.P,A,158) || Step==2 && Close(v.P,B,158))return ShoreBeat.Widen;
        int fresh=v.Marks&15&~Bits;
        if(fresh==0)return v.Marks==0?ShoreBeat.Need:ShoreBeat.Pair;
        Bits|=fresh&-fresh;
        if(Step==1){B=v.P;return StepTo(2);}
        C=v.P;return StepTo(3);
    }
}
