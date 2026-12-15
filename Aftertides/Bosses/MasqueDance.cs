using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
namespace Aftertides;

public abstract partial class TideLord
{
    internal static bool MasqueDoor(int id,int tick,int phase)
    {
        if(tick<=0)return false;
        var m=MasqueTime.At(id,phase,tick);
        // The optional expert counterphrase gets the next act to itself.
        return m.Act==2&&m.Age==m.Q(6);
    }
    internal static bool MasqueBar(int id,int tick,int phase)
    {
        if(tick<=0)return false;
        var m=MasqueTime.At(id,phase,tick);
        return m.Age==m.Climax||m.Age==m.Return||id==14&&m.Act==2&&m.Phase==2&&m.Age==m.Q(40);
    }
    partial void Masque()
    {
        var m=MasqueTime.At(Index,Phase,Tick);
        SetPiece(m.Age,m.Climax,m.Hold,m.Rest,m.Length,m.Act+(m.Part&4));
        ListenMasque(m);
        var rush=MasqueRun.Read(m);
        if(rush.Preparing(m.Age)){
            if(m.Age==rush.Call){
                Vector2 advance=X(Math.Clamp(V.X*11,-98,98),Math.Clamp(V.Y*6,-57,57));
                SetCourse(P+advance,rush.From,Math.Max(17,rush.Release-rush.Call-m.Hold+2));
            }
            Dock(Mark+rush.From,Math.Max(1,rush.Release-m.Age-m.Hold));
        }
        else if(rush.Charging(m.Age))
            Traverse(Mark+rush.At(m.Age-rush.Release+1),m.Age==rush.Release,rush.Side);
        else if(m.Hush)Coast(.61f);
        else MasqueBow(m);
        if(!Authority||m.Age>=m.Rest)return;
        SingGallery(m);
        switch(Index){
            case 13:OrganScore(m,rush);break;
            case 14:WaltzScore(m);break;
            case 15:RainScore(m,rush);break;
        }
    }
    void MasqueBow(MasqueTime m)
    {
        float u=m.Age/(float)m.Length;
        int s=m.Flow;
        if(m.Age>=m.Rest){
            float v=(m.Age-m.Rest)/(float)(m.Length-m.Rest);
            float arm=C.X<P.X?-1:1;
            var bow=Index switch{
                13=>X(arm*(91+19*Sin(PI*v)),-134+42*Sin(PI*v)),
                14=>X(arm*(116+28*Cos(PI*v)),-89+26*Sin(PI*v)),
                _=>X(arm*(106-24*Sin(PI*v)),-102+26*Cos(PI*v))
            };
            Move(P+bow,12,.19f);
            return;
        }
        float a=Tau*u;
        var seat=Index switch{
            13=>X(s*(203*Sin(a)+38*Sin(3*a)),-206-29*Cos(2*a)),
            14=>X(s*(249*Cos(a)-41*Sin(2*a)),-116-88*Sin(a)-43*Cos(2*a)),
            _=>X(s*169*Sin(a+.87f),-129-106*Cos(a)-23*Sin(2*a))
        };
        Move(P+seat,Index==14?14:12,Index==15?.086f:.128f);
    }

    // These host-only staging points are *not* presentation state. Once a
    // threat exists, its world position and forecast live on its own Echo.
    Vector2 firstRoom,secondRoom,lastRoom,pedal,counterPedal;
    Vector2 Reading(int lead=10)
        =>P+X(Math.Clamp(V.X*lead,-104,104),Math.Clamp(V.Y*4,-49,49));
    void Inlay(MasqueTime m,Vector2 at,Vector2 delta,Stitch line,int start,int warn,int length,float force=1)
    {
        if(m.Age!=start-warn)return;
        int span=Math.Min(length,m.Rest-start-3);
        if(span<22)return;
        H(at,delta*.01f,EchoMode.Lance,MasquePitch.Script(warn,span,line),force);
    }

