using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

public abstract partial class WakeFigure
{
    // Used on confirmed contacts only. The ordinary school can hit with a
    // rounded tip even where XNA's line-boundary test alone has no crossing.
    static bool SounderStruck(Vector2 corner,Vector2 size,Vector2 a,Vector2 b,float gauge){
        var far=corner+size;
        float along=0;
        return Lead.Lip(a,gauge,corner,far)||Lead.Lip(b,gauge,corner,far)||
            (Vector2.DistanceSquared(a,b)>.0001f&&
             Collision.CheckAABBvLineCollision(corner,size,a,b,gauge,ref along));
    }
}

public sealed partial class WakeFriend
{
    // Lift a curved rib from the strike itself, not from the minion's AI focus.
    // Head first for PrimitiveTrail. Zero displacement on the orthogonal axis
    // at either end makes every segment advance monotonically along its chord.
    internal static void Unfurl(Span<Vector2> rib,Vector2 anchor,Vector2 axis,
        float length,float bulge,float curl){
        var normal=new Vector2(-axis.Y,axis.X);
        for(int i=0;i<rib.Length;i++){
            float u=1f-i/(float)(rib.Length-1);
            float back=4*u*(1-u)*(bulge+curl*(2*u-1));
            rib[i]=anchor+axis*(length*u)+normal*back;
        }
    }

    // 0: plumb, 1: throw, 2: tight turn, 3: long return.
    // The ordinary queue already has a contracted mass and impact courtesy;
    // a commanded fish is drawn in its existing personal courtesy scope.
    internal static void SounderReply(Vector2 site,Vector2 strike,int elapsed,
        float mass,int seed,int phrase=0){
        int end=phrase==0?12:10;
        if((uint)elapsed>=end)return;
        bool quiet=Glass.Quiet;
        var d=strike.SafeNormalize(Vector2.UnitX);
        float handed=(d.X<0?-1:1)*(phrase==2?-1:1);
        var n=new Vector2(-d.Y,d.X)*handed;
        var anchor=site-d*(2*mass);
        float cover=CuePocket.Current?CuePocket.Amount(site):0;
        float size=mass*(quiet?.82f:1f);
        float gain=(quiet?.62f:1f)*(1-.42f*cover);
        float t=elapsed/(float)(end-1);
        float open=EaseOutExpo((elapsed+1)/11f);
        float recall=EaseInOutQuint((t-.21f)*1.37f);
        float tail=EaseInCubic(t);
        float dye=elapsed+.35f*phrase;
        var high=phrase>=2?SoundingBlue:SoundingGold;
        var low=phrase>=2?SoundingGold:SoundingBlue;
        float reach=phrase switch{1=>29,2=>19,3=>37,_=>22};
        float recoil=phrase==2?.62f:phrase==3?.31f:.46f;
        var axis=(d+n*recoil).SafeNormalize(d);
        float strength=(1-recall)*gain;
        float shear=EaseOutBack((elapsed+1)/6f);
        var keel=anchor+(d*5-n*3)*size*tail;
        // The dark half of the fold is laid first on the upstream side.
        TideFX.Stamp(Sigil.SmokePuff,keel-d*(3*open),new Vector2(21+13*open,13+9*open)*size,
            d.ToRotation()-handed*tail*.37f,low,.49f*strength,.13f*elapsed,.11f+tail*.88f);
        Span<Vector2> rib=stackalloc Vector2[7];
        Unfurl(rib,keel,axis,(4+reach*open)*size,handed*size*(1.9f+5*shear),
            handed*size*(2f*tail-3f*open));
        // Two voices folded along the same live cut: a thin continuous edge
        // and an etched vane that breaks earlier than the wake behind it.
        TideFX.Trail(rib,(4.1f+4.4f*shear)*size,low,.56f*strength,-dye*.127f,.10f+.85f*tail);
        TideFX.Surfing(Sigil.ChoirKeel,rib,(14+7*shear)*size,high,
            .79f*strength,dye*1.22f,.06f+.9f*tail,false,handed<0,.93f,.25f,Current.Vein);
        if(elapsed<3)
            TideFX.Flash(site,(phrase==0?23:28)*size,high,elapsed,.78f*gain);
        if(elapsed>=1){
            float release=EaseOutExpo(elapsed/14f);
            var back=(d*.45f-n*(.94f-.3f*release)).SafeNormalize(-n);
            var foot=anchor+n*(1.6f*size)-d*(size*(2+8*tail));
            Unfurl(rib,foot,back,(2+reach*.74f*release)*size,-handed*(2.6f+1.8f*release)*size,
                handed*(1.8f-2.6f*tail)*size);
            TideFX.Surfing(Sigil.ChoirGear,rib,(9+10*release)*size,low,
                .58f*gain*(1-tail),-dye*.81f,.1f+.87f*tail,true,handed>=0,.79f,.38f,Current.Breaker);
        }
        if(elapsed==0){
            TideFX.Spray(seed,site,d*(size*2.6f)+n*1.38f,Sigil.SharpSpark,high,
                CuePocket.Loose(site,phrase==0?3:4),2.1f,10,4.1f*size,.14f);
            if(!quiet&&cover<.52f)
                TideFX.Spray(seed+1,site,-n*1.8f-d*.27f,Sigil.Foam,low,
                    2,1.4f,9,4.5f*size,.16f);
        }
    }
}
