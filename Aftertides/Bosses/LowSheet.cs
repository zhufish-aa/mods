using System;
using Microsoft.Xna.Framework;
using static System.MathF;
namespace Aftertides;

// A sheet is a caption for one existing Lance. No aiming, random seed,
// replicated timer or combat state hides in the renderer. The low six bits
// of a 1/8192 tick are free: tags 1..31 still round to precisely the same
// 1/128 lifetime code that was already in the first five songs.
internal enum Broadside : byte
{
    Native,Updraft,Downwash,SicklePort,SickleStarboard,TailPort,TailStarboard,
    BellCrown,BellHollow,BellFoam,BellPearl,
    BannerHigh,BannerLow,KnottedRise,KnottedFall,
    RakuEast,RakuWest,SpallHigh,SpallLow,
    ChimneyWest,ChimneyEast,PlumeTop,PlumeBase,FaultFore,FaultAft
}

internal readonly record struct LowSheet(Vector2 Root,Vector2 Tip,int Length,int Lead,Broadside Hand)
{
    internal Vector2 Bearing=>(Tip-Root)*.01f;
    internal float Clock=>Lead+Length/128f+(int)Hand/8192f;
    internal static Broadside Read(float trait)=>(Broadside)((int)Round(trait*8192f)&63);
    internal static Vector2 Move(Vector2 root,Vector2 distance,float u,Broadside hand)
    {
        float t=u-.016f*Sin(Tau*u);
        float crown=Sin(PI*t);
        var p=root+distance*t;
        switch(hand){
            case Broadside.ChimneyWest:
            case Broadside.ChimneyEast:{
                float sign=hand==Broadside.ChimneyWest?-1:1;
                // The ridge accelerates through a throat two fifths of the
                // way out of the vent. The crown peels over on its own lip.
                float s=Sin(PI*u);
                float climb=u+.077f*s;
                p=root+distance*climb;
                p.X+=sign*s*(177-231*u+24*Cos(Tau*u));
                break;
            }
            case Broadside.PlumeTop:
            case Broadside.PlumeBase:{
                float sign=hand==Broadside.PlumeTop?-1:1;
                // A dense rolling lobe followed by a thinner hot curl.
                float crest=Sin(Tau*t+.46f);
                float ember=Sin(2*Tau*t+.13f);
                p.Y+=sign*crown*(118+111*crest-35*ember);
                break;
            }
            case Broadside.FaultFore:
            case Broadside.FaultAft:{
                float sign=hand==Broadside.FaultFore?-1:1;
                // Offset figure-eights break once past the other spine.
                p.X+=sign*crown*(179*Cos(PI*t)-56*Sin(2*Tau*t));
                p.Y+=sign*crown*(31-64*t);
                break;
            }
            case Broadside.BannerHigh:
            case Broadside.BannerLow:{
                float swing=.68f*u+.16f*(1-Cos(PI*u));
                float s=Sin(PI*u);
                float sign=hand==Broadside.BannerHigh?-1:1;
                // One long sleeve from the cuff to the trailing end,
                // much deeper at its middle than the bank's first gust.
                float h=Abs(distance.Y)<88?163:219;
                p=root+distance*swing;
                p.Y+=sign*s*(h+27*Cos(PI*u));
                break;
            }
            case Broadside.KnottedRise:
            case Broadside.KnottedFall:{
                float sign=hand==Broadside.KnottedRise?-1:1;
                // A twisted neck. Each tassel swings twice on the way to
                // the lip. The high knot is a hanging wick, not a sine rain.
                float fold=Sin(Tau*t-.29f);
                p.X+=sign*crown*(63*fold+55*Cos(PI*t));
                p.Y-=crown*42;
                break;
            }
            case Broadside.RakuEast:
            case Broadside.RakuWest:{
                float turn=hand==Broadside.RakuEast?1:-1;
                // The frame of the fan opens from one hinge. Each leaf
                // follows a shoulder before breaking off into the next.
                p.X+=turn*crown*(116-54*t);
                p.Y+=crown*(12*Sin(Tau*2*t)-19);
                break;
            }
            case Broadside.SpallHigh:
            case Broadside.SpallLow:{
                float sign=hand==Broadside.SpallHigh?1:-1;
                // A hairline wanders once, splits then rejoins along the
                // other bevel; the silhouette is neither a sinus nor a ray.
                p.Y+=sign*crown*(63*Cos(PI*t)-47*Abs(Sin(Tau*t))+.28f*distance.Y);
                break;
            }
            case Broadside.BellCrown:
            case Broadside.BellHollow:{
                // Two different pressures in one water column: crests
                // overtake the heavier, delayed trough on the far bank.
                bool high=hand==Broadside.BellCrown;
                float rip=Sin(PI*t*3+.43f);
                p.Y+=(high?-1:1)*crown*((high?162:126)+31*rip);
                break;
            }
            case Broadside.BellFoam:
            case Broadside.BellPearl:{
                float turn=hand==Broadside.BellFoam?-1:1;
                p.X+=turn*crown*(91+37*Sin(PI*3.37f*t-.62f));
                p.Y+=Math.Sign(distance.Y)*43*crown;
                break;
            }
            case Broadside.Updraft:
            case Broadside.Downwash:{
                float vane=hand==Broadside.Updraft?-1:1;
                // The interior quill stays open, the outer one folds into
                // the cut of the other bank; a split nib at the far edge.
                float bow=Abs(distance.Y)<100?48:79;
                p.Y+=vane*crown*(bow+16*Sin(Tau*t));
                break;
            }
            case Broadside.SicklePort:
            case Broadside.SickleStarboard:{
                float arm=hand==Broadside.SicklePort?-1:1;
                p.X+=arm*crown*(54+31*Cos(PI*t));
                p.Y+=Math.Sign(distance.Y)*24*crown*Sin(Tau*t);
                break;
            }
            case Broadside.TailPort:
            case Broadside.TailStarboard:{
                float arm=hand==Broadside.TailPort?-1:1;
                p.X+=arm*crown*(136-246*t);
                p.Y+=Math.Sign(distance.Y)*29*crown*(2*t-1);
                break;
            }
        }
        return p;
    }
}

