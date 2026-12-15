using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal static partial class Surge
{
    readonly partial struct Channel
    {
        // Only the parts already in the firing score are present. These are
        // carved hollows in the rising channel; live shots use solid inlays.
        void Estuary(Vector2 at,float drift,int salt,float alpha)
        {
            float s=S(salt+97)<0?-1:1;
            var side=n*s;
            float reach=38+36*R(salt+503);
            var lip=at+d*(11+drift*6);
            var after=at-d*reach+side*drift*9;
            float narrow=1-.53f*tension;
            switch(id){
                case 1:{
                    var lobe=at+side*(18*narrow);
                    Plume(lip,lobe+d*5,lobe-d*26,after,21,c,alpha,flow);
                    Plume(lip,at-side*23,at-d*31-side*(21*narrow),after+d*11,16,Brass,alpha*.73f,-flow);
                    TideFX.Stamp(Sigil.Petal,after,X(13+7*narrow,29),heading+.66f+drift*.44f,c,alpha*.86f,flow,.21f);
                    break;
                }
                case 2:{
                    var bent=at+side*(22+9*drift)*narrow;
                    Plume(lip,bent+d*6,bent-d*(reach*.71f),after-side*13,26,c,alpha,-flow,.15f);
                    TideFX.Stamp(Sigil.Feather,bent-d*11,X(24+drift*7,43),heading+.79f+drift*.33f,c,alpha*.84f,flow);
                    if(!Glass.Quiet)TideFX.Stamp(Sigil.Feather,after,X(12,23),heading+.58f,Brass,alpha*.78f,-flow);
                    break;
                }
                case 3:{
                    // The veins are set into the porcelain, never in the gap.
                    var bend=at+side*(15*narrow);
                    Plume(lip,bend+d*8,bend-d*36,after,23,c,alpha*.86f,-flow);
                    var join=at-d*(reach*.39f);
                    TideFX.Stamp(Sigil.Fissure,join,X(reach,23+drift*5),heading-.13f*drift,Brass,
                        alpha*.89f,flow,.18f,false,s>0);
                    TideFX.Stamp(Sigil.Shard,after+side*3,X(20,35),heading+.78f,c,alpha*.77f,-flow,.13f);
                    break;
                }
                case 4:{
                    // A hot cusp folds back into its coal, not a geometric spike.
                    var curl=at+side*(17+drift*7);
                    Plume(lip,at-side*27,curl-d*16,after,31,c,alpha,flow,.12f);
                    Plume(curl,at+side*26-d*24,after-side*12,after-d*13,17,Brass,alpha*.75f,-flow);
                    TideFX.Stamp(Sigil.Fissure,at-d*8,X(42,21),heading+drift*.22f,c,alpha*.73f,flow);
                    break;
                }
                default:{
                    var ridge=at+side*(8+9*narrow);
                    Plume(lip,ridge,ridge-d*13,after,21,c,alpha*.82f,flow);
                    TideFX.Stamp(Sigil.Shard,ridge-d*7,X(18,27+7*narrow),heading+.86f+s*.26f,Cold,
                        alpha*.88f,flow,.13f);
                    if(!Glass.Quiet)TideFX.Stamp(Sigil.Fissure,at-d*14,X(40,34),heading+s*.34f,c,
                        alpha*.78f,-flow,.19f);
                    break;
                }
            }
        }
        void EstuaryRoot(float cover)
        {
            float open=1-tension;
            if(id==1){
                var socket=p-d*7;
                TideFX.Stamp(Sigil.SmokePuff,socket,X(62,51),heading,c,cover*.53f,flow);
                for(int s=-1;s<=1;s+=2){
                    var bulb=p+n*s*(8+8*open)-d*8;
                    TideFX.Stamp(Sigil.Petal,bulb,X(29+9*open,41+6*open),heading+.77f+s*.7f*open,
                        c,cover*.82f,flow*s);
                    Plume(bulb,bulb-d*24+n*(11*s),socket-d*23,socket-d*32,13,Brass,
                        cover*.72f,flow);
                }
                Flare(p+d*3,heading,21+24*tension,Brass,cover*.91f,flow);
            }else if(id==5||id==4){
                bool ice=id==5;
                var hue=ice?Cold:Brass;
                var span=X(73+13*open,31+7*Sin(flow*3));
                var angle=heading+PI*.5f;
                TideFX.Stamp(Sigil.SmokePuff,p-d*6,span*1.24f,angle,c,.71f*cover,flow);
                TideFX.Stamp(Sigil.Fissure,p,span,angle,c,.87f*cover,flow,.12f);
                var start=p-d*4;
                for(int s=-1;s<=1;s+=2){
                    var bend=start+n*(s*(14+open*9));
                    var tip=start+d*((s>0?31:24)*(1+tension))+n*(17*s*open);
                    if(ice)TideFX.Stamp(Sigil.Shard,Vector2.Lerp(bend,tip,.39f),X(20,34+27*tension),
                        heading+.83f+s*.38f,c,.75f*cover,flow+s*.3f,.12f);
                    else Plume(start,bend+4*d,tip+n*(13*s),tip,29,c,.81f*cover,-flow);
                }
                Flare(p+d*11,heading,27+31*tension,hue,.87f*cover,flow);
            }else{
                var mask=id==2?Sigil.Feather:Sigil.Shard;
                TideFX.Stamp(mask,p-d*5,X(41,52),heading+.82f,c,.74f*cover,flow,.12f);
                TideFX.Stamp(Sigil.SlashArc,p,X(53,36+24*open),heading-.38f,c,.86f*cover,-flow,.17f,true);
                Flare(p,heading,31+20*tension,id==2?c:Brass,.82f*cover,flow);
            }
        }
        void Glaze(Vector2 at,float lean,float run,float alpha,int slot,float h)
        {
            // Each split fires only once where the reflection reaches
            // the top lip. No white porcelain on the warning channel.
            int live=age-clock;
            float plate=EaseOutExpo((live+1)/8f);
            float fade=1-Ramp(.82f,.99f,h);
            float advance=Unit((h-.17f)/.61f);
            float shear=lean<0?-1:1;
            float roll=heading-.5f*PI+lean*.21f+shear*.22f*Sin(PI*advance);
            var size=X(31+12*plate+7*lean,36+24*plate+11*lean);
            var hue=Tint(c,Brass,.21f+.45f*advance);
            var tip=Hinge(Sigil.Crazing,at,X(118,206),X(151,50),size,roll,lean<0,
                hue,.90f*alpha*fade,live,1-fade,1.19f-1.38f*advance);
            if(Glass.Quiet)return;
            Plume(at,at+n*(17*shear),tip+n*(9*shear),tip-d*23,14,c,.63f*alpha*fade,-run);
            if(h is >=.63f and <.71f)
                TideFX.Spray(unchecked(key+slot*587+619),tip,-d*1.46f+n*(1.64f*shear),
                    Sigil.Shard,Brass,3,2.79f,15,6,.13f);
        }
    }

    // A fired inlay is materially different from its hollow warning. The
    // second edge is short and carried by the physical head; actual travel
    // remains solely the real projectile history.
    static void EstuaryHead(int id,Projectile projectile,EchoMode kind,Vector2 p,Vector2 d,Vector2 n,
        float a,float flow,float alpha,int spent,Vector2 origin)
    {
        if(alpha<.12f)return;
        var c=Voices[id];
        float sway=Sin(2.46f*flow);
        if(id==1){
            var stem=p-d*9;
            TideFX.Stamp(Sigil.Petal,stem+n*4,X(12,22),a+.97f+.22f*sway,c,alpha*.83f,flow);
            Flare(p+d*3,a,23,Brass,alpha*.82f,flow);
            if(kind==EchoMode.Lance)LitWick(projectile,origin,d,a,spent,c);
        }else if(id==2){
            var side=(projectile.identity&1)==0?1:-1;
            var feather=p-d*11+n*(6*side);
            TideFX.Stamp(Sigil.Feather,feather,X(17,31),a+.89f+.2f*sway,c,.87f*alpha,flow);
            if(!Glass.Quiet&&Mod(spent+projectile.identity,13)<3)
                TideFX.Spray(NoteKey(projectile,250),feather,n*(side*2.1f)-d*1.3f,Sigil.Feather,c,3,2.93f,17,10,.11f);
        }else if(id==3){
            var seam=p-d*6+n*4;
            TideFX.Stamp(Sigil.Shard,seam,X(13,24),a+.87f+Sin(flow*3.7f)*.42f,Brass,.82f*alpha,flow);
            if(kind==EchoMode.Turn&&spent is >=32 and <=36)
                Flare(seam,a+.69f,31,Brass,alpha*EaseInCubic((spent-31)/5f),flow);
        }else if(id==4){
            if(kind==EchoMode.Ember){
                var crust=p-d*7;
                TideFX.Stamp(Sigil.Fissure,crust,X(23,21),a+sway*.6f,Brass,.84f*alpha,-flow);
                if(!Glass.Quiet&&Mod(spent+projectile.identity*3,16)<3)
                    TideFX.Spray(NoteKey(projectile,251),crust,-d*1.81f,Sigil.Shard,c,2,2.37f,18,7,.14f);
            }else if(kind==EchoMode.Lance&&spent<18){
                float e=EaseOutExpo((spent+1)/16f);
                float burn=EaseInOutQuint(spent/18f);
                TideFX.Stamp(Sigil.Fissure,origin,X(64+39*e,41+11*e),a+PI*.5f,c,.83f*Room(origin),flow,burn);
                TideFX.Stamp(Sigil.SlashArc,origin+d*21,X(45+39*e,32+13*e),a-.56f,Brass,
                    .77f*Room(origin),-flow,burn,true);
            }
        }else if(id==5){
            if(kind==EchoMode.Lance&&spent<20){
                float e=EaseOutBack((spent+1)/20f),burn=EaseInOutQuint(spent/20f);
                var ridge=origin+d*24;
                TideFX.Stamp(Sigil.Fissure,origin,X(74+18*e,45),a-PI*.5f,Cold,.89f*Room(origin),flow,burn);
                TideFX.Stamp(Sigil.Shard,ridge,X(37+6*e,59+31*e),a+.77f,c,.76f*Room(origin),-flow,burn);
            }else if(kind==EchoMode.Arc&&Abs(projectile.velocity.Y)<.42f){
                float e=Unit(.5f+projectile.velocity.Y/.84f);
                TideFX.Stamp(Sigil.Shard,p-d*11,X(18,30),a+.68f,c,.82f*alpha,flow,e*e);
                if(Mod(projectile.identity,2)==0)
                    TideFX.Spray(NoteKey(projectile,252),p,n*1.78f,Sigil.Shard,c,4,3.47f,22,8,.22f);
            }
        }
    }
}

