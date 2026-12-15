using Microsoft.Xna.Framework;
using static System.MathF;
using static Aftertides.ShoreWalk;
namespace Aftertides;

// These are private visits, not new stages. Read an unmodified motion
// snapshot after Player.Update. No input interception, packet or timer
// in world data. The snow and station each have their own grammar.
internal struct ShoreCalls
{
    internal enum Action : byte { None, Facing, Hearing, Bow, Landing, Arrival, Window, Check }
    internal Action Stage {get;private set;}
    internal int Age {get;private set;}
    internal int Side {get;private set;}
    internal int Held {get;private set;}
    internal int Count {get;private set;}
    internal int Which {get;private set;}
    internal int Arrival {get;private set;}
    internal bool Fawn {get;private set;}
    internal readonly bool Active=>Stage!=Action.None;
    internal readonly bool Engaged=>Stage is Action.Hearing or Action.Bow or Action.Landing or Action.Window or Action.Check;
    internal readonly bool Returning=>Stage==Action.Check&&Arrival==-Side;
    internal const int Rest=60,MinPress=5,MaxPress=42,Gap=24,Stop=20,ReturningStamp=23,OutgoingStamp=17;
    internal const float DeerX=-29f;
    internal readonly int Length=>((int)(lengths>>(Which*6)))&63;
    internal readonly int Breath=>Which==0?0:((int)(rests>>((Which-1)*5)))&31;
    internal readonly int Dip=>6+Length/4;
    internal readonly int Sustain=>3+(Length-MinPress)/2;
    internal readonly int Duration=>Length+16;
    internal readonly int Stamp=>Returning?ReturningStamp:OutgoingStamp;
    internal readonly int StrikeAge=>Stage switch{Action.Bow=>Age-Dip,Action.Check=>Age-Stamp,_=>int.MaxValue};
    internal readonly float Head{
        get{
            if(Stage==Action.Hearing)return .28f*Ease(tension/18f);
            if(Stage!=Action.Bow||Age<0)return 0;
            float depth=.73f+.27f*(Length-MinPress)/(MaxPress-MinPress);
            if(Age<Dip)return depth*Ease(Age/(float)Dip);
            return depth*(1-Ease((Age-Dip-Sustain)/(float)(Duration-Dip-Sustain)));
        }
    }
    internal readonly float Opening=>Stage switch{
        Action.Window=>Ease(Held/(float)Stop),
        Action.Check=>1-Ease((Age-43)/22f),
        _=>0
    };

