using System;
using Terraria;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using static System.MathF;
namespace Aftertides;

// Cue, contact and wake share one clock. Origin is a server-latched point,
// not a target reference; the order of players cannot retarget a live course.
internal readonly record struct EbbRun(int Id,int Tick,int Phase,bool Expert,Vector2 Origin)
{
    internal int T=>Id==0?Tick%462:Tick%536;
    internal int Leg=>Id==0||T<161?0:T<305?1:2;
    internal int Local=>T-Leg*144;
    internal int Step=>Id==0?T-393:Local-67;
    internal int Hold=>Id==0?20:24;
    internal int Count=>Id==0?41:33;
    internal int Sign=>((Tick/(Id==0?462:536)+Phase+Leg)&1)==0?1:-1;
    internal bool Enabled=>Tick>=0&&(Id==0?T>=350:Id==2&&Local<113&&(Leg!=2||Phase>0));
    internal bool Warn=>Enabled&&Step<=0&&Step>-Hold;
    internal Vector2 Start=>At(0);
    internal Vector2 At(float step)
    {
        float u=Math.Clamp(step/Count,0f,1f);
        float v=u-.033f*Sin(Tau*u), across=v*2-1, bow=4*v*(1-v);
        float reach=(Id==0?223:257)+(Phase>0?24:0)+(Expert?10:0);
        if(Id==0)return Origin+new Vector2(Sign*reach*across,0);
        float y=Leg switch{
            0=>-149+242*v+26*bow,
            1=>-98-54*v+142*bow,
            _=>91-271*v+28*bow
        };
        return Origin+new Vector2(Sign*reach*across,y);
    }
}
// Upward momentum is specified in pixels/tick; the sole collider determines
// which step actually plays the bell. The two movements share the flat-ground
// downbeat but the second takes a higher, longer arc.
internal readonly record struct BellVault(int Phase)
{
    internal float Speed=>Phase==0?11.125f:13.085f;
    internal int Launch(int flight)=>113-flight;
    internal int Swing=>Phase==0?90:87;
    internal const int Stamp=47;
}

// A return bell is held by its loop. Its moving tongue and its interaction
// both use this one physical endpoint. It cannot be taken from level ground.
internal readonly record struct ReturnChime(int Age,Vector2 Home)
{
    internal float Gather{
        get{
            float t=Math.Clamp(Age/26f,0,1);
            return t*t*t;
        }
    }
    internal Vector2 End(int side)
    {
        float tuck=Gather;
        float up=Math.Clamp(Age-26,0,27);
        float swell=Sin(PI*up/27f);
        float x=126-25*tuck+3.56f*up-3.8f*Sin(PI*up/15);
        float y=-58-17*swell-4*Sin(.13f*up)+6*Sin(.205f*Age)*(1-tuck);
        return Home+new Vector2(side*x,y);
    }
    internal bool Within(int side,Vector2 center)
    {
        if(Age is <26 or >41||center.Y>Home.Y-43)return false;
        var local=center-End(side);
        return Abs(local.X)<35&&Abs(local.Y+13)<40;
    }
}


