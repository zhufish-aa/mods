using System;
using Microsoft.Xna.Framework;
using static System.MathF;
namespace Aftertides;

internal readonly partial struct ShoreInk
{
    // Fix the weight and launch heading at the site. Only the landing point
    // moves. Reversing the player must not stretch time or reverse the arc.
    internal readonly struct HomeStroke
    {
        readonly Vector2 start;
        readonly float hand,air;
        readonly int page;
        internal readonly float Duration;
        internal HomeStroke(int index,Vector2 source,Vector2 above,float direction)
        {
            page=index;start=source;
            hand=direction==0?1:direction;
            // Keep the skiff on its own side of the lighthouse. A ship
            // directly below the lens still has to tack around the tower.
            if(index is 4 or 11 or 17&&Abs(start.X-above.X)>5)
                hand=MathF.Sign(start.X-above.X);
            float d=Vector2.Distance(start,above);
            air=Math.Clamp(d/96,.54f,1.42f);
            Duration=Math.Clamp(d/6+13,23,40);
        }
        internal Vector2 Point(float age,Vector2 end)
        {
            float u=Unit((age-5)/Duration);
            float press=VFXEasing.EaseInCubic(Unit(age/5));
            if(u<=0)return start+Y(3*press);
            if(u>=1)return end;
            float stride=ShoreWalk.Ease(u);
            float rise=Sin(PI*stride);
            float billow=rise*Sin(Tau*stride);
            var along=Vector2.Lerp(start+Y(3),end,stride);
            // All offsets have zero velocity at both ends. The heavy urn
            // settles low; folded paper and petals drift on a cross-current.
            var offset=page switch{
                0=>new Vector2(-9*billow,-26*rise),
                2=>new Vector2(22*rise,-32*rise+10*billow),
                3=>new Vector2(7*rise,-8*rise+8*billow),
                4=>new Vector2(24*rise+4*billow,-18*rise-7*billow),
                6=>new Vector2(16*billow,-11*rise),
                7=>new Vector2(-13*rise+6*billow,-22*rise),
                8=>new Vector2(-22*rise,12*billow),
                9=>new Vector2(26*rise-11*billow,-22*rise-8*billow),
                11=>new Vector2(24*rise,-7*rise+8*billow),
                12=>new Vector2(-14*billow,-9*rise),
                13=>new Vector2(15*rise*Sin(2*Tau*stride),-24*rise),
                14=>new Vector2(20*billow,-22*rise+6*rise*Cos(2*Tau*stride)),
                16=>new Vector2(-8*rise,-27*rise-8*billow),
                17=>new Vector2(33*rise+8*billow,-13*rise+7*rise*Sin(2*Tau*stride)), 
                18=>new Vector2(17*rise,18*billow),
                _=>default
            };
            return along+new Vector2(offset.X*hand,offset.Y)*air;
        }
    }

    void Collect(int i,ShoreHand h,Vector2 camera,int age)
    {
        int count=h.WakeCount;
        var centre=h.Souvenir(t)-camera;
        if(i==9&&count>0){
            if(!ShoreParcelLayer.Front(h))Plane(centre,h.Record.FoldAngle(age,t));
        }else Badge(i,centre);
        if(quiet||count<3||age<=6||age>h.Duration+15)return;
        float spent=Quint((age-4-h.Duration)/10);
        float power=ShoreWalk.Ease((age-5)/8f)*(1-spent);
        if(power<.011f)return;
        Span<Vector2> path=stackalloc Vector2[ShoreHand.WakeLength];
        for(int n=0;n<count;n++)path[n]=h.WakeAt(n)-camera;
        float length=Vector2.DistanceSquared(path[0],path[count-1]);
        if(length<13||length>710*710)return;
        float width=i switch{0 or 4 or 17=>17,2 or 9 or 14=>14,_=>10};
        TideFX.Trail(path[..count],width,tone,alpha*.55f*power*Glass.Flash,t*.9f,spent*.66f);
    }
}