    uint lengths,rests;
    int gap,throttle,linger,tension;
    float position;
    internal static bool AtSnow(Vector2 d)=>Abs(d.Y)<=44&&Abs(d.X-DeerX) is >=43 and <=116;
    internal static bool AtStop(Vector2 d)=>Abs(d.Y)<=40&&Abs(d.X)<=63;
    internal static int Note(int length)=>length<14?1:length<27?3:5;
    internal readonly float Turn=> (Side<0?-.172f:.032f)*Head;
    internal static Vector2 Antler(int perch,float depth,float angle)
    {
        var p=new Vector2(perch*8.6f+4.8f*depth,-49+(7.4f+perch)*depth);
        return new Vector2(Cos(angle)*p.X-Sin(angle)*p.Y,Sin(angle)*p.X+Cos(angle)*p.Y);
    }
    internal readonly bool Flying=>Stage==Action.Bow&&Age>=0||
        Stage==Action.Landing&&(Count&1)!=0&&Age<26;
    // Feet of the bird. Both ends register to a horn. During a multi-
    // stroke phrase the feet stay on the previous horn through the gap.
    internal readonly Vector2 Perch(float ago=0)
    {
        int lane=(Which&1)==0?-1:1;
        if(Stage==Action.Landing)lane=(Count&1)!=0?1:-1;
        bool last=Stage==Action.Landing;
        if(!Flying)return Antler(last?-1:lane,Head,Turn);
        float f=Ease((Age-ago)/(last?26:Duration));
        var p=Vector2.Lerp(Antler(lane,0,0),Antler(-lane,0,0),f);
        float arch=4*f*(1-f);
        p.X+=arch*Side*(last?3:Min(17,Length*.42f));
        p.Y-=arch*(last?13:16+.43f*Length);
        return p;
    }
    internal static Vector2 BellSocket(int sign)=>new Vector2(44*sign,-53);
    internal readonly Vector2 Ticket(float ago=0)
    {
        Vector2 hand=new(0,-36);
        if(Stage!=Action.Check)return hand+new Vector2(0,12*(1-Opening));
        var end=BellSocket(Side);
        float f=Ease((Age-ago)/Stamp);
        float arc=4*f*(1-f);
        var point=Vector2.Lerp(hand,end,f);
        // Through tickets skim up under the clock; a return ticket
        // hooks back over its crown before reaching the opposite bell.
        point.X+=Side*arc*(Returning?11*(f-.74f):8.4f);
        point.Y+=arc*(Returning?-53:9);
        return point;
    }
    internal int Greeting(Vector2 d,in ShoreView v,bool down)
    {
        int side=Sign(d.X-DeerX);
        if(!AtSnow(d)||!v.Ground||v.Cart||v.Face!=-side||v.V.LengthSquared()>.13f||Active&&Side!=side){
            this=default;return 0;
        }
        if(Stage==Action.None){
            // Running downhill with Down held never greets a stranger.
            if(!down){Stage=Action.Facing;Side=side;}
            return 0;
        }
        if(Stage==Action.Bow){
            if(++Age>=Duration){
                if(Which+1==Count){Stage=Action.Landing;Age=0;}
                else {Which++;Age=-Breath;}
            }
            return StrikeAge==0?Note(Length):0;
        }
        if(Stage==Action.Landing){
            if(++Age>=Rest)this=default;
            return 0;
        }
        if(down&&Count<3){
            Stage=Action.Hearing;
            tension=System.Math.Min(18,tension+1);
            if(Held<MaxPress)Held++;
            else if(++linger>=150)this=default;
            return 0;
        }
        tension=System.Math.Max(0,tension-2);
        if(Held!=0){
            if(Held>=MinPress){
                lengths|=(uint)Held<<(Count*6);
                if(Count>0)rests|=(uint)gap<<((Count-1)*5);
                Count++;gap=0;
            }
            Held=linger=0;
            if(Count==0)Stage=Action.Facing;
        }
        if(Count!=0&&++gap>=Gap){Stage=Action.Bow;Age=0;}
        return 0;
    }

    internal int Turnstile(Vector2 d,in ShoreView v,bool onRail,int drive,bool signedSnow)
    {
        if(!v.Cart||!onRail||Abs(d.Y)>160||Abs(d.X)>458||Active&&Fawn!=signedSnow){
            this=default;return 0;
        }
        if(Stage==Action.Check){
            if(++Age>=Stamp+Rest){this=default;return 0;}
            return Age==Stamp?Returning?4:2:0;
        }
        if(Abs(d.X)>158||Abs(d.Y)>76){this=default;return 0;}
        Fawn=signedSnow;
        if(Stage==Action.None)Stage=Action.Arrival;
        if(Stage==Action.Window&&Held==Stop){
            // Any deliberate start is valid, even a short tap to let
            // the cart coast. Gravity alone, a nudge into a buffer or a
            // key reversal without real motion cannot stamp a ticket.
            if(Abs(d.X)>86||Abs(d.Y)>64||++Age>=480){this=default;return 0;}
            if(drive!=0){throttle=Sign(drive);linger=26;}
            else if(linger>0&&--linger==0)throttle=0;
            if(throttle!=0&&(d.X-position)*throttle>=10&&v.V.X*throttle>.33f){
                Side=throttle;Stage=Action.Check;Age=0;
            }
            return 0;
        }
        if(!AtStop(d)||drive!=0||v.V.LengthSquared()>.095f){
            if(Abs(v.V.X)>.64f)Arrival=Sign(v.V.X);
            Stage=Action.Arrival;Held=0;return 0;
        }
        Stage=Action.Window;
        if(++Held==Stop)position=d.X;
        return 0;
    }
}
