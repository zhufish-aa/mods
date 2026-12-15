using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;
namespace Aftertides;

// Tines, brooches and rising pearls use the same 14 x 14 physical box,
// pinned to three different pieces of the engraving. The unlit score is
// NEVER the firing sprite: two sheaths breathe around the written path.
internal static partial class Surge
{
    static Sigil HeadPlate(int id)=>id switch{
        13=>Sigil.DoubleReed,14=>Sigil.CourtClasp,_=>Sigil.Updrop
    };
    static Sigil Mantling(int id)=>id switch{
        13=>Sigil.Whistle,14=>Sigil.RuchedTrain,_=>Sigil.Moonbud
    };
    static Current Season(int id)=>id switch{
        13=>Current.Vein,14=>Current.Fall,_=>Current.Spill
    };
    static float Buoyancy(int id)=>id==13?-.063f:id==14?.119f:-.157f;

    // A forked reed is narrow except at the breathing foot. The court
    // cinches one edge before the other. A hollow droplet swells toward
    // the far end: read it from the pointed foot upwards, not vice versa.
    internal static void MasqueCue(Projectile shot,int id,MasquePitch p,int left,int warn)
    {
        Vector2 cam=Main.screenPosition,at=p.O-cam;
        if(!Direct(at,p.At(p.Span)-cam,158))return;
        var c=Voices[id];
        bool pedal=p.Cut is Stitch.Undertone or Stitch.AnswerPipe;
        bool bank=p.Cut is Stitch.Floodbud or Stitch.Ebbbud;
        // Underlit coral must remain legible against the red wallpaper.
        var ink=id==14?Forecast(Tint(c,Brass,.21f)):pedal?Forecast(Tint(c,Cold,.29f)):Forecast(c);
        var d=(p.At(1)-p.O).SafeNormalize(Vector2.UnitY);
        float angle=d.ToRotation();
        bool quiet=Glass.Quiet,lens=p.Lens!=0;
        int key=NoteKey(shot,774),age=warn-left;
        float u=Unit((age+1f)/warn),pull=EaseInCubic(u),rise=EaseOutExpo(u*2.17f);
        float clock=age+29*R(key),wet=clock*.037f;
        float stem=(lens?55:id==14?42:38)*(1.1f-.30f*pull);
        float veil=(.38f+.62f*Room(at,75))*rise*(bank?.73f:1);
        float gain=rise*(.78f+.22f*pull);
        bool outer=p.Cut is Stitch.Flounce or Stitch.Hem or Stitch.Evert;
        float hand=outer?1:-1;
        float bed=angle+(id==15?PI*.5f:0);
        TideFX.Stamp(Sigil.SmokePuff,at,X(stem*1.11f,stem*.87f),angle,c,.49f*veil,wet);
        if(id==13){
            // The tongue is held between a pair of lips. Its point stays
            // absent until the same tick as the live hitbox.
            TideFX.Infuse(Sigil.Whistle,at-d*(stem*.24f),X(stem*1.27f,stem*(.95f-.3f*pull)),
                angle,ink,.79f*veil,clock,.09f*(1-pull),force:.83f,motion:Current.Vein);
        }else if(id==14){
            TideFX.Infuse(Sigil.LaceCard,at-d*4,
                X(stem*(.92f+.16f*Sin(wet*4)),stem*(.99f-.44f*pull)),
                angle+hand*(1-pull)*.38f,ink,.78f*veil,clock,force:1.06f,motion:Current.Fall);
        }else{
            TideFX.Infuse(Sigil.Moonbud,at-d*4,X(stem*(.95f+.20f*pull),stem*(.86f+.21f*pull)),
                bed-.31f,ink,.88f*veil,clock,.053f*(1-pull),force:1.13f,motion:Current.Spill);
        }
        // A moving waist runs inside the warning. Only the engraving curls
        // off-axis. The dark channel refers to the actual, full At() curve,
        // not a line to the hero or a tangent extrapolation.
        Span<Vector2> outerArc=stackalloc Vector2[21];
        Span<Vector2> innerArc=stackalloc Vector2[21];
        for(int j=0;j<outerArc.Length;j++){
            float t=j/(float)(outerArc.Length-1),step=p.Span*t;
            var pos=p.At(step)-cam;
            var side=N((p.At(step+.54f)-p.At(step-.54f)).SafeNormalize(d));
            float wave=Sin(PI*t),pressure=Cos(PI*(t*2-u*2));
            float width=id switch{
                13=>5+9*wave+1.95f*Sin(16*t-clock*.12f)*wave,
                14=>7+7*wave+2.35f*pressure*wave,
                _=>5+13*wave*wave*t+1.95f*pressure*wave
            };
            width*=(1.08f-.46f*pull)*(lens?1.17f:1);
            outerArc[j]=pos-side*width;
            innerArc[j]=pos+side*width;
        }
        float exposure=gain*(id==14?.54f:lens?.64f:pedal?.59f:bank?.42f:.5f)*(.9f+.34f*pull);
        var filigree=id switch{13=>Sigil.Chanter,14=>Sigil.HibiscusTrain,_=>Sigil.Sepal};
        TideFX.Warp(filigree,outerArc,id==14?25:28,ink,exposure*.92f,wet,.06f*(1-pull),
           landscape:true,glint:1.2f*u-.09f,flex:.2f,refuge:HighRefuge,radius:64);
        if(!quiet||lens)
            TideFX.Warp(filigree,innerArc,23,ink,exposure*.75f,-wet,.05f*(1-pull),
                flipX:true,landscape:true,glint:1.2f*u-.27f,flex:.19f,refuge:HighRefuge,radius:64);
        // Preserve both shoulders even on a return curve that has folded
        // past the chord and on the reduced-motion path.
        TideFX.Trail(outerArc,5.8f-1.4f*pull,ink,exposure,-wet*.74f,.05f,false,HighRefuge,50);
        TideFX.Trail(innerArc,5.2f-1.3f*pull,ink,exposure*.86f,-wet*.79f,.053f,false,HighRefuge,50);
        if(left>3)return;
        Notice(at,3-left,c,lens?37:28,.91f,angle);
        if(left==3)
            TideFX.Spray(key,at,d*1.3f,Grain(id),c,quiet?1:3,2.45f,14,5.25f,Buoyancy(id));
    }

