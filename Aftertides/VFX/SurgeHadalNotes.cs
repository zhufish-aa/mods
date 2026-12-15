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
        void Abyss(Vector2 at,float drift,int salt,float alpha)
        {
            float sign=S(salt+26)<0?-1:1;
            var flank=n*sign;
            var fore=at+d*(13+7*drift);
            var aft=at-d*(48+19*R(salt+7));
            if(id==17){
                var flame=at+flank*(17+9*drift);
                Plume(fore,flame,aft-flank*14,aft-d*19,28,c,.84f*alpha,flow);
                TideFX.Stamp(Sigil.Fissure,flame-d*17,X(37,28),heading+.39f*drift,
                    c,.78f*alpha,-flow);
                if(!Glass.Quiet){
                    var ember=aft-d*11+flank*(11+3*drift);
                    Plume(at-d*3,at-d*21-flank*23,aft-flank*11,ember,17,Brass,.79f*alpha,-flow);
                }
            }else if(id==19){
                bool consort=laser&&clock==46;
                bool surge=!laser&&clock==38;
                bool pod=laser&&clock==47;
                var edge=pod?Voices[15]:consort?Voices[13]:surge?Brass:Voices[0];
                var lip=at+flank*(17+7*drift);
                Plume(fore,lip+d*7,lip-d*29,aft,23,c,alpha*.83f,-flow);
                var plume=pod?Sigil.Petal:consort?Sigil.Foam:surge?Sigil.Feather:Sigil.Crest;
                TideFX.Stamp(plume,lip-d*14,X(24+4*drift,32+13*R(salt+3)),
                    heading+(consort?.41f:.91f)+.45f*drift,edge,.79f*alpha,flow,.08f,false,sign<0);
                if(!Glass.Quiet){
                    if(surge){
                        var barb=aft-flank*14;
                        Plume(at-d*5,at-flank*21-d*14,barb,barb-d*23,14,Cold,.81f*alpha,flow);
                    }else if(pod){
                        Rill(at,heading+.39f,-sign*1.83f,11,21,.74f,13,edge,
                            alpha*.71f,flow);
                    }else Plume(lip,at-d*11,at-flank*29-d*24,aft-d*17,16,edge,.73f*alpha,flow);
                }
            }
        }

        void BeaconStart(float alpha)
        {
            var lantern=p-d*13;
            TideFX.Stamp(Sigil.SmokePuff,lantern,X(64,55),heading,c,.68f*alpha,-flow);
            TideFX.Stamp(Sigil.Fissure,lantern,X(45,52),heading+.26f,c,.83f*alpha,flow);
            var tongue=lantern-d*36-X(0,27);
            Plume(lantern,lantern-n*18,lantern-d*17+n*23,tongue,22,Brass,.76f*alpha,flow);
            Flare(p,heading,24+29*tension,c,.87f*alpha,flow);
        }

        void MeridianStart(float alpha)
        {
            float gap=1-.41f*tension;
            TideFX.Stamp(Sigil.SmokePuff,p,X(57,68),heading,c,.57f*alpha,flow);
            var arc=p+d*(6*gap);
            Inlay(Sigil.Meridian,arc,X(76*gap,80*gap),heading-.29f*gap,false,Forecast(Brass),
                .81f*alpha,-age,.07f,1.2f-u*1.4f);
            Rill(p,heading-.39f,-1.82f,14+11*gap,29+8*gap,.91f,19,c,
                .83f*alpha,flow);
            Flare(p,heading,21+29*tension,c,.79f*alpha,flow);
        }

        void ReturningStart(float alpha)
        {
            var anchor=p-d*(8+7*tension);
            if(laser){
                var hue=clock==46?Voices[13]:Voices[15];
                var petal=clock==46?Sigil.Crest:Sigil.Petal;
                TideFX.Stamp(petal,anchor,X(53,39),heading+.77f,hue,.88f*alpha,flow);
                Rill(anchor,heading,-2.27f,28+12*tension,41,.74f,21,c,.84f*alpha,-flow);
            }else{
                var wing=p+n*(18-6*tension);
                Plume(p+d*16,wing,anchor-d*16,anchor-d*39,19,c,.81f*alpha,flow);
                TideFX.Stamp(Sigil.Feather,anchor,X(18+13*tension,39),heading+.87f,
                    clock==38?Brass:Cold,.77f*alpha,flow);
            }
            Flare(p,heading,27+18*tension,Brass,.81f*alpha,-flow);
        }

        void AbyssRun(Vector2 at,float lean,float run,float alpha)
        {
            float sign=lean<0?-1:1;
            var flank=n*sign;
            var lip=at+flank*(14+9*lean);
            var toe=at+d*(18+4*lean);
            var jet=at-d*(49+19*lean);
            if(id==16){
                float roll=heading-sign*.77f+.31f*Sin(run+lean*3);
                float turn=Fract((age-clock)/17f+.29f*lean);
                Inlay(Sigil.Meridian,lip-d*9,X(36+7*sign,52),roll,sign<0,
                    Brass,.87f*alpha,age,.12f,turn*1.39f-.21f);
                Plume(toe,lip,jet+flank*14,jet-d*18,29,c,.63f*alpha,-run);
                Rill(at,heading+.14f,-sign*1.57f,14,31,.94f,17,c,.59f*alpha,run);
            }else if(id==17){
                Plume(toe,lip+d*4,jet-flank*19,jet-d*21,33,c,.78f*alpha,run);
                TideFX.Stamp(Sigil.Fissure,at,X(47,24),heading+.11f*lean,Brass,.88f*alpha,-run);
                TideFX.Stamp(Sigil.Shard,lip,X(17,28),heading+.87f+.37f*lean,c,.77f*alpha,run);
            }else if(id==19){
                var sea=clock==47?Voices[15]:Voices[13];
                Plume(toe,lip+d*14,lip-d*31,jet,31,sea,.78f*alpha,run);
                TideFX.Stamp(clock==46?Sigil.Crest:Sigil.Feather,at-d*11,X(41,31),
                    heading+.81f+.51f*lean,c,.77f*alpha,-run,.11f,false,sign<0);
                if(!Glass.Quiet)
                    TideFX.Stamp(clock==46?Sigil.Foam:Sigil.Petal,jet,X(21,32),
                        heading+.59f+.51f*lean,sea,.76f*alpha,run);
            }
        }
    }
    static void DuetHead(int id,Projectile projectile,EchoMode kind,Vector2 p,Vector2 d,Vector2 n,
        float a,float flow,float alpha,int age,int spent,float trait,Vector2 origin,bool moon)
    {
        if(alpha<.12f)return;
        var c=moon?Cold:Voices[id];
        float wave=Sin(flow*2.37f);
        if(id==13){
            if(kind==EchoMode.Wave){
                float direction=Cos(age*.12f);
                var lip=p-d*8+n*(4*direction);
                TideFX.Infuse(Sigil.Foam,lip,X(16,31),a+.84f+.46f*direction,c,.83f*alpha,
                    age,force:.71f,motion:Current.Breaker);
                if(Abs(direction)<.18f&&!Glass.Quiet){
                    var tangent=n*(Sin(age*.12f)>0?1:-1);
                    TideFX.Spray(NoteKey(projectile,283),lip,tangent*2.84f-d*.96f,Sigil.Foam,c,4,2.3f,18,8,-.071f);
                }
                if(spent<16&&trait<17){
                    float e=EaseOutExpo((spent+1)/15f);
                    TideFX.Infuse(Sigil.Crest,origin-d*7,X(24+14*e,21+13*e),-.21f+.29f*wave,
                        Brass,.61f*Room(origin),age,EaseInOutQuint(spent/16f),d.X<0,.8f,Current.Spill);
                }
            }else{
                TideFX.Stamp(Sigil.Shard,p-d*7+n*3,X(13,23),a+.88f+.19f*wave,Brass,.74f*alpha,-flow);
            }
        }else{
            float side=moon?-1:1;
            if(kind==EchoMode.Lance&&spent<17){
                float wash=EaseOutExpo((spent+1)/14f);
                float burn=EaseInOutQuint(spent/17f);
                var fork=origin-d*19+n*(side*29*wash);
                Plume(origin,origin+d*7+n*side*21,fork,fork-d*21,19,c,.71f*Room(origin),-flow,burn);
            }
        }
    }

    static void AbyssHead(int id,Projectile projectile,EchoMode kind,Vector2 p,Vector2 d,Vector2 n,
        float a,float flow,float alpha,int age,int spent,float trait,Vector2 origin,Vector2 launch)
    {
        if(alpha<.12f)return;
        float side=(projectile.identity&1)==0?-1:1;
        var c=Voices[id];
        var offset=p-d*8+n*(4*side);
        float drift=Sin(2.43f*flow);
        if(id==15){
            var pink=Tint(c,Voices[14],.61f);
            // Armed mother seed is skinned in Fruit; these are its
            // launched petals or the separate seeking/turning notes.
            TideFX.Infuse(Sigil.Petal,offset,X(14,27),a+.8f+.37f*drift,c,.81f*alpha,
                age,force:.89f,motion:Current.Vein);
            if(kind is EchoMode.Turn or EchoMode.Hunt)
                Flare(p+d*3,a,21,pink,.78f*alpha,-flow);
        }else if(id==16){
            CompassNeedle(projectile,kind,p,d,n,a,flow,alpha,age,spent,trait,origin);
        }else if(id==17){
            bool rain=kind==EchoMode.Lance;
            TideFX.Stamp(Sigil.Shard,offset,X(rain?17:14,rain?29:24),a+.79f+.31f*drift,
                rain?Brass:c,.84f*alpha,-flow);
            if(rain&&spent<17){
                float e=EaseOutExpo((spent+1)/16f),burn=EaseInOutQuint(spent/17f);
                TideFX.Stamp(Sigil.Fissure,origin,X(38+27*e,24+13*e),a+1.39f,c,.78f*Room(origin),flow,burn);
            }else if(kind==EchoMode.Reverse&&age>=trait&&age<trait+24){
                Flare(p,a+drift*.39f,24,Brass,.78f*alpha,-flow);
            }else if(kind==EchoMode.Arc&&!Glass.Quiet&&Mod(age+projectile.identity,14)<3){
                TideFX.Spray(NoteKey(projectile,287),offset,-d*1.17f,Sigil.Shard,Brass,3,2.83f,18,8,.23f);
            }
        }else if(id==19){
            if(kind==EchoMode.Bud){
                var sea=Voices[15];
                float twist=EaseInCubic((age-52)/17f);
                TideFX.Stamp(Sigil.Petal,offset,X(17+8*twist,29+9*twist),a+.87f+drift*.19f,
                    sea,.87f*alpha,flow);
            }else if(kind==EchoMode.Lance){
                bool breaker=trait==38;
                var hue=breaker?Brass:Voices[0];
                TideFX.Stamp(Sigil.Feather,offset,X(17,31),a+.83f+.31f*drift,hue,
                    .83f*alpha,flow);
                // The first rain starts 384 px above the old target. On a
                // 720p viewport the muzzle is often out of frame. Let the
                // upper pressure veil evaporate into the new head, rather
                // than switching nine columns to a blank screen for a tick.
                if(!breaker&&spent<7){
                    float lift=EaseOutExpo((spent+1)/7f);
                    float fade=EaseInOutQuint(spent/7f);
                    float depth=176+32*drift;
                    var toe=origin+d*depth;
                    var shine=origin+n*(side*9);
                    Plume(origin,shine+d*43,origin+d*112-n*7,toe,
                        29-13*lift,c,.43f*Room(origin),flow,fade);
                    if(!Glass.Quiet&&spent<5)
                        Plume(shine,shine+d*18,origin+d*69+n*8,toe-d*71,
                            19,hue,.35f*Room(origin),-flow,EaseInOutQuint(spent/5f));
                }
                if(spent<18){
                    float e=EaseOutExpo((spent+1)/15f);
                    float loss=EaseInOutQuint((spent-2)/16f);
                    var edge=origin-d*13+n*(15*side*e);
                    TideFX.Stamp(breaker?Sigil.SlashArc:Sigil.Crest,edge,X(37+17*e,24+21*e),
                        a-.19f*side,hue,.71f*Room(origin),-flow,loss,breaker,side>0);
                }
            }else if(kind==EchoMode.Wave){
                TideFX.Stamp(Sigil.Foam,offset,X(19,31),a+.81f+.24f*drift,Voices[0],.84f*alpha,flow);
            }else if(kind==EchoMode.Reverse){
                TideFX.Stamp(Sigil.Feather,offset,X(17,29),a+.84f+.18f*drift,Brass,.84f*alpha,flow);
            }else if(kind==EchoMode.Curl){
                var plume=Abs(trait)<.005f?Sigil.Feather:Abs(trait)>.009f?Sigil.Foam:Sigil.Petal;
                TideFX.Stamp(plume,offset,X(14,25),a+.84f+.26f*drift,c,.77f*alpha,-flow);
            }else if(kind==EchoMode.Hunt){
                TideFX.Stamp(Sigil.Petal,offset,X(16,28),a+.81f+.23f*drift,Voices[15],.81f*alpha,flow);
            }
        }
    }
}

