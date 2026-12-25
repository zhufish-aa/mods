using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static System.MathF;
namespace Aftertides;

internal static class VFXEasing
{
    internal static float Unit(float x)=>Math.Clamp(x,0f,1f);
    internal static float EaseInCubic(float x){x=Unit(x);return x*x*x;}
    internal static float EaseOutExpo(float x)=>x>=1?1:1-Pow(2,-10*Max(0,x));
    internal static float EaseOutBack(float x){float a=Unit(x)-1;return 1+a*a*(2.70158f*a+1.70158f);}
    internal static float EaseInOutQuint(float x)
    {
        float t=2*Unit(x);
        return x<.5f?.5f*Pow(t,5):1-.5f*Pow(2-t,5);
    }
}

// UVs are measured on the path, never indexed by elapsed frames. Insert a quadratic
// bevel at each inner knot, then pull both sides toward the bevel at tight turns.
// Zero-length samples are common when the simulation advances slower than the GPU.
internal static class PrimitiveTrail
{
    internal const int Samples=80,MaxVertices=Samples*6+8;
    static Vector2 Unit(Vector2 v)=>v.LengthSquared()>.0001f?v/Sqrt(v.LengthSquared()):Vector2.Zero;
    internal static bool Finite(Vector2 v)=>float.IsFinite(v.X)&&float.IsFinite(v.Y);
    static Vector2 Right(Vector2 v)=>new(-v.Y,v.X);

    internal static int Write(ReadOnlySpan<Vector2> path,float width,Spectrum s,float intensity,float flow,
        bool beam,Span<VertexPositionColorTexture> buffer,Vector2? refuge=null,float radius=0,bool sharpEnds=false)
    {
        Span<Vector2> p=stackalloc Vector2[Samples];
        int n=0;
        for(int j=0;j<path.Length&&n<Samples;j++){
            if(!Finite(path[j]))return 0;
            if(n==0||Vector2.DistanceSquared(p[n-1],path[j])>.08f)p[n++]=path[j];
        }
        if(n<2)return 0;
        Span<Vector2> q=stackalloc Vector2[Samples*3+4];
        int c=0;
        q[c++]=p[0];
        for(int j=1;j<n-1;j++){
            Vector2 l=p[j-1]-p[j],r=p[j+1]-p[j];
            float scale=Min(width*.93f,Min(l.Length(),r.Length())*.26f);
            float bend=Vector2.Dot(Unit(l),Unit(r));
            if(bend<-.89f||scale<.018f){q[c++]=p[j];continue;}
            l=Unit(l)*scale;r=Unit(r)*scale;
            q[c++]=p[j]+l;
            q[c++]=p[j]+(l+r)*.25f;
            q[c++]=p[j]+r;
        }
        q[c++]=p[n-1];
        // Very long two-point rays also need room to breathe across their width.
        if(c==2){
            int segments=Math.Clamp((int)(Vector2.Distance(p[0],p[1])/21f),3,44);
            for(int i=1;i<=segments;i++)q[i]=Vector2.Lerp(p[0],p[1],(float)i/segments);
            c=segments+1;
        }
        Span<float> len=stackalloc float[Samples*3+4]; len[0]=0;
        for(int i=1;i<c;i++)len[i]=len[i-1]+(q[i]-q[i-1]).Length();
        if(!float.IsFinite(len[c-1])||len[c-1]<.05f)return 0;
        float inverse=1f/len[c-1],rate=1f/Math.Clamp(width*6.6f,48,216);
        // The cutting edge lies at the actual head. Shape its first arc length
        // into a rolled shoulder rather than capping the ribbon with a flat edge.
        float shoulder=(beam||sharpEnds)?0:Min(width*.43f,len[c-1]*.048f);
        if(shoulder>.03f){
            Vector2 head=q[0];
            float reach=Min(shoulder,len[1]*.83f);
            Vector2 dir=Unit(q[1]-head);
            for(int i=c-1;i>=1;i--){q[i+3]=q[i];len[i+3]=len[i];}
            len[1]=.13f*reach;len[2]=.44f*reach;len[3]=reach;
            for(int i=1;i<4;i++)q[i]=head+dir*len[i];
            c+=3;
        }
        Vector2 last=Right(Unit(q[1]-q[0]));
        for(int i=0;i<c;i++){
            float t=len[i]*inverse;
            Vector2 a=i==0?Unit(q[1]-q[0]):Unit(q[i]-q[i-1]);
            Vector2 b=i==c-1?a:Unit(q[i+1]-q[i]);
            float dot=Vector2.Dot(a,b);
            Vector2 normal=Right(Unit(a+b));
            if(normal==Vector2.Zero)normal=last;
            if(Vector2.Dot(normal,last)<0)normal=-normal;
            last=normal;
            float bevel=.23f+.77f*Sqrt(Max(0,.5f+dot*.5f));
            float sinPi=Sin(t*MathF.PI);
            float wake=sharpEnds?Pow(Max(0,sinPi),.68f):beam?.78f+.22f*sinPi:Pow(Max(0,1-t),.73f)*(1+.11f*Sin(6.3f*t));
            if(!beam&&!sharpEnds&&shoulder>.03f&&len[i]<shoulder){
                float r=1-len[i]/shoulder;
                wake*=Sqrt(Max(0,1-r*r));
            }
            float rip=sharpEnds?(1+.035f*Sin(t*6.283f-flow*4.5f)):(1+.08f*Sin(len[i]*.082f+flow*6.283f)+.04f*Cos(len[i]*.20f-flow*12.56f));
            Vector2 side=normal*(.76f*width*bevel*wake*rip);
            Color dye=sharpEnds?Color.Lerp(s.Edge,s.Body,.35f+.65f*Max(0,sinPi)):Color.Lerp(s.Body,s.Edge,(beam?.075f:.64f)*t*t);
            if(sharpEnds&&sinPi>.5f)dye=Color.Lerp(dye,s.Core,.32f*(sinPi-.5f)*2f);
            else if(t<.1f&&!beam&&!sharpEnds)dye=Color.Lerp(dye,s.Core,.34f*(1-t*10));
            // Only shade the foreground layer through a protected subject. The
            // actual danger axis stays present at every point along the stroke.
            float gain=refuge.HasValue&&radius>0&&Finite(refuge.Value)
                ?(radius>=97f?.27f:.39f)+(radius>=97f?.73f:.61f)*VFXEasing.EaseInOutQuint(Vector2.Distance(q[i],refuge.Value)/radius):1;
            float alphaCurve=sharpEnds?Pow(Max(0,sinPi),.42f):(beam?1:1-.8f*t*t);
            dye.A=(byte)(255*intensity*gain*alphaCurve);
            buffer[i*2]=new(new Vector3(q[i]-side,0),dye,new Vector2(len[i]*rate,0));
            buffer[i*2+1]=new(new Vector3(q[i]+side,0),dye,new Vector2(len[i]*rate,1));
        }
        return c*2;
    }
}
