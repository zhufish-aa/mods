using System;
using System.IO;
using Microsoft.Xna.Framework;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

// Everything with a location in this encounter comes from this one curve: the
// coloured warning, physical NPCs, throat movement and the flying scutes.
// A 60 Hz simulation: it deliberately has no access to the camera or Terraria.
internal sealed partial class WhaleCable
{
    internal enum Beat : byte { Breach, Reach, BiteSign, Bite, LoopSign, Wind, Hitch, Haul, TailSign, Return, Broken, Leave, Freed,
        DrawOff, SetStage, Hoist, Hush, Declare }
    internal const int Links = 64;
    const int Knots = 128, Memory = 224;
    const float Interval = 16, Relaxed = 44;
    internal readonly Vector2[] Pin = new Vector2[Links+1];
    readonly Vector2[] trace = new Vector2[Memory];
    readonly Vector2[] rail = new Vector2[Knots+1];
    readonly float[] distance = new float[Knots+1];

    internal Beat Move { get; private set; }
    internal int Age { get; private set; }
    internal int Duration { get; private set; }
    internal int Frame { get; private set; }
    internal int Phase { get; private set; }
    internal int Sequence { get; private set; }
    internal int Tie { get; private set; }
    internal int Gap { get; private set; }
    internal int Tension { get; private set; }
    internal int Cuts { get; private set; }
    internal int Escapes { get; private set; }
    internal int Side { get; private set; }
    internal bool Invert { get; private set; }
    internal float Step { get; private set; }
    internal Vector2 Origin { get; private set; }
    internal Vector2 Sight { get; private set; }
    internal Vector2 Forward { get; private set; }
    internal Vector2 Turn { get; private set; }
    internal Vector2 Release { get; private set; }
    internal Vector2 Drift { get; private set; }
    internal Vector2 Head => Pin[0];
    internal Vector2 Tip => Pin[Links];
    internal bool IsTell => Move is Beat.BiteSign or Beat.LoopSign or Beat.TailSign;
    internal bool DrawRail => IsTell || Move is Beat.Bite or Beat.Wind or Beat.Return;
    internal bool Shearing=>Phase==2 && (Move==Beat.Hitch || Move==Beat.Wind && ToGo<=WhaleSweep.Sign);
    internal int FeatherBand=>!Shearing || Move!=Beat.Wind?-1:ToGo switch
    {
        WhaleSweep.Sign=>0,WhaleSweep.Sign-13=>1,WhaleSweep.Sign-25=>2,_=>-1
    };
    internal bool Still => Move is Beat.Hitch or Beat.Haul;
    internal bool Opening=>Move is Beat.Hoist or Beat.Hush or Beat.Declare;
    internal bool Blank=>Move is Beat.Reach or Beat.SetStage or Beat.Broken or Beat.Freed or Beat.Leave;
    internal int Hold=>Phase==1?19:25;
    internal int Turnaround=>Phase==2?38:Phase==1?44:50;
    internal bool Reverse => Move==Beat.TailSign;
    internal bool Ready => Duration>0;
    internal int ToGo => Duration-Age;
    internal bool Duet => Escapes>0 && Cuts>0;
    internal bool Exposed => (Move is Beat.Broken or Beat.Freed) && Age<=(Duet?74:63);
    internal int Arming => Move is Beat.Breach ? 1 : Move==Beat.Leave ? -1 : 0;
    internal float UnitAge => Unit(Age/(float)Max(1,Duration));
    internal float ArcLength => distance[Knots];
    internal bool Revealed(int j) => (Move!=Beat.Breach || Age>=6+j) && Move!=Beat.Leave;
    internal bool Severed(int j) => Gap!=0 && Abs(j-Gap)<=3;
    internal bool Lit(int j) => Tie!=0 && Tie==j && Move!=Beat.Broken;
    internal static Vector2 Across(Vector2 d)=>new(-d.Y,d.X);
    internal static Vector2 Heading(float a)=>new(Cos(a),Sin(a));
    internal static Vector2 Towards(Vector2 v,Vector2 fallback) =>
        v.LengthSquared()<.0001f ? fallback : v/Sqrt(v.LengthSquared());
    internal Vector2 Tangent(int i) => Towards(Pin[Math.Max(0,i-1)]-Pin[Math.Min(Links,i+1)],Turn);
    internal Vector2 Mouth => (Head+Tip)*.5f;
    // The centre of the interval bounded by the two carved guide fins.
    // Also available to the map and deterministic movement rehearsal.
    internal Vector2 StillWater=>Move switch
    {
        Beat.BiteSign or Beat.Bite=>Sight+Across(Forward)*(225*Side),
        Beat.TailSign or Beat.Return=>Sight+Across(Forward)*(285*Side),
        Beat.Hitch or Beat.Haul=>Mouth,
        _=>Sight
    };
    internal float Radius => Vector2.Distance(Head,Tip)*.5f;
    internal Vector2 Exit
    {
        get
        {
            var axis=Towards(Across(Head-Tip),Forward);
            return Vector2.Dot(axis,Forward)>=0?axis:-axis;
        }
    }

