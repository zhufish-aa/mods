using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal static partial class Surge
{

    // These props invite a response. Their moving ends use the same world-space
    // chart as the server. There is no hurtbox on the ornament or the return.
    internal static void LowRecital(LowCall score,TideLord lord,Vector2 camera)
    {
        if(lord.NPC.Opacity<.05f||lord.NPC.IsABestiaryIconDummy)return;
        var rig=new Rig(lord,camera,Ink.Art("Boss/"+Atlas.Data[lord.Index].Key).Width);
        if(!rig.away)rig.Recite(score,lord.Keel);
    }

    static Vector2 BendTo(Vector2 a,Vector2 b,Vector2 c,Vector2 d,float t)
    {
        float k=1-t;
        return (a*k+b*(3*t))*(k*k)+(c*(3*k)+d*t)*(t*t);
    }

    readonly partial struct Rig
    {
        internal void Recite(LowCall verse,float keel)
        {
            switch(id){
                case 0:ReturnBell(verse);break;
                case 1:LiftReed(verse);break;
                case 2:Windward(verse,keel);break;
                case 4:Quench(verse);break;
            }
        }
        // Only a confirmed response paints a white peak. The lighter,
        // unplayed figure always turns to its dark side before dissolving.
        void ReturnBell(LowCall verse)
        {
            int age=verse.Age;
            var peg=A(.48f,-.765f-.042f*Cos(cycle));
            var honey=Tint(Brass,c,.145f);
            for(int side=-1;side<=1;side+=2){
                bool taken=verse.Answer==side;
                int a=taken?verse.Since:-1;
                int ring=verse.AnswerBeat(1);
                float outPhase=EaseOutBack((age+1)/12f);
                float gather=new ReturnChime(age,verse.Home).Gather;
                float exit=taken?Ramp(ring+1,ring+15,a):Ramp(41,51,age);
                if(exit>=.997f)continue;
                float scale=outPhase*(1-.21f*gather+.21f*EaseOutExpo((age-25)/7f));
                Vector2 dot=verse.Handle(side)-camera;
                float angle=side*(.24f*Sin(age*.20f+.27f)*(1-gather)-.22f*Sin((age-25)*.16f));
                float heat=.53f+.35f*gather;
                if(!taken){
                    dot=Vector2.Lerp(A(.73f*side*face,-.16f),dot,EaseOutExpo((age+1)/11f));
                }else{
                    var root=verse.Spot-camera;
                    float fly=EaseInOutQuint(a/(float)ring);
                    float recoil=EaseOutBack(a/9f);
                    var aa=root+X(73*side,-69);
                    var bb=peg+X(55*side,-78);
                    dot=BendTo(root,aa,bb,peg,fly);
                    float delay=EaseInOutQuint((a-9f)/ring);
                    var tail=BendTo(root,aa,bb,peg,delay);
                    var control=BendTo(root,aa,bb,peg,(fly+delay)*.5f);
                    var axis=(dot-tail).SafeNormalize(-Vector2.UnitY);
                    float force=1-exit;
                    if((tail-dot).LengthSquared()>16){
                        Plume(dot,Vector2.Lerp(dot,control,.7f),Vector2.Lerp(control,tail,.4f),tail,
                            21,honey,.86f*force,-a*.087f,exit);
                    }
                    angle=side*(.34f*Sin(a*.43f)*Exp(-a*.047f)-.49f*Sin(fly*PI));
                    scale=(.81f+.24f*recoil-.52f*fly)*(1-.38f*exit);
                    heat=.94f;
                    Peak(root,a,honey,51,.86f,2);
                    Peak(peg,a-ring,Brass,64,.86f,2);
                    Scatter(1401,root,X(-side,-2.94f),Sigil.Foam,honey,8,4.7f,23,8,.18f,a);
                    Scatter(1402,peg,-axis*1.8f,Sigil.Shard,Brass,7,3.9f,21,8,.23f,a-ring);
                    if(a>=ring){
                        var q=EaseOutExpo((a-ring+1)/14f);
                        Rill(peg,.57f-a*.11f,-side*3.91f,45*q,14*q,.62f,18,honey,.85f*force,-wind,exit,angle);
                    }
                }
                if(!Near(dot,148))continue;
                var tint=taken?honey:Tint(Forecast(honey),Brass,gather*.78f);
                var strength=o*heat*(1-exit)*(.58f+.42f*Room(dot));
                var size=X(51,48)*scale;
                Vector2 loop=dot-N(U(angle))*size.Y*(135/166.4f);
                var center=(dot+loop)*.5f;
                TideFX.Stamp(Sigil.SmokePuff,center,size*1.35f,angle,tint,.83f*strength,beat,exit);
                var tongue=Hinge(Sigil.Chanter,loop,X(128,57),X(128,192),size,angle,side<0,
                    tint,strength,age,exit,Fract(age*.033f+side*.16f)*1.33f-.12f);
                if(!taken){
                    float span=20+8*gather;
                    Draft(loop,loop+X(-side*span,-19),dot+X(-side*35,-28),dot+X(-side*31,-1),
                        11,tint,strength*.71f,-beat,exit);
                    Flare(tongue,.16f+angle,14+7*gather,tint,.77f*strength,beat);
                }
            }
        }

        // A volunteer unhooks a real light. Its tassels fold independently,
        // the flame drifts to the vacant socket, and a few motes climb the
        // missing rung in the written rest. The column is always traversable.
        void LiftReed(LowCall verse)
        {
            int age=verse.Age;
            int a=verse.Since;
            var dye=Tint(Brass,c,.175f);
            var hand=A(-.506f+.077f*Cos(cycle+3.07f),.508f+.054f*Cos(cycle-1.52f));
            float fan=EaseOutBack((age+1)/14f);
            for(int side=-1;side<=1;side+=2){
                bool lifted=side==verse.Answer;
                int last=verse.AnswerBeat(2);
                float ageIn=age+side*8;
                float swing=ageIn*PI/(phase==0?45.38f:40.60f);
                float exit=lifted?Ramp(last,last+18,a):Ramp(47,60,age);
                if(exit>=.998f)continue;
                var wick=verse.Handle(side)-camera;
                float tilt=.22f*Sin(swing)-.07f*side;
                float force=.75f+.18f*Cos(swing*2);
                float scale=.76f+.24f*fan;
                if(lifted){
                    var picked=verse.Spot-camera;
                    int echo=verse.AnswerBeat(1);
                    float lift=EaseInOutQuint(a/(float)last);
                    var b=picked+X(side*111,-79);
                    var d=hand+X(side*144,72);
                    wick=BendTo(picked,b,d,hand,lift);
                    force=.95f;
                    tilt-=side*Sin(lift*PI)*.91f;
                    scale=1+.16f*EaseOutBack((a+1)/10f)-.78f*lift;
                    float scroll=a*.086f;
                    var tail=BendTo(picked,b,d,hand,EaseInOutQuint((a-15f)/last));
                    var mid=BendTo(picked,b,d,hand,EaseInOutQuint((a-8f)/last));
                    if(Vector2.DistanceSquared(tail,wick)>36)
                        Plume(wick,mid+X(side*17,-3),mid+X(-side*14,5),tail,
                            15+9*Sin(PI*lift),dye,.76f,-scroll,exit);
                    Peak(picked,a,dye,52,.82f,2);
                    Peak(hand,a-last,dye,46,.72f,2);
                    Scatter(1411,picked,X(side*1.8f,-2.1f),Sigil.Petal,dye,7,4.44f,23,8,.087f,a);
                    Scatter(1412,wick,X(-1,-4.4f),Sigil.SharpSpark,dye,6,4f,17,6,.023f,a-echo);
                    Scatter(1413,hand,X(-1.6f,-1.9f),Sigil.Petal,dye,7,3.21f,21,8,.13f,a-last);
                    float knot=EaseOutExpo((a+1)/17f),fade=Ramp(6,23,a);
                    Rill(picked,side*(.84f+.79f*knot),side*3.8f,20+31*knot,20*knot,.39f,17,
                        dye,.78f*(1-fade),scroll,fade,side*.16f);
                }else{
                    var hanging=wick-X(0,41);
                    wick=Vector2.Lerp(hanging,wick,EaseOutExpo((age+1)/14f));
                }
                if(!Near(wick,170))continue;
                var drop=wick-N(U(tilt))*(30*scale);
                float opacity=force*o*(1-exit)*(.58f+.42f*Room(wick));
                TideFX.Stamp(Sigil.SmokePuff,wick,X(41,57)*scale,tilt,dye,.77f*opacity,beat,exit);
                var baseAt=drop+N(U(tilt))*(4*scale);
                var tip=Ply(Sigil.Cresset,baseAt,X(128,51),X(128,149),
                    X(63+13*Cos(swing),47+12*fan)*scale,tilt,side<0,dye,opacity,
                    ageIn,.82f,exit,Current.Fall);
                TideFX.Infuse(Sigil.Wick,tip,X(18,21+9*Cos(swing))*scale,-tilt,
                    Brass,.81f*opacity,ageIn*.74f,exit,false,.72f,Current.Vein);
                if(!lifted){
                    var bud=drop+X(side*13,21);
                    Draft(drop,drop+X(side*19,1),bud+X(5*side,2),bud+X(side*5,19),
                        12,dye,.67f*opacity,-beat,exit);
                    Shed(1416+side,tip,X(side*.53f,-.91f),Sigil.SharpSpark,dye,2,1.9f,22,5,.027f,15);
                }
            }
            if(verse.Answer==0||age<51)return;
            int rest=t-verse.Rest;
            if(rest>27)return;
            int bank=verse.Answer;
            var air=verse.Home-camera+X(bank*122,-20);
            float close=Ramp(6,27,rest);
            float liftOff=EaseOutExpo((age-50)/17f);
            // The two gently arching reeds have no central glow, no column,
            // no tell flash and no bright projectile. Real launches stay violet.
            for(int i=0;i<2;i++){
                float s=i==0?-1:1;
                var toe=air+X(s*27,13);
                var leaf=toe+X((s*13+7*Sin(beat))*liftOff,-34*liftOff);
                Draft(leaf,leaf+X(-s*16,2),toe-X(0,15),toe,13,dye,
                    .62f*liftOff*(1-close),beat*s,close);
                if(rest is >=0 and <3)
                    Scatter(1418+i,toe,X(s*1.3f,-3.6f),Sigil.Petal,dye,4,2.4f,27,7,-.12f,rest);
            }
        }
        void Windward(LowCall verse,float keel)
        {
            int age=verse.Age;
            var brass=Tint(Brass,c,.26f);
            if(verse.Answer==0){
                if(age>72)return;
                float gathered=EaseInCubic(age/32f);
                float fold=EaseOutExpo((age+1)/14f);
                float gone=Ramp(63,72,age);
                var run=new EbbRun(2,t,phase,Main.expertMode,verse.Home-camera);
                var axis=(run.At(run.Step+1)-run.At(run.Step)).SafeNormalize(
                    actor.velocity.SafeNormalize((run.At(1)-run.Start).SafeNormalize(Vector2.UnitX)));
                // A slight lead into the air on either side of the breast,
                // clear of the keel and the real contact corridor.
                for(int i=-1;i<=1;i+=2){
                    var outward=N(axis)*i;
                    var arc=p+outward*(keel+50+8*Sin(.17f*age+i))+axis*(8+19*(1-gathered));
                    var root=Vector2.Lerp(p+outward*keel,arc,fold);
                    float flicker=Sin(age*.16f+i);
                    float bearing=axis.ToRotation()+PI+.78f+i*(.23f+.14f*flicker);
                    var size=X(49+11*flicker,48+9*gathered);
                    float opacity=fold*(.53f+.31f*gathered)*(1-gone)*Room(root);
                    TideFX.Stamp(Sigil.SmokePuff,root,size*1.24f,bearing,brass,opacity*.75f,beat,gone);
                    var quill=Ply(Sigil.Leeward,root,X(47,197),X(192,52),size,bearing,
                        false,brass,opacity,age+i*11,.88f,gone,Current.Vein);
                    var fray=quill-axis*(54+28*gathered);
                    Draft(quill,quill+outward*21-axis*16,fray-outward*14,fray,16,
                        brass,opacity*.79f,-wind,gone);
                }
                return;
            }
            int a=verse.Since;
            int pickup=verse.AnswerBeat(1),turn=verse.AnswerBeat(2);
            int s=verse.Answer;
            var at=verse.Spot-camera;
            var wing=s<0?A(-.716f+.053f*Cos(cycle),-.928f+.136f*Cos(cycle+1.48f)):
                A(.821f+.039f*Cos(cycle*2-2.84f),-.37f+.167f*Cos(cycle*2-1.59f));
            float sign=((verse.Born/536+phase)&1)==0?1:-1;
            if(a<turn+19){
                float snatch=EaseOutExpo((a+1)/13f);
                float taking=EaseInOutQuint(a/(float)turn);
                float exit=Ramp(turn,turn+18,a);
                float flow=.085f*a;
                var b=at+X(-sign*95,-146);
                var d=wing+X(-sign*71,-97);
                var tip=BendTo(at,b,d,wing,taking);
                var mid=BendTo(at,b,d,wing,EaseInOutQuint((a-7f)/turn));
                var tail=BendTo(at,b,d,wing,EaseInOutQuint((a-16f)/turn));
                var tangent=(tip-tail).SafeNormalize((b-at).SafeNormalize(Vector2.UnitY));
                float angle=tangent.ToRotation()+.81f;
                var normal=N(tangent);
                float weight=(1-exit)*o;
                if(Vector2.DistanceSquared(tip,tail)>16){
                    float billow=s*Sin(PI*taking);
                    Plume(tip,mid+normal*(27*billow),mid-normal*(18*billow),tail,
                        23,brass,.84f*weight,-flow,exit);
                    if(!quiet)
                        Plume(tip-normal*4,mid-normal*(17*billow),mid+normal*(11*billow),tail,
                            15,c,.61f*weight,-flow*.66f,exit);
                }
                var sprig=tip-tangent*21;
                Ply(Sigil.Leeward,sprig,X(47,197),X(192,52),
                    X(30+29*snatch,31+32*snatch),angle,false,brass,.89f*weight*Room(sprig),
                    a,.91f,exit,Current.Vein);
                float fade=Ramp(9,24,a);
                Rill(at,-1.19f+snatch*.47f,sign*3.71f,12+48*snatch,31*snatch,.62f,22,
                    brass,.82f*(1-fade),flow,fade,-sign*.6f);
                Peak(at,a,brass,66,.85f,2);
                Peak(wing,a-turn,brass,55,.76f,2);
                Scatter(1431,at,X(-4*sign,-2.71f),Sigil.Feather,brass,7,5.8f,29,13,.082f,a);
                Scatter(1432,tip,tangent*2.9f,Sigil.SharpSpark,brass,5,3.7f,17,7,.057f,a-pickup);
                Scatter(1433,wing,X(-1.54f*sign,-3.1f),Sigil.Feather,c,6,3.3f,27,11,.098f,a-turn);
            }
            // Keep one washed-gold fibre at the actual supporting wing until
            // the lifted return leg leaves the perches. It is never the tell.
            if(a>=turn&&age<205){
                float tension=Ramp(turn,turn+13,a)*(1-Ramp(177,205,age));
                var end=wing+X(sign*(53+8*Cos(beat*2.91f)),-33+18*Sin(beat*3.2f));
                var weight=o*tension*Room(wing);
                Draft(wing,wing+X(26*sign,-39),end+X(-24*sign,16),end,19,brass,
                    .79f*weight,-beat,.13f);
                if(!quiet)Shed(1437,end,X(sign*1.45f,-1.47f),Sigil.Feather,brass,2,1.54f,19,9,.12f,17);
            }
        }
    }
}