// No volley number in net state. The visual, serialized course and the
// release clock come from a single piece of notation. Life is measured from
// its own first living update, not from its neighbour's or from its preview.
internal readonly record struct Foreshore(int Tick,int Phase,bool Expert)
{
    internal int Bell=>Tick%462;
    internal int Knock=>Bell<196?Bell:Bell-148;
    internal int BellHand=>Bell<196?-1:1;
    internal int? Pose{
        get{
            if(Tick<0)return null;
            if(Knock is >=71 and <116)return -BellHand;
            if(Bell is >=374 and <=434)return new EbbRun(0,Tick,Phase,Expert,default).Sign;
            return null;
        }
    }
    internal int Lamp=>Tick%560;
    internal int Turn=>((Tick/560+Phase)&1)==0?1:-1;
    internal int Sway=>Lamp<186?Turn:-Turn;

    internal bool Clapper(Vector2 origin,out Shiver wave)
    {
        wave=default;
        int offset=Knock-83;
        int slots=2+(Phase>0?2:0)+(Expert?1:0);
        if(offset<0||offset>=slots*5||offset%5!=0)return false;
        int n=offset/5;
        int side=(n%2==0?1:-1)*BellHand;
        float edge=n switch{0=>158,1=>163,2=>213,3=>206,_=>305};
        float returnEdge=n switch{0=>285,1=>247,2=>332,3=>282,_=>214};
        float height=n switch{0=>-92,1=>-39,2=>-125,3=>-89,_=>-96};
        wave=new(origin+new Vector2(side*edge,35+6*(n&1)),
            origin+new Vector2(side*returnEdge,height),Math.Min(34,148-108-offset));
        return true;
    }
    // Travel is straight in phase, but displacement is a half-ellipse.
    // In particular the second/mirror lamps do not arrive at their nadirs
    // together. A lower, counter-swinging wick completes the small eye.
    internal bool Swivel(Vector2 fixture,out Shiver light,out int delay)
    {
        light=default;delay=0;
        bool final=Lamp>=406;
        int wait=Lamp-(final?406:17),step=final?6:7;
        int count=(final?5:4)+(Phase>0?2:0)+(Expert?1:0);
        if(wait<0||wait>=count*step||wait%step!=0)return false;
        int n=wait/step;
        bool flip=n is 1 or 4 or 6;
        int side=Sway*(flip?-1:1);
        float x=n switch{0=>239,1=>207,2=>177,3=>173,4=>151,5=>131,6=>109,_=>87};
        float y=n switch{0=>-165,1=>-235,2=>-119,3=>-157,4=>-109,5=>-83,6=>-137,_=>-147};
        float bow=n switch{0=>165,1=>157,2=>163,3=>119,4=>172,5=>116,6=>112,_=>93};
        float shift=n switch{0=>0,1=>-22,2=>113,3=>-149,4=>207,5=>-51,6=>-245,_=>56};
        if(final){bow+=n%2==0?31:-21;shift=-shift;}
        delay=(final?44:40)+(n%3==1?2:0);
        int life=(final?74:80)-wait-(delay-(final?44:40));
        var from=fixture+new Vector2(Sway*shift-side*x,y);
        light=new(from,from+new Vector2(2*side*x,bow),life);
        return true;
    }
    // An answered lamp is absent from *all* its beats, including its lower
    // neighbour and its forecast. Never rewrite a later branch in flight.
    internal bool Douse(Vector2 hook,int empty,out Shiver light,out int delay)
    {
        light=default;delay=0;
        int wait=Lamp-237;
        int count=(Phase>0?7:5)+(Expert?1:0);
        if(wait<0||wait>=count*6||wait%6!=0)return false;
        int n=wait/6;
        int lane=n switch{0=>-1,1=>-2,2=>0,3=>-3,4=>1,5=>0,6=>2,_=>3};
        int k=lane*Turn;
        if(empty!=0&&k==empty)return false;
        int beat=(Phase==0?15:14)*(n/2)+(n%2)*6;
        int length=Math.Min(55,80-beat);
        delay=40+beat-wait;
        int flip=(n%2==0?1:-1)*Turn;
        float x=k*122;
        float drop=Math.Min(386,8.92f*length);
        float height=n==5?-.58f*drop:-.46f*drop-10*Abs(lane);
        var root=hook+new Vector2(x-flip*23,height);
        light=new(root,root+new Vector2(flip*46,drop),length);
        return true;
    }
    internal bool Wing(EbbRun run,out Shiver feather,out int warning)
    {
        feather=default;warning=0;
        if(!run.Enabled)return false;
        int wait=run.Local-45;
        int count=2+(Phase>0?2:0)+(Expert?1:0);
        if(wait<0||wait>=count*5||wait%5!=0)return false;
        int n=wait/5;
        // Folded barbs are planted along the selected windward wing, not
        // an independently tracked point. The first pass is still readable
        // across the upper wing, where the counter-step is invited.
        bool gate=run.Leg==0;
        warning=28;
        if(gate){
            // Two vanes part into a hollow pennon. The first clears high,
            // the second curls back from the entry bank only after the body
            // has passed. The low turn and shoulder have their own roots.
            // Both hands reflect in the same latched axis as the body.
            var fixedPoint=run.Origin;
            int facing=run.Sign;
            Vector2 Pin(float x,float y)=>fixedPoint+new Vector2(facing*x,y);
            feather=n switch{
                0=>new(Pin(58,-256),Pin(333,-162),41),
                1=>new(Pin(-493,-64),Pin(-229,5),36),
                2=>new(Pin(-349,241),Pin(-226,46),31),
                3=>new(Pin(148,-308),Pin(-28,-187),26),
                _=>new(Pin(-241,-155),Pin(-144,-55),21)
            };
            return true;
        }
        var pivot=run.At(n is 1 or 3?6:3);
        var direction=(run.At(8)-run.At(1)).SafeNormalize(Vector2.UnitX);
        var outward=new Vector2(-direction.Y,direction.X)*(run.Sign*(n is 1 or 3?-1:1));
        float reach=n switch{0=>73,1=>115,2=>156,3=>201,_=>225};
        var root=pivot+outward*reach;
        float length=(n==4?167:267)+22*(n&1)-19*n;
        float fringe=n switch{0=>96,1=>51,2=>-82,3=>-47,_=>-73};
        feather=new(root,root+direction*length+outward*fringe,41-wait);
        return true;
    }
    internal bool Shears(Vector2 notch,out Shiver feather,out int warning)
    {
        feather=default;warning=0;
        int b=Tick%536;
        int set=b<389?321:b<414?389:414;
        if(set==321&&Phase>0)return false;
        int wait=b-set;
        int count=(set==321?4:5)+(Phase>0?1:0)+(Expert?1:0);
        if(wait<0||wait>=count*4||wait%4!=0)return false;
        int n=wait/4;
        int flank=(set==389?-1:1)*((Tick/536+Phase)%2==0?1:-1);
        int side=flank*(n%2==0?1:-1);
        float x=n switch{0=>221,1=>174,2=>156,3=>152,4=>127,5=>98,_=>82};
        float y=n switch{0=>-111,1=>88,2=>-163,3=>-42,4=>76,5=>-123,_=>34};
        float lip=n switch{0=>-14,1=>53,2=>-59,3=>-98,4=>11,5=>-10,_=>-93};
        float dent=n switch{0=>-41,1=>84,2=>153,3=>-166,4=>-173,5=>231,_=>254};
        float bank=side*dent;
        float reach=2*x;
        warning=set==321?36:22;
        int life=(set==414?47:51)-wait;
        feather=new(notch+new Vector2(side*x+bank,y),
            notch+new Vector2(side*(x-reach)+bank,2*lip-y),life);
        return true;
    }
}

