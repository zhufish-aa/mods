using System;
using Microsoft.Xna.Framework;
using static Aftertides.CanticleKind;
using static System.MathF;
namespace Aftertides;

// Exterior parts of the same score. One object per colliding ray, keel
// or pearl. An entry, including both banks, fits in the caller's stack span.
internal readonly record struct CanticleField(CanticleTime Score,bool Expert,int Answer)
{
    int Tick=>Score.Base+Score.Age+1;
    int Rank=>Score.Phase+(Expert?1:0);
    int Beat=>((Score.Age+Score.Base)*Score.Bpm+450)/900-Score.Part*Score.Units;
    internal bool Cue {
        get {
            int q=Beat;
            return Score.Age==Score.Q(q)&&(q%4==0||q==2);
        }
    }
    internal int Write(Span<CanticleMark> page,Vector2 pivot)
    {
        if(!Cue)return 0;
        int q=Beat,n=0;
        if(Score.Id==10){
            if(q is 2 or 20)n+=Lens(page,pivot,q==20);
            if((q&3)==0)n+=Lashes(page[n..],pivot,(q>>2)+Score.Part);
        }else if(Score.Id==11){
            if(q==(Score.Act==2?4:2)||q==20)n+=Vessel(page,pivot,q==20);
            if((q&3)==0)n+=Brazier(page[n..],pivot,q>>2);
        }
        return n;
    }
    // The barge carries the lamp that fires the later fan. Each launch
    // samples the *moving* lantern on its own cast tick, not the stern or
    // a second copy of the player's coordinates sampled later.
    int Vessel(Span<CanticleMark> page,Vector2 target,bool second)
    {
        var m=Score;
        int d=second&&m.Act!=1?-m.Flow:m.Flow;
        int bank=second?-1:1;
        if(m.Act==2)bank=-bank;
        if(second&&Answer!=0)bank=-1;
        int lead=(second?m.Q(24):m.Climax)-m.Age;
        int life=m.Act==2?m.Q(12)-4:m.Q(15)-4;
        var hull=new CanticleMark(Catafalque,m.Phase,d,m.Act+(second?4:0),bank,1,
            Tick+lead,lead,life,target,new Vector2(d,0));
        page[0]=hull;
        int pairs=4+Rank/2,n=1;
        for(int k=0;k<pairs;k++){
            int departure=(int)(life*.34f)+k*5;
            Vector2 at=hull.Lantern(departure);
            float slope=.29f+k*.242f;
            for(int side=-1;side<=1;side+=2){
                Vector2 axis=new(side*Sin(slope),-bank*Cos(slope));
                page[n++]=new(Wickflight,m.Phase,d,hull.Row,side*(1+k),pairs,
                    Tick+lead+departure,lead+departure,74-Rank*2,at,axis);
            }
        }
        return n;
    }
    int Brazier(Span<CanticleMark> page,Vector2 centre,int k)
    {
        var m=Score;
        int d=m.Flow*(m.Act==1?-1:1);
        // Successive pairs lie on antipodal tangents of one winding blaze.
        // The crossing point misses the hub by a whole cell on both sides.
        float angle=d*(k*PI/6+.19f*m.Act);
        var arm=new Vector2(Cos(angle),Sin(angle));
        int total=7+(Rank+1)/2,n=0;
        for(int i=1;i<=total;i++){
            int lead=24+2*(total-i);
            for(int side=-1;side<=1;side+=2){
                page[n++]=new(Flotsam,m.Phase,d,m.Act+(k&1)*4,side*i,total,Tick+lead,lead,
                    108+2*i-Rank*4,centre,arm);
            }
        }
        return n;
    }
    int Lens(Span<CanticleMark> page,Vector2 target,bool reply)
    {
        var m=Score;
        int act=m.Act,d=(reply?-1:1)*m.Flow;
        // The reflected well tilts away from the shoulder chosen by the
        // soloist. The old aperture has already gone out when it is called.
        int signed=reply&&Answer!=0?-Answer:d;
        Vector2 offset=act switch{
            0=>new(179*signed,-211),
            1=>new(314*signed,-74),
            2=>new(-251*signed,-175),
            _=>new(153*signed,198)};
        var root=target+offset;
        float eye=Atan2(-offset.Y,-offset.X)+(reply?.13f*signed:0);
        int all=4+(Rank+1)/2;
        int before=(reply?m.Q(26):m.Climax)-m.Age;
        int finish=before+m.Q(11);
        int n=0;
        for(int k=0;k<all;k++){
            // Centreline withheld. Two mirrored fans run from the inner
            // bevel to the back edge; neither trespasses on the clear slit.
            float fraction=k/(float)(all-1);
            float bevel=.224f+(act==1?1.97f:2.41f)*Pow(fraction,1.32f);
            for(int h=-1;h<=1;h+=2){
                float th=eye+h*bevel;
                int lead=before+5*k+(h<0?0:2);
                int life=finish-lead-k*2;
                page[n++]=new(CanticleKind.Corona,m.Phase,d,act,h*(k+1),all,
                    Tick+lead,lead,life,root,new(Cos(th),Sin(th)));
            }
        }
        return n;
    }
    int Lashes(Span<CanticleMark> page,Vector2 pivot,int bank)
    {
        var m=Score;
        int d=m.Flow*((bank&1)==0?1:-1);
        bool vertical=m.Act is 0 or 3;
        int n=0,pairs=7+(Rank+1)/2;
        int life=(vertical?88:99)-Rank*3;
        for(int k=1;k<=pairs;k++){
            int lead=22+((m.Act&1)==0?pairs-k:k)+((bank&1)*3);
            for(int h=-1;h<=1;h+=2){
                // Late arpeggios invert one of the two outer combs.
                int side=m.Phase>0&&k>pairs/2&&m.Act>=2?-d:d;
                Vector2 axis=vertical?new(0,side):new(side,0);
                page[n++]=new(Coronet,m.Phase,side,m.Act+(bank&1)*4,h*k,pairs,
                    Tick+lead,lead,life,pivot,axis);
            }
        }
        return n;
    }
}

