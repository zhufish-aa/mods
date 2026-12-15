using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
namespace Aftertides;

public abstract partial class TideLord
{
    Vector2 highLead;
    internal static bool HighBar(int id,int tick,int phase,bool expert)
        =>tick>0&&HighTime.Read(id,phase,tick).Heavy;
    internal static bool HighDoor(int id,int tick,int phase)
    {
        if(tick<=0)return false;
        var m=HighTime.Read(id,phase,tick);
        // Gate and its possible master bend cannot own the next B reply.
        // Masters answer after the duet instead, allowing 229 active ticks.
        if(Main.masterMode)
            return m.Act is 1 or 3&&m.Age==m.Coda-47;
        return m.Act switch { 0=>m.Age==m.Coda-100, 2=>m.Age==m.Coda-41, _=>false };
    }

    HighTime HighStart(out HighRun run)
    {
        var m=HighTime.Read(Index,Phase,Tick);
        SetPiece(m.Age,m.Climax,m.Hold,m.Rest,m.Length,m.Act+(m.Late?4:0));
        if(m.Age==0)highLead=P;
        HighListen(m);
        run=HighRun.For(m);
        if(Index==5)HartStep(m,run);
        else if(run.Exists&&m.Age>=run.First&&m.Age<run.End){
            if(m.Age==run.First)
                SetCourse(P+X(Math.Clamp(9*V.X,-79,79),Math.Clamp(4*V.Y,-36,36)),run.From,
                    Math.Max(18,run.Go-run.First-8));
            if(m.Age<run.Go)
                Dock(Mark+run.From,Math.Max(1,run.Go-m.Age-m.Hold));
            else
                Traverse(Mark+run.At(run.Step(m.Age)/(float)run.Count),m.Age==run.Go,run.Sign);
        }else if(m.Hush)Coast(.69f);
        else HighPose(m);
        if(Authority&&!m.Open)UpperTide(m);
        return m;
    }
    void HighPose(HighTime m)
    {
        float u=m.Age/(float)m.Length;
        int s=m.Flow;
        if(m.Open){
            float f=(m.Age-m.Rest)/(float)(m.Length-m.Rest);
            // Return to hand reach: do not accelerate away through open bars.
            float h=Index==9?139:Index==7?161:121;
            Move(P+X((C.X>=P.X?1:-1)*(101+47*Sin(PI*f)),-h+31*Sin(PI*f)),8.9f,.122f);
            return;
        }
        var desired=Index switch {
            5=>X(s*247*Cos(Tau*u),-133-74*Abs(Sin(Tau*u))),
            6=>X(s*255*Cos(Tau*u),-124-128*Sin(Tau*u)),
            7=>X(s*152*Sin(Tau*u),-183-48*Sin(PI*u)),
            8=>X(-s*240*Cos(PI*u),-202-51*Cos(Tau*u)),
            _=>X(s*298*Sin(Tau*u),-193-38*Sin(Tau*u+.36f))
        };
        Move(P+desired,Index==9?10.5f:11.9f,Index==7?.066f:.098f);
    }
    void Soundings(HighTime m,int when,int travel=9)
    {
        if(Authority&&m.Age==when)
            highLead=P+X(Math.Clamp(V.X*travel,-110,110),Math.Clamp(V.Y*4,-42,42));
    }
    void ScoreShot(HighTime m,Vector2 from,Vector2 travel,Figure pattern,int release,int warning,int frames,float weight=1)
    {
        if(!Authority||m.Age!=release-warning)return;
        int span=Math.Min(frames,m.Rest-release-2);
        if(span<20)return;
        H(from,travel*.01f,EchoMode.Lance,HighPitch.Script(warning,span,pattern),weight);
    }