    int Mode => (Sequence%4) switch {
        1 or 3=>1,
        2 when Phase>0=>2,
        _=>0
    };
    float travel;
    int rest;
    bool fast;
    Vector2 sail,velocity;
    internal bool Dangerous(int j)
    {
        if(!Revealed(j)||Severed(j))return false;
        if(Still)return true;
        if(Move==Beat.DrawOff)return Unwinding && j>=FirstRed && j<=LastRed;
        if(Move is not (Beat.Bite or Beat.Wind or Beat.Return))return false;
        return Age>0 && travel+1>=Step*j;
    }

    internal void Start(Vector2 at,int direction,bool expert)
    {
        fast=expert;
        Frame=Phase=Sequence=Gap=Tie=Tension=Cuts=Escapes=rest=0;
        Release=Drift=Vector2.Zero;
        Side=direction<0?-1:1;
        Invert=Side>0;
        Origin=at;
        Step=Relaxed;
        travel=0;
        Turn=Forward=new Vector2(-Side,0);
        velocity=Turn*6;
        sail=at;
        Sight=at;
        for(int i=0;i<Memory;i++)
            trace[i]=at+new Vector2(Side*i*Interval,72*Sin(i*.066f));
        Sample();
        Begin(Beat.Breach,88);
    }

    void Begin(Beat beat,int frames)
    {
        Move=beat;
        Age=0; Duration=frames;
    }

    // Unwind farther than the full extended tail.  A fresh sample is inserted
    // by traversed length, never once per tick. A stopped jaw leaves its body
    // in place instead of sucking every vertebra into the same pixel.
    void Follow(Vector2 where,float stride)
    {
        Vector2 delta=where-trace[1];
        float d=delta.Length();
        if(d>=Interval)
        {
            int n=Math.Min(Memory-2,(int)(d/Interval));
            Array.Copy(trace,1,trace,n+1,Memory-n-1);
            for(int i=n;i>0;i--)trace[i]=trace[i+1]+delta*(Interval/d);
        }
        trace[0]=where;
        Step=Math.Clamp(stride,Step-.33f,Step+.30f);
        Sample();
    }
    void Sample()
    {
        int next=1;
        Pin[0]=trace[0];
        float run=0;
        for(int i=1;i<Memory && next<=Links;i++)
        {
            Vector2 a=trace[i-1],b=trace[i];
            float gap=Vector2.Distance(a,b);
            if(gap<.0001f) continue;
            while(next<=Links && next*Step<=run+gap)
            {
                Pin[next]=Vector2.Lerp(a,b,Unit((next*Step-run)/gap));next++;
            }
            run+=gap;
        }
        while(next<=Links){Pin[next]=Pin[next-1]+Towards(Pin[next-1]-Pin[next-2],-Turn)*Step;next++;}
    }

    // Rebuild the travel memory from the actual shape at the end of a squeeze
    // or after the jaws trade places with the forked fin. No trailing teleport.
    void Rewind()
    {
        trace[0]=Pin[0];
        float down=0;
        int at=1;
        for(int j=1;j<=Links;j++)
        {
            float d=Vector2.Distance(Pin[j-1],Pin[j]);
            if(d<.001f)continue;
            while(at<Memory && at*Interval<=down+d)
            {
                trace[at]=Vector2.Lerp(Pin[j-1],Pin[j],Unit((at*Interval-down)/d));at++;
            }
            down+=d;
        }
        Vector2 back=-Tangent(Links);
        for(;at<Memory;at++) trace[at]=trace[at-1]+back*Interval;
        Step=down/Links;
        Sample();
        Turn=Tangent(0);
    }