internal readonly partial record struct CanticleMark
{
    internal bool Outer=>Figure>=CanticleKind.Corona;
    internal int Chart=>Figure<=Coronet?10:11;
    internal bool Band=>Figure is CanticleKind.Corona or Catafalque;
    internal int Radius=>Figure==Catafalque?37:Band?32+Stage*3:16;
    internal bool Exact=>Lane!=0&&Math.Abs(Lane)<=Count&&Row<8&&Arm.LengthSquared() is >.99f and <1.01f;
    internal Vector2 Keel(float age)
    {
        float t=U(age/(Life-1)),r=2*t-1;
        float surface=(Row&3) switch {
            0=>156-52*Sin(PI*t)+38*Sin(Tau*t),
            1=>127-41*Sin(Tau*t),
            2=>222-87*Sin(PI*t),
            _=>184-54*Cos(Tau*t)};
        return Origin+new Vector2(929*r*Side,surface*Lane);
    }
    internal Vector2 Rigging(float age)
    {
        var tangent=Keel(age+1)-Keel(age-1);
        return tangent/Max(.0001f,tangent.Length());
    }
    internal Vector2 Lantern(float age)
    {
        var forward=Rigging(age);
        return Keel(age)+forward*4-N(forward)*(54*Side*Lane);
    }
    Vector2 FieldPosition(float t)
    {
        float q=Lane/(float)Count,hand=Math.Sign(Lane),order=Row>=4?-1:1;
        float arch=Sin(PI*t),whip=Sin(Tau*t),r=2*t-1;
        if(Figure==Wickflight)
            return Origin+Arm*(1301*t)+N(Arm)*(52*Side*arch);
        if(Figure==Flotsam){
            float spin=Side*(.37f+.11f*(Row&3))*r;
            var axis=Arm*Cos(spin)+N(Arm)*Sin(spin);
            float coast=78+Abs(q)*(393-92*arch+38*order*whip);
            return Origin+(axis*(896*r)+N(axis)*coast)*hand;
        }
        bool high=Abs(Arm.Y)>.5f;
        int kind=Row&3;
        // Both shores carry the same arpeggio. The first two vanes stand
        // further apart, so the slit reads through the whole curl, not just
        // on the frame where the two ranks align.
        float breadth=high?713:426;
        float ridge=(high?43:29)+breadth*Abs(q);
        float bow=kind switch{
            0=>1-.26f*arch+.081f*whip,
            1=>1+.195f*arch-.32f*arch*q*q,
            2=>1-.28f*whip*order,
            _=>1-.16f*Sin(3*PI*t)*arch};
        float reach=high?503:827;
        float tip=kind switch{
            0=>65-133*q*q,1=>97*(1-Abs(q)),2=>-119*q*q,_=>66*Cos(PI*q*2)};
        float along=reach*r+tip*arch;
        float cross=hand*ridge*bow+order*(kind==3?54:29)*whip;
        return Origin+Arm*along+N(Arm)*cross;
    }
    Vector2 FieldRail(float age,float v)
    {
        if(Figure==Catafalque){
            if(age<0)return Keel((Life-1)*v);
            var bow=Rigging(age);
            float u=2*v-1;
            return Keel(age)+bow*(102*u)-N(bow)*(Lane*Side*(27*u*u+8*u));
        }
        float length=age<0?1:Ease((age+3)/12);
        float t=v*length;
        float curl=age<14?0:Ease((age-14)/(Life-15));
        int hand=Math.Sign(Lane);
        float phase=PI*t;
        float caustic=Sin(phase)*(hand*(69-16*Abs(Lane))+Side*23*Sin(2*phase));
        // The first complete spoke is precisely the published warning.
        // After the initial hold the two bevels rotate away from the iris.
        float skew=hand*(.086f+.048f*Stage)*curl;
        Vector2 axis=Arm*Cos(skew)+N(Arm)*Sin(skew);
        return Origin+axis*(1640*t)+N(axis)*caustic;
    }
}

