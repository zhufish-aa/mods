using System;
using Terraria;
using Microsoft.Xna.Framework;
using static System.MathF;
using static Aftertides.CanticleKind;

namespace Aftertides;

public abstract partial class TideLord
{
    // 11. The two lash banks deliberately miss along different axes. They
    // do not converge to a point, even though the *eye* appears to close.
    void CisternPhrase(CanticleTime m)
    {
        int a=m.Age,d=m.Flow;
        if(m.Hush)Coast(.57f);
        else{
            float turn=Tau*(a/(float)m.Rest);
            var aim=m.Act switch{
                0=>X(217*d*Sin(turn),-216+32*Cos(turn*2)),
                1=>X(308*d*Cos(turn*.74f),-201+29*Sin(turn-.65f)),
                2=>X(-258*d*(.89f+.13f*Sin(turn*2)),-176-22*Cos(turn*.86f)),
                _=>X(195*d,-213+127*Cos(turn))};
            Move(P+aim,15.7f,.149f);
        }
        if(!Authority)return;
        bool declaration=m.Part==0;
        int extra=(Phase==2?1:0)+(Expert?1:0);
        if(a==m.Q(2))Trace(m.Duet?P:CanticleLead(10));
        if(m.Act==0){
            for(int r=0;r<3;r++){
                if(a!=m.Q(r==0?2:r==1?9:16))continue;
                int go=r==0?m.Climax:m.Q(r==1?14:22);
                int n=5+extra+(r==1&&Awake?1:0);
                int pol=r==1?-d:d;
                var root=r==2&&!CanticleAnswered?CanticleLead(10):Mark;
                for(int k=-n;k<=n;k++){
                    if(r==0&&Math.Abs(k)==1||r==1&&k==d||r==2&&k==-d)continue;
                    if(r==0&&declaration&&k==0)continue;
                    if(r>0&&CanticleAnswered&&k*cantorAnswer is >=0 and <=3)continue;
                    // In the last movement a new half-lid opens from below.
                    // It is bifurcated across the iris, never halfway in flight.
                    int direction=Phase==2&&(k>0||k==0&&r==2)?-pol:pol;
                    int delay=(r==1?Math.Abs(k):n-Math.Abs(k))+((k*pol>0)?4:0);
                    WriteStroke(m,Eyelid,go+delay,r==2?48:61,direction,r,k,n,root,advance:29);
                }
            }
        }else if(m.Act==1){
            for(int r=0;r<3;r++){
                if(a!=m.Q(r==0?2:r==1?9:16))continue;
                int go=r==0?m.Climax:m.Q(r==1?15:22);
                int n=4+extra,pol=r==1?-d:d;
                Vector2 root=r==0?Mark:CanticleLead(11);
                for(int k=-n;k<=n;k++){
                    // First half-slot is low, second is high. The third
                    // throw can be ducked without wedging between two foes.
                    if(k==0||k==(r==1?-1:1)&&(!Expert||r==2))continue;
                    int offset=Math.Max(0,Math.Abs(k)-2)+(k*pol<0?4:0);
                    WriteStroke(m,Blind,go+offset,65,pol,r,k,n,root,advance:31);
                }
            }
        }else if(m.Act==2){
            if(a==m.Q(4)||a==m.Q(9)){
                int order=a==m.Q(4)?0:1,sign=order==0?d:-d;
                WriteStroke(m,Arch,m.Q(10+4*order),48,sign,order,0,1,Mark,advance:31);
                if(Awake||Expert)WriteStroke(m,Arch,m.Q(10+4*order)+8,40,sign,order,2,2,Mark,advance:32);
            }
            if(a==m.Q(12)){
                for(int hand=-1;hand<=1;hand+=2)
                    if(cantorAnswer!=hand)
                        WriteStroke(m,Arch,m.Q(18)+(hand==d?0:7),34,hand,2,-1,1,Mark,advance:30);
            }
            if(a==m.Q(6)||a==m.Q(16)){
                int n=5+extra,order=a==m.Q(6)?0:1;
                var point=order==0?Mark:CanticleLead(9);
                for(int k=-n;k<=n;k++){
                    if(k==0||order==0&&Math.Abs(k)<3||order==1&&CanticleAnswered&&k*cantorAnswer>0&&Math.Abs(k)<4)continue;
                    WriteStroke(m,Teardrop,m.Q(order==0?12:22)+n-Math.Abs(k),order==0?52:42,
                        order==0?d:-d,order,k,n,point,advance:27);
                }
            }
        }else{
            // One locked well is shared by both banks. Each well ignites on
            // its own tick, not on the first reservoir's countdown.
            for(int r=0;r<3;r++){
                if(a!=m.Q(4+5*r))continue;
                int pol=r%2==0?d:-d;
                int mouth=r==1?0:1;
                for(int j=0;j<(Awake||Expert?4:3);j++){
                    int k=pol*(j%2==0?1:-1)*(mouth+j/2*2);
                    if(j==1&&mouth==0)k=-pol*4;
                    WriteStroke(m,Spout,m.Q(10+5*r)+j*5,31,pol,r,k,4,Mark,advance:29);
                }
            }
            if(a==m.Q(7)||a==m.Q(17)){
                int row=a==m.Q(7)?0:1,n=4+extra;
                var root=CanticleLead(10);
                for(int k=-n;k<=n;k++){
                    if(k==0||k==d)continue;
                    WriteStroke(m,Teardrop,m.Q(row==0?13:23)+Math.Abs(k)-1,45,row==0?d:-d,row,k,n,root,advance:27);
                }
            }
        }
    }

