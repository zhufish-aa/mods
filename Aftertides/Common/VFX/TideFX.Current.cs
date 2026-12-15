using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static System.MathF;

namespace Aftertides;

// The value is also the stream index in VFXShaders.fx. Clock is measured in
// simulation ticks, not render frames and NOT derived from frame-to-frame dt.
internal enum Current { Breaker, Fall, Spill, Vein }

internal static partial class TideFX
{
    // A local displacement field acts BEFORE the film is skinned to its spine.
    // Stay in source space so that reversing a bank cannot reverse gravity.
    static Vector2 PullBack(float u,float v,float ticks,float force,Current motion)
    {
        float t=ticks*.163f;
        float x=u-.5f,y=v-.5f;
        float a=Sin(10*x+8*y-t*.79f);
        float b=Cos(19*y+13*x+t*1.21f);
        if(motion==Current.Breaker){
            // Curl about the foam hollow; the hook overtakes the swell beneath
            // it, while the opposite side of the wave pushes water upward.
            float sway=Sin(t*.8f-3*y), lip=VFXEasing.Unit(.54f-y*2);
            float r=Sqrt(x*x+y*y);
            float roller=(.347f*Sin(t-3*r)-.153f*Cos(t*1.48f+2*x))*lip;
            float c=Cos(roller),s=Sin(roller);
            float billow=(.031f*sway+.011f*b)*(.66f+.34f*Cos(x*11));
            float chirp=.023f*Sin(x*12+t*1.27f)*lip;
            x=c*x-s*y-x+billow;
            y=s*(u-.5f)+c*y-y+chirp+.014f*a;
        }else if(motion==Current.Fall){
            float loose=.2f+.8f*VFXEasing.Unit(.51f+1.57f*y);
            x=(.027f*Sin(11*y-t)+.016f*a)*loose;
            y=.018f*Sin(t*.91f-11*x-8*y)+.008f*b;
        }else if(motion==Current.Spill){
            float breath=.018f*Sin(t-13*x);
            y=(.021f*a+.023f*Sin(10*x-t*1.32f))*(.7f+.29f*Cos(y*13));
            x=breath+.008f*b;
        }else{
            // Base of a quill or a spanning vein is held firm. Barbs lag.
            float hang=VFXEasing.Unit(.5f+1.8f*x);
            x=(.018f*Cos(7*x+5*y-t)+.004f*b)*hang;
            y=(.038f*Sin(9*x-3*y-t*.89f)+.008f*a)*hang;
        }
        return new(u+x*force,v+y*force);
    }
    static Vector2 Skin(ReadOnlySpan<Vector2> spine, Vector2 cross,bool reversed,Vector2 uv)
    {
        float k=(((reversed?.5f-uv.Y:uv.Y-.5f)/.65f)+.5f)*(spine.Length-1);
        int slot=Math.Clamp((int)k,0,spine.Length-2);
        return Vector2.Lerp(spine[slot],spine[slot+1],k-slot)+cross*(uv.X-.5f);
    }
    // Emit actual spray from a painted socket; do not emit from the centre or
    // a frame-sized bounding box. Same skin and current as Surfing below.
    internal static Vector2 SurfAnchor(Vector2 uv,ReadOnlySpan<Vector2> spine,float width,float clock,
        bool reversed=false,bool flipX=false,float force=1,Current motion=Current.Breaker){
        if(spine.Length<2)return Vector2.Zero;
        var direction=spine[^1]-spine[0];
        float d=direction.Length();
        if(d<.5f||!float.IsFinite(d))return spine[0];
        var cross=new Vector2(direction.Y,-direction.X)*((flipX!=reversed?-1:1)*Min(width,2200)/(.65f*d));
        return Skin(spine,cross,reversed,PullBack(uv.X,uv.Y,clock,Math.Clamp(force,0,1.2f),motion));
    }
    internal static void Surfing(Sigil shape,ReadOnlySpan<Vector2> spine,float width,Spectrum hue,
        float alpha,float clock,float dissolve=0,bool reversed=false,bool flipX=false,float force=1,
        float halfU=.354f,Current motion=Current.Breaker)
    {
        int samples=spine.Length;
        if(samples<2||samples>PrimitiveTrail.Samples||!float.IsFinite(width+force+halfU)||
            width<.5f||dissolve>=1||alpha<.004f)return;
        var chord=spine[^1]-spine[0];
        float distance=chord.Length();
        if(!float.IsFinite(distance)||distance<.5f)return;
        for(int k=1;k<samples;k++)
            if(!PrimitiveTrail.Finite(spine[k])||Vector2.Dot(chord,spine[k]-spine[k-1])<-.01f)return;
        width=Min(width,2200);
        int columns=Math.Clamp((int)(width/14f)+3,5,18);
        int bands=Math.Clamp((int)(distance/13f)+5,6,25);
        int strips=2*(columns+1)*bands+2*(bands-1);
        // Entries always refer to complete strips. Never draw a broken half.
        if(!Ready(strips,alpha,clock,dissolve))return;
        var cross=new Vector2(chord.Y,-chord.X)*((flipX!=reversed?-1:1)*width/(.65f*distance));
        Color pigment=hue.Body;
        pigment.A=(byte)(255*VFXEasing.Unit(alpha));
        force=Math.Clamp(force,0,1.2f);
        // Include the dark gutter of the advected samples on either side.
        float half=Math.Clamp(halfU+.02f,.08f,.49f);
        Span<VertexPositionColorTexture> prior=stackalloc VertexPositionColorTexture[19];
        int index=cursor;
        for(int row=0;row<=bands;row++){
            float v=.125f+.75f*row/bands;
            for(int col=0;col<=columns;col++){
                float u=.5f+half*(2f*col/columns-1);
                var point=Skin(spine,cross,reversed,PullBack(u,v,clock,force,motion));
                var fresh=new VertexPositionColorTexture(new Vector3(point,0),pigment,new(u,v));
                if(row>0){
                    // Degenerate connectors mean adjacent strips neither bridge
                    // diagonally nor cost a second GPU submission.
                    if(col==0&&row>1){
                        page[index]=page[index-1];index++;
                        page[index++]=prior[0];
                    }
                    page[index++]=prior[col];
                    page[index++]=fresh;
                }
                prior[col]=fresh;
            }
        }
        entries[top++]=new(shape,cursor,index-cursor,hue,new Vector4(clock,Max(0,dissolve),force,-1-(int)motion),.93f,1);
        cursor=index;
    }

    // Flat source art bound to a bending mesh. For narrow skins let a caller
    // pass its own arc; this convenience handles isolated motifs.
    internal static void Infuse(Sigil shape,Vector2 center,Vector2 size,float angle,Spectrum hue,
        float alpha,float clock,float dissolve=0,bool flipX=false,float force=1,Current motion=Current.Spill){
        if(!PrimitiveTrail.Finite(center)||!PrimitiveTrail.Finite(size)||size.X<.5f||size.Y<.5f||
            !float.IsFinite(angle)||!InRange(center,Max(size.X,size.Y)))return;
        var down=new Vector2(-Sin(angle),Cos(angle))*(size.Y*.5f);
        Span<Vector2> axis=stackalloc Vector2[2]{center-down,center+down};
        Surfing(shape,axis,size.X,hue,alpha,clock,dissolve,false,flipX,force,.36f,motion);
    }
}
