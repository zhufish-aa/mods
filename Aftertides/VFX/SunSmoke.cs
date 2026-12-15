using System;
using Terraria;
using Microsoft.Xna.Framework;
using static Aftertides.SunMark;
using static Aftertides.Filigree;
using static Aftertides.VFXEasing;
using static System.MathF;

namespace Aftertides;

internal static class Aureole
{
    internal static readonly Spectrum Midnight=new(new Color(13,24,56),new Color(41,73,121),new Color(149,195,231));
    internal static readonly Spectrum Summer=new(new Color(56,20,31),new Color(255,146,35),new Color(255,251,207));
    internal static readonly Spectrum Winter=new(new Color(15,27,78),new Color(47,237,255),new Color(237,255,255));
    internal static readonly Spectrum Sulfur=new(new Color(63,14,25),new Color(255,91,32),new Color(255,224,136));
    internal static readonly Spectrum Pearl=new(new Color(35,22,46),new Color(239,184,113),new Color(255,255,243));
    // The black mouth precedes the molten rim. The solar figure, corona
    // and lens spin independently so a still camera never freezes the cast.
    internal static void Eye(Vector2 center,int dt,int life,float size,bool lunar,float clock,int key){
        float u=Unit((dt+36)/36f);
        float mask=EaseInCubic(u);
        float breakage=EaseInOutQuint((dt-life+5)/27f);
        float go=EaseOutExpo(dt/20f);
        float r=size*(.28f+.52f*mask+.47f*go)*(1+.041f*Cos(clock*6.31f));
        float gain=(.3f+.69f*u)*(1-breakage);
        if(gain<.003f||dt< -36)return;
        var hue=lunar?Summer:Aureate;
        TideFX.Stamp(Sigil.SmokePuff,center,new(r*1.27f,r*1.18f),clock*.46f,Soot,.72f*gain,-clock,.18f+breakage);
        TideFX.Stamp(lunar?Sigil.Aphelion:Sigil.Noctant,center,new(r*1.22f),-clock*.37f,Midnight,.91f*gain,clock*.37f,breakage);
        TideFX.Stamp(lunar?Sigil.Aphelion:Sigil.Noctant,center,new(r),clock*.67f,hue,gain,-clock*.83f,breakage);
        TideFX.Stamp(Sigil.Aphelion,center,new(r*.79f,r*.75f),-clock*.97f,Summer,gain*(.47f+.37f*go),clock,breakage);
        TideFX.Stamp(Sigil.SoftGlow,center,new(r*.77f),0,Aureate,.84f*gain,-clock,breakage);
        TideFX.Stamp(Sigil.ImpactStar,center,new(r*.86f,r*.67f),clock*.72f,hue,.88f*gain,clock,breakage);
        TideFX.Stamp(Sigil.SharpSpark,center,new(r*1.93f,r*.23f),-.05f+.08f*Sin(clock),Pearl,gain,clock*.73f,breakage);
        if(dt<0)return;
        Flare(center,r*1.7f,hue,dt,key,.98f);
        if(!Glass.Quiet&&(dt&1)==0){
            var v=new Vector2(Cos(7*clock),Sin(7*clock));
            TideFX.Spray(key+dt,center+v*(r*.22f),v*4,Sigil.SharpSpark,hue,6,6,20,15);
        }
    }
}

