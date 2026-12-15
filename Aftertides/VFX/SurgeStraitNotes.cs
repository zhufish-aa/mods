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
        void Straits(Vector2 at,float drift,int salt,float alpha)
        {
            float s=S(salt+64)<0?-1:1;
            var turn=n*s;
            var toe=at+d*(12+4*drift);
            var wake=at-d*(39+23*R(salt+5));
            float hinge=1-.53f*tension;
            switch(id){
                case 6:{
                    var t=at+turn*(19*hinge);
                    Plume(toe,t+d*5,t-d*37,wake-turn*9,22,c,alpha,flow);
                    Rill(at,heading+.11f,-s*1.73f,11,23*hinge,.83f,18,Voices[12],alpha*.75f,-flow);
                    TideFX.Stamp(Sigil.Shard,t-d*19,X(18,31),heading+.53f+drift*.31f,c,.91f*alpha,flow);
                    break;
                }
                case 8:{
                    var curl=at-d*17+turn*(19+drift*9);
                    Plume(toe,at+turn*22,curl,wake,24,c,alpha,-flow,.11f);
                    Plume(at,toe-turn*13,wake-turn*21,wake-d*13,15,Brass,alpha*.81f,flow);
                    TideFX.Stamp(Sigil.Fissure,curl,X(41,17),heading+.31f*drift,c,.78f*alpha,flow);
                    break;
                }
                case 9:{
                    var spray=at+turn*(19+7*drift);
                    Plume(toe,spray,wake+turn*11,wake-d*29,25,c,alpha,flow);
                    TideFX.Stamp(Sigil.Foam,wake+d*11,X(29,46+9*drift),heading+.83f,c,.91f*alpha,flow);
                    if(!Glass.Quiet)TideFX.Stamp(Sigil.Crest,at-turn*9,X(31,42),heading-1.07f,c,
                        .76f*alpha,-flow,.14f,false,s>0);
                    break;
                }
            }
        }
        void Roots(float cover)
        {
            var core=p-d*7;
            TideFX.Stamp(Sigil.SmokePuff,core,X(42,69),heading,c,.68f*cover,flow);
            TideFX.Stamp(Sigil.Fissure,core,X(68,33),heading+PI*.5f,Brass,.71f*cover,-flow);
            float lean=d.X<0?-1:1;
            var eye=core+d*(4+5*tension);
            var curl=eye+n*lean*(11-5*tension)+d*12;
            var tip=curl+d*(11+7*tension);
            var sap=Forecast(Tint(Brass,c,.57f+.37f*tension));
            // A curled shoot in the soil. No exposed fork or flying
            // wood until the real upward-moving projectile leaves.
            Plume(eye,curl+n*5*lean,tip+n*3*lean,tip-n*7*lean,13,sap,.83f*cover,flow);
            TideFX.Stamp(Sigil.Petal,curl,X(13,21),heading+.57f+lean*.39f,sap,cover,flow);
            if(age>=clock-3)
                TideFX.Spray(key+314,curl,d*1.47f+n*lean*2.13f,Sigil.Petal,c,4,3.29f,31,8,.092f);
        }
        void Burnish(Vector2 at,float lean,float run,float alpha)
        {
            float sign=lean<0?-1:1;
            var flank=n*sign;
            var wing=at-d*31+flank*18;
            var start=at+d*(19+8*lean);
            if(id==6){
                TideFX.Stamp(Sigil.Shard,at+flank*6,X(21,39),heading+lean*.4f+.81f,c,.87f*alpha,run);
                Rill(at,heading+.45f,-sign*1.74f,14,29,.77f,17,Voices[12],alpha*.71f,-run);
            }else if(id==8){
                Plume(start,at+flank*22,wing,at-d*67,28,c,.77f*alpha,-run);
                TideFX.Stamp(Sigil.Fissure,at,X(47,27),heading+lean*.13f,Brass,.82f*alpha,run);
            }else{
                TideFX.Infuse(Sigil.Crest,at,X(53,38),heading+lean*.43f,c,.74f*alpha,age,.08f,
                    sign<0,.87f,Current.Breaker);
                TideFX.Infuse(Sigil.Foam,wing,X(24,33),heading+.84f,c,.8f*alpha,age+7,
                    force:.75f,motion:Current.Spill);
            }
        }
    }

    static void StraitsHead(int id,Projectile projectile,EchoMode kind,Vector2 p,Vector2 d,Vector2 n,
        float a,float flow,float alpha,int age,int spent,float trait,Vector2 origin,Vector2 launch)
    {
        if(alpha<.12f)return;
        var c=Voices[id];
        if(id==6){
            if(kind==EchoMode.Orbit){
                // Each tip follows only its own actual orbital heading. Short
                // arcs describe its swept sector but cannot fill the omitted teeth.
                float bearing=launch.ToRotation()+Min(age,77)*trait*.047f;
                var v=U(bearing);
                var tangent=N(v)*trait;
                var mint=Voices[12];
                if(age<78){
                    float load=EaseInCubic((age-64)/14f);
                    float catchup=EaseInCubic((age-25)/11f);
                    var tooth=p+v*(6+6*load);
                    Plume(tooth,tooth-tangent*14-v*2,p-tangent*23-v*9,p-tangent*36-v*14,
                        14+7*catchup,c,alpha*.84f,flow);
                    TideFX.Stamp(Sigil.Shard,tooth,X(14+5*load,25),bearing+.87f,mint,alpha*.83f,-flow);
                    Notice(tooth,age-75,c,20,alpha*.73f,bearing);
                    if(age is >=75 and <78)
                        TideFX.Spray(NoteKey(projectile,260),tooth,tangent*4.4f,Sigil.Shard,c,6,4.36f,24,9,.21f);
                }else if(age<89){
                    var flange=p-d*11+tangent*(13+5*Sin(flow*4));
                    TideFX.Stamp(Sigil.Shard,flange,X(18,26),bearing+.72f+trait*(age-78)*.21f,c,
                        alpha*.84f,flow,EaseInOutQuint((age-78)/11f));
                }
            }else TideFX.Stamp(Sigil.Shard,p-d*8,X(15,25),a+.81f,Voices[12],.69f*alpha,flow);
        }else if(id==7){
            Samara(projectile,kind,p,d,n,a,flow,alpha,age,spent,origin);
        }else if(id==8){
            // The centre of this small annular eclipse is dark like its caster.
            TideFX.Stamp(Sigil.SlashArc,p+d*4,X(19,27),a-.48f+Sin(flow*3)*.29f,c,alpha*.83f,flow,.11f,true);
            if(kind==EchoMode.Turn&&age is >=34 and <=36)Peak(p+d*7,age-34,Brass,19,alpha*.61f);
        }else if(id==9){
            if(kind==EchoMode.Arc){
                float lift=EaseInOutQuint((projectile.velocity.Y+2)/4f);
                float speed=Unit(projectile.velocity.Length()/10f);
                TideFX.Infuse(Sigil.Foam,p-d*(6+6*speed),X(21-6*speed,21+16*speed),a+.96f,c,
                    alpha*.82f,age,force:.56f+.38f*speed,motion:Current.Breaker);
                if(lift>.03f&&lift<.97f&&!Glass.Quiet)
                    TideFX.Spray(NoteKey(projectile,262),p,-d*1.73f,Sigil.Foam,c,4,3.3f,24,8,.19f);
            }else if(kind==EchoMode.Wave){
                TideFX.Infuse(Sigil.Crest,p-d*9+n*5,X(32,19),a+.13f,c,.74f*alpha,age,.1f,
                    true,.67f,Current.Spill);
            }else if(kind==EchoMode.Lance){
                if(spent<19){
                    float e=EaseOutExpo((spent+1)/19f);
                    TideFX.Infuse(Sigil.Crest,origin-d*7,X(46+27*e,29+19*e),a-.76f,c,
                        .72f*Room(origin),age,EaseInOutQuint(spent/19f),false,.94f,Current.Breaker);
                }
                // Each step is born at a different world position. The spume
                // traverses only the water a real moving droplet has reached.
                float swell=EaseOutExpo((spent+1)/15f);
                float reach=Min(Vector2.Distance(origin,p),26+54*swell);
                float breath=R(NoteKey(projectile,274))*Tau;
                Span<Vector2> film=stackalloc Vector2[7];
                for(int i=0;i<film.Length;i++){
                    float f=i/6f;
                    float flex=Sin(age*.18f+breath-f*3.8f)*(1-f)*8*swell;
                    film[i]=p-d*((1-f)*reach)+n*flex;
                }
                TideFX.Surfing(Sigil.Foam,film,18+15*swell,c,.74f*alpha,age+3*breath,
                    force:.93f,motion:Current.Fall);
            }
        }
    }
}

