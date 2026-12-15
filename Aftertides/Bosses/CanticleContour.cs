using Microsoft.Xna.Framework;
using System;

namespace Aftertides;

// Presentational interface only, like ClockLace. Exposes the same rail
// the renderer has already published, never the next keyframe or spawn.
public sealed partial class CanticleSeed
{
    public int Contour(Span<Vector2> samples)
    {
        if((!Live&&!Warning)||samples.Length<2)return 0;
        if(!Mark.Ribbon){
            samples[0]=Projectile.Center;return 1;
        }
        int segments=Math.Min(samples.Length-1,Strips);
        for(int i=0;i<=segments;i++)
            samples[i]=Mark.RibbonAt(Age,i/(float)segments);
        return segments+1;
    }
}
