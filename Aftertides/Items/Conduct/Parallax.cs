using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;

namespace Aftertides;

internal sealed partial class Lead
{
    // A few moving foes travel by translating Center. They expose no velocity at all.
    // Observe only while a local hand can actually choose a second foe. This copy never
    // decides eligibility, assigns an index, reads the foe's state machine, or requires
    // graphics. The single chosen intercept, not these observations, is on the wire.
    readonly record struct Glance(NPC Subject,int Species,int At,Vector2 Point,Vector2 Hand);
    Glance[] glimpsed;
    void GlanceBack(){
        // Write AFTER the decision, so the matching entry is from exactly one tick ago.
        if(!local||(uint)q.owner>=Main.maxPlayers)return;
        bool listening=slot switch{
            15=>Age is >=25 and <43&&signal==0,
            31=>Age is >=22 and <41&&feature==1&&Route!=2,
            79=>Age is >=26 and <56&&(signal==0||feature==1&&Age<Second-1),
            _=>false
        };
        if(!listening)return;
        glimpsed??=new Glance[Main.maxNPCs];
        foreach(var n in Main.ActiveNPCs){
            if((uint)n.whoAmI>=glimpsed.Length||!n.CanBeChasedBy()||
                !Near(n.Center,captain.Center,905))continue;
            // Only a position sample is retained. Check the old and current line
            // of sight at the moment of use, not once per entity every frame.
            glimpsed[n.whoAmI]=new(n,n.type,Age,n.Center,captain.Center);
        }
    }
    Vector2 CrossingSpeed(NPC n){
        if(Finite(n.velocity)&&n.velocity.LengthSquared()>.01f)return n.velocity;
        if(!local||(uint)q.owner>=Main.maxPlayers||glimpsed==null||(uint)n.whoAmI>=glimpsed.Length)return Vector2.Zero;
        var before=glimpsed[n.whoAmI];
        if(before.At!=Age-1||!ReferenceEquals(before.Subject,n)||before.Species!=n.type||
            !Near(before.Point,n.Center,28)||!Collision.CanHitLine(before.Hand,1,1,
                before.Point-n.Size*.5f,n.width,n.height))return Vector2.Zero;
        return n.Center-before.Point;
    }
    Vector2 AwayCut(NPC n){
        var axis=(n.Center-ReturnGlaze).SafeNormalize(X);
        var v=CrossingSpeed(n);
        // A moving point ahead of the cut is already inside its length. Use only a
        // short advance along it; the important part is the transverse crossing.
        var along=axis*Vector2.Dot(axis,v);
        var time=Min(30,(46-Age)+Vector2.Distance(n.Center,ReturnGlaze)*.022f);
        return Bound((v-along)*time+along*Min(9,time),225);
    }
}