internal readonly record struct Shiver(Vector2 From,Vector2 To,int Life)
{
    // Store a binary-exact duration in the unused fractional part of Clock.
    // Echo still reads (int)ai[2] as the arming delay and syncs it unmodified.
    internal float Clock(int warning)=>warning+Life/128f;
    internal Vector2 Travel=>(To-From)*.01f;
}

// A crack propagates in one direction, or branches at an existing endpoint.
// Release the preview of a child only when the mother begins to move. The
// actual glazes in foreground and collision consume this same scored path.
internal readonly record struct GlazePhrase(int Tick,int Phase,bool Undertone=false)
{
    internal int T=>Tick%624;
    internal int Bar=>T switch { <95=>0,<268=>Undertone?2:1,<441=>3,_=>Undertone?5:4 };
    internal int Beat=>Bar switch { 0=>38,1 or 2=>129,3=>302,4=>475,_=>485 };
    internal int Count3=>Phase==0?39:36;
    internal int Count2=>Phase==0?26:24;
    internal int Delta=>T-Beat;
    internal int Part=>Undertone&&Bar is not (2 or 5)?-1:Delta==-34?0:Delta==0?1:Delta==Count3?2:-1;
    internal int Warning=>Part==0?35:Part==1?Count3+1:Count2+1;
    static bool Lead(int t)=>t is 38 or 129 or 302 or 475 or 486;
    internal bool Blow=>Lead(T)||Lead(T-Count3)||Lead(T-Count3-Count2);
    internal int Hand=>Bar==2?1:((Bar+Tick/624+Phase)&1)==0?1:-1;
    // Two broken eaves. The low eave lifts its foot, then opens the outside
    // of the roof. The reflected one folds back UNDER a raised forewing.
    // A player escaping the central shear can change height as it passes.
    // These are short, disjoint cuts, not rotating walls across the gap.
    bool Eaves(Vector2 mark,out Shiver chip)
    {
        int side=Hand;
        // Positive X here is always the lifted shoulder. Every hinge
        // remains in world coordinates once the central seam is locked.
        (int x,int y,int u,int v) lip=Delta switch {
            0=>(-348,14,-261,-57),
            6=>(-192,-266,-261,-178),
            10 when Phase>0=>(-119,64,-166,-84),
            14=>(370,74,203,3),
            18 when Phase>0=>(394,-202,340,-83),
            22=>(165,-226,245,-112),
            _=>default
        };
        if(lip.x==0){chip=default;return false;}
        chip=new(mark+new Vector2(side*lip.x,lip.y),mark+new Vector2(side*lip.u,lip.v),42);
        return true;
    }
    // The opening and the backstroke use the two complete rims.
    internal bool Rim(bool expert,Vector2 mark,out Shiver chip)
    {
        chip=default;
        if(Undertone)return false;
        if(Bar==3)return Eaves(mark,out chip);
        int age=Delta+24;
        int count=6+2*Phase+(expert?2:0);
        if(age<0||age>=4*count||age%4!=0)return false;
        int n=age/4, tier=n/2;
        int arm=(n%2==0?1:-1)*Hand;
        bool inverted=(Bar==4)^((tier&1)!=0);
        // Foot, wall, flared lip, back wall and latch. A WIDE wall folds
        // towards the foot; neither lip is allowed to invert through it.
        float extent=tier switch{0=>257,1=>335,2=>123,3=>413,_=>202};
        float spread=tier switch{0=>-64,1=>-54,2=>44,3=>-36,_=>49};
        float turn=Bar==4?-18:0;
        if(Bar==1&&arm>0&&tier>1)extent=Max(extent,261);
        var edge=mark+new Vector2(arm*(extent+turn),inverted?137:-159);
        var toe=mark+new Vector2(arm*(extent+turn+spread),inverted?-142:121);
        chip=new(edge,toe,46-(tier%3)*2);
        return true;
    }
    internal int Crack(Vector2 mark,Span<Shiver> chips)
    {
        int i=0;
        if(Part<0)return 0;
        bool deep=Phase>0;
        int sign=Hand;
        float lift=Bar switch{0=>-27,1=>17,2=>-19,3=>8,4=>43,_=>-56};
        var joint=mark+new Vector2(Bar==2?-23:Bar==4?sign*87:Bar==5?sign*95:0,lift);
        if(Part==0){
            var rim=Bar switch{
                0=>new Vector2(-228*sign,-177),
                1=>new Vector2(188*sign,137),
                2=>new Vector2(-137,-247),
                3=>new Vector2(126*sign,-281),
                4=>new Vector2(295*sign,-59),
                _=>new Vector2(257*sign,-164)
            };
            chips[i++]=new(mark+rim,joint,Count3);
            // The last two fractures have a staggered, lower counterpart.
            if(Bar>=4||deep&&Bar is 0 or 1){
                var lip=Bar switch {
                    4=>new Vector2(253*sign,142),
                    5=>new Vector2(238*sign,55),
                    _=>new Vector2(-124*sign,180)
                };
                var chip=Bar switch{
                    4=>new Vector2(-16*sign,104),
                    5=>new Vector2(54*sign,-147),
                    _=>new Vector2(76*sign,-32)
                };
                chips[i++]=new(mark+lip,mark+chip,Count3);
            }
            return i;
        }
        for(int k=-1;k<=1;k+=2){
            bool outer=k>0;
            int s=k*sign;
            var tip=mark+(Bar switch{
                0=>new Vector2(s*(outer?139:92),outer?75:-169),
                1=>new Vector2(s*(outer?81:146),outer?-120:17),
                2=>new Vector2(outer?-18:-149,outer?132:-96),
                3=>new Vector2(s*(outer?103:125),outer?-94:49),
                4=>new Vector2(-sign*(outer?89:61),outer?-44:116),
                _=>new Vector2(s*(outer?111:86),outer?-172:-36)
            });
            if(Part==1){
                chips[i++]=new(joint,tip,Count2);
                if(!deep||!outer||Bar is 2 or 3)continue;
                var stray=Bar==4?new Vector2(-144*sign,46):new Vector2(-6*sign,156);
                chips[i++]=new(joint,mark+stray,Count2);
                continue;
            }
            // A lifted forewing offers a floor route. The other shoulder
            // grazes the ground before peeling away, mirroring next cycle.
            var end=mark+(Bar switch{
                0=>new Vector2(outer?230*sign:18*sign,outer?-99:-69),
                1=>new Vector2(outer?-66*sign:-220*sign,outer?-47:153),
                2=>new Vector2(outer?-196:-233,outer?66:73),
                3=>new Vector2(s*(outer?244:258),outer?-146:2),
                4=>new Vector2(-sign*(outer?299:196),outer?-8:8),
                _=>new Vector2(s*(outer?223:249),outer?-29:83)
            });
            chips[i++]=new(tip,end,Count2);
            if(!deep&&!outer&&Bar!=3)continue;
            var flick=mark+(Bar switch{
                0=>new Vector2(outer?48*sign:-261*sign,outer?-28:-86),
                1=>new Vector2(outer?28*sign:-53*sign,outer?39:187),
                2=>new Vector2(outer?-16:-24,outer?-14:-161),
                3=>new Vector2(s*(outer?54:79),outer?-225:183),
                4=>new Vector2(-sign*(outer?62:183),outer?-262:176),
                _=>new Vector2(outer?8*sign:-65*sign,outer?-274:46)
            });
            chips[i++]=new(tip,flick,Count2);
        }
        return i;
    }
}