    // Open teardrop. Its two lips are separated by a real, fixed angular
    // aperture. The trailing side is broader than the mouth of the knot.
    Vector2 Shape(float u)
    {
        float a=.42f+u*(Tau-.84f);
        return new Vector2(488*Cos(a)-164+37*Sin(2*a)*Sin(u*PI),Side*(401*Sin(a)-42*Sin(2*a)));
    }
    static Vector2 Place(Vector2 axis,Vector2 p)=>axis*p.X+Across(axis)*p.Y;
    internal Vector2 Squeezed(Vector2 p,float f)
    {
        Vector2 q=p-Sight;
        float x=Vector2.Dot(q,Forward),y=Vector2.Dot(q,Across(Forward));
        // The broad back sweeps over the old centre. The visible mouth, not
        // a hidden safe flag, is the way out if no glowing knot was broken.
        return Sight+Place(Forward,new Vector2(
            x*(1-.49f*f)+377*f, y*(1-.29f*f)+Side*24*Sin(f*PI)));
    }
    internal Vector2 At(float f)
    {
        float d=Unit(f)*ArcLength;
        if(d<=0)return rail[0];
        if(d>=ArcLength)return rail[Knots];
        int a=0,b=Knots;
        while(b-a>1){int m=(a+b)/2;if(distance[m]<d)a=m;else b=m;}
        return Vector2.Lerp(rail[a],rail[b],Unit((d-distance[a])/Max(.001f,distance[b]-distance[a])));
    }

    Vector2 Path(float u,int mode)
    {
        if(mode>=3)return Sight+Place(Forward,Emblem(mode,u));
        if(mode==1)return Sight+Place(Forward,Shape(u));
        float span=Max(1,Vector2.Distance(Origin,Sight));
        Vector2 normal=Across(Forward)*Side;
        if(mode==0)
        {
            // First pass is locked. The head can only steer again after crossing the mark.
            return Origin+Forward*(u*(span+200));
        }
        if(u<.5f)
        {
            float s=u*2;
            return Vector2.Lerp(Origin,Sight,s)+normal*(Min(193,span*.39f)*Sin(s*PI));
        }
        // The new jaws carve an oarlock behind the locked mark and crochet
        // back. Players see this hook before the tail has begun to open.
        float theta=(u-.5f)*7.68f;
        return Sight+Forward*(331*Sin(theta))+normal*(242*(Cos(theta)-1));
    }
    void Rail(int mode)
    {
        distance[0]=0;
        for(int i=0;i<=Knots;i++)
        {
            rail[i]=Path(i/(float)Knots,mode);
            if(i>0)distance[i]=distance[i-1]+Vector2.Distance(rail[i-1],rail[i]);
        }
    }

    static Vector2 Emblem(int mode,float u)
    {
        if(mode==3)
        {
            float a=-1.26f+5.4f*u;
            return new Vector2(492*Sin(a),223*Sin(2*a)+54*Cos(a));
        }
        return new Vector2(564*(2*u-1)-23*Sin(4*PI*u),-242*Cos(4*PI*u)+73*Cos(2*PI*u)+20*Sin(5*PI*u));
    }
    void ChangeStage(Vector2 player)
    {
        if(Move is Beat.Haul or Beat.Declare or Beat.Freed)Turn=Towards(velocity,Turn);
        Phase++;
        Gap=Tie=Tension=0;
        travel=0;
        // End each act on its own count even when a large hit crosses
        // both thresholds. Each declaration has a real, playable turn.
        int next=Phase==1?2:1;
        Sequence+=(next-Sequence%4+4)%4;
        Origin=Head;Side=Head.X<player.X?1:-1;
        Forward=new Vector2(Side,0);
        Sight=player;
        Begin(Beat.SetStage,63);
    }
    void Approach(Vector2 player,Vector2 playerSpeed)
    {
        Gap=Tie=Tension=0;
        travel=0;
        int dir=Head.X>=player.X?1:-1;
        Side=((Sequence/2)&1)==0?1:-1;
        sail=new Vector2(dir*.96f,Sequence%2==0?-.42f:.19f*Side);
        sail=Towards(sail,Vector2.UnitX);
        if(Move is Beat.Haul or Beat.Declare or Beat.Freed)Turn=Towards(velocity,Turn);
        bool open=Move==Beat.Breach;
        bool counter=Move is Beat.Freed or Beat.Broken;
        if(Mode==2)sail=Towards(Head-player,sail);
        Begin(Beat.Reach,open?44:counter?42:Turnaround+12);
    }