    bool stopTaken;
    internal static bool TouchingStop(Player p,Vector2 seat)
    {
        if(p is not {active:true,dead:false,ghost:false})return false;
        var gap=p.Center-seat;
        return Abs(gap.X)<=39&&Abs(gap.Y)<=126;
    }
    // Neither a visual prediction nor a client score changes the second
    // manual. Anyone actually in the low pipe's gap can carry the rest.
    void PlayRegister(MasqueTime m)
    {
        int t=m.Age,c=m.Climax,r=m.Return,s=m.Flow;
        float pitch=Expert?66:73;
        if(t==c-45){
            firstRoom=Reading(9);
            stopTaken=false;
            Mark=firstRoom+X(pitch*s,0);
            NPC.netUpdate=true;
        }
        if(!stopTaken&&t>=c-m.Q(1)&&t<=r-45){
            foreach(var listener in Main.player){
                if(!TouchingStop(listener,Mark))continue;
                stopTaken=true;
                break;
            }
        }
        if(t==r-45){
            var delta=Reading(6)-firstRoom;
            secondRoom=firstRoom+X((stopTaken?s:-s)*pitch,Math.Clamp(delta.Y,-108,108));
            // This is now the physical centre of the second gap. Even a
            // late arrival only needs the standard synchronised world mark.
            Mark=secondRoom;
            NPC.netUpdate=true;
        }
        if(t<r-45)return;
        // Two then three black keys in each octave. The held rest takes
        // the inside voice away. Between 66 px voices even the longest
        // hook remains well outside the central player-sized corridor.
        for(int i=0;i<5;i++){
            float key=i switch{0=>-2.5f,1=>-1.5f,2=>1.5f,3=>2.5f,_=>3.5f};
            if(stopTaken&&Abs(key)<2)continue;
            int start=r+m.Q(i<2?i:i+1);
            if(t!=start-39)continue;
            var stem=secondRoom+X(key*s*pitch,-164+13*Cos(i));
            Inlay(m,stem,X((i-2)*4*s,361-20*Cos(i*.72f)),Stitch.Reed,start,39,66,.94f);
        }
    }

