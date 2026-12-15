using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;

namespace Aftertides;

// An unarmed prediction has a pointed leading edge and a longer receding
// tail. Use Trail's exact bevels, UVs, gradients, visibility protection,
// caps, batching and shader. This is an opt-in profile: it must NOT weaken
// a live beam, or pull a projectile's threat core behind its hitbox.
internal static partial class TideFX
{
    internal static void Wisp(ReadOnlySpan<Vector2> path,float width,Spectrum color,
        float alpha,float scroll=0,float dissolve=0,Vector2? refuge=null,
        float radius=0,float shoulder=.285f)
    {
        if(!float.IsFinite(shoulder))return;
        int mark=tick==Main.GameUpdateCount?top:0;
        Trail(path,width,color,alpha,scroll,dissolve,false,refuge,radius);
        // No change to a previous ribbon on invalid inputs or saturation.
        // The first successful call per tick may have reset both cursors.
        if(tick!=Main.GameUpdateCount||top!=mark+1)return;
        int first=entries[mark].head,last=cursor-2;
        float range=page[last].TextureCoordinate.X*Math.Clamp(shoulder,.08f,.53f);
        if(range<.00001f)return;
        for(int i=first;i<last;i+=2){
            ref var l=ref page[i];
            ref var r=ref page[i+1];
            float u=l.TextureCoordinate.X/range;
            if(u>=1)break;
            // A narrow quill at the tip, with continuous slope as it
            // becomes a rounded brush. Position on the axis is unchanged.
            float arc=u*(1.18f+u*(.64f-.82f*u));
            var pull=(r.Position-l.Position)*(.5f*(1-arc));
            l.Position+=pull;r.Position-=pull;
            var tint=l.Color;
            tint.A=(byte)(tint.A*(.35f+.65f*arc));
            l.Color=r.Color=tint;
        }
    }
}