    // 12. The wick is only a gesture. The real lanterns below are separate
    // damage objects. A response cannot retroactively erase a visible chain.
    void RequiemPhrase(CanticleTime m)
    {
        int d=m.Flow,a=m.Age;
        int reverse=m.Act==2?18:16;
        int palm=a<m.Q(reverse)?d:a<m.Q(24)?-d:d;
        float v=PI*a/m.Rest;
        if(m.Hush)Coast(.62f);
        else{
            var aim=m.Act switch{
                0=>X(palm*169,-201+29*Cos(v*3)),
                1=>X(d*Cos(v*2)*307,-147-64*Sin(v)),
                2=>X(-224*d*Cos(v),-239+34*Sin(v*2)),
                _=>X(palm*(164+81*Sin(v)),-227+37*Cos(v*4))};
            Move(P+aim,14.9f,.108f);
        }
        if(!Authority)return;
        if(a==m.Q(2))Trace(CanticleLead(9));
        int extra=(Phase==2?1:0)+(Expert?1:0);
        for(int r=0;r<4;r++){
            int q=m.Act==2?(r==3?29:12+6*r):r==3?30:8+8*r;
            int lockQ=r==0?(m.Act==2?4:m.Act==1?3:2):q-(r==1?5:6);
            if(a!=m.Q(lockQ))continue;
            var at=r==0?Mark:CanticleLead(9);
            int fire=m.Q(q),side=(r&1)==0?d:-d;
            // In the second pair the old wake becomes the missing strake
            // of the next. It no longer shoves back into the preceding slit.
            if(m.Act==0&&r==2||m.Act==1&&r==3)side=-side;
            bool lifted=CanticleAnswered&&r==1;
            if(m.Act is 0 or 3&&r==3){
                int count=5+extra;
                for(int k=-count;k<=count;k++){
                    if(k==0||k==-side||CanticleAnswered&&k*side>0&&Math.Abs(k)<=3)continue;
                    WriteStroke(m,Cinder,fire+Math.Abs(k)-1,42,side,r,k,count,at,advance:28);
                }
            }else if(m.Act==0){
                int n=5+extra+(r==2?1:0);
                for(int k=-n;k<=n;k++){
                    if(k==side||k==side*2||lifted&&side*k<=0)continue;
                    int delay=Math.Abs(k)*2+(k*side>=0?0:4);
                    WriteStroke(m,Vigil,fire+delay,74,side,r,k,n,at,advance:33);
                }
            }else if(m.Act==1){
                int n=4+extra;
                for(int k=-n;k<=n;k++){
                    if(k==0||k==(r==1?-1:1))continue;
                    int delay=(n-Math.Abs(k))*2+(k<0?4:0);
                    WriteStroke(m,Ferry,fire+delay,r==3?42:72,side,r,k,n,at,advance:30);
                }
            }else if(m.Act==2){
                int n=3+extra;
                var hook=at+X(-33*side,-266);
                for(int k=-n;k<=n;k++){
                    if(k==0||k==(r<2?1:-1))continue;
                    WriteStroke(m,Incense,fire+2*(k+n),66,side,r,k,n,hook,advance:31);
                }
            }else{
                // The left and right halves share a centre. A missing
                // answer opens the same transition, but not an entire side.
                if(lifted)continue;
                int n=3+extra;
                for(int k=-n;k<=n;k++){
                    int delay=2*(k+n);
                    if(k==0&&r==2)continue;
                    WriteStroke(m,Orison,fire+delay,83,side,r,k,n,r==2?at:Mark,advance:31);
                }
                if(r!=2)continue;
                for(int k=-n;k<=n;k++){
                    if(k==0||k==-1)continue;
                    WriteStroke(m,Orison,fire+7+2*(k+n),75,-side,r,k,n,at,advance:31);
                }
            }
        }
    }