    void Lock(Vector2 player,Vector2 playerSpeed)
    {
        int mode=Mode;
        travel=0;
        Sight=player+Vector2.Clamp(playerSpeed*9,new Vector2(-88,-70),new Vector2(88,70));
        int tell=mode==2?63:50;
        if(mode==2)
        {
            exchange=Turn*(5+Min(9,velocity.Length()));
            Array.Reverse(Pin);
            Rewind();
            Array.Reverse(Pin);
            Turn=Tangent(0);
        }
        Windward(mode,tell);
        Rail(mode);
        // Short casts occasionally expose a fast rescue. Loops always do.
        int best=6;
        float nearest=float.PositiveInfinity;
        for(int i=6;i<=Links-6;i+=5)
        {
            float distanceToRunner=Vector2.Distance(Pin[i],player);
            if(distanceToRunner<nearest){ nearest=distanceToRunner; best=i; }
        }
        Tie=mode==1?Links/2+Side*(Links/6):rest==0?best:0;
        Tension=0;
        // A compound 6/8 bar is 75 ticks: an eighth is 12.5. Four pulses
        // for the ordinary jaw; leave an extra pulse to read a reversal.
        Begin(mode==2?Beat.TailSign:mode==1?Beat.LoopSign:Beat.BiteSign,tell);
        velocity=Vector2.Zero;
    }

    void Cast()
    {
        if(Reverse)
        {
            Array.Reverse(Pin);
            Invert=!Invert;
            if(Tie!=0)Tie=Links-Tie;
        }
        Turn=Towards(At(.012f)-Head,Forward);
        velocity=Vector2.Zero;
        travel=0;
        if(Mode==0)
        {
            Begin(Beat.Bite,127+Phase*3);
            return;
        }
        float speed=(Mode==1?19.2f:23)+Phase*1.15f+(fast?1.2f:0);
        float units=Ceiling(ArcLength/speed/6.25f);
        Begin(Mode==1?Beat.Wind:Beat.Return,Math.Max(38,(int)Round(units*6.25f)));
    }

    void SetLoop(float pressure)
    {
        int elapsed=Move==Beat.Wind?0:Age+1+(Move==Beat.Haul?BoundTicks:0);
        for(int i=0;i<=Links;i++)Pin[i]=LoopPoint(i/(float)Links,pressure,elapsed);
        Turn=Tangent(0);
    }
    void SetEmblem()
    {
        bool quiet=Move==Beat.Hush;
        float pulse=quiet?0:Sin(PI*UnitAge);
        float pull=quiet?EaseInCubic(UnitAge):1-EaseOutExpo(UnitAge*2);
        var down=Across(Forward)*Side;
        var end=At(1)-At(.992f);
        float thrust=Atan2(-Vector2.Dot(end,down),Vector2.Dot(end,Forward));
        for(int i=0;i<=Links;i++)
        {
            float f=i/(float)Links;
            var p=At(1-f);
            float sway=Sin(Age*(2*PI/37.5f)+f*9.42f);
            int elapsed=Age+1+(quiet?0:Hold+1);
            float phase=f*Tau+thrust;
            float wave=phase+Tau*elapsed/50;
            Pin[i]=Vector2.Lerp(p,Sight,.012f*pull)+down*(2*pulse*sway)+
                Forward*(2*pulse*Cos(f*7.5f-Age*.071f))+
                Forward*(13*(Sin(wave)-Sin(phase)))+down*(11.5f*(Cos(wave)-Cos(phase)));
        }
        Turn=Towards(Sight-Head,Tangent(0));
    }