// The first call grows two different flanks of a molten fin. Offset the
// warning, active head and lifetime per tongue, not the entire salvo at once.
internal readonly record struct Vent(int Tick,int Phase,bool Expert)
{
    internal int T=>Tick%648;
    int Tempo=>Phase==0?160:176;
    int Bar=>(int)Round(10800f/Tempo);
    int Beat(int i)=>(int)Round(900f*i/Tempo);
    internal int Voice=>T<9+Bar?0:1;
    internal int Delta=>T-9-Voice*Bar;
    internal int Hand=>((Voice+Tick/648+Phase)&1)==0?1:-1;
    internal int Warning=>Phase==0?34:32;
    internal bool Strong
    {
        get{
            int hit=T-9-Warning+1;
            if(hit<0||hit>=Bar*2)return false;
            int t=hit%Bar;
            return t==0||t==Beat(4)||t==Beat(8);
        }
    }
    internal int Rank
    {
        get{
            if(Delta<0||Delta>Beat(Voice==0?11:8))return -1;
            for(int i=0;i<=11;i++){
                if(Delta!=Beat(i))continue;
                return i switch{
                    3 or 7 or 9=>Phase>0?i:-1,
                    5 or 11=>Expert?i:-1,
                    _=>i
                };
            }
            return -1;
        }
    }
    internal Shiver Tongue(Vector2 mark,int rank)
    {
        int s=Hand;
        var west=mark+new Vector2(-148*s,104);
        var east=mark+new Vector2(180*s,117);
        var pit=mark+new Vector2(15*s,122);
        var lip=rank switch { 2 or 3 or 5 or 7 or 10=>east,4 or 8 or 11=>pit,_=>west };
        var end=mark+(rank switch {
            0=>new Vector2(171*s,-189),
            1=>new Vector2(16*s,-259),
            2=>new Vector2(-223*s,103),
            3=>new Vector2(-84*s,-192),
            4=>new Vector2(-48*s,-207),
            5=>new Vector2(40*s,-141),
            6=>new Vector2(219*s,78),
            7=>new Vector2(54*s,-229),
            8=>new Vector2(126*s,-176),
            9=>new Vector2(-237*s,-157),
            10=>new Vector2(-172*s,53),
            _=>new Vector2(-189*s,-167)
        });
        int life=rank switch{ 0 or 2=>47,1 or 6 or 10=>43,4 or 8=>35,_=>39 };
        return new(lip,end,life-(Phase>0?2:0));
    }
}

