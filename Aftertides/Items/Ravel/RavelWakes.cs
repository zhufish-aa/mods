using System;
using Microsoft.Xna.Framework;
using static System.MathF;

namespace Aftertides;

internal static class RavelWakes
{
    // Draw the broad head first so the shared strand thins into the wake.
    // Coordinates are relative to the wearer's centre, in the local basis of
    // the completed action. The moving focal point is common; the topology,
    // release and amount of unoccupied space belong to each profession.
    internal static float Reach(float tuck,float open,float release)=>26-2.8f*tuck+1.7f*open-6.5f*release;
    internal static void Weave(Span<Vector2> points,int school,int hand,float tuck,float open,float release)
    {
        float rate=hand>0?1.37f:.82f;
        float time=rate*(tuck-.92f*open-.45f*release);
        float reach=Reach(tuck,open,release);
        float extent=(8.8f-3.4f*tuck+8.3f*open)*(1-.44f*release);
        float swing=hand*(.16f+.23f*time);
        float cos=Cos(swing),sin=Sin(swing);
        for(int i=0;i<points.Length;i++)
        {
            float u=i/(float)(points.Length-1);
            float x,y;
            switch(school)
            {
                case 0: // Two jaws pinch, then show the ivory of the lower tooth.
                    x=1-1.97f*u+.13f*Sin(3*PI*u+time);
                    y=hand*(.15f+(.74f+.17f*open)*Sin(PI*u)+.08f*Sin(3*PI*u-.22f));
                    break;
                case 1: // An eye of interlaced shuttles, moving off its midpoint.
                    x=.98f-1.98f*u+.058f*Cos(PI*u+time);
                    y=hand*(.65f*Sin(Tau*u+.68f*time)+.22f*Cos(PI*u-.12f));
                    break;
                case 2: // Two free corners turning out from the spine.
                    x=.43f*Sin(1.26f*PI*u+.3f*time)-.29f+.77f*u;
                    y=hand*(1.18f-1.13f*u+.1f*Sin(PI*u-.66f*time));
                    break;
                default: // Two staggered, tapering whale voices, never a full ring.
                    float v=(.54f+time+.24f*hand+2.8f*u+.74f*u*u)*hand;
                    x=Cos(v)*(.91f-.29f*u);
                    y=Sin(v)*(1+.17f*u)+hand*.1f*u*Sin(6*u+time);
                    break;
            }
            // Fold the lateral wings around the garment instead of hiding
            // their pinch point inside the breastplate. Softly roll the
            // furthest tips back within the 32 px negative-space reserve.
            var point=new Vector2(reach+.68f*extent*(x*cos-y*sin),extent*(x*sin+y*cos));
            float radius=point.Length();
            if(radius>28)point*=((28+3.95f*(1-Exp((28-radius)/3.95f)))/radius);
            points[i]=point;
        }
    }
}
