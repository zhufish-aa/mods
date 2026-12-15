using System;
using static System.MathF;
namespace Aftertides;

// Record paid travel, not a prediction, a held-key duration or the falling
// tail of a previous dash. The owning familiar sends one verdict at tick 30.
internal struct KilnManeuver
{
    int stride,hand,reverse;
    float net,back,extent;
    bool crossed,broken;
    internal int Hand=>hand;
    internal bool Crossed=>crossed;
    internal int Verdict=>broken?0:crossed?2:
        net>=32&&extent>=32||net<=-32&&extent<=-32?1:0;
    internal void Sample(float x,float moved,float distanceSquared,int direction){
        if(!float.IsFinite(x)||!float.IsFinite(moved)||!float.IsFinite(distanceSquared)||
           distanceSquared is <0 or >441||Abs(moved)>21||direction is <-1 or >1){
            broken=true;return;
        }
        if(broken)return;
        extent=x;
        bool paid=direction*moved>0;
        if(paid)net+=moved;
        if(hand==0){
            // A player may brake just before the 8px crest. Never discard
            // the previous paid half-step simply because the body is still
            // coasting outward on the first frame of reverse input.
            if(paid)stride=Sign(stride)==direction?stride+direction:direction;
            if(Abs(x)>=8&&x*moved>0&&Abs(stride)>=3&&Sign(stride)==Sign(x)&&Sign(x)*net>=6)
                hand=Sign(x);
            return;
        }
        if(crossed||!paid)return;
        if(direction==hand){
            back=0;reverse=0;return;
        }
        back+=Abs(moved);reverse++;
        if(reverse>=3&&back>=6&&x*hand<=0)crossed=true;
    }
}
