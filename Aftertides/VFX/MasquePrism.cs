using System;
using Microsoft.Xna.Framework;
using static System.MathF;

namespace Aftertides;

// World-locked proscenium. ai[2] is the cue's first score tick, not a
// timeLeft countdown: joining in progress never starts a fresh warning.
internal readonly record struct MasquePrism(int Id,int Stage,int Act,int Hand,
    int Stamp,int Sixteenth,int Tempo,int Lane)
{
    internal const int Steps=44;
    internal const float Reach=2752;
    internal bool Core=>Lane==0;
    internal int Rays=>Id switch{8=>10,13=>Stage==1?12:16,_=>Stage==1?12:16};
    internal int Wire=>(Id<<7)|(Stage<<5)|Lane;
    internal static int Gate(int id,int stage,int act)=>(id,stage,act) switch{
        (8,1,0)=>5,(8,1,3)=>14,
        (13,1 or 2,0)=>18,(13,1 or 2,2)=>11,
        (15,1 or 2,0)=>6,(15,1 or 2,3)=>14,
        _=>-1
    };
    internal static bool Read(float code,float first,out MasquePrism prism)
    {
        prism=default;
        if(!float.IsFinite(code)||!float.IsFinite(first)||code!=(int)code||first!=(int)first||
            code<1||code>=2048||first<=0||first>16777000)return false;
        int raw=(int)code,id=raw>>7,stage=(raw>>5)&3,ray=raw&31;
        if(id is not (8 or 13 or 15)||stage is not (1 or 2)||id==8&&stage!=1)return false;
        int tick=(int)first;
        int part,act,side,tempo,age,gate;
        if(id==8){
            var m=HighTime.Read(id,stage,tick);
            part=m.Part;act=m.Act;side=m.Flow;tempo=m.Bpm;age=m.Age;
            gate=Gate(id,stage,act);
            if(gate<0||age!=m.Q(gate))return false;
        }else{
            var m=MasqueTime.At(id,stage,tick);
            part=m.Part;act=m.Act;side=m.Flow;tempo=m.Tempo;age=m.Age;
            gate=Gate(id,stage,act);
            if(gate<0||age!=m.Q(gate))return false;
        }
        var p=new MasquePrism(id,stage,act,side,tick,48*part+gate,tempo,ray);
        if(ray>p.Rays||p.Wire!=raw)return false;
        prism=p;
        return true;
    }
    // Round every beat from the same absolute origin as the host.
    internal int Q(int offset)=>(int)(((long)(Sixteenth+offset)*900+Tempo/2)/Tempo)-Stamp+1;
    internal int Rank=>Lane-1;
    internal int Family=>Core?0:Id switch{
        8=>Rank%5/2,                               // two opposing combs, each 2+2+1
        13=>((Rank>>1)+(Rank&1))%3,                 // bass/mixture/pipe
        _=>Rank%2==1?1:Rank%4==2?2:0              // high bloom / image / between
    };
    internal int Wind=>Q(Family);
    internal int Strike=>Q(8+Family*2);
    internal int Cool=>Q(Core?22:18+Family*2);
    internal int Gone=>Q(Core?25:21+Family*2);
    internal bool Warns(int age)=>age>=Wind&&age<Strike;
    internal bool Burns(int age)=>age>=Strike&&age<Cool;
    internal float Progress(int age)=>Clamp((age-Strike)/(float)(Cool-Strike-1));
    internal float Ramp(int age)=>Clamp((age-Wind+1)/(float)(Strike-Wind));
    internal float Leave(int age)=>Clamp((age-Cool+1)/(float)(Gone-Cool));
    internal float Width(int age){
        if(Core)return Id switch{8=>164,13=>148,_=>176};
        float baseWidth=Id switch{8=>Rank%5==4?70:53,13=>Rank%2==0?51:41,_=>Family==2?45:61};
        return baseWidth*(1+Sin(PI*Progress(age))*(Id==13?.15f:.21f));
    }

    // The centreline is stored once per projectile tick. Collision,
    // warning, body, emissive pass, cast pressure and courtesy clipping
    // all use these exact vertices. Small steps around the bright core,
    // broader steps in the outer third beyond a 1440p viewport.
    internal void Beam(Vector2 origin,int age,Span<Vector2> points)
    {
        float t=Progress(age);
        float e=t*t*(3-2*t);
        int n=Rays;
        int pair=Rank>>1;
        int bank=(Rank&1)==0?-1:1;
        switch(Id){
            case 8:
            {
                // The opposed comb turns through a third of a radian,
                // and slips the springing flame from root toward the tip.
                float turn=Hand*(.405f*e-.21f)+(Act==3?.29f:0);
                var u=Axis(Tau*Rank/n+turn);
                var v=Normal(u)*Hand;
                float lash=.78f+.17f*Cos(Rank%5*1.4f);
                for(int i=0;i<=Steps;i++){
                    float r=Range(i);
                    float curl=r*lash*Exp(-r/(278+179*e));
                    float lick=(27+21*e)*Sin(.009f*r-1.8f*e)*r/(217+r);
                    points[i]=origin+u*r+v*(curl-lick);
                }
                break;
            }
            case 13:
            {
                // A fixed principal and an answering mixture. Two pipes
                // close into a Gothic arch, then branch out past its apex.
                float baseAngle=Tau*pair/(n/2)-PI*.5f+(Act==2?Tau/n:0);
                var u=Axis(baseAngle+Hand*(e-.5f)*.088f);
                var v=Normal(u)*bank;
                float vane=(Stage==1?.276f:.210f)*(1-.14f*Sin(Tau*e));
                for(int i=0;i<=Steps;i++){
                    float r=Range(i);
                    float q=(r-(330+114*e))/119;
                    float window=1-.88f*Exp(-q*q);
                    float arch=65*Sin((.012f*r+.72f)*PI*.5f)*Exp(-r/257);
                    points[i]=origin+u*r+v*(r*vane*window+arch);
                }
                break;
            }
            default:
            {
                // Each upper petal has its own reflection. The throat
                // narrows, tips lift and the second corolla opens between.
                int half=n/2;
                float a=PI*(pair+.5f)/half;
                float tilt=(Hand*.082f+(.126f-.272f*e)*Cos(2*a));
                var u=Axis(bank*(a+tilt));
                var v=Normal(u)*bank;
                float lift=Cos(a);
                for(int i=0;i<=Steps;i++){
                    float r=Range(i);
                    float lip=lift*r*(1.10f*Exp(-r/175)-.52f*Exp(-r/503));
                    float tail=(47-14*e)*Sin(.010f*r-3.2f*e+a)*r/(160+r);
                    points[i]=origin+u*r+v*(lip+tail);
                }
                break;
            }
        }
    }
    static float Range(int i){
        float u=i/(float)Steps;
        return 38+(Reach-38)*u*(.40f+.60f*u);
    }
    static Vector2 Axis(float a)=>new(Cos(a),Sin(a));
    static Vector2 Normal(Vector2 u)=>new(-u.Y,u.X);
    static float Clamp(float x)=>Math.Clamp(x,0f,1f);
}
