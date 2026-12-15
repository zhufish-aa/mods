using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal static partial class Surge
{
    // The local root and tip belong to the normalized grayscale mask, not
    // its centre. Their coordinates use the same 256px chart as Fitting.
    // Re-solve the root AFTER flow so a membrane, petal or flame stays
    // attached while the distant nib reaches and sheds independently.
    static Vector2 Ply(Sigil shape,Vector2 root,Vector2 pivot,Vector2 nib,
        Vector2 size,float angle,bool mirror,Spectrum color,float alpha,float age,
        float force,float dissolve=0,Current motion=Current.Vein)
    {
        if(size.X<1||size.Y<1||alpha<.005f||dissolve>=1||!Near(root,Max(size.X,size.Y)*1.42f+54))return root;
        var x=U(angle);
        var y=N(x);
        float kick=Min(size.X*.086f,size.Y*.14f)*force*(mirror?-1:1);
        float phase=age*.176f;
        Span<Vector2> stem=stackalloc Vector2[7];
        for(int i=0;i<stem.Length;i++){
            float f=i/6f;
            float bend=kick*Sin(f*PI)*Sin(phase-f*3.44f);
            stem[i]=root+y*((f-.5f)*size.Y)+x*bend;
        }
        var shift=root-TideFX.SurfAnchor(pivot/256f,stem,size.X,age,false,mirror,force,motion);
        for(int i=0;i<stem.Length;i++)stem[i]+=shift;
        TideFX.Surfing(shape,stem,size.X,color,alpha,age,dissolve,false,mirror,force,motion:motion);
        return TideFX.SurfAnchor(nib/256f,stem,size.X,age,false,mirror,force,motion);
    }

}