    // The first rank is a one-way rippling keyboard, the answer inverts
    // it. In the stretto the two sides alternate. The axis tilts AWAY
    // from the aperture and always crosses its written interval at foot
    // height. The next slot is disclosed before the previous pipe expires.
    void PipeRank(MasqueTime m,bool echo,bool tilted)
    {
        int t=m.Age,first=echo?m.Return:m.Climax;
        if(tilted&&t==first-45){
            if(!echo)firstRoom=Reading(9);
            else{
                // Adjacent aperture, not an abrupt snap to a new target.
                var shift=Reading(6)-firstRoom;
                secondRoom=firstRoom+X(Math.Clamp(shift.X,-52,52),Math.Clamp(shift.Y,-108,108));
            }
        }
        int s=m.Flow*(echo?-1:1),w=Expert?10:9;
        int duration=echo?m.Coda-first-40:tilted?m.Q(6):m.Q(5);
        int gap=echo?0:m.Flow;
        float spacing=tilted?79:Expert?66:73;
        for(int i=0;i<=2*w;i++){
            int start=first+(int)Math.Round(i*duration/(2f*w));
            if(t!=start-45)continue;
            int key=tilted?(i==2*w?0:(w-i/2)*(i%2==0?-1:1)*s):(i-w)*s;
            // Keep the first active clock truthful even if the end
            // voice would otherwise be the central rest.
            if(tilted&&echo){
                if(i==2*w)key=s;
                else if(key==s)key=0;
            }
            if(key==gap)continue;
            if(!tilted){
                if(!echo&&m.Phase==0&&key==gap+m.Flow)continue;
                if(echo&&stopTaken&&key==m.Flow)continue;
            }
            float h=558+29*Cos(.89f*key)+18*Sin(.51f*key)+(echo?17:0);
            float tilt=tilted?s*(.22f+.041f*m.Phase)+Math.Sign(key-gap)*.068f:0;
            Vector2 foot=(echo?secondRoom:firstRoom)+X(key*spacing,0);
            Vector2 direction=X(tilt,1);
            Beam(foot-direction*h,direction.ToRotation());
        }
    }
    void OrganScore(MasqueTime m,MasqueRun run)
    {
        int s=m.Flow,t=m.Age,c=m.Climax,r=m.Return;
        if(m.Act is 0 or 3){
            if(m.Act==0)PlayRegister(m);
            PipeRank(m,false,m.Act==3);
            PipeRank(m,true,m.Act==3);
            if(m.Act==3){
                // Two answered pedals pass through the OLD gap while the
                // *next* aperture is already visible. The initial step is
                // high, the answer settles down again. An entire note is
                // absent, not just a narrower lane between large hitboxes.
                for(int pass=0;pass<2;pass++){
                    int beat=pass==0?m.Q(15):r+m.Q(2);
                    int warn=pass==0?39:36;
                    int side=pass==0?s:-s;
                    if(t==beat-warn){
                        if(pass==0)pedal=Reading(13);
                        else{
                            var d=Reading(11)-pedal;
                            counterPedal=pedal+X(Math.Clamp(d.X,-161,161),Math.Clamp(d.Y,-58,58));
                        }
                    }
                    int h=Expert?4:3;
                    for(int q=0;q<=2*h;q++){
                        int j=pass==0?q-h:h-q;
                        int slot=pass==0?-1:0;
                        if(j==slot||m.Phase==0&&j==slot-1)continue;
                        int go=beat+q*2+(q/3)*2;
                        if(t!=go-warn)continue;
                        var pos=pass==0?pedal:counterPedal;
                        float a=side*(316+32*Sin(.82f*j));
                        float depth=Expert?54:65;
                        var from=pos+X(-a,j*depth+(pass==0?17:-24));
                        var drift=X(a*2+side*27,pass==0?6-j*5:-8+j*7);
                        Inlay(m,from,drift,pass==0?Stitch.Undertone:Stitch.AnswerPipe,go,warn,70,.92f);
                    }
                }
            }
            return;
        }
        if(m.Act==1){
            if(t==m.Seal)firstRoom=Reading(12);
            if(t==r-35)secondRoom=Reading(6);
            int w=m.Phase==0?5:6;
            for(int j=-w;j<=w;j++){
                if(j==s)continue;
                int release=c+(j+w)*2;
                Vector2 point=firstRoom+X(j*71,-179-32*Cos(.83f*j));
                Inlay(m,point,X(-j*23+s*76,418+23*Sin(j)),Stitch.Reed,release,37,56);
            }
            for(int i=-4;i<=4;i++){
                if(i is >=-1 and <=1&&SoloCard.Won(Index))continue;
                int go=r+Math.Abs(i)*4;
                var from=secondRoom+X(i*88-s*34,182-Math.Abs(i)*18);
                Inlay(m,from,X(s*87-i*28,-364),Stitch.Heel,go,35,74);
            }
            return;
        }
        int dt=t-c;
        if(dt is >=0 and <=44&&dt%4==0){
            int i=dt/4;
            // The reed is printed under the actual wrist. The second
            // reply leaves the old cut, never the player's current tile.
            var wrist=Mark+run.At(dt+1)+X(-29*s,37);
            int sign=i<6?-1:1;
            Inlay(m,wrist,X(-s*141,sign*(290+39*Cos(i))),Stitch.Wrist,t+36,36,52);
            if(Expert||m.Phase!=0)
                Inlay(m,wrist,X(-s*199,sign*219),Stitch.Treble,t+46,46,49);
        }
        int n=m.Phase==2?6:5;
        if(t==r-38)lastRoom=Reading();
        for(int i=-n;i<=n;i++){
            if(i==-s)continue;
            var boot=lastRoom+X(87*i,172+19*Sin(i));
            Inlay(m,boot,X(-s*85-i*23,-377),Stitch.Treble,r+(i+n)*2,38,79);
        }
    }
}
