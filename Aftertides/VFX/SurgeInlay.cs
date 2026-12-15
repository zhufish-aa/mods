using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal static partial class Surge
{
    // A reflection scans actual engraving, not a shimmering overlay.
    // The rigid basis is shared with the dry socket chart: no liquid
    // displacement, and the bright specular goes across the recesses only.
    static void Inlay(Sigil mask,Vector2 center,Vector2 size,float roll,bool mirror,
        Spectrum hue,float alpha,float age,float melt,float glint)
    {
        if(alpha<.005f||melt>=1||size.X<1||size.Y<1||!Near(center,Max(size.X,size.Y)+17))return;
        var delta=N(U(roll))*size.Y;
        Span<Vector2> edge=stackalloc Vector2[15];
        for(int i=0;i<edge.Length;i++)edge[i]=center+delta*(i/14f-.5f);
        TideFX.Warp(mask,edge,size.X,hue,alpha,age*.021f,melt,
            flipX:mirror,glint:glint);
    }

}