// The two banks do not close together. The third phrase crosses the
// temporary pocket; the faster movement peels a delayed counterflame.
internal readonly record struct BellowsPitch(int BarTick,int Phase,bool Expert)
{
    internal const int Span=56,Forecast=20;
    internal bool Echo=>Phase!=0&&(BarTick-263)%10==0;
    internal int Rank=>(BarTick-261)/5;
    internal bool Live=>BarTick is >=261 and <=343&&((BarTick-261)%5==0||Echo);
    internal bool Strong=>Live&&!Echo&&Rank%4==0;
    internal float Angle
    {
        get{
            int r=Rank;
            float a=r switch{
                <=6=>-.82f+.111f*r+.05f*Sin(PI*r/6f),
                <=13=>.224f+.081f*(r-7)-.06f*Sin(PI*(r-7)/6f),
                14=>.37f,15=>.097f,_=>-.171f
            };
            return Echo?.087f-.88f*a:a;
        }
    }
    internal float Speed=>Echo?6.8f:(7.3f+.25f*Cos(PI*Rank/4))*(Phase==0?1:1.105f)*(Expert?1.07f:1);
    internal Vector2 Stream=>new Vector2(Cos(Angle),Sin(Angle))*Speed;
    internal static float Distance(int age)
    {
        const float gain=1.006f;
        int n=Math.Clamp(age,0,53);
        return gain*(Pow(gain,n)-1)/(gain-1)+Max(0,age-53)*Pow(gain,53);
    }
}

internal readonly record struct FurnaceRun(int Tick,int Phase,Vector2 Origin)
{
    internal int T=>Tick%648;
    internal int Hand=>((Tick/648+Phase)&1)==0?1:-1;
    internal int Set=>483;
    internal int Warn=>490;
    internal int Release=>514;
    internal int Count=>39;
    internal int Step=>T-Release+1;
    internal bool Armed=>T>=Warn&&T<Release;
    internal Vector2 Start=>At(0);
    internal Vector2 At(float step)
    {
        float u=Math.Clamp(step/Count,0,1);
        float v=u-.05f*Sin(Tau*u),k=1-v;
        return Origin+new Vector2(Hand*(-107*k*k+83*v*v*v+43*Sin(Tau*v)*k),269-539*v);
    }
}

public abstract partial class TideLord
{
    // The visual booms follow the damaging attack, never its setup Pulse.
    internal static bool FirstBar(int id,int tick,int phase,bool ex)
    {
        if(tick<0)return false;
        int t;
        switch(id){
            case 0:
                t=tick%462;
                return t<350?new Foreshore(tick,phase,ex).Knock==new BellVault(phase).Swing:t==394;
            case 1:
                t=tick%560;
                return t is 56 or 77 or 276 or 449 or 467||
                    (phase>0?t is 290 or 304 or 318:t is 291 or 306);
            case 2:
                t=tick%536;
                return t is 68 or 212 or 356 or 410 or 435;
            case 3:return new GlazePhrase(tick,phase).Blow;
            case 4:
                t=tick%648;
                return t is 514 or 563||new Vent(tick,phase,ex).Strong||new BellowsPitch(t,phase,ex).Strong;
            default:return false;
        }
    }