    // One short history *per player* on the host, never inferred from who
    // happens to be the current aggro target. The closing side is imaginary
    // for containment only: the two live ends of the animal remain distinct.
    internal struct Pass
    {
        internal int Frame;
        internal Vector2 Position;
        internal float Along,Side,Radius;
        internal bool Inside;
    }
    bool Encloses(Vector2 p)
    {
        bool inside=false;
        for(int i=0,j=Links;i<=Links;j=i++)
        {
            var a=Pin[i];var b=Pin[j];
            if((a.Y>p.Y)!=(b.Y>p.Y) && p.X<a.X+(b.X-a.X)*(p.Y-a.Y)/(b.Y-a.Y))inside=!inside;
        }
        return inside;
    }
    internal bool Thread(Vector2 p,ref Pass pass)
    {
        if(!Still && !(Move==Beat.Wind && ToGo==0))return false;
        var axis=Exit;
        var mouth=Mouth;
        var d=p-mouth;
        var stride=p-pass.Position;
        float along=Vector2.Dot(d,axis), side=Vector2.Dot(d,Across(axis));
        bool tracked=pass.Frame+1==Frame && stride.LengthSquared()<=48*48;
        if(tracked && pass.Inside && pass.Along<=0 && along>0 && Vector2.Dot(stride,axis)>.5f)
        {
            // Interpolate at the instant of crossing. No credit for brushing
            // the outside, blinking, or waiting for a moving gate to pass.
            float f=Unit(-pass.Along/(along-pass.Along));
            float radius=MathHelper.Lerp(pass.Radius,Radius,f);
            if(Abs(MathHelper.Lerp(pass.Side,side,f))<radius-49)
            {
                Release=Vector2.Lerp(pass.Position,p,f);
                Drift=Towards(.52f*Towards(stride,axis)+.48f*axis,axis);
                Gap=Tie=Tension=0;
                Escapes++;
                Rewind();
                Origin=Head;
                Sight=mouth;
                Forward=axis;
                velocity=Vector2.Zero;
                Begin(Beat.Freed,75);
                return true;
            }
        }
        bool inside=tracked && pass.Inside;
        if(along<=-20)inside=Encloses(p);
        else if(along>0 || Abs(side)>=Radius-40)inside=false;
        pass=new Pass{Frame=Frame,Position=p,Along=along,Side=side,Radius=Radius,Inside=inside};
        return false;
    }

    // A hit on a tied scute diverts this action now, not at the next AI
    // cycle. The rope parts for seven links and the jaws kick away from it.
    internal bool Hurt(int link,int amount,int threshold)
    {
        if(!Lit(link) || amount<=0 || threshold<1)return false;
        Tension+=Math.Min(amount,threshold);
        if(Tension<threshold)return false;
        Release=Pin[link];
        var normal=Across(Tangent(link));
        var outside=Release-(Still?Sight:(Head+Tip)*.5f);
        if(Vector2.Dot(outside,normal)<0)normal=-normal;
        // A torn loop pulls its voice back towards the listener. This keeps
        // the tale near the action even for an upper or lower lip fracture.
        Drift=Towards(-normal+Tangent(link)*.61f,-normal);
        Gap=Tie;Tie=0;Tension=0;Cuts++;
        rest=268;
        if(Still || Opening || Reverse)Rewind();
        Vector2 away=Towards(Head-Pin[Gap],Turn);
        Origin=Head;
        Turn=Towards(away*.55f+Across(Turn)*Side,away);
        Forward=Turn;
        velocity=Vector2.Zero;
        Begin(Beat.Broken,75);
        return true;
    }
    internal void Withdraw()
    {
        if(Move==Beat.Leave)return;
        if(Still || Opening || Reverse)Rewind();
        Gap=Tie=0;
        Begin(Beat.Leave,73);
    }

