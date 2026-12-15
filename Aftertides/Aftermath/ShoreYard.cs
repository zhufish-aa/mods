using Microsoft.Xna.Framework;
using static System.MathF;
using static Aftertides.ShoreWalk;
namespace Aftertides;

// Read a souvenir with your feet. No player identity, world writes, hotkeys,
// prizes or synthetic packet event. A visitor times their own steps; other
// clients do not hear the visitor's instrument. A new imprint releases a
// previous visit, even if another traveller signs the same leaf on the spot.
internal struct ShoreYard
{
    internal enum Act : byte { Off, Waiting, Set, Running, Finish, Playing, Rest, Correspondence, Guest }
    internal ShorePost Post;
    internal ShoreCalls Calls;
    internal Act State {get;private set;}
    internal int Page {get;private set;}
    internal int Elapsed {get;private set;}
    internal int Hold {get;private set;}
    internal int Age {get;private set;}
    internal int Key=>finger-1;
    internal bool Focus=>State is Act.Waiting or Act.Set or Act.Running or Act.Finish or Act.Playing or Act.Correspondence||State==Act.Guest&&Calls.Engaged;
    internal bool Racing=>State is Act.Set or Act.Running or Act.Finish;
    internal bool LastStep=>State==Act.Finish&&Age==0;
    internal int Difference=>Elapsed-Target;
    internal int Target=>(watch.Outbound+watch.Repeat+1)/2;
    internal float Tension=>Racing||State==Act.Playing?1:Ease(Hold/(float)Latch);
    internal const int Latch=21,PitchGap=38;
    Vector2 a,b,previous,launch;
    ShoreSplit watch;
    byte song;
    int finger,release,rest;
    uint hammers;
    internal readonly bool At(int page,Vector2 root,Vector2 end,ShoreSplit splits,byte score)
        =>State!=Act.Off&&page==Page&&root==a&&end==b&&watch==splits&&song==score;
    internal int NoteAge(int key)
    {
        int left=(int)(hammers>>(key*6))&63;
        return left==0?int.MaxValue:32-left;
    }
    internal static int Pad(Vector2 d)
    {
        int key=(int)Round(d.X/PitchGap)+2;
        return (uint)key<5&&Abs(d.Y)<56?key:-1;
    }
    internal int Step(int page,Vector2 root,Vector2 end,ShoreSplit splits,byte score,in ShoreView v,int delivered=0,bool jumped=false,
        bool down=false,bool onRail=false,int drive=0,bool signedSnow=false)
    {
        if(page is not (5 or 6 or 12 or 13 or 19)||!float.IsFinite(v.P.X+v.P.Y+v.V.X+v.V.Y)||
           page==12&&(!splits.Recorded||Close(root,end,253))){
            this=default;return 0;
        }
        // A correction can land over a different tag. The correction is
        // not the first tick of a deliberate hold on that destination.
        if(State is Act.Correspondence or Act.Guest&&!Close(v.P,previous,96)){this=default;return 0;}
        if(!At(page,root,end,splits,score)||!Close(v.P,previous,96)){
            this=default;
            a=root;b=end;watch=splits;song=score;Page=page;
        }
        previous=v.P;
        var d=v.P-a;
        if(page is 5 or 6){
            int sound=page==5?Calls.Greeting(d,v,down):Calls.Turnstile(d,v,onRail,drive,signedSnow);
            if(Calls.Active)State=Act.Guest;
            else this=default;
            return sound;
        }
        if(page==19){
            int sound=Post.Step(d,v,delivered,jumped);
            if(Post.Active)State=Act.Correspondence;
            else this=default;
            return sound;
        }
        int key=page==13&&v.Ground?Pad(d):-1;
        bool ready=page==12?d.LengthSquared()<=30*30:key>=0;
        if(State==Act.Rest){
            if(!ready||page==13&&key!=Key)this=default;
            return 0;
        }
        if(State==Act.Off||State==Act.Waiting){
            if(!ready||v.V.LengthSquared()>.12f){
                if(Hold>0)Hold=System.Math.Max(Hold-2,0);
                if(Hold==0)this=default;
                return 0;
            }
            if(page==13&&Key!=key)Hold=0;
            finger=key+1;
            State=Act.Waiting;
            if(++Hold<Latch)return 0;
            if(page==13){
                State=Act.Playing;return Strike(key);
            }
            launch=v.P;State=Act.Set;return 2;
        }
        if(page==13)return Play(d,key);
        return Race(v.P);
    }
    int Race(Vector2 p)
    {
        var delta=b-a;
        float span=delta.Length();
        var unit=delta/span;
        var d=p-a;
        float along=Vector2.Dot(d,unit);
        float lateral=Abs(d.X*unit.Y-d.Y*unit.X);
        if(State==Act.Finish){
            if(++Age>96||!Close(p,b,225))this=default;
            return 0;
        }
        // The two marks might be vertical or slope in either direction.
        // Clearing an airborne course is legitimate; warps above 96 px
        // were already rejected before projecting a new position.
        if(State==Act.Set){
            if(++Age>360){State=Act.Rest;return 0;}
            if(Vector2.Dot(p-launch,unit)<3){
                if(!Close(p,a,50))this=default;
                return 0;
            }
            State=Act.Running;Age=0;
        }
        if(lateral>252||along< -84||along>span+81||++Elapsed>Max(watch.Outbound,watch.Repeat)+300){
            this=default;return 0;
        }
        // Near the end, crossing the plane counts even at mount speed;
        // going past the pole high above the finish does not.
        if(along>=span-8&&lateral<=40){
            State=Act.Finish;Age=0;
            return Abs(Difference)<=30?5:Difference<0?3:1;
        }
        return Elapsed==1?4:0;
    }
    int Play(Vector2 d,int key)
    {
        // A bare low-gravity jump can reach 182 px above a sky pier.
        // Keep the keyboard through the arc (no sound while airborne).
        // Walking off a dock, teleporting or flying away releases it.
        if(Abs(d.X)>150||d.Y>112||d.Y< -352){this=default;return 0;}
        // Five independent dampers. Fast turns can ring two neighbours at
        // once. Never let an unsigned carry borrow time from the next pad.
        for(int n=0;n<30;n+=6)if(((hammers>>n)&63)!=0)hammers-=1u<<n;
        if(++Age>300){State=Act.Rest;return 0;}
        if(rest>0)rest--;
        if(key<0){
            // Lift the foot long enough to play this same note again.
            if(release<4&&++release==4)finger=0;
            return 0;
        }
        release=0;
        if(rest>0||key==Key)return 0;
        // Two-sided hysteresis keeps the seam between pads silent if a
        // traveller is at rest there, including a sloped or moving floor.
        if(Key>=0&&Abs(d.X-(Key-2)*PitchGap)<PitchGap*.5f+2)return 0;
        return Strike(key);
    }
    int Strike(int key)
    {
        int bit=6*key;
        hammers=(hammers&~(63u<<bit))|(32u<<bit);
        finger=key+1;rest=7;release=Age=0;
        return 1+Tone(song,key)*2;
    }
}
