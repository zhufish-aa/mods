using Microsoft.Xna.Framework;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal sealed partial class WhaleCable
{
    // The approach is a turn on an actual moving animal. Nothing on this
    // curve is rendered ahead of the jaw or turned into a second hitbox.
    const int Bearings=64;
    readonly float[] lengths=new float[Bearings+1];
    Vector2 haulA,haulB,exchange;
    static Vector2 Curve(Vector2 p,Vector2 a,Vector2 b,Vector2 end,float t)
    {
        float v=1-t;
        return p*(v*v*v)+a*(3*v*v*t)+b*(3*v*t*t)+end*(t*t*t);
    }
    // Compare two sides and several radii of turn, rather than letting a
    // cubic double straight back across its incoming tangent. Cost is
    // measured in angle per travelled pixel, not per vertex of a polygon.
    void Windward(int mode,int frames)
    {
        sail=mode==2?Tip:Head;
        var entry=mode==2?-Tangent(Links):Turn;
        var from=sail-Sight;
        float d=from.Length();
        var radial=Towards(from,-entry);
        Vector2 lip=Shape(0);
        float keep=mode switch{
            1=>lip.Length(),
            2=>Max(276,Min(522,d)),
            _=>Max(393,Min(477,d))
        };
        // Riders using very fast mounts can stretch either end of a turn.
        // Never pull the actual head hundreds of pixels in a single tick.
        if(mode==1 && d>keep+710)Sight=sail-radial*(keep+710);
        else if(mode!=1)keep=Max(keep,d-frames*12);
        float cost=float.PositiveInfinity;
        Vector2 launch=default,bestAxis=default;
        for(int sign=-1;sign<=1;sign+=2)
        for(int k=0;k<=(mode==1?14:28);k++)
        {
            // Space candidate bearings by travel distance at this radius.
            float delta=sign*(35+39*k)/Max(keep,207);
            if(delta>PI || delta< -PI)break;
            var arm=Place(radial,Heading(delta));
            Vector2 end=Sight+arm*keep;
            float chord=Vector2.Distance(end,sail);
            if(chord<101)continue;
            Origin=end;
            Forward=mode==1?Place(arm,Towards(new Vector2(lip.X,-lip.Y),Vector2.UnitX)):-arm;
            var exit=Towards(Path(.002f,mode)-Path(0,mode),Forward);
            for(int i=0;i<3;i++)
            {
                float elbow=(i switch{0=>.35f,1=>.58f,_=>.81f})*Max(chord,183);
                var a=sail+entry*elbow;
                var b=end-exit*elbow;
                float peak=0,path=0,edge=0;
                var refuge=Sight+Across(Forward)*((mode==0?225:285)*Side);
                var v=entry;
                var p=sail;
                for(int j=1;j<=40;j++)
                {
                    var n=Curve(sail,a,b,end,j/40f);
                    float step=Vector2.Distance(n,p);
                    if(mode!=1 && j>=22)
                    {
                        // A world-space composition test, never a local-client
                        // camera read: can the turning gill be read both by
                        // someone holding the bait and by a rider who has
                        // already crossed to the lit bank? Weight the end of
                        // the turn, without changing the action after lock.
                        static float Fringe(Vector2 d)=>Max(0,Max(Abs(d.X)-548,Abs(d.Y)-265));
                        float outcrop=Max(Fringe(n-refuge),Fringe(n-Sight));
                        edge=Max(edge,outcrop*Min(1,(j-21)*.16f));
                    }
                    var u=Towards(n-p,v);
                    peak=Max(peak,Vector2.Distance(u,v)/Max(.2f,step));
                    path+=step;
                    p=n;v=u;
                }
                float speed=path/(frames+1);
                float score=Abs(speed-6.0f)*.21f+peak*speed*7+
                    (sign==Side?.035f:0)+Max(0,4-speed)*.65f+edge*.072f;
                // Leave the gate reachable from a platform even when the
                // return dive finishes far below the player.
                if(mode==1)score+=Max(0,Forward.Y+.06f)*6;
                if(score>=cost)continue;
                cost=score;
                launch=end;bestAxis=Forward;
                haulA=a;haulB=b;
            }
        }
        Origin=launch;
        Forward=bestAxis;
        Chart();
    }
    void Chart()
    {
        lengths[0]=0;
        Vector2 at=sail;
        for(int i=1;i<=Bearings;i++)
        {
            Vector2 point=Curve(sail,haulA,haulB,Origin,i/(float)Bearings);
            lengths[i]=lengths[i-1]+Vector2.Distance(at,point);
            at=point;
        }
    }
    Vector2 MovingAim(float amount)
    {
        if(amount>=1)return Origin;
        float d=lengths[Bearings]*amount;
        int a=0,b=Bearings;
        while(b-a>1)
        {
            int m=(a+b)/2;
            if(lengths[m]<d)a=m;else b=m;
        }
        float f=(a+Unit((d-lengths[a])/Max(.001f,lengths[b]-lengths[a])))/Bearings;
        return Curve(sail,haulA,haulB,Origin,f);
    }
    internal Vector2 Prow
    {
        get
        {
            var look=Reverse?Towards(velocity,-Tangent(Links)):Turn;
            if(!IsTell)return look;
            var end=Towards(At(.012f)-At(0),Forward);
            float angle=Atan2(Vector2.Dot(Across(look),end),Vector2.Dot(look,end));
            return Place(look,Heading(angle*EaseInOutQuint((UnitAge-.45f)/.49f)));
        }
    }
    void Lean(float t)
    {
        float arc=t+.18f*Sin(Tau*t)/Tau;
        Vector2 next=MovingAim(arc);
        velocity=next-(Reverse?Tip:Head);
        if(Reverse)
        {
            // Until the last scale of light reaches the fin the rope is
            // hauled stern first. Keep the *logical* indices stable, so a
            // strike on a moving clasp still opens the very same clasp.
            Follow(next,MathHelper.Lerp(Step,Relaxed,.079f));
            System.Array.Reverse(Pin);
            ShoulderRoll();
            Turn=Tangent(0);
        }
        else
        {
            Turn=Towards(velocity,Turn);
            Follow(next,MathHelper.Lerp(Step,Relaxed,.079f));
        }
    }

    // While the tail takes over, the old face must not snap into reverse.
    // One damped pass of the shoulder carries its momentum around the bend.
    // This changes the live scale positions, including the breakable clasp.
    void ShoulderRoll()
    {
        if(Age>=24)return;
        float u=(Age+1f)/24,lead=Age+1f;
        float spin=Sin(PI*u);
        float decay=1-EaseInOutQuint(u);
        var shift=exchange*(lead*decay/(1+.077f*lead*lead))+
            Across(Towards(exchange,Vector2.UnitX))*(Side*32*spin*spin);
        for(int i=0;i<Links;i++)
        {
            float f=1-i/(float)Links;
            Pin[i]+=shift*(f*f);
        }
    }

    // The lips slide along the throat together and breathe apart in
    // opposition. Their midpoint can move along the exit, never sideways
    // across a preannounced opening. The rear of the animal follows late.
    internal Vector2 LoopPoint(float f,float squeeze,float elapsed)
    {
        var p=Squeezed(At(1-f),squeeze);
        float theta=Tau*elapsed/75f;
        float a=Tau*f-.45f,b=PI*f-.45f;
        return p+Forward*(19*(Sin(a+theta)-Sin(a)))+
            Across(Forward)*(Side*14*(Cos(b+theta)-Cos(b)));
    }
    internal int BoundTicks=>Phase==2?103:68;
    // Do not light even one new link on the retreat. Every still dangerous
    // scale was in the live stroke. Near the jaw cools first. A shortcut
    // opens there before the old elbow becomes safe to cross.
    internal int LastRed=>System.Math.Clamp((int)((travel+1f)/Step),0,Links);
    internal float Unlace=>Unit(Age/(float)Max(1,Min(Phase==0?25:38,Duration-3)));
    internal float ShuttleFront
    {
        get
        {
            float f=Unlace;
            return LastRed*(f+.091f*Sin(PI*f));
        }
    }
    internal bool Unwinding=>Move==Beat.DrawOff && Unlace<1 && LastRed>=2;
    internal int FirstRed=>1+(int)ShuttleFront;

    void Swim(Vector2 aim,float cap,float push,float response)
    {
        Vector2 to=aim-Head;
        float remaining=to.Length();
        Vector2 direction=Towards(to,Turn);
        float delta=Atan2(Vector2.Dot(Across(Turn),direction),Vector2.Dot(Turn,direction));
        float turn=System.Math.Clamp(delta*response,-.205f,.205f);
        Turn=Towards(Place(Turn,Heading(turn)),direction);
        float wanted=System.Math.Clamp(remaining*push,3.7f,cap);
        float amount=MathHelper.Lerp(velocity.Length(),wanted,response);
        velocity=Turn*System.Math.Clamp(amount,3.7f,cap);
        Follow(Head+velocity,MathHelper.Lerp(Step,Relaxed,.076f));
    }
}