// Private to the local observer. Never serialize a camera, draw position,
// or even a previous shoulder position. The owner-only receipt already
// contains all physical source coordinates.
public sealed partial class ShoreHand
{
    internal const int WakeLength=12;
    [System.Runtime.CompilerServices.InlineArray(WakeLength)]
    struct Wake { Vector2 first; }
    Wake wake;
    ShoreInk.HomeStroke flight;
    int head;
    internal int WakeCount{get;private set;}
    internal float Duration=>flight.Duration;
    internal Vector2 WakePoint=>wake[head];
    internal Vector2 WakeAt(int ago)=>wake[(head+WakeLength-ago)%WakeLength];
    // These five scenes play *at* their signposts. No returning prop.
    internal static bool KeepsSite(int i)=>i is 1 or 5 or 10 or 15 or 19;
    internal Vector2 Above(int age)=>Player.Center-new Vector2(0,59+6*Sin(age/326f*PI));
    // A single shoulder socket for settling and idle animation. This point
    // follows the cord rather than the instantaneous movement key.
    internal Vector2 Pocket(float t)=>Player.Center+new Vector2(-Drift*37,-25+3*Sin(t*2.2f)-29*(1-Drift*Drift));
    internal Vector2 Souvenir(float t)
    {
        if(WakeCount>0)return WakePoint;
        int age=326-Flash;
        var target=Above(age);
        if(EventPage!=Worn||Glass.Quiet||age<=88)return target;
        float guide=ShoreWalk.Ease((age-88)/77f);
        float lower=VFXEasing.EaseInOutQuint(Math.Clamp((age-103)/86f,0,1));
        var grip=Pocket(t);
        target.X=MathHelper.Lerp(target.X,grip.X,guide);
        target.Y=MathHelper.Lerp(target.Y,grip.Y,lower)-6*Sin(PI*guide);
        return target;
    }
    void StartWake(int i)
    {
        if(KeepsSite(i))return;
        // Keep the flash, the wake and the hand separate. In a graft the
        // two roots pollinate the ground while their crown lifts away.
        // The watch takes off from the actual recorded pace, not the pole.
        var source=i switch{
            4=>Player.Center+HandOffset-new Vector2(0,4),
            7=>Record.GraftHead,
            11=>Player.Center+HandOffset+new Vector2(Reach*6,-11),
            12=>Record.Racer-new Vector2(0,51),
            14=>Record.RoseHead,
            16=>SplashFlare,
            _=>SplashPoint
        };
        var destination=Above(0);
        if(!ShoreWalk.Close(source,destination,992))return;
        flight=new ShoreInk.HomeStroke(i,source,destination,SplashDirection);
        head=0;wake[0]=source;WakeCount=1;
    }
    void UpdateWake()
    {
        int age=326-Flash;
        if(!Finished||age>57){WakeCount=0;return;}
        var target=Above(age);
        var next=flight.Point(age,target);
        // Recall, teleport, or a large correction: no cross-world streak.
        if(!ShoreWalk.Close(next,wake[head],64)||!ShoreWalk.Close(target,SplashPoint,992)){
            WakeCount=0;return;
        }
        head=(head+1)%WakeLength;
        wake[head]=next;
        if(WakeCount<WakeLength)WakeCount++;
    }
}

internal sealed partial class ShoreWalk
{
    // World-space sockets shared by the live action and the signed coda.
    internal float FoldAngle(int age,float time)
    {
        var heading=Plane-PlaneAt(Age-2);
        float entry=Atan2(heading.Y,heading.X);
        float idle=.28f*Sin(time*2.7f);
        // Match the old flight tangent even on a catch facing left.
        float delta=Atan2(Sin(idle-entry),Cos(idle-entry));
        float glide=Ease((age-3)/20f);
        return entry+glide*delta+.20f*Sin(PI*glide);
    }
    internal Vector2 GraftHead=>(A+B)*.5f-new Vector2(0,56);
    internal Vector2 Racer=>Vector2.Lerp(A,B,Math.Clamp(Age/(float)Max(1,Count),0,1));
    internal Vector2 RoseHead=>A-new Vector2(0,46*Ease(Age/18f));
}
