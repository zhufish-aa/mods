using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal static partial class Surge
{
    // Hit and Drop are authoritative, separate events. These four gestures
    // have no access to projectile proximity, hazards or the AI clock.
    // d points IN, towards the contacted player. All signatures break OUT.
    static void BruisedBud(Vector2 p,Vector2 d,int key,int age,float t,float burn)
    {
        var petal=Dye(0x300F24,0xEE4A62,0xFFF0D4);
        var juice=Dye(0x341228,0xFF7944,0xFFF6D9);
        var side=N(d)*(d.X<0?1:-1);
        float spring=EaseOutExpo((age+1)/11f);
        float fall=EaseInCubic((age-2)/12f);
        float loss=1-EaseInOutQuint((age-4)/10f);
        var contact=p-d*(21+9*d.Y*d.Y);
        var stalk=contact-d*(2+13*spring)+side*(7*spring)+X(0,15*fall);
        var blade=-d+side*(.58f-.87f*fall);
        float roll=blade.ToRotation()+.71f;
        float hot=.65f+.35f*spring;
        TideFX.Stamp(Sigil.SmokePuff,stalk-d*6,X(67,50),roll,petal,.93f*loss,t,burn);
        var tip=Ply(Sigil.Calyx,stalk,X(89,170),X(207,62),X(38*hot,37*hot),
            roll,false,petal,.91f*loss,age,.73f,burn);
        if(age<2)TideFX.Flash(contact,44,petal,age,.78f);
        var whisk=contact-side*(25*spring)+d*(5-12*fall);
        Draft(whisk,whisk-d*(17*spring),stalk-side*14,contact,16,juice,.73f*loss,-t,burn);
        if(age<3)TideFX.Spray(key+611,stalk,-d*4.4f+side*2.6f,Sigil.Petal,petal,5,4.9f,16,10,.26f);
        if(!Glass.Quiet&&age is >=3 and <6)
            TideFX.Spray(key+612,tip,side*4.7f-d*1.9f,Sigil.SharpSpark,juice,4,3.5f,11,6,.21f);
    }

    // The moon catches the shoulder before falling away. The two engraved
    // points turn back towards the contact. Neither is drawn over the body.
    static void UndertowHook(Vector2 p,Vector2 d,int key,int age,float t,float burn)
    {
        var dark=Dye(0x110E38,0x2079F2,0xEDFFFE);
        var coral=Dye(0x46112B,0xFF6042,0xFFF4CE);
        var up=N(d)*(d.X<0?1:-1);
        var contact=p-d*(23+8*d.Y*d.Y);
        float kick=EaseOutExpo((age+1)/12f);
        float leave=EaseInCubic((age-3)/11f);
        float beak=EaseOutBack((age+1)/10f);
        float hold=1-EaseInOutQuint((age-3)/11f);
        float bend=.2f+.39f*beak-.36f*leave;
        var star=contact-d*(10+14*kick+13*leave)+up*(10*beak+5*leave);
        var roll=(-d+up*bend).ToRotation();
        float span=31+27*kick-15*leave;
        TideFX.Stamp(Sigil.SmokePuff,star+d*5,X(68,86),roll,dark,.99f*hold,t,burn);
        var tip=Hinge(Sigil.Meridian,star,X(180,120),X(75,57),X(span*.65f,span),
            roll,false,dark,.98f*hold,age,burn,-.04f+1.3f*t);
        if(age<2)TideFX.Flash(contact,47,coral,age,.76f);
        var back=contact-up*(17*kick)+d*(4-9*leave);
        Draft(star,star-up*14,back-d*10,back,20,Cold,.84f*hold,t,burn);
        if(age>=2){
            float draw=EaseOutExpo((age-1)/12f);
            var sharp=contact+up*draw*29-d*(8*draw);
            Draft(sharp,sharp-d*(11*draw),contact+up*11,contact,12,coral,.69f*hold,-t,burn);
        }
        if(age<3)TideFX.Spray(key+614,contact,up*5.3f-d*3.2f,Sigil.Shard,coral,6,4.2f,15,8,.13f);
        if(!Glass.Quiet&&age is >=3 and <6)
            TideFX.Spray(key+615,tip,up*-4.6f-d*1.6f,Sigil.SharpSpark,Cold,4,3.53f,13,6,.057f);
    }

    // Stored roots sink first. A pair of asymmetrical leaves then peels
    // back and falls past the cut, rather than leaving a vertical halo.
    static void Windfall(Vector2 p,int age,int key,Spectrum sap)
    {
        var bark=Dye(0x312026,0xDB8929,0xFFEDAA);
        float take=EaseOutExpo((age+1)/26f);
        float sink=EaseInCubic((age-12)/32f);
        float fade=1-MathHelper.SmoothStep(0,1,Unit((age-15)/26f));
        float melt=.06f+.79f*Unit((age-9)/36f);
        var bole=p+X(8*take,-30*take+136*sink);
        Ply(Sigil.Mangrove,bole,X(130,45),X(147,209),X(155*take,141*take),
            .11f-.19f*take+.29f*sink,false,Tint(sap,bark,.48f),.79f*fade,age,.54f,melt,Current.Fall);
        if(age<3)
            TideFX.Spray(key+620,p,X(1,-6.7f),Sigil.Shard,bark,13,10.7f,31,14,.41f);
        for(int s=-1;s<=1;s+=2){
            var splash=p+X(s*(124+11*s)*take,22*take+35*sink);
            Draft(splash,p+X(112*s*take,-32*take),p+X(71*s*take,46*take),p,
                (31+6*s)*take,sap,.7f*fade,s*age*.036f,melt);
            int a=age-(s<0?3:6);
            if(a<0)continue;
            float lift=EaseOutExpo((a+1)/27f);
            float wide=EaseInOutQuint((a+1)/16f);
            float descent=EaseInCubic((a-9)/28f);
            float gain=1-MathHelper.SmoothStep(0,1,Unit((a-12)/27f));
            float burn=.05f+.81f*Unit((a-13)/30f);
            var root=p+X(s*(48*lift+31*descent),-41*lift+(112+21*s)*descent);
            float turn=s*(-.39f+.49f*wide+1.18f*descent);
            var vane=s<0?Tint(sap,bark,.19f):bark;
            var tip=Ply(Sigil.Calyx,root,X(89,170),X(207,62),X((67+37*wide)*lift,
                (104+13*s)*lift),turn,s<0,vane,.84f*gain,a,.78f,burn);
            if(a<3)TideFX.Spray(key+623+s,root,X(s*5.4f,-4.7f),Sigil.Petal,
                vane,8,5.7f,27,12,.36f);
            if(!Glass.Quiet&&a is >=8 and <11)
                TideFX.Spray(key+626+s,tip,X(s*2.7f,-2.8f),Sigil.SharpSpark,sap,6,4.4f,21,6,.18f);
        }
    }

    // The toothed lower arc drops off its spindle while the star rises,
    // hesitates, and lists to the right. Use the measured star pin, not
    // the middle of the image, as the origin for the remaining stardust.
    static void LostNorth(Vector2 p,int age,int key,Spectrum sky)
    {
        float kick=EaseOutExpo((age+1)/22f);
        float sag=EaseInCubic((age-8)/30f);
        float fade=1-MathHelper.SmoothStep(0,1,Unit((age-13)/27f));
        float melt=.055f+.79f*Unit((age-12)/31f);
        float roll=-.08f-.44f*kick-.97f*sag;
        var fork=p+X(-54*kick-44*sag,31*kick+116*sag);
        var tooth=Hinge(Sigil.Limb,fork,X(127,164),X(45,77),X(181*kick,151*kick),
            roll,false,Brass,.86f*fade,age,melt,1.2f-.057f*age);
        if(age<3)TideFX.Spray(key+630,p,X(-6.8f,1.5f),Sigil.Shard,Brass,12,10.3f,33,12,.33f);
        if(!Glass.Quiet&&age is >=6 and <9)
            TideFX.Spray(key+631,tooth,X(-4.4f,-3.8f),Sigil.SharpSpark,Brass,9,5.8f,23,6,.32f);
        int a=age-5;
        if(a<0)return;
        float fly=EaseOutExpo((a+1)/26f);
        float arc=EaseInCubic((a-9)/31f);
        float drift=EaseInOutQuint((a+1)/32f);
        float glow=1-MathHelper.SmoothStep(0,1,Unit((a-17)/25f));
        float burn=.07f+.73f*Unit((a-16)/29f);
        var star=p+X(83*fly+43*drift,-80*fly+141*arc);
        float lean=-.64f+.39f*fly+1.17f*arc;
        var horn=Hinge(Sigil.Meridian,star,X(180,120),X(50,73),X(139*fly,174*fly),
            lean,false,sky,.91f*glow,a,burn,-.19f+.048f*a);
        var end=p+X(-144*fly,-64*fly+36*arc);
        Draft(star,star-X(69*fly,122*fly),end+X(56*fly,104*fly),end,
            29*fly,sky,.73f*glow,a*.056f,burn);
        if(a<3)TideFX.Spray(key+633,star,X(5.9f,-5.3f),Sigil.Shard,sky,17,9.4f,32,12,.08f);
        if(!Glass.Quiet&&a is >=10 and <13)
            TideFX.Spray(key+634,horn,X(-4.1f,-3.5f),Sigil.SharpSpark,sky,11,5.2f,17,7,.12f);
    }
}