    internal void Tick(Vector2 player,Vector2 playerSpeed,float life)
    {
        if(!Ready)return;
        Vector2 prior=Head;
        Frame++;Age++;if(rest>0)rest--;
        if(Age>Duration)
        {
            if(IsTell)Cast();
            else if(Move is Beat.Bite or Beat.Return)
            {
                sail=Turn;
                Begin(Beat.DrawOff,Turnaround);
            }
            else if(Move==Beat.Wind)
            {
                Begin(Beat.Hitch,BoundTicks-1);
            }
            else if(Move==Beat.Hitch)Begin(Beat.Haul,63);
            else if(Move==Beat.Reach)Lock(player,playerSpeed);
            else if(Move==Beat.SetStage)
            {
                Origin=Head;
                Sight=Head-Place(Forward,Emblem(Phase+2,0));
                Rail(Phase+2);
                travel=0;
                velocity=Vector2.Zero;
                Begin(Beat.Hoist,112);
            }
            else if(Move==Beat.Hoist)
            {
                int closest=6;
                for(int i=7;i<=Links-6;i++)
                    if(Vector2.DistanceSquared(Pin[i],player)<Vector2.DistanceSquared(Pin[closest],player))closest=i;
                Tie=closest;
                Tension=0;
                Turn=Towards(Sight-Head,Turn);
                velocity=Vector2.Zero;
                Begin(Beat.Hush,Hold);
            }
            else if(Move==Beat.Hush)Begin(Beat.Declare,100);
            else if(Move!=Beat.Leave)
            {
                if(Move is Beat.Haul or Beat.Declare)Rewind();
                if(Move is not (Beat.Breach or Beat.Declare))Sequence++;
                int target=life<=.33f?2:life<=.68f?1:0;
                if(Phase<target && Move!=Beat.Breach)ChangeStage(player);
                else Approach(player,playerSpeed);
            }
        }
        float t=UnitAge;
        float underway=(Age+1f)/(Duration+1f);
        switch(Move)
        {
            case Beat.BiteSign:
            case Beat.LoopSign:
            case Beat.TailSign:
                Lean(underway);
                break;
            case Beat.Hush:
            case Beat.Declare:
                SetEmblem();
                break;
            case Beat.DrawOff:
            {
                float swing=1-Cos(underway*PI*.5f);
                Turn=Place(sail,Heading((Mode==2?-Side:Side)*2.03f*swing));
                velocity=Turn*(5.05f+10.65f*Exp(-4.15f*underway));
                Follow(Head+velocity,Step);
                break;
            }
            case Beat.SetStage:
            {
                var entry=player+Place(Forward,Emblem(Phase+2,0));
                var target=entry+new Vector2(0,96*Sin(PI*t)*Side);
                var bearing=Towards(Place(Forward,Emblem(Phase+2,.006f)-Emblem(Phase+2,0)),Forward);
                float turn=EaseInOutQuint((t-.72f)/.28f);
                target=Vector2.Lerp(target-bearing*(62*Sin(PI*t)),Head+bearing*31,turn);
                Swim(target,24,.13f+.17f*t*t,.25f+.11f*t);
                break;
            }
            case Beat.Hoist:
            {
                float beat=underway-.23f*Sin(2*PI*underway)/(2*PI);
                travel=ArcLength*beat;
                velocity=At(beat)-Head;
                Turn=Towards(velocity,Turn);
                Follow(Head+velocity,ArcLength/Links);
                break;
            }
            case Beat.Breach:
            case Beat.Reach:
            {
                bool first=Move==Beat.Breach;
                var axis=first?new Vector2(Side*.94f,-.35f):sail;
                float d=first?482:Mode==1?Shape(0).Length():Mode==2?936:592;
                var aim=player+axis*d;
                float glide=Sin(PI*t);
                aim+=Across(axis)*(glide*Side*(first?205:125));
                float cap=first?10.5f:21;
                Swim(aim,cap,.132f+.17f*t*t,.206f+.1f*t);
                break;
            }
            case Beat.Bite:
            {
                // Pass the bait, bank back into pursuit, then commit to the last
                // lunge. Slow turns can track a runner; a full-speed jaw cannot.
                var aim=player+Vector2.Clamp(playerSpeed*12,new(-138,-95),new(138,95));
                var bearing=Towards(aim-Head,Turn);
                float angle=Atan2(Vector2.Dot(Across(Turn),bearing),Vector2.Dot(Turn,bearing));
                bool hunt=travel>=ArcLength && ToGo>29;
                float turn=hunt?Math.Clamp(angle,-.078f,.078f):0;
                Turn=Place(Turn,Heading(turn));
                float speed=hunt?13+5*Max(0,Cos(angle)):ToGo<=29?24:22;
                speed+=Phase*1.1f+(fast?1.2f:0);
                velocity=Turn*MathHelper.Lerp(velocity.Length(),speed,.19f);
                travel+=velocity.Length();
                Follow(Head+velocity,Relaxed);
                break;
            }
            case Beat.Return:
            case Beat.Wind:
            {
                // Smooth acceleration into a sustained fast bite, then drag;
                // use the integral of a positive velocity, not a constant lerp.
                float s=underway-.26f*Sin(2*PI*underway)/(2*PI);
                travel=ArcLength*s;
                var next=At(s);
                velocity=next-Head;
                Turn=Towards(velocity,Turn);
                float desired=Move==Beat.Wind?ArcLength/Links:Relaxed;
                Follow(next,MathHelper.Lerp(Step,desired,.12f));
                if(Move==Beat.Wind && Age==Duration)SetLoop(0);
                break;
            }
            case Beat.Hitch:
                SetLoop(0);break;
            case Beat.Haul:
                SetLoop(t*t*(3-2*t));break;
            case Beat.Freed:
            {
                // Close too late, recoil through empty water, then expose the
                // golden throat facing the wake the player actually chose.
                float strike=Unit(t/.34f),back=Unit((t-.28f)/.72f);
                float reach=strike*strike*(3-2*strike),rest=back*back*(3-2*back);
                var lip=Vector2.Lerp(Origin,Sight+Forward*26,reach);
                var toward=Sight-Forward*105+Across(Forward)*(Side*(46*rest+32*Sin(PI*back)));
                var wave=Forward*(18*Sin(Tau*t))+Across(Forward)*(Side*15*Sin(2*Tau*t));
                velocity=Vector2.Lerp(lip,toward,rest)+wave-Head;
                Turn=Towards(Release+Drift*130-Head,Forward);
                Follow(Head+velocity,MathHelper.Lerp(Step,Relaxed,.041f));
                break;
            }
            case Beat.Broken:
            {
                // Fold the broken neck back into striking range. A cut at
                // the far end of a long coil must still expose the jaw.
                var side=Towards(Origin-player,Forward);
                var restAt=player+side*222+Across(side)*(Side*54*Sin(PI*t));
                var recoil=Forward*(11*Exp(-t*12));
                var target=restAt-Head;
                velocity=Vector2.Lerp(velocity,recoil+Towards(target,Turn)*Min(25,target.Length()*.105f),.29f);
                Follow(Head+velocity,MathHelper.Lerp(Step,Relaxed,.058f));
                Turn=Towards(player-Head,Turn);
                break;
            }
            case Beat.Leave:
                velocity=Vector2.Lerp(velocity,new Vector2(0,-18),.16f);
                Follow(Head+velocity,Step);break;
        }
        if(Move is Beat.Hitch or Beat.Haul or Beat.Hush or Beat.Declare)velocity=Head-prior;
    }