    // Ease into the start, then stay planted for a full readable wind-up.
    // Keep a finite staging budget even after a teleport or a late target switch.
    void SetCourse(Vector2 pivot,Vector2 startOffset,int steps)
    {
        Vector2 difference=pivot+startOffset-C;
        float budget=steps*18.5f;
        if(difference.LengthSquared()>budget*budget)pivot=C+To(difference,budget)-startOffset;
        Trace(pivot);
    }
    void Dock(Vector2 point,int remaining)
    {
        var diff=point-C;
        var v=diff*(1.45f/(remaining+.45f));
        NPC.velocity=v.LengthSquared()>24*24?To(v,24):v;
    }
    void Traverse(Vector2 point,bool start,int sign)
    {
        var v=point-C;
        // Do not sweep the arena in one tick while a net correction is pending.
        if(v.LengthSquared()>32*32){
            NPC.velocity=To(v,24);
            if(Authority)NPC.netUpdate=true;
            return;
        }
        if(start)Rush(point,v.Length());
        else Run();
        NPC.velocity=v;
        NPC.spriteDirection=sign;
    }
    void ReadCourse(EbbRun run,int set)
    {
        int b=run.Local;
        int warning=Index==0?374:44;
        if(b==set){
            var speed=Index==0?7:10;
            // An answered first pass raises the NEXT scoop before its
            // position is latched. No live track ever dodges the player.
            float carry=Index==2&&run.Leg==1&&(Call?.Answer??0)!=0?142:0;
            SetCourse(P+X(Math.Clamp(V.X*speed,-72,72),Math.Clamp(V.Y*4,-38,38)-carry),
                run.Start-Mark,warning-set);
            run=run with {Origin=Mark};
        }
        if(b<warning)Dock(run.Start,warning-b);
        else if(run.Step<=0){
            if(b==warning){Pulse(Index==0?3:1);if(Authority)NPC.netUpdate=true;}
            NPC.velocity=Vector2.Zero;
        }
        else if(run.Step<=run.Count)Traverse(run.At(run.Step),run.Step==1,run.Sign);
        else{
            if(run.Step==run.Count+1&&Authority)NPC.netUpdate=true;
            Coast(Index==0?.82f:.72f);
        }
    }
    // Resolve the local crest before the first hint. A jumper is not a
    // floor. Read only the server's nearest lip; never recast a shown mark,
    // scan down to a distant cave, or change shared slope-collision flags.
    Vector2 FirstLip(Vector2 aim)
    {
        if(!Authority)return aim;
        int x=(int)Floor(aim.X/16f),top=(int)Floor((aim.Y+14)/16f);
        if(!WorldGen.InWorld(x,top,14))return aim;
        for(int y=top;y<=top+11;y++){
            var tile=Main.tile[x,y];
            if(!tile.HasUnactuatedTile)continue;
            int type=tile.TileType;
            if(Main.tileSolidTop[type]?tile.TileFrameY!=0:!Main.tileSolid[type])continue;
            float surface=y*16+(tile.IsHalfBlock?8:0);
            float lip=surface-15;
            if(lip<aim.Y-2||lip>aim.Y+176)break;
            return X(aim.X,lip);
        }
        return aim;
    }
    // Facing is resolved after the tick increment, unlike Dance.
    // Use the score that will also be drawn, never the next one.
    internal int? BellFacing=>new Foreshore(Tick-1,Phase,Expert).Pose;
    int leapSong=-1,clapSong=-1,clapTick;
    Vector2 clapPoint;

    // The crest writes a harmless, synchronized impact stamp. The waves are
    // separate live projectiles: a missed landing never paints an explosion.
    void Toll(Vector2 foot)
    {
        Trace(foot);
        H(foot,Vector2.Zero,EchoMode.Crest,BellVault.Stamp);
        SendRoller(foot,true);
        Pulse(3);
    }
    void SendRoller(Vector2 lip,bool high)
    {
        int empty=high?0:Call?.Answer??0;
        float speed=new SaltLipScore(high,Awake).Speed;
        for(int dir=-1;dir<=1;dir+=2)
            if(dir!=empty)H(lip-X(0,5),X(dir*speed,0),EchoMode.Wave,high?1:-1);
    }
    void TideCharge(int t)
    {
        var track=new EbbRun(0,Tick,Phase,Expert,Mark);
        if(t<374){
            // Prime the low claw by actually crossing the floor.
            if(t<370)GroundWalk(P.X-track.Sign*(Awake?247:223),Speed(8.76f),.76f);
            else GroundWalk(C.X,0,4,0);
            return;
        }
        if(t==374){
            Trace(C-(track.Start-Mark));
            Pulse(3);
        }
        if(t<394){GroundWalk(C.X,0,4,0);return;}
        if(track.Step<=track.Count){
            var v=track.At(track.Step)-track.At(track.Step-1);
            if(track.Step==1)Rush(C+v,Abs(v.X)/Speed(1));
            else Run();
            // No vertical override: the floor can actually bend or end.
            GroundWalk(C.X+track.Sign*330,Abs(v.X),5,0);
            NPC.spriteDirection=track.Sign;
            return;
        }
        GroundWalk(P.X-track.Sign*153,6.45f,.56f);
    }
    protected void BellbackDance()
    {
        var bar=new Foreshore(Tick,Phase,Expert);
        var vault=new BellVault(Phase);
        int t=bar.Bell, f=bar.Knock;
        OpenSheet();
        if(t is >=48 and <196)SetPiece(t-48,vault.Swing-48,18,148,148,1);
        else if(t is >=196 and <350)SetPiece(t-196,vault.Swing-48,18,154,154,2);
        else SetPiece(t<48?t+112:t-350,44,20,160,160,4);
        if(t>=350){TideCharge(t);return;}

        int hand=bar.BellHand;
        int song=(Tick-f)*2+Phase;
        int jump=vault.Launch(HeelFlight(vault.Speed));
        // A fresh lock belongs only to this leap. Stage changes clear an
        // in-progress invitation; a stale or cancelled hop cannot fire again.
        if(f==48){
            float dx=Math.Clamp(P.X+Math.Clamp(V.X*14,-109,109)-C.X,-294,294);
            Trace(FirstLip(X(C.X+dx,P.Y+6)));
            Pulse(3);
        }
        if(f<48||f>=148){
            int bank=t<48?-1:t<196?1:-new EbbRun(0,Tick,Phase,Expert,Mark).Sign;
            float bend=157+42*Cos(.064f*f);
            GroundWalk(P.X+bank*(t<296?bend:240),Speed(t<296?6.6f:9.4f),.52f);
        }else{
            if(f==82)Invite(Mark);
            if(bar.Clapper(Mark,out var tongue))Splinter(tongue,26);
            if(f>=jump&&f<=jump+5&&Grounded&&leapSong!=song){
                leapSong=song;
                GroundLeap(vault.Speed);
            }
            bool airborne=leapSong==song&&clapSong!=song;
            bool fall=airborne&&f>=vault.Swing&&NPC.velocity.Y+HeelGravity>0;
            if(fall){Run();NPC.spriteDirection=-hand;}
            if(f<jump)GroundWalk(C.X,0,1.43f,0);
            else if(clapSong==song)GroundWalk(Mark.X-hand*119,3.46f,.65f);
            else GroundWalk(Mark.X,Speed(8.31f),.85f,0);
            if(airborne&&GroundImpact>0){
                clapSong=song;clapTick=Tick;
                clapPoint=NPC.Bottom+NPC.velocity-X(0,15);
                Toll(clapPoint);
            }
        }
        // The answer closes at 123, before the low wave's own warning.
        // In sloped/uneven arenas both waves follow the actual contact.
        if(clapSong==song&&Tick==Math.Max(clapTick+20,Tick-f+128))
            SendRoller(clapPoint,false);
    }

