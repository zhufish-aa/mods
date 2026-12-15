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
        void Soundings(Vector2 at,float drift,int salt,float alpha)
        {
            var point=at+d*14;
            float side=S(salt+25)>.0f?-1:1;
            float longAxis=34+23*R(salt+64);
            var normal=n*side;
            var stem=at-d*longAxis;
            if(id==10){
                // A slit, not a flying shard. Its two eyelids close with
                // opposite swirl while the whole socket translates inward.
                float gap=(16+3*drift)*(1-.58f*tension);
                var lip=normal*gap;
                Plume(point,point+lip,stem+lip*1.52f,stem-d*7,18,c,alpha,-flow);
                Plume(stem,stem-lip*.88f,point-lip*1.41f,point-d*3,12,
                    Voices[12],alpha*.86f,flow);
                TideFX.Stamp(Sigil.Fissure,stem+d*13,X(27,23),heading+drift*.19f,c,.64f*alpha,flow);
            }else if(id==11){
                // Bent wick: the yellow tongue convects upward even on the
                // leftward lane, unlike the thrown red hunters.
                var rise=at-d*14-X(0,23+8*drift);
                var bend=stem+X(0,18+7*drift);
                Plume(point,rise,bend,stem-X(0,33),24,c,.88f*alpha,flow);
                Plume(at-d*9,at-d*14+X(0,18),stem-X(0,11),bend,14,Brass,.76f*alpha,-flow);
                TideFX.Stamp(Sigil.Petal,point-d*14,X(19,36),heading+.66f+.39f*drift,c,.77f*alpha,flow);
            }else{
                var bloom=point+normal*13;
                Plume(point,bloom,stem+normal*25,stem-d*15,22,c,.91f*alpha,-flow);
                TideFX.Stamp(Sigil.Petal,at-normal*5,X(27,47),heading+.81f+drift*.37f,c,
                    .82f*alpha,flow);
                TideFX.Stamp(Sigil.Petal,stem+normal*11,X(18,28),heading+.98f+side*.41f,Brass,
                    .62f*alpha,-flow);
            }
        }
        void Incense(float cover)
        {
            var bowl=p-d*12;
            var flame=bowl-X(0,52+14*Sin(flow*5));
            var neck=p+d*(13+22*tension);
            TideFX.Stamp(Sigil.SmokePuff,bowl,X(58,61),.12f,c,.72f*cover,flow);
            Plume(bowl,bowl+d*26-X(0,19),flame-d*19,flame+d*8,28,c,.83f*cover,-flow);
            Plume(neck,p-X(0,11),bowl+X(0,13),flame+d*11,17,Brass,.76f*cover,flow);
            TideFX.Stamp(Sigil.Petal,bowl-X(0,14),X(18,31),-.69f+.13f*Sin(flow*4),c,
                .87f*cover,flow,.09f);
            Flare(p,heading,24+21*tension,Brass,cover*.84f,flow);
        }
        void Eyelet(float cover)
        {
            var glint=Voices[12];
            var tip=p+d*18;
            var basePt=p-d*(22+18*(1-tension));
            var lip=n*(22-13*tension);
            Plume(basePt,basePt-lip*1.17f,tip-lip,tip,19,c,.87f*cover,flow);
            Plume(tip,tip+lip*1.16f,basePt+lip,basePt,15,glint,.78f*cover,-flow);
            Flare(p,heading+1.62f,16+14*tension,glint,.73f*cover,flow);
        }
        void Refraction(Vector2 at,float lean,float run,float alpha)
        {
            float hand=lean<0?-1:1;
            var side=n*hand;
            var lip=at+d*(16+8*lean);
            var train=at-d*(41+14*lean);
            if(id==10){
                Rill(at,heading+.56f,-hand*2.1f,12,25,.83f,21,Voices[12],.79f*alpha,run);
                Plume(lip,at+side*25,train-side*26,train-d*19,27,c,.83f*alpha,-run);
                TideFX.Stamp(Sigil.Shard,train,X(17,31),heading+.93f+lean*.5f,c,.76f*alpha,run);
            }else if(id==11){
                var flare=train-X(0,32);
                Plume(lip,at-X(0,21),train+X(0,17),flare,34,c,.78f*alpha,run);
                TideFX.Stamp(Sigil.Fissure,at,X(49,24),heading+.28f*lean,Brass,.79f*alpha,-run);
            }else{
                var edge=at+side*14;
                Plume(lip,edge,train+side*21,train-d*24,27,c,.82f*alpha,-run);
                TideFX.Stamp(Sigil.Petal,edge,X(27,38+11*lean),heading+.78f+.53f*lean,c,.83f*alpha,run);
                TideFX.Stamp(Sigil.Petal,train,X(15,24),heading+.91f-.41f*lean,Brass,.72f*alpha,-run);
            }
        }
    }

    static void SoundingsHead(int id,Projectile projectile,EchoMode kind,Vector2 p,Vector2 d,Vector2 n,
        float a,float flow,float alpha,int age,int spent,float trait,Vector2 origin,Vector2 launch)
    {
        if(alpha<.12f)return;
        var c=Voices[id];
        if(id==10){
            TideFX.Stamp(Sigil.Shard,p-d*8,X(17,28),a+.88f+Sin(flow*2)*.19f,c,.84f*alpha,flow);
            Flare(p+d*3,a,19,Voices[12],.84f*alpha,-flow);
            if(kind==EchoMode.Lance&&spent<17){
                float e=EaseOutExpo((spent+1)/14f),loss=EaseInOutQuint(spent/17f);
                var scar=origin-d*11*e;
                TideFX.Stamp(Sigil.SlashArc,scar,X(23+32*e,19+31*e),a-.43f,c,
                    .76f*Room(origin),flow,loss,true);
                if(spent<3)
                    TideFX.Spray(NoteKey(projectile,271),scar,d*3.68f,Sigil.Shard,Voices[12],6,3.6f,19,9,.09f);
            }
        }else if(id==11){
            var lip=p-d*11;
            TideFX.Stamp(Sigil.Petal,lip,X(14,28),a+.71f+.19f*Sin(flow*3),Brass,.86f*alpha,flow);
            if(kind==EchoMode.Lance&&spent is >=0 and <19){
                var tongue=origin-X(0,56);
                var hook=tongue-d*21;
                float burn=EaseInOutQuint(spent/19f);
                Plume(origin,origin+d*23,tongue,hook,29,c,.86f*Room(origin),-flow,burn);
                if(spent<3)TideFX.Spray(NoteKey(projectile,272),origin,-Vector2.UnitY*4.2f,
                    Sigil.Shard,c,8,4.83f,25,8,.15f);
            }
            if(kind==EchoMode.Orbit&&age<78)
                Rill(p,a+.17f,-trait*1.58f,13,22,.79f,13,Brass,.83f*alpha,flow);
            if(kind==EchoMode.Hunt&&age>8&&age<trait&&!Glass.Quiet&&Mod(age+projectile.identity,9)<3)
                TideFX.Spray(NoteKey(projectile,273),lip,-d*1.39f,Sigil.SharpSpark,Brass,3,2.3f,13,5,-.11f);
        }else if(id==12){
            if(kind==EchoMode.Reverse){
                int freeze=age-(int)trait;
                var forward=launch.SafeNormalize(d);
                var across=N(forward);
                // The glass keeps its original orientation until the tip
                // actually starts back. The two sand curls recede at different
                // speeds; nothing connects the apex across a stationary frame.
                float flip=EaseInOutQuint((freeze-8)/16f);
                var needle=forward.RotatedBy(PI*flip);
                TideFX.Stamp(Sigil.Shard,p-needle*6,X(13,25),needle.ToRotation()+.85f,
                    Brass,.86f*alpha,flow);
                if(freeze is >=0 and <24){
                    float draw=EaseOutExpo((freeze+1)/11f);
                    float press=EaseInCubic((freeze-15)/9f);
                    float opening=draw*(1-.61f*press);
                    var left=p+across*(16*opening);
                    var right=p-across*(16*opening);
                    var toe=p+forward*(9+13*opening);
                    var tail=p-forward*(12+14*opening);
                    TideFX.Stamp(Sigil.SmokePuff,p,X(36,42),a,c,.71f*alpha,flow);
                    Plume(toe,left+forward*11,left-forward*18,tail,14,c,.84f*alpha,-flow);
                    Plume(tail,right-forward*14,right+forward*26,toe,12,Brass,.78f*alpha,flow);
                    if(freeze<3)
                        TideFX.Spray(NoteKey(projectile,274),p,forward*2.81f,Sigil.Shard,c,4,3.29f,20,8,.22f);
                    if(freeze>=21){
                        Peak(tail,freeze-21,Brass,24,alpha*.75f);
                        TideFX.Spray(NoteKey(projectile,275),tail,-forward*2.7f,Sigil.SharpSpark,
                            Brass,5,3.1f,13,5,.14f);
                    }
                }else if(freeze is >=24 and <36){
                    float e=EaseOutExpo((freeze-23)/11f);
                    var pivot=p+forward*((freeze-23)*launch.Length());
                    TideFX.Stamp(Sigil.SlashArc,pivot,X(22+19*e,26+27*e),a-.47f,c,.77f*alpha,flow,
                        EaseInOutQuint((freeze-24)/12f),true);
                }
            }else if(kind==EchoMode.Turn)
                TideFX.Stamp(Sigil.Feather,p-d*8,X(17,29),a+.83f,Brass,alpha*.73f,flow);
        }else if(id==14){
            float side=(projectile.identity&1)==0?1:-1;
            var petal=p-d*9+n*(5*side);
            float curl=side*.5f*Sin(flow*3.11f);
            if(kind!=EchoMode.Bud)
                TideFX.Stamp(Sigil.Petal,petal,X(17+curl*5,29),a+.87f+curl,c,.87f*alpha,flow);
            if(kind==EchoMode.Curl&&spent>8&&Mod(spent+projectile.identity,23)<3&&!Glass.Quiet)
                TideFX.Spray(NoteKey(projectile,276),petal,-d*1.14f+n*(side*1.7f),Sigil.Petal,c,2,2.11f,19,8,.12f);
            if(kind==EchoMode.Ember)
                TideFX.Stamp(Sigil.Fissure,p,X(24,15),a,Brass,.86f*alpha,flow);
        }
    }
}