    // Snapshot is self-contained for joining mid-turn. The travel memory uses
    // eighth-pixel signed coordinates relative to a floating-point world point.
    // No previous packets, client input, projectiles or NPC target needed.
    static void Put(BinaryWriter w,Vector2 p){w.Write(p.X);w.Write(p.Y);}
    static Vector2 Get(BinaryReader r)=>new(r.ReadSingle(),r.ReadSingle());
    internal void Send(BinaryWriter w)
    {
        w.Write(Ready);
        if(!Ready)return;
        w.Write((byte)Move);w.Write((ushort)Age);w.Write((ushort)Duration);
        w.Write(Frame);w.Write((byte)Phase);w.Write(Sequence);
        w.Write((byte)Tie);w.Write((byte)Gap);w.Write(Tension);w.Write(Cuts);
        w.Write(Escapes);Put(w,Release);Put(w,Drift);
        w.Write((short)rest);w.Write((sbyte)Side);w.Write(fast);w.Write(Invert);w.Write(Step);w.Write(travel);
        Put(w,Origin);Put(w,Sight);Put(w,Forward);Put(w,Turn);Put(w,sail);Put(w,velocity);Put(w,haulA);Put(w,haulB);Put(w,exchange);
        Vector2 h=trace[0]; Put(w,h);
        for(int i=1;i<Memory;i++)
        {
            var delta=(trace[i]-h)*8;
            w.Write((short)Round(delta.X));w.Write((short)Round(delta.Y));
        }
    }
    internal void Read(BinaryReader r)
    {
        if(!r.ReadBoolean()){Duration=0;return;}
        Move=(Beat)r.ReadByte();Age=r.ReadUInt16();Duration=r.ReadUInt16();
        Frame=r.ReadInt32();Phase=r.ReadByte();Sequence=r.ReadInt32();
        Tie=r.ReadByte();Gap=r.ReadByte();Tension=r.ReadInt32();Cuts=r.ReadInt32();
        Escapes=r.ReadInt32();Release=Get(r);Drift=Get(r);
        rest=r.ReadInt16();Side=r.ReadSByte();fast=r.ReadBoolean();Invert=r.ReadBoolean();Step=r.ReadSingle();travel=r.ReadSingle();
        Origin=Get(r);Sight=Get(r);Forward=Get(r);Turn=Get(r);sail=Get(r);velocity=Get(r);haulA=Get(r);haulB=Get(r);exchange=Get(r);
        Vector2 h=trace[0]=Get(r);
        for(int i=1;i<Memory;i++)trace[i]=h+new Vector2(r.ReadInt16(),r.ReadInt16())*.125f;
        if(IsTell)Chart();
        if(DrawRail || Still)Rail(Mode);
        else if(Opening)Rail(Phase+2);
        if(Still)SetLoop(Move==Beat.Hitch?0:UnitAge*UnitAge*(3-2*UnitAge));
        else if(Move==Beat.Wind && Age==Duration)SetLoop(0);
        else if(Move is Beat.Hush or Beat.Declare)SetEmblem();
        else
        {
            Sample();
            if(Reverse){Array.Reverse(Pin);ShoulderRoll();}
        }
    }
}

