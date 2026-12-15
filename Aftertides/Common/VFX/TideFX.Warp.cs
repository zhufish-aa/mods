using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static System.MathF;

namespace Aftertides;

internal static partial class TideFX
{
    // Adjacent inlay strips must share their edge, texture lookup and noise
    // phase bit-for-bit. Only the three-stop material changes across the seam.
    static void WarpRow(int start,Vector2 a,Vector2 b,float u,float end,float v,Color pigment,byte value,bool landscape)
    {
        pigment.A=value;
        var left=landscape?new Vector2(v,u):new Vector2(u,v);
        var right=landscape?new Vector2(v,end):new Vector2(end,v);
        page[start]=new VertexPositionColorTexture(new Vector3(a,0),pigment,left);
        page[start+1]=new VertexPositionColorTexture(new Vector3(b,0),pigment,right);
    }
    // Bind an etched mask to an ordered screen-space spine instead of stretching
    // a rectangular billboard across a curved attack. The first sample is the
    // mask's upper edge (lower for reversed). Width uses Stamp's convention:
    // the central 65% of the texture, NOT the padded card. The caller may
    // conservatively scissor empty side margins of tall/narrow masks.
    // Landscape swaps UV axes, not strip winding or the measured padding.
    // To map a right-facing head to the first sample with dorsal side above,
    // use reversed, flipX and landscape together.
    internal static void Warp(Sigil shape,ReadOnlySpan<Vector2> spine,float width,
        Spectrum hue,float alpha,float scroll=0,float dissolve=0,bool reversed=false,
        bool flipX=false,float halfU=.354f,Vector2? refuge=null,float radius=0,
        Spectrum? left=null,Spectrum? right=null,float bevel=.015625f,bool landscape=false,
        float? glint=null,float flex=0)
    {
        int n=spine.Length;
        bool inlay=left.HasValue||right.HasValue;
        bool gliding=!inlay&&glint.HasValue&&float.IsFinite(glint.Value+flex);
        float wave=glint.GetValueOrDefault();
        int strips=inlay?3:1, stride=(n+2)*2;
        if(n<2||n>PrimitiveTrail.Samples||!float.IsFinite(width+halfU+bevel)||width<.5f||
            !Ready(stride*strips,alpha,scroll,dissolve))return;
        if(top>Capacity-strips){Overflow++;return;}
        var chord=spine[n-1]-spine[0];
        float distance=chord.Length();
        if(!float.IsFinite(distance)||distance<.5f)return;
        chord/=distance;
        // Use parallel ribs. At the guard of a broad sword the radius of
        // curvature can be smaller than the quillons, so per-vertex normals
        // would criss-cross, fold the UVs and leave a bright triangular seam.
        float length=0;
        for(int i=1;i<n;i++){
            var step=spine[i]-spine[i-1];
            if(Vector2.Dot(step,chord)<-.01f)return; // split a returning path into monotone sections
            length+=step.Length();
        }
        if(!float.IsFinite(length)||length<.5f)return;

        const float coverage=.65f,margin=.025f;
        float half=Math.Clamp(halfU,.04f,.5f);
        var cross=new Vector2(chord.Y,-chord.X)*(Min(width,2200)*half/coverage);
        // Preserve left/right orientation on a bottom-to-top input spine.
        float dir=flipX!=reversed?-half:half;
        var pad=chord*(length*margin/coverage);
        bool dim=refuge.HasValue&&radius>0&&PrimitiveTrail.Finite(refuge.Value);
        Vector2 protectedPoint=refuge.GetValueOrDefault();
        // Left and right are always in *source* space; reversing the mapping
        // does not swap the materials on a wave's two faces.
        Spectrum firstFlank=(dir<0?right:left)??hue, lastFlank=(dir<0?left:right)??hue;
        float ratio=Math.Clamp(bevel,.00390625f,half-.00390625f)/half;
        Vector2 rib=cross*ratio;
        float narrow=dir*ratio;
        float intensity=255*VFXEasing.Unit(alpha);
        float advance=0;
        for(int i=-1;i<=n;i++){
            Vector2 point;
            float v;
            if(i<0){point=spine[0]-pad;v=.5f-coverage*.5f-margin;}
            else if(i==n){point=spine[n-1]+pad;v=.5f+coverage*.5f+margin;}
            else{
                point=spine[i];
                if(i>0)advance+=Vector2.Distance(point,spine[i-1]);
                v=.5f+coverage*(advance/length-.5f);
            }
            if(reversed)v=1-v;
            float gain=dim?.36f+.64f*VFXEasing.EaseInOutQuint(Vector2.Distance(point,protectedPoint)/radius):1;
            int row=cursor+2*(i+1);
            byte value=(byte)(intensity*gain);
            if(inlay){
                Vector2 a=point-rib,b=point+rib;
                WarpRow(row,point-cross,a,.5f-dir,.5f-narrow,v,firstFlank.Body,value,landscape);
                WarpRow(row+stride,a,b,.5f-narrow,.5f+narrow,v,hue.Body,value,landscape);
                WarpRow(row+2*stride,b,point+cross,.5f+narrow,.5f+dir,v,lastFlank.Body,value,landscape);
            }else if(gliding){
                // Pulse travels through the material in path space. Its
                // leading ridge and delayed contraction keep the eye/hinge
                // pinned over the first 40% of the stroke. No second card.
                float along=(reversed?.825f-v:v-.175f)/coverage;
                float at=along-wave;
                float flash=Max(0,1-at*at*28);
                float fall=Max(0,1-(at+.217f)*(at+.217f)*17);
                float traction=VFXEasing.EaseInOutQuint((along-.4f)/.29f);
                var shell=cross*(1+Math.Clamp(flex,0,.25f)*traction*(flash-.51f*fall));
                Color glintColor=Color.Lerp(hue.Body,hue.Core,.74f*flash*flash);
                WarpRow(row,point-shell,point+shell,.5f-dir,.5f+dir,v,glintColor,value,landscape);
            }else WarpRow(row,point-cross,point+cross,.5f-dir,.5f+dir,v,hue.Body,value,landscape);
        }
        Vector4 flow=new(scroll,Max(0,dissolve),0,0);
        if(inlay){
            entries[top++]=new(shape,cursor,stride,firstFlank,flow,.93f,1);
            entries[top++]=new(shape,cursor+stride,stride,hue,flow,.93f,1);
            entries[top++]=new(shape,cursor+2*stride,stride,lastFlank,flow,.93f,1);
        }else entries[top++]=new(shape,cursor,stride,hue,flow,.93f,1);
        cursor+=strips*stride;
    }
}