// Fans are cut from one world-space plate per attack, not one recalculated
// per barb. Direction and arrival are paired: the underside opens before
// the return sweep. No new target lock once the plate has been put down.
internal readonly record struct SwallowBook(int Tick,int Phase,bool Expert)
{
    internal int T=>Tick%536;
    int Cycle=>Tick/536+Phase;
    static Broadside Wind(int s)=>s<0?Broadside.Updraft:Broadside.Downwash;
    static Broadside Curl(int s)=>s<0?Broadside.SicklePort:Broadside.SickleStarboard;
    static Broadside Fork(int s)=>s<0?Broadside.TailPort:Broadside.TailStarboard;
    internal int Write(Span<LowSheet> page,Vector2 home)
    {
        int pos=T;
        int part=pos switch{
            17=>0,56=>1,97=>2,137=>3,
            172=>4,208=>5,247=>6,279=>7,
            309=>8,344=>9,378=>10,409=>11,
            438=>12,462=>13,494=>14,519=>15,_=>-1
        };
        if(part<0)return 0;
        int sign=((Cycle+part)&1)==0?1:-1;
        int n=0;
        bool deep=Phase!=0;
        int tiers=3+(deep?1:0);
        int cue=deep?22:25;
        int beat=deep?3:4;
        Vector2 Pin(float x,float y)=>home+new Vector2(sign*x,y);
        if(part<4||part==8&&deep||part==13){
            // Reverse swallowtails. Both sides carry an inner and an
            // outer feather; the left and right tips pass on different
            // ticks, so the chevron opens into a long moving diamond.
            for(int bank=-1;bank<=1;bank+=2)
                for(int axis=-1;axis<=1;axis+=2)
                    for(int j=0;j<tiers;j++){
                        float fan=j/(float)(tiers-1);
                        float outY=107+211*fan;
                        float inY=90+178*fan;
                        bool swept=axis*bank<0;
                        float near=swept?inY:outY;
                        float far=swept?outY:inY;
                        float curl=j==0?1:-1;
                        int side=axis*(int)curl;
                        int windup=cue+j*beat+(bank>0?6:0)+(axis>0?3:0);
                        float shoulder=bank*(647+22*fan);
                        // Start and end beyond opposite wings. No terminal
                        // acceleration towards a player under the crossing.
                        var a=Pin(shoulder,axis*near);
                        var b=Pin(-bank*(688-37*fan),axis*far);
                        int length=(deep?80:88)-2*j+(swept?2:0);
                        page[n++]=new(a,b,length,windup,Wind(side));
                    }
        }else if(part<8||part==14){
            // A cupped second wing, labelled from the bottom to the top.
            // The undercurrent turns first. The high hand follows, never
            // matching the lifted body on a successful Windward response.
            for(int bank=-1;bank<=1;bank+=2)
                for(int j=0;j<tiers+1;j++){
                    float f=j/(float)tiers;
                    int lift=((j+part)&1)==0?1:-1;
                    int side=bank*lift;
                    var a=Pin(bank*(587-468*f),side*388);
                    var b=Pin(bank*(189+430*f),-side*391);
                    int windup=cue+(side<0?6:0)+j*beat+(bank<0?2:0);
                    page[n++]=new(a,b,(deep?62:68)+j,windup,Curl(sign*bank*(j%2==0?1:-1)));
                }
            // The concave arms run the full width underneath the bowl.
            for(int i=-1;i<=1;i+=2)
                for(int k=-1;k<=1;k+=2){
                    var a=Pin(668*i,k*328);
                    var b=Pin(-657*i,k*148);
                    page[n++]=new(a,b,deep?81:90,cue+(i<0?4:0)+(k>0?10:0),Wind(-k));
                }
        }else{
            // Long origami leaves. Unlike the first wings they are cut
            // from alternate corners. One short edge, one long edge. The
            // mirrors thread through each other, exchanging the free side.
            for(int bank=-1;bank<=1;bank+=2)
                for(int j=0;j<tiers+2;j++){
                    float f=j/(float)(tiers+1);
                    int side=((j+part)&1)==0?bank:-bank;
                    float offset=(part&1)==0?17:-31;
                    var a=Pin(bank*(647-540*f),side*(274+87*f));
                    var b=Pin(bank*(88+576*f)+offset,-side*(370-65*f));
                    int windup=cue+(bank>0?5:0)+j*beat;
                    page[n++]=new(a,b,(deep?53:61)+j,windup,Fork(bank*sign));
                }
            // The tips scissor through the two outer arcs, not just
            // inside a little circle at the launch point as before.
            for(int j=-1;j<=1;j+=2){
                page[n++]=new(Pin(688*j,147*j),Pin(-692*j,286*j),
                    deep?81:90,cue+10+j*3,Wind(-j));
                page[n++]=new(Pin(702*j,-277*j),Pin(-686*j,-185*j),
                    deep?81:90,cue+15+j*3,Wind(-j));
            }
        }
        if(Expert){
            for(int k=-1;k<=1;k+=2){
                float h=(part&1)==0?-138:162;
                page[n++]=new(Pin(678*k,h),Pin(-677*k,h+32*k),
                    deep?78:84,cue+8+3*k,Wind(h<0?1:-1));
            }
        }
        return n;
    }
}

