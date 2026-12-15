using Microsoft.Xna.Framework;
using static System.MathF;
using static Aftertides.VFXEasing;
namespace Aftertides;

// Outer voice of the very same 17 calls. Course zero is the inshore
// thread, one its seaward response. Courses two and three pull up the
// submerged harp as the snake coils; those are already LIVE before Hitch.
// No camera positions, screen dimensions or client-only state enter the score.
internal readonly partial record struct WhaleLoom
{
    internal bool Offshore=>Course!=0;
    internal bool Rising=>Course>=2;
    static int Rank(LoomPart part,int phase)=>part switch
    {
        LoomPart.Shuttle or LoomPart.Recto=>3+phase,
        LoomPart.Baleen=>5+phase,
        LoomPart.KnotRain or LoomPart.TwinRise=>7,
        _=>3
    };

    Vector2 Horizon(float t)
    {
        float u=(Index+.5f)/Number;
        float s=2*u-1;
        float bow=1-s*s;
        if(Rising)
        {
            // Two breakers approach from the flanks, leaving a broad channel.
            // They split longitudinally before the jaws arrive.
            float bank=Course==3?1:-1;
            return Point(bank*(55+390*t)+s*166,Hand*(410+60*bow-(260+60*bow)*t));
        }
        if(Overture)
        {
            float fan=s*(192+417*t);
            float depth=Hand*(185+34*bow+(434+106*bow)*t);
            return Twin?Point(fan,depth):Point(depth,fan);
        }
        if(!Eye && !Leaf)
        {
            // Launch from each actual rib. The gap between the lips stays open.
            var n=WhaleCable.Towards(Root-Focus,-Along);
            return Root+n*((451+177*bow)*t);
        }
        float x=Hand*(186+48*bow+(531+129*bow)*t);
        float y=s*(154+304*t);
        return Leaf?Point(x,y-112):Point(x,y);
    }
}
