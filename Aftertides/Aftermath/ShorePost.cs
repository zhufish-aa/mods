using Microsoft.Xna.Framework;
using static System.MathF;
using static Aftertides.ShoreWalk;
namespace Aftertides;

// A visitor catches TWO remembered landscapes, not a numbered button.
// Bits are the same water / tree / sky / depth values as the author's
// real trip. Only delivered pairs exist. Nothing here writes to the page,
// bookmark, selection, inventory, world data or the other player's ears.
internal struct ShorePost
{
    internal const int Latch=17,Flight=32,Linger=147,Rest=179,Timeout=648;
    internal int First {get;private set;}
    internal int Second {get;private set;}
    internal int Age {get;private set;}
    internal int Raised {get;private set;}
    internal int Hold {get;private set;}
    internal int Edition {get;private set;}
    internal bool Active=>First!=0||Hold>0;
    internal int Reply=>Second==0?-1:Ending(First|Second);
    internal int Leaf=>Second!=0?Second:First;
    internal int OpenAge=>Second==0?-Flight-1:Age-Flight;
    internal bool Catch=>First!=0 && Age<Flight;
    internal float Pressure=>Ease(Hold/(float)Latch);

    internal static int StationX(int bit)=>bit switch{1=>-155,2=>-74,4=>74,8=>155,_=>0};
    internal static int Station(Vector2 local)
    {
        if(Abs(local.Y)>64)return 0;
        for(int bit=1;bit<=8;bit<<=1)
            if(Abs(local.X-StationX(bit))<=22)return bit;
        return 0;
    }
    internal static Vector2 Charm(Vector2 desk,int branch,float time)
    {
        int bit=1<<branch;
        float breeze=ShorePhrases.Round(time,1301,.17f*branch);
        var socket=desk+new Vector2(StationX(bit),branch is 0 or 3?-73:-83);
        return socket+new Vector2(2*Sin(breeze),2.2f*Cos(ShorePhrases.Round(time,721,branch*.17f)));
    }
    // The departing landscape is no longer the dangling one. Sample its
    // true launch socket at the earlier time. Keep every past sample in
    // world space relative to the bench; a moving camera cannot smear it.
    internal static Vector2 Seat(Vector2 desk,int bit)=>desk+new Vector2(bit<4?-15:15,-69);
    internal static Vector2 PostArc(Vector2 desk,int bit,float time,float age,bool first)
    {
        int slot=bit switch{1=>0,2=>1,4=>2,_=>3};
        float phase=ShoreWalk.Ease(age/Flight);
        var start=Charm(desk,slot,time-age/60f)+new Vector2(0,8);
        var end=first?Seat(desk,bit):desk-new Vector2(0,77);
        float height=bit is 1 or 8?61:48;
        return Vector2.Lerp(start,end,phase)-new Vector2(0,4*phase*(1-phase)*height);
    }
    internal static bool Accepts(int delivered,int first,int sample)
    {
        if(sample is not (1 or 2 or 4 or 8)||first==sample)return false;
        for(int i=0;i<6;i++){
            if((delivered&(1<<i))==0)continue;
            int pair=LetterCode(i);
            if((pair&sample)!=0&&(pair&first)==first)return true;
        }
        return false;
    }
    internal static int Chime(int bit)=>bit switch{1=>1,2=>2,4=>4,8=>3,_=>0};
    internal int Step(Vector2 local,in ShoreView v,int delivered,bool jumped)
    {
        if(delivered<=0||delivered>63||Abs(local.X)>252||local.Y>121||local.Y< -352||
           Active&&Edition!=delivered){
            this=default;return 0;
        }
        Edition=delivered;
        if(First!=0){
            Age++;
            if(Second!=0){
                if(Age>=Rest)this=default;
                return Age==Flight?5:0;
            }
            if(Age>=Timeout){this=default;return 0;}
            if(Age<Flight)return 0;
        }
        int bit=Station(local);
        if(!Accepts(delivered,First,bit)){
            Hold=Raised=0;return 0;
        }
        if(bit!=Raised){Hold=0;Raised=bit;}
        // Neither falling off an edge, passing on a mount nor a jump
        // over the kiosk can open a reply. The ground hold is distinct
        // from the landing: 17 stable game ticks, then a fresh ascent.
        if(Hold==Latch&&jumped&&!v.Ground&&v.V.Y<-.65f&&!v.Cart){
            if(First==0)First=bit;
            else Second=bit;
            Age=Hold=Raised=0;
            return Chime(bit);
        }
        if(!v.Ground||v.Cart||v.V.LengthSquared()>.13f){Hold=Raised=0;return 0;}
        if(Hold<Latch)Hold++;
        return 0;
    }
}