    // 06 • Each branch remembers the exact print of the body, never the
    // player's later location. A second print pair points away from the first.
    protected void RimehartDance()
    {
        var m=HighStart(out var run);
        if(!Authority||m.Open)return;
        int t=m.Age,c=m.Climax,s=m.Flow;
        if(m.Act==0){
            int step=t-run.Go;
            if(step is >=0 and <37&&step%5==0){
                var print=Mark+run.At((step+1)/(float)run.Count)+X(0,68);
                int j=step/5;
                var rise=X((j-3.5f)*28,-(305+52*Cos((j-3.5f)*.91f)));
                ScoreShot(m,print,rise,Figure.Fork,t+36,36,47,.96f);
                if((m.Late||Expert)&&(j&1)==0)
                    ScoreShot(m,print,X(115*s,-267),Figure.Backtine,t+44,44,41);
            }
            // The broad antler peels off the last footprint, not an
            // anonymous radial barrage from the player's screen centre.
            if(step is >=27 and <=33&&(step-27)%2==0){
                int j=(step-27)/2;
                var heel=Mark+run.At((step+1)/(float)run.Count)+X(-24*s,49);
                int tail=Math.Max(33,m.Coda-t-55-2*(33-step));
                ScoreShot(m,heel,X(-s*(422-22*j),-192+87*j),Figure.Fork,t+tail,tail,49);
            }
        }else if(m.Act==1){
            Soundings(m,m.AnswerBy);
            int n=m.Late?7:6;
            for(int j=-n;j<=n;j++){
                int f=j+n;
                int release=c+3*f;
                Vector2 print=highLead+X(s*j*58,148+16*Cos(j*.71f));
                ScoreShot(m,print,X(s*(j*19-23),-389+56*Cos(j*.78f)),Figure.Fork,release,32,48);
                if((f&1)==0&&!((StepReply.Won||j==0)&&Abs(j)<=2)){
                    ScoreShot(m,print,X(s*(-j*35+77),-315),Figure.Backtine,release+11,36,40);
                }
            }
        }else if(m.Act==2){
            // Body only on the way back: never surround the second
            // launch with an overdue ring of first-pass hazards.
            int dt=t-c;
            if(dt is >=0 and <31&&dt%4==0){
                Vector2 point=Mark+run.At((dt+1)/(float)run.Count)+X(-s*35,40);
                ScoreShot(m,point,X(s*(82-6*dt),251),Figure.Backtine,t+30,30,35,.95f);
            }
        }else{
            for(int pass=0;pass<2;pass++){
                int width=Expert?8:m.Late?7:6;
                int start=pass==0?c:m.Coda-49-4*width;
                Soundings(m,start-33,11);
                int door=(pass==0?-1:1)*s;
                for(int j=-width;j<=width;j++){
                    int i=pass==0?j+width:width-j;
                    if(j==door||(!m.Late&&j==door+1))continue;
                    int r=start+i*2;
                    Vector2 from=highLead+X(j*66,pass==0?161:-182);
                    var delta=X(21*Sin(j)+door*11,pass==0?-393:362);
                    ScoreShot(m,from,delta,pass==0?Figure.Fork:Figure.Backtine,r,33,43);
                }
            }
        }
    }