// A low tide and an undertow. Separated banks do not share a start time;
// both travel on past the player's camera even in the first encounter.
internal readonly record struct BreakerBook(int Tick,int Phase,bool Expert)
{
    internal int Write(Span<LowSheet> page,Vector2 home)
    {
        int t=Tick%462;
        int verse=t switch{
            1=>0,41=>1,72=>2,105=>3,141=>4,177=>5,208=>6,241=>7,
            274=>8,308=>9,341=>10,378=>11,410=>12,439=>13,_=>-1
        };
        if(verse<0)return 0;
        int sign=((Tick/462+Phase+verse)&1)==0?1:-1;
        int n=0,baseTime=Phase==0?25:22;
        int tiers=2+Phase+(Expert?1:0);
        Vector2 Pin(float x,float y)=>home+new Vector2(x*sign,y);
        for(int side=-1;side<=1;side+=2){
            int lead=baseTime+(side<0?5:0);
            int turn=side*sign;
            var cap=Broadside.BellCrown;
            var trough=Broadside.BellHollow;
            var curl=turn<0?Broadside.BellFoam:Broadside.BellPearl;
            var cast=turn>0?Broadside.BellFoam:Broadside.BellPearl;
            // A clapper-shaped pulse. First the lip peels off a bank,
            // then the underside whips up behind it, a beat out of phase.
            if(verse<5||verse>=10){
                for(int k=0;k<tiers;k++){
                    float f=k/(float)(tiers-1);
                    float crest=149*f;
                    float low=140*f;
                    float rise=verse<5?1:(side>0?1.24f:.72f);
                    var a=Pin(side*(664-22*f),-42-crest*rise);
                    var b=Pin(-side*(680+19*f),-53-crest);
                    page[n++]=new(a,b,94-k*3-Phase*5,lead+5*k,cap);
                    a=Pin(-side*667,63+low);
                    b=Pin(side*704,58+low*rise);
                    page[n++]=new(a,b,88-k*3-Phase*4,lead+11+4*k,trough);
                }
                float bank=verse>=10?169:312;
                page[n++]=new(Pin(side*(576+verse%4*14),379),Pin(side*bank,-382),
                    76-Phase*6,lead+10,curl);
                if(verse>=10||Phase>0)page[n++]=new(Pin(side*460,-385),Pin(side*627,370),
                    68-Phase*5,lead+7,cast);
            }else{
                // The descending and rising banks form a rolling ear of
                // foam; the inner pearls change banks through its open foot.
                for(int k=0;k<tiers+1;k++){
                    float r=k/(float)tiers;
                    float x=574-448*r;
                    float y=376+r*26;
                    int swing=k%2==0?1:-1;
                    page[n++]=new(Pin(side*x,swing*y),Pin(side*(132+474*r),-swing*382),
                        75-k*3-Phase*6,lead+5*k,swing<0?cast:curl);
                }
                page[n++]=new(Pin(side*673,202),Pin(-side*694,126),89-3*Phase,lead+11,cap);
                page[n++]=new(Pin(side*677,-184),Pin(-side*684,-122),93-3*Phase,lead+18,trough);
            }
        }
        return n;
    }
}