    protected void ReedlightDance()
    {
        var bar=new Foreshore(Tick,Phase,Expert);
        int t=bar.Lamp;
        OpenSheet();
        if(t is >=17 and <186)SetPiece(t-17,39,21,169,169,0);
        else if(t is >=186 and <406)SetPiece(t-186,90,22,220,220,3);
        else SetPiece(t<17?t+154:t-406,43,22,171,171,6);
        if(t is 17 or 406){
            Trace(P+X(Math.Clamp(V.X*17,-115,115),0));
            Pulse(1);
        }
        if(t==186)Invite(P);
        if(t==237){Trace(Call?.Home??P);Pulse(1);}
        if(bar.Swivel(Mark,out var reed,out int delay))Splinter(reed,delay);
        if(bar.Douse(Mark,Call?.Answer??0,out var falling,out delay))Splinter(falling,delay);
        if(Bill.Arrest){Coast(.67f);return;}
        if(t<17||t is >=186 and <406){
            Move(P+X(190*Sin(t*.024f),-226+24*Cos(t*.046f)),10.3f,.1f);
        }else{
            int release=t<186?56:449;
            float angle=PI*Math.Clamp((t-release-6)/75f,0,1);
            int hinge=t<186?119:117;
            var pivot=Vector2.Lerp(Mark,P,Math.Clamp((Bill.Age-hinge)/37f,0,1));
            Move(pivot+X(-bar.Sway*183*Cos(angle),-219+48*Sin(angle)-16*Cos(2*angle)),10.5f,.14f);
        }
    }