    // 07 • Progressive deposition on an incomplete ellipse. An angular
    // hole is a missing tooth, not an invulnerable bullet drawn in green.
    void GearTrain(HighTime m,int beat,int total,float gap,float angle,int direction,float radius,bool crank)
    {
        int lead=46;
        Soundings(m,beat-lead,crank?0:11);
        for(int j=0;j<total;j++){
            int release=beat+(j-(crank&&StepReply.Won?2:0))*(crank?3:2);
            if(m.Age!=release-lead)continue;
            if(crank&&StepReply.Won&&(j<2||j>=total-2))continue;
            float q=(j+.5f)/total;
            float turn=angle+direction*(gap*.5f+(Tau-gap)*q);
            Vector2 spoke=U(turn)*(radius+18*Cos(3*turn));
            spoke.Y*=.85f;
            // One long short-long lobe intersects the hub, while the two
            // adjacent teeth peel away. A resting centre is not a solution.
            var form=(!crank||!StepReply.Won)&&j%5==(m.Late?2:3)?Figure.Ratchet:direction==1?Figure.Wheel:Figure.Recoil;
            ScoreShot(m,highLead+spoke,spoke,form,release,lead,crank?63:69);
        }
    }
    protected void NautarchDance()
    {
        var m=HighStart(out var run);
        if(!Authority||m.Open)return;
        int c=m.Climax,t=m.Age,s=m.Flow;
        if(m.Act==0){
            float angle=s<0?2.91f:.23f;
            GearTrain(m,c,13,1.28f,angle,s,282,false);
            GearTrain(m,m.Q(30),18,m.Late?.81f:1.03f,angle+s*.93f,-s,326,false);
        }else if(m.Act==1){
            // Last decision before any gear appears. A successful pull
            // takes four physical teeth off the ends of this train.
            GearTrain(m,c,Expert?17:15,.78f,StepReply.Side>0?PI:0,-s,275,true);
        }else if(m.Act==2){
            int dt=t-c;
            if(dt>=1&&dt<42&&dt%3==1){
                Vector2 at=Mark+run.At((dt+1)/(float)run.Count)+X(-32*s,-17);
                float a=-PI*.5f+s*((dt-21)*.065f);
                ScoreShot(m,at,U(a)*347,Figure.Slip,t+37,37,45);
            }
            int lead=m.PulseAt-36;
            Soundings(m,lead);
            for(int i=-4;i<=4;i++){
                if(i==s)continue;
                ScoreShot(m,highLead+X(i*91,147),X(-s*67,-359),Figure.Rack,
                    m.PulseAt+2*(i+4),36,42);
            }
        }else{
            int n=m.Late?9:8;
            for(int bar=0;bar<2;bar++){
                int block=bar==0?c:m.Q(31);
                Soundings(m,block-36);
                for(int i=0;i<2*n+1;i++){
                    int j=bar==0?i-n:n-i;
                    if(j==(bar-1)*s||j==bar*s)continue;
                    int axis=((i+(m.Late?1:0)+bar)&1)==0?1:-1;
                    // Two groups of five with the displaced accent reversing.
                    int seam=m.Late?2:3;
                    int release=block+2*i+(i/5)*3+(i%5>=seam?3:0);
                    var basePoint=highLead+X(j*59,axis*(192+16*Cos(j*.69f)));
                    ScoreShot(m,basePoint,X(s*18,-axis*393),axis<0?Figure.Rack:Figure.Slip,
                        release,36,54);
                }
            }
        }
    }
    // 08 • Pods are real, answerable roots. Their child phrases are born
    // at the parent's final position rather than from a timer on this NPC.
    void Bloom(HighTime m,int start,int side,float spread,int depth,int travel)
    {
        var basePoint=highLead+X(side*spread,135);
        var tip=highLead+X(side*(spread*.69f+22),-depth);
        ScoreShot(m,basePoint,tip-basePoint,side<0?Figure.LeftPod:Figure.RightPod,start,39,travel,1.02f);
    }
    // A living root is the only permission to flower. Re-read the actual
    // endpoint from the server's projectile table after one complete frame,
    // before firing the independently warned children from the boss owner.
    void Mature(HighTime m)
    {
        if(m.Act is not (0 or 3))return;
        foreach(var body in Main.ActiveProjectiles){
            if(body.ModProjectile is not Echo root||!root.PickPod(NPC.whoAmI,out var tip,out int side))continue;
            int leaves=Expert?5:4;
            for(int j=0;j<leaves;j++){
                float a=(j/(float)(leaves-1)-.5f)*2;
                Vector2 d=X(side*(21+244*a),373-68*a*a);
                int wait=29+4*j;
                ScoreShot(m,tip,d,(j&1)==0?Figure.Seed:Figure.CurlSeed,m.Age+wait,wait,51,1.02f);
            }
        }
    }
    // Air roots grow round the exposed side of the canopy. The new branch
    // catches crossing under a crown without closing the central passage.
    // A sprint determines which edge bends in, then the whole edge locks.
    int exposedBank;
    void AerialRoot(HighTime m)
    {
        int cue=m.Coda-112;
        if(m.Age==cue){
            exposedBank=Abs(V.X)>1.5f?Math.Sign(V.X):Math.Sign(P.X-highLead.X);
            if(exposedBank==0)exposedBank=m.Flow;
        }
        Soundings(m,cue,15);
        int n=Expert?5:4;
        for(int j=-n;j<=n;j++){
            int at=cue+3*(n+j);
            if(j==(m.Act==0?-1:1)||(!m.Late&&j==(m.Act==0?-2:2)))continue;
            if(m.Age!=at)continue;
            var inlet=highLead+X(exposedBank*(274-4*j*j),53*j+12*Sin(j));
            var air=X(-exposedBank*(496-6*j*j),17*j);
            ScoreShot(m,inlet,air,exposedBank<0?Figure.Cleft:Figure.Root,at+33,33,49);
        }
    }
    protected void RootOracleDance()
    {
        var m=HighStart(out _);
        if(!Authority||m.Open)return;
        int c=m.Climax,s=m.Flow;
        Mature(m);
        if(m.Act==0){
            Soundings(m,c-39,5);
            Bloom(m,c,s,198,184,46);
            Bloom(m,c+12,-s,238,218,48);
            if(m.Late||Expert)Bloom(m,c+21,s,358,169,44);
            int n=m.Late?6:5;
            for(int i=-n;i<=n;i++){
                // Buds unfold while tapered roots leave a travelling gap.
                if(i==s||i==0)continue;
                int r=c+22+(n+i)*3;
                var a=highLead+X(i*65,145+17*Sin(i));
                ScoreShot(m,a,X(i*11,-311+32*Sin(i)),i<0?Figure.Root:Figure.Cleft,r,36,45);
            }
        }else if(m.Act==1){
            // Plant the scar at the chosen bed, not wherever the player
            // happens to be running when the second bank opens.
            int chosen=StepReply.Answer;
            highLead=StepReply.Origin;
            int n=m.Late?8:7;
            for(int j=-n;j<=n;j++){
                bool cut=chosen!=0&&j*chosen is >=0 and <=3;
                if(cut)continue;
                int index=j+n;
                var a=highLead+X(j*62,149+15*Cos(j*.84f));
                int release=c+index*3;
                ScoreShot(m,a,X(s*27,-318+47*Cos(j*.87f)),j%2==0?Figure.Root:Figure.Cleft,release,34,45);
                if(index%2!=0&&j!=0){
                    var b=highLead+X(j*62,-181-35*Cos(j*.83f));
                    ScoreShot(m,b,X(-s*41,312),j>0?Figure.Seed:Figure.CurlSeed,
                        release+42,38,53,.96f);
                }
            }
        }else if(m.Act==2){
            for(int h=0;h<3;h++){
                int a=c+h*(m.Late?51:62);
                int side=(h&1)==0?1:-1;
                Soundings(m,a-35,12);
                int lane=h==1?-s:s;
                // Keep the opening. Rebase only the stagger: a mirrored
                // gap can own row 0, but it must not swallow the downbeat.
                int pickup=h==1?2:!m.Late&&lane==-1?4:0;
                for(int i=-6;i<=6;i++){
                    if(i==lane||(!m.Late&&i==lane+1))continue;
                    int release=a+2*Math.Abs(i)+((i+h)&1)*6-pickup;
                    var root=highLead+X(i*73,-side*(195+36*Cos(i*.78f)));
                    var delta=X(64*side-9*i-15*lane,side*(431+43*Sin(i*.6f)));
                    ScoreShot(m,root,delta,side==1?Figure.Cleft:Figure.Root,release,35,58);
                }
            }
        }else{
            Soundings(m,c-39,4);
            // Last possible mature child: C + 24 + 41 + 45 + 49 + 1
            // < S in both movements, including expert's fifth leaf.
            Bloom(m,c,-s,303,197,46);
            Bloom(m,c+8,s,284,173,45);
            Bloom(m,c+15,s,108,219,44);
            Bloom(m,c+24,-s,127,162,41);
            int late=m.Q(22);
            Soundings(m,late-34,9);
            for(int i=-5;i<=5;i++){
                if(i==0||i==-s)continue;
                var b=highLead+X(i*72,173);
                ScoreShot(m,b,X(i*27,-320),i<0?Figure.Root:Figure.Cleft,late+2*(5+i),34,43);
            }
        }
        if(m.Act is 0 or 3)AerialRoot(m);
    }