internal readonly record struct ReedBook(int Tick,int Phase,bool Expert,int Answer)
{
    internal int Write(Span<LowSheet> page,Vector2 home)
    {
        int v=(Tick%560) switch{
            1=>0,29=>1,56=>2,88=>3,121=>4,153=>5,186=>6,219=>7,
            240=>8,269=>9,298=>10,327=>11,359=>12,391=>13,
            419=>14,448=>15,477=>16,505=>17,534=>18,_=>-1
        };
        if(v<0)return 0;
        int n=0;
        int flip=((Tick/560+Phase+v)&1)==0?1:-1;
        int threads=3+Phase+(Expert?1:0);
        int cue=(Phase==0?25:22);
        var high=Broadside.BannerHigh;
        var low=Broadside.BannerLow;
        bool tide=v is >=6 and <14;
        for(int side=-1;side<=1;side+=2){
            bool answered=v>=8&&tide&&Answer==side;
            int drift=flip*side;
            int count=tide?threads+1:threads;
            int wait=cue+(drift<0?7:0);
            for(int i=0;i<count;i++){
                float f=i/(count-1f);
                if(tide){
                    int d=(i+v)%3==0?-1:1;
                    // Let the chosen half-sleeve stream out through the
                    // farther bank instead of centering another light on it.
                    float x=110+490*f;
                    float end=67+469*f;
                    if(answered){x=312+282*f;end=368+257*f;}
                    var a=home+new Vector2(side*x,-d*(379+25*f));
                    var b=home+new Vector2(side*end,d*(381+12*f));
                    page[n++]=new(a,b,70-4*Phase-(i%3)*3,wait+4*i,
                        side*d<0?Broadside.KnottedRise:Broadside.KnottedFall);
                }else{
                    int j=i%2==0?1:-1;
                    float x=667-31*f;
                    int facing=v>=14?j*drift:drift;
                    float sign=(v<6?1:-1)*facing;
                    float start=128+200*f,end=97+135*f;
                    var a=home+new Vector2(side*x,sign*start);
                    var b=home+new Vector2(-side*(652+34*f),sign*end);
                    page[n++]=new(a,b,94-Phase*5-i,wait+4*i,sign>0?high:low);
                }
            }
            // Shadow and light are a pair; the former remains on the rim,
            // the latter clears the full screen and tucks inside the sleeve.
            for(int j=-1;j<=1;j+=2){
                if(tide){
                    var a=home+new Vector2(side*681,31*j);
                    var b=home+new Vector2(-side*678,126*j);
                    page[n++]=new(a,b,88-4*Phase,wait+9+3*j,j>0?low:high);
                }else{
                    float x=(v%3==0?532:574)-j*74;
                    var a=home+new Vector2(side*x,-j*371);
                    var b=home+new Vector2(side*(359-j*79),j*393);
                    page[n++]=new(a,b,64-Phase*3,wait+11+5*j,j*side>0?
                        Broadside.KnottedRise:Broadside.KnottedFall);
                }
            }
        }
        return n;
    }
}