    protected void GaleKiteDance()
    {
        var bar=new Foreshore(Tick,Phase,Expert);
        var run=new EbbRun(2,Tick,Phase,Expert,Mark);
        int t=run.T;
        // The body still plays the accented passes. The outside feathers
        // do not pause between them: each bank inherits the former wake.
        OpenSheet();
        if(t is >=17 and <161)SetPiece(t-17,51,24,144,144,1);
        else if(t is >=161 and <305)SetPiece(t-161,51,24,144,144,2);
        else SetPiece(t<17?t+231:t-305,51,24,248,248,6);
        if(run.Enabled&&run.Local>=17&&t<389){
            if(t==36)Invite(Mark);
            ReadCourse(run,17);
            if(bar.Wing(run,out var quill,out int delay))Splinter(quill,delay);
            return;
        }
        if(t is 389 or 414||t==321&&!Awake){
            Trace(P+X(Math.Clamp(V.X*15,-96,96),Math.Clamp(V.Y*6,-45,45)));
            Pulse(1);
        }
        if(bar.Shears(Mark,out var barb,out int warn))Splinter(barb,warn);
        if(Bill.Arrest){Coast(.68f);return;}
        if(t<17||t is >=113 and <161||t is >=257 and <305&&Awake){
            var next=new EbbRun(2,Tick+(t<17?17:t<161?161:305)-t,Phase,Expert,Mark);
            int carried=next.Leg==1&&(Call?.Answer??0)!=0?142:0;
            Move(P+next.Start-Mark-X(0,carried),14,.14f);
        }else Move(P+X(264*Cos(t*.021f),-211+44*Sin(t*.028f)),12,.13f);
    }
    const float PiHalf=PI*.5f;
    void Splinter(in Shiver chip,int delay)
        =>H(chip.From,chip.Travel,EchoMode.Lance,chip.Clock(delay));
    void GlazeHand(Span<Shiver> chips,bool second)
    {
        for(int i=0;i<4;i++){
            int lead=second?1:0;
            int lag=i*3+lead;
            if(Tick<=lag)continue;
            var part=new GlazePhrase(Tick-lag,Phase,second);
            if(part.Part<0)continue;
            int n=part.Crack(Mark,chips);
            if(i>=n)continue;
            // A later tine meets the next true joint at the same moment.
            int delay=2*i+lead;
            var chip=chips[i];
            Splinter(chip with {Life=chip.Life-delay},part.Warning+delay-lag);
        }
    }
    protected void KilnMothDance()
    {
        var row=new GlazePhrase(Tick,Phase);
        int t=row.T;
        OpenSheet();
        if(t is >=4 and <268)SetPiece(t-4,34,22,264,264,1);
        else if(t is >=268 and <441)SetPiece(t-268,34,22,173,173,4);
        else SetPiece(t<4?t+183:t-441,34,22,187,187,6);
        // Commit once when the first shard appears. Neither side later
        // redirects its branches to a moving target or a walkable surface.
        if(row.Part==0)
            Trace(P+X(Math.Clamp(V.X*17,-121,121),Math.Clamp(V.Y*5,-43,39)));
        Span<Shiver> chips=stackalloc Shiver[4];
        GlazeHand(chips,false);
        GlazeHand(chips,true);
        // The two hands share the original signalled axis. Re-sampling
        // velocity per leaf collapsed the foot when the target braked.
        if(row.Rim(Expert,Mark,out var rim))Splinter(rim,26);
        if(Bill.Arrest){Coast(.69f);return;}
        float pull=Sin(Tau*(t-14)/312f),rise=Cos(Tau*(t+28)/208f);
        if(t is >=268 and <393)
            Move(P+X(127*pull,-221-39*rise),10,.106f);
        else
            Move(P+X(248*pull,-167-59*rise),10.7f,.11f);
    }
    void CalderaStage(int t)
    {
        if(t is >=9 and <241)SetPiece(t-9,Awake?31:33,22,232,232,1);
        else if(t is >=241 and <447)SetPiece(t-241,20,20,206,206,3);
        else SetPiece(t<9?t+201:t-447,67,24,210,210,5);
    }
    protected void CalderaDance()
    {
        int t=Tick%648;
        OpenSheet();
        CalderaStage(t);
        if(t<211){
            var phrase=new Vent(Tick,Phase,Expert);
            float u=t/209f;
            if(Bill.Arrest)Coast(.69f);
            else Move(P+X(236*Cos(PI*u),-163-73*Sin(PI*u)),12,.14f);
            int rank=phrase.Rank;
            if(rank>=0){
                if(rank==0)
                    Trace(P+X(Math.Clamp(V.X*13,-136,136),Math.Clamp(V.Y*3,-31,23)));
                Splinter(phrase.Tongue(Mark,rank),phrase.Warning);
            }
            return;
        }
        if(t<399){
            // The furnace closes on one plinth before any of the tongues
            // are foretold. The stream cannot orbit an escaping player.
            if(t==211)SetCourse(P,X(-322,-34),30);
            if(t<241)Dock(Mark+X(-322,-34),241-t);
            else{
                NPC.velocity=Vector2.Zero;
                var voice=new BellowsPitch(t,Phase,Expert);
                if(t==241&&Authority)NPC.netUpdate=true;
                if(voice.Live)H(C,voice.Stream,EchoMode.Ember);
            }
            return;
        }
        var path=new FurnaceRun(Tick,Phase,Mark);
        if(t==447)Invite(P+X(path.Hand*96,0));
        if(t<path.Set){
            if(t<432)Move(P+X(-path.Hand*143,142),14.5f,.147f);
            else Dock(P+path.Start-Mark,path.Set-t);
            return;
        }
        if(t==path.Set){
            SetCourse(P+X(Math.Clamp(V.X*3,-26,26),Math.Clamp(V.Y*2,-21,21)),
                path.Start-Mark,path.Warn-path.Set);
            path=path with {Origin=Mark};
        }
        if(t<path.Warn)Dock(path.Start,path.Warn-t);
        else if(path.Armed){
            NPC.velocity=Vector2.Zero;
            if(t==path.Warn&&Authority)NPC.netUpdate=true;
        }
        else if(path.Step<=path.Count)Traverse(path.At(path.Step),path.Step==1,path.Hand);
        else{
            if(path.Step==path.Count+1&&Authority)NPC.netUpdate=true;
            if(t<563)Coast(.69f);
            else if(t<607&&(Call?.Answer??0)!=0)Move(Call.Home-X(0,111),9,.16f);
            else Move(P+X(190,-164),13,.138f);
        }
        // End the answer window BEFORE warning or arming the coda. A keepsake
        // can never erase an announced attack or cancel a moving body.
        if(t is >=541 and <=559&&(t-541)%6==0&&(Call?.Answer??0)==0){
            int n=(t-541)/6;
            if(!Awake&&n>1)return;
            int s=(n%2==0?1:-1)*path.Hand;
            var mouth=Mark+X(s*(19+n*5),81);
            var plume=n<2?X(s*187,-146):X(s*46,-191);
            Splinter(new Shiver(mouth,Mark+plume,26),23);
        }
    }
}