    internal static void MasqueHead(Projectile shot,int id,MasquePitch p,int step)
    {
        Vector2 cam=Main.screenPosition,at=shot.Center-cam;
        if(!Near(at,226))return;
        int key=NoteKey(shot,781),sample=Math.Min(p.Span,step);
        var c=Voices[id];
        var d=(p.At(sample)-p.At(sample-1)).SafeNormalize(Vector2.UnitY);
        var fluke=N(d);
        float a=d.ToRotation();
        bool quiet=Glass.Quiet,lens=p.Lens!=0;
        float clock=step+R(key)*48,glide=clock*.043f;
        var plate=HeadPlate(id);
        if(step>p.Span){
            int k=step-p.Span;
            float ash=EaseInOutQuint(k/6f),release=EaseOutExpo(k/7f);
            var ghost=at-d*(4+9*release);
            if(k==1)TideFX.Spray(key+9,at,d*1.27f,Grain(id),c,quiet?2:4,3.4f,17,6,Buoyancy(id));
            TideFX.Stamp(Grain(id),ghost,X(22+21*release,17-6*release),a+.43f*release,
                Forecast(c),.55f*Room(ghost),glide,ash);
            return;
        }
        float gift=1-EaseOutExpo((step-1)/9f),stretch=id==13?48:id==14?47:lens?40:36;
        float width=stretch*(1+.24f*gift);
        float height=id switch{
            13=>31+2.9f*Cos(clock*.45f),
            14=>32+3.1f*Cos(clock*.29f),
            _=>30+2.7f*Cos(clock*.22f)
        };
        // Measured first moments of the bright facet after 17.5% padding.
        float pivot=id==13?.253f:id==14?.248f:.274f;
        var shoulder=at-d*(pivot*width);
        Span<Vector2> wake=stackalloc Vector2[18];
        // Do not wash out the loop in the clasp or the dark bore of a
        // reed by painting a second bright wake under the actual head.
        int count=p.Imprint(wake,step,cam,width*(id==15?.69f:.58f));
        if(count>=2){
            var spine=wake[..count];
            var breath=Forecast(c);
            float room=Room(Vector2.Lerp(spine[0],spine[^1],.41f),64);
            float reach=EaseOutExpo(count/19f);
            float advance=Fract(glide*.95f);
            float broad=height*(id==14?1.13f:id==15?.86f:.73f)*reach;
            // A returning pleat, collapsing loop of water or two vibrating
            // reeds. A non-monotone silk path still carries its lit thread.
            TideFX.Trail(spine,broad*.64f,breath,.65f*room,-glide,.03f,false,HighRefuge,41);
            if(count>=4&&!quiet){
                var mask=id==15?Sigil.Updrop:Mantling(id);
                TideFX.Warp(mask,spine,broad,breath,.64f*room,glide*.89f,.052f,true,true,
                    refuge:HighRefuge,radius:54,landscape:true,glint:advance,flex:id==14?.23f:.138f);
                if(id==13||id==14){
                    float sign=p.Cut is Stitch.Flounce or Stitch.Hem?1:-1;
                    for(int i=0;i<count;i++){
                        float b=i/(float)(count-1);
                        float phase=(id==14?8.9f:13.1f)*b-clock*(id==14?.23f:.37f);
                        spine[i]+=fluke*(sign*(id==14?8f:4.3f)*Sin(PI*b)*(1+.42f*Sin(phase)));
                    }
                    TideFX.Trail(spine,broad*.22f,c,.57f*room,-glide*.8f,.08f,false,HighRefuge,41);
                }
            }
        }
        // L1 under the striking facet. The L3 glint is pinned at the true
        // centre, not aligned to the bounding box of the tassels.
        TideFX.Stamp(Sigil.SmokePuff,shoulder,X(width*1.16f,34),a,c,.91f,glide);
        TideFX.Infuse(plate,shoulder,X(width,height),a,c,1,clock,
            force:id==13?.74f:id==14?.93f:1,motion:Season(id));
        TideFX.Stamp(Sigil.SharpSpark,at,X(id==13?15:13,id==13?10:12),a,c,1,-glide);
        Peak(at,step-1,c,lens?48:37,.88f);
        if(step==1)
            TideFX.Spray(key,at,d*2.43f,Grain(id),c,quiet?2:lens?7:4,3.69f,19,7,Buoyancy(id));
        else if(!quiet&&(step+(key&7))%(lens?4:8)==0)
            TideFX.Spray(key+step,shoulder-d*5,-d*1.4f+fluke*1.1f*S(key+step),
                Grain(id),c,1,1.93f,13,4.4f,Buoyancy(id));
    }
}
