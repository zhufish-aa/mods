using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;

namespace Aftertides;

// A capillary can have an occluded middle even when the end lies in a
// digitally visible cell. Solve the *first* closure from the lamp outwards.
// Work in world space on both command and ordinary trajectories; rendering
// only reads the final points. No allocations, lights or tile mutations.
internal static class CloseWater
{
    const float Diameter=6,Radius=Diameter*.5f;
    static readonly Vector2 Corner=new(Radius);
    internal static Vector2 End(Vector2 lamp,Vector2 dir,float span,out bool occluded){
        occluded=true;
        if(!PrimitiveTrail.Finite(lamp)||!PrimitiveTrail.Finite(dir)||span<=0||span>365||
           !WorldGen.InWorld((int)lamp.X/16,(int)lamp.Y/16,8))return lamp;
        var end=lamp+dir*span;
        var anchor=lamp-Corner;
        if(Collision.SolidCollision(anchor,6,6))return lamp;

        // Ordinary free-space sweep: nothing within one tile of the segment's
        // bounding box. Still require the engine's own sight test at the cap.
        if(WorldGen.InWorld((int)end.X/16,(int)end.Y/16,8)){
            var lo=Vector2.Min(lamp,end)-new Vector2(20);
            var hi=Vector2.Max(lamp,end)+new Vector2(20);
            var delta=hi-lo;
            if(!Collision.SolidCollision(lo,(int)Ceiling(delta.X),(int)Ceiling(delta.Y))&&
               Collision.CanHitLine(anchor,6,6,end-Corner,6,6)){
                occluded=false;
                return end;
            }
        }

        // Traverse all centre cell boundaries, not uniform coarse samples.
        // Centreline crossings alone miss a lens skimming a corner for less than
        // half a pixel. March both edges of the 6x6 shutter as well. These
        // six events cover every change of cell touched by a solid square.
        // The Y track also includes the raised half brick. Refine only in
        // the first offending interval, never between unrelated cells.
        float Next(float x,float d){
            if(Abs(d)<.000001f)return float.PositiveInfinity;
            float edge=(d>0?Floor(x/16)+1:Ceiling(x/16)-1)*16;
            return Max(0,(edge-x)/d);
        }
        Span<float> edges=stackalloc float[8]{
            Next(lamp.X-Radius,dir.X),Next(lamp.X,dir.X),Next(lamp.X+Radius,dir.X),
            Next(lamp.Y-Radius,dir.Y),Next(lamp.Y,dir.Y),Next(lamp.Y+Radius,dir.Y),
            Next(lamp.Y-Radius+8,dir.Y),Next(lamp.Y+Radius+8,dir.Y)
        };
        float dx=Abs(dir.X)<.000001f?float.PositiveInfinity:16f/Abs(dir.X);
        float dy=Abs(dir.Y)<.000001f?float.PositiveInfinity:16f/Abs(dir.Y);
        int knownX=-1,knownY=-1;
        bool Clear(float distance,bool force=false){
            var pos=lamp+dir*distance;
            int x=(int)pos.X/16,y=(int)pos.Y/16;
            if(!WorldGen.InWorld(x,y,8)||Collision.SolidCollision(pos-Corner,6,6))return false;
            if(!force&&x==knownX&&y==knownY)return true;
            if(!Collision.CanHitLine(anchor,6,6,pos-Corner,6,6))return false;
            knownX=x;knownY=y;
            return true;
        }
        float near=0;
        Vector2 Stop(float far){
            // Never assume globally monotonic visibility; near is the last
            // verified point in this immediately preceding substep.
            for(int trial=0;trial<6&&far-near>.09f;trial++){
                float mid=(near+far)*.5f;
                if(Clear(mid,true))near=mid;else far=mid;
            }
            return lamp+dir*Max(0,near-.08f);
        }
        if(!Clear(0,true))return lamp;
        float start=0;
        for(int k=0;k<156;k++){
            float exit=span;
            for(int i=0;i<edges.Length;i++)exit=Min(exit,edges[i]);
            float delta=exit-start;
            int steps=Math.Max(1,(int)Ceiling(delta/3));
            for(int n=0;n<steps;n++){
                float d=start+delta*((n+.5f)/steps);
                if(!Clear(d))return Stop(d);
                near=d;
            }
            if(exit>=span){
                if(!Clear(span,true))return Stop(span);
                occluded=false;return end;
            }
            for(int i=0;i<edges.Length;i++)if(edges[i]<=exit)edges[i]+=(i<3?dx:dy);
            start=exit;
        }
        return lamp+dir*near;
    }
}