    // 09 • The opening between sickles is part of the composition. Their
    // projected shadow travels on the old floor; no unannounced homing at exit.
    void WingBank(HighTime m,int start,int side,int n,int hole,int h,bool reflected,bool hushed)
    {
        const int warning=33;
        int cue=start-warning;
        if(m.Age<cue||m.Age>cue+4*n)return;
        if(hushed&&StepReply.Won)highLead=StepReply.Foot;
        else Soundings(m,cue,6);
        // Mid-flight the curl has carried the feather through 88 pixels,
        // and each row has already traversed half its vertical glide.
        // Leave a saddle in the *swept* rows, not in the launch positions.
        float heart=hole+(m.Late?0:.5f);
        float drift=reflected?19:11;
        float lift=hushed?-55*m.Flow:-88*m.Flow-heart*(h-.5f*drift);
        for(int i=-n;i<=n;i++){
            int ordinal=i+n;
            if(i==hole||(!m.Late&&i==hole+1))continue;
            if(hushed&&StepReply.Won&&Abs(i)<=2)continue;
            float v=i/(float)n;
            float flare=0;
            if(!hushed&&m.Late&&Abs(i-hole)<4)
                flare=Math.Sign(i-hole)*(4-Abs(i-hole))*(8f/3);
            var tip=highLead+X(-side*(315-47*v*v),i*h+lift+flare);
            var glide=X(side*(628-79*v*v),-i*drift);
            int t=start+ordinal*2;
            ScoreShot(m,tip,glide,reflected?Figure.WestWing:Figure.EastWing,t,warning,56);
        }
    }
    protected void SunScarabDance()
    {
        var m=HighStart(out var run);
        if(!Authority||m.Open)return;
        int c=m.Climax,s=m.Flow;
        if(m.Act==0){
            // The first rim leaves a central saddle. A moving player can
            // cut inward between the second crescent and the old dive.
            int opening=s<0?1:-2;
            int shade=s<0?3:-1;
            WingBank(m,c,s,5,opening,55,false,false);
            WingBank(m,c+32,-s,m.Late?6:5,shade,54,true,false);
        }else if(m.Act==1){
            int outer=2*s-(!m.Late&&s>0?1:0);
            WingBank(m,c,-s,6,outer,53,true,true);
            // Settle both claws on the original sounding. A new sounding
            // here would re-aim the last three feathers of the first claw.
            int start=c+20;
            for(int j=-4;j<=4;j++){
                if(j==s||StepReply.Won&&Abs(j)<=2)continue;
                Vector2 a=highLead+X(j*81,-209-52*Cos(j*.63f));
                ScoreShot(m,a,X(39*s,409),j>0?Figure.Corona:Figure.Flare,
                    start+(j+4)*2,35,49);
            }
        }else if(m.Act==2){
            int d=m.Age-c;
            if(d is >=0 and <33&&d%3==0){
                int j=d/3;
                var node=Mark+run.At((d+1)/(float)run.Count);
                int side=(j&1)==0?-1:1;
                ScoreShot(m,node,X(side*349,(5-j)*38),
                    side<0?Figure.Corona:Figure.Flare,m.Age+33,33,45);
            }
        }else{
            // Two eccentric fans curl inwards but never close the slot.
            int n=Expert?9:m.Late?8:7;
            for(int k=0;k<2;k++){
                int a=k==0?c:c+51;
                int side=k==0?s:-s;
                Soundings(m,a-39,11);
                for(int j=-n;j<=n;j++){
                    if(j==side||j==0)continue;
                    float phi=-PI*.5f+side*j*1.32f/n;
                    var anchor=highLead+U(phi)*(317+41*Sin(2*phi));
                    if(k==1)anchor.Y=2*highLead.Y-anchor.Y;
                    var d=highLead-anchor;
                    ScoreShot(m,anchor,d*1.63f+X(0,32*side),
                        j<0?Figure.Corona:Figure.Flare,a+2*(n+j),39,63);
                }
            }
        }
    }