public sealed partial class GreatCircle
{
    bool Cold=>Instrument switch{
        SunMark.Bearing=>VoiceId%3==1, SunMark.Scale or SunMark.Spindrift or SunMark.Koi=>VoiceId<0,
        SunMark.Westward=>VoiceId>0,SunMark.Crosswind or SunMark.Quill=>true,_=>false};
    Spectrum Tint=>Instrument switch {
        SunMark.Bearing or SunMark.Crosswind or SunMark.Westward or SunMark.Quill=>Cold?Aureole.Winter:Frosted,
        SunMark.Koi or SunMark.Scale or SunMark.Spindrift=>Cold?Frosted:Aureole.Summer,
        _=>Aureate
    };
    int StampKey=>Projectile.identity*9341+Host*2271+(int)Instrument*591;
    void Engrave(Vector2 camera){
        int t=Math.Min(age,life-1);
        float flow=(release+t)*.034f+VoiceId*.176f;
        float vanish=Unit((age-life)/(float)Span);
        float gain=1-EaseInCubic(vanish);
        if(gain<.002f)return;
        if(owner==17){ShoreHazard(camera,t);return;}
        if(Longbow||Facsimile){StainedBeam(camera,t,flow,gain,vanish);return;}
        var p=Figure(t)-camera;
        if(!TideFX.InRange(p,322))return;
        if(age<0){
            float q=Unit(1+age/(float)Math.Max(1,call));
            if(Instrument==SunMark.Koi){
                var edge=dock-camera+new Vector2(-VoiceId*502,turn*VoiceId*116);
                TideFX.Stamp(Sigil.EclipseTails,edge,new(161,151),0,Tint,.33f+.58f*EaseInCubic(q),flow,0,false,VoiceId<0);
                Pen(edge-new Vector2(203*VoiceId,0),edge+new Vector2(133*VoiceId,0),12,Tint,.51f*q,flow,.04f,27*turn);
                return;
            }
            if(Instrument is SunMark.Bearing or SunMark.Westward or SunMark.Sunfire or SunMark.Spindrift or SunMark.Scale){
                var knot=p+course*(156-127*EaseInCubic(q));
                TideFX.Stamp(Sigil.CompassVane,knot,new(47*q,31*q),course.ToRotation()+PI,Tint,.17f+.36f*q,flow);
            }else {
                var src=p-course*(65-38*q);
                TideFX.Stamp(Sigil.Firmament,p,new(29+22*q),flow,Tint,.42f+.33f*q,flow);
                Pen(src,p+course*46,5+4*q,Tint,.77f*q,flow,.08f,VoiceId%3*4);
            }
            return;
        }
        float show=EaseOutBack(age/9f);
        // The length of the wake follows actual travel. Keep the six live
        // spine segments of a koi visible, but don't paint a second fish.
        int samples=Instrument is SunMark.Koi?8:5;
        Span<Vector2> trail=stackalloc Vector2[8];
        for(int i=0;i<samples;i++)trail[i]=Figure(Math.Max(0,t-i))-camera;
        Vector2 direction=(Figure(t)-Figure(t-1)).SafeNormalize(course);
        var normal=From(direction);
        float tilt=direction.ToRotation();
        bool giant=Instrument==SunMark.Koi;
        float width=Gauge*(giant?1.61f:.91f);
        if(!giant)TideFX.Stamp(Sigil.SmokePuff,p,new(Gauge*2.45f,Gauge*1.96f),tilt,Soot,.92f*gain,-flow,vanish);
        if(t>0)TideFX.Trail(trail[..samples],width,Tint,gain*(giant?.86f:.7f),flow,vanish);
        if(giant){
            for(int i=1;i<samples;i++)trail[i]+=normal*((4+1.2f*i)*Sin(flow*4-i*.31f));
            TideFX.Trail(trail[..samples],width*.39f,Cold?Aureole.Winter:Aureate,.9f*gain,-flow,vanish);
        }
        if(Instrument==SunMark.Koi){
            var fin=p-direction*52;
            TideFX.Stamp(Cold?Sigil.Lunafish:Sigil.Solfish,fin,new(196,181+41*Sin(flow*3.8f)),tilt,Tint,gain,flow,vanish);
            TideFX.Stamp(Sigil.EclipseTails,fin-direction*64,new(107,138),tilt,Cold?Frosted:Brass,.75f*gain,-flow,vanish);
            TideFX.Stamp(Sigil.SharpSpark,p,new(61,26),tilt,Tint,gain,flow,vanish);
            Flare(fin,156,Tint,t,StampKey,gain,tilt);
        }else{
            float w=Gauge*(1.67f+1.03f*show+.13f*Sin(flow*5.2f));
            Sigil art=Instrument switch{
                SunMark.Westward or SunMark.Quill or SunMark.Bearing or SunMark.Crosswind=>Sigil.CompassVane,
                SunMark.Scale or SunMark.Spindrift=>Cold?Sigil.Lunafish:Sigil.Solfish,
                SunMark.Sunfire=>Sigil.SunTalon,_=>Sigil.Leaper};
            bool arrow=art==Sigil.CompassVane;
            TideFX.Stamp(art,p-direction*(arrow?13:6),new(w*(arrow?1.91f:1.36f),w*(arrow?1.85f:1.34f)),tilt,Tint,gain,flow,vanish);
            TideFX.Stamp(Sigil.SharpSpark,p,new(w*.79f,w*.68f),tilt,Tint,gain,-flow,vanish);
            TideFX.Stamp(Sigil.SharpSpark,p+direction*(w*.06f),new(w*.48f,w*.29f),tilt,Aureole.Pearl,gain,-flow*.81f,vanish);
            if(t<3&&(Math.Abs(VoiceId)+StampKey)%5==0)TideFX.Flash(p,59,Tint,t,.76f);
            if(!Glass.Quiet&&age%13==0)TideFX.Spray(StampKey+age,p,-direction*2,Sigil.SharpSpark,Tint,2,1.6f,9,7);
        }
        if(age==life+1)TideFX.Spray(StampKey,p,direction*4,Sigil.Shard,Tint,giant?10:2,3.2f,19,giant?17:9,.09f);
    }
    void StainedBeam(Vector2 camera,int t,float flow,float gain,float vanish){
        Vector2 start=Bow(t,0)-camera,end=Bow(t,1)-camera;
        var d=(end-start).SafeNormalize(Vector2.UnitX);
        Vector2 side=From(d);float angle=d.ToRotation();
        float pull=EaseInCubic(1+age/(float)Math.Max(call,1));
        if(age<0){
            Pen(start,end,8+13*pull,Tint,(.52f+.35f*pull)*gain,flow,0,3);
            Pen(start+side*(33-28*pull),end,7,Frosted,.55f*gain,-flow,0,-13);
            var tip=start+d*(168+119*pull);
            TideFX.Stamp(Sigil.CompassVane,tip,new(279,188),angle,Tint,.71f*gain,flow);
            if(age>=-3)TideFX.Flash(tip,105,Tint,age+3);
            return;
        }
        if(Facsimile)return;
        float flash=1+.19f*(1-EaseOutExpo(t/17f));
        float width=Gauge*flash;
        Span<Vector2> ribbon=stackalloc Vector2[34];
        for(int i=0;i<34;i++)ribbon[i]=Vector2.Lerp(start,end,i/33f);
        TideFX.Trail(ribbon,width*2.35f,Brass,.87f*gain,flow*.47f,vanish,true);
        TideFX.Trail(ribbon,width*1.43f,Tint,gain,flow*1.09f,vanish,true);
        TideFX.Trail(ribbon,width*.45f,Aureole.Pearl,.91f*gain,-flow*1.36f,vanish,true);
        for(int arm=-1;arm<=1;arm+=2){
            for(int i=0;i<34;i++){
                float u=i/33f;
                float noise=Sin(u*18-7*flow)*.17f+Cos(u*8+5*flow)*.21f;
                ribbon[i]=Vector2.Lerp(start,end,u)+side*(arm*width*(.72f+noise)*Sin(PI*u*.82f));
            }
            TideFX.Trail(ribbon,width*.24f,Aureole.Summer,.87f*gain,arm*flow*.87f,vanish,true);
        }
        const int repeat=7;
        for(int j=0;j<repeat;j++){
            float f=(j+.5f+Sin(flow*4.21f+j)*.17f)/repeat;
            Vector2 point=Vector2.Lerp(start,end,f);
            TideFX.Stamp(Sigil.CompassVane,point,new(223,164+31*Sin(flow*6+j)),angle,Tint,.87f*gain,-flow+j*.1f,vanish);
            if(!Glass.Quiet&&((age+j)%6)==0)
                TideFX.Spray(StampKey+age+j,point,d*2,Sigil.SharpSpark,Tint,3,6,21,18);
        }
        Flare(start,213,Tint,age,StampKey,gain,angle);
        if(age==life+1)for(int k=0;k<9;k++)TideFX.Spray(StampKey+k,Vector2.Lerp(start,end,k*.11f),d*3,Sigil.Shard,Tint,6,5,23,13);
    }
}