// Neither half of the hinge can be caught. The porcelain belongs to the
// operator all the way from the first cast to the last cut.
internal readonly record struct LacquerBook(int Tick,int Phase,bool Expert)
{
    internal int Write(Span<LowSheet> page,Vector2 home)
    {
        int v=(Tick%624) switch{
            4=>0,33=>1,63=>2,95=>3,126=>4,157=>5,187=>6,216=>7,
            245=>8,275=>9,304=>10,333=>11,364=>12,396=>13,425=>14,
            455=>15,484=>16,512=>17,540=>18,568=>19,596=>20,_=>-1
        };
        if(v<0)return 0;
        int leaf=4+Phase+(Expert?1:0);
        int sign=((Tick/624+Phase+v)&1)==0?1:-1;
        int cue=Phase==0?25:21;
        int n=0;
        bool purl=v is >=5 and <9 or >=14;
        bool turn=v is >=9 and <14;
        for(int k=-1;k<=1;k+=2){
            int side=k*sign;
            int wait=cue+(k>0?5:0);
            for(int j=0;j<leaf;j++){
                float r=j/(float)(leaf-1);
                if(purl){
                    // The long chipped underside breaks through in two
                    // slanted flights. Their bevels counter-rotate.
                    float x=667+25*r,y=71+244*r;
                    var a=home+new Vector2(side*x,y*k);
                    var b=home+new Vector2(-side*678,k*(367-225*r));
                    page[n++]=new(a,b,88-Phase*4+j,wait+4*j,
                        (j%2==0?1:-1)*k>0?Broadside.SpallHigh:Broadside.SpallLow);
                }else{
                    float narrow=turn?115:48;
                    float lip=turn?86:0;
                    float pivot=turn?602:226;
                    float spread=turn?103:621;
                    float xRoot=side*(pivot+57*r);
                    float xTip=side*(narrow+(spread-narrow)*r+lip);
                    int d=v<3?1:k;
                    var a=home+new Vector2(xRoot,d*(361+23*r));
                    var b=home+new Vector2(xTip,-d*(389+27*r));
                    page[n++]=new(a,b,71-j*2-3*Phase,wait+4*j,
                        side>0?Broadside.RakuEast:Broadside.RakuWest);
                }
            }
            for(int i=-1;i<=1;i+=2){
                if(purl){
                    var a=home+new Vector2(side*(565+88*i),389*i);
                    var b=home+new Vector2(side*(98+16*i),-383*i);
                    page[n++]=new(a,b,68-Phase*4,wait+9+5*i,
                        i*side>0?Broadside.RakuWest:Broadside.RakuEast);
                }else{
                    var a=home+new Vector2(side*680,i*(turn?266:224));
                    var b=home+new Vector2(-side*658,i*(turn?223:296));
                    page[n++]=new(a,b,83-3*Phase,wait+11+5*i,
                        i>0?Broadside.SpallLow:Broadside.SpallHigh);
                }
            }
        }
        return n;
    }
}