    Vector2 PriorPrint(int slot)=>slot switch{0=>firstPrint,1=>secondPrint,2=>thirdPrint,_=>fourthPrint};
    int HeardPrints()
    {
        ReadOnlySpan<Vector2> points=stackalloc Vector2[4]{firstPrint,secondPrint,thirdPrint,fourthPrint};
        return CanticlePrints.Keep(cantorStampMask,points);
    }
    Vector2 PrintAxis(int slot)
    {
        if(slot==0&&(cantorStampMask&2)==0)return Vector2.UnitX;
        var delta=slot>0?PriorPrint(slot)-PriorPrint(slot-1):PriorPrint(1)-PriorPrint(0);
        return delta.SafeNormalize(Vector2.UnitX);
    }
    void SavePrint(int slot,Vector2 at)
    {
        switch(slot){
            case 0:firstPrint=at;break;
            case 1:secondPrint=at;break;
            case 2:thirdPrint=at;break;
            default:fourthPrint=at;break;
        }
        cantorStampMask|=1<<slot;NPC.netUpdate=true;
    }
    internal CanticleSwim CanticleArc(CanticleTime m)=>new(cantorFrom,Mark,m.Flow);
    void SwimTime(CanticleTime m)
    {
        int d=m.Flow;
        if(m.Age<m.Q(5)){Move(P+X(-d*354,-108),20,.192f);return;}
        if(m.Age==m.Q(5)){
            cantorFrom=C;
            Vector2 vector=(CanticleLead(21)-C+X(-23*d,58))*2;
            float distance=vector.Length();
            Trace(C+vector.SafeNormalize(X(d,0))*Math.Clamp(distance,493,854));
        }
        if(m.Outbound||m.Homebound&&!CanticleAnswered){
            int sample=m.Outbound?m.Age-m.Climax+1:m.Swim-(m.Age-m.Replay+1);
            Vector2 next=CanticleArc(m).Step(sample,m.Swim);
            if(sample==1&&m.Outbound||m.Homebound&&sample==m.Swim-1){
                Rush(next,(next-C).Length()/Speed(1f));
            }else Run();
            NPC.velocity=next-C;
        }else if(m.Age<m.Replay+m.Swim)NPC.velocity=Vector2.Zero;
        else Coast(.69f);
        if(!Authority)return;
        // The sand moults from the predicted body samples, but does not
        // start until after the stillness test. It is not a second dash.
        for(int k=0;k<4;k++){
            if(m.Age!=m.Q(16+k))continue;
            Vector2 p=CanticleArc(m).At((k+1)*.20f);
            for(int s=-1;s<=1;s+=2){
                int count=Awake||Expert?2:1;
                for(int j=1;j<=count;j++){
                    var axis=new Vector2(.21f*d,s).SafeNormalize(Vector2.UnitY);
                    int fire=m.Q(23)+k*4+(s>0?0:4)+3*(j-1);
                    WriteStroke(m,Quill,fire,69,s,k,j*(k%2==0?1:-1),count,p,axis,27);
                }
            }
        }
    }
    void RayPhrase(CanticleTime m)
    {
        int a=m.Age,d=m.Flow;
        if(m.Act==1){SwimTime(m);return;}
        float f=Tau*a/m.Rest;
        if(m.Hush)Coast(.57f);
        else Move(P+(m.Act switch{
            0=>X(d*260*Cos(f),-201-43*Sin(f)),
            2=>X(-d*193*Sin(f),-185+49*Cos(f*2)),
            _=>X(d*298*Cos(f*.74f),-185+42*Cos(f))}),17.3f,.142f);
        if(!Authority)return;
        int extra=(Phase==2?1:0)+(Expert?1:0);
        if(m.Act==0){
            for(int row=0;row<4;row++){
                int q=row==3?24:8+row*4;
                if(a!=m.Q(q-5))continue;
                var at=CanticleLead(12);
                int n=5+extra,hand=row%2==0?d:-d;
                for(int k=-n;k<=n;k++){
                    if(k==0||k==hand||m.Part==0&&k==-hand)continue;
                    int fire=m.Q(q)+Math.Max(0,Math.Abs(k)-2)+(k*hand<0?3:0);
                    WriteStroke(m,Sand,fire,row==3?84:106,hand,row,k,n,at,advance:29);
                }
            }
        }else if(m.Act==2){
            for(int k=0;k<4;k++){
                if(a==m.Q(2+k*2))SavePrint(k,P);
            }
            if(a!=m.Q(8))return;
            int count=5+extra,used=HeardPrints();
            for(int slot=3;slot>=0;slot--){
                if((used&(1<<slot))==0)continue;
                var point=PriorPrint(slot);
                var axis=PrintAxis(slot);
                int row=3-slot,hand=row%2==0?d:-d;
                for(int k=-count;k<=count;k++){
                    if(k==hand||k==hand*2&&!Expert)continue;
                    int fire=m.Q(12+row*4)+Math.Abs(k);
                    WriteStroke(m,Footprint,fire,64,hand,row,k,count,point,axis,27);
                }
            }
        }else{
            for(int row=0;row<2;row++){
                int q=row==0?8:13;
                if(a!=m.Q(q-5))continue;
                int n=4+extra,hand=row==0?d:-d;
                var point=CanticleLead(10)+X(hand*(row==0?91:117),row==0?-34:37);
                for(int k=-n;k<=n;k++){
                    if(k==0||k==hand&&(!Expert||row==0))continue;
                    int fire=m.Q(q)+n-Math.Abs(k)+(k*hand>0?0:4);
                    // The final movement can have fewer than 56 ticks left
                    // on the second pass. Use that shorter length for BOTH.
                    int life=Math.Min(56,m.Rest-(fire+60)-1);
                    WriteStroke(m,Absent,fire,life,hand,row,k,n,point,advance:28);
                    WriteStroke(m,Absent,fire+60,life,hand,row+2,k,n,point,advance:34);
                }
            }
            if(a!=m.Q(19))return;
            var root=CanticleLead(6);
            for(int k=-5-extra;k<=5+extra;k++){
                if(k==0||k==d)continue;
                WriteStroke(m,Sand,m.Q(24)+Math.Abs(k)-1,84,d,4,k,5+extra,root,advance:27);
            }
        }
    }
}