    // 10 • Streets are enumerated in world order. The second opening is
    // always to the right of the first, independent of which way she dives.
    void Aqueduct(HighTime m,int first,int gate,int layer,int spacing,int n,bool wide)
    {
        const int lead=40;
        for(int i=-n;i<=n;i++){
            if(i==gate||i==gate+1||wide&&(i==gate-1||i==gate+2))continue;
            int lag=layer==0?2*(n+i):2*(n-i)+5;
            float q=i/(float)n;
            float y=layer==0?-257+79*q*q:-200+49*q*q;
            var from=highLead+X(i*spacing,y);
            var travel=X((layer==0?13:-15)+5*Sin(i),424-59*q*q);
            ScoreShot(m,from,travel,layer==0?Figure.Rain:Figure.Foam,
                first+lag,lead,layer==0?55:50);
        }
    }
    protected void SkywhaleDance()
    {
        var m=HighStart(out var run);
        if(!Authority||m.Open)return;
        int c=m.Climax,s=m.Flow;
        if(m.Act==0){
            int a=m.Q(24);
            Soundings(m,a-40,8);
            Aqueduct(m,a,-1,0,71,8,false);
            Aqueduct(m,a+32,0,1,71,m.Late||Expert?7:5,!m.Late&&!Expert);
            // Breaching fin throws the old waterline away from its path.
            int d=m.Age-c;
            if(d is >4 and <47&&d%5==0){
                var keel=Mark+run.At((d+1)/(float)run.Count)+X(-66*s,47);
                ScoreShot(m,keel,X(-s*139,258),Figure.Wake,m.Age+34,34,47);
            }
        }else if(m.Act==1){
            // Pin the street to where the player actually ran through
            // the arches, then move the safe door one street, not one screen.
            highLead=StepReply.Origin+X(StepReply.Side*118,0);
            bool open=StepReply.Won;
            int span=Expert?10:9;
            Aqueduct(m,c,-1,0,59,span,open);
            Aqueduct(m,c+62,0,1,59,span,open);
        }else if(m.Act==2){
            int d=m.Age-c;
            if(d is >=0 and <49&&d%4==0){
                Vector2 lip=Mark+run.At((d+1)/(float)run.Count)+X(-55*s,41);
                int side=d%8==0?1:-1;
                ScoreShot(m,lip,X(s*((d-24)*9),side*274),Figure.Wake,m.Age+37,37,48);
            }
            int a=m.PulseAt;
            Soundings(m,a-39);
            for(int i=-6;i<=6;i++){
                if(i==0||i==-1)continue;
                var basePoint=highLead+X(i*84,178+24*Cos(i*.62f));
                ScoreShot(m,basePoint,X((i-1)*17,-329),Figure.Foam,a+2*Math.Abs(i),39,49);
            }
        }else{
            int n=m.Late?10:9;
            Soundings(m,c-40,11);
            Aqueduct(m,c,-2,0,59,n,false);
            Aqueduct(m,c+56,-1,1,59,n-1,false);
            Aqueduct(m,c+124,0,0,59,n,false);
        }
    }
}