// A separate register above the original near-vent score. The far bank
// rolls over before the inland one: 24 or 27 pickups, never one big burst.
internal readonly record struct CalderaBook(int Tick,int Phase,bool Expert)
{
    internal int Write(Span<LowSheet> page,Vector2 home)
    {
        int f=Tick%648,step=Phase==0?27:24;
        if(f%step!=0)return 0;
        int g=f/step;
        int hand=((g+Tick/648+Phase)&1)==0?1:-1;
        bool horn=f<211, roll=f is >=211 and <430;
        int n=0;
        int wait=Phase==0?29:25;
        int speed=3*Phase+(Expert?2:0);
        // Two different populations emit on the same breath. The heavier
        // rock goes first under the hot plume, ash follows in the other axis.
        int rank=horn?3:roll?2:3;
        if(Phase>0||Expert)rank++;
        for(int k=-1;k<=1;k+=2){
            int side=k*hand;
            float offset=Sin(1.14f*g+side*.62f);
            for(int j=0;j<rank;j++){
                float y=j/(float)(rank-1);
                int delay=wait+4*j+(k>0?7:0);
                if(roll){
                    var a=home+new Vector2(688*side,side*(269-486*y+38*offset));
                    var b=home+new Vector2(-697*side,side*(74-361*y-41*offset));
                    page[n++]=new(a,b,93-2*j-speed,delay,side>0?Broadside.PlumeBase:Broadside.PlumeTop);
                }
                else if(horn){
                    bool fall=g%3==2;
                    int up=fall?-1:1;
                    float track=side*(60+57*y)+33*offset;
                    float leaf=side*(234+388*y)+42*offset;
                    var a=home+new Vector2(fall?leaf:track,up*(408+17*y));
                    var b=home+new Vector2(fall?track:leaf,-up*(381+23*y));
                    page[n++]=new(a,b,72-2*j-speed,delay,side>0?Broadside.ChimneyEast:Broadside.ChimneyWest);
                }
                else{
                    int drift=g%3==0?-1:1;
                    float h=side*(307+299*y)+offset*26;
                    var a=home+new Vector2(h,(406+24*y)*drift);
                    var b=home+new Vector2(-.67f*h,-(385+18*y)*drift);
                    page[n++]=new(a,b,89-3*j-speed,delay,side>0?Broadside.FaultFore:Broadside.FaultAft);
                }
            }
            int band=roll?3:2;
            if((Expert||Phase>0)&&g%3!=1)band++;
            for(int j=0;j<band;j++){
                float q=j/(float)(band-1);
                int delay=wait+13+6*j+(k>0?0:7);
                if(roll){
                    int sink=hand*(j==1?-1:1);
                    var a=home+new Vector2(side*(647-545*q),sink*399);
                    var b=home+new Vector2(side*(228+286*q+76*offset),-sink*383);
                    page[n++]=new(a,b,73-2*j-speed,delay,side>0?Broadside.ChimneyWest:Broadside.ChimneyEast);
                }
                else{
                    float h=103+166*q;
                    int air=(j+g)%2==1?-1:1;
                    var a=home+new Vector2(side*671,air*(h+35*offset));
                    var b=home+new Vector2(-side*677,air*((horn?322:175)-208*q-33*offset));
                    page[n++]=new(a,b,94-3*j-speed,delay,air>0?Broadside.PlumeTop:Broadside.PlumeBase);
                }
            }
        }
        return n;
    }
}

public abstract partial class TideLord
{
    void OpenSheet()
    {
        if(!Authority)return;
        Span<LowSheet> paper=stackalloc LowSheet[24];
        var origin=P+X(Math.Clamp(V.X*17,-112,112),Math.Clamp(V.Y*6,-32,38));
        int n=Index switch{
            0=>new BreakerBook(Tick,Phase,Expert).Write(paper,origin),
            1=>new ReedBook(Tick,Phase,Expert,Call?.Answer??0).Write(paper,origin),
            2=>new SwallowBook(Tick,Phase,Expert).Write(paper,origin),
            3=>new LacquerBook(Tick,Phase,Expert).Write(paper,origin),
            4=>new CalderaBook(Tick,Phase,Expert).Write(paper,origin),
            _=>0
        };
        for(int i=0;i<n;i++){
            var stroke=paper[i];
            H(stroke.Root,stroke.Bearing,EchoMode.Lance,stroke.Clock);
        }
    }
}