// Each scute peels off a real rib. Every control point stays on the same
// side of the current, hence each straight track clears the gutter.
internal readonly record struct WhaleSweep(Vector2 From,Vector2 A,Vector2 B,Vector2 Fold,Vector2 C,Vector2 D,Vector2 To)
{
    internal const int Sign=38, Flight=50;
    internal static WhaleSweep Of(WhaleCable rope,int index,int band,int branch=0)
    {
        // Schedule the cut *before* the circle is closed. Use the same
        // moving ribs that SetLoop will reach on the actual release tick,
        // not the telegraph tick's old positions, nor the player's position.
        int lead=Sign-rope.ToGo;
        Vector2 Rib(int k)=>rope.Move==WhaleCable.Beat.Wind?
            rope.LoopPoint(k/(float)WhaleCable.Links,0,lead):rope.Pin[k];
        var head=Rib(0);var tip=Rib(WhaleCable.Links);
        var axis=WhaleCable.Towards(WhaleCable.Across(head-tip),rope.Forward);
        if(Vector2.Dot(axis,rope.Forward)<0)axis=-axis;
        Vector2 from=Rib(index),n=WhaleCable.Across(axis);
        var mouth=(head+tip)*.5f;
        float sign=Vector2.Dot(from-mouth,n)>0?1:-1;
        n*=sign;
        // Three straight vanes split from the very same living rib.
        // Their centre line is radial about the locked lagoon. Clamp the
        // outside two so neither ever turns into the mouth while travelling.
        float theta=Atan2(Abs(Vector2.Dot(from-rope.Sight,n)),Vector2.Dot(from-rope.Sight,axis));
        float a=Math.Clamp(theta+(branch==1?-1:branch==2?1:0)*1.22f,.061f,PI-.061f);
        float length=branch==0?847-49*band:1008-84*band;
        var arm=length*(axis*Cos(a)+n*Sin(a));
        // Retain the seven wire landmarks used by the preview and wake.
        return new WhaleSweep(from,from+arm/6,from+arm/3,from+arm*.5f,
            from+arm*(2/3f),from+arm*(5/6f),from+arm);
    }
    internal Vector2 At(float f)=>From+(To-From)*Unit(f);
    internal static float Progress(float tick)
    {
        float t=Unit((tick-Sign)/Flight);
        return t*(.86f+.14f*t);
    }
    internal Vector2 AtTick(float tick)=>At(Progress(tick));
}
